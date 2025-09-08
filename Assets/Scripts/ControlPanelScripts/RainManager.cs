using UnityEngine;
using System.Collections;

public class RainManager : MonoBehaviour
{
    [Header("Refs")]
    [SerializeField] private ParticleSystem rainParticleSystem;
    [SerializeField] private AudioSource rainAudioSource;

    [Header("Lightning")]
    [SerializeField] private LightningManager lightningManager;   // drag from scene

    [Header("Tuning")]
    [SerializeField] private float maxRateOverTime    = 20000f;
    [SerializeField] private float maxRainVolume      = 0.018f;
    [SerializeField] private float transitionDuration = 1.0f;

    [Header("Soglie Lightning")]
    [SerializeField] private float lightningRainThreshold = 10000f; // ON quando >= 10000
    [SerializeField] private float lightningOffHysteresis = 9500f;  // OFF quando <= 9500

    private Coroutine rainRoutine;
    private bool lightningCurrentlyOn = false;

    public void SetRainIntensityFromNetwork(float rawValue)
    {
        float clamped = Mathf.Clamp(rawValue, 0f, maxRateOverTime);

        // Aggiorna pioggia con transizione morbida
        if (rainRoutine != null)
            StopCoroutine(rainRoutine);
        rainRoutine = StartCoroutine(TransitionRain(clamped, transitionDuration));

        // --- LOGICA LIGHTNING ---
        if (!lightningCurrentlyOn && clamped >= lightningRainThreshold)
        {
            lightningCurrentlyOn = true;
            if (lightningManager != null)
                lightningManager.SetLightningEnabledFromNetwork(true);
        }
        else if (lightningCurrentlyOn && clamped <= lightningOffHysteresis)
        {
            lightningCurrentlyOn = false;
            if (lightningManager != null)
                lightningManager.SetLightningEnabledFromNetwork(false);
        }
    }

    private IEnumerator TransitionRain(float targetRate, float duration)
    {
        var emission = rainParticleSystem.emission;
        float startRate = emission.rateOverTime.constant;

        float startVol = rainAudioSource != null ? rainAudioSource.volume : 0f;
        float targetVol = (targetRate / maxRateOverTime) * maxRainVolume;

        float t = 0f;
        while (t < duration)
        {
            float k = t / duration;

            float currRate = Mathf.Lerp(startRate, targetRate, k);
            emission.rateOverTime = new ParticleSystem.MinMaxCurve(currRate);

            if (rainAudioSource != null)
                rainAudioSource.volume = Mathf.Lerp(startVol, targetVol, k);

            t += Time.deltaTime;
            yield return null;
        }

        emission.rateOverTime = new ParticleSystem.MinMaxCurve(targetRate);
        if (rainAudioSource != null)
            rainAudioSource.volume = targetVol;

        rainRoutine = null;
    }
}