using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

public class FlashManager : MonoBehaviour
{
    [Header("Refs")]
    [SerializeField] private Volume skyAndFogVolume;   // Volume globale con override Exposure (HDRP)
    [SerializeField] private AudioSource flashSound;   // opzionale

    [Header("Flash")]
    [SerializeField] private float flashDuration = 5.0f; // durata lampo
    [SerializeField] private float flashValue    = 5.0f;  // valore di Exposure durante il lampo

    private Exposure exposureComponent;
    private Coroutine flashRoutine;

    void Awake()
    {
        if (skyAndFogVolume != null &&
            skyAndFogVolume.profile != null &&
            skyAndFogVolume.profile.TryGet(out exposureComponent) &&
            exposureComponent != null)
        {
            // ok
        }
        else
        {
            exposureComponent = null;
            Debug.LogWarning("[FlashManager] Exposure NON trovato. Assicurati che il Volume abbia un override 'Exposure' (HDRP).");
        }
    }

    /// <summary>
    /// Chiamalo quando il toggle web manda true. Produce un singolo flash e basta.
    /// Ignora 'false' (non serve).
    /// </summary>
    public void SetFlashEnabledFromNetwork(bool enabled)
    {
        if (!enabled) return;          // ignoriamo OFF
        TriggerFlashOnce();            // un solo lampo
    }

    /// <summary>
    /// Esegue un singolo flash (se non già in corso).
    /// </summary>
    public void TriggerFlashOnce()
    {
        if (exposureComponent == null) return;
        if (flashRoutine != null) return;      // se sta già lampando, ignora
        flashRoutine = StartCoroutine(FlashOnce());
    }

    private IEnumerator FlashOnce()
    {
        float original = exposureComponent.fixedExposure.value;

        if (flashSound != null) flashSound.Play();

        exposureComponent.fixedExposure.value = flashValue;
        yield return new WaitForSeconds(flashDuration);
        exposureComponent.fixedExposure.value = original;

        flashRoutine = null;
    }
}