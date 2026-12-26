using UnityEngine;

/// <summary>A wall can hide for the camera while retaining its physical boundary and navigation cutout.</summary>
public sealed class InvestigationOccluder : MonoBehaviour
{
    public Renderer[] parts;
    public bool Hidden { get; private set; }
    public void SetHidden(bool hidden)
    {
        Hidden = hidden;
        foreach (var part in parts) if (part != null) part.enabled = !hidden;
    }
}
