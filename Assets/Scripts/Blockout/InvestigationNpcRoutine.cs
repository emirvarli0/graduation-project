using UnityEngine;
using UnityEngine.AI;
using Activity = InvestigationNpcRig.Activity;

/// <summary>Work stations, authored tasks and interruptible conversations for the Chapter One cast.</summary>
[DisallowMultipleComponent]
public sealed class InvestigationNpcRoutine : MonoBehaviour
{
    public enum State { Work, Patrol, Awareness, AwaitPlayer, Dialogue, Resume, ScriptedTravel }
    public State CurrentState { get; private set; } = State.Work;

    private struct WorkPoint
    {
        public Vector3 position, lookAt, seatPosition;
        public float dwell;
        public Activity activity;
        public bool hasSeat, crouch;

        public WorkPoint(Vector3 position, Vector3 lookAt, float dwell, Activity activity,
            Vector3? seat = null, bool crouch = false)
        {
            this.position = position; this.lookAt = lookAt; this.dwell = dwell; this.activity = activity;
            hasSeat = seat.HasValue; seatPosition = seat ?? position; this.crouch = crouch;
        }
    }

    private FactoryInvestigationLevel level;
    private InvestigationNpcIdentity identity;
    private InvestigationSupervisorDistraction supervisor;
    private InvestigationRoom workplace;
    private WorkPoint[] points;
    private WorkPoint station;
    private int pointIndex = -1, currentCorner;
    private Vector3[] pathCorners;
    private float workUntil, attentionUntil, nextAwareness, dialogueHoldUntil, resumeUntil;
    private float speed = 1.4f, movementSpeed, seatMotion, crouchMotion;
    private InvestigationNpcRig rig;
    private float visualYaw, visualYawVelocity, bodyYawVelocity, turnRemaining;
    private Vector3 visualBasePosition;
    private Quaternion visualBaseRotation;
    private CapsuleCollider interactionCollider;
    private Vector3 colliderCentre;
    private float colliderHeight;
    private bool configured, started, canteenPlan, advanceAfterStand;
    private Transform nurseChair;
    private NavMeshObstacle footprint;
    private Vector3 footprintCentre, footprintSize;
    private const float BodyRadius = .52f;
    private static readonly float[] approachAngles = { 0, 45, -45, 90, -90, 135, -135, 180 };

    public bool ReadyForDialogue => CurrentState == State.AwaitPlayer && IsStanding &&
        (identity.visualRoot == null || Quaternion.Angle(identity.visualRoot.localRotation,
            Facing(level.player.transform.position)) < 13f);
    private bool IsStanding => seatMotion < .015f && crouchMotion < .015f;

    public void Initialize(FactoryInvestigationLevel owner, InvestigationNpcIdentity npc)
    {
        level = owner;
        identity = npc;
        supervisor = npc.GetComponent<InvestigationSupervisorDistraction>();
        if (npc.visualRoot != null)
        {
            visualBasePosition = npc.visualRoot.localPosition;
            visualBaseRotation = npc.visualRoot.localRotation;
        }
        interactionCollider = npc.GetComponent<CapsuleCollider>();
        if (interactionCollider != null)
        {
            colliderCentre = interactionCollider.center;
            colliderHeight = interactionCollider.height;
        }
        if (npc.StableId == "NPC_MEDIC") nurseChair = EnsureNurseChair();
        rig = new InvestigationNpcRig(npc);
        var floor = new GameObject("Floor footprint");
        floor.transform.SetParent(npc.transform, false);
        footprint = floor.AddComponent<NavMeshObstacle>();
        footprint.shape = NavMeshObstacleShape.Box;
        footprint.carving = false;
        footprint.carveOnlyStationary = false;
        configured = true;
    }

    private InvestigationRoom FindRoom(string roomId)
    {
        foreach (var room in level.rooms)
            if (room != null && room.roomId == roomId) return room;
        return null;
    }

