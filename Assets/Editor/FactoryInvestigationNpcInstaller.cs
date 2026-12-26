using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

/// <summary>Migrates visuals in place, preserving each witness root, approach, collider and gameplay adapter.</summary>
public static class FactoryInvestigationNpcInstaller
{
    public const string AssetRoot = "Assets/Investigation/NPCs";
    public const string PreviewRoot = "Builds/InvestigationPreviews/NPCs";
    private const string StickmanPath = AssetRoot + "/Prefabs/NPC_Stickman.prefab";
    private sealed class Spec
    {
        public string id, title, hex;
        public Spec(string id, string title, string hex) { this.id = id; this.title = title; this.hex = hex; }
    }
    private static readonly Spec[] Roster = {
        new Spec("NPC_GUARD", "Gece bekçisi", "3995FF"),
        new Spec("NPC_MEDIC", "Sağlık görevlisi", "58D68D"),
        new Spec("NPC_WORKER", "Vardiya işçisi", "FF982E"),
        new Spec("NPC_SHIPPING", "Sevkiyat çalışanı", "35DDE5"),
        new Spec("NPC_TECHNICIAN", "Teknisyen", "B778FF"),
        new Spec("NPC_SUPERVISOR", "Vardiya sorumlusu", "F55C69")
    };

    public static InvestigationNpcDefinition DefinitionFor(string title)
    {
        var spec = Roster.FirstOrDefault(x => x.title == title);
        if (spec == null) throw new InvalidOperationException("Add a persistent NPC identity for: " + title);
        string path = AssetRoot + "/Definitions/" + spec.id + ".asset";
        var definition = AssetDatabase.LoadAssetAtPath<InvestigationNpcDefinition>(path);
        if (definition != null) return definition;
        EnsureFolders();
        definition = ScriptableObject.CreateInstance<InvestigationNpcDefinition>();
        definition.npcId = spec.id; definition.displayName = spec.title;
        definition.storyRole = spec.title + ". Hikâyedeki ayrıntılı rolü ve diyalog zinciri bu sabit kimliğe bağlanır.";
        ColorUtility.TryParseHtmlString("#" + spec.hex, out definition.placeholderColor);
        AssetDatabase.CreateAsset(definition, path);
        return definition;
    }

    private static void EnsureFolders()
    {
        foreach (string directory in new[] { "Definitions", "Materials", "Prefabs" })
            Directory.CreateDirectory(AssetRoot + "/" + directory);
        AssetDatabase.Refresh();
    }

