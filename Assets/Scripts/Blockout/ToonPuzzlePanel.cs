using System;
using System.Collections.Generic;
using UnityEngine;
using Stage = ToonPuzzleStage;

/// <summary>Puzzle window drawn as a live toon model. Subclasses build the set once, animate it and read clicks;
/// keys, dials, captions, sparks, steam and the closing pause are shared.</summary>
public abstract class ToonPuzzlePanel : InvestigationPuzzlePanel
{
    private protected sealed class Key
    {
        public Transform cap;
        public Vector3 at;
        public Vector2 size;
        public Stage.Paint paint;
        public string label;
        public float press, text;
        public bool round, hovered, selected;
    }

    private protected sealed class Dial
    {
        public Transform needle;
        public float max, shown, velocity;
    }

    private protected readonly struct Zone
    {
        public readonly float from, to;
        public readonly Stage.Paint paint;
        public Zone(float from, float to, Stage.Paint paint) { this.from = from; this.to = to; this.paint = paint; }
    }

    private struct Text
    {
        public Vector3 at;
        public float width, height, size;
        public Func<string> content;
        public bool light;
        public TextAnchor anchor;
    }

    private const float CapZ = -.24f;
    private protected ToonPuzzleStage stage;
    private readonly List<Key> keys = new List<Key>();
    private readonly List<Text> captions = new List<Text>();
    private readonly Dictionary<int, GUIStyle> styles = new Dictionary<int, GUIStyle>();
    private readonly Transform[] puffs = new Transform[6], sparks = new Transform[9];
    private Vector3 burstAt;
    private float burstTime = -10f, settleAt;
    private bool burstSteam;
    private Action settled;

    /// <summary>Last pointer position inside the window, in GUI pixels.</summary>
    private protected Vector2 Pointer { get; private set; }
    private protected bool PointerInside { get; private set; }

    protected override bool DrawsOwnFaults => true;
    protected override bool Locked => settled != null;

    private protected abstract void Build();
    private protected abstract void Animate(float dt);
    private protected abstract void Interact();

    /// <summary>Hold the finished model on screen for a moment, then close the puzzle.</summary>
    private protected void Settle(string message, Action done, float seconds = 1.1f)
    {
        if (Locked) return;
        feedback = message;
        settled = done;
        settleAt = Time.unscaledTime + seconds;
    }

    protected override void Update()
    {
        base.Update();
        if (settled != null && Time.unscaledTime >= settleAt)
        {
            Action done = settled;
            settled = null;
            done();
        }
        if (stage == null) return;
        stage.Tick(IsOpen);
        if (!IsOpen) return;
        float dt = Time.unscaledDeltaTime;
        foreach (Key key in keys)
        {
            key.press = Mathf.MoveTowards(key.press, 0f, dt * 5f);
            key.cap.localPosition = key.at + Vector3.forward * (CapZ + .08f * Mathf.Max(key.press, key.selected ? .7f : 0f));
            float raise = key.hovered && !Locked ? 1.06f : 1f;
            key.cap.localScale = Vector3.Lerp(key.cap.localScale, new Vector3(raise, raise, 1f), Mathf.Clamp01(dt * 14f));
        }
        Animate(dt);
        AnimateBurst();
    }

    protected sealed override bool DrawPuzzle(Rect area)
    {
        if (stage == null)
        {
            stage = new ToonPuzzleStage(GetType().Name, 1.77f, FactoryInvestigationLevel.Instance.transform);
            Build();
            for (int i = 0; i < puffs.Length; i++) puffs[i] = stage.Add("Steam", ToonMesh.Sphere(.2f, 16), Stage.Steam, Vector3.zero);
            for (int i = 0; i < sparks.Length; i++) sparks[i] = stage.Add("Spark", ToonMesh.Box(new Vector3(.035f, .17f, .02f), .008f), Stage.Glow, Vector3.zero, ink: .008f);
            foreach (var part in puffs) part.gameObject.SetActive(false);
            foreach (var part in sparks) part.gameObject.SetActive(false);
            stage.Tick(true);
        }
        stage.Draw(area);
        Pointer = Event.current.mousePosition;
        PointerInside = stage.PointerInside;
        if (Event.current.type == EventType.Repaint)
            foreach (Text text in captions) Write(text.at, text.width, text.height, text.size, text.content(), text.light, text.anchor);
        Interact();
        return IsOpen && !Solved;
    }

