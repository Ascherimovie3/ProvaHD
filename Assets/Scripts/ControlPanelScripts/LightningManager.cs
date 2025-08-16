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

    private Coroutine seatbeltRoutine;
    private float[] initialEmissionIntensities;

    void Awake()
    {
        // Cache intensità iniziali (se i materiali hanno già un’emissione diversa dall’impostazione “start”)
        if (emissiveMaterials != null && emissiveMaterials.Length > 0)
        {
            initialEmissionIntensities = new float[emissiveMaterials.Length];
            for (int i = 0; i < emissiveMaterials.Length; i++)
            {
                initialEmissionIntensities[i] = ReadEmissionMultiplier(emissiveMaterials[i], fallback: emissionStartIntensity);
            }
        }

        // All’avvio fulmini spenti (se non diversamente desiderato)
        if (lightningParent) lightningParent.SetActive(false);
        // Porta i materiali allo “start”
        ApplyEmissionToAll(emissionStartIntensity);
    }

    /// <summary>
    /// Chiamato dal WebSocket quando arriva il toggle dall’app.
    /// </summary>
    public void SetLightningEnabledFromNetwork(bool enabled)
    {
        Debug.Log($"[LightningManager] SetLightningEnabledFromNetwork: {enabled}");

        if (enabled)
        {
            // Accendi fulmini
            if (lightningParent) lightningParent.SetActive(true);

            // Avvia (o riavvia) la SeatbeltRoutine
            if (seatbeltRoutine != null) StopCoroutine(seatbeltRoutine);
            seatbeltRoutine = StartCoroutine(SeatbeltRoutine());
        }
        else
        {
            // Spegni fulmini
            if (lightningParent) lightningParent.SetActive(false);

            /* Decidiamo poi quando disattivare la seatbelt routine
            // Ferma routine e ripristina emissione “start” (o valori iniziali)
            if (seatbeltRoutine != null)
            {
                StopCoroutine(seatbeltRoutine);
                seatbeltRoutine = null;
            }

            // Ripristina emissione ad un valore basso/iniziale
            if (initialEmissionIntensities != null && initialEmissionIntensities.Length == emissiveMaterials.Length)
            {
                for (int i = 0; i < emissiveMaterials.Length; i++)
                {
                    ApplyEmission(emissiveMaterials[i], initialEmissionIntensities[i]);
                }
            }
            else
            {
                ApplyEmissionToAll(emissionStartIntensity);
            }*/
        }
    }

    private IEnumerator SeatbeltRoutine()
    {
        // Attesa prima dell’effetto
        yield return new WaitForSeconds(seatbeltDelaySeconds);

        Debug.Log("[LightningManager] SeatbeltRoutine: cambio emissione + suoni");

        if (seatbeltSound) seatbeltSound.Play();

        // “Accendi” i materiali
        ApplyEmissionToAll(emissionTargetIntensity);

        if (seatbeltFastenSound) seatbeltFastenSound.Play();

        seatbeltRoutine = null;
    }

    private void ApplyEmissionToAll(float intensity)
    {
        if (emissiveMaterials == null) return;
        foreach (var mat in emissiveMaterials)
        {
            ApplyEmission(mat, intensity);
        }
    }

    private void ApplyEmission(Material mat, float intensity)
    {
        if (!mat) return;

        // In HDRP l’emissione usa spesso "_EmissiveColor" (Color * intensity).
        // Abilita emissione e imposta color bianco * intensity.
        if (mat.HasProperty("_EmissiveColor"))
        {
            mat.EnableKeyword("_EMISSION");
            var color = Color.white * intensity;
            mat.SetColor("_EmissiveColor", color);

            // In HDRP di solito è utile:
            if (mat.HasProperty("_EmissiveExposureWeight"))
                mat.SetFloat("_EmissiveExposureWeight", 1.0f);
        }
    }

    private float ReadEmissionMultiplier(Material mat, float fallback = 1f)
    {
        if (!mat) return fallback;
        if (mat.HasProperty("_EmissiveColor"))
        {
            // Se già impostato, recupera l’intensità approssimandola al canale R (colore bianco => R=G=B)
            Color c = mat.GetColor("_EmissiveColor");
            return c.maxColorComponent; // ok per “white * intensity”
        }
        return fallback;
    }
}