using UnityEngine;

/// <summary>
/// One continuous orthographic camera for the factory, with room-specific framing
/// and player follow in the hall. Doorway crossings only change the target shot.
/// </summary>
[DefaultExecutionOrder(-40)]
public sealed class InvestigationReworkRoomCamera : MonoBehaviour
{
    private FactoryInvestigationLevel level;
    private InvestigationRoom activeRoom;
    private Vector3 followOffset;
    private Quaternion followRotation;
    private float followDistance;
    private Vector3 focus;
    private Vector3 focusVelocity;
    private float sizeVelocity;

    public string ActiveRoomId => activeRoom != null ? activeRoom.roomId : string.Empty;

    public void Initialize(FactoryInvestigationLevel target)
    {
        level = target;
        Camera camera = level.sceneCamera;
        followRotation = camera.transform.rotation;
        followOffset = camera.transform.position - level.player.transform.position;
        followDistance = followOffset.magnitude;
        TakeControl();
    }

    private void OnEnable()
    {
        if (level != null) TakeControl();
    }

    private void TakeControl()
    {
        Camera camera = level.sceneCamera;
        camera.orthographic = true;
        focus = camera.transform.position + camera.transform.forward * followDistance;
        focusVelocity = Vector3.zero;
        sizeVelocity = 0f;
        activeRoom = null;
        level.SetCameraOverride(true);
    }

    private void LateUpdate()
    {
        if (level == null || level.sceneCamera == null || level.player == null) return;
        Camera camera = level.sceneCamera;
        Vector3 player = level.player.transform.position;
        activeRoom = ResolveInterior(player);

        Vector3 targetFocus = player;
        Quaternion targetRotation = followRotation;
        float targetSize = level.FollowCameraZoom;
        if (level.ChapterMenu != null && level.ChapterMenu.EntranceView)
        {
            level.ChapterMenu.GetEntranceShot(out targetFocus, out targetRotation, out targetSize);
        }
        else if (activeRoom != null)
        {
            Profile(activeRoom.roomId, out float yaw, out float pitch);
            Quaternion roomRotation = Quaternion.Euler(pitch, yaw, 0f);
            // Keep the map's orientation familiar during crossings between opposing rooms.
            targetRotation = roomRotation;
            targetSize = FrameRoom(activeRoom, targetRotation, Mathf.Max(.5f, camera.aspect), out targetFocus);
            if(activeRoom.roomId=="R10"){targetSize=Mathf.Min(targetSize,12.5f);targetFocus.z=Mathf.Clamp(player.z,activeRoom.footprint.yMin+8,activeRoom.footprint.yMax-8);}
        }
        else if (!level.BlocksWorldInput && InvestigationInput.HasPointer)
        {
            level.AdjustFollowCameraZoom(InvestigationInput.ScrollSteps);
            targetSize = level.FollowCameraZoom;
        }

        // Smooth the point of interest and the viewing angle together, so the view
        // rotates around the play area instead of swinging the camera away from it.
        float dt = Time.unscaledDeltaTime;
        if (dt <= 0f) return;
        focus = Vector3.SmoothDamp(focus, targetFocus, ref focusVelocity, .30f, Mathf.Infinity, dt);
        Quaternion rotation = Quaternion.Slerp(camera.transform.rotation, targetRotation,
            1f - Mathf.Exp(-4.5f * dt));
        camera.transform.SetPositionAndRotation(focus - rotation * Vector3.forward * followDistance, rotation);
        camera.orthographicSize = Mathf.SmoothDamp(camera.orthographicSize, targetSize,
            ref sizeVelocity, .34f, Mathf.Infinity, dt);
    }

    public void SnapEntranceView()
    {
        if (level == null || level.ChapterMenu == null || level.sceneCamera == null) return;
        level.ChapterMenu.GetEntranceShot(out focus, out Quaternion rotation, out float size);
        focusVelocity = Vector3.zero; sizeVelocity = 0f;
        level.sceneCamera.transform.SetPositionAndRotation(focus - rotation * Vector3.forward * followDistance, rotation);
        level.sceneCamera.orthographicSize = size;
    }
    private InvestigationRoom ResolveInterior(Vector3 player)
    {
        if (level.currentFloor != 0) return null;
        Vector2 point = new Vector2(player.x, player.z);
        // Hysteresis keeps a doorway from repeatedly changing camera targets.
        if (activeRoom != null && WithMargin(activeRoom.footprint, .45f).Contains(point))
            return activeRoom;

        foreach (var room in level.rooms)
        {
            if (room == null || room.floor != 0 || !IsPeripheralRoom(room.roomId)) continue;
            if (WithMargin(room.footprint, -.35f).Contains(point)) return room;
        }
        return null;
    }

    private static bool IsPeripheralRoom(string roomId)
    {
        return roomId != null && roomId.Length == 3 && roomId[0] == 'R' &&
            int.TryParse(roomId.Substring(1), out int number) && number >= 1 && number <= 12;
    }

    private static Rect WithMargin(Rect bounds, float amount)
    {
        return new Rect(bounds.x - amount, bounds.y - amount,
            Mathf.Max(.1f, bounds.width + 2 * amount), Mathf.Max(.1f, bounds.height + 2 * amount));
    }

    private static void Profile(string roomId, out float yaw, out float pitch)
    {
        pitch = 46f;
        switch (roomId)
        {
            case "R01": yaw = -28f; pitch = 46f; break;
            case "R02": yaw = -32f; break;
            case "R03": yaw = 28f; pitch = 48f; break;
            case "R04": yaw = -40f; break;
            case "R05": yaw = 34f; break;
            case "R06": yaw = -35f; pitch = 46f; break;
            case "R07": yaw = 35f; pitch = 46f; break;
            case "R08": yaw = 28f; pitch = 46f; break;
            case "R09": yaw = 32f; pitch = 46f; break;
            case "R10": yaw = 32f; pitch = 48f; break;
            case "R11": yaw = 145f; pitch = 48f; break;
            case "R12": yaw = 145f; pitch = 50f; break;
            default: yaw = 35f; break;
        }
    }

    private static float FrameRoom(InvestigationRoom room, Quaternion rotation, float aspect, out Vector3 centre)
    {
        float y = room.floor * FactoryInvestigationLevel.FloorHeight;
        centre = new Vector3(room.footprint.center.x, y + .9f, room.footprint.center.y);
        Rect bounds = WithMargin(room.footprint, 1.6f);
        Quaternion inverse = Quaternion.Inverse(rotation);
        float size = 0f;

        // Fit the entire room, doorway and NPC height to the orthographic view.
        for (int x = 0; x < 2; x++)
        for (int z = 0; z < 2; z++)
        for (int h = 0; h < 2; h++)
        {
            Vector3 corner = new Vector3(x == 0 ? bounds.xMin : bounds.xMax,
                y + h * 2.6f, z == 0 ? bounds.yMin : bounds.yMax);
            Vector3 local = inverse * (corner - centre);
            size = Mathf.Max(size, Mathf.Max(Mathf.Abs(local.y), Mathf.Abs(local.x) / aspect));
        }
        return Mathf.Max(8f, size / .88f);
    }

    private void OnDisable()
    {
        if (level == null || level.sceneCamera == null || level.player == null) return;
        Camera camera = level.sceneCamera;
        camera.transform.SetPositionAndRotation(level.player.transform.position + followOffset, followRotation);
        camera.orthographicSize = level.FollowCameraZoom;
        level.SetCameraOverride(false);
    }
}
