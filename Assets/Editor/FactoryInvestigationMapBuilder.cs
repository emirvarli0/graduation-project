using System;
using System.Collections.Generic;
using System.IO;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

/// <summary>Rebuildable, generously sized three-floor investigation level. All dimensions are metres.</summary>
public static partial class FactoryInvestigationMapBuilder
{
    public const string ScenePath = "Assets/Scenes/FactoryInvestigation.unity";
    public const string AssetRoot = "Assets/Investigation";
    public const string PreviewRoot = "Builds/InvestigationPreviews";
    private const string GoatPath = "Assets/Characters/GoatFactoryWorker/Prefabs/GoatFactoryWorker.prefab";
    private static readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();
    private static readonly List<InvestigationRoom> rooms = new List<InvestigationRoom>();
    private static readonly List<InvestigationStairwell> stairs = new List<InvestigationStairwell>();
    private static FactoryInvestigationLevel level;
    private static Font font;
    private static Transform root;
    private static Material brick, concrete, officeFloor, steel, dark, wood, paper, brass, glass, red, glow;

    [MenuItem("Tools/Crew/Investigation/Build Spacious Factory Map")]
    public static void Build()
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play mode before rebuilding the map.");
        if (SceneManager.GetActiveScene().isDirty) EditorSceneManager.SaveOpenScenes();
        EnsureFolder(AssetRoot + "/Materials");
        EnsureFolder(AssetRoot + "/Textures");
        EnsureFolder(AssetRoot + "/Navigation");
        EnsureFolder(AssetRoot + "/Design");
        ConfigureLayers();
        CreatePalette();
        rooms.Clear(); stairs.Clear();
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        root = new GameObject("FACTORY / MURDER INVESTIGATION / SPACIOUS BLOCKOUT").transform;
        level = root.gameObject.AddComponent<FactoryInvestigationLevel>();
        level.floorRoots = new Transform[3];
        for (int floor = -1; floor <= 1; floor++)
        {
            var floorRoot = Group(root, FactoryInvestigationLevel.FloorName(floor) + " / " + (floor * 8) + "m", Vector3.zero);
            floorRoot.gameObject.layer = FactoryInvestigationLevel.GroundLayer + floor;
            level.floorRoots[floor + 1] = floorRoot;
            BuildCorridor(floorRoot, floor);
        }
        BuildGround(); BuildUpper(); BuildBasement();
        for (int lower = -1; lower <= 0; lower++)
        {
            BuildStairFlight(lower, false);
            BuildStairFlight(lower, true);
        }
        for (int floor = -1; floor <= 1; floor++) BuildStairAccess(floor);
        level.rooms = rooms.ToArray();
        level.stairs = stairs.ToArray();
        CreateCameraAndAtmosphere();
        CreatePlayer();
        QuestRoomBuilder.InstallInvestigationGameplay(level);
        BuildNavigation();
        level.ApplyFloor(0);
        level.previewFloor = 0;
        var view = SceneView.lastActiveSceneView;
        if (view != null) view.LookAt(new Vector3(-24, 0, -11), level.sceneCamera.transform.rotation, 23f, true);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);
        var buildScenes = new List<EditorBuildSettingsScene> { new EditorBuildSettingsScene(ScenePath, true) };
        foreach (var old in EditorBuildSettings.scenes) if (old.path != ScenePath) buildScenes.Add(old);
        EditorBuildSettings.scenes = buildScenes.ToArray();
        AssetDatabase.SaveAssets();
        Selection.activeGameObject = root.gameObject;
        Debug.Log("[Investigation] Built 17 spacious rooms, 3 floors, 2 continuous physical stairwells. " + ScenePath);
    }

    private static void ConfigureLayers()
    {
        var tags = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        var layers = tags.FindProperty("layers");
        string[] names = { "InvestigationBasement", "InvestigationGround", "InvestigationUpper", "InvestigationStairs" };
        for (int i = 0; i < names.Length; i++)
        {
            var entry = layers.GetArrayElementAtIndex(8 + i);
            if (!string.IsNullOrEmpty(entry.stringValue) && entry.stringValue != names[i])
                throw new InvalidOperationException("Layer " + (8 + i) + " is already used by " + entry.stringValue);
            entry.stringValue = names[i];
        }
        tags.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void CreatePalette()
    {
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        brick = Mat("WornBrick", new Color(.34f, .25f, .21f), 0f, .1f);
        brick.mainTexture = Texture("Brick", true); brick.mainTextureScale = new Vector2(3f, 2f);
        concrete = Mat("Concrete", new Color(.37f, .40f, .38f), 0f, .05f);
        concrete.mainTexture = Texture("Concrete", false); concrete.mainTextureScale = new Vector2(5f, 5f);
        officeFloor = Mat("OfficeFloor", new Color(.32f, .31f, .26f), 0f, .12f);
        officeFloor.mainTexture = Texture("Tiles", false); officeFloor.mainTextureScale = new Vector2(6f, 6f);
        steel = Mat("FactoryGreen", new Color(.23f, .33f, .30f), .55f, .28f);
        dark = Mat("BlackenedSteel", new Color(.085f, .12f, .135f), .65f, .25f);
        wood = Mat("OldTimber", new Color(.32f, .20f, .12f), 0f, .1f);
        paper = Mat("AgedPaper", new Color(.78f, .73f, .59f), 0f, 0f);
        brass = Mat("Brass", new Color(.67f, .44f, .18f), .65f, .35f);
        glass = Mat("WindowBlue", new Color(.14f, .27f, .32f), .4f, .65f, .35f);
        red = Mat("OxideRed", new Color(.42f, .13f, .10f), .25f, .2f);
        glow = Mat("WarmLamp", new Color(.94f, .66f, .27f), 0, .2f, 2f);
        materials["Blue"] = Mat("CoolMonitor", new Color(.18f, .43f, .43f), .1f, .4f, .7f);
        materials["Fabric"] = Mat("FadedFabric", new Color(.36f, .40f, .37f), 0, 0);
        materials["Ink"] = Mat("Ink", new Color(.06f, .08f, .085f), 0, 0);
    }

    private static Material Mat(string name, Color color, float metallic, float smoothness, float emission = 0f)
    {
        string path = AssetRoot + "/Materials/" + name + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null) { material = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(material, path); }
        material.SetColor("_BaseColor", color);
        material.SetFloat("_Metallic", metallic); material.SetFloat("_Smoothness", smoothness);
        material.enableInstancing = true;
        if (emission > 0) { material.EnableKeyword("_EMISSION"); material.SetColor("_EmissionColor", color * emission); }
        EditorUtility.SetDirty(material);
        return material;
    }

    private static Texture2D Texture(string name, bool isBrick)
    {
        string path = AssetRoot + "/Textures/" + name + ".png";
        if (!File.Exists(path))
        {
            var texture = new Texture2D(256, 256, TextureFormat.RGB24, false);
            var random = new System.Random(name.GetHashCode());
            for (int y = 0; y < 256; y++) for (int x = 0; x < 256; x++)
            {
                float noise = (float)random.NextDouble() * .13f;
                bool line = isBrick ? y % 32 < 2 || (x + (y / 32 % 2) * 32) % 64 < 2 : x % 64 < 1 || y % 64 < 1;
                float value = line ? .47f : .78f + noise;
                texture.SetPixel(x, y, new Color(value, value, value));
            }
            texture.Apply(); File.WriteAllBytes(path, texture.EncodeToPNG()); Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.wrapMode = TextureWrapMode.Repeat; importer.mipmapEnabled = true; importer.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    private static Transform Group(Transform parent, string name, Vector3 position)
    {
        var item = new GameObject(name).transform;
        item.SetParent(parent, false); item.localPosition = position;
        item.gameObject.layer = parent != null ? parent.gameObject.layer : 0;
        return item;
    }

    private static GameObject Box(Transform parent, string name, Vector3 at, Vector3 size, Material material, bool collider = true)
    {
        var obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
        obj.name = name; obj.layer = parent.gameObject.layer; obj.transform.SetParent(parent, false);
        obj.transform.localPosition = at; obj.transform.localScale = size;
        obj.GetComponent<Renderer>().sharedMaterial = material;
        if (!collider) Object.DestroyImmediate(obj.GetComponent<Collider>());
        return obj;
    }

    private static GameObject Cylinder(Transform parent, string name, Vector3 at, Vector3 size, Material material, bool collider = false)
    {
        var obj = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        obj.name = name; obj.layer = parent.gameObject.layer; obj.transform.SetParent(parent, false);
        obj.transform.localPosition = at; obj.transform.localScale = size;
        obj.GetComponent<Renderer>().sharedMaterial = material;
        if (!collider) Object.DestroyImmediate(obj.GetComponent<Collider>());
        return obj;
    }

    private static void Walkable(Transform parent, string name, Vector3 at, Vector3 size, Material material)
    {
        Box(parent, name, at, size, material).AddComponent<BlockoutWalkable>();
    }

    private static void Text(Transform parent, string message, Vector3 at, float size, Color color, Quaternion rotation)
    {
        var obj = Group(parent, "Label / " + message, at);
        obj.localRotation = rotation;
        var text = obj.gameObject.AddComponent<TextMesh>();
        text.font = font; text.fontSize = 64; text.characterSize = size * .32f;
        text.anchor = TextAnchor.MiddleCenter; text.alignment = TextAlignment.Center;
        text.text = message; text.color = color;
        obj.GetComponent<MeshRenderer>().sharedMaterial = font.material;
    }

    private static void Wall(Transform parent, string name, Vector3 at, Vector3 size, bool cutaway)
    {
        float visible = cutaway ? 1.05f : 4.8f;
        var obj = Box(parent, name, at + Vector3.up * visible * .5f, new Vector3(size.x, visible, size.z), brick);
        // Low foreground meshes let the camera see inside; full-height collision still closes the room.
        var collider = obj.GetComponent<BoxCollider>();
        collider.size = new Vector3(1, 4.8f / visible, 1);
        collider.center = new Vector3(0, (4.8f - visible) / (2 * visible), 0);
        var skirting = Box(parent, "Wall skirting", at + Vector3.up * .16f, new Vector3(size.x + .025f, .32f, size.z + .025f), dark, false);
        var cap = Box(parent, "Wall cap", at + Vector3.up * (visible + .035f), new Vector3(size.x + .05f, .07f, size.z + .05f), dark, false);
        if (!cutaway) obj.AddComponent<InvestigationOccluder>().parts = new[] { obj.GetComponent<Renderer>(), skirting.GetComponent<Renderer>(), cap.GetComponent<Renderer>() };
    }

    private static InvestigationRoom Room(int floor, string id, string name, Rect bounds, string purpose)
    {
        var parent = level.floorRoots[floor + 1];
        var roomRoot = Group(parent, id + " / " + name, new Vector3(bounds.center.x, floor * 8, bounds.center.y));
        var room = roomRoot.gameObject.AddComponent<InvestigationRoom>();
        room.roomId = id; room.displayName = name; room.floor = floor; room.footprint = bounds; room.designPurpose = purpose;
        float w = bounds.width, d = bounds.height;
        Walkable(roomRoot, "Room floor", new Vector3(0, -.3f, 0), new Vector3(w, .6f, d), floor > 0 ? officeFloor : concrete);
        bool north = bounds.yMin >= 0;
        float doorZ = north ? -d / 2 : d / 2;
        float backZ = -doorZ;
        // Every room opens onto the shared six-metre corridor through a 3.6m door.
        float segment = (w - 3.6f) * .5f;
        Wall(roomRoot, "Door wall / west", new Vector3(-(w + 3.6f) / 4, 0, doorZ), new Vector3(segment, 1, .32f), north);
        Wall(roomRoot, "Door wall / east", new Vector3((w + 3.6f) / 4, 0, doorZ), new Vector3(segment, 1, .32f), north);
        Wall(roomRoot, "Rear wall", new Vector3(0, 0, backZ), new Vector3(w, 1, .32f), !north);
        Wall(roomRoot, "West wall / cutaway", new Vector3(-w / 2, 0, 0), new Vector3(.32f, 1, d), true);
        Wall(roomRoot, "East wall", new Vector3(w / 2, 0, 0), new Vector3(.32f, 1, d), true);
        foreach (float x in new[] { -1.9f, 1.9f }) Box(roomRoot, "Door jamb", new Vector3(x, 1.65f, doorZ), new Vector3(.2f, 3.3f, .45f), steel, false);
        Box(roomRoot, "Door lintel", new Vector3(0, 3.45f, doorZ), new Vector3(4, .3f, .45f), dark, false);
        Box(roomRoot, "Room sign", new Vector3(0, 3.72f, doorZ + (north ? -.23f : .23f)), new Vector3(4.9f, .62f, .13f), dark, false);
        Text(roomRoot, name.ToUpperInvariant(), new Vector3(0, 3.72f, doorZ - .32f), .15f, new Color(.86f, .76f, .54f), Quaternion.identity);
        Text(roomRoot, name.ToUpperInvariant(), new Vector3(0, .035f, doorZ + (north ? 2.4f : -2.4f)), .21f, new Color(.69f, .62f, .43f), Quaternion.Euler(90, 0, 0));
        for (int x = -1; x <= 1; x++)
        {
            float atX = x * (w * .28f);
            if (north) Window(roomRoot, new Vector3(atX, 3.1f, backZ - .2f));
            else Box(roomRoot, "Old radiator", new Vector3(atX, .65f, backZ + .5f), new Vector3(1.9f, 1.1f, .4f), steel);
        }
        Lamp(roomRoot, new Vector3(-w * .24f, 4.4f, -d * .16f), new Color(1, .72f, .42f), 5.2f, 17f);
        Lamp(roomRoot, new Vector3(w * .24f, 4.4f, d * .16f), new Color(.58f, .73f, .79f), 3.8f, 16f);
        // These empty transforms are intentional authoring slots, never placeholder text in gameplay.
        room.puzzleAnchors = new Transform[4]; room.characterAnchors = new Transform[3];
        var hooks = Group(roomRoot, "AUTHORING / reserved puzzle and dialogue positions", Vector3.zero);
        for (int i = 0; i < 4; i++) room.puzzleAnchors[i] = Group(hooks, "Puzzle " + (i + 1), new Vector3((i % 2 == 0 ? -1 : 1) * w * .23f, 0, (i < 2 ? -1 : 1) * d * .22f));
        for (int i = 0; i < 3; i++) room.characterAnchors[i] = Group(hooks, "Character " + (i + 1), new Vector3((i - 1) * 3, 0, north ? -2.5f : 2.5f));
        rooms.Add(room);
        return room;
    }

    private static void BuildCorridor(Transform parent, int floor)
    {
        float y = floor * 8;
        Walkable(parent, "Main corridor / 6m clear width", new Vector3(0, y - .3f, 0), new Vector3(68, .6f, 6), concrete);
        for (int side = -1; side <= 1; side += 2)
        {
            Box(parent, "Corridor brass guide", new Vector3(0, y + .012f, side * 2.65f), new Vector3(66, .018f, .065f), brass, false);
            for (int x = -28; x <= 28; x += 8)
            {
                Cylinder(parent, "Overhead utility pipe", new Vector3(x, y + 4.7f, side * 2.4f), new Vector3(.15f, 4f, .15f), steel).transform.localRotation = Quaternion.Euler(0, 0, 90);
                if (side > 0) Lamp(parent, new Vector3(x, y + 4.2f, 0), new Color(1, .7f, .4f), 3.2f, 12f);
            }
        }
        Text(parent, floor == -1 ? "SERVİS KORİDORU" : floor == 0 ? "ANA KORİDOR" : "İDARİ KORİDOR", new Vector3(0, y + .03f, 0), .32f, new Color(.64f, .58f, .43f), Quaternion.Euler(90, 0, 0));
    }

    private static void Window(Transform parent, Vector3 at)
    {
        Box(parent, "Rain-darkened window", at, new Vector3(2.8f, 2f, .1f), glass, false);
        for (int i = -1; i <= 1; i++) Box(parent, "Window mullion", at + Vector3.right * i * 1.35f - Vector3.forward * .06f, new Vector3(.07f, 2.1f, .1f), dark, false);
        for (int i = -1; i <= 1; i++) Box(parent, "Window transom", at + Vector3.up * i - Vector3.forward * .06f, new Vector3(2.9f, .07f, .1f), dark, false);
    }

    private static void Lamp(Transform parent, Vector3 at, Color tint, float intensity, float range)
    {
        Cylinder(parent, "Pendant shade", at + Vector3.up * .14f, new Vector3(.8f, .12f, .8f), dark);
        Cylinder(parent, "Lamp diffuser", at, new Vector3(.55f, .035f, .55f), glow);
        var lightRoot = Group(parent, "Warm/cool practical light", at - Vector3.up * .2f);
        var light = lightRoot.gameObject.AddComponent<Light>();
        light.type = LightType.Point; light.color = tint; light.intensity = intensity * 7f; light.range = range; light.shadows = LightShadows.None;
        light.cullingMask = (1 << parent.gameObject.layer) | 1 | (1 << FactoryInvestigationLevel.StairLayer);
    }

    private static void BuildGround()
    {
        var security = Room(0, "G01", "Güvenlik", new Rect(-32, -21, 16, 18), "Entry, visitor records, guard conversations; multiple encounter zones.");
        Desk(security.transform, new Vector3(-3, 0, -4), false); Shelf(security.transform, new Vector3(5.6f, 0, -6), 3);
        Noticeboard(security.transform, new Vector3(-5, 2.4f, -8.7f)); Chair(security.transform, new Vector3(-3, 0, -6));
        Spot(security, "Ziyaretçi defteri", InvestigationSpot.SpotKind.Evidence, new Vector3(-3, 1.55f, -4), new Vector3(-3, 0, -1.8f), "Son vardiyanın ziyaretçi kayıtları. Bazı satırlar farklı kalemlerle doldurulmuş; daha sonra ifadelerle karşılaştırılabilir.", "visitor-log");
        Witness(security, "Gece bekçisi", new Vector3(3, 0, 0), "Kapılar kapalı. İşçilerin bir kısmı yemekhanede, teknisyen bakım atölyesinde. Önce olay yerini ve vardiya kayıtlarını inceleyebilirsin.", "shift-record", "Vardiya kaydındaki saat ile defterdeki saati birlikte tekrar kontrol etmeliyiz.");

        var lockers = Room(0, "G02", "Soyunma odası", new Rect(-16, -21, 16, 18), "Personal evidence, several locker puzzles, private witness encounters.");
        for (int i = 0; i < 7; i++) Cabinet(lockers.transform, new Vector3(-6 + i * 1.8f, 0, -7.8f), false);
        for (int i = 0; i < 3; i++) { Bench(lockers.transform, new Vector3(-4 + i * 4, 0, -3)); }
        Cabinet(lockers.transform, new Vector3(6, 0, 4.5f), true);
        Spot(lockers, "İşçi dolabı", InvestigationSpot.SpotKind.Puzzle, new Vector3(0, 1.7f, -7.3f), new Vector3(0, 0, -5.2f), "Numaralı bir dolap. İçindeki kişisel eşyalara erişim için sahibinin kimliği ve bir açma yöntemi gerekecek.");

        var infirmary = Room(0, "G03", "Revir", new Rect(0, -21, 16, 18), "Medical records, medicine cabinet and quiet conversations.");
        Bed(infirmary.transform, new Vector3(-4.7f, 0, -5)); Bed(infirmary.transform, new Vector3(-4.7f, 0, 2.3f));
        Desk(infirmary.transform, new Vector3(4, 0, -5), true); Cabinet(infirmary.transform, new Vector3(6, 0, 5.8f), true);
        Spot(infirmary, "Revir kayıtları", InvestigationSpot.SpotKind.Evidence, new Vector3(4, 1.55f, -5), new Vector3(4, 0, -2.8f), "Vardiya sırasında yapılan başvuruların kaydı. Her satırda saat, isim ve kullanılan malzeme bilgisi var. Kayıtlar diğer ifadeleri kontrol etmeye yardımcı olabilir.", "medical-log");
        Witness(infirmary, "Sağlık görevlisi", new Vector3(2, 0, 2), "Revirdeki kayıtları inceleyebilirsin. Bir isim veya saat bulursan hangi başvuruyu aradığını netleştirebiliriz.", "medical-log", "Kayıttaki başvuruyu vardiya çizelgesiyle karşılaştırmak iyi bir başlangıç olur.");

        var canteen = Room(0, "G04", "Yemekhane", new Rect(16, -21, 16, 18), "Social hub for multiple workers, revisitable dialogue and alibi comparisons.");
        for (int x = -1; x <= 1; x++) for (int z = -1; z <= 0; z++)
        { Vector3 p = new Vector3(x * 4.7f, 0, z * 6 + 1); Desk(canteen.transform, p, false); Chair(canteen.transform, p + new Vector3(0, 0, 1.8f)); Chair(canteen.transform, p - new Vector3(0, 0, 1.8f)); }
        Box(canteen.transform, "Serving counter", new Vector3(0, 1, -8), new Vector3(12, 2, 1.2f), steel);
        Witness(canteen, "Vardiya işçisi", new Vector3(-4, 0, 4.5f), "Herkes farklı bir saati hatırlıyor. Duvar saatiyle vardiya kayıtlarının aynı şeyi gösterdiğinden emin değilim.", "shift-record", "Çizelgeyi bulduysan bekçiyle de konuş. Giriş ve vardiya saatlerini o karşılaştırabilir.");
        Witness(canteen, "Sevkiyat çalışanı", new Vector3(4.5f, 0, 4.8f), "Teslim belgeleri sevkiyat masasında. Oraya bakmadan bu gece kimin ne taşıdığı hakkında kesin konuşmak istemiyorum.", "delivery-log", "Belgedeki teslim saatini diğer kayıtlarla birlikte incelemek gerekiyor.");

        var production = Room(0, "G05", "Üretim salonu", new Rect(-32, 3, 16, 18), "Industrial context and multiple machine puzzles; double-height observation void above.");
        level.productionBelowGallery = production.transform;
        Machine(production.transform, new Vector3(-4.5f, 0, 3), false); Machine(production.transform, new Vector3(4, 0, 4.8f), true);
        Box(production.transform, "Overhead crane beam", new Vector3(0, 6, 1), new Vector3(14, .6f, .65f), brass, false);
        for (int side = -1; side <= 1; side += 2) Box(production.transform, "Crane column", new Vector3(side * 6.5f, 3, 1), new Vector3(.45f, 6, .45f), dark);
        Cylinder(production.transform, "Crane cable", new Vector3(-1, 4.5f, 1), new Vector3(.06f, 1.4f, .06f), dark);
        Spot(production, "Pres güvenlik düzeneği", InvestigationSpot.SpotKind.Puzzle, new Vector3(-4.5f, 2.2f, 1.5f), new Vector3(-4.5f, 0, -.7f), "Koruyucu kilit, basınç göstergesi ve bakım erişimi birbirine bağlı. Pres durmuş. Kapağın neden açık olduğunu bakım kaydıyla karşılaştırmalıyım.");

        var crime = Room(0, "G06", "Olay yeri", new Rect(-16, 3, 16, 18), "Central investigation room: preserve sightlines and space for several independent evidence chains.");
        Machine(crime.transform, new Vector3(4.5f, 0, 4.5f), true);
        BodyOutline(crime.transform, new Vector3(-2.5f, .055f, 1.5f));
        Desk(crime.transform, new Vector3(-4, 0, 6), true);
        for (int i = 0; i < 3; i++)
        {
            Vector3 at = new Vector3(-4 + i * 3, .025f, -2.5f);
            Box(crime.transform, "Evidence marker", at + Vector3.up * .17f, new Vector3(.35f, .3f, .25f), brass, false);
            Text(crime.transform, (i + 1).ToString(), at + new Vector3(0, .35f, -.15f), .15f, Color.white, Quaternion.identity);
        }
        Spot(crime, "Olay yerindeki izler", InvestigationSpot.SpotKind.Evidence, new Vector3(-2.5f, .3f, 1.5f), new Vector3(-2.5f, 0, -.8f), "Zemindeki izler makineye doğru uzanıyor. Yakında bir kişisel eşya var. Burada ne olduğunu anlamak için izleri, makineyi ve ifadeleri birlikte incelemeliyim.", "scene-traces");
        Spot(crime, "Yarım kalmış kontrol formu", InvestigationSpot.SpotKind.Evidence, new Vector3(-4, 1.55f, 6), new Vector3(-4, 0, 3.8f), "Bir makine kontrol formu. Vardiya saatleri ve bakım kayıtlarıyla karşılaştırılabilecek bilgiler içeriyor.", "inspection-form");

        var maintenance = Room(0, "G07", "Bakım atölyesi", new Rect(0, 3, 16, 18), "Technician hub, tool comparison, repair puzzles and ample central assembly space.");
        Desk(maintenance.transform, new Vector3(0, 0, 6), false); Noticeboard(maintenance.transform, new Vector3(0, 2.8f, 8.7f));
        Shelf(maintenance.transform, new Vector3(-6, 0, 4), 4); Cabinet(maintenance.transform, new Vector3(6, 0, 6), false);
        GearTable(maintenance.transform, new Vector3(-3.5f, 0, -.5f));
        Witness(maintenance, "Teknisyen", new Vector3(3, 0, 1), "Bakım raporları üst kattaki vardiya ofisinde. Elektrik odasındaki panoyu kontrol etmeden makineleri çalıştırmayalım.", "shift-record", "Raporu buldun. Şimdi kayıtları olay yerindeki kontrol formuyla karşılaştırabiliriz.");
        Spot(maintenance, "Alet panosu", InvestigationSpot.SpotKind.Puzzle, new Vector3(0, 2.6f, 8.1f), new Vector3(0, 0, 3.7f), "Aletlerin yerleri panoya çizilmiş. Bakım çizimiyle masadaki parçalar aynı düzeneğe ait görünüyor. Hangi aletin en son kullanıldığını teknisyen biliyor olabilir.");

        var shipping = Room(0, "G08", "Sevkiyat", new Rect(16, 3, 16, 18), "Delivery records, crate puzzles and a second group conversation area.");
        for (int i = 0; i < 3; i++) Crate(shipping.transform, new Vector3(-5 + i * 4.5f, 0, 5.5f), 1.7f + i * .25f);
        Desk(shipping.transform, new Vector3(4.5f, 0, -.5f), true);
        Box(shipping.transform, "Closed loading shutter", new Vector3(0, 2, 8.7f), new Vector3(6, 4, .18f), steel);
        for (int i = 0; i < 10; i++) Box(shipping.transform, "Shutter slat", new Vector3(0, .3f + i * .38f, 8.55f), new Vector3(5.8f, .045f, .05f), dark, false);
        Spot(shipping, "Teslim belgeleri", InvestigationSpot.SpotKind.Evidence, new Vector3(4.5f, 1.55f, -.5f), new Vector3(4.5f, 0, -2.8f), "Kasaların seri numaraları ve teslim saatleri aynı belgede. Yemekhanedeki sevkiyat çalışanına bu kaydı sorabilirsin.", "delivery-log");
    }

    private static void BuildUpper()
    {
        var parent = level.floorRoots[2];
        // A real void matches the production room below. There is no floor across its centre.
        Wall(parent, "Upper exterior / production gallery", new Vector3(-24, 8, 21), new Vector3(16, 1, .32f), false);
        foreach (float x in new[] { -28f, -24f, -20f }) Window(parent, new Vector3(x, 11.1f, 20.8f));
        Walkable(parent, "Production observation gallery / south", new Vector3(-24, 7.7f, 4.5f), new Vector3(16, .6f, 3), steel);
        Walkable(parent, "Production observation gallery / north", new Vector3(-24, 7.7f, 19.5f), new Vector3(16, .6f, 3), steel);
        Walkable(parent, "Production observation gallery / west", new Vector3(-30.5f, 7.7f, 12), new Vector3(3, .6f, 12), steel);
        Walkable(parent, "Production observation gallery / east", new Vector3(-17.5f, 7.7f, 12), new Vector3(3, .6f, 12), steel);
        Rail(parent, new Vector3(-24, 8, 6), new Vector3(-24, 8, 6) + Vector3.right * 5, 10);
        Rail(parent, new Vector3(-24, 8, 18), new Vector3(-24, 8, 18) + Vector3.right * 5, 10);
        RailAlongZ(parent, new Vector3(-29, 8, 12), 12); RailAlongZ(parent, new Vector3(-19, 8, 12), 12);
        Text(parent, "ÜRETİM GALERİSİ", new Vector3(-24, 8.03f, 4.4f), .23f, new Color(.8f, .7f, .5f), Quaternion.Euler(90, 0, 0));

        var archive = Room(1, "U01", "Arşiv", new Rect(-16, 3, 16, 18), "Multiple document puzzles with wide aisles, open research tables and future character meetings.");
        for (int i = 0; i < 3; i++) Shelf(archive.transform, new Vector3(-5 + i * 5, 0, 6.5f), 5);
        Desk(archive.transform, new Vector3(-4, 0, -.5f), true); Desk(archive.transform, new Vector3(4, 0, -.5f), true);
        Spot(archive, "Bakım dosyaları", InvestigationSpot.SpotKind.Evidence, new Vector3(-4, 1.55f, -.5f), new Vector3(-4, 0, -2.8f), "Eski bakım dosyaları tarih ve makine numarasına göre ayrılmış. Olay yerindeki formu tamamlayan kayıtlar burada aranabilir.", "maintenance-record");
        var control = Room(1, "U02", "Kontrol odası", new Rect(0, 3, 16, 18), "CCTV and access-log comparison, multi-step console puzzles, large clear discussion space.");
        for (int i = 0; i < 4; i++) Monitor(control.transform, new Vector3(-5.2f + i * 3.4f, 0, 5.7f));
        Desk(control.transform, new Vector3(3.6f, 0, -.5f), true); Chair(control.transform, new Vector3(3.6f, 0, 1.6f));
        Spot(control, "Kamera ve erişim konsolu", InvestigationSpot.SpotKind.Puzzle, new Vector3(-2, 2, 5.5f), new Vector3(-2, 0, 2.8f), "Kamera kayıtları ve kapı erişim çizelgesi ayrı konsollarda tutuluyor. Ekranların saatlerini vardiya çizelgesiyle eşleştirmeden kayıtlara güvenemem.");
        var director = Room(1, "U03", "Müdür odası", new Rect(16, 3, 16, 18), "Private records, safe puzzle and several conversation positions; no fixed culprit.");
        Desk(director.transform, new Vector3(0, 0, 4), true); Chair(director.transform, new Vector3(0, 0, 6.4f));
        for (int i = -1; i <= 1; i += 2) Chair(director.transform, new Vector3(i * 2.1f, 0, 1.8f));
        Cabinet(director.transform, new Vector3(6, 0, 6), true); Sofa(director.transform, new Vector3(-5, 0, 0));
        Spot(director, "Özel evrak kasası", InvestigationSpot.SpotKind.Puzzle, new Vector3(6, 1.7f, 5.5f), new Vector3(6, 0, 3.5f), "Kasa kilitli. Masadaki özel yazışmaların bazıları numaralandırılmış. Kasanın neyi sakladığını öğrenmeden bir suçlama yapamam.");

        var shift = Room(1, "U04", "Vardiya ofisi", new Rect(-32, -21, 24, 18), "Supervisor conversations, timecards, report chain and several independent desk puzzles.");
        Desk(shift.transform, new Vector3(-6, 0, -5), true); Desk(shift.transform, new Vector3(5, 0, -5), true);
        Noticeboard(shift.transform, new Vector3(-5, 2.6f, -8.7f)); Shelf(shift.transform, new Vector3(8, 0, 5.6f), 5);
        Spot(shift, "Vardiya çizelgesi ve bakım raporu", InvestigationSpot.SpotKind.Evidence, new Vector3(-6, 1.55f, -5), new Vector3(-6, 0, -2.7f), "İşçilerin vardiya saatleri ve bakım raporu. Bu belgeyi bulduktan sonra bekçi, teknisyen ve yemekhanedeki işçiyle yeniden konuşabilirsin.", "shift-record");
        Witness(shift, "Vardiya sorumlusu", new Vector3(3, 0, 1), "Çizelgeler masada. Bir kayıt tek başına bu gece olanları açıklamayabilir; ifadeleri ve diğer belgeleri de karşılaştır.", "inspection-form", "Kontrol formundaki saat ile çizelgeyi yan yana incelemek gerekiyor.");
        var accounting = Room(1, "U05", "Muhasebe", new Rect(8, -21, 24, 18), "Financial document comparisons, drawers, extra discussion and puzzle space.");
        Desk(accounting.transform, new Vector3(-6, 0, -5), true); Desk(accounting.transform, new Vector3(5, 0, -5), true);
        for (int i = 0; i < 4; i++) Cabinet(accounting.transform, new Vector3(-8 + i * 5, 0, 6.4f), false);
        Spot(accounting, "İrsaliye ve ödeme kayıtları", InvestigationSpot.SpotKind.Evidence, new Vector3(5, 1.55f, -5), new Vector3(5, 0, -2.7f), "Ödemeler ve sevkiyat belgeleri aynı dosyada. Tarihler, tutarlar ve seri numaraları üzerinden iki kayıt grubunu karşılaştırabilirim.", "accounts-record");
        Walkable(parent, "Upper shared landing / future encounters", new Vector3(0, 7.7f, -12), new Vector3(16, .6f, 18), officeFloor);
        Sofa(parent, new Vector3(0, 8, -18));
        Text(parent, "ORTAK BEKLEME ALANI", new Vector3(0, 8.035f, -8), .24f, new Color(.7f, .64f, .47f), Quaternion.Euler(90, 0, 0));
    }

    private static void BuildBasement()
    {
        var electrical = Room(-1, "B01", "Elektrik odası", new Rect(-32, 3, 16, 18), "Fuse and circuit puzzles, access to later control-record investigations.");
        for (int i = 0; i < 3; i++) Panel(electrical.transform, new Vector3(-4.5f + i * 4.5f, 0, 6.6f));
        Desk(electrical.transform, new Vector3(-4, 0, -.5f), true);
        Spot(electrical, "Ana dağıtım panosu", InvestigationSpot.SpotKind.Puzzle, new Vector3(0, 2, 6.1f), new Vector3(0, 0, 3.9f), "Sigorta numaraları duvardaki devre şemasıyla eşleşiyor. Kontrol odasının hattı ayrı bir devrede. Önce hangi hattın güvenle açılabileceğini anlamalıyım.");
        var boiler = Room(-1, "B02", "Kazan dairesi", new Rect(-16, 3, 16, 18), "Pipe routing, pressure and valve puzzles, maintenance evidence and strong industrial landmark.");
        Boiler(boiler.transform, new Vector3(-3.5f, 0, 4.8f)); Boiler(boiler.transform, new Vector3(4.2f, 0, 4.8f));
        Spot(boiler, "Basınç ve vana grubu", InvestigationSpot.SpotKind.Puzzle, new Vector3(-3.5f, 2.2f, 2), new Vector3(-3.5f, 0, -.4f), "Basınç göstergeleri farklı değerler gösteriyor. Boruların üzerindeki oklar akış yönünü işaretliyor; vana sırası bakım çiziminde olmalı.");
        var store = Room(-1, "B03", "Eski depo", new Rect(0, 3, 16, 18), "Obsolete machinery and concealed evidence, open inspection tables and future crate puzzles.");
        Shelf(store.transform, new Vector3(-5.5f, 0, 5.6f), 5); Shelf(store.transform, new Vector3(5.5f, 0, 5.6f), 5);
        Crate(store.transform, new Vector3(0, 0, 6), 2.4f); Desk(store.transform, new Vector3(3.5f, 0, -.5f), true);
        Spot(store, "Eski envanter listesi", InvestigationSpot.SpotKind.Evidence, new Vector3(3.5f, 1.55f, -.5f), new Vector3(3.5f, 0, -2.7f), "Kullanımdan kaldırılan makineler ve malzemelerin listesi. Atölyedeki parça ve aletlerle karşılaştırma yapılabilir.", "old-inventory");
        var pump = Room(-1, "B04", "Pompa odası", new Rect(16, 3, 16, 18), "Pump, drainage and grate puzzles; a visible service route returns to stair B.");
        for (int i = -1; i <= 1; i += 2) Machine(pump.transform, new Vector3(i * 4.2f, 0, 4.5f), false);
        Spot(pump, "Tahliye pompası", InvestigationSpot.SpotKind.Puzzle, new Vector3(4.2f, 1.8f, 3), new Vector3(4.2f, 0, .5f), "Pompa ile tahliye kanalı aynı hatta bağlı. Zemindeki bakım işaretleri servis geçidine uzanıyor. Buradaki son müdahaleyi gösteren bir kayıt bulmalıyım.");
        var parent = level.floorRoots[0];
        Walkable(parent, "Wide basement service passage", new Vector3(0, -8.3f, -12), new Vector3(64, .6f, 18), concrete);
        Wall(parent, "Basement south perimeter", new Vector3(0, -8, -21), new Vector3(64, 1, .35f), true);
        foreach (int side in new[] { -1, 1 })
        {
            Wall(parent, "Basement service return / south jamb", new Vector3(side * 32, -8, -17.5f), new Vector3(.35f, 1, 7), true);
            Wall(parent, "Basement service return / north jamb", new Vector3(side * 32, -8, -6.5f), new Vector3(.35f, 1, 7), true);
        }
        for (int x = -24; x <= 24; x += 8)
        {
            Cylinder(parent, "Service pipe / hot", new Vector3(x, -4.3f, -17), new Vector3(.38f, 4, .38f), red).transform.localRotation = Quaternion.Euler(0, 0, 90);
            Lamp(parent, new Vector3(x, -3.8f, -12), new Color(.63f, .75f, .71f), 3.2f, 14);
        }
        Text(parent, "SERVİS GEÇİDİ", new Vector3(0, -7.97f, -12), .5f, new Color(.58f, .62f, .57f), Quaternion.Euler(90, 0, 0));
        // Keep this optional route genuinely connected to both stair lobbies, not a visual dead end.
        foreach (int side in new[] { -1, 1 })
            Walkable(parent, "Service return to stair lobby", new Vector3(side * 33, -8.3f, -12), new Vector3(4, .6f, 4), concrete);
    }

    private static void BuildStairFlight(int lower, bool west)
    {
        float sign = west ? -1 : 1;
        var group = Group(root, (west ? "A" : "B") + " / stairs " + lower + " to " + (lower + 1), Vector3.zero);
        group.gameObject.layer = FactoryInvestigationLevel.StairLayer;
        var stair = group.gameObject.AddComponent<InvestigationStairwell>(); stair.lowerFloor = lower; stairs.Add(stair);
        float y = lower * 8;
        float outerX = sign * 40.5f, innerX = sign * 36.5f;
        Ramp(group, new Vector3(outerX, y + 2, 0), 18f, 4f, true);
        Ramp(group, new Vector3(innerX, y + 6, 0), 18f, 4f, false);
        Walkable(group, "Mid-flight landing", new Vector3(sign * 38.5f, y + 3.8f, 10.3f), new Vector3(7, .4f, 2.8f), concrete);
        // Both runs are real walkable inclined colliders with independently visible treads.
        for (int step = 0; step < 24; step++)
        {
            float t = (step + .5f) / 24f;
            Box(group, "Lower tread " + step, new Vector3(outerX, y + t * 4 - .04f, -9 + t * 18), new Vector3(2.8f, .12f, .76f), steel, false);
            Box(group, "Upper tread " + step, new Vector3(innerX, y + 4 + t * 4 - .04f, 9 - t * 18), new Vector3(2.8f, .12f, .76f), steel, false);
        }
        for (int edge = -1; edge <= 1; edge += 2)
        {
            StairRail(group, outerX + edge * 1.45f, y, -9, 9, 0, 4);
            StairRail(group, innerX + edge * 1.45f, y, 9, -9, 4, 8);
        }
    }

    private static void Ramp(Transform parent, Vector3 centre, float run, float rise, bool risingNorth)
    {
        float angle = Mathf.Atan2(rise, run) * Mathf.Rad2Deg;
        // Cube's longitudinal Z axis points uphill after this X rotation.
        var ramp = Box(parent, "Navigation stair ramp", centre - Vector3.up * .16f, new Vector3(2.8f, .32f, Mathf.Sqrt(run * run + rise * rise)), dark);
        ramp.transform.localRotation = Quaternion.Euler(risingNorth ? -angle : angle, 0, 0);
        ramp.AddComponent<BlockoutWalkable>();
    }

    private static void BuildStairAccess(int floor)
    {
        float y = floor * 8;
        var parent = level.floorRoots[floor + 1];
        foreach (int side in new[] { -1, 1 })
        {
            var lobby = Group(parent, (side < 0 ? "A" : "B") + " stair lobby", Vector3.zero);
            Walkable(lobby, "Corridor into stair lobby", new Vector3(side * 34, y - .3f, -5), new Vector3(4, .6f, 16), concrete);
            Walkable(lobby, "Flight start / end landing", new Vector3(side * 38.5f, y - .3f, -10.8f), new Vector3(9, .6f, 3.6f), concrete);
            Text(lobby, side < 0 ? "A" : "B", new Vector3(side * 34, y + .03f, 1), .8f, new Color(.9f, .71f, .4f), Quaternion.Euler(90, 0, 0));
            if (floor < 1) StairSpot(lobby, floor, floor + 1, side, -1.1f);
            if (floor > -1) StairSpot(lobby, floor, floor - 1, side, -5f);
        }
    }

    private static void StairSpot(Transform parent, int source, int destination, int side, float z)
    {
        Vector3 at = new Vector3(side * 34.7f, source * 8, z);
        var obj = Group(parent, destination > source ? "Upstairs destination" : "Downstairs destination", at);
        Box(obj, "Stair direction plaque", new Vector3(0, .9f, 0), new Vector3(.75f, 1.8f, .35f), dark, false);
        Text(obj, (destination > source ? "↑" : "↓") + "\n" + FactoryInvestigationLevel.FloorName(destination).ToUpperInvariant(), new Vector3(0, 1.7f, -.22f), .16f, new Color(.95f, .76f, .4f), Quaternion.identity);
        var spot = obj.gameObject.AddComponent<InvestigationSpot>();
        spot.kind = InvestigationSpot.SpotKind.Stairs;
        spot.title = (side < 0 ? "A" : "B") + " merdiveni / " + FactoryInvestigationLevel.FloorName(destination);
        spot.approach = Group(parent, "Stair approach", new Vector3(side * 33.5f, source * 8, z));
        spot.destinationFloor = destination; spot.destination = new Vector3(side * 33.5f, destination * 8, 0);
        var hit = obj.gameObject.AddComponent<BoxCollider>(); hit.isTrigger = true; hit.center = new Vector3(0, 1.4f, 0); hit.size = new Vector3(1.6f, 2.8f, 1.8f);
    }

    private static void StairRail(Transform parent, float x, float baseY, float fromZ, float toZ, float fromY, float toY)
    {
        Vector3 a = new Vector3(x, baseY + fromY + 1.05f, fromZ);
        Vector3 b = new Vector3(x, baseY + toY + 1.05f, toZ);
        var rail = Box(parent, "Inclined handrail", (a + b) / 2, new Vector3(.09f, .09f, Vector3.Distance(a, b)), brass, false);
        rail.transform.localRotation = Quaternion.LookRotation(b - a, Vector3.up);
        for (int i = 0; i <= 8; i++)
        { Vector3 p = Vector3.Lerp(a, b, i / 8f); Box(parent, "Handrail post", p - Vector3.up * .48f, new Vector3(.075f, 1.03f, .075f), dark, false); }
    }

    private static void Rail(Transform parent, Vector3 centre, Vector3 unused, float length)
    {
        Box(parent, "Gallery guardrail", centre + Vector3.up * .95f, new Vector3(length, .1f, .1f), brass, false);
        for (float x = -length / 2; x <= length / 2; x += 2) Box(parent, "Gallery railing post", centre + new Vector3(x, .5f, 0), new Vector3(.08f, 1, .08f), dark, false);
        Box(parent, "Gallery physical edge", centre + Vector3.up * .55f, new Vector3(length, 1.1f, .14f), dark).GetComponent<Renderer>().enabled = false;
    }

    private static void RailAlongZ(Transform parent, Vector3 centre, float length)
    {
        var group = Group(parent, "Gallery side railing", centre); group.localRotation = Quaternion.Euler(0, 90, 0);
        Rail(group, Vector3.zero, Vector3.zero, length);
    }

    private static void Desk(Transform parent, Vector3 at, bool documents)
    {
        var desk = Group(parent, documents ? "Document desk" : "Work table", at);
        Box(desk, "Timber worktop", new Vector3(0, 1.4f, 0), new Vector3(3.2f, .2f, 1.7f), wood, false);
        foreach (float x in new[] { -1.3f, 1.3f }) foreach (float z in new[] { -.6f, .6f }) Box(desk, "Steel leg", new Vector3(x, .65f, z), new Vector3(.13f, 1.3f, .13f), dark, false);
        var collider = desk.gameObject.AddComponent<BoxCollider>(); collider.center = new Vector3(0, .75f, 0); collider.size = new Vector3(3.2f, 1.5f, 1.7f);
        if (documents)
        {
            for (int i = 0; i < 3; i++) Box(desk, "Paper stack", new Vector3(-.8f + i * .8f, 1.53f, -.2f), new Vector3(.55f, .04f + i * .035f, .75f), paper, false);
            Cylinder(desk, "Ink cup", new Vector3(1.05f, 1.67f, .3f), new Vector3(.22f, .15f, .22f), dark);
        }
    }

    private static void Chair(Transform parent, Vector3 at)
    {
        var group = Group(parent, "Worn chair", at);
        Box(group, "Chair seat", new Vector3(0, .65f, 0), new Vector3(.9f, .18f, .85f), wood);
        Box(group, "Chair back", new Vector3(0, 1.2f, .35f), new Vector3(.9f, .9f, .15f), wood, false);
        foreach (float x in new[] { -.34f, .34f }) foreach (float z in new[] { -.3f, .3f }) Box(group, "Chair leg", new Vector3(x, .3f, z), new Vector3(.09f, .6f, .09f), dark, false);
    }

    private static void Bench(Transform parent, Vector3 at)
    {
        Box(parent, "Locker bench", at + Vector3.up * .65f, new Vector3(3.4f, .2f, 1), wood);
        foreach (float side in new[] { -1.2f, 1.2f }) Box(parent, "Bench leg", at + new Vector3(side, .3f, 0), new Vector3(.18f, .6f, .7f), dark, false);
    }

    private static void Cabinet(Transform parent, Vector3 at, bool locked)
    {
        Box(parent, locked ? "Locked cabinet" : "Worker cabinet", at + Vector3.up * 1.5f, new Vector3(1.45f, 3, 1), steel);
        Box(parent, "Cabinet door", at + new Vector3(0, 1.5f, -.52f), new Vector3(1.26f, 2.8f, .08f), dark, false);
        Box(parent, "Handle", at + new Vector3(.43f, 1.5f, -.6f), new Vector3(.07f, .35f, .09f), brass, false);
        for (int i = 0; i < 4; i++) Box(parent, "Vent", at + new Vector3(0, 2.3f + i * .12f, -.58f), new Vector3(.72f, .035f, .025f), steel, false);
        if (locked) Box(parent, "Lock", at + new Vector3(.4f, 1.3f, -.65f), new Vector3(.15f, .2f, .1f), brass, false);
    }

    private static void Shelf(Transform parent, Vector3 at, int columns)
    {
        var group = Group(parent, "Archive / storage shelves", at);
        float width = Mathf.Min(3.7f, columns * .8f);
        Box(group, "Shelf back", new Vector3(0, 1.8f, .35f), new Vector3(width, 3.6f, .18f), wood, false);
        foreach (float x in new[] { -width / 2, width / 2 }) Box(group, "Shelf upright", new Vector3(x, 1.8f, 0), new Vector3(.13f, 3.6f, 1), dark, false);
        for (int row = 0; row < 4; row++)
        {
            Box(group, "Shelf board", new Vector3(0, .3f + row * .85f, 0), new Vector3(width, .12f, 1), wood, false);
            for (int col = 0; col < columns; col++) Box(group, "File / storage box", new Vector3(-width * .4f + col * width * .8f / Mathf.Max(1, columns - 1), .65f + row * .85f, 0), new Vector3(.4f, .6f, .7f), (col + row) % 2 == 0 ? paper : steel, false);
        }
        var collider = group.gameObject.AddComponent<BoxCollider>(); collider.size = new Vector3(width, 3.6f, 1.2f); collider.center = Vector3.up * 1.8f;
    }

    private static void Noticeboard(Transform parent, Vector3 at)
    {
        Box(parent, "Noticeboard backing", at, new Vector3(4.6f, 2.2f, .15f), wood, false);
        for (int i = 0; i < 8; i++) Box(parent, "Pinned paper", at + new Vector3(-1.6f + i % 4 * 1.05f, -.5f + i / 4, -.1f), new Vector3(.7f, .82f, .025f), paper, false);
    }

    private static void Bed(Transform parent, Vector3 at)
    {
        Box(parent, "Revir bed frame", at + Vector3.up * .65f, new Vector3(2.3f, .2f, 4.2f), steel);
        Box(parent, "Revir mattress", at + Vector3.up * .95f, new Vector3(2.1f, .4f, 4), materials["Fabric"], false);
        Box(parent, "Bed pillow", at + new Vector3(0, 1.2f, 1.3f), new Vector3(1.5f, .2f, .8f), paper, false);
        Box(parent, "Privacy screen", at + new Vector3(2, 1.4f, 0), new Vector3(.15f, 2.8f, 3.8f), materials["Fabric"]);
    }

    private static void Sofa(Transform parent, Vector3 at)
    {
        Box(parent, "Conversation sofa", at + Vector3.up * .6f, new Vector3(4.5f, 1.2f, 1.7f), materials["Fabric"]);
        Box(parent, "Sofa back", at + new Vector3(0, 1.2f, .7f), new Vector3(4.5f, 1.3f, .35f), wood, false);
    }

    private static void Machine(Transform parent, Vector3 at, bool lathe)
    {
        var group = Group(parent, lathe ? "Industrial lathe" : "Hydraulic press", at);
        Box(group, "Cast base", new Vector3(0, .55f, 0), new Vector3(3.2f, 1.1f, 2.4f), steel);
        if (lathe)
        {
            Box(group, "Lathe bed", new Vector3(0, 1.65f, 0), new Vector3(4.2f, .5f, 1.6f), dark);
            Box(group, "Headstock", new Vector3(-1.6f, 2.2f, 0), new Vector3(1.2f, 1.4f, 1.5f), steel);
            Cylinder(group, "Work spindle", new Vector3(.3f, 2.4f, 0), new Vector3(.45f, 1.4f, .45f), brass).transform.localRotation = Quaternion.Euler(0, 0, 90);
        }
        else
        {
            foreach (float x in new[] { -1.1f, 1.1f }) Box(group, "Press column", new Vector3(x, 2.5f, 0), new Vector3(.55f, 4, 1), dark);
            Box(group, "Press header", new Vector3(0, 4.35f, 0), new Vector3(3.3f, .8f, 1.6f), steel);
            Cylinder(group, "Press ram", new Vector3(0, 3.1f, 0), new Vector3(.55f, .9f, .55f), brass);
            Box(group, "Pressure plate", new Vector3(0, 2.2f, 0), new Vector3(2, .25f, 1.5f), dark, false);
        }
        Cylinder(group, "Front handwheel", new Vector3(1.2f, 1.5f, -1.3f), new Vector3(.65f, .08f, .65f), red).transform.localRotation = Quaternion.Euler(90, 0, 0);
    }

    private static void Crate(Transform parent, Vector3 at, float size)
    {
        var group = Group(parent, "Old timber crate assembly", at);
        Box(group, "Old timber crate", Vector3.up * size / 2, new Vector3(size, size, size), wood);
        for (int i = -1; i <= 1; i += 2) Box(group, "Crate brace", new Vector3(i * size * .3f, size / 2, -size * .51f), new Vector3(.12f, size, .09f), brass, false);
    }

    private static void Monitor(Transform parent, Vector3 at)
    {
        Box(parent, "Control console base", at + Vector3.up * .8f, new Vector3(2.8f, 1.6f, 1.5f), steel);
        Box(parent, "CRT monitor", at + new Vector3(0, 2.2f, .2f), new Vector3(2, 1.5f, 1.1f), dark, false);
        Box(parent, "CRT screen", at + new Vector3(0, 2.2f, -.37f), new Vector3(1.55f, 1.1f, .06f), materials["Blue"], false);
        for (int i = 0; i < 5; i++) Box(parent, "Console key", at + new Vector3(-.8f + i * .4f, 1.62f, -.4f), new Vector3(.17f, .06f, .17f), i % 2 == 0 ? brass : red, false);
    }

    private static void Panel(Transform parent, Vector3 at)
    {
        Box(parent, "Electrical panel", at + Vector3.up * 1.8f, new Vector3(3.3f, 3.6f, 1), dark);
        for (int row = 0; row < 3; row++) for (int col = 0; col < 4; col++)
        {
            Box(parent, "Fuse block", at + new Vector3(-1 + col * .67f, .7f + row * .95f, -.54f), new Vector3(.4f, .58f, .1f), steel, false);
            Box(parent, "Fuse indicator", at + new Vector3(-1 + col * .67f, .9f + row * .95f, -.62f), new Vector3(.12f, .12f, .05f), glow, false);
        }
    }

    private static void Boiler(Transform parent, Vector3 at)
    {
        Cylinder(parent, "Boiler tank", at + Vector3.up * 2.4f, new Vector3(4, 2.1f, 4), steel, true);
        for (int i = 0; i < 2; i++)
        {
            Cylinder(parent, "Steam pipe", at + new Vector3(i * 1.2f - .6f, 4.7f, 0), new Vector3(.3f, .75f, .3f), dark);
            var valve = Cylinder(parent, "Valve wheel", at + new Vector3(i * 1.3f - .65f, 2.1f, -2.1f), new Vector3(.65f, .08f, .65f), red);
            valve.transform.localRotation = Quaternion.Euler(90, 0, 0);
        }
        Box(parent, "Inspection hatch", at + new Vector3(0, 1.05f, -1.95f), new Vector3(1.4f, 1.1f, .3f), dark, false);
    }

    private static void GearTable(Transform parent, Vector3 at)
    {
        Desk(parent, at, false);
        for (int i = 0; i < 3; i++)
        {
            var gear = Group(parent, "Gear assembly", at + new Vector3(-.8f + i * .8f, 1.56f, 0));
            Cylinder(gear, "Gear centre", Vector3.zero, new Vector3(.65f, .08f, .65f), brass);
            for (int tooth = 0; tooth < 10; tooth++)
            {
                float angle = tooth * Mathf.PI / 5;
                var block = Box(gear, "Gear tooth", new Vector3(Mathf.Sin(angle) * .34f, 0, Mathf.Cos(angle) * .34f), new Vector3(.16f, .15f, .16f), dark, false);
                block.transform.localRotation = Quaternion.Euler(0, tooth * 36, 0);
            }
        }
    }

    private static void BodyOutline(Transform parent, Vector3 at)
    {
        Vector3[] points = { new Vector3(0, 0, 1.4f), new Vector3(-.4f, 0, 1.15f), new Vector3(-.55f, 0, .7f), new Vector3(-1.15f, 0, .25f), new Vector3(-1.3f, 0, -.05f), new Vector3(-.5f, 0, .15f), new Vector3(-.4f, 0, -.7f), new Vector3(-.7f, 0, -1.7f), new Vector3(-.25f, 0, -1.8f), new Vector3(.1f, 0, -.8f), new Vector3(.5f, 0, -1.7f), new Vector3(.85f, 0, -1.6f), new Vector3(.55f, 0, -.5f), new Vector3(.5f, 0, .2f), new Vector3(1.2f, 0, -.2f), new Vector3(1.3f, 0, .15f), new Vector3(.55f, 0, .75f), new Vector3(.4f, 0, 1.15f) };
        for (int i = 0; i < points.Length; i++)
        {
            Vector3 a = at + points[i], b = at + points[(i + 1) % points.Length];
            var line = Box(parent, "Chalk outline", (a + b) / 2, new Vector3(.045f, .013f, Vector3.Distance(a, b)), paper, false);
            line.transform.localRotation = Quaternion.LookRotation(b - a);
        }
    }

    private static void Spot(InvestigationRoom room, string title, InvestigationSpot.SpotKind kind, Vector3 at, Vector3 approach, string text, string evidence = null)
    {
        var obj = Group(room.transform, "INTERACTION / " + title, at);
        var spot = obj.gameObject.AddComponent<InvestigationSpot>();
        spot.title = title; spot.kind = kind; spot.description = text; spot.evidenceId = evidence;
        spot.approach = Group(room.transform, "Approach / " + title, approach);
        var hit = obj.gameObject.AddComponent<BoxCollider>(); hit.isTrigger = true; hit.size = new Vector3(2.3f, 1.6f, 1.7f);
        // A discreet brass tab identifies usable props in a large room without filling future puzzle space.
        Box(obj, "Interaction brass tab", new Vector3(0, .65f, 0), new Vector3(.3f, .14f, .22f), brass, false);
    }

    private static void Witness(InvestigationRoom room, string title, Vector3 at, string text, string requires, string followup)
    {
        var npc = new GameObject("Witness");
        npc.name = "WITNESS / " + title;
        npc.transform.SetParent(room.transform, false); npc.transform.localPosition = at; npc.transform.localRotation = Quaternion.Euler(0, 175, 0);
        SetLayer(npc.transform, room.gameObject.layer);
        var capsule = npc.AddComponent<CapsuleCollider>(); capsule.height = 2.25f; capsule.radius = .52f; capsule.center = Vector3.up * 1.1f;
        var spot = npc.AddComponent<InvestigationSpot>(); spot.kind = InvestigationSpot.SpotKind.Witness; spot.title = title; spot.description = text;
        spot.requiredEvidence = requires; spot.followup = followup;
        spot.approach = Group(room.transform, "Approach / " + title, at + new Vector3(0, 0, -1.8f));
        FactoryInvestigationNpcInstaller.Configure(spot);
        Text(room.transform, title, at + Vector3.up * 2.7f, .16f, new Color(.9f, .8f, .6f), Quaternion.identity);
    }

    private static void SetLayer(Transform parent, int layer)
    {
        parent.gameObject.layer = layer;
        foreach (Transform child in parent) SetLayer(child, layer);
    }

    private static void CreatePlayer()
    {
        var playerRoot = Group(root, "PLAYER / goat investigator", new Vector3(-24, 0, -8));
        playerRoot.gameObject.layer = 0;
        var agent = playerRoot.gameObject.AddComponent<NavMeshAgent>();
        agent.radius = .42f; agent.height = 2.3f; agent.speed = 5.2f; agent.acceleration = 18; agent.angularSpeed = 600;
        agent.stoppingDistance = .2f; agent.baseOffset = 0;
        var visual = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(GoatPath));
        visual.transform.SetParent(playerRoot, false); visual.transform.localRotation = Quaternion.Euler(0, 180, 0); visual.transform.localScale = Vector3.one * 1.18f;
        SetLayer(visual.transform, 0);
        var motion = visual.AddComponent<GoatWorkerVisualMotion>();
        var serialized = new SerializedObject(motion); serialized.FindProperty("agent").objectReferenceValue = agent; serialized.ApplyModifiedPropertiesWithoutUndo();
        var controller = playerRoot.gameObject.AddComponent<InvestigationPlayerController>();
        controller.sceneCamera = level.sceneCamera; controller.level = level;
        playerRoot.gameObject.AddComponent<ClickDestinationIndicator>();
        level.player = controller;
    }

    private static void CreateCameraAndAtmosphere()
    {
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(.48f, .56f, .61f);
        RenderSettings.ambientEquatorColor = new Color(.42f, .46f, .46f);
        RenderSettings.ambientGroundColor = new Color(.24f, .23f, .21f);
        RenderSettings.fog = false;
        var keyRoot = Group(root, "Moon / soft readable environment light", Vector3.zero);
        keyRoot.localRotation = Quaternion.Euler(48, -35, 0);
        var key = keyRoot.gameObject.AddComponent<Light>(); key.type = LightType.Directional; key.intensity = 1.7f; key.color = new Color(.68f, .78f, .85f); key.shadows = LightShadows.Soft;
        var cameraRoot = Group(root, "Main Camera", new Vector3(-41, 25, -30)); cameraRoot.gameObject.tag = "MainCamera";
        var camera = cameraRoot.gameObject.AddComponent<Camera>(); camera.orthographic = true; camera.orthographicSize = 15.5f;
        camera.nearClipPlane = .1f; camera.farClipPlane = 350;
        camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = new Color(.025f, .04f, .05f);
        cameraRoot.localRotation = Quaternion.LookRotation(new Vector3(17, -25, 22), Vector3.up);
        cameraRoot.gameObject.AddComponent<AudioListener>(); camera.GetUniversalAdditionalCameraData().renderPostProcessing = true;
        level.sceneCamera = camera;
        string path = AssetRoot + "/InvestigationAtmosphere.asset";
        var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
        if (profile == null)
        {
            profile = ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.CreateAsset(profile, path);
            var color = profile.Add<ColorAdjustments>(true); color.contrast.value = 12; color.saturation.value = -16; color.postExposure.value = .35f;
            var vignette = profile.Add<Vignette>(true); vignette.intensity.value = .22f; vignette.smoothness.value = .65f;
            var tone = profile.Add<Tonemapping>(true); tone.mode.value = TonemappingMode.ACES;
            foreach (var component in profile.components) AssetDatabase.AddObjectToAsset(component, profile);
            EditorUtility.SetDirty(profile);
        }
        var volume = Group(root, "Noir atmosphere", Vector3.zero).gameObject.AddComponent<Volume>(); volume.isGlobal = true; volume.sharedProfile = profile;
    }

    private static void BuildNavigation()
    {
        Physics.SyncTransforms();
        var surface = root.gameObject.AddComponent<NavMeshSurface>();
        surface.collectObjects = CollectObjects.Children; surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
        surface.layerMask = (1 << 8) | (1 << 9) | (1 << 10) | (1 << 11);
        surface.overrideVoxelSize = true; surface.voxelSize = .12f;
        surface.BuildNavMesh();
        string path = AssetRoot + "/Navigation/FactoryInvestigationNavMesh.asset";
        var saved = AssetDatabase.LoadAssetAtPath<NavMeshData>(path);
        if (saved == null) AssetDatabase.CreateAsset(surface.navMeshData, path);
        else
        {
            surface.RemoveData();
            var generated = surface.navMeshData;
            EditorUtility.CopySerialized(generated, saved); surface.navMeshData = saved; surface.AddData();
            Object.DestroyImmediate(generated);
        }
        EditorUtility.SetDirty(surface);
    }

    [MenuItem("Tools/Crew/Investigation/View Ground Floor")]
    public static void ViewGround() => ViewFloor(0);
    [MenuItem("Tools/Crew/Investigation/View Upper Floor")]
    public static void ViewUpper() => ViewFloor(1);
    [MenuItem("Tools/Crew/Investigation/View Basement")]
    public static void ViewBasement() => ViewFloor(-1);
    public static void ViewFloor(int floor)
    {
        var map = Object.FindFirstObjectByType<FactoryInvestigationLevel>();
        if (map == null) return;
        map.ApplyFloor(floor); map.previewFloor = floor;
        if (SceneView.lastActiveSceneView != null) SceneView.lastActiveSceneView.LookAt(new Vector3(0, floor * 8, 0), map.sceneCamera.transform.rotation, 60, true);
        EditorSceneManager.MarkSceneDirty(map.gameObject.scene);
    }

    [MenuItem("Tools/Crew/Investigation/Capture Map Previews")]
    public static void Capture()
    {
        var map = Object.FindFirstObjectByType<FactoryInvestigationLevel>();
        if (map == null) throw new InvalidOperationException("Open the investigation scene first.");
        Directory.CreateDirectory(PreviewRoot);
        var camera = map.sceneCamera;
        Vector3 position = camera.transform.position; Quaternion rotation = camera.transform.rotation;
        float size = camera.orthographicSize; int mask = camera.cullingMask; int floorBefore = map.currentFloor;
        try
        {
            foreach (int floor in new[] { -1, 0, 1 })
            {
                map.ApplyFloor(floor);
                camera.transform.SetPositionAndRotation(new Vector3(-41, floor * 8 + 66, -58), Quaternion.LookRotation(new Vector3(41, -66, 58)));
                camera.orthographicSize = 38;
                Render(camera, PreviewRoot + "/floor-" + (floor + 1) + "-isometric.png", 1920, 1200);
                camera.transform.SetPositionAndRotation(new Vector3(0, floor * 8 + 85, 0), Quaternion.Euler(90, 0, 0)); camera.orthographicSize = 30;
                Render(camera, PreviewRoot + "/floor-" + (floor + 1) + "-plan.png", 1920, 1200);
            }
            map.ApplyFloor(0);
            camera.transform.SetPositionAndRotation(new Vector3(-24, 0, -11) + new Vector3(-17, 25, -22), Quaternion.LookRotation(new Vector3(17, -25, 22)));
            camera.orthographicSize = 15.5f;
            Render(camera, PreviewRoot + "/investigation-start.png", 1600, 1000);
            camera.transform.SetPositionAndRotation(new Vector3(-8, 0, 12) + new Vector3(-17, 25, -22), Quaternion.LookRotation(new Vector3(17, -25, 22)));
            Render(camera, PreviewRoot + "/crime-room.png", 1600, 1000);
        }
        finally { camera.transform.SetPositionAndRotation(position, rotation); camera.orthographicSize = size; map.ApplyFloor(floorBefore); camera.cullingMask = mask; }
    }

    public static void Render(Camera camera, string path, int width, int height)
    {
        var target = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
        var previous = RenderTexture.active; var previousTarget = camera.targetTexture;
        var image = new Texture2D(width, height, TextureFormat.RGB24, false);
        try { camera.targetTexture = target; camera.Render(); RenderTexture.active = target; image.ReadPixels(new Rect(0, 0, width, height), 0, 0); image.Apply(); File.WriteAllBytes(path, image.EncodeToPNG()); }
        finally { camera.targetTexture = previousTarget; RenderTexture.active = previous; Object.DestroyImmediate(target); Object.DestroyImmediate(image); }
    }

    public static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path).Replace('\\', '/'); EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }
}
