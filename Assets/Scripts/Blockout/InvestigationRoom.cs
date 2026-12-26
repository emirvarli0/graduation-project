using UnityEngine;

/// <summary>Room bounds and reserved encounter space, also used by the in-game floor plan.</summary>
public sealed class InvestigationRoom : MonoBehaviour
{
    public string roomId;
    public string displayName;
    [Range(-1, 1)] public int floor;
    public Rect footprint;
    [TextArea] public string designPurpose;
    public Transform[] puzzleAnchors;
    public Transform[] characterAnchors;

    public bool Contains(Vector3 point)
    {
        return footprint.Contains(new Vector2(point.x, point.z));
    }
}
