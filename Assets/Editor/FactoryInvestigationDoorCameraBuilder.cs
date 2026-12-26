using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

/// <summary>Step two uses its own scene, leaving both the working map and approved shot references intact.</summary>
public static class FactoryInvestigationDoorCameraBuilder
{
    public const string ScenePath = "Assets/Scenes/FactoryCameraDoors.unity";
    public const string Output = "Builds/CameraStudy/Step02";

    [MenuItem("Tools/Crew/Camera Study/Step 2 - Prepare Automatic Door Cameras")]
    public static void Build()
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play mode first.");
        if (EditorSceneManager.GetActiveScene().isDirty) EditorSceneManager.SaveOpenScenes();
        var source = EditorSceneManager.OpenScene(FactoryInvestigationMapBuilder.ScenePath);
        if (!EditorSceneManager.SaveScene(source, ScenePath, true)) throw new InvalidOperationException("Could not prepare the door-camera scene.");
        var scene = EditorSceneManager.OpenScene(ScenePath);
        var level = Object.FindFirstObjectByType<FactoryInvestigationLevel>();
        var controller = new GameObject("ROOM CAMERAS / automatic doorway cuts").AddComponent<InvestigationRoomCameraController>();
        controller.transform.SetParent(level.transform, false); controller.level = level;
        var camera = level.sceneCamera;
        controller.baselineOrthographic = camera.orthographic; controller.baselineSize = camera.orthographicSize;
        controller.baselineFov = camera.fieldOfView; controller.baselineNearClip = camera.nearClipPlane;
        controller.baselineOffset = camera.transform.position - level.player.transform.position;
        controller.baselineRotation = camera.transform.rotation;
        controller.perspectiveMutedObjects = level.GetComponentsInChildren<TextMesh>(true).Select(x => x.gameObject)
            .Concat(level.GetComponentsInChildren<Transform>(true).Where(x => x.name == "Interaction brass tab").Select(x => x.gameObject)).Distinct().ToArray();
        controller.rooms = level.rooms.Select(BuildRoom).ToArray();
        // Begin outside the approved crime room so the first review is a continuous walk through its door.
        level.player.transform.position = new Vector3(-8, 0, .8f);
        level.player.transform.rotation = Quaternion.identity;
        controller.RefreshCamera();
        EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets(); Selection.activeGameObject = controller.gameObject;
        Debug.Log("[Door cameras] 17 automatic room entrances prepared; source map and approved study preserved.");
    }

    private static InvestigationRoomCameraController.RoomView BuildRoom(InvestigationRoom room)
    {
        Rect b = room.footprint;
        float sign = b.yMin >= 0 ? 1 : -1, y = room.floor * 8;
        float door = sign > 0 ? b.yMin : b.yMax;
        var view = new InvestigationRoomCameraController.RoomView {
            room = room, doorway = new Vector3(b.center.x, y, door), inwardSign = sign
        };
        var shots = new List<InvestigationRoomCameraController.Shot>();
        // Opposed pairs cover wide rooms and let the player see the exit before crossing it.
        foreach (int side in new[] { -1, 1 })
            shots.Add(Shot("Kapı / " + side, new Vector3(b.center.x + side * (b.width / 2 - 1.7f), y + 3.5f, door + sign * (b.height - 1.7f)),
                new Vector3(b.center.x, y + 1.1f, door + sign * 3.5f), 58, 0));
        foreach (int side in new[] { -1, 1 })
            shots.Add(Shot("Oda / " + side, new Vector3(b.center.x + side * (b.width / 2 - 1.7f), y + 3.1f, door + sign * 1.7f),
                new Vector3(b.center.x + .2f, y + 1, door + sign * 10.5f), 54, 1));
        // These nearer entrance angles cover rooms whose rear corners are occupied by shelving or partitions.
        foreach (int side in new[] { -1, 1 })
            shots.Add(Shot("Kapı / ara kadraj / " + side, new Vector3(b.center.x + side * (b.width / 2 - 1.7f), y + 3.5f, door + sign * 13.2f),
                new Vector3(b.center.x, y + 1.1f, door + sign * 3.5f), 58, 0));
        if (room.roomId == "G06")
        {
            view.hasEvidenceShot = true; view.evidenceCenter = new Vector3(-8, 0, 13.2f);
            shots.Add(Shot("Delil alanı / onaylanan kadraj", new Vector3(-15.1f, 4.2f, 8.7f), new Vector3(-10.2f, .6f, 14.3f), 50, 2));
        }
        view.shots = shots.ToArray(); view.interior = BuildInterior(room);
        return view;
    }

    private static InvestigationRoomCameraController.Shot Shot(string name, Vector3 position, Vector3 lookAt, float fov, int band)
        => new InvestigationRoomCameraController.Shot { name = name, position = position, lookAt = lookAt, fieldOfView = fov, band = band };

    private static GameObject BuildInterior(InvestigationRoom room)
    {
        var group = new GameObject("CAMERA ONLY / interior walls and ceiling");
        group.transform.SetParent(room.transform, false);
        Material brick = AssetDatabase.LoadAssetAtPath<Material>(FactoryInvestigationMapBuilder.AssetRoot + "/Materials/WornBrick.mat");
        Material dark = AssetDatabase.LoadAssetAtPath<Material>(FactoryInvestigationMapBuilder.AssetRoot + "/Materials/BlackenedSteel.mat");
        // Extensions join each existing cutaway group, so they hide together without changing collisions.
        foreach (Transform child in room.transform.Cast<Transform>().ToArray())
        {
            var renderer = child.GetComponent<MeshRenderer>(); var wall = child.GetComponent<BoxCollider>();
            if (renderer == null || wall == null || renderer.sharedMaterial != brick || !child.name.Contains("wall", StringComparison.OrdinalIgnoreCase)) continue;
            float extra = 4.8f - child.lossyScale.y;
            if (extra <= 0) continue;
            var extension = VisualBox(group.transform, child.name + " / upper wall",
                new Vector3(child.position.x, room.floor * 8 + child.lossyScale.y + extra / 2, child.position.z),
                new Vector3(child.lossyScale.x, extra, child.lossyScale.z), brick);
            var occluder = child.GetComponent<InvestigationOccluder>();
            if (occluder != null) occluder.parts = occluder.parts.Concat(new[] { extension }).ToArray();
        }
        Rect b = room.footprint;
        VisualBox(group.transform, "Ceiling", new Vector3(b.center.x, room.floor * 8 + 4.94f, b.center.y), new Vector3(b.width, .18f, b.height), dark, false);
        float doorway = b.yMin >= 0 ? b.yMin : b.yMax;
        VisualBox(group.transform, "Door upper infill", new Vector3(b.center.x, room.floor * 8 + 4.23f, doorway), new Vector3(3.6f, 1.26f, .3f), brick);
        group.SetActive(false); return group;
    }

    private static MeshRenderer VisualBox(Transform parent, string name, Vector3 position, Vector3 size, Material material, bool shadows = true)
    {
        var part = GameObject.CreatePrimitive(PrimitiveType.Cube);
        part.name = name; part.layer = FactoryInvestigationLevel.GroundLayer + parent.GetComponentInParent<InvestigationRoom>().floor;
        part.transform.SetParent(parent, false); part.transform.position = position; part.transform.localScale = size;
        Object.DestroyImmediate(part.GetComponent<Collider>());
        var renderer = part.GetComponent<MeshRenderer>(); renderer.sharedMaterial = material;
        renderer.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
        return renderer;
    }
}
