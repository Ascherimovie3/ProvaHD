using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using System.Collections;

public class ExposureManager : MonoBehaviour
{
    [SerializeField] private Volume skyAndFogVolume;
    private Exposure exposureComponent;

    void Start()
    {
        if (skyAndFogVolume.profile.TryGet(out exposureComponent) && exposureComponent != null)
        {
            Debug.Log("Exposure component trovato.");
        }
        else
        {
            Debug.LogWarning("Exposure component non trovato.");
        }
    }

    public void SetExposureFromNetwork(float exposureValue)
    {
        if (exposureComponent == null || exposureComponent.mode.value != ExposureMode.Fixed)
        {
            Debug.LogWarning("Exposure non disponibile o non in modalità Fixed.");
            return;
        }

        StartCoroutine(TransitionExposure(exposureValue, 5f));
    }

    private IEnumerator TransitionExposure(float target, float duration)
    {
        float start = exposureComponent.fixedExposure.value;
        float time = 0f;

        while (time < duration)
        {
            exposureComponent.fixedExposure.value = Mathf.Lerp(start, target, time / duration);
            time += Time.deltaTime;
            yield return null;
        }

        exposureComponent.fixedExposure.value = target;
        Debug.Log($"Exposure aggiornato a {target}");
    }
}