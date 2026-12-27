using UnityEngine;

/// <summary>Shared, quiet HUD chrome. Matte steel and blueprint accents with no painted frame overlays.</summary>
internal static class InvestigationHudSkin
{
    internal static readonly Color Text = new Color32(234, 231, 218, 255);
    internal static readonly Color Muted = new Color32(157, 177, 174, 255);
    internal static readonly Color Accent = new Color32(227, 176, 91, 255);

    private static GUIStyle panel, slot, selected, hover, shadow, pill;

    private static GUIStyle MakeStyle(Color fill, Color border, float radius)
    {
        const int size = 48;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            hideFlags = HideFlags.HideAndDontSave, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp
        };
        var pixels = new Color32[size * size];
        float half = size / 2f;
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float dx = Mathf.Abs(x + .5f - half) - (half - radius);
            float dy = Mathf.Abs(y + .5f - half) - (half - radius);
            float distance = new Vector2(Mathf.Max(0, dx), Mathf.Max(0, dy)).magnitude +
                Mathf.Min(0, Mathf.Max(dx, dy)) - radius;
            Color color = Color.Lerp(border, fill, Mathf.Clamp01(-distance - .5f));
            color.a *= Mathf.Clamp01(.5f - distance);
            pixels[y * size + x] = color;
        }
        texture.SetPixels32(pixels);
        texture.Apply();
        int edge = Mathf.CeilToInt(radius + 2);
        return new GUIStyle { border = new RectOffset(edge, edge, edge, edge), normal = { background = texture } };
    }

    private static void Ensure()
    {
        if (panel != null) return;
        panel = MakeStyle(new Color32(25, 35, 36, 243), new Color32(85, 106, 103, 245), 12);
        slot = MakeStyle(new Color32(36, 50, 49, 255), new Color32(58, 77, 73, 255), 8);
        selected = MakeStyle(new Color32(77, 62, 43, 255), new Color32(227, 176, 91, 255), 8);
        hover = MakeStyle(new Color32(46, 66, 61, 255), new Color32(139, 165, 151, 255), 8);
        shadow = MakeStyle(new Color32(9, 15, 15, 80), new Color32(9, 15, 15, 60), 13);
        pill = MakeStyle(new Color32(38, 55, 53, 255), new Color32(101, 124, 117, 255), 6);
    }

    internal static void Panel(Rect rect)
    {
        Ensure();
        GUI.Box(new Rect(rect.x + 1, rect.y + 4, rect.width, rect.height), GUIContent.none, shadow);
        GUI.Box(rect, GUIContent.none, panel);
    }

    internal static void Slot(Rect rect, bool active, bool hovered)
    {
        Ensure();
        GUI.Box(rect, GUIContent.none, active ? selected : hovered ? hover : slot);
    }

    internal static void Pill(Rect rect) { Ensure(); GUI.Box(rect, GUIContent.none, pill); }
}
