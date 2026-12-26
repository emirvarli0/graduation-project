using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;

/// <summary>Installs the new three-character cast into the authored factory rework scene.</summary>
public static class FactoryChapterOneNpcInstaller
{
    private const string ModelRoot = "Assets/Characters/ChapterOneNPCs/Prefabs/";
    private const string DefinitionRoot = FactoryInvestigationNpcInstaller.AssetRoot + "/Definitions/";
    private const string PreviewRoot = "Builds/FactoryRework/NPCs";

    private sealed class Placement
    {
        public string Id, PreviousId, Name, Role, Prefab, Room;
        public Vector3 PreferredPosition;
        public InvestigationNpcIdentity Identity;
        public InvestigationNpcDefinition Definition;
        public InvestigationRoom Destination;
        public Vector3 Position, Approach;
        public TextMesh Label;
    }

    private static Placement[] Cast()
    {
        return new[]
        {
            new Placement { Id="NPC_SUPERVISOR", PreviousId="NPC_SUPERVISOR",
                Name="Şef Rıfat", Role="Porsuk — vardiya amiri",
                Prefab="Rifat_Badger", Room="R04", PreferredPosition=new Vector3(-27.4f,0,8.8f) },
            new Placement { Id="NPC_MEDIC", PreviousId="NPC_WORKER",
                Name="Hemşire Nermin", Role="Leylek — revir görevlisi",
                Prefab="Nermin_Stork", Room="R08", PreferredPosition=new Vector3(14.5f,0,20.5f) },
            new Placement { Id="NPC_TECHNICIAN", PreviousId="NPC_TECHNICIAN",
                Name="Usta Ziya", Role="Kaplumbağa — kıdemli kazan ustası",
                Prefab="Ziya_Turtle", Room="R12", PreferredPosition=new Vector3(-2.7f,0,-20.2f) }
        };
    }

    [MenuItem("Tools/Crew/NPCs/Install Chapter One Cast")]
    public static void Install() => Install(true);

    internal static void InstallForLayout() => Install(false);

    private static void Install(bool saveScene)
    {
        if (EditorApplication.isPlaying)
            throw new InvalidOperationException("Stop Play mode before installing the cast.");
        var scene = EditorSceneManager.GetActiveScene();
        if (scene.path != FactoryInvestigationMapBuilder.ReworkScene)
            throw new InvalidOperationException("Open FactoryRework first.");
        var map = Object.FindFirstObjectByType<FactoryInvestigationLevel>();
        if (map == null || map.maintenanceInvestigation == null)
            throw new InvalidOperationException("The authored factory mission was not found.");

        var identities = map.GetComponentsInChildren<InvestigationNpcIdentity>(true);
        if (identities.Length != 3)
            throw new InvalidOperationException("The scene must contain exactly three existing witness roots.");
        var cast = Cast();
        Physics.SyncTransforms();
        // Resolve every role, prefab, and accessible location before changing a witness.
        foreach (var item in cast)
        {
            item.Identity = identities.FirstOrDefault(n => n.StableId == item.Id)
                ?? identities.FirstOrDefault(n => n.StableId == item.PreviousId);
            item.Definition = AssetDatabase.LoadAssetAtPath<InvestigationNpcDefinition>(DefinitionRoot + item.Id + ".asset");
            item.Destination = map.rooms.Single(r => r.roomId == item.Room);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ModelRoot + item.Prefab + ".prefab");
            if (item.Identity == null || item.Identity.interaction == null || item.Identity.visualRoot == null ||
                item.Identity.interaction.approach == null || item.Definition == null || prefab == null)
                throw new InvalidOperationException("Missing character or interaction data: " + item.Name);
            var spot = item.Identity.interaction;
            var oldRoom = spot.GetComponentInParent<InvestigationRoom>();
            item.Label = oldRoom.GetComponentsInChildren<TextMesh>(true)
                .Where(t => t.text == spot.title || t.text == item.Name)
                .OrderBy(t => (t.transform.position - spot.transform.position).sqrMagnitude)
                .FirstOrDefault();
            FindPlacement(item, map.player.transform.position);
        }
        if (cast.Select(item => item.Identity).Distinct().Count() != 3)
            throw new InvalidOperationException("Each character must have its own witness root.");

