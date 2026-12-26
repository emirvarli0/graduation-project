using System;
using UnityEngine;

/// <summary>Doorway-driven fixed perspectives with isometric travel between rooms. Never changes player commands.</summary>
[DefaultExecutionOrder(-40)]
public sealed class InvestigationRoomCameraController : MonoBehaviour
{
    [Serializable]
    public sealed class Shot
    {
        public string name;
        public Vector3 position;
        public Vector3 lookAt;
        public float fieldOfView = 54;
        public int band; // 0: doorway, 1: room interior, 2: authored evidence composition
        public Quaternion Rotation => Quaternion.LookRotation(lookAt - position, Vector3.up);
    }

    [Serializable]
    public sealed class RoomView
    {
        public InvestigationRoom room;
        public Vector3 doorway;
        public float inwardSign;
        public Shot[] shots;
        public GameObject interior;
        public bool hasEvidenceShot;
        public Vector3 evidenceCenter;
        public float Depth(Vector3 point) => (point.z - doorway.z) * inwardSign;
    }

    public FactoryInvestigationLevel level;
    public RoomView[] rooms;
    public GameObject[] perspectiveMutedObjects;
    public bool baselineOrthographic = true;
    public float baselineSize = 15.5f, baselineFov = 60, baselineNearClip = .3f;
    public Vector3 baselineOffset = new Vector3(-17, 25, -22);
    public Quaternion baselineRotation = Quaternion.LookRotation(new Vector3(17, -25, 22));
    [Min(0)] public float doorwayEnterDistance = .65f;
    [Min(0)] public float doorwayExitDistance = 1.65f;
    public int ActiveRoomIndex { get; private set; } = -2;
    public int ActiveShotIndex { get; private set; } = -1;
    public int TransitionCount { get; private set; }
    public RoomView ActiveRoom => ActiveRoomIndex >= 0 ? rooms[ActiveRoomIndex] : null;
    private bool[] originalObjectStates;
    private int band;
    private float followSize;

    private void Awake()
    {
        followSize = baselineSize;
        originalObjectStates = new bool[perspectiveMutedObjects.Length];
        for (int i = 0; i < originalObjectStates.Length; i++)
            originalObjectStates[i] = perspectiveMutedObjects[i] != null && perspectiveMutedObjects[i].activeSelf;
    }

    private void LateUpdate() => RefreshCamera();

    public int ResolveRoom(Vector3 point, int floor, int previous)
    {
        if (previous >= 0 && previous < rooms.Length && Contains(rooms[previous], point, floor, doorwayExitDistance)) return previous;
        for (int i = 0; i < rooms.Length; i++)
            if (Contains(rooms[i], point, floor, doorwayEnterDistance)) return i;
        return -1;
    }

    private static bool Contains(RoomView view, Vector3 point, int floor, float outsideDistance)
    {
        if (view.room.floor != floor || Mathf.Abs(point.y - floor * FactoryInvestigationLevel.FloorHeight) > 1.25f) return false;
        if (view.room.Contains(point)) return true;
        float depth = view.Depth(point);
        // Only the actual 3.6m opening extends into the corridor, never the adjacent wall.
        return Mathf.Abs(point.x - view.doorway.x) < 1.7f && depth >= -outsideDistance && depth <= 1;
    }

    public void RefreshCamera()
    {
        if (level == null || rooms == null) return;
        Vector3 player = level.player.transform.position;
        int next = ResolveRoom(player, level.currentFloor, ActiveRoomIndex);
        if (next != ActiveRoomIndex)
        {
            if (ActiveRoomIndex < 0 && next >= 0) followSize = level.sceneCamera.orthographicSize;
            ActiveRoomIndex = next; ActiveShotIndex = -1; band = 0; TransitionCount++;
            UpdateVisuals(next >= 0);
            if (next < 0) RestoreFollowCamera();
        }
        if (next < 0) return;
        var view = rooms[next];
        float depth = view.Depth(player);
        bool evidence = view.hasEvidenceShot && Vector2.Distance(new Vector2(player.x, player.z),
            new Vector2(view.evidenceCenter.x, view.evidenceCenter.z)) < (band == 2 ? 1.65f : 1f);
        band = evidence ? 2 : depth > (band == 0 ? 7.2f : 5.5f) ? 1 : 0;
        int selected = ChooseShot(view, player, band, ActiveShotIndex);
        if (selected != ActiveShotIndex) { ActiveShotIndex = selected; TransitionCount++; }
        ApplyShot(view.shots[selected]);
    }

