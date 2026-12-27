using UnityEngine;

/// <summary>Environmental clues that become readable only after their physical prerequisite.</summary>
public sealed class InvestigationChapterEvidence : MonoBehaviour
{
    public string prerequisite, lockedText, observation, evidenceId, evidenceTitle, rewardItem;
    public void Examine(FactoryInvestigationLevel level,FactoryAdventureSystem inventory)
    {
        var spot=GetComponent<InvestigationSpot>();level.player.Stop();
        if(!string.IsNullOrEmpty(prerequisite)&&!level.HasEvidence(prerequisite))
        {inventory.ShowObservation(spot,lockedText);return;}
        level.RecordEvidence(evidenceId,evidenceTitle,observation);
        if(!string.IsNullOrEmpty(rewardItem))inventory.AddInvestigationDocument(rewardItem);
        inventory.ShowObservation(spot,observation);
    }
}