        var player = map.player;
        foreach (var item in cast)
        {
            var identity = item.Identity;
            var spot = identity.interaction;
            var collider = spot.GetComponent<CapsuleCollider>();
            if (collider == null) throw new InvalidOperationException("The witness collider is missing: " + item.Name);
            var interactionAction = spot.maintenanceAction;
            var evidence = spot.evidenceId;
            var originalAdapter = spot.originalInteraction;
            var approach = spot.approach;

            item.Definition.displayName = item.Name;
            item.Definition.storyRole = item.Role;
            item.Definition.modelPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ModelRoot + item.Prefab + ".prefab");
            item.Definition.modelLocalPosition = Vector3.zero;
            // The FBX characters look towards -Z; the witness roots face their approach point.
            item.Definition.modelLocalEulerAngles = new Vector3(0, 180, 0);
            item.Definition.modelLocalScale = Vector3.one * 1.18f;
            EditorUtility.SetDirty(item.Definition);

            // Reuse the original witness, interaction adapter, collider and approach transform.
            identity.definition = item.Definition;
            spot.title = item.Name;
            var characters=item.Destination.transform.Cast<Transform>()
                .FirstOrDefault(child=>child.name=="04 / KARAKTERLER");
            spot.transform.SetParent(characters != null ? characters : item.Destination.transform, true);
            spot.transform.position = item.Position;
            var facing = item.Approach - item.Position;
            facing.y = 0;
            spot.transform.rotation = Quaternion.LookRotation(facing);
            approach.SetParent(spot.transform, true);
            approach.position = item.Approach;
            approach.name = "Approach / " + item.Name;
            SetLayer(spot.transform, item.Destination.gameObject.layer);
            SetLayer(approach, item.Destination.gameObject.layer);
            FactoryInvestigationNpcInstaller.RefreshVisual(identity);

