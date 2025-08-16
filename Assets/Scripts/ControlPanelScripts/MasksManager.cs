// Assets/Scripts/ControlPanelScripts/MasksManager.cs
using UnityEngine;

public class MasksManager : MonoBehaviour
{
    [Header("Doors + Masks")]
    [Tooltip("Tutti i DoorMovement che controllano sportelli e maschere.")]
    [SerializeField] private DoorMovement[] doorMovements;

    private bool isActive = false;

    /// <summary>
    /// ON = apri sportelli + scendi maschere; OFF = rientra maschere + chiudi sportelli.
    /// (Chiamata dal WebSocket)
    /// </summary>
    public void SetMasksActiveFromNetwork(bool active)
    {
        if (doorMovements == null || doorMovements.Length == 0)
        {
            Debug.LogWarning("[MasksManager] Nessun DoorMovement assegnato.");
            return;
        }

        if (active == isActive) return; // evita doppio trigger
        isActive = active;

        if (active)
        {
            foreach (var d in doorMovements)
            {
                if (!d) continue;
                d.StartMoving();
            }
        }
        else
        {
            foreach (var d in doorMovements)
            {
                if (!d) continue;
                d.ReturnMasksAndCloseDoors();
            }
        }
    }
}