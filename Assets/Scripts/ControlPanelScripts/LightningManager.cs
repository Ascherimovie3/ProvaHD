using UnityEngine;
using System.Collections;

public class LightningManager : MonoBehaviour
{
    [Header("Refs")]
    [SerializeField] private GameObject lightningParent;
    [SerializeField] private AudioSource seatbeltSound;
    [SerializeField] private AudioSource seatbeltFastenSound;

    [Header("Emissive Materials (seatbelt visuals, etc.)")]
    [SerializeField] private Material[] emissiveMaterials;
    [SerializeField] private float emissionStartIntensity = 5f;
    [SerializeField] private float emissionTargetIntensity = 5000f;

    [Header("Seatbelt Routine")]
    [SerializeField] private float seatbeltDelaySeconds = 5f;

    [Header("Seatbelt: esegui una sola volta")]
    [SerializeField] private bool runSeatbeltOnlyOnce = true;   // <- configurabile da Inspector
    private bool seatbeltHasRun = false;                        // <- booleano richiesto

    private Coroutine seatbeltRoutine;
    private float[] initialEmissionIntensities;

    void Awake()
    {
        if (emissiveMaterials != null && emissiveMaterials.Length > 0)
        {
            initialEmissionIntensities = new float[emissiveMaterials.Length];
            for (int i = 0; i < emissiveMaterials.Length; i++)
                initialEmissionIntensities[i] = ReadEmissionMultiplier(emissiveMaterials[i], fallback: emissionStartIntensity);
        }

        if (lightningParent) lightningParent.SetActive(false);
        ApplyEmissionToAll(emissionStartIntensity);
    }

    /// <summary>
    /// Chiamato dal RainManager o dal network.
    /// </summary>
    public void SetLightningEnabledFromNetwork(bool enabled)
    {
        Debug.Log($"[LightningManager] SetLightningEnabledFromNetwork: {enabled}");

        if (enabled)
        {
            if (lightningParent) lightningParent.SetActive(true);

            // Avvia la routine una sola volta se richiesto
            if (!(runSeatbeltOnlyOnce && seatbeltHasRun))
            {
                if (seatbeltRoutine != null) StopCoroutine(seatbeltRoutine);
                seatbeltRoutine = StartCoroutine(SeatbeltRoutine());
                seatbeltHasRun = true;
            }
        }
        else
        {
            if (lightningParent) lightningParent.SetActive(false);

            // se vuoi, qui potresti fermare una routine in corso senza resettare il flag:
            // if (seatbeltRoutine != null) { StopCoroutine(seatbeltRoutine); seatbeltRoutine = null; }
            // Non ripristiniamo l’emissione per mantenere lo stato visivo, come nel tuo commento originale.
        }
    }

    private IEnumerator SeatbeltRoutine()
    {
        yield return new WaitForSeconds(seatbeltDelaySeconds);

        Debug.Log("[LightningManager] SeatbeltRoutine: cambio emissione + suoni");

        if (seatbeltSound) seatbeltSound.Play();

        ApplyEmissionToAll(emissionTargetIntensity);

        if (seatbeltFastenSound) seatbeltFastenSound.Play();

        seatbeltRoutine = null;
    }

    private void ApplyEmissionToAll(float intensity)
    {
        if (emissiveMaterials == null) return;
        foreach (var mat in emissiveMaterials) ApplyEmission(mat, intensity);
    }

    private void ApplyEmission(Material mat, float intensity)
    {
        if (!mat) return;

        if (mat.HasProperty("_EmissiveColor"))
        {
            mat.EnableKeyword("_EMISSION");
            var color = Color.white * intensity;
            mat.SetColor("_EmissiveColor", color);

            if (mat.HasProperty("_EmissiveExposureWeight"))
                mat.SetFloat("_EmissiveExposureWeight", 1.0f);
        }
    }

    private float ReadEmissionMultiplier(Material mat, float fallback = 1f)
    {
        if (!mat) return fallback;
        if (mat.HasProperty("_EmissiveColor"))
        {
            Color c = mat.GetColor("_EmissiveColor");
            return c.maxColorComponent;
        }
        return fallback;
    }
}