    // ---- Text -------------------------------------------------------------
    /// <summary>Sizes are world units, so lettering scales with the model.</summary>
    private protected void Write(Vector3 at, float width, float height, float size, string text, bool light = false,
        TextAnchor anchor = TextAnchor.MiddleCenter, Font font = null)
    {
        int pixels = Mathf.Max(8, Mathf.RoundToInt(stage.Scale * size));
        int id = pixels * 64 + (int)anchor * 4 + (light ? 2 : 0) + (font != null ? 1 : 0);
        if (!styles.TryGetValue(id, out GUIStyle style))
        {
            style = IndustrialUiArt.StableText(new GUIStyle(button) { fontSize = pixels, alignment = anchor, wordWrap = true, padding = new RectOffset(0, 0, 0, 0) },
                light ? IndustrialUiArt.Parchment : IndustrialUiArt.Ink);
            if (font != null) style.font = font;
            styles.Add(id, style);
        }
        Vector2 p = stage.Point(at);
        width *= stage.Scale; height *= stage.Scale;
        GUI.Label(new Rect(p.x - width * .5f, p.y - height * .5f, width, height), text, style);
    }

    /// <summary>Lettering that is drawn every frame.</summary>
    private protected void Caption(Vector3 at, float width, float height, float size, Func<string> content, bool light = false,
        TextAnchor anchor = TextAnchor.MiddleCenter) =>
        captions.Add(new Text { at = at, width = width, height = height, size = size, content = content, light = light, anchor = anchor });

    private protected void Plate(Vector3 at, float width, Func<string> content, float height = .27f, float size = .135f)
    {
        stage.Add("Plate", ToonMesh.Box(new Vector3(width, height, .08f), .025f), Stage.Cream, at, ink: .016f, shadowZ: 0);
        Caption(at + Vector3.back * .05f, width, height, size, content);
    }

    // ---- Shared props --------------------------------------------------------
    private protected void Backdrop(Stage.Paint panel, Stage.Paint wall)
    {
        stage.Add("Wall", ToonMesh.Box(new Vector3(16f, 9f, .2f), .02f), wall, new Vector3(0, 0, .24f), ink: 0);
        stage.Add("Panel", ToonMesh.Box(new Vector3(8.2f, 3.38f, .2f), .05f), panel, new Vector3(0, 0, .1f), ink: .025f);
        foreach (float x in new[] { -3.95f, 3.95f })
        foreach (float y in new[] { -1.54f, 1.54f })
            stage.Add("Bolt", ToonMesh.Disc(.065f, .08f), Stage.Brass, new Vector3(x, y, -.03f), shadowZ: 0);
    }

    private protected Transform Lamp(Vector3 at)
    {
        stage.Add("Lamp socket", ToonMesh.Disc(.115f, .12f), Stage.Steel, at + Vector3.back * .06f, shadowZ: 0);
        return stage.Add("Lamp", ToonMesh.Sphere(.08f), Stage.Dull, at + Vector3.back * .13f, ink: .012f);
    }

    private protected Dial AddDial(Vector3 at, float scale, float max, int step, int major, float value, params Zone[] zones)
    {
        Transform root = stage.Group("Dial", at);
        root.localScale = Vector3.one * scale;
        stage.Add("Case", ToonMesh.Lathe(48, new Vector2(.49f, -.24f), new Vector2(.53f, -.34f), new Vector2(.59f, -.34f),
            new Vector2(.64f, -.26f), new Vector2(.64f, 0)), Stage.Brass, Vector3.zero, root, ink: .022f, shadowZ: 0);
        stage.Add("Face", ToonMesh.Disc(.53f, .04f, .005f, 48), Stage.Cream, new Vector3(0, 0, -.22f), root, ink: 0);
        foreach (Zone zone in zones)
            stage.Add("Zone", ToonMesh.Band(.37f, .47f, DialAngle(zone.from, max), DialAngle(zone.to, max)), zone.paint, new Vector3(0, 0, -.244f), root, ink: 0);
        for (int i = 0; i * step <= max; i++)
        {
            float angle = DialAngle(i * step, max);
            bool large = i % major == 0;
            stage.Add("Tick", ToonMesh.Box(new Vector3(large ? .022f : .012f, large ? .10f : .06f, .004f), .001f), Stage.Ink,
                ToonMesh.Clock(angle) * (large ? .42f : .44f) + Vector3.back * .249f, root, Quaternion.Euler(0, 0, -angle), 0);
        }
        var dial = new Dial { max = max, shown = value, needle = stage.Group("Needle", new Vector3(0, 0, -.27f), root) };
        stage.Add("Blade", ToonMesh.Box(new Vector3(.034f, .44f, .015f), .004f), Stage.Red, new Vector3(0, .15f, 0), dial.needle, ink: .006f);
        stage.Add("Pivot", ToonMesh.Disc(.055f, .05f, .012f, 24), Stage.Brass, new Vector3(0, 0, -.02f), dial.needle, ink: .008f);
        return dial;
    }

