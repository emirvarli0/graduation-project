using System;
using System.IO;
using System.Linq;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;

public static partial class FactoryInvestigationMapBuilder
{
    public const string OpenHallScene = "Assets/Scenes/FactoryOpenHall.unity";
    private const string OpenHallNav = AssetRoot + "/Navigation/FactoryOpenHallNavMesh.asset";
    public const string OpenHallOutput = "Builds/OpenHall";

    [MenuItem("Tools/Crew/Vize/Build Open Production Hall")]
    public static void BuildOpenHall()
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play mode first.");
        if (File.Exists(OpenHallScene)) throw new InvalidOperationException("Open hall already exists; use it directly.");
        if (EditorSceneManager.GetActiveScene().isDirty) throw new InvalidOperationException("Save current scene first.");
        var source = EditorSceneManager.OpenScene(FactoryVizeSliceBuilder.ScenePath);
        if (!EditorSceneManager.SaveScene(source, OpenHallScene, true)) throw new InvalidOperationException("Scene copy failed.");
        var scene = EditorSceneManager.OpenScene(OpenHallScene);
        level = Object.FindFirstObjectByType<FactoryInvestigationLevel>();
        root = level.transform;
        CreatePalette();
        var spots = level.GetComponentsInChildren<InvestigationSpot>(true);
        var oldFloors = level.floorRoots.ToArray();
        var oldStairs = level.stairs.ToArray();
        var rig = Object.FindFirstObjectByType<InvestigationRoomCameraController>();
        Object.DestroyImmediate(rig.gameObject);
        level.floorRoots = new[] { Group(root, "Reserved lower", Vector3.zero), Group(root, "OPEN PRODUCTION HALL / ground", Vector3.zero), Group(root, "Reserved upper", Vector3.zero) };
        var hall = level.floorRoots[1]; hall.gameObject.layer = FactoryInvestigationLevel.GroundLayer;
        level.stairs = Array.Empty<InvestigationStairwell>(); level.productionBelowGallery = null;
        root.name = "FACTORY / OPEN PRODUCTION HALL";
        var worker = Zone(hall, "G02", "İşçi alanı", new Rect(-24, 7, 10, 9));
        var maintenance = Zone(hall, "G07", "Bakım atölyesi", new Rect(-14, 4, 28, 12));
        var office = Zone(hall, "G08", "Sorumlu ofisi", new Rect(14, 7, 10, 9));
        var production = Zone(hall, "G06", "Üretim salonu", new Rect(-24, -16, 48, 23));
        level.rooms = new[] { worker, maintenance, office, production };