    // Match the authored factory furniture and parent the chair to the infirmary furniture group.
    // This also supports the existing scene before the next editor rebuild.
    private Transform EnsureNurseChair()
    {
        InvestigationRoom room = FindRoom("R08");
        if (room == null) return null;
        Transform furniture = room.transform.Find("01 / MOBİLYA");
        if (furniture == null) furniture = room.transform;
        foreach (var child in furniture.GetComponentsInChildren<Transform>(true))
            if (child.name == "Hemşire sandalyesi") return child;

        Transform template = null;
        foreach (var child in level.GetComponentsInChildren<Transform>(true))
            if (child.name == "Worn chair") { template = child; break; }
        if (template == null) return null;
        var chair = Instantiate(template.gameObject, furniture).transform;
        chair.name = "Hemşire sandalyesi";
        chair.SetPositionAndRotation(new Vector3(18.85f, 0, 26.7f), Quaternion.identity);
        foreach (var child in chair.GetComponentsInChildren<Transform>(true)) child.gameObject.layer = room.gameObject.layer;
        var obstacle = chair.gameObject.AddComponent<NavMeshObstacle>();
        obstacle.shape = NavMeshObstacleShape.Box;
        obstacle.center = new Vector3(0, .6f, 0);
        obstacle.size = new Vector3(.95f, 1.2f, .95f);
        obstacle.carving = true;
        return chair;
    }

    private void ConfigureWorkplace()
    {
        Vector3 home = transform.position;
        float y = home.y;
        pointIndex = -1;
        pathCorners = null;
        movementSpeed = 0f;
        advanceAfterStand = false;
        if (identity.StableId == "NPC_SUPERVISOR")
        {
            canteenPlan = supervisor != null && supervisor.Solved;
            workplace = FindRoom(canteenPlan ? "R04" : "R13");
            points = canteenPlan ? new[]
            {
                // The bench is entered from the aisle, so he sits with his back to the table.
                new WorkPoint(new Vector3(-28.7f, y, 9.29f), new Vector3(-28.7f, y, 6.5f), 60f,
                    Activity.TeaBreak, new Vector3(-28.7f, y, 10.58f))
            } : new[] { new WorkPoint(home, home + transform.forward, 60f, Activity.GuardLedger) };
        }
        else if (identity.StableId == "NPC_MEDIC")
        {
            workplace = FindRoom("R08");
            speed = 1.35f;
            // Just in front of the backrest, which leaves room for the tail.
            Vector3 seat = nurseChair != null ? nurseChair.position + Vector3.back * .06f : new Vector3(18.85f, y, 26.64f);
            Vector3 standing = seat + Vector3.back * 1.17f;
            points = new[]
            {
                new WorkPoint(standing, new Vector3(18.85f, y, 22.2f), 48f, Activity.Records,
                    nurseChair != null ? seat : (Vector3?)null),
                new WorkPoint(new Vector3(13.8f, y, 24.7f), new Vector3(13.8f, y, 27.8f), 16f, Activity.PatientCheck)
            };
        }
        else
        {
            workplace = FindRoom("R12");
            speed = 1.05f;
            points = new[]
            {
                new WorkPoint(new Vector3(5.05f, y, -21.8f), new Vector3(6.25f, y, -21.8f), 34f, Activity.PanelCheck, crouch: true),
                new WorkPoint(new Vector3(-1.6f, y, -25.9f), new Vector3(-1.6f, y, -28.4f), 26f, Activity.BoilerCheck)
            };
        }
        station = new WorkPoint(home, home + transform.forward, 20f,
            identity.StableId == "NPC_MEDIC" ? Activity.PatientCheck :
            identity.StableId == "NPC_TECHNICIAN" ? Activity.BoilerCheck : Activity.GuardLedger);
        CurrentState = State.Work;
        BeginStation(false);
    }

