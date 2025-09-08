using UnityEngine;
using System.Collections;

public class VoiceManager : MonoBehaviour
{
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

    [Header("Worried Fade-In")]
    [Tooltip("Volume di arrivo per worried.")]
    [SerializeField] private float worriedTargetVolume = 0.3f;
    [Tooltip("Durata del fade-in di worried (secondi).")]
    [SerializeField] private float worriedFadeInSeconds = 2f;

    [Header("Fade-Out (dissolvenza quando disattivi)")]
    [SerializeField] private float worriedFadeOutSeconds = 1.2f;
    [SerializeField] private float panicFadeOutSeconds   = 1.0f;

    private Coroutine worriedFadeCoroutine;
    private Coroutine panicFadeCoroutine;

    void Start()
    {
        if (autoStartBackground)
            EnsureBackgroundPlaying();
    }

    /// <summary>
    /// Chiamato dal network con value: "calm" | "worried" | "panic".
    /// </summary>
    public void SetVoiceFromNetwork(string voiceValue)
    {
        if (string.IsNullOrEmpty(voiceValue)) return;

        // Il sottofondo calm deve restare sempre attivo.
        EnsureBackgroundPlaying();

        switch (voiceValue.ToLowerInvariant())
        {
            case "calm":
                // In modalità CALM dissolvi via worried/panic invece di stop immediato
                StopExtraVoicesSmooth();
                Debug.Log("VoiceManager: CALM → extra fade-out, background ON.");
                break;

            case "worried":
                // Avvia/fai salire worried gradualmente; non toccare panic.
                StartWorriedFadeIn();
                Debug.Log("VoiceManager: WORRIED → fade-in, background ON.");
                break;

            case "panic":
                // Avvia panic; NON spegnere worried (rimane attivo).
                StartPanic();
                Debug.Log("VoiceManager: PANIC → ON, worried invariato, background ON.");
                break;

            default:
                Debug.LogWarning($"VoiceManager: valore voce non riconosciuto ({voiceValue}).");
                break;
        }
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

    private void StartWorriedFadeIn()
    {
        if (!worriedVoice) { Debug.LogWarning("VoiceManager: worriedVoice non assegnato."); return; }

        if (loopExtraVoices) worriedVoice.loop = true;

        // Ferma eventuale fade precedente e riparti
        if (worriedFadeCoroutine != null)
            StopCoroutine(worriedFadeCoroutine);

        worriedFadeCoroutine = StartCoroutine(FadeInAudio(worriedVoice, worriedFadeInSeconds, worriedTargetVolume));
    }

    private void StartPanic()
    {
        if (!panicVoice) { Debug.LogWarning("VoiceManager: panicVoice non assegnato."); return; }

        if (loopExtraVoices) panicVoice.loop = true;

        if (!panicVoice.isPlaying)
            panicVoice.Play();
        // Se vuoi anche il fade-in per panic, posso aggiungerlo come per worried.
    }

    // --- NUOVO: stop morbido con fade-out ---
    private void StopExtraVoicesSmooth()
    {
        // WORRIED → fade-out a 0 e Stop()
        if (worriedVoice)
        {
            if (worriedFadeCoroutine != null)
                StopCoroutine(worriedFadeCoroutine);

            worriedFadeCoroutine = StartCoroutine(FadeOutAndStop(
                worriedVoice, worriedFadeOutSeconds,
                onComplete: () => { worriedFadeCoroutine = null; worriedVoice.volume = 0f; }
            ));
        }

        // PANIC → fade-out a 0 e Stop()
        if (panicVoice)
        {
            if (panicFadeCoroutine != null)
                StopCoroutine(panicFadeCoroutine);

            panicFadeCoroutine = StartCoroutine(FadeOutAndStop(
                panicVoice, panicFadeOutSeconds,
                onComplete: () => { panicFadeCoroutine = null; panicVoice.volume = 0f; }
            ));
        }
    }

    private void StopExtraVoicesImmediate()
    {
        // (tenuto qui se mai ti servisse lo stop secco)
        if (worriedFadeCoroutine != null)
        {
            StopCoroutine(worriedFadeCoroutine);
            worriedFadeCoroutine = null;
        }
        if (worriedVoice)
        {
            if (worriedVoice.isPlaying) worriedVoice.Stop();
            worriedVoice.volume = 0f;
        }
        if (panicVoice && panicVoice.isPlaying)
            panicVoice.Stop();
    }

    private IEnumerator FadeInAudio(AudioSource src, float duration, float targetVol)
    {
        if (!src) yield break;

        float startVol = src.isPlaying ? src.volume : 0f;
        float endVol = Mathf.Clamp01(targetVol);
        float t = 0f;

        if (!src.isPlaying)
        {
            src.volume = 0f;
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
        worriedFadeCoroutine = null;
    }

    // --- NUOVO: Fade-out generico e Stop() ---
    private IEnumerator FadeOutAndStop(AudioSource src, float duration, System.Action onComplete = null)
    {
        if (!src) yield break;

        float startVol = src.volume;
        float t = 0f;
        duration = Mathf.Max(0.0001f, duration);

        // Se non sta suonando non serve nulla
        if (!src.isPlaying)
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