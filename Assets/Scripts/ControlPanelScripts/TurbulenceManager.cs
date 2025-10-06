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

    private Vector3 originalLocalPos;
    private Coroutine shakeRoutine;
    private float currentIntensity = 0f;
    private float targetIntensity  = 0f;
    private float intensityVel = 0f;

    // Stato interno per evitare chiamate ripetute
    private bool blinkingRequested = false;
    private bool warnedMissingBlink = false;

    void Awake()
    {
        if (target == null) target = transform;
        originalLocalPos = target.localPosition;

        if (blinkingLights == null && autoFindBlinkingLights)
        {
            // include anche oggetti disattivati
            blinkingLights = FindObjectOfType<RandomBlinkingLights>(true);
            if (blinkingLights == null)
                Debug.Log("[TurbulenceManager] Nessun RandomBlinkingLights trovato in scena (verrà ignorato).");
        }

        // Sanity su soglie
        if (blinkStopThreshold > blinkStartThreshold)
            blinkStopThreshold = blinkStartThreshold * 0.8f;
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

            // Gestione lampeggio luci in base all'intensità attuale (smussata)
            UpdateBlinkingState(currentIntensity);

            // se siamo praticamente a zero e il target è zero, ferma e resetta
            if (currentIntensity <= stopThreshold && targetIntensity <= stopThreshold)
            {
                target.localPosition = originalLocalPos;
                break;
            }

            // jitter proporzionale
            float var = currentIntensity * intensityVariationFraction;
            float ix = Random.Range(-currentIntensity - var, currentIntensity + var);
            float iy = Random.Range(-currentIntensity - var, currentIntensity + var);
            float iz = Random.Range(-currentIntensity - var, currentIntensity + var); // metti 0f se non vuoi tremare su Z

            target.localPosition = originalLocalPos + new Vector3(ix, iy, iz);

            yield return null;
        }

        // reset finale
        currentIntensity = 0f;
        targetIntensity  = 0f;
        intensityVel     = 0f;
        shakeRoutine     = null;

        // Assicura spegnimento luci quando lo shake termina
        ForceStopBlinking();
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
        {
            blinkingLights.StopBlinkingLights();
        }
        blinkingRequested = false;
    }
}