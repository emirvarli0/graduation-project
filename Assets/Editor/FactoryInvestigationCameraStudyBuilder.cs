using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

/// <summary>Camera studies are authored in their own scene and never regenerate the working factory.</summary>
public static class FactoryInvestigationCameraStudyBuilder
{
    public const string StudyScene = "Assets/Scenes/FactoryCameraStudy.unity";
    public const string Output = "Builds/CameraStudy/Step01";

    [MenuItem("Tools/Crew/Camera Study/Step 1 - Create Three Shot Study")]
    public static void Build()
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play mode before preparing the camera study.");
        if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty) EditorSceneManager.SaveOpenScenes();
        var source = EditorSceneManager.OpenScene(FactoryInvestigationMapBuilder.ScenePath);
        if (!EditorSceneManager.SaveScene(source, StudyScene, true)) throw new IOException("Could not copy the current factory scene.");
        var scene = EditorSceneManager.OpenScene(StudyScene);
        var level = Object.FindFirstObjectByType<FactoryInvestigationLevel>();
        var study = new GameObject("CAMERA STUDY / Step 01 / manual compositions").AddComponent<InvestigationCameraStudy>();
        study.transform.SetParent(level.transform, false);
        study.level = level;
        study.baselineOrthographic = level.sceneCamera.orthographic;
        study.baselineSize = level.sceneCamera.orthographicSize;
        study.baselineFov = level.sceneCamera.fieldOfView;
        study.baselineNearClip = level.sceneCamera.nearClipPlane;
        study.baselineRotation = level.sceneCamera.transform.rotation;
        study.baselineOffset = level.sceneCamera.transform.position - level.player.transform.position;
        study.shots = new[]
        {
            new InvestigationCameraStudy.Shot {
                title = "01 / Koridor", purpose = "Fabrikanın derinliğini ve olay yeri kapısını gösteren koridor kadrajı.",
                position = new Vector3(-18, 2.8f, -1.2f), lookAt = new Vector3(5, 1.35f, .6f), fieldOfView = 48,
                playerStart = new Vector3(-6.5f, 0, .1f) },
            new InvestigationCameraStudy.Shot {
                title = "02 / Olay yerine giriş", purpose = "Geniş odanın makine, masa ve izlerle ilişkisini kuran giriş kadrajı.",
                position = new Vector3(-14.3f, 3.1f, 4.7f), lookAt = new Vector3(-7.8f, 1f, 13.5f), fieldOfView = 54,
                playerStart = new Vector3(-9, 0, 12) },
            new InvestigationCameraStudy.Shot {
                title = "03 / Delil alanı", purpose = "Zemin izi ile kontrol masasını aynı araştırma kadrajında tutan yan açı.",
                position = new Vector3(-15.1f, 4.2f, 8.7f), lookAt = new Vector3(-10.2f, .6f, 14.3f), fieldOfView = 50,
                playerStart = new Vector3(-8, 0, 13.2f) }
        };
        study.interiorPreview = BuildInteriorPreview(level);
        PrepareStudyLabels(study);
        study.SelectShot(1);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Selection.activeGameObject = study.gameObject;
        if (SceneView.lastActiveSceneView != null)
        {
            SceneView.lastActiveSceneView.AlignViewToObject(level.sceneCamera.transform);
            SceneView.lastActiveSceneView.Repaint();
        }
        Debug.Log("[Camera study] Separate three-shot scene saved. Working factory and build scene list preserved.");
    }

    private static GameObject BuildInteriorPreview(FactoryInvestigationLevel level)
    {
        var group = new GameObject("STUDY ONLY / full-height interiors and ceiling");
        group.transform.SetParent(level.floorRoots[1], false);
        group.layer = FactoryInvestigationLevel.GroundLayer;
        Material brick = AssetDatabase.LoadAssetAtPath<Material>(FactoryInvestigationMapBuilder.AssetRoot + "/Materials/WornBrick.mat");
        Material ceiling = AssetDatabase.LoadAssetAtPath<Material>(FactoryInvestigationMapBuilder.AssetRoot + "/Materials/BlackenedSteel.mat");
        foreach (var room in level.rooms.Where(x => x.floor == 0))
        {
            // Add visual extensions above the existing cutaway walls. Existing colliders keep exactly their bounds.
            foreach (Transform child in room.transform)
            {
                var renderer = child.GetComponent<MeshRenderer>();
                var wall = child.GetComponent<BoxCollider>();
                if (renderer == null || wall == null || renderer.sharedMaterial != brick || !child.name.Contains("wall", StringComparison.OrdinalIgnoreCase)) continue;
                float height = child.lossyScale.y;
                if (height >= 4.7f) continue;
                Vector3 size = child.lossyScale;
                float extra = 4.8f - height;
                VisualBox(group.transform, "Wall extension / " + room.roomId + " / " + child.name,
                    new Vector3(child.position.x, room.floor * 8 + height + extra / 2, child.position.z),
                    new Vector3(size.x, extra, size.z), brick);
            }
            Rect b = room.footprint;
            VisualBox(group.transform, "Room ceiling / " + room.roomId, new Vector3(b.center.x, 4.94f, b.center.y), new Vector3(b.width, .18f, b.height), ceiling, false);
            float doorwayZ = b.yMin >= 0 ? b.yMin : b.yMax;
            VisualBox(group.transform, "Door upper infill / " + room.roomId, new Vector3(b.center.x, 4.23f, doorwayZ), new Vector3(3.6f, 1.26f, .3f), brick);
        }
        VisualBox(group.transform, "Corridor ceiling", new Vector3(0, 4.94f, 0), new Vector3(68, .18f, 6), ceiling, false);
        foreach (int side in new[] { -1, 1 })
            VisualBox(group.transform, "Exterior beyond stair lobby", new Vector3(side * 43.2f, 2.4f, 0), new Vector3(.3f, 4.8f, 28), brick);
        return group;
    }

    private static void PrepareStudyLabels(InvestigationCameraStudy study)
    {
        var mute = new System.Collections.Generic.List<GameObject>();
        var doors = new System.Collections.Generic.List<TextMesh>();
        var numbers = new System.Collections.Generic.List<GameObject>();
        foreach (var text in study.level.GetComponentsInChildren<TextMesh>(true))
        {
            var room = text.transform.parent.GetComponent<InvestigationRoom>();
            if (room != null && room.floor == 0 && text.transform.localPosition.y > 3.5f)
            {
                doors.Add(text);
                if (room.footprint.yMax < 0)
                {
                    Vector3 at = text.transform.localPosition; at.z = room.footprint.height / 2 + .32f;
                    text.transform.localPosition = at; text.transform.localRotation = Quaternion.Euler(0, 180, 0);
                }
            }
            else if (room != null && room.roomId == "G06" && (text.text == "1" || text.text == "2" || text.text == "3")) numbers.Add(text.gameObject);
            else mute.Add(text.gameObject);
        }
        foreach (Transform item in study.level.GetComponentsInChildren<Transform>(true))
            if (item.name == "Interaction brass tab") mute.Add(item.gameObject);
        study.mutedStudyObjects = mute.ToArray(); study.doorwayLabels = doors.ToArray(); study.evidenceNumberLabels = numbers.ToArray();
    }

    private static void VisualBox(Transform parent, string name, Vector3 position, Vector3 size, Material material, bool shadows = true)
    {
        var part = GameObject.CreatePrimitive(PrimitiveType.Cube);
        part.name = name; part.layer = FactoryInvestigationLevel.GroundLayer;
        part.transform.SetParent(parent, false); part.transform.position = position; part.transform.localScale = size;
        Object.DestroyImmediate(part.GetComponent<Collider>());
        var renderer = part.GetComponent<MeshRenderer>(); renderer.sharedMaterial = material;
        renderer.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
    }

    [MenuItem("Tools/Crew/Camera Study/Step 1 - Render and Validate Shots")]
    public static void CaptureAndValidate()
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play mode to capture authored shot references.");
        var study = Object.FindFirstObjectByType<InvestigationCameraStudy>();
        if (study == null) throw new InvalidOperationException("Open the camera study scene first.");
        Directory.CreateDirectory(Output);
        var level = study.level;
        var lines = new System.Collections.Generic.List<string>();
        for (int i = 0; i < study.shots.Length; i++)
        {
            study.SelectShot(i);
            study.SendMessage("UpdateDoorwayLabels", SendMessageOptions.DontRequireReceiver);
            Physics.SyncTransforms();
            var shot = study.shots[i];
            if (!NavMesh.SamplePosition(shot.playerStart, out var hit, .8f, NavMesh.AllAreas)) throw new InvalidOperationException(shot.title + ": player start is not walkable.");
            var camera = level.sceneCamera;
            // Check the figure and each shot's focal point at the actual delivery aspect ratio.
            camera.aspect = 16f / 9;
            Vector3 figure = camera.WorldToViewportPoint(shot.playerStart + Vector3.up * 1.2f);
            Vector3 feet = camera.WorldToViewportPoint(shot.playerStart);
            Vector3 horns = camera.WorldToViewportPoint(shot.playerStart + Vector3.up * 2.55f);
            Vector3 focus = camera.WorldToViewportPoint(shot.lookAt);
            if (figure.z <= 0 || figure.x < .06f || figure.x > .94f || figure.y < .08f || figure.y > .9f)
                throw new InvalidOperationException(shot.title + ": figure is outside the useful frame: " + figure);
            if (feet.y < .055f || horns.y > .94f) throw new InvalidOperationException(shot.title + ": full figure is cropped.");
            if (focus.z <= 0 || focus.x < .05f || focus.x > .95f || focus.y < .05f || focus.y > .95f)
                throw new InvalidOperationException(shot.title + ": focal point is outside the frame.");
            FactoryInvestigationMapBuilder.Render(camera, Output + "/shot-0" + (i + 1) + ".png", 1920, 1080);
            lines.Add("PASS " + shot.title + " | perspective FOV=" + shot.fieldOfView + " | walkable actor start | actor viewport=" + figure + " | focal point in frame");
        }
        study.SelectShot(1);
        study.level.SetCameraOverride(false);
        EditorSceneManager.MarkSceneDirty(study.gameObject.scene);
        EditorSceneManager.SaveScene(study.gameObject.scene);
        File.WriteAllText(Output + "/validation.txt", string.Join("\n", lines));
        Debug.Log("[Camera study] Three perspectives rendered and validated.");
    }
}