    private void Update()
    {
        if (!configured || identity == null || level == null || level.player == null) return;
        if (!started) { ConfigureWorkplace(); started = true; }
        Vector3 player = level.player.transform.position;
        if (supervisor != null && supervisor.Walking)
        {
            pathCorners = null;
            CurrentState = State.ScriptedTravel;
            bool speaking = FactoryAdventureSystem.PanelOpen;
            AnimateVisual(!speaking, speaking ? player : transform.position + transform.forward);
            return;
        }
        if (supervisor != null && (supervisor.Solved != canteenPlan || CurrentState == State.ScriptedTravel))
            ConfigureWorkplace();

        switch (CurrentState)
        {
            case State.Patrol:
                AdvancePatrol();
                break;
            case State.Work:
                AnimateVisual(false, station.lookAt);
                if ((points != null && points.Length > 1 || pointIndex < 0) && Time.time >= workUntil)
                {
                    advanceAfterStand = true;
                    CurrentState = State.Resume;
                    resumeUntil = Time.time + .12f;
                }
                else if (!station.hasSeat && !station.crouch && Time.time >= nextAwareness && PlayerNearby(player))
                {
                    CurrentState = State.Awareness;
                    attentionUntil = Time.time + 1.3f;
                    nextAwareness = Time.time + 15f;
                }
                break;
            case State.Awareness:
                AnimateVisual(false, player);
                if (Time.time >= attentionUntil) CurrentState = State.Work;
                break;
            case State.AwaitPlayer:
                AnimateVisual(false, IsStanding ? player : station.lookAt);
                if (!level.player.IsApproaching(identity.interaction)) CancelApproach();
                break;
            case State.Dialogue:
                AnimateVisual(false, player);
                if (!level.PanelOpen && Time.time >= dialogueHoldUntil)
                {
                    advanceAfterStand = false;
                    CurrentState = State.Resume;
                    resumeUntil = Time.time + .55f;
                }
                break;
            case State.Resume:
                AnimateVisual(false, station.lookAt);
                if (IsStanding && Time.time >= resumeUntil) BeginStation(!advanceAfterStand);
                break;
        }
    }

    /// <summary>Looks at the player for a moment, unless he is busy with something else.</summary>
    internal void Notice()
    {
        if (CurrentState != State.Work && CurrentState != State.Awareness) return;
        CurrentState = State.Awareness;
        attentionUntil = Time.time + 2.2f;
        nextAwareness = Time.time + 15f;
    }

    private bool PlayerNearby(Vector3 player)
    {
        return level.currentFloor == 0 && PlanarDistance(player, transform.position) < 3.2f &&
            (workplace == null || workplace.Contains(player));
    }

