using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;

/// <summary>Checks actual baked connectivity and exercises player travel in Play mode.</summary>
public static class FactoryInvestigationValidation
{
    [MenuItem("Tools/Crew/Investigation/Validate Navigation and Rooms")]
    public static void ValidateMenu() => Debug.Log(Validate());

    public static string Validate()
    {
        var map = Object.FindFirstObjectByType<FactoryInvestigationLevel>();
        Require(map != null, "Investigation map is not open.");
        Require(map.rooms.Length == 17, "Expected 17 authored rooms.");
        Require(map.floorRoots.Length == 3 && map.stairs.Length == 4, "Expected three floors and two paired stair cores.");
        Require(map.rooms.Select(x => x.roomId).Distinct().Count() == 17, "Room IDs must be unique.");
        Require(map.productionBelowGallery != null, "Gallery needs its actual production room below.");
        Require(!NavMesh.SamplePosition(new Vector3(-24, 8, 12), out _, .8f, NavMesh.AllAreas), "The observation void must not have an upper floor.");
        var start = new Vector3(-24, 0, -8);
        Require(NavMesh.SamplePosition(start, out var origin, 1, NavMesh.AllAreas), "Player start has no navigation.");
        int destinations = 0;
        var report = new List<string>();
        foreach (var room in map.rooms)
        {
            Require(room.footprint.width >= 16 && room.footprint.height >= 18, room.displayName + " is too small.");
            Require(room.puzzleAnchors.Length >= 4 && room.characterAnchors.Length >= 3, room.displayName + " needs authoring space.");
            float z = room.footprint.yMin >= 0 ? room.footprint.yMin + 2.6f : room.footprint.yMax - 2.6f;
            Vector3 point = new Vector3(room.footprint.center.x, room.floor * 8, z);
            CheckPath(origin.position, point, room.roomId + " " + room.displayName);
            destinations++;
            report.Add(room.roomId + " " + room.displayName + " | " + room.footprint.width + "x" + room.footprint.height + "m | path complete");
        }
        var spots = Object.FindObjectsByType<InvestigationSpot>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var spot in spots)
        {
            Require(spot.approach != null, spot.title + " has no approach point.");
            CheckPath(origin.position, spot.approach.position, "Approach " + spot.title);
            if (spot.kind == InvestigationSpot.SpotKind.Stairs)
            {
                var path = CheckPath(spot.approach.position, spot.destination, spot.title);
                Require(path.corners.Length > 3, spot.title + " does not use a physical stair route.");
                Require(Mathf.Abs(path.corners[0].y - path.corners[path.corners.Length - 1].y) > 7, spot.title + " has no vertical travel.");
                destinations++;
            }
            else if (spot.kind != InvestigationSpot.SpotKind.Witness)
            {
                Require(!string.IsNullOrEmpty(spot.description), spot.title + " has no inspection text.");
            }
            destinations++;
        }
        // The southern service passage must reconnect to both basement stair lobbies.
        foreach (int side in new[] { -1, 1 }) CheckPath(new Vector3(0, -8, -12), new Vector3(side * 33.5f, -8, -12), "Service return " + side);
        var adventure = Object.FindFirstObjectByType<FactoryAdventureSystem>();
        Require(adventure != null && map.player.GetComponent<FactoryGame>() != null, "The original team gameplay systems must be installed.");
        var backend = new SerializedObject(adventure);
        foreach (string property in new[] { "deskDrawer", "chestKeyVisual", "reportVisual", "chestLid", "gateHinge", "gateCollider", "gateLink", "cabinetDoor" })
            Require(backend.FindProperty(property).objectReferenceValue != null, "Missing original gameplay binding: " + property);
        foreach (string property in new[] { "pickupGearVisuals", "installedGears" })
        {
            var array = backend.FindProperty(property); Require(array.arraySize == 3, "Expected three original gears.");
            for (int i = 0; i < 3; i++) Require(array.GetArrayElementAtIndex(i).objectReferenceValue != null, "Missing gear " + property + i);
        }
        foreach (string action in new[] { "technician", "maintenanceReport", "officeDrawer", "chestKey", "codeCabinet", "gearChest", "gear1", "gear2", "gear3", "gearSlot1", "gearSlot2", "gearSlot3", "gearGate" })
            Require(spots.Any(x => x.originalInteraction != null && x.originalInteraction.adventureAction == action), "Missing team interaction: " + action);
        Require(Resources.Load<Texture2D>("Portraits/PlayerPortrait") != null && Resources.Load<Texture2D>("Portraits/TechnicianPortrait") != null, "Team portraits are missing.");
        string summary = "PASS: 17 rooms >=16x18m; 68 puzzle anchors; 51 character anchors; " + spots.Length + " interactions; " + destinations + " complete navigation checks; service loop and both stair cores connected.";
        Directory.CreateDirectory(FactoryInvestigationMapBuilder.PreviewRoot);
        File.WriteAllText(FactoryInvestigationMapBuilder.PreviewRoot + "/validation.txt", summary + "\n\n" + string.Join("\n", report));
        return summary;
    }

    private static NavMeshPath CheckPath(Vector3 start, Vector3 end, string label)
    {
        Require(NavMesh.SamplePosition(start, out var a, .8f, NavMesh.AllAreas), label + ": start off mesh at " + start);
        Require(NavMesh.SamplePosition(end, out var b, .8f, NavMesh.AllAreas), label + ": destination off mesh at " + end);
        Require(Vector3.Distance(end, b.position) < .9f, label + ": sampled a different level.");
        var path = new NavMeshPath();
        Require(NavMesh.CalculatePath(a.position, b.position, NavMesh.AllAreas, path) && path.status == NavMeshPathStatus.PathComplete, label + ": incomplete path " + path.status);
        return path;
    }

    private static void Require(bool ok, string message) { if (!ok) throw new InvalidOperationException(message); }

    private static FactoryInvestigationLevel smokeMap;
    private static Queue<Vector3> route;
    private static double smokeDeadline;
    private static float normalSpeed;
    private static int completed;
    private static int intermediateStairSamples;
    private static bool walking;
    private static Vector3 pendingDestination;
    private static float previousTimeScale;
    public static bool SmokeRunning => smokeMap != null;
    public static string SmokeResult { get; private set; }

    public static void BeginSmoke()
    {
        Require(EditorApplication.isPlaying, "Smoke test requires Play mode.");
        smokeMap = Object.FindFirstObjectByType<FactoryInvestigationLevel>();
        Require(smokeMap != null, "Missing map in Play mode.");
        smokeMap.ClosePanels();
        normalSpeed = smokeMap.player.Agent.speed;
        Application.runInBackground = true;
        previousTimeScale = Time.timeScale;
        Time.timeScale = 5;
        smokeMap.player.Agent.speed = 42;
        route = new Queue<Vector3>();
        foreach (int floor in new[] { 0, 1, -1, 0 })
        {
            foreach (var room in smokeMap.rooms.Where(x => x.floor == floor))
                route.Enqueue(new Vector3(room.footprint.center.x, floor * 8, room.footprint.yMin >= 0 ? 5.6f : -5.6f));
        }
        route.Enqueue(new Vector3(-24, 0, -8));
        completed = 0; intermediateStairSamples = 0; walking = false; SmokeResult = null;
        smokeDeadline = EditorApplication.timeSinceStartup + 150;
        EditorApplication.update -= TickSmoke;
        EditorApplication.update += TickSmoke;
    }

    private static void TickSmoke()
    {
        try
        {
            if (!EditorApplication.isPlaying || smokeMap == null) throw new InvalidOperationException("Play mode ended during smoke test.");
            var agent = smokeMap.player.Agent;
            float y = smokeMap.player.transform.position.y;
            if (Mathf.Abs(y / 8 - Mathf.Round(y / 8)) > .12f) intermediateStairSamples++;
            if (EditorApplication.timeSinceStartup > smokeDeadline) throw new TimeoutException("Travel test timed out at " + smokeMap.player.transform.position + " remaining=" + agent.remainingDistance);
            if (walking && (agent.pathPending || (agent.hasPath && agent.remainingDistance > .65f))) return;
            if (walking)
            {
                Require(Vector3.Distance(smokeMap.player.transform.position, pendingDestination) < 1.5f, "Player stopped before reaching " + pendingDestination);
                completed++; walking = false;
            }
            if (route.Count > 0)
            {
                var next = route.Dequeue();
                pendingDestination = next;
                Require(smokeMap.player.WalkTo(next), "Controller rejected smoke-test destination " + next);
                walking = true;
                return;
            }
            Require(intermediateStairSamples > 10, "No continuous physical stair travel was observed.");
            var spots = Object.FindObjectsByType<InvestigationSpot>(FindObjectsSortMode.None);
            var guard = spots.First(x => x.title == "Gece bekçisi");
            var record = spots.First(x => x.evidenceId == "shift-record");
            string before = smokeMap.InteractionText(guard);
            smokeMap.Interact(record);
            Require(smokeMap.HasEvidence("shift-record") && smokeMap.EvidenceCount == 1, "Evidence was not recorded.");
            smokeMap.Interact(record);
            Require(smokeMap.EvidenceCount == 1, "Evidence was duplicated.");
            Require(smokeMap.InteractionText(guard) != before && smokeMap.InteractionText(guard).Contains(guard.followup), "Evidence did not unlock witness follow-up.");
            smokeMap.ClosePanels();
            FinishSmoke("PASS: " + completed + " player destinations reached across 17 rooms; " + intermediateStairSamples + " intermediate stair samples; evidence notebook deduplicates; witness follow-up unlocks.");
        }
        catch (Exception error) { FinishSmoke("FAIL: " + error.Message); }
    }

    private static void FinishSmoke(string result)
    {
        Time.timeScale = previousTimeScale;
        if (smokeMap != null) { smokeMap.player.Stop(); smokeMap.player.Agent.speed = normalSpeed; smokeMap.ClosePanels(); }
        SmokeResult = result;
        File.WriteAllText(FactoryInvestigationMapBuilder.PreviewRoot + "/play-mode-validation.txt", result);
        EditorApplication.update -= TickSmoke; smokeMap = null;
        Debug.Log("[Investigation] " + result);
    }
}
