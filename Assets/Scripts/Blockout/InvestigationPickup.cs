using UnityEngine;

/// <summary>Hands items to the player the first time the spot of the same object is examined.</summary>
[RequireComponent(typeof(InvestigationSpot))]
public sealed class InvestigationPickup : MonoBehaviour
{
    public string[] items;
    [TextArea(2, 8)] public string pickupText;
    [TextArea(2, 6)] public string emptyText = "Burada alacak başka bir şey kalmadı.";

    public bool Taken { get; private set; }

    public void Take(FactoryInvestigationLevel level, FactoryAdventureSystem inventory)
    {
        var spot = GetComponent<InvestigationSpot>();
        level.player.Stop();
        if (Taken) { inventory.ShowObservation(spot.title, emptyText, true); return; }
        Taken = true;
        FactoryWorldItems.Instance?.Refresh();
        foreach (var item in items) inventory.AddInvestigationDocument(item);
        level.RecordEvidence(spot.evidenceId, spot.title, spot.description);
        inventory.ShowObservation(spot.title, pickupText, true);
    }
}