    public int ChooseShot(RoomView view, Vector3 player, int preferredBand, int previous)
    {
        float aspect = level.sceneCamera.aspect;
        if (previous >= 0 && previous < view.shots.Length && view.shots[previous].band == preferredBand &&
            Fits(view.shots[previous], player, aspect, .045f) && ClearView(view.shots[previous], player) &&
            (preferredBand != 0 || DoorAccessible(view, view.shots[previous], aspect))) return previous;
        for (int i = 0; i < view.shots.Length; i++)
            if (view.shots[i].band == preferredBand && Fits(view.shots[i], player, aspect, .09f) && ClearView(view.shots[i], player) &&
                (preferredBand != 0 || DoorAccessible(view, view.shots[i], aspect))) return i;
        if (preferredBand == 0)
            for (int i = 0; i < view.shots.Length; i++)
                if (Fits(view.shots[i], player, aspect, .055f) && DoorAccessible(view, view.shots[i], aspect)) return i;
        for (int i = 0; i < view.shots.Length; i++)
            if (Fits(view.shots[i], player, aspect, .055f) && ClearView(view.shots[i], player)) return i;
        for (int i = 0; i < view.shots.Length; i++)
            if (Fits(view.shots[i], player, aspect, .055f)) return i;
        // Each room has opposed coverage; validation rejects any walkable point that reaches this fallback.
        return preferredBand == 0 ? 0 : 2;
    }

    private bool ClearView(Shot shot, Vector3 player)
    {
        return ClearRay(shot.position, player + Vector3.up * 1.3f, .4f);
    }

    private bool DoorAccessible(RoomView view, Shot shot, float aspect)
    {
        Vector3 outside = view.doorway - Vector3.forward * view.inwardSign * 2.4f;
        return InFrame(shot, outside, aspect, .025f) && ClearRay(shot.position, outside, .06f, true);
    }

    private bool ClearRay(Vector3 from, Vector3 to, float endMargin, bool blockInteractions = false)
    {
        Vector3 direction = to - from;
        foreach (var hit in Physics.RaycastAll(from, direction.normalized, direction.magnitude - endMargin,
            level.ClickMask, QueryTriggerInteraction.Collide))
        {
            if (hit.collider.isTrigger && (!blockInteractions || hit.collider.GetComponentInParent<InvestigationSpot>() == null)) continue;
            if (hit.collider.GetComponentInParent<InvestigationPlayerController>() != null ||
                hit.collider.GetComponent<InvestigationOccluder>() != null ||
                hit.collider.GetComponent<InvestigationClickThrough>() != null) continue;
            return false;
        }
        return true;
    }

    public static bool Fits(Shot shot, Vector3 player, float aspect, float margin)
    {
        return InFrame(shot, player, aspect, margin) && InFrame(shot, player + Vector3.up * 2.55f, aspect, margin);
    }

    private static bool InFrame(Shot shot, Vector3 point, float aspect, float margin)
    {
        Vector3 local = Quaternion.Inverse(shot.Rotation) * (point - shot.position);
        if (local.z < .15f) return false;
        float halfHeight = local.z * Mathf.Tan(shot.fieldOfView * Mathf.Deg2Rad * .5f);
        float x = .5f + local.x / (2 * halfHeight * aspect), y = .5f + local.y / (2 * halfHeight);
        return x > margin && x < 1 - margin && y > margin && y < 1 - margin;
    }

    private void ApplyShot(Shot shot)
    {
        level.SetCameraOverride(true);
        var camera = level.sceneCamera;
        camera.orthographic = false; camera.fieldOfView = shot.fieldOfView; camera.nearClipPlane = .08f;
        camera.transform.SetPositionAndRotation(shot.position, shot.Rotation);
    }

    private void UpdateVisuals(bool perspective)
    {
        for (int i = 0; i < rooms.Length; i++) if (rooms[i].interior != null) rooms[i].interior.SetActive(i == ActiveRoomIndex);
        for (int i = 0; i < perspectiveMutedObjects.Length; i++)
            if (perspectiveMutedObjects[i] != null) perspectiveMutedObjects[i].SetActive(!perspective && (originalObjectStates == null || originalObjectStates[i]));
    }

    private void RestoreFollowCamera()
    {
        level.SetCameraOverride(false);
        var camera = level.sceneCamera;
        camera.orthographic = baselineOrthographic;
        camera.orthographicSize = followSize > 0 ? followSize : baselineSize;
        camera.fieldOfView = baselineFov; camera.nearClipPlane = baselineNearClip;
        camera.transform.SetPositionAndRotation(level.player.transform.position + baselineOffset, baselineRotation);
    }

    private void OnDisable()
    {
        if (level == null || level.sceneCamera == null) return;
        ActiveRoomIndex = -1; ActiveShotIndex = -1;
        UpdateVisuals(false); RestoreFollowCamera();
    }
}