            var visual = identity.visualRoot.GetChild(0);
            var renderers = visual.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0) throw new InvalidOperationException("Empty NPC visual: " + item.Name);
            Bounds bounds = renderers[0].bounds;
            foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
            collider.height = Mathf.Max(2.15f, bounds.size.y);
            collider.center = new Vector3(0, collider.height * .5f, 0);
            if (item.Label != null)
            {
                item.Label.transform.SetParent(spot.transform, true);
                item.Label.transform.position = item.Position + Vector3.up * (bounds.size.y + .30f);
                item.Label.transform.rotation = Quaternion.identity;
                item.Label.name = "Label / " + item.Name;
                item.Label.text = item.Name;
                SetLayer(item.Label.transform, item.Destination.gameObject.layer);
            }
            if (spot.maintenanceAction != interactionAction || spot.evidenceId != evidence ||
                spot.originalInteraction != originalAdapter || spot.approach != approach)
                throw new InvalidOperationException("A witness's existing gameplay adapter was changed.");
            EditorUtility.SetDirty(spot);
            EditorUtility.SetDirty(collider);
        }
        if (map.player != player) throw new InvalidOperationException("The playable character was changed.");
        Physics.SyncTransforms();
        RefreshNavigation(map);
        var report = Validate(map);
        EditorSceneManager.MarkSceneDirty(scene);
        if(saveScene)
        {
            if (!EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException("Saving the updated factory scene failed.");
            AssetDatabase.SaveAssets();
            Capture(map);
        }
        Debug.Log(report);
    }

    private static void FindPlacement(Placement item, Vector3 playerPosition)
    {
        // Keep the character and its approach inside the brief's room and off the furniture.
        if (!NavMesh.SamplePosition(playerPosition, out var player, 1f, NavMesh.AllAreas))
            throw new InvalidOperationException("Player is outside the navigation surface.");
        var current = item.Identity.interaction;
        if (item.Identity.StableId == item.Id && current.GetComponentInParent<InvestigationRoom>() == item.Destination
            && Vector3.Distance(current.transform.position, item.PreferredPosition) < .8f
            && VisibleFromCamera(item, current.transform.position)
            && NavMesh.SamplePosition(current.approach.position, out var currentApproach, .4f, NavMesh.AllAreas))
        {
            var existingPath = new NavMeshPath();
            if (NavMesh.CalculatePath(player.position, currentApproach.position, NavMesh.AllAreas, existingPath)
                && existingPath.status == NavMeshPathStatus.PathComplete)
            {
                item.Position = new Vector3(current.transform.position.x, item.Destination.transform.position.y, current.transform.position.z);
                item.Approach = currentApproach.position;
                return;
            }
        }
        var offsets = new List<Vector3> { Vector3.zero };
        for (float x = -2f; x <= 2f; x += .5f)
        for (float z = -2f; z <= 2f; z += .5f)
            offsets.Add(new Vector3(x, 0, z));
        foreach (var offset in offsets.OrderBy(p => p.sqrMagnitude))
        {
            var desired = item.PreferredPosition + offset;
            if (!Inside(item.Destination, desired) || !NavMesh.SamplePosition(desired, out var standing, .4f, NavMesh.AllAreas))
                continue;
            if (!Inside(item.Destination, standing.position) || !ClearStanding(item.Identity.transform, standing.position)
                || !VisibleFromCamera(item, standing.position))
                continue;
            foreach (var dir in new[] { Vector3.back, Vector3.left, Vector3.right, Vector3.forward })
            {
                var approach = standing.position + dir * 1.8f;
                if (!Inside(item.Destination, approach) || !NavMesh.SamplePosition(approach, out var reachable, .4f, NavMesh.AllAreas))
                    continue;
                if (!Inside(item.Destination, reachable.position) || !ClearStanding(item.Identity.transform, reachable.position))
                    continue;
                var path = new NavMeshPath();
                if (!NavMesh.CalculatePath(player.position, reachable.position, NavMesh.AllAreas, path) ||
                    path.status != NavMeshPathStatus.PathComplete) continue;
                item.Position = new Vector3(standing.position.x, item.Destination.transform.position.y, standing.position.z);
                item.Approach = reachable.position;
                return;
            }
        }
        throw new InvalidOperationException("No reachable clear position in " + item.Destination.displayName + " for " + item.Name);
    }

    private static bool Inside(InvestigationRoom room, Vector3 point)
    {
        var bounds = room.footprint;
        bounds.xMin += .65f; bounds.xMax -= .65f;
        bounds.yMin += .65f; bounds.yMax -= .65f;
        return bounds.Contains(new Vector2(point.x, point.z));
    }

    private static bool ClearStanding(Transform ownRoot, Vector3 point)
    {
        return !Physics.OverlapCapsule(point + Vector3.up * .65f, point + Vector3.up * 1.85f,
            .43f, ~0, QueryTriggerInteraction.Ignore).Any(c => !c.transform.IsChildOf(ownRoot));
    }

    private static bool VisibleFromCamera(Placement item, Vector3 position)
    {
        // The normal game camera looks from the southwest along this fixed direction.
        var direction = new Vector3(-17, 25, -22).normalized;
        int mask = (1 << item.Destination.gameObject.layer) | 1;
        foreach (float height in new[] { .65f, 1.25f, 1.8f })
        {
            var rayStart = position + Vector3.up * height;
            bool blocked = Physics.RaycastAll(rayStart, direction, 50f, mask, QueryTriggerInteraction.Ignore)
                .Any(hit => !hit.collider.transform.IsChildOf(item.Identity.transform)
                    && hit.collider.GetComponent<InvestigationClickThrough>() == null);
            if (blocked) return false;
        }
        return true;
    }

    private static void SetLayer(Transform root, int layer)
    {
        foreach (var child in root.GetComponentsInChildren<Transform>(true)) child.gameObject.layer = layer;
    }

    private static void RefreshNavigation(FactoryInvestigationLevel map)
    {
        var surface = map.GetComponent<NavMeshSurface>();
        var stored = surface.navMeshData;
        if (stored == null || !AssetDatabase.Contains(stored))
            throw new InvalidOperationException("The saved factory navigation asset is missing.");
        surface.BuildNavMesh();
        var rebuilt = surface.navMeshData;
        if (rebuilt == null) throw new InvalidOperationException("Rebuilding navigation failed.");
        if (rebuilt == stored) return;
        surface.RemoveData();
        EditorUtility.CopySerialized(rebuilt, stored);
        stored.name = Path.GetFileNameWithoutExtension(AssetDatabase.GetAssetPath(stored));
        surface.navMeshData = stored;
        surface.AddData();
        Object.DestroyImmediate(rebuilt);
        EditorUtility.SetDirty(stored);
        EditorUtility.SetDirty(surface);
    }

    private static string Validate(FactoryInvestigationLevel map)
    {
        var expected = Cast();
        var active = map.GetComponentsInChildren<InvestigationNpcIdentity>(true);
        if (active.Length != expected.Length) throw new InvalidOperationException("Expected three chapter-one witnesses.");
        var lines = new List<string>();
        foreach (var item in expected)
        {
            var identity = active.Single(n => n.StableId == item.Id);
            var room = identity.GetComponentInParent<InvestigationRoom>();
            var child = identity.visualRoot.GetChild(0).gameObject;
            var path = new NavMeshPath();
            bool reachable = NavMesh.SamplePosition(identity.interaction.approach.position, out var end, .6f, NavMesh.AllAreas)
                && NavMesh.CalculatePath(map.player.transform.position, end.position, NavMesh.AllAreas, path)
                && path.status == NavMeshPathStatus.PathComplete;
            if (room.roomId != item.Room || PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(child) != ModelRoot + item.Prefab + ".prefab"
                || identity.visualRoot.childCount != 1 || identity.visualRoot.GetComponentsInChildren<Collider>(true).Length != 0
                || identity.interaction != identity.GetComponent<InvestigationSpot>() || !reachable
                || !CanPickFromApproach(map, identity))
                throw new InvalidOperationException("Invalid character placement: " + item.Name);
            lines.Add(item.Name + " / " + room.displayName + " / reachable and camera-pickable at " + identity.transform.position);
        }
        string routeReport = FactoryInvestigationMapBuilder.ValidateRework();
        Directory.CreateDirectory(PreviewRoot);
        string result = "PASS: three named NPCs, correct rooms, original witness adapters, accessible and camera-pickable approaches. " + routeReport;
        File.WriteAllLines(PreviewRoot + "/validation.txt", new[] { result }.Concat(lines));
        return result;
    }

    private static bool CanPickFromApproach(FactoryInvestigationLevel map, InvestigationNpcIdentity identity)
    {
        var camera = map.sceneCamera;
        var oldPosition = camera.transform.position;
        var oldRotation = camera.transform.rotation;
        var offset = new Vector3(-17, 25, -22);
        try
        {
            camera.transform.SetPositionAndRotation(identity.interaction.approach.position + offset, Quaternion.LookRotation(-offset));
            var capsule = identity.GetComponent<CapsuleCollider>();
            Bounds bounds = capsule.bounds;
            foreach (float height in new[] { .2f, .5f, .8f })
            {
                Vector3 point = new Vector3(bounds.center.x, Mathf.Lerp(bounds.min.y, bounds.max.y, height), bounds.center.z);
                Vector3 pixel = camera.WorldToScreenPoint(point);
                if (pixel.z > 0 && map.player.TryResolvePointer(pixel, out var picked, out _) && picked == identity.interaction)
                    return true;
            }
            return false;
        }
        finally { camera.transform.SetPositionAndRotation(oldPosition, oldRotation); }
    }

    internal static void Capture(FactoryInvestigationLevel map)
    {
        Directory.CreateDirectory(PreviewRoot);
        var camera = map.sceneCamera;
        var oldPosition = camera.transform.position;
        var oldRotation = camera.transform.rotation;
        float oldSize = camera.orthographicSize;
        try
        {
            foreach (var item in Cast())
            {
                var identity = map.GetComponentsInChildren<InvestigationNpcIdentity>(true).Single(n => n.StableId == item.Id);
                var focus = identity.transform.position + Vector3.up;
                camera.orthographicSize = 4.5f;
                camera.transform.SetPositionAndRotation(focus + new Vector3(-6, 7, -9),
                    Quaternion.LookRotation(new Vector3(6, -7, 9)));
                FactoryInvestigationMapBuilder.Render(camera, PreviewRoot + "/" + item.Prefab + ".png", 1280, 720);
            }
        }
        finally
        {
            camera.transform.SetPositionAndRotation(oldPosition, oldRotation);
            camera.orthographicSize = oldSize;
        }
    }
}
