using System.Collections.Generic;
using UnityEngine;

/// <summary>A small live 3D set for a puzzle window, painted with the characters' two-tone and ink shaders.
/// Build parts under <see cref="Root"/>, call Draw from OnGUI and Tick from Update.</summary>
internal sealed class ToonPuzzleStage
{
    internal struct Paint
    {
        public Color lit, shade;
        public Paint(uint lit, uint shade) { this.lit = Rgb(lit); this.shade = Rgb(shade); }
        private static Color Rgb(uint c) => new Color32((byte)(c >> 16), (byte)(c >> 8), (byte)c, 255);
    }

    // Muted factory pigments in the same lit/shade pairs as the character art.
    internal static readonly Paint Enamel = new Paint(0x5E7663, 0x435848), EnamelDark = new Paint(0x3E5145, 0x2E3D35),
        Steel = new Paint(0x98A3A1, 0x69757A), Brass = new Paint(0xC79C58, 0x8F6A3C), Copper = new Paint(0xB3714B, 0x7C4A34),
        Red = new Paint(0xB0523F, 0x78382E), Green = new Paint(0x74A97C, 0x4C7657), Cream = new Paint(0xEBE0C5, 0xC6B797),
        Ink = new Paint(0x292B2B, 0x292B2B), Dull = new Paint(0x4B5552, 0x353D3C), Steam = new Paint(0xF1EEE2, 0xCBCFC6),
        Blue = new Paint(0x5D88A0, 0x3F6076), Yellow = new Paint(0xDDB04E, 0xA37B30), Glow = new Paint(0xFFE27A, 0xFFE27A),
        Wood = new Paint(0xAE7B4C, 0x7A5433), DarkWood = new Paint(0x6E4B31, 0x4D3524), Board = new Paint(0x3F7458, 0x2C5341),
        Black = new Paint(0x343A3A, 0x232828), Amber = new Paint(0xC8722F, 0x92491F), Shade = new Paint(0x35463B, 0x35463B),
        Locker = new Paint(0x56707C, 0x3C515B), LockerDark = new Paint(0x3B4E57, 0x2A3940);

    private const int Layer = 30;
    private const float Distance = 13f;
    /// <summary>World units that always fit from the centre to a side edge.</summary>
    internal const float HalfWidth = 4.26f;
    private static int nextSlot;

    internal readonly Transform Root;
    private readonly Camera camera;
    private readonly float minimumHalfHeight;
    private float halfHeight;
    private readonly Dictionary<Mesh, Mesh> contours = new Dictionary<Mesh, Mesh>();
    private readonly List<Object> owned = new List<Object>();
    private readonly Dictionary<Paint, Material> paints = new Dictionary<Paint, Material>();
    private readonly Shader paintShader, inkShader;
    private readonly Dictionary<float, Material> inks = new Dictionary<float, Material>();
    private RenderTexture texture;
    private Rect area;
    private Vector2 sway;

    /// <param name="halfHeight">World units from the centre to the top edge of the window.</param>
    internal ToonPuzzleStage(string name, float halfHeight, Transform owner)
    {
        this.halfHeight = minimumHalfHeight = halfHeight;
        paintShader = Shader.Find("Crew/Goat Worker Storybook");
        inkShader = Shader.Find("Crew/Goat Worker Ink");
        Root = new GameObject(name + " / toon stage").transform;
        Root.SetParent(owner, false);
        Root.SetPositionAndRotation(new Vector3(1500 + 40 * nextSlot++, 0, 0), Quaternion.identity);
        Vector3 scale = owner != null ? owner.lossyScale : Vector3.one;
        Root.localScale = new Vector3(1 / scale.x, 1 / scale.y, 1 / scale.z);

        camera = new GameObject("Stage camera").AddComponent<Camera>();
        camera.transform.SetParent(Root, false);
        Frame();
        camera.nearClipPlane = 1f;
        camera.farClipPlane = Distance + 6f;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = EnamelDark.shade;
        camera.cullingMask = 1 << Layer;
        camera.allowHDR = false;
        PlaceCamera();
        Root.gameObject.SetActive(false);
    }

    private void Frame() => camera.fieldOfView = 2f * Mathf.Atan(halfHeight / Distance) * Mathf.Rad2Deg;

    internal Transform Group(string name, Vector3 position, Transform parent = null)
    {
        var group = new GameObject(name).transform;
        group.SetParent(parent != null ? parent : Root, false);
        group.localPosition = position;
        return group;
    }

