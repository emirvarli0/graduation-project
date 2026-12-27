using UnityEngine;

/// <summary>Shared material and typography set for the factory's physical interface.</summary>
internal static class IndustrialUiArt
{
    internal enum Surface { Notebook, Paper, Leather, Steel }
    internal enum Frame { Toolbox, Document, Blueprint, Machine }
    internal enum ObjectArt { Gear, Gauge, Valve, Breaker, Wrench, Multimeter, Gasket, Thermos, Documents }

    internal static readonly Color Ink = new Color32(30, 41, 59, 255);
    internal static readonly Color Parchment = new Color32(245, 239, 230, 255);
    internal static readonly Color Brass = new Color32(180, 83, 9, 255);
    internal static readonly Color Accent = new Color32(217, 119, 6, 255);

    private static Texture2D atlas, frames, objects, notebookIcon, hudIcons;
    private static Font headingFont, handwrittenFont;
    private static bool loaded;

    private static void Load()
    {
        if (loaded) return;
        loaded = true;
        atlas = Resources.Load<Texture2D>("IndustrialUI/FactoryUiMaterials");
        frames = Resources.Load<Texture2D>("IndustrialUI/FactoryUiFrames");
        objects = Resources.Load<Texture2D>("IndustrialUI/FactoryUiObjects");
        notebookIcon = Resources.Load<Texture2D>("IndustrialUI/NotebookHudIcon");
        hudIcons = Resources.Load<Texture2D>("IndustrialUI/HudToolIcons");
        headingFont = Resources.Load<Font>("IndustrialUI/CourierPrime-Bold");
        handwrittenFont = Resources.Load<Font>("IndustrialUI/PatrickHand-Regular");
    }

    internal static Font Heading { get { Load(); return headingFont != null ? headingFont : GUI.skin.font; } }
    internal static Font Handwritten { get { Load(); return handwrittenFont != null ? handwrittenFont : GUI.skin.font; } }

    internal static void Draw(Rect rect, Surface surface)
    {
        Draw(rect, surface, Color.white);
    }

    internal static void Draw(Rect rect, Surface surface, Color tint)
    {
        Load();
        Color previous = GUI.color;
        GUI.color = tint;
        if (atlas != null)
        {
            // The atlas has four equal, independent cells. Keep filtering inside each material.
            float x = surface == Surface.Paper || surface == Surface.Steel ? .5f : 0f;
            float y = surface == Surface.Notebook || surface == Surface.Paper ? .5f : 0f;
            GUI.DrawTextureWithTexCoords(rect, atlas, new Rect(x + .002f, y + .002f, .496f, .496f), true);
        }
        else
        {
            Color fallback = surface == Surface.Steel ? Ink :
                surface == Surface.Leather ? (Color)new Color32(82, 54, 34, 255) : Parchment;
            GUI.color = fallback * tint;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
        }
        GUI.color = previous;
    }

    internal static void DrawFrame(Rect rect, Frame frame)
    {
        Load();
        if (frames == null)
        {
            Draw(rect, frame == Frame.Document ? Surface.Paper : Surface.Steel);
            return;
        }

        int index = (int)frame;
        float u = index % 2 * .5f + .002f;
        float v = (1 - index / 2) * .5f + .002f;
        const float cell = .496f;
        // Preserve the painted corners and hardware when stretching the middle of a frame.
        float borderX = Mathf.Min(24f, rect.width * .2f);
        float borderY = Mathf.Min(24f, rect.height * .2f);
        const float sourceBorder = cell * .075f;

        for (int row = 0; row < 3; row++)
        {
            float dy0 = row == 0 ? rect.y : row == 1 ? rect.y + borderY : rect.yMax - borderY;
            float dy1 = row == 0 ? rect.y + borderY : row == 1 ? rect.yMax - borderY : rect.yMax;
            float vt = row == 0 ? v + cell : row == 1 ? v + cell - sourceBorder : v + sourceBorder;
            float vb = row == 0 ? v + cell - sourceBorder : row == 1 ? v + sourceBorder : v;
            for (int column = 0; column < 3; column++)
            {
                float dx0 = column == 0 ? rect.x : column == 1 ? rect.x + borderX : rect.xMax - borderX;
                float dx1 = column == 0 ? rect.x + borderX : column == 1 ? rect.xMax - borderX : rect.xMax;
                float ul = column == 0 ? u : column == 1 ? u + sourceBorder : u + cell - sourceBorder;
                float ur = column == 0 ? u + sourceBorder : column == 1 ? u + cell - sourceBorder : u + cell;
                GUI.DrawTextureWithTexCoords(new Rect(dx0, dy0, dx1 - dx0, dy1 - dy0),
                    frames, new Rect(ul, vb, ur - ul, vt - vb), true);
            }
        }
    }

