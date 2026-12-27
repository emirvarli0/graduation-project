using UnityEngine;
using UnityEngine.Events;

/// <summary>Lets an inventory item be used on the InvestigationSpot of the same object.</summary>
[RequireComponent(typeof(InvestigationSpot))]
public sealed class InvestigationItemUse : MonoBehaviour
{
    [Tooltip("Exact inventory item name, for example: İngiliz anahtarı")]
    public string requiredItem;
    [Tooltip("Remove the item from the inventory after a successful use.")]
    public bool consumeItem;
    [Tooltip("Optional evidence that must be recorded before the item works here.")]
    public string requiredEvidence;
    [TextArea(2, 6)] public string notReadyText = "Bunu yapmadan önce biraz daha araştırmalıyım.";
    [TextArea(2, 6)] public string successText;
    [TextArea(2, 6)] public string alreadyUsedText = "Burada işim bitti.";
    [Header("Result")]
    public string evidenceId;
    public string evidenceTitle;
    public string rewardItem;
    public UnityEvent onUsed;

    public bool Used { get; private set; }

    public void Use(string item, FactoryInvestigationLevel level, FactoryAdventureSystem inventory)
    {
        // Passing the spot lets a witness answer with their own portrait.
        var spot = GetComponent<InvestigationSpot>();
        string title = spot.title;
        if (Used) { inventory.ShowObservation(spot, alreadyUsedText); return; }
        if (item != requiredItem) { level.ShowToast(item + " burada işe yaramaz."); return; }
        if (!string.IsNullOrEmpty(requiredEvidence) && !level.HasEvidence(requiredEvidence))
        {
            inventory.ShowObservation(spot, notReadyText);
            return;
        }

        Used = true;
        if (consumeItem) inventory.RemoveInvestigationItem(item);
        inventory.ClearSelection();
        level.RecordEvidence(evidenceId, string.IsNullOrEmpty(evidenceTitle) ? title : evidenceTitle, successText);
        if (!string.IsNullOrEmpty(rewardItem)) inventory.AddInvestigationDocument(rewardItem);
        if (!string.IsNullOrEmpty(successText)) inventory.ShowObservation(spot, successText);
        onUsed?.Invoke();
    }
}