    /// <summary>ink is the contour width in world units. shadowZ drops a painted shadow on a wall at that depth.</summary>
    internal Transform Add(string name, Mesh mesh, Paint paint, Vector3 position, Transform parent = null,
        Quaternion? rotation = null, float ink = .018f, float? shadowZ = null, bool smooth = false)
    {
        Transform part = Piece(name, mesh, PaintMaterial(paint), parent != null ? parent : Root);
        part.localPosition = position;
        part.localRotation = rotation ?? Quaternion.identity;
        if (!contours.TryGetValue(mesh, out Mesh hull))
        {
            owned.Add(mesh);
            contours.Add(mesh, null);
        }
        if (ink > 0f)
        {
            // Smooth shapes already have closed normals, so a reshaped cable keeps its outline.
            if (smooth) hull = mesh;
            else if (hull == null)
            {
                contours[mesh] = hull = ToonMesh.Contour(mesh);
                owned.Add(hull);
            }
            Piece("Ink", hull, InkMaterial(ink), part);
        }
        if (shadowZ.HasValue)
        {
            // Flatten along the view axis, whatever way the part itself is turned.
            Transform wall = Group(name + " / shadow", new Vector3(.07f, -.09f, shadowZ.Value - .004f), Root);
            wall.localScale = new Vector3(1, 1, .002f);
            Transform shadow = Piece("Shadow", mesh, PaintMaterial(Shade), wall);
            shadow.localPosition = Root.InverseTransformPoint(part.position);
            shadow.localRotation = Quaternion.Inverse(Root.rotation) * part.rotation;
            shadow.localScale = part.lossyScale;
        }
        return part;
    }

    /// <summary>A straight pipe between two points of the stage.</summary>
    internal Transform Pipe(Vector3 from, Vector3 to, float radius, Paint paint, float? shadowZ = null)
    {
        Vector3 along = to - from;
        return Add("Pipe", ToonMesh.Disc(radius, along.magnitude, .01f, 20), paint, (from + to) * .5f, null,
            Quaternion.FromToRotation(Vector3.forward, along.normalized), .018f, shadowZ);
    }

    private Transform Piece(string name, Mesh mesh, Material material, Transform parent)
    {
        var piece = new GameObject(name) { layer = Layer };
        piece.transform.SetParent(parent, false);
        piece.AddComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = piece.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        return piece.transform;
    }

    internal void Repaint(Transform part, Paint paint) => part.GetComponent<MeshRenderer>().sharedMaterial = PaintMaterial(paint);

    internal void Reshape(Transform part, Mesh mesh)
    {
        foreach (var filter in part.GetComponentsInChildren<MeshFilter>(true)) filter.sharedMesh = mesh;
    }

    private Material PaintMaterial(Paint paint)
    {
        if (paints.TryGetValue(paint, out var material)) return material;
        material = new Material(paintShader) { hideFlags = HideFlags.HideAndDontSave };
        material.SetColor("_BaseColor", paint.lit);
        material.SetColor("_ShadowColor", paint.shade);
        owned.Add(material);
        return paints[paint] = material;
    }

    private Material InkMaterial(float width)
    {
        if (inks.TryGetValue(width, out var material)) return material;
        material = new Material(inkShader) { hideFlags = HideFlags.HideAndDontSave };
        material.SetFloat("_OutlineWidth", width);
        owned.Add(material);
        return inks[width] = material;
    }

    private void PlaceCamera()
    {
        // A slight look around the set as the pointer moves makes its depth readable.
        camera.transform.localPosition = new Vector3(sway.x * 1.1f, .9f + sway.y * .7f, -Distance);
        camera.transform.localRotation = Quaternion.LookRotation(-camera.transform.localPosition, Vector3.up);
    }

    internal void Tick(bool visible)
    {
        if (Root.gameObject.activeSelf != visible) Root.gameObject.SetActive(visible);
        if (!visible) return;
        Vector2 pointer = InvestigationInput.HasPointer ? InvestigationInput.PointerPosition : new Vector2(Screen.width, Screen.height) * .5f;
        var goal = new Vector2(Mathf.Clamp(pointer.x / Screen.width * 2f - 1f, -1f, 1f), Mathf.Clamp(pointer.y / Screen.height * 2f - 1f, -1f, 1f));
        sway = Vector2.Lerp(sway, goal, 1f - Mathf.Exp(-5f * Time.unscaledDeltaTime));
        PlaceCamera();
    }

