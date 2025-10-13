// Assets/Scripts/ControlPanelScripts/TurbulenceManager.cs
using UnityEngine;
using System.Collections;

public class TurbulenceManager : MonoBehaviour
{
    [Header("Target")]
    [Tooltip("Transform da far tremare (es. CameraPivot). Se nullo usa questo GameObject.")]
    [SerializeField] private Transform target;

    [Header("Intensità")]
    [Tooltip("Intensità massima consentita (dal requisito: 0.045).")]
    [SerializeField] private float maxIntensity = 0.015f;

    [Tooltip("Smoothing per raggiungere il target.")]
    [SerializeField] private float intensitySmoothingTime = 0.4f;

    [Header("Variazione")]
    [Tooltip("Frazione dell’intensità usata come jitter aggiuntivo.")]
    [SerializeField] private float intensityVariationFraction = 0.2f;

    [Tooltip("Soglia sotto cui fermiamo lo shake e resettiamo la posizione.")]
    [SerializeField] private float stopThreshold = 0.0005f;

    [Header("Blinking Lights")]
    [Tooltip("Componente che gestisce le luci lampeggianti.")]
    [SerializeField] private RandomBlinkingLights blinkingLights;

    [Tooltip("Se true prova a trovare automaticamente RandomBlinkingLights in scena (anche se disattivato).")]
    [SerializeField] private bool autoFindBlinkingLights = true;

    [Tooltip("Soglia di avvio lampeggio.")]
    [SerializeField] private float blinkStartThreshold = 0.005f;

    [Tooltip("Soglia di stop lampeggio (isteresi).")]
    [SerializeField] private float blinkStopThreshold = 0.004f;

    [Header("Wing + Engine Oscillation")]
    [Tooltip("Uno o più pivot dell'ala+motore attaccati alla fusoliera (perno).")]
    [SerializeField] private Transform[] wingPivots;

    [Tooltip("Asse locale attorno al quale l'ala oscilla (default: Z, cioè su/giù del tip).")]
    [SerializeField] private Vector3 localSwingAxis = Vector3.forward;

    [Tooltip("Ampiezza massima dell'oscillazione (gradi) a max turbolenza.")]
    [SerializeField, Range(0f, 15f)] private float maxSwingAngleDeg = 6f;

    [Tooltip("Frequenza base dell'oscillazione (Hz).")]
    [SerializeField, Range(0.1f, 10f)] private float baseSwingHz = 2.0f;

    [Tooltip("Extra Hz da aggiungere alla frequenza al crescere dell'intensità (a max intensità).")]
    [SerializeField, Range(0f, 10f)] private float extraSwingHzAtMax = 2.5f;

    [Tooltip("Rumore percentuale sull'angolo (0-0.5 consigliato).")]
    [SerializeField, Range(0f, 0.5f)] private float swingJitterFraction = 0.2f;

    [Tooltip("Reattività dell'ala verso l'angolo target (maggiore = più scattosa).")]
    [SerializeField, Range(1f, 30f)] private float wingDamping = 12f;

    private Vector3 originalLocalPos;
    private Coroutine shakeRoutine;
    private float currentIntensity = 0f;
    private float targetIntensity  = 0f;
    private float intensityVel = 0f;

    // Blinking state
    private bool blinkingRequested = false;
    private bool warnedMissingBlink = false;

    // Wing state
    private Quaternion[] wingOriginalLocalRot;
    private float[] wingCurrentAngle;    // stato smussato per ciascun pivot
    private float[] wingPhaseOffset;     // per anti-fase su L/R
    private float wingPhase;             // fase comune

    void Awake()
    {
        if (target == null) target = transform;
        originalLocalPos = target.localPosition;

        if (blinkingLights == null && autoFindBlinkingLights)
        {
            blinkingLights = FindObjectOfType<RandomBlinkingLights>(true);
            if (blinkingLights == null)
                Debug.Log("[TurbulenceManager] Nessun RandomBlinkingLights trovato in scena (verrà ignorato).");
        }

        if (blinkStopThreshold > blinkStartThreshold)
            blinkStopThreshold = blinkStartThreshold * 0.8f;

        // Init wing pivots
        if (wingPivots != null && wingPivots.Length > 0)
        {
            wingOriginalLocalRot = new Quaternion[wingPivots.Length];
            wingCurrentAngle     = new float[wingPivots.Length];
            wingPhaseOffset      = new float[wingPivots.Length];

            for (int i = 0; i < wingPivots.Length; i++)
            {
                if (wingPivots[i] != null)
                {
                    wingOriginalLocalRot[i] = wingPivots[i].localRotation;
                }
                // Alterna la fase (0, π, 0, π, ...) per dare controfase a due ali
                wingPhaseOffset[i] = (i % 2 == 1) ? Mathf.PI : 0f;
                wingCurrentAngle[i] = 0f;
            }
        }
    }

