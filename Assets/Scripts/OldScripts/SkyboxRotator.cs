using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

public class RotateHDRISky : MonoBehaviour
{
    [SerializeField] private Volume skyAndFogVolume;       // Volume con HDRI Sky
    [SerializeField] private float rotationSpeed = 10f;    // °/sec

    private HDRISky hdriSky;
    private float currentRotation; // manteniamo noi lo stato normalizzato [0,360)

    void Start()
    {
        if (!skyAndFogVolume || skyAndFogVolume.profile == null)
        {
            Debug.LogWarning("Volume assente o senza profilo.");
            return;
        }

        if (skyAndFogVolume.profile.TryGet(out hdriSky) && hdriSky != null)
        {
            // Assicuriamoci che l’override sia attivo
            hdriSky.rotation.overrideState = true;

            // Normalizza l’eventuale valore iniziale del profilo
            currentRotation = Mathf.Repeat(hdriSky.rotation.value, 360f);
            hdriSky.rotation.value = currentRotation;

            Debug.Log("HDRI Sky trovato! Rotazione continua abilitata.");
        }
        else
        {
            Debug.LogWarning("HDRI Sky non trovato. Aggiungi l’override HDRI Sky nel Volume.");
        }
    }

    void Update()
    {
        if (hdriSky == null) return;

        // Avanza e resta in [0,360)
        currentRotation = Mathf.Repeat(currentRotation + rotationSpeed * Time.deltaTime, 360f);

        // Aggiorna solo se cambia realmente
        if (!Mathf.Approximately(hdriSky.rotation.value, currentRotation))
            hdriSky.rotation.value = currentRotation;

        // Non serve toccare profile.isDirty; HDRP aggiorna il cielo con l’override attivo.
    }
}