    private static float DialAngle(float value, float max) => -130f + 260f * Mathf.Clamp01(value / max);

    private protected static void Aim(Dial dial, float value, float dt, float tremble = 0f)
    {
        dial.shown = Mathf.SmoothDamp(dial.shown, value, ref dial.velocity, .2f, Mathf.Infinity, dt);
        float shake = tremble > 0f ? Mathf.Sin(Time.unscaledTime * 70f) * tremble : Mathf.Sin(Time.unscaledTime * 2.3f + dial.max) * .6f;
        dial.needle.localRotation = Quaternion.Euler(0, 0, -DialAngle(dial.shown, dial.max) + shake);
    }

    /// <summary>For round keys size.x is the diameter.</summary>
    private protected Key AddKey(string label, Vector3 at, Vector2 size, Stage.Paint paint, float text = .15f, bool round = false)
    {
        Mesh well = round ? ToonMesh.Disc(size.x * .5f + .05f, .14f, .03f) : ToonMesh.Box(new Vector3(size.x + .1f, size.y + .1f, .14f), .03f);
        Mesh cap = round ? ToonMesh.Disc(size.x * .5f, .14f, .035f) : ToonMesh.Box(new Vector3(size.x, size.y, .14f), .035f);
        stage.Add("Key well", well, Stage.Dull, at + Vector3.back * .14f, shadowZ: 0);
        var key = new Key { cap = stage.Add("Key", cap, paint, at + Vector3.forward * CapZ), at = at, size = size, paint = paint, label = label, text = text, round = round };
        keys.Add(key);
        return key;
    }

    /// <summary>A raised arrow on a key, pointing up when clockwise is zero.</summary>
    private protected void Arrow(Key key, float clockwise, float size = .12f) =>
        stage.Add("Arrow", ToonMesh.Extrude(.03f, new Vector2(0, size), new Vector2(size, -size * .7f), new Vector2(-size, -size * .7f)),
            Stage.Ink, Vector3.back * .08f, key.cap, Quaternion.Euler(0, 0, -clockwise), 0);

    /// <summary>Draws the key's label and reports a click on it, or on another part that stands for it.</summary>
    private protected bool Clicked(Key key, bool alsoOver = false)
    {
        Vector3 face = key.cap.localPosition + Vector3.back * .08f;
        if (Event.current.type == EventType.Repaint && !string.IsNullOrEmpty(key.label))
            Write(face, key.size.x, key.size.y, key.text, key.label, key.paint.lit.grayscale < .62f);
        bool over = alsoOver || (key.round ? stage.Over(face, key.size.x * .5f + .04f) : stage.Over(face, key.size));
        if (Event.current.type == EventType.Repaint) key.hovered = over;
        if (Locked || !Stage.Pressed(over)) return false;
        key.press = 1f;
        return true;
    }

    /// <summary>Click on any other part of the model.</summary>
    private protected bool ClickedAt(Vector3 at, Vector2 size) => !Locked && Stage.Pressed(stage.Over(at, size));

    // ---- Steam and sparks -----------------------------------------------------
    private protected void Burst(Vector3 at, bool steam)
    {
        burstAt = at;
        burstSteam = steam;
        burstTime = Time.unscaledTime;
    }

    private void AnimateBurst()
    {
        float age = Time.unscaledTime - burstTime;
        for (int i = 0; i < puffs.Length; i++)
        {
            float t = (age - i * .05f) / .75f;
            bool visible = burstSteam && t > 0f && t < 1f;
            if (puffs[i].gameObject.activeSelf != visible) puffs[i].gameObject.SetActive(visible);
            if (!visible) continue;
            puffs[i].localPosition = burstAt + new Vector3((i - 2.5f) * .16f * (1f + t), t * (.7f + i % 3 * .16f), 0);
            puffs[i].localScale = Vector3.one * Mathf.Sin(t * Mathf.PI) * (.8f + i % 2 * .35f);
        }
        for (int i = 0; i < sparks.Length; i++)
        {
            float t = age / (.28f + i % 3 * .07f);
            bool visible = !burstSteam && t < 1f;
            if (sparks[i].gameObject.activeSelf != visible) sparks[i].gameObject.SetActive(visible);
            if (!visible) continue;
            float angle = i * 40f + i % 2 * 13f;
            sparks[i].localPosition = burstAt + ToonMesh.Clock(angle) * Mathf.Lerp(.08f, .55f + i % 3 * .1f, t);
            sparks[i].localRotation = Quaternion.Euler(0, 0, -angle);
            sparks[i].localScale = new Vector3(1f - t, 1f - t * .5f, 1f);
        }
    }

    protected virtual void OnDestroy() => stage?.Dispose();
}
