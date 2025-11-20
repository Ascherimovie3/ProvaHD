using UnityEngine;
using System.Collections;

public class VoiceManager : MonoBehaviour
{
    public enum VoiceState
    {
        Calm,
        Worried,
        Panic
    }

    [Header("Audio Sources")]
    [Tooltip("Sottofondo sempre attivo (calm).")]
    [SerializeField] private AudioSource cabinBackground;   // calm
    [SerializeField] private AudioSource worriedVoice;      // worried
    [SerializeField] private AudioSource panicVoice;        // panic

    [Header("Behavior")]
    [Tooltip("Avvia automaticamente il sottofondo all'avvio.")]
    [SerializeField] private bool autoStartBackground = true;
    [Tooltip("Impostalo a true se vuoi che le voci extra siano in loop.")]
    [SerializeField] private bool loopExtraVoices = true;

    [Header("Worried Settings")]
    [Tooltip("Volume di arrivo per worried.")]
    [SerializeField] private float worriedTargetVolume = 0.3f;
    [Tooltip("Durata del fade-in di worried (secondi).")]
    [SerializeField] private float worriedFadeInSeconds = 2f;
    [Tooltip("Durata del fade-out di worried (secondi).")]
    [SerializeField] private float worriedFadeOutSeconds = 7f;

    [Header("Panic Settings")]
    [Tooltip("Durata del fade-in di panic (secondi).")]
    [SerializeField] private float panicFadeInSeconds = 2.0f;
    [Tooltip("Durata del fade-out di panic (secondi).")]
    [SerializeField] private float panicFadeOutSeconds = 2.0f;

    private Coroutine worriedFadeCoroutine;
    private Coroutine panicFadeCoroutine;

    private VoiceState currentState = VoiceState.Calm;

    private void Start()
    {
        if (autoStartBackground)
            EnsureBackgroundPlaying();

        // Per sicurezza: assicuriamo che calm parta senza le altre voci
        SetInitialVolumes();
    }

    private void SetInitialVolumes()
    {
        if (worriedVoice)
        {
            worriedVoice.volume = 0f;
            worriedVoice.Stop();
        }

        if (panicVoice)
        {
            panicVoice.volume = 0f;
            panicVoice.Stop();
        }
    }

    /// <summary>
    /// Chiamato dal network con value: "calm" | "worried" | "panic".
    /// </summary>
    public void SetVoiceFromNetwork(string voiceValue)
    {
        if (string.IsNullOrEmpty(voiceValue)) return;

        // Sottofondo calm deve restare sempre attivo
        EnsureBackgroundPlaying();

        var lower = voiceValue.ToLowerInvariant();
        VoiceState newState;

        switch (lower)
        {
            case "calm":    newState = VoiceState.Calm;    break;
            case "worried": newState = VoiceState.Worried; break;
            case "panic":   newState = VoiceState.Panic;   break;
            default:
                Debug.LogWarning($"VoiceManager: valore voce non riconosciuto ({voiceValue}).");
                return;
        }

        // Se vuoi, puoi evitare di riapplicare se lo stato è uguale
        if (newState == currentState)
        {
            Debug.Log($"VoiceManager: stato {newState} già attivo, nessun cambio.");
            return;
        }

        ApplyStateChange(newState);
        currentState = newState;
    }

    private void EnsureBackgroundPlaying()
    {
        if (!cabinBackground)
        {
            Debug.LogWarning("VoiceManager: cabinBackground non assegnato.");
            return;
        }

        cabinBackground.loop = true;
        if (!cabinBackground.isPlaying)
            cabinBackground.Play();
    }

    /// <summary>
    /// Applica la logica di transizione tra stati:
    /// - Calm  : sfuma via worried e panic.
    /// - Worried: attiva/fade-in worried, sfuma via panic.
    /// - Panic : attiva/fade-in panic, lascia worried così com'è.
    /// </summary>
    private void ApplyStateChange(VoiceState newState)
    {
        Debug.Log($"VoiceManager: cambio stato {currentState} → {newState}");

        switch (newState)
        {
            case VoiceState.Calm:
                // Calm: sfuma via tutte le voci extra.
                FadeOutWorried();
                FadeOutPanic();
                break;

            case VoiceState.Worried:
                // Worried: fade-in worried, panic svanisce.
                StartWorriedFadeIn();
                FadeOutPanic();
                break;

            case VoiceState.Panic:
                // Panic: fade-in panic, worried rimane così com'è.
                StartPanicFadeIn();
                break;
        }
    }

