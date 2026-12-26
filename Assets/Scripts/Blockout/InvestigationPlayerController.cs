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
    private NavMeshAgent agent;
    private InvestigationSpot pending;
    private ClickDestinationIndicator indicator;
    public InvestigationSpot Hovered { get; private set; }
    public NavMeshAgent Agent => agent != null ? agent : GetComponent<NavMeshAgent>();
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
        indicator = GetComponent<ClickDestinationIndicator>();
        if (indicator == null) indicator = gameObject.AddComponent<ClickDestinationIndicator>();
        if (sceneCamera == null) sceneCamera = Camera.main;
    }

    private void Update()
    {
        if (!InvestigationInput.HasPointer || level == null || sceneCamera == null) return;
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
        Vector3 point = pending.approach != null ? pending.approach.position : pending.transform.position;
        if (Vector3.Distance(transform.position, point) > 1.4f) return;
        var completed = pending;
        pending = null;
        Stop();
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
        pending = null;
        if (!Agent.isOnNavMesh || !NavMesh.SamplePosition(point, out var hit, 1.2f, agent.areaMask)) return false;
        var path = new NavMeshPath();
        if (!agent.CalculatePath(hit.position, path) || path.status != NavMeshPathStatus.PathComplete)
        {
            level.ShowToast("Buraya açık bir yol yok. Kapıdan veya merdivenden ilerle.");
            return false;
        }
        agent.isStopped = false;
        agent.SetPath(path);
        indicator?.ShowAt(hit.position);
        return true;
    }

    public bool Approach(InvestigationSpot spot)
    {
        if (spot == null) return false;
        if (!WalkTo(spot.approach != null ? spot.approach.position : spot.transform.position)) return false;
        pending = spot;
        return true;
    }

    public void Stop()
    {
        pending = null;
        if (Agent.isOnNavMesh) { agent.isStopped = true; agent.ResetPath(); }
    }
}