    internal static bool DrawObject(Rect rect, ObjectArt art, float rotation = 0f)
    {
        Load();
        if (objects == null) return false;

        // Each independently authored sprite occupies a square cell of the transparent sheet.
        int index = (int)art;
        const float cell = 1f / 3f;
        float side = Mathf.Min(rect.width, rect.height);
        Rect square = new Rect(rect.center.x - side / 2, rect.center.y - side / 2, side, side);
        float u = index % 3 * cell + .0015f;
        float v = (2 - index / 3) * cell + .0015f;
        Matrix4x4 previous = GUI.matrix;
        if (!Mathf.Approximately(rotation, 0f)) GUIUtility.RotateAroundPivot(rotation, square.center);
        GUI.DrawTextureWithTexCoords(square, objects, new Rect(u, v, cell - .003f, cell - .003f), true);
        GUI.matrix = previous;
        return true;
    }

    internal static bool DrawItem(Rect rect, string item)
    {
        switch (item)
        {
            case "İngiliz anahtarı": return DrawObject(rect, ObjectArt.Wrench);
            case "Multimetre": return DrawObject(rect, ObjectArt.Multimeter);
            case "Yedek basınç contası": return DrawObject(rect, ObjectArt.Gasket);
            case "Sıcak termos çay": return DrawObject(rect, ObjectArt.Thermos);
            case "Vardiya çıktısı":
            case "Sayaç logu":
            case "İş emri":
            case "Onay B-17":
            case "Maintenance report": return DrawObject(rect, ObjectArt.Documents);
            default: return false;
        }
    }

    internal static void Fill(Rect rect, Color color)
    {
        Color previous = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = previous;
    }

    internal static GUIStyle StableText(GUIStyle style, Color? colour = null)
    {
        Color c = colour ?? style.normal.textColor;
        style.normal.textColor = c; style.hover.textColor = c; style.active.textColor = c; style.focused.textColor = c;
        style.onNormal.textColor = c; style.onHover.textColor = c; style.onActive.textColor = c; style.onFocused.textColor = c;
        return style;
    }

    internal static void Label(Rect rect, string text, GUIStyle style = null)
    {
        GUI.Label(rect, text, style == null ? GUI.skin.label : StableText(style));
    }

    internal static void Label(Rect rect, GUIContent content, GUIStyle style = null)
    {
        GUI.Label(rect, content, style == null ? GUI.skin.label : StableText(style));
    }

    internal static void Label(Rect rect, Texture texture, GUIStyle style = null)
    {
        GUI.Label(rect, texture, style == null ? GUI.skin.label : StableText(style));
    }

    internal static void DrawNotebookIcon(Rect rect)
    {
        Load();
        if (notebookIcon != null) GUI.DrawTexture(rect, notebookIcon, ScaleMode.ScaleToFit, true);
        else DrawObject(rect, ObjectArt.Documents);
    }

    internal static void DrawHudIcon(Rect rect, int index)
    {
        Load();
        if (hudIcons == null) { DrawObject(rect, ObjectArt.Documents); return; }
        const float cell = 1f / 3f;
        float side = Mathf.Min(rect.width, rect.height);
        Rect square = new Rect(rect.center.x - side * .5f, rect.center.y - side * .5f, side, side);
        GUI.DrawTextureWithTexCoords(square, hudIcons, new Rect(index % 3 * cell, (2 - index / 3) * cell, cell, cell), true);
    }
    internal static bool PaperButton(Rect rect, string title, GUIStyle style, bool selected = false)
    {
        bool hover = rect.Contains(Event.current.mousePosition);
        Fill(new Rect(rect.x + 1, rect.y + 2, rect.width, rect.height), new Color32(25, 23, 20, 95));
        Draw(rect, Surface.Paper, selected ? new Color(1f, .82f, .58f) :
            hover ? new Color(1f, .95f, .8f) : Color.white);
        Fill(new Rect(rect.x, rect.yMax - 2, rect.width, 2), selected ? Accent : Brass);
        bool clicked = GUI.Button(rect, GUIContent.none, GUIStyle.none);
        GUIStyle paperStyle = style.normal.textColor == Ink ? style : new GUIStyle(style);
        GUI.Label(rect, title, StableText(paperStyle, Ink));
        return clicked;
    }
}