    // --- Worried ---

    private void StartWorriedFadeIn()
    {
        if (!worriedVoice)
        {
            Debug.LogWarning("VoiceManager: worriedVoice non assegnato.");
            return;
        }

        if (loopExtraVoices) worriedVoice.loop = true;

        // Ferma eventuale fade precedente
        if (worriedFadeCoroutine != null)
            StopCoroutine(worriedFadeCoroutine);

        worriedFadeCoroutine = StartCoroutine(FadeInAudio(
            worriedVoice,
            worriedFadeInSeconds,
            worriedTargetVolume,
            () => { worriedFadeCoroutine = null; }
        ));
    }

    private void FadeOutWorried()
    {
        if (!worriedVoice) return;

        if (worriedFadeCoroutine != null)
            StopCoroutine(worriedFadeCoroutine);

        // Se non sta suonando ed è già a 0, non serve nulla
        if (!worriedVoice.isPlaying && worriedVoice.volume <= 0.0001f)
            return;

        worriedFadeCoroutine = StartCoroutine(FadeOutAndStop(
            worriedVoice,
            worriedFadeOutSeconds,
            () => { worriedFadeCoroutine = null; }
        ));
    }

    // --- Panic ---

    private void StartPanicFadeIn()
    {
        if (!panicVoice)
        {
            Debug.LogWarning("VoiceManager: panicVoice non assegnato.");
            return;
        }

        if (loopExtraVoices) panicVoice.loop = true;

        if (panicFadeCoroutine != null)
            StopCoroutine(panicFadeCoroutine);

        // Panic deve arrivare a volume 1
        const float panicTargetVolume = 1.0f;

        panicFadeCoroutine = StartCoroutine(FadeInAudio(
            panicVoice,
            panicFadeInSeconds,
            panicTargetVolume,
            () => { panicFadeCoroutine = null; }
        ));
    }

    private void FadeOutPanic()
    {
        if (!panicVoice) return;

        if (panicFadeCoroutine != null)
            StopCoroutine(panicFadeCoroutine);

        // Se non sta suonando ed è già a 0, non serve nulla
        if (!panicVoice.isPlaying && panicVoice.volume <= 0.0001f)
            return;

        panicFadeCoroutine = StartCoroutine(FadeOutAndStop(
            panicVoice,
            panicFadeOutSeconds,
            () => { panicFadeCoroutine = null; }
        ));
    }

    // --- Coroutines generiche ---

    private IEnumerator FadeInAudio(AudioSource src, float duration, float targetVol, System.Action onComplete)
    {
        if (!src) yield break;

        duration = Mathf.Max(0.0001f, duration);

        float startVol = src.volume;
        float endVol   = Mathf.Clamp01(targetVol);
        float t        = 0f;

        if (!src.isPlaying)
        {
            src.volume = startVol; // usa il valore attuale (di solito 0)
            src.Play();
        }

        while (t < duration)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / duration);
            src.volume = Mathf.Lerp(startVol, endVol, k);
            yield return null;
        }

        src.volume = endVol;
        onComplete?.Invoke();
    }

    private IEnumerator FadeOutAndStop(AudioSource src, float duration, System.Action onComplete)
    {
        if (!src) yield break;

        duration = Mathf.Max(0.0001f, duration);

        float startVol = src.volume;
        float t        = 0f;

        // Se non sta suonando e il volume è già quasi zero, non forzare nulla
        if (!src.isPlaying && startVol <= 0.0001f)
        {
            src.volume = 0f;
            onComplete?.Invoke();
            yield break;
        }

        while (t < duration)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / duration);
            src.volume = Mathf.Lerp(startVol, 0f, k);
            yield return null;
        }

        src.volume = 0f;
        src.Stop();
        onComplete?.Invoke();
    }
}
