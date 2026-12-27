using System;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;

/// <summary>Click-to-walk with complete paths only: never bypass walls or change floors by teleporting.</summary>
[RequireComponent(typeof(NavMeshAgent))]
public sealed class InvestigationPlayerController : MonoBehaviour
{
    public Camera sceneCamera;
    public FactoryInvestigationLevel level;
    public const float WalkSpeed = 3.4f;
    private NavMeshAgent agent;
    private InvestigationSpot pending;
    private Vector3 pendingArrival;
    private GoatWorkerVisualMotion visualMotion;
    public bool InteractionAnimating => visualMotion != null && visualMotion.InteractionAnimating;
    private ClickDestinationIndicator indicator;
    public InvestigationSpot Hovered { get; private set; }
    public NavMeshAgent Agent => agent != null ? agent : GetComponent<NavMeshAgent>();
    public bool IsApproaching(InvestigationSpot spot) => spot != null && pending == spot;
    private InvestigationSupervisorDistraction guard;
    private Vector3 walkGoal;
    private bool walking;
    private int reroutes;
    private float nextReroute;
    public int ReceivedClickCount { get; private set; }
    public string LastClickDiagnosis { get; private set; }

    public string DescribePointer()
    {
        if (!InvestigationInput.HasPointer) return "No mouse device";
        Vector2 pointer = InvestigationInput.PointerPosition;
        var ray = sceneCamera.ScreenPointToRay(pointer);
        var hits = Physics.RaycastAll(ray, 350f, level.ClickMask, QueryTriggerInteraction.Collide);
        Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
        var names = new string[Mathf.Min(hits.Length, 8)];
        for (int i = 0; i < names.Length; i++) names[i] = hits[i].collider.name + " [walk=" + (hits[i].collider.GetComponent<BlockoutWalkable>() != null) + "; p=" + hits[i].point + "]";
        return "mouse=" + pointer + "; screen=" + Screen.width + "x" + Screen.height + "; focused=" + Application.isFocused + "; blocked=" + level.BlocksWorldInput + "; onMesh=" + Agent.isOnNavMesh + "; clicks=" + ReceivedClickCount + "; hits=" + string.Join(" -> ", names);
    }

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        agent.speed = WalkSpeed; agent.acceleration = 12f; agent.angularSpeed = 330f;
        visualMotion = GetComponentInChildren<GoatWorkerVisualMotion>(true);
        indicator = GetComponent<ClickDestinationIndicator>();
        if (indicator == null) indicator = gameObject.AddComponent<ClickDestinationIndicator>();
        if (sceneCamera == null) sceneCamera = Camera.main;
    }

    /// <summary>
    /// Characters who stop or sit down reshape the floor, and that can drop a path the player is on.
    /// Finds the way again instead of leaving the player standing halfway.
    /// </summary>
    private void KeepWalking()
    {
        if (!walking || !Agent.isOnNavMesh || agent.pathPending) return;
        Vector3 left = walkGoal - transform.position;
        left.y = 0f;
        if (left.magnitude < .3f) { walking = false; return; }
        if (agent.hasPath && agent.pathStatus == NavMeshPathStatus.PathComplete) { reroutes = 0; return; }
        if (Time.time < nextReroute) return;
        nextReroute = Time.time + .2f;
        if (++reroutes > 15) { walking = false; return; }
        var path = new NavMeshPath();
        if (!NavMesh.SamplePosition(walkGoal, out var hit, 1.2f, agent.areaMask) ||
            !agent.CalculatePath(hit.position, path) || path.status != NavMeshPathStatus.PathComplete) return;
        walkGoal = hit.position;
        agent.isStopped = false;
        agent.SetPath(path);
    }

    private void Update()
    {
        if (level != null) KeepWalking();
        if (!InvestigationInput.HasPointer || level == null || sceneCamera == null || InteractionAnimating) return;
        if (InvestigationInput.LeftPressed) { ReceivedClickCount++; LastClickDiagnosis = DescribePointer(); }
        Hovered = null;
        if (!level.BlocksWorldInput)
        {
            bool hasTarget = TryResolvePointer(InvestigationInput.PointerPosition, out var hovered, out var walkPoint);
            Hovered = hovered;
            if (InvestigationInput.RightPressed) Stop();
            if (InvestigationInput.LeftPressed)
            {
                if (Hovered != null) Approach(Hovered);
                else if (hasTarget) WalkTo(walkPoint);
            }
        }
        if (pending == null || !agent.isOnNavMesh || agent.pathPending) return;
        if (agent.hasPath && agent.remainingDistance > 0.65f) return;
        Vector3 point = pendingArrival;
        if (Vector3.Distance(transform.position, point) > 1.4f) return;
        var routine = pending.GetComponent<InvestigationNpcRoutine>();
        if (routine != null && !routine.ReadyForDialogue) return;
        var completed = pending;
        pending = null;
        Stop();
        if (routine != null) routine.BeginDialogue();
        string selected = FactoryAdventureSystem.Instance != null ? FactoryAdventureSystem.Instance.SelectedItem : null;
        if (visualMotion != null && visualMotion.BeginInteraction(completed, selected, completed.Interact)) return;
        completed.Interact();
    }

    // Shared by real input and camera integration checks, so perspective picking follows the same rules.
    public bool TryResolvePointer(Vector2 screenPoint, out InvestigationSpot spot, out Vector3 walkPoint)
    {
        spot = null; walkPoint = default;
        var hits = Physics.RaycastAll(sceneCamera.ScreenPointToRay(screenPoint), 350f, level.ClickMask, QueryTriggerInteraction.Collide);
        Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
        foreach (var hit in hits)
        {
            spot = hit.collider.GetComponentInParent<InvestigationSpot>();
            if (spot != null) return true;
            if (hit.collider.isTrigger) continue;
            if (hit.collider.GetComponent<InvestigationClickThrough>() != null) continue;
            var wall = hit.collider.GetComponent<InvestigationOccluder>();
            if (wall != null && wall.Hidden) continue;
            if (hit.collider.GetComponent<BlockoutWalkable>() == null) return false;
            walkPoint = hit.point; return true;
        }
        return false;
    }

    public bool WalkTo(Vector3 point)
    {
        if (level.ChapterMenu != null && level.ChapterMenu.IsExteriorPoint(point)) return level.ChapterMenu.RequestExit();
        CancelPendingInteraction();
        walking = false;
        if (guard == null) guard = level.GetComponentInChildren<InvestigationSupervisorDistraction>();
        if (guard != null && guard.TurnsAway(level, point, out Vector3 inFront))
        {
            // Walk up to him anyway, so it is clear who is in the way.
            var refused = new NavMeshPath();
            if (Agent.isOnNavMesh && Vector3.Distance(transform.position, inFront) > 1.2f &&
                NavMesh.SamplePosition(inFront, out var stop, 1.2f, agent.areaMask) &&
                agent.CalculatePath(stop.position, refused) && refused.status == NavMeshPathStatus.PathComplete)
            {
                agent.isStopped = false;
                agent.SetPath(refused);
                indicator?.ShowAt(stop.position);
            }
            return false;
        }
        if (!Agent.isOnNavMesh || !NavMesh.SamplePosition(point, out var hit, 1.2f, agent.areaMask)) return false;
        var path = new NavMeshPath();
        if (!agent.CalculatePath(hit.position, path) || path.status != NavMeshPathStatus.PathComplete)
        {
            level.ShowToast("Buraya açık bir yol yok. Kapıdan veya merdivenden ilerle.");
            return false;
        }
        agent.isStopped = false;
        agent.SetPath(path);
        walkGoal = hit.position;
        walking = true;
        reroutes = 0;
        indicator?.ShowAt(hit.position);
        return true;
    }

    public bool Approach(InvestigationSpot spot)
    {
        if (spot == null) return false;
        CancelPendingInteraction();

        var routine = spot.GetComponent<InvestigationNpcRoutine>();
        if (routine != null && !routine.BeginApproach(this))
        {
            Stop();
            return false;
        }

        Vector3 destination = spot.approach != null ? spot.approach.position : spot.transform.position;
        if (level.UsesChapterOneNotebook && routine == null && spot.kind != InvestigationSpot.SpotKind.Stairs && spot.kind != InvestigationSpot.SpotKind.Exit)
            destination = CloserApproach(spot, destination);
        if (!WalkTo(destination))
        {
            if (routine != null) routine.CancelApproach();
            return false;
        }

        pending = spot;
        pendingArrival = destination;
        return true;
    }

    private Vector3 CloserApproach(InvestigationSpot spot, Vector3 authored)
    {
        if(!Agent.isOnNavMesh)return authored;
        Vector3 centre=spot.transform.position;centre.y=authored.y;
        Vector3 toward=authored-centre;toward.y=0;
        if(toward.magnitude<1.35f)return authored;
        Vector3 desired=centre+toward.normalized*1.05f;
        if(!NavMesh.SamplePosition(desired,out NavMeshHit hit,.75f,Agent.areaMask)||Vector3.Distance(hit.position,authored)>1.30f||
            Mathf.Abs(hit.position.y-authored.y)>.4f)return authored;
        var path=new NavMeshPath();
        return Agent.CalculatePath(hit.position,path)&&path.status==NavMeshPathStatus.PathComplete?hit.position:authored;
    }
    private void CancelPendingInteraction()
    {
        if (pending != null)
        {
            var routine = pending.GetComponent<InvestigationNpcRoutine>();
            if (routine != null) routine.CancelApproach();
        }
        pending = null;
    }

    public void Stop()
    {
        walking = false;
        CancelPendingInteraction();
        if (Agent.isOnNavMesh) { agent.isStopped = true; agent.ResetPath(); }
    }
}
