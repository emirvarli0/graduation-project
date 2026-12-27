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
        var level = FactoryInvestigationLevel.Instance;
        if (level != null && level.TryUseSelectedItem(this)) return;
        var inventory = FactoryAdventureSystem.Instance;
        if (level != null && inventory != null)
        {
            var pickup = GetComponent<InvestigationPickup>();
            if (pickup != null) { pickup.Take(level, inventory); return; }
            var valves = GetComponent<InvestigationValvePuzzle>();
            if (valves != null) { valves.Open(level, inventory); return; }
            var use = GetComponent<InvestigationItemUse>();
            if (use != null && use.Used) { level.player.Stop(); inventory.ShowObservation(this, use.alreadyUsedText); return; }
        }
        if (originalInteraction != null) { originalInteraction.Interact(); return; }
        if (FactoryInvestigationLevel.Instance != null)
            FactoryInvestigationLevel.Instance.Interact(this);
    }
}
