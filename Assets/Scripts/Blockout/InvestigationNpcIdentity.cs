using UnityEngine;

/// <summary>Lives on the interaction root; replacement models belong exclusively under Visual.</summary>
[DisallowMultipleComponent]
public sealed class InvestigationNpcIdentity : MonoBehaviour
{
    public InvestigationNpcDefinition definition;
    public Transform visualRoot;
    public InvestigationSpot interaction;
    public string StableId => definition != null ? definition.npcId : string.Empty;
}
