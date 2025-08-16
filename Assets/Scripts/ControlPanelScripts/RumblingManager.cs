using UnityEngine;

public class RumblingManager : MonoBehaviour
{
    [Header("Audio")]
    [SerializeField] private AudioSource rumblingAudio; // Assegna l'AudioSource in Inspector

    /// <summary>
    /// Attiva o disattiva il suono di rumbling.
    /// Chiamato dal WebSocket (param: "rumbling", value: "true"/"false").
    /// </summary>
    public void SetRumblingActive(bool isActive)
    {
        if (rumblingAudio == null)
        {
            Debug.LogWarning("Rumbling AudioSource non assegnato!");
            return;
        }

        if (isActive)
        {
            if (!rumblingAudio.isPlaying)
            {
                rumblingAudio.Play();
                Debug.Log("Rumbling audio avviato.");
            }
        }
        else
        {
            if (rumblingAudio.isPlaying)
            {
                rumblingAudio.Stop();
                Debug.Log("Rumbling audio fermato.");
            }
        }
    }
}