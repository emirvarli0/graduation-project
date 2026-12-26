using System;
using System.IO;
using System.Linq;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;

/// <summary>Isolated four-room production baseline. Does not implement the final investigation story.</summary>
public static class FactoryVizeSliceBuilder
{
    public const string ScenePath = "Assets/Scenes/FactoryVizeSlice.unity";
    public const string Output = "Builds/VizeSlice";
    private const string NavPath = "Assets/Investigation/Navigation/FactoryVizeSliceNavMesh.asset";
    private static readonly string[] RoomIds = { "G02", "G06", "G07", "G08" };

    [MenuItem("Tools/Crew/Vize/Prepare Four Room Baseline")]
    public static void Prepare()
    {
        Require(!EditorApplication.isPlaying, "Stop Play mode before preparing the slice.");
        Require(!File.Exists(ScenePath), "Slice already exists. Open it directly; preparation never overwrites it.");
        Require(!EditorSceneManager.GetActiveScene().isDirty, "Save the current scene before preparing the slice.");
        var source = EditorSceneManager.OpenScene(FactoryInvestigationDoorCameraBuilder.ScenePath);
        Require(EditorSceneManager.SaveScene(source, ScenePath, true), "Could not copy the camera scene.");
        var scene = EditorSceneManager.OpenScene(ScenePath);
        var level = Object.FindFirstObjectByType<FactoryInvestigationLevel>();
        Require(level != null, "Investigation map is missing.");
        var allRooms = level.rooms;
        InvestigationRoom Room(string id) => allRooms.First(r => r.roomId == id);
        var office = Room("U04");
        var lockers = Room("G02");

        // Keep references in the team's inventory/container system intact while bringing its office downstairs.
        var module = office.GetComponentsInChildren<Transform>(true)
            .First(t => t.name == "TEAM GAMEPLAY / original office, drawer and code cabinet");
        module.SetParent(lockers.transform, false);
        module.localPosition = Vector3.zero;
        SetLayer(module, FactoryInvestigationLevel.GroundLayer);
        var shift = office.GetComponentsInChildren<InvestigationSpot>(true).First(s => s.evidenceId == "shift-record");
        MoveSpot(shift, lockers, new Vector3(-6, 1.55f, -5), new Vector3(-6, .02f, -2.7f));

        MoveNpc(level, "NPC_WORKER", lockers, new Vector3(3, 0, 2));
        MoveNpc(level, "NPC_SUPERVISOR", Room("G08"), new Vector3(-5, 0, -2));
        foreach (var identity in level.GetComponentsInChildren<InvestigationNpcIdentity>(true))
            if (identity.StableId != "NPC_WORKER" && identity.StableId != "NPC_TECHNICIAN" && identity.StableId != "NPC_SUPERVISOR")
                identity.gameObject.SetActive(false);

        var barrierRoot = new GameObject("VIZE / scope barriers / replace with authored doors before delivery").transform;
        barrierRoot.SetParent(level.floorRoots[1], false);
        Barrier(barrierRoot, "West boundary", new Vector3(-16.25f, 2.4f, 0), new Vector3(.5f, 4.8f, 6));
        Barrier(barrierRoot, "East stair access / story gate pending", new Vector3(32.5f, 2.4f, -5), new Vector3(.5f, 4.8f, 16));
        foreach (var room in allRooms.Where(r => r.floor == 0 && !RoomIds.Contains(r.roomId)))
        {
            float z = room.footprint.yMin >= 0 ? room.footprint.yMin : room.footprint.yMax;
            Barrier(barrierRoot, "Closed " + room.roomId, new Vector3(room.footprint.center.x, 2.4f, z), new Vector3(3.65f, 4.8f, .45f));
        }
        foreach (var spot in level.GetComponentsInChildren<InvestigationSpot>(true))
            if (spot.kind == InvestigationSpot.SpotKind.Stairs) spot.gameObject.SetActive(false);

        level.rooms = allRooms.Where(r => RoomIds.Contains(r.roomId)).ToArray();
        var rig = Object.FindFirstObjectByType<InvestigationRoomCameraController>();
        rig.rooms = rig.rooms.Where(r => RoomIds.Contains(r.room.roomId)).ToArray();
        level.player.transform.position = new Vector3(-8, 0, .8f);
        level.ApplyFloor(0);
        rig.RefreshCamera();

        // Bake to a new asset; never update the original three-floor navigation asset.
        Physics.SyncTransforms();
        var surface = level.GetComponent<NavMeshSurface>();
        surface.RemoveData();
        surface.navMeshData = null;
        surface.BuildNavMesh();
        AssetDatabase.CreateAsset(surface.navMeshData, NavPath);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Validate();
        Capture();
        Debug.Log("[Vize] Four-room baseline saved separately. Story progression and final art remain pending.");
    }

    private static void MoveNpc(FactoryInvestigationLevel level, string id, InvestigationRoom room, Vector3 at)
    {
        var identity = level.GetComponentsInChildren<InvestigationNpcIdentity>(true).First(n => n.StableId == id);
        MoveSpot(identity.interaction, room, at, at + Vector3.back * 1.8f);
    }

