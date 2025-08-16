using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using System.Collections;

public class ExposureManager : MonoBehaviour
{
    [SerializeField] private Volume skyAndFogVolume;
    private Exposure exposureComponent;
    private Coroutine exposureRoutine;

    void Start()
    {
        if (skyAndFogVolume != null &&
            skyAndFogVolume.profile.TryGet(out exposureComponent) &&
            exposureComponent != null)
        {
            // Assicurati che l'override sia attivo
            exposureComponent.fixedExposure.overrideState = true;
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

        Debug.Log($"Invocato! target={exposureValue}");

        if (exposureRoutine != null)
            StopCoroutine(exposureRoutine);

        exposureRoutine = StartCoroutine(TransitionExposure(exposureValue, 5f));
    }

    private IEnumerator TransitionExposure(float target, float duration)
    {
        float start = exposureComponent.fixedExposure.value;
        float time = 0f;
        Debug.Log("Prima del while..");

        while (time < duration)
        {
            exposureComponent.fixedExposure.value = Mathf.Lerp(start, target, time / duration);
            time += Time.deltaTime;
            // Debug.Log("Durante il while..");
            yield return null;
        }

        exposureComponent.fixedExposure.value = target;
        exposureRoutine = null;
        Debug.Log($"Exposure aggiornato a {target}");
    }
}