    internal void Draw(Rect rect)
    {
        area = rect;
        // Narrow windows step back instead of cropping the sides.
        float fitted = Mathf.Max(minimumHalfHeight, HalfWidth * rect.height / Mathf.Max(1f, rect.width));
        if (!Mathf.Approximately(fitted, halfHeight)) { halfHeight = fitted; Frame(); }
        if (Event.current.type != EventType.Repaint) return;
        int width = Mathf.Max(16, Mathf.RoundToInt(rect.width)), height = Mathf.Max(16, Mathf.RoundToInt(rect.height));
        if (texture == null || texture.width != width || texture.height != height)
        {
            ReleaseTexture();
            texture = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32) { antiAliasing = 8, name = Root.name };
            texture.Create();
            camera.targetTexture = texture;
        }
        GUI.DrawTexture(rect, texture, ScaleMode.StretchToFill, false);
    }

    /// <summary>Pixels per world unit at the middle of the stage, for sizing labels.</summary>
    internal float Scale => area.height / (halfHeight * 2f);

    internal Vector2 Point(Vector3 stagePosition)
    {
        Vector3 view = camera.WorldToViewportPoint(Root.TransformPoint(stagePosition));
        return new Vector2(area.x + view.x * area.width, area.yMax - view.y * area.height);
    }

    internal bool Over(Vector3 stagePosition, float radius) =>
        area.Contains(Event.current.mousePosition) && Vector2.Distance(Event.current.mousePosition, Point(stagePosition)) <= radius * Scale;

    internal bool Over(Vector3 stagePosition, Vector2 size)
    {
        Vector2 offset = Event.current.mousePosition - Point(stagePosition);
        return area.Contains(Event.current.mousePosition) && Mathf.Abs(offset.x) <= size.x * .5f * Scale && Mathf.Abs(offset.y) <= size.y * .5f * Scale;
    }

    internal bool PointerInside => area.Contains(Event.current.mousePosition);

    /// <summary>The stage position under a window point, on the plane at depth z.</summary>
    internal Vector3 Unproject(Vector2 point, float z)
    {
        Ray ray = camera.ViewportPointToRay(new Vector3((point.x - area.x) / area.width, (area.yMax - point.y) / area.height, 0));
        Vector3 origin = Root.InverseTransformPoint(ray.origin), direction = Root.InverseTransformDirection(ray.direction);
        return origin + direction * ((z - origin.z) / direction.z);
    }

    internal static bool Pressed(bool over)
    {
        if (!over || Event.current.type != EventType.MouseDown || Event.current.button != 0) return false;
        Event.current.Use();
        return true;
    }

    private void ReleaseTexture()
    {
        if (texture == null) return;
        if (camera != null) camera.targetTexture = null;
        texture.Release();
        Object.Destroy(texture);
        texture = null;
    }

    /// <summary>One transparent picture of a small set about two units tall. Not for use inside OnGUI.</summary>
    internal static Texture2D Snapshot(string name, int size, System.Action<ToonPuzzleStage> build)
    {
        int slot = nextSlot;
        var stage = new ToonPuzzleStage(name, 1f, null);
        nextSlot = slot;
        // Keep clear of the live sets, which share this layer.
        stage.Root.position = new Vector3(1500, 200, 0);
        build(stage);
        var target = RenderTexture.GetTemporary(size, size, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Default, 8);
        stage.camera.targetTexture = target;
        stage.camera.backgroundColor = Color.clear;
        stage.Root.gameObject.SetActive(true);
        stage.camera.Render();
        RenderTexture previous = RenderTexture.active;
        RenderTexture.active = target;
        var picture = new Texture2D(size, size, TextureFormat.RGBA32, false) { name = name, hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp };
        picture.ReadPixels(new Rect(0, 0, size, size), 0, 0);
        picture.Apply();
        RenderTexture.active = previous;
        stage.camera.targetTexture = null;
        stage.Root.gameObject.SetActive(false);
        RenderTexture.ReleaseTemporary(target);
        stage.Dispose();
        return picture;
    }

    internal void Dispose()
    {
        ReleaseTexture();
        foreach (Object item in owned) if (item != null) Object.Destroy(item);
        owned.Clear();
        if (Root != null) Object.Destroy(Root.gameObject);
    }
}