    private static void MoveSpot(InvestigationSpot spot, InvestigationRoom room, Vector3 at, Vector3 approach)
    {
        spot.transform.SetParent(room.transform, false);
        spot.transform.localPosition = at;
        SetLayer(spot.transform, FactoryInvestigationLevel.GroundLayer);
        if (spot.approach != null)
        {
            spot.approach.SetParent(room.transform, false);
            spot.approach.localPosition = approach;
        }
    }

    private static void SetLayer(Transform root, int layer)
    {
        foreach (var t in root.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = layer;
        foreach (var light in root.GetComponentsInChildren<Light>(true)) light.cullingMask = (1 << layer) | 1;
    }

    private static void Barrier(Transform root, string name, Vector3 at, Vector3 size)
    {
        var gate = GameObject.CreatePrimitive(PrimitiveType.Cube);
        gate.name = name;
        gate.layer = FactoryInvestigationLevel.GroundLayer;
        gate.transform.SetParent(root, false);
        gate.transform.position = at;
        gate.transform.localScale = size;
        gate.GetComponent<Renderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/Investigation/Materials/BlackenedSteel.mat");
    }

    [MenuItem("Tools/Crew/Vize/Validate Baseline")]
    public static string Validate()
    {
        Require(EditorSceneManager.GetActiveScene().path == ScenePath, "Open FactoryVizeSlice first.");
        var level = Object.FindFirstObjectByType<FactoryInvestigationLevel>();
        Require(level.rooms.Length == 4 && level.rooms.All(r => r.floor == 0), "Expected four ground-floor rooms.");
        Require(level.GetComponentsInChildren<InvestigationNpcIdentity>().Length == 3, "Expected three active NPC identities.");
        Require(Object.FindFirstObjectByType<FactoryAdventureSystem>() != null && Object.FindFirstObjectByType<FactoryGame>() != null, "Team systems missing.");
        Require(level.GetComponent<NavMeshSurface>().navMeshData == AssetDatabase.LoadAssetAtPath<NavMeshData>(NavPath), "Navigation is not isolated.");
        var origin = level.player.transform.position;
        Require(NavMesh.SamplePosition(origin, out var start, 1, NavMesh.AllAreas), "Spawn is off navigation.");
        int routes = 0;
        foreach (var room in level.rooms)
        foreach (var spot in room.GetComponentsInChildren<InvestigationSpot>())
        {
            if (spot.approach == null) continue;
            Require(NavMesh.SamplePosition(spot.approach.position, out var end, .6f, NavMesh.AllAreas), "Approach off navigation: " + spot.title);
            var path = new NavMeshPath();
            Require(NavMesh.CalculatePath(start.position, end.position, NavMesh.AllAreas, path) && path.status == NavMeshPathStatus.PathComplete,
                "No complete route: " + spot.title);
            routes++;
        }
        foreach (var target in new[] { new Vector3(-24, 0, 0), new Vector3(35, 0, 0), new Vector3(8, 0, -8) })
        {
            Require(NavMesh.SamplePosition(target, out var end, 1, NavMesh.AllAreas), "Missing outside navigation sample.");
            var path = new NavMeshPath();
            NavMesh.CalculatePath(start.position, end.position, NavMesh.AllAreas, path);
            Require(path.status != NavMeshPathStatus.PathComplete, "Scope barrier can be bypassed: " + target);
        }
        string result = "PASS: four rooms, three NPCs, preserved team systems, separate navigation; " + routes + " complete interaction routes; west/east/closed-room routes blocked. Final story, gate unlock, art and player timing NOT validated.";
        Directory.CreateDirectory(Output);
        File.WriteAllText(Output + "/baseline-validation.txt", result);
        return result;
    }

    [MenuItem("Tools/Crew/Vize/Capture Baseline")]
    public static void Capture()
    {
        Require(!EditorApplication.isPlaying, "Stop Play mode before baseline capture.");
        var level = Object.FindFirstObjectByType<FactoryInvestigationLevel>();
        var rig = Object.FindFirstObjectByType<InvestigationRoomCameraController>();
        Vector3 oldPosition = level.player.transform.position;
        float aspect = level.sceneCamera.aspect;
        Directory.CreateDirectory(Output);
        try
        {
            foreach (var sample in new[] { ("01-start", new Vector3(-8, 0, .8f)), ("02-crime", new Vector3(-8, 0, 13.2f)), ("03-workshop", new Vector3(8, 0, 12)), ("04-records", new Vector3(-8, 0, -12)) })
            {
                level.player.transform.position = sample.Item2;
                rig.RefreshCamera();
                level.sceneCamera.aspect = 16f / 9;
                FactoryInvestigationMapBuilder.Render(level.sceneCamera, Output + "/" + sample.Item1 + ".png", 1920, 1080);
            }
        }
        finally { level.player.transform.position = oldPosition; level.sceneCamera.aspect = aspect; rig.RefreshCamera(); }
    }

    private static void Require(bool ok, string message) { if (!ok) throw new InvalidOperationException(message); }
}