        // Preserve the existing interactive modules, including hidden pickups and serialized hinges/links.
        var oldTransforms = oldFloors[1].GetComponentsInChildren<Transform>(true);
        Transform Named(string n) => oldTransforms.First(t => t.name == n);
        void Rehome(Transform item, Transform parent, Vector3 at)
        {
            item.SetParent(parent, true); item.position = at; SetLayer(item, FactoryInvestigationLevel.GroundLayer);
        }
        void Move(InvestigationSpot spot, InvestigationRoom dest, Vector3 at, Vector3 approach)
        {
            Rehome(spot.transform, dest.transform, at);
            if (spot.approach != null) Rehome(spot.approach, dest.transform, approach);
        }
        InvestigationSpot Find(string title) => spots.First(s => s.title == title);
        void Place(string title, InvestigationRoom dest, Vector3 at, Vector3 approach) => Move(Find(title), dest, at, approach);
        var officeModule = Named("TEAM GAMEPLAY / original office, drawer and code cabinet");
        Rehome(officeModule, maintenance.transform, new Vector3(-7, 0, 10));
        var gearModule = Named("TEAM GAMEPLAY / original chest, gear puzzle and gate");
        Rehome(gearModule, maintenance.transform, new Vector3(7, 0, 9));
        // The module gate controls a compact mechanical service bay, with a distinct later stair gate.
        Rehome(Named("Gear III pickup"), maintenance.transform, new Vector3(-.5f, 1.6f, 5));
        var third = spots.First(s => s.originalInteraction != null && s.originalInteraction.adventureAction == "gear3");
        if (third.approach != null) Rehome(third.approach, maintenance.transform, new Vector3(-.5f, .02f, 3.1f));
        Rehome(Named("Original world wrench"), maintenance.transform, new Vector3(-9, 1.65f, 5));
        var wrenchSpot = spots.First(s => s.title.StartsWith("İngiliz anahtarı"));
        Move(wrenchSpot, maintenance, new Vector3(-9, 1.65f, 5), new Vector3(-9, 0, 3.2f));
        Place("Vardiya işçisi", worker, new Vector3(-19, 0, 11), new Vector3(-19, 0, 9.2f));
        Place("Teknisyen", maintenance, new Vector3(0, 0, 6), new Vector3(0, 0, 4.2f));
        Place("Vardiya sorumlusu", office, new Vector3(20, 0, 12), new Vector3(20, 0, 10.2f));
        Place("İşçi dolabı", worker, new Vector3(-21, 1.7f, 14.9f), new Vector3(-21, 0, 12.8f));
        Place("Vardiya çizelgesi ve bakım raporu", worker, new Vector3(-16, 1.55f, 14), new Vector3(-16, 0, 12));
        Place("Olay yerindeki izler", production, new Vector3(-2, .3f, -4.8f), new Vector3(-2, 0, -7));
        Place("Yarım kalmış kontrol formu", production, new Vector3(-6, 1.55f, -3.8f), new Vector3(-6, 0, -6));
        Place("Pres güvenlik düzeneği", production, new Vector3(-2, 2.2f, -.8f), new Vector3(-2, 0, -3));
        Place("Alet panosu", maintenance, new Vector3(-9, 2.6f, 5.6f), new Vector3(-9, 0, 3.2f));
        Place("Ana dağıtım panosu", maintenance, new Vector3(13, 2, 5.8f), new Vector3(13, 0, 3.4f));
        Place("Teslim belgeleri", production, new Vector3(19, 1.55f, -1), new Vector3(19, 0, -3.3f));
        foreach (var old in oldFloors) Object.DestroyImmediate(old.gameObject);
        foreach (var old in oldStairs) Object.DestroyImmediate(old.gameObject);

        // Single continuous slab, north wall and low camera-facing perimeter with full-height collision.
        Walkable(hall, "One continuous production slab", new Vector3(0, -.3f, 0), new Vector3(48, .6f, 32), concrete);
        Wall(hall, "North exterior", new Vector3(0, 0, 16), new Vector3(48, 1, .35f), false);
        Wall(hall, "South exterior", new Vector3(0, 0, -16), new Vector3(48, 1, .35f), true);
        Wall(hall, "West exterior", new Vector3(-24, 0, 0), new Vector3(.35f, 1, 32), true);
        Wall(hall, "East exterior", new Vector3(24, 0, 0), new Vector3(.35f, 1, 32), true);
        for (int x = -20; x <= 20; x += 5) Window(hall, new Vector3(x, 3.15f, 15.76f));
        SideRoom(hall, -24, -14, 7, -20, false);
        SideRoom(hall, 14, 24, 7, 19, true);
        // Zone assets have their own logical anchors; room roots stay at world origin.
        for (int i = 0; i < 4; i++) Cabinet(worker.transform, new Vector3(-23 + i * 1.55f, 0, 15.05f), false);
        Bench(worker.transform, new Vector3(-21, 0, 8.9f));
        Desk(worker.transform, new Vector3(-16, 0, 14), true);
        Desk(maintenance.transform, new Vector3(-9, 0, 5), false);
        Noticeboard(maintenance.transform, new Vector3(-9, 2.6f, 5.8f));
        Desk(maintenance.transform, new Vector3(-.5f, 0, 5), false);
        Panel(maintenance.transform, new Vector3(13, 0, 5.8f));
        Desk(office.transform, new Vector3(19.5f, 0, 14), true);
        Chair(office.transform, new Vector3(19.5f, 0, 15.2f));
        Shelf(office.transform, new Vector3(22, 0, 14), 4);