    /// <summary>
    /// Chiamata dal WebSocket: valore assoluto di intensità in [0 .. 0.045].
    /// </summary>
    public void SetTurbulenceLevelFromNetwork(float intensity)
    {
        targetIntensity = Mathf.Clamp(intensity, 0f, maxIntensity);

        if (shakeRoutine == null)
            shakeRoutine = StartCoroutine(ShakeLoop());
    }

    private IEnumerator ShakeLoop()
    {
        while (true)
        {
            // avvicina l’intensità al target
            currentIntensity = Mathf.SmoothDamp(currentIntensity, targetIntensity, ref intensityVel, intensitySmoothingTime);

            // luci
            UpdateBlinkingState(currentIntensity);

            // se siamo praticamente a zero e il target è zero, ferma e resetta
            if (currentIntensity <= stopThreshold && targetIntensity <= stopThreshold)
            {
                target.localPosition = originalLocalPos;
                break;
            }

            // jitter del target (es. camera/rig)
            float var = currentIntensity * intensityVariationFraction;
            float ix = Random.Range(-currentIntensity - var, currentIntensity + var);
            float iy = Random.Range(-currentIntensity - var, currentIntensity + var);
            float iz = Random.Range(-currentIntensity - var, currentIntensity + var); // metti 0f se non vuoi tremare su Z
            target.localPosition = originalLocalPos + new Vector3(ix, iy, iz);

            // oscillazione ala/e motore
            UpdateWingOscillation(currentIntensity, Time.deltaTime);

            yield return null;
        }

        // reset finale
        currentIntensity = 0f;
        targetIntensity  = 0f;
        intensityVel     = 0f;
        shakeRoutine     = null;

        ForceStopBlinking();
        ResetWingPivots();
    }

    // === Blinking helpers ===
    private void UpdateBlinkingState(float level)
    {
        if (blinkingLights == null)
        {
            if (!warnedMissingBlink)
            {
                Debug.LogWarning("[TurbulenceManager] BlinkingLights non assegnato: lampeggio disabilitato.");
                warnedMissingBlink = true;
            }
            return;
        }

        if (!blinkingRequested && level >= blinkStartThreshold)
        {
            blinkingLights.StartBlinkingLights();
            blinkingRequested = true;
        }
        else if (blinkingRequested && level <= blinkStopThreshold)
        {
            blinkingLights.StopBlinkingLights();
            blinkingRequested = false;
        }
    }

    private void ForceStopBlinking()
    {
        if (blinkingLights != null && blinkingRequested)
            blinkingLights.StopBlinkingLights();

        blinkingRequested = false;
    }

    // === Wing helpers ===
    private void UpdateWingOscillation(float level, float dt)
    {
        if (wingPivots == null || wingPivots.Length == 0) return;

        // normalizza l'intensità 0..1
        float n = (maxIntensity > 0f) ? Mathf.Clamp01(level / maxIntensity) : 0f;

        // frequenza e ampiezza dipendono da n
        float hz   = baseSwingHz + extraSwingHzAtMax * n;
        float amp  = maxSwingAngleDeg * n;

        // avanza la fase comune
        wingPhase += dt * hz * Mathf.PI * 2f;

        // prepara asse locale normalizzato
        Vector3 axis = localSwingAxis.sqrMagnitude < 1e-6f ? Vector3.forward : localSwingAxis.normalized;

        for (int i = 0; i < wingPivots.Length; i++)
        {
            var pivot = wingPivots[i];
            if (pivot == null) continue;

            // angolo target sinusoidale + lieve jitter
            float baseAngle = Mathf.Sin(wingPhase + wingPhaseOffset[i]) * amp;
            float jitter    = (Random.value * 2f - 1f) * Mathf.Abs(baseAngle) * swingJitterFraction;
            float targetAng = baseAngle + jitter;

            // smussa verso il target (damping esponenziale)
            float k = 1f - Mathf.Exp(-wingDamping * dt);
            wingCurrentAngle[i] = Mathf.Lerp(wingCurrentAngle[i], targetAng, k);

            // applica rotazione relativa al perno
            Quaternion rot = Quaternion.AngleAxis(wingCurrentAngle[i], axis);
            pivot.localRotation = wingOriginalLocalRot[i] * rot;
        }
    }

    private void ResetWingPivots()
    {
        if (wingPivots == null || wingPivots.Length == 0) return;

        for (int i = 0; i < wingPivots.Length; i++)
        {
            var pivot = wingPivots[i];
            if (pivot == null) continue;

            pivot.localRotation = wingOriginalLocalRot[i];
            wingCurrentAngle[i] = 0f;
        }
        wingPhase = 0f;
    }
}