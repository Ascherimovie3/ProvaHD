using UnityEngine;
using System.Collections;

public class RainManager : MonoBehaviour
{
    [Header("Refs")]
    [SerializeField] private ParticleSystem rainParticleSystem;
    [SerializeField] private AudioSource rainAudioSource;

    [Header("Tuning")]
    [SerializeField] private float maxRateOverTime = 20000f;   // come il tuo slider max
    [SerializeField] private float maxRainVolume   = 0.018f;   // tuo valore
    [SerializeField] private float transitionDuration = 1.0f;  // quanto ci mette a raggiungere il target

    private Coroutine rainRoutine;

    public void SetRainIntensityFromNetwork(float rawValue)
    {
        float clamped = Mathf.Clamp(rawValue, 0f, maxRateOverTime);

        if (rainRoutine != null)
            StopCoroutine(rainRoutine);

        rainRoutine = StartCoroutine(TransitionRain(clamped, transitionDuration));
    }

    private IEnumerator TransitionRain(float targetRate, float duration)
    {
        // emission
        var emission = rainParticleSystem.emission;
        float startRate = emission.rateOverTime.constant;
        // audio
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