    private static Material MaterialFor(string name, Color color)
    {
        string path = AssetRoot + "/Materials/" + name + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null) { material = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(material, path); }
        material.SetColor("_BaseColor", color); material.SetFloat("_Smoothness", .2f);
        material.EnableKeyword("_EMISSION"); material.SetColor("_EmissionColor", color * .12f);
        EditorUtility.SetDirty(material); return material;
    }

    private static GameObject StickmanPrefab()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(StickmanPath);
        if (prefab != null) return prefab;
        EnsureFolders();
        var root = new GameObject("NPC_Stickman");
        Material body = MaterialFor("Placeholder_Base", Color.white), eyes = MaterialFor("Placeholder_Eyes", new Color(.025f, .03f, .04f));
        try
        {
            Sphere(root.transform, "Head", new Vector3(0, 2.18f, 0), Vector3.one * .48f, body);
            Bone(root.transform, "Neck", new Vector3(0, 1.88f, 0), new Vector3(0, 2.02f, 0), .13f, body);
            Bone(root.transform, "Torso", new Vector3(0, 1.12f, 0), new Vector3(0, 1.9f, 0), .2f, body);
            foreach (int side in new[] { -1, 1 })
            {
                Vector3 shoulder = new Vector3(side * .17f, 1.81f, 0), elbow = new Vector3(side * .42f, 1.48f, .015f), hand = new Vector3(side * .52f, 1.15f, .06f);
                Bone(root.transform, "Upper arm " + side, shoulder, elbow, .13f, body);
                Bone(root.transform, "Forearm " + side, elbow, hand, .12f, body);
                Sphere(root.transform, "Elbow " + side, elbow, Vector3.one * .15f, body);
                Vector3 hip = new Vector3(side * .12f, 1.14f, 0), knee = new Vector3(side * .2f, .64f, .025f), ankle = new Vector3(side * .25f, .14f, 0);
                Bone(root.transform, "Thigh " + side, hip, knee, .145f, body);
                Bone(root.transform, "Shin " + side, knee, ankle, .13f, body);
                Sphere(root.transform, "Knee " + side, knee, Vector3.one * .16f, body);
                Sphere(root.transform, "Foot " + side, ankle + Vector3.forward * .08f, new Vector3(.19f, .2f, .35f), body);
                Sphere(root.transform, "Eye " + side, new Vector3(side * .078f, 2.23f, .222f), Vector3.one * .05f, eyes);
            }
            return PrefabUtility.SaveAsPrefabAsset(root, StickmanPath);
        }
        finally { Object.DestroyImmediate(root); }
    }

    private static void Sphere(Transform root, string name, Vector3 position, Vector3 scale, Material material)
    {
        var part = GameObject.CreatePrimitive(PrimitiveType.Sphere); part.name = name;
        part.transform.SetParent(root, false); part.transform.localPosition = position; part.transform.localScale = scale;
        Object.DestroyImmediate(part.GetComponent<Collider>()); part.GetComponent<Renderer>().sharedMaterial = material;
    }

    private static void Bone(Transform root, string name, Vector3 from, Vector3 to, float thickness, Material material)
    {
        var part = GameObject.CreatePrimitive(PrimitiveType.Cylinder); part.name = name;
        part.transform.SetParent(root, false); part.transform.localPosition = (from + to) * .5f;
        part.transform.localRotation = Quaternion.FromToRotation(Vector3.up, to - from);
        part.transform.localScale = new Vector3(thickness, Vector3.Distance(from, to) / 2, thickness);
        Object.DestroyImmediate(part.GetComponent<Collider>()); part.GetComponent<Renderer>().sharedMaterial = material;
    }

    public static void Configure(InvestigationSpot spot)
    {
        var identity = spot.GetComponent<InvestigationNpcIdentity>();
        if (identity == null)
        {
            // The existing witnesses were instances of the playable goat prefab. Preserve the scene root and its added interaction components.
            if (PrefabUtility.IsPartOfPrefabInstance(spot.gameObject))
                PrefabUtility.UnpackPrefabInstance(PrefabUtility.GetOutermostPrefabInstanceRoot(spot.gameObject), PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            foreach (Transform child in spot.transform.Cast<Transform>().ToArray())
                if (child.GetComponentsInChildren<Renderer>(true).Length > 0 && child.GetComponentsInChildren<InvestigationSpot>(true).Length == 0 && child.GetComponentsInChildren<BlockoutInteractable>(true).Length == 0)
                    Object.DestroyImmediate(child.gameObject);
            // Also support a visual mesh placed directly on the old root.
            if (spot.GetComponent<Renderer>() != null) Object.DestroyImmediate(spot.GetComponent<Renderer>());
            if (spot.GetComponent<MeshFilter>() != null) Object.DestroyImmediate(spot.GetComponent<MeshFilter>());
            identity = spot.gameObject.AddComponent<InvestigationNpcIdentity>();
            identity.definition = DefinitionFor(spot.title); identity.interaction = spot;
            identity.visualRoot = new GameObject("Visual").transform;
            identity.visualRoot.SetParent(spot.transform, false);
        }
        RefreshVisual(identity);
    }

    public static void RefreshVisual(InvestigationNpcIdentity identity)
    {
        if (identity.definition == null || identity.visualRoot == null) throw new InvalidOperationException("NPC identity and Visual root are required.");
        foreach (Transform child in identity.visualRoot.Cast<Transform>().ToArray()) Object.DestroyImmediate(child.gameObject);
        var definition = identity.definition;
        var prefab = definition.modelPrefab != null ? definition.modelPrefab : StickmanPrefab();
        var visual = (GameObject)PrefabUtility.InstantiatePrefab(prefab, identity.gameObject.scene);
        visual.name = definition.modelPrefab != null ? "Model / " + definition.npcId : "Stickman / " + definition.npcId;
        visual.transform.SetParent(identity.visualRoot, false);
        visual.transform.localPosition = definition.modelLocalPosition;
        visual.transform.localRotation = Quaternion.Euler(definition.modelLocalEulerAngles);
        visual.transform.localScale = definition.modelLocalScale;
        if (definition.modelPrefab == null)
        {
            var material = MaterialFor(definition.npcId, definition.placeholderColor);
            foreach (var renderer in visual.GetComponentsInChildren<Renderer>(true))
                if (!renderer.name.StartsWith("Eye ", StringComparison.Ordinal)) renderer.sharedMaterial = material;
        }
        foreach (var item in identity.visualRoot.GetComponentsInChildren<Transform>(true)) item.gameObject.layer = identity.gameObject.layer;
        identity.gameObject.name = "NPC / " + definition.npcId + " / " + definition.displayName;
        EditorUtility.SetDirty(identity);
    }

    [MenuItem("Tools/Crew/NPCs/Update Factory NPC Visuals")]
    public static void UpdateScenes()
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play mode before updating saved NPC visuals.");
        EnsureFolders();
        foreach (var spec in Roster) DefinitionFor(spec.title);
        StickmanPrefab();
        string returnScene = EditorSceneManager.GetActiveScene().path;
        if (EditorSceneManager.GetActiveScene().isDirty) EditorSceneManager.SaveOpenScenes();
        var lines = new List<string>();
        try
        {
            foreach (string path in new[] { FactoryInvestigationMapBuilder.ScenePath, FactoryInvestigationCameraStudyBuilder.StudyScene, FactoryInvestigationDoorCameraBuilder.ScenePath })
            {
                if (!File.Exists(path)) continue;
                var scene = EditorSceneManager.OpenScene(path);
                var map = Object.FindFirstObjectByType<FactoryInvestigationLevel>();
                var player = map.player;
                var witnesses = map.GetComponentsInChildren<InvestigationSpot>(true).Where(x => x.kind == InvestigationSpot.SpotKind.Witness).ToArray();
                foreach (var witness in witnesses)
                {
                    string before = EditorJsonUtility.ToJson(witness);
                    Vector3 position = witness.transform.position; var approach = witness.approach; var original = witness.originalInteraction;
                    var collider = witness.GetComponent<Collider>();
                    Configure(witness);
                    if (EditorJsonUtility.ToJson(witness) != before || witness.transform.position != position || witness.approach != approach || witness.originalInteraction != original || witness.GetComponent<Collider>() != collider)
                        throw new InvalidOperationException("NPC migration changed a gameplay binding: " + witness.title);
                }
                if (map.player != player || PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(player.GetComponentInChildren<GoatWorkerVisualMotion>().gameObject) != "Assets/Characters/GoatFactoryWorker/Prefabs/GoatFactoryWorker.prefab")
                    throw new InvalidOperationException("Playable character was changed.");
                lines.Add(path + " | " + ValidateOpenScene() + " | original witness data, positions, approach points, colliders and adapters unchanged; playable goat retained");
                EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
            }
            AssetDatabase.SaveAssets();
            Directory.CreateDirectory(PreviewRoot); File.WriteAllLines(PreviewRoot + "/validation.txt", lines);
        }
        finally { if (!string.IsNullOrEmpty(returnScene) && File.Exists(returnScene)) EditorSceneManager.OpenScene(returnScene); }
    }

    public static string ValidateOpenScene()
    {
        var map = Object.FindFirstObjectByType<FactoryInvestigationLevel>();
        var witnesses = map.GetComponentsInChildren<InvestigationSpot>(true).Where(x => x.kind == InvestigationSpot.SpotKind.Witness).ToArray();
        var ids = new HashSet<string>(); var colours = new HashSet<Color>();
        foreach (var witness in witnesses)
        {
            var identity = witness.GetComponent<InvestigationNpcIdentity>();
            if (identity == null || identity.definition == null || identity.interaction != witness || identity.visualRoot == null || identity.visualRoot.parent != witness.transform)
                throw new InvalidOperationException("Incomplete NPC identity: " + witness.title);
            if (!ids.Add(identity.StableId) || !colours.Add(identity.definition.placeholderColor)) throw new InvalidOperationException("NPC identities and colours must be distinct.");
            if (identity.visualRoot.childCount != 1 || identity.visualRoot.GetComponentsInChildren<Collider>(true).Length != 0 || identity.visualRoot.GetComponentsInChildren<GoatWorkerVisualMotion>(true).Length != 0)
                throw new InvalidOperationException("NPC visual must be an isolated visual-only prefab: " + witness.title);
            bool correctPlaceholder = Application.isPlaying
                ? identity.visualRoot.GetChild(0).name == "Stickman / " + identity.StableId && identity.visualRoot.GetComponentsInChildren<Renderer>(true).Length >= 15
                : PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(identity.visualRoot.GetChild(0).gameObject) == StickmanPath;
            if (identity.definition.modelPrefab == null && !correctPlaceholder)
                throw new InvalidOperationException("NPC still uses the wrong placeholder: " + witness.title);
        }
        if (witnesses.Length != Roster.Length) throw new InvalidOperationException("Expected six current story NPCs.");
        return "PASS six unique NPC identities, colours and replaceable visuals";
    }

    public static void CaptureRoster()
    {
        Directory.CreateDirectory(PreviewRoot);
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play mode to capture the roster.");
        var sourceCamera = Object.FindFirstObjectByType<FactoryInvestigationLevel>().sceneCamera;
        var originalScene = EditorSceneManager.GetActiveScene();
        var previewScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        var stage = new GameObject("Temporary NPC roster stage");
        try
        {
            for (int i = 0; i < Roster.Length; i++)
            {
                var definition = DefinitionFor(Roster[i].title);
                var instance = Object.Instantiate(definition.modelPrefab != null ? definition.modelPrefab : StickmanPrefab());
                instance.transform.SetParent(stage.transform, false);
                instance.transform.position = new Vector3(1000 + (2.5f - i) * 2.8f, 0, 0);
                if (definition.modelPrefab == null)
                    foreach (var renderer in instance.GetComponentsInChildren<Renderer>())
                        if (!renderer.name.StartsWith("Eye ", StringComparison.Ordinal)) renderer.sharedMaterial = MaterialFor(definition.npcId, definition.placeholderColor);
                var label = new GameObject("Label / " + definition.npcId);
                label.transform.SetParent(stage.transform, false);
                var text = label.AddComponent<TextMesh>(); text.text = definition.npcId + "\n" + definition.displayName;
                text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); text.fontSize = 48; text.characterSize = .04f;
                text.anchor = TextAnchor.MiddleCenter; text.alignment = TextAlignment.Center; text.color = Color.white;
                text.GetComponent<Renderer>().sharedMaterial = text.font.material;
                label.transform.position = instance.transform.position + Vector3.up * 2.9f; label.transform.rotation = Quaternion.Euler(0, 180, 0);
            }
            var camera = Object.Instantiate(sourceCamera.gameObject).GetComponent<Camera>(); camera.name = "Roster camera"; camera.transform.SetParent(stage.transform, false);
            if (camera.GetComponent<AudioListener>() != null) Object.DestroyImmediate(camera.GetComponent<AudioListener>());
            camera.enabled = false; camera.orthographic = true; camera.orthographicSize = 2.65f; camera.aspect = 3; camera.farClipPlane = 50;
            camera.transform.SetPositionAndRotation(new Vector3(1000, 1.4f, 18), Quaternion.LookRotation(new Vector3(0, -.05f, -18)));
            camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = new Color(.055f, .065f, .08f);
            var light = new GameObject("Roster light").AddComponent<Light>(); light.transform.SetParent(stage.transform, false);
            light.type = LightType.Directional; light.intensity = 1.4f; light.transform.rotation = Quaternion.Euler(35, 145, 0);
            FactoryInvestigationMapBuilder.Render(camera, PreviewRoot + "/npc-roster.png", 1920, 640);
            AssetDatabase.SaveAssets();
        }
        finally { EditorSceneManager.CloseScene(previewScene, true); UnityEngine.SceneManagement.SceneManager.SetActiveScene(originalScene); }
    }
}

[CustomEditor(typeof(InvestigationNpcDefinition))]
public sealed class InvestigationNpcDefinitionEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        EditorGUILayout.HelpBox("Model Prefab alanına yeni görsel prefabını koyup aşağıdaki düğmeye basın. NPC kökü, sabit kimliği, diyalog, görev, yaklaşma ve çarpışma bağlantıları korunur. Prefab yalnızca görsel içermelidir.", MessageType.Info);
        using (new EditorGUI.DisabledScope(EditorApplication.isPlaying))
            if (GUILayout.Button("Update NPC visuals in factory scenes")) FactoryInvestigationNpcInstaller.UpdateScenes();
    }
}
