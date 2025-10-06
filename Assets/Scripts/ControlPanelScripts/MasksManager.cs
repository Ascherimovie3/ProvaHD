// Assets/Scripts/ControlPanelScripts/MasksManager.cs
using UnityEngine;
using System.Collections;

public class MasksManager : MonoBehaviour
{
    [Header("Doors + Masks")]
    [Tooltip("Tutti i DoorMovement che controllano sportelli e maschere.")]
    [SerializeField] private DoorMovement[] doorMovements;

    [Header("White Smoke")]
    [Tooltip("GameObject che contiene il Particle System del fumo (di default disattivato).")]
    [SerializeField] private GameObject whiteSmokeGO;

    [Tooltip("Se non assegnato, prova a cercarlo in scena per nome.")]
    [SerializeField] private bool autoFindWhiteSmokeByName = true;

    [Tooltip("Nome del GameObject da cercare se autoFind è attivo.")]
    [SerializeField] private string whiteSmokeObjectName = "WhiteSmoke";

    [Tooltip("Particelle al secondo a regime.")]
    [SerializeField, Min(0f)] private float targetRate = 18f;

    [Tooltip("Secondi per salire a regime.")]
    [SerializeField, Min(0f)] private float rampUpTime = 1.2f;

    [Tooltip("Secondi per spegnere l'emissione.")]
    [SerializeField, Min(0f)] private float rampDownTime = 0.8f;

    [Tooltip("Curva di rampa (0→1).")]
    [SerializeField] private AnimationCurve rampCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);

    [Tooltip("Disattiva il GameObject quando il fumo è completamente spento.")]
    [SerializeField] private bool deactivateGOWhenOff = true;

    private bool isActive = false;
    private ParticleSystem smokePS;
    private Coroutine rampRoutine;

    void Awake()
    {
        // Auto-find se non assegnato
        if (whiteSmokeGO == null && autoFindWhiteSmokeByName)
        {
            var go = GameObject.Find(whiteSmokeObjectName);
            if (go) whiteSmokeGO = go;
        }

        if (whiteSmokeGO != null)
        {
            // Get anche se il GO è disattivato
            smokePS = whiteSmokeGO.GetComponentInChildren<ParticleSystem>(true);
            if (smokePS != null)
            {
                // Assicura stato iniziale "spento"
                var em = smokePS.emission;
                em.rateOverTime = new ParticleSystem.MinMaxCurve(0f);
                smokePS.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
            else
            {
                Debug.LogWarning("[MasksManager] WhiteSmoke trovato ma senza ParticleSystem.");
            }
        }
        else
        {
            Debug.LogWarning("[MasksManager] WhiteSmoke non assegnato/trovato.");
        }
    }

    /// <summary>
    /// ON = apri sportelli + scendi maschere + fumo; 
    /// OFF = rientra maschere + chiudi sportelli + spegni fumo.
    /// (Chiamata dal WebSocket)
    /// </summary>
    public void SetMasksActiveFromNetwork(bool active)
    {
        if (doorMovements == null || doorMovements.Length == 0)
        {
            Debug.LogWarning("[MasksManager] Nessun DoorMovement assegnato.");
            return;
        }

        if (active == isActive) return; // evita doppio trigger
        isActive = active;

        if (active)
        {
            foreach (var d in doorMovements)
            {
                if (!d) continue;
                d.StartMoving(); // scendo maschere
            }
            StartSmoke();        // avvia fumo con rampa
        }
        else
        {
            foreach (var d in doorMovements)
            {
                if (!d) continue;
                d.ReturnMasksAndCloseDoors(); // rientro/chiusura
            }
            StopSmoke();                      // spegni fumo con rampa
        }
    }

    // === Smoke control ===
    private void StartSmoke()
    {
        if (!smokePS) return;

        if (whiteSmokeGO && !whiteSmokeGO.activeSelf)
            whiteSmokeGO.SetActive(true);

        if (rampRoutine != null) StopCoroutine(rampRoutine);
        rampRoutine = StartCoroutine(RampEmission(CurrentRate(), targetRate, rampUpTime, playBefore: true, stopAfter: false));
    }

    private void StopSmoke()
    {
        if (!smokePS) return;

        if (rampRoutine != null) StopCoroutine(rampRoutine);
        rampRoutine = StartCoroutine(RampEmission(CurrentRate(), 0f, rampDownTime, playBefore: false, stopAfter: true));
    }

    private IEnumerator RampEmission(float from, float to, float duration, bool playBefore, bool stopAfter)
    {
        var em = smokePS.emission;

        if (playBefore && !smokePS.isPlaying)
            smokePS.Play();

        float t = 0f;
        while (t < duration)
        {
            t += Time.deltaTime;
            float k = rampCurve.Evaluate(Mathf.Clamp01(t / duration));
            float r = Mathf.Lerp(from, to, k);
            em.rateOverTime = new ParticleSystem.MinMaxCurve(r);
            yield return null;
        }
        em.rateOverTime = new ParticleSystem.MinMaxCurve(to);

        if (stopAfter)
        {
            smokePS.Stop(true, ParticleSystemStopBehavior.StopEmitting);

            if (deactivateGOWhenOff && whiteSmokeGO)
            {
                // attende che tutte le particelle vadano via prima di spegnere il GO
                while (smokePS.IsAlive(true))
                    yield return null;

                whiteSmokeGO.SetActive(false);
            }
        }

        rampRoutine = null;
    }

    private float CurrentRate()
    {
        if (!smokePS) return 0f;
        var em = smokePS.emission;
        return em.rateOverTime.constant; // supponiamo costante
    }
}