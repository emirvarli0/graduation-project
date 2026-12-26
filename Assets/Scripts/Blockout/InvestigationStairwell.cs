using UnityEngine;

/// <summary>Keep the visible staircase across a cutaway floor transition; colliders stay active.</summary>
public sealed class InvestigationStairwell : MonoBehaviour
{
    public int lowerFloor;
    private Renderer[] parts;

    public void ShowFor(int floor)
    {
        if (parts == null) parts = GetComponentsInChildren<Renderer>(true);
        bool visible = floor == lowerFloor || floor == lowerFloor + 1;
        foreach (var part in parts) part.enabled = visible;
    }
}