    private static float PlanarDistance(Vector3 a, Vector3 b)
    {
        return Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z));
    }

    private void BeginStation(bool resumeCurrent)
    {
        if (points == null || points.Length == 0 || workplace == null) { StartWork(); return; }
        int first = resumeCurrent && pointIndex >= 0 ? pointIndex : (pointIndex + 1) % points.Length;
        for (int attempt = 0; attempt < points.Length; attempt++)
        {
            int index = (first + attempt) % points.Length;
            WorkPoint candidate = points[index];
            if (LeavePanelToPlayer(candidate)) continue;
            if (PlanarDistance(transform.position, candidate.position) < .35f)
            {
                station = candidate;
                pointIndex = index;
                StartWork();
                return;
            }
            if (!TryRoutinePath(candidate.position, out Vector3[] corners)) continue;
            candidate.position = corners[corners.Length - 1];
            points[index] = candidate;
            station = candidate;
            pointIndex = index;
            pathCorners = corners;
            currentCorner = 0;
            movementSpeed = 0f;
            CurrentState = State.Patrol;
            return;
        }
        if (PlanarDistance(transform.position, station.position) > .8f)
        {
            station = new WorkPoint(transform.position, transform.position + transform.forward, 12f, Activity.None);
            pointIndex = -1;
        }
        StartWork();
    }

    // The valve panel is a puzzle the player solves: Ziya keeps to the boiler until the steam is on,
    // and afterwards still never walks up behind a player who is standing at it.
    private bool LeavePanelToPlayer(WorkPoint point)
    {
        return point.activity == Activity.PanelCheck &&
            (!level.HasEvidence("showers-steam") || PlanarDistance(level.player.transform.position, point.position) < 4f);
    }

    private void StartWork()
    {
        pathCorners = null;
        movementSpeed = 0f;
        CurrentState = State.Work;
        workUntil = Time.time + station.dwell;
    }

    private bool TryRoutinePath(Vector3 target, out Vector3[] corners)
    {
        corners = null;
        if (!NavMesh.SamplePosition(transform.position, out NavMeshHit source, 1.2f, NavMesh.AllAreas) ||
            !NavMesh.SamplePosition(target, out NavMeshHit destination, .75f, NavMesh.AllAreas)) return false;
        if (!workplace.Contains(destination.position) || Mathf.Abs(destination.position.y - transform.position.y) > .5f ||
            Mathf.Abs(source.position.y - transform.position.y) > .5f) return false;
        var path = new NavMeshPath();
        if (!NavMesh.CalculatePath(source.position, destination.position, NavMesh.AllAreas, path) ||
            path.status != NavMeshPathStatus.PathComplete || path.corners.Length < 2) return false;
        float length = 0f;
        Vector3 previous = transform.position;
        foreach (Vector3 corner in path.corners)
        {
            if (!workplace.Contains(corner) || Mathf.Abs(corner.y - transform.position.y) > .5f) return false;
            length += PlanarDistance(previous, corner);
            previous = corner;
        }
        if (length > 20f) return false;
        corners = path.corners;
        return true;
    }

    private void AdvancePatrol()
    {
        if (pathCorners == null || currentCorner >= pathCorners.Length) { StartWork(); return; }
        Vector3 target = pathCorners[currentCorner];
        target.y = transform.position.y;
        Vector3 direction = target - transform.position;
        float distance = direction.magnitude;
        if (distance < .08f) { currentCorner++; return; }
        Vector3 toPlayer = level.player.transform.position - transform.position;
        toPlayer.y = 0;
        if (level.currentFloor == 0 && toPlayer.magnitude < 1.45f && Vector3.Dot(direction.normalized, toPlayer.normalized) > .15f)
        {
            movementSpeed = 0f;
            AnimateVisual(false, level.player.transform.position);
            return;
        }
        FoldVisualYaw();
        turnRemaining = TurnAlongPath(transform, pathCorners, currentCorner, ref bodyYawVelocity);
        movementSpeed = Mathf.MoveTowards(movementSpeed,
            PathSpeed(speed, turnRemaining, distance, currentCorner == pathCorners.Length - 1), Time.deltaTime * 2.8f);
        transform.position = Vector3.MoveTowards(transform.position, target, movementSpeed * Time.deltaTime);
    }

    /// <summary>Eases the body toward its route, looking into the next bend early. Returns the angle still to turn.</summary>
    internal static float TurnAlongPath(Transform body, Vector3[] corners, int index, ref float velocity)
    {
        Vector3 heading = corners[index] - body.position;
        heading.y = 0f;
        float distance = heading.magnitude;
        if (index + 1 < corners.Length && distance < .8f)
        {
            Vector3 next = corners[index + 1] - corners[index];
            next.y = 0f;
            if (next.sqrMagnitude > .01f)
                heading = Vector3.Slerp(next.normalized, heading.normalized, Mathf.Clamp01(distance / .8f));
        }
        if (heading.sqrMagnitude < .0001f) return 0f;
        float goal = Quaternion.LookRotation(heading, Vector3.up).eulerAngles.y;
        float yaw = EaseYaw(body.eulerAngles.y, goal, ref velocity);
        body.rotation = Quaternion.Euler(0f, yaw, 0f);
        return Mathf.DeltaAngle(yaw, goal);
    }

    /// <summary>Slow down through a bend instead of stopping; only the last corner brings the walk to rest.</summary>
    internal static float PathSpeed(float speed, float turn, float distance, bool lastCorner)
    {
        float aligned = Mathf.InverseLerp(75f, 20f, Mathf.Abs(turn));
        return speed * aligned * (lastCorner ? Mathf.Clamp(distance / .75f, .12f, 1f) : 1f);
    }

    /// <summary>Accelerates into a turn and settles out of it, unlike a constant-rate rotation.</summary>
    internal static float EaseYaw(float yaw, float goal, ref float velocity)
    {
        float dt = Time.deltaTime;
        return dt <= 0f ? yaw : Mathf.SmoothDampAngle(yaw, goal, ref velocity, .24f, 230f, dt);
    }

    // Work and dialogue turn only the visual. Hand that heading to the body before it walks,
    // otherwise two separate rotations unwind against each other.
    private void FoldVisualYaw()
    {
        if (visualYaw == 0f) return;
        transform.rotation = Quaternion.Euler(0f, transform.eulerAngles.y + visualYaw, 0f);
        bodyYawVelocity = visualYawVelocity;
        visualYaw = visualYawVelocity = 0f;
        identity.visualRoot.localRotation = visualBaseRotation;
    }

    public bool BeginApproach(InvestigationPlayerController player)
    {
        if (!started) { ConfigureWorkplace(); started = true; }
        if (supervisor != null && supervisor.Walking)
        {
            level.ShowToast("Rıfat yemekhaneye gidiyor. Vardiya amiriyle orada konuşabilirim.");
            return false;
        }
        pathCorners = null;
        movementSpeed = 0f;
        CurrentState = State.AwaitPlayer;
        if (PlaceApproach(player)) return true;
        CancelApproach();
        level.ShowToast("Şu anda konuşabileceğim açık bir nokta yok.");
        return false;
    }

    private bool PlaceApproach(InvestigationPlayerController player)
    {
        if (identity.interaction == null || identity.interaction.approach == null) return true;
        if (!player.Agent.isOnNavMesh) return false;
        Vector3 toward = player.transform.position - transform.position;
        toward.y = 0;
        if (toward.sqrMagnitude < .01f) toward = transform.forward;
        toward.Normalize();
        var path = new NavMeshPath();
        foreach (float radius in new[] { 1.8f, 2.4f })
        foreach (float angle in approachAngles)
        {
            Vector3 candidate = transform.position + Quaternion.Euler(0, angle, 0) * toward * radius;
            if (!NavMesh.SamplePosition(candidate, out NavMeshHit hit, .65f, player.Agent.areaMask)) continue;
            float distance = PlanarDistance(hit.position, transform.position);
            if (distance < .95f || distance > 3.1f || Mathf.Abs(hit.position.y - transform.position.y) > .5f) continue;
            if (workplace != null && !workplace.Contains(hit.position)) continue;
            // Look for walls from the floor just outside the body, on the side being tested.
            Vector3 beside = Vector3.MoveTowards(transform.position, hit.position, BodyRadius + .5f);
            if (NavMesh.SamplePosition(beside, out NavMeshHit npcPosition, .6f, player.Agent.areaMask) &&
                NavMesh.Raycast(npcPosition.position, hit.position, out _, player.Agent.areaMask)) continue;
            if (!player.Agent.CalculatePath(hit.position, path) || path.status != NavMeshPathStatus.PathComplete) continue;
            identity.interaction.approach.position = hit.position;
            return true;
        }
        Vector3 original = identity.interaction.approach.position;
        if (PlanarDistance(original, transform.position) <= 3.3f &&
            NavMesh.SamplePosition(original, out NavMeshHit fallback, .65f, player.Agent.areaMask) &&
            (workplace == null || workplace.Contains(fallback.position)) &&
            player.Agent.CalculatePath(fallback.position, path) && path.status == NavMeshPathStatus.PathComplete)
        {
            identity.interaction.approach.position = fallback.position;
            return true;
        }
        return false;
    }

    public void CancelApproach()
    {
        if (CurrentState != State.AwaitPlayer) return;
        advanceAfterStand = false;
        CurrentState = State.Resume;
        resumeUntil = Time.time + .35f;
    }

    public void BeginDialogue()
    {
        if (supervisor != null && supervisor.Walking) return;
        pathCorners = null;
        CurrentState = State.Dialogue;
        dialogueHoldUntil = Time.time + .75f;
    }

    private Quaternion Facing(Vector3 facePoint)
    {
        Vector3 direction = facePoint - transform.position;
        direction.y = 0f;
        return direction.sqrMagnitude > .03f
            ? Quaternion.Inverse(transform.rotation) * Quaternion.LookRotation(direction.normalized, Vector3.up) * visualBaseRotation
            : visualBaseRotation;
    }

    private void AnimateVisual(bool walking, Vector3 facePoint)
    {
        if (identity.visualRoot == null) return;
        if (walking)
        {
            FoldVisualYaw();
            turnRemaining = supervisor != null ? supervisor.TurnRemaining : 0f;
            return;
        }
        Vector3 direction = facePoint - transform.position;
        direction.y = 0f;
        float goal = direction.sqrMagnitude > .03f
            ? Mathf.DeltaAngle(transform.eulerAngles.y, Quaternion.LookRotation(direction, Vector3.up).eulerAngles.y) : 0f;
        visualYaw = EaseYaw(visualYaw, goal, ref visualYawVelocity);
        turnRemaining = Mathf.DeltaAngle(visualYaw, goal);
        identity.visualRoot.localRotation = Quaternion.Euler(0f, visualYaw, 0f) * visualBaseRotation;
    }

    private void LateUpdate()
    {
        if (!configured || !started || rig == null || identity.visualRoot == null) return;
        float dt = Time.deltaTime;
        bool atWork = CurrentState == State.Work;
        bool facingWork = Quaternion.Angle(identity.visualRoot.localRotation, Facing(station.lookAt)) < 15f;
        bool canSit = station.hasSeat && PlanarDistance(transform.position, station.seatPosition) <= 1.85f;
        // Wait for the player to step out from between the character and the chair.
        if (seatMotion <= 0f && canSit && PlayerInFootprint()) canSit = false;
        seatMotion = Mathf.MoveTowards(seatMotion, atWork && canSit && facingWork ? 1f : 0f, dt * .72f);
        crouchMotion = Mathf.MoveTowards(crouchMotion, atWork && station.crouch && facingWork ? 1f : 0f, dt * 1.25f);
        float seatTravel = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, .45f, seatMotion));
        float seated = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.45f, 1f, seatMotion));
        float crouched = Mathf.SmoothStep(0f, 1f, crouchMotion);
        Vector3 offset = Vector3.zero;
        if (seatMotion > 0f)
        {
            // Back up to the seat, plant the feet in front of it, then lower the hips behind them.
            Vector3 ahead = station.lookAt - station.seatPosition;
            ahead.y = 0f;
            ahead.Normalize();
            Vector3 feet = station.seatPosition + ahead * rig.SeatReach(1f);
            offset = (feet - transform.position) * seatTravel - ahead * rig.SeatReach(seated);
            offset.y = 0f;
        }
        UpdateFootprint();
        identity.visualRoot.localPosition = visualBasePosition + transform.InverseTransformVector(offset);

        // Keep the click target over the visible body while it is seated, even though the
        // interaction path uses its clear standing location beside the furniture.
        if (interactionCollider != null)
        {
            float lowered = .32f * seated + .38f * crouched;
            interactionCollider.height = Mathf.Max(interactionCollider.radius * 2f, colliderHeight - lowered);
            interactionCollider.center = colliderCentre + transform.InverseTransformVector(offset) - Vector3.up * lowered * .5f;
        }
        bool talking = CurrentState == State.Dialogue || CurrentState == State.AwaitPlayer ||
            CurrentState == State.ScriptedTravel && FactoryAdventureSystem.PanelOpen;
        Activity activity = atWork && (!canSit || seated > .65f) ? station.activity : Activity.None;
        rig.Pose(identity.visualRoot.position, activity, talking, seated, crouched, dt, turnRemaining);
    }

    // A resting character blocks the floor it stands or sits on, so the player walks around instead of through.
    private void UpdateFootprint()
    {
        bool resting = CurrentState == State.Work || CurrentState == State.Awareness ||
            CurrentState == State.AwaitPlayer || CurrentState == State.Dialogue;
        FootprintSpan(out Vector3 centre, out Vector3 size);
        // Every write rebuilds the walkable floor around it and drops the paths that cross it, so write changes only.
        if (resting == footprint.carving && (centre - footprintCentre).sqrMagnitude < .0001f &&
            (size - footprintSize).sqrMagnitude < .0001f) return;
        footprintCentre = centre;
        footprintSize = size;
        Vector3 scale = footprint.transform.lossyScale;
        footprint.transform.SetPositionAndRotation(centre, Quaternion.identity);
        footprint.size = new Vector3(size.x / scale.x, size.y / scale.y, size.z / scale.z);
        footprint.carving = resting;
    }

    /// <summary>World box from the standing spot back to the seat. Both furniture seats face along Z.</summary>
    private void FootprintSpan(out Vector3 centre, out Vector3 size)
    {
        centre = transform.position + Vector3.up;
        size = new Vector3(BodyRadius * 2f, 2f, BodyRadius * 2f);
        bool atSeat = station.hasSeat && CurrentState != State.Patrol && CurrentState != State.ScriptedTravel &&
            PlanarDistance(transform.position, station.seatPosition) <= 1.85f;
        if (!atSeat) return;
        float reach = station.seatPosition.z - transform.position.z;
        centre.z += reach * .5f;
        size.z += Mathf.Abs(reach);
    }

    private bool PlayerInFootprint()
    {
        FootprintSpan(out Vector3 centre, out Vector3 size);
        Vector3 away = level.player.transform.position - centre;
        return level.currentFloor == 0 && Mathf.Abs(away.x) < size.x * .5f + .35f && Mathf.Abs(away.z) < size.z * .5f + .35f;
    }

    private void OnDestroy() => rig?.Dispose();
}