        // Work-cell silhouettes and a central, two-sided production flow.
        for (int i = 0; i < 3; i++) Crate(production.transform, new Vector3(-21 + i * 2.2f, 0, 0), 1.7f);
        Machine(production.transform, new Vector3(-13, 0, 0), true);
        int first = production.transform.childCount;
        Machine(production.transform, new Vector3(-2, 0, 1), false);
        var press = production.transform.GetChild(first); press.name = "P-03 / incident press";
        press.localScale = new Vector3(1.45f, 1.15f, 1.6f);
        Machine(production.transform, new Vector3(7, 0, 0), true);
        Desk(production.transform, new Vector3(13, 0, 0), false);
        Desk(production.transform, new Vector3(19, 0, -1), true);
        Crate(production.transform, new Vector3(22, 0, 1.5f), 2f);
        Desk(production.transform, new Vector3(-6, 0, -3.8f), true);
        BodyOutline(production.transform, new Vector3(-2, .035f, -4.8f));
        for (int i = 0; i < 3; i++) Box(production.transform, "Evidence marker", new Vector3(-3 + i * 1.2f, .12f, -5.8f), new Vector3(.28f, .24f, .22f), brass, false);
        // Full route width marked with paint rather than obstacles.
        foreach (float z in new[] { -8f, 3f })
            Box(hall, "Pedestrian lane / painted stripe", new Vector3(-1, .017f, z), new Vector3(38, .018f, .10f), brass, false);
        foreach (float x in new[] { -15f, 12f })
            foreach (float z in new[] { -11f, 6f }) Box(hall, "Load-bearing column", new Vector3(x, 3.4f, z), new Vector3(.55f, 6.8f, .55f), dark);
        for (int x = -18; x <= 18; x += 9)
            foreach (float z in new[] { -6f, 5f, 13f }) Lamp(hall, new Vector3(x, 5.5f, z), new Color(1f, .76f, .48f), 4.5f, 13f);
        // The stair is a recognizable locked architectural landmark; final authorization remains a story task.
        BuildLockedStair(hall);
        level.player.transform.position = new Vector3(-21, 0, -12);
        level.player.transform.rotation = Quaternion.Euler(0, 65, 0);
        level.openHallLayout = true;
        level.ApplyFloor(0); level.previewFloor = 0; level.SetCameraOverride(false);
        var cam = level.sceneCamera; cam.orthographic = true; cam.orthographicSize = 15.5f;
        cam.transform.SetPositionAndRotation(level.player.transform.position + new Vector3(-17,25,-22), Quaternion.LookRotation(new Vector3(17,-25,22)));
        var surface = level.GetComponent<NavMeshSurface>(); surface.RemoveData(); surface.navMeshData = null;
        Physics.SyncTransforms(); surface.BuildNavMesh(); AssetDatabase.CreateAsset(surface.navMeshData, OpenHallNav);
        EditorUtility.SetDirty(surface); EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets();
        ValidateOpenHall(); CaptureOpenHall();
    }

    private static InvestigationRoom Zone(Transform hall, string id, string name, Rect bounds)
    {
        var zone = Group(hall, id + " / " + name, Vector3.zero).gameObject.AddComponent<InvestigationRoom>();
        zone.floor = 0; zone.roomId = id; zone.displayName = name; zone.footprint = bounds;
        zone.puzzleAnchors = Array.Empty<Transform>(); zone.characterAnchors = Array.Empty<Transform>(); return zone;
    }

    private static void SideRoom(Transform hall, float min, float max, float z, float door, bool glassRoom)
    {
        Wall(hall, "Private side partition", new Vector3(glassRoom ? min : max, 0, (z + 16) / 2), new Vector3(.25f,1,16-z), true);
        foreach (var segment in new[] { (min, door - 1.7f), (door + 1.7f, max) })
        {
            float w = segment.Item2 - segment.Item1;
            if (w <= .05f) continue;
            float x = (segment.Item1 + segment.Item2) / 2;
            Wall(hall, glassRoom ? "Office low partition" : "Worker privacy partition", new Vector3(x, 0, z), new Vector3(w, 1, .25f), true);
            if (glassRoom)
                for (float post = segment.Item1 + .15f; post < segment.Item2; post += 1.4f)
                    Box(hall, "Office glazing mullion", new Vector3(post, 2.25f, z), new Vector3(.09f,2.4f,.12f), steel, false);
        }
    }

    private static void BuildLockedStair(Transform hall)
    {
        var g = Group(hall, "STAIR / floor 2 - locked", new Vector3(20, 0, -11));
        for (int i = 0; i < 12; i++) Box(g, "Stair tread", new Vector3(0, .15f + i * .23f, -2.5f + i * .4f), new Vector3(3.8f, .3f + i*.46f, .46f), steel);
        Box(g, "Locked stair gate", new Vector3(0, 1.5f, -3), new Vector3(4.2f,3f,.25f), dark);
        foreach (float x in new[] { -2.15f, 2.15f }) Box(g, "Stair side barrier", new Vector3(x, 2.1f, -.5f), new Vector3(.2f,4.2f,5.5f), dark);
        Box(g, "Stair rear barrier", new Vector3(0, 2.6f, 2.7f), new Vector3(4.3f,5.2f,.25f), dark);
        Text(g, "KAT 2 / KİLİTLİ", new Vector3(0, 2.9f, -3.2f), .22f, new Color(.95f,.75f,.44f), Quaternion.identity);
    }

    [MenuItem("Tools/Crew/Vize/Validate Open Hall")]
    public static string ValidateOpenHall()
    {
        var map = Object.FindFirstObjectByType<FactoryInvestigationLevel>();
        if (map == null || !map.openHallLayout) throw new InvalidOperationException("Open FactoryOpenHall first.");
        var result = new System.Collections.Generic.List<string>(); var start = map.player.transform.position;
        foreach (var spot in map.GetComponentsInChildren<InvestigationSpot>())
        {
            if (spot.approach == null) continue;
            bool found = NavMesh.SamplePosition(spot.approach.position, out var target, .7f, NavMesh.AllAreas);
            var path = new NavMeshPath(); bool reachable = found && NavMesh.CalculatePath(start, target.position, NavMesh.AllAreas, path) && path.status == NavMeshPathStatus.PathComplete;
            result.Add((reachable ? "PASS " : "FAIL ") + spot.title + " @ " + spot.approach.position);
        }
        int fail = result.Count(x => x.StartsWith("FAIL"));
        string summary = $"{result.Count-fail}/{result.Count} interaction approaches reachable; {fail} failed.";
        Directory.CreateDirectory(OpenHallOutput); File.WriteAllLines(OpenHallOutput + "/routes.txt", new[] { summary }.Concat(result));
        return summary;
    }

    [MenuItem("Tools/Crew/Vize/Refine Open Hall Placement")]
    public static void RefineOpenHall()
    {
        if (EditorApplication.isPlaying || EditorSceneManager.GetActiveScene().isDirty)
            throw new InvalidOperationException("Stop Play mode and save the open scene first.");
        var scene = EditorSceneManager.OpenScene(OpenHallScene);
        var map = Object.FindFirstObjectByType<FactoryInvestigationLevel>();
        var hall = map.floorRoots[1];
        var transforms = hall.GetComponentsInChildren<Transform>(true);
        // The old office module had a board beyond its footprint; mount its three layers inside the back wall.
        foreach (var part in transforms.Where(t => t.name == "Service board" || t.name == "Board paper" || t.name == "Board status stripe"))
            if (part.position.z > 16) part.position -= Vector3.forward * 3.5f;
        foreach (var wall in transforms.Where(t => t.name == "South exterior" || t.name == "West exterior" || t.name == "East exterior" || t.name == "Private side partition" || t.name == "Worker privacy partition" || t.name == "Office low partition"))
            if (wall.GetComponent<Collider>() != null && wall.GetComponent<InvestigationClickThrough>() == null)
                wall.gameObject.AddComponent<InvestigationClickThrough>();
        // Keep the NPC's approach clear of the active worktable and gear panel.
        var technician = map.GetComponentsInChildren<InvestigationNpcIdentity>().First(n => n.StableId == "NPC_TECHNICIAN");
        technician.transform.position = new Vector3(4.5f, 0, 4.5f);
        technician.interaction.approach.position = new Vector3(4.5f, 0, 3f);
        // Leave a gap between the supervisor desk and shelving.
        var shelf = transforms.First(t => t.name == "Archive / storage shelves" && t.IsChildOf(map.rooms.First(r => r.roomId == "G08").transform));
        shelf.position = new Vector3(22.6f, 0, 14.5f);
        // A real front access cue for the stair, whose physical gate still prevents entry.
        var stair = transforms.First(t => t.name == "STAIR / floor 2 - locked");
        var access = stair.Find("Locked stair gate");
        if (access != null && access.GetComponent<InvestigationSpot>() == null)
        {
            var spot = access.gameObject.AddComponent<InvestigationSpot>();
            spot.kind = InvestigationSpot.SpotKind.Puzzle;
            spot.title = "Üst kat merdiveni / kilitli";
            spot.description = "Üst kata geçiş için vardiya sorumlusunun izni gerekiyor.";
            spot.approach = Group(hall, "Stair gate approach", new Vector3(20, 0, -15.05f));
        }
        Physics.SyncTransforms();
        var surface = map.GetComponent<NavMeshSurface>();
        var saved = AssetDatabase.LoadAssetAtPath<NavMeshData>(OpenHallNav);
        surface.RemoveData(); surface.navMeshData = null; surface.BuildNavMesh();
        var generated = surface.navMeshData; surface.RemoveData();
        EditorUtility.CopySerialized(generated, saved); surface.navMeshData = saved; surface.AddData();
        Object.DestroyImmediate(generated); EditorUtility.SetDirty(saved); EditorUtility.SetDirty(surface);
        EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets();
        ValidateOpenHall(); CaptureOpenHall();
    }

    [MenuItem("Tools/Crew/Vize/Capture Open Hall")]
    public static void CaptureOpenHall()
    {
        var map = Object.FindFirstObjectByType<FactoryInvestigationLevel>(); var camera = map.sceneCamera;
        var before = camera.transform.position; var rot = camera.transform.rotation; float size = camera.orthographicSize;
        Directory.CreateDirectory(OpenHallOutput);
        try
        {
            camera.orthographic = true; camera.orthographicSize = 20;
            camera.transform.SetPositionAndRotation(new Vector3(0, 75, 0), Quaternion.Euler(90,0,0));
            Render(camera, OpenHallOutput + "/01-plan.png", 2200, 1600);
            camera.orthographicSize = 21; camera.transform.SetPositionAndRotation(new Vector3(-25,35,-32), Quaternion.LookRotation(new Vector3(25,-35,32)));
            Render(camera, OpenHallOutput + "/02-overview.png", 1920,1080);
            camera.orthographicSize = 11.5f; camera.transform.SetPositionAndRotation(new Vector3(-12,17,-20), Quaternion.LookRotation(new Vector3(10,-16,18)));
            Render(camera, OpenHallOutput + "/03-incident.png", 1920,1080);
        }
        finally { camera.transform.SetPositionAndRotation(before,rot); camera.orthographicSize=size; }
    }
}
