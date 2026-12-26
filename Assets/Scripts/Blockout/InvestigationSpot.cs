using UnityEngine;

/// <summary>An authored investigation, conversation or stair destination in the factory.</summary>
public sealed class InvestigationSpot : MonoBehaviour
{
    public enum SpotKind { Evidence, Witness, Puzzle, Stairs }

    public SpotKind kind;
    public string title;
    [TextArea(2, 6)] public string description;
    public string evidenceId;
    public string requiredEvidence;
    [TextArea(2, 6)] public string followup;
    public Transform approach;
    public int destinationFloor;
    public Vector3 destination;
    public BlockoutInteractable originalInteraction;
    public FactoryMaintenanceInvestigation.Action maintenanceAction;

    public void Interact()
    {
        if (originalInteraction != null) { originalInteraction.Interact(); return; }
        if (FactoryInvestigationLevel.Instance != null)
            FactoryInvestigationLevel.Instance.Interact(this);
    }
}
