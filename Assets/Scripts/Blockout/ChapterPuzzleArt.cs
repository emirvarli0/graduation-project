using UnityEngine;

internal static class ChapterPuzzleArt
{
    internal static readonly Color Metal = new Color32(49, 59, 63, 255);
    internal static readonly Color Dark = new Color32(22, 31, 34, 255);
    internal static readonly Color Gold = new Color32(205, 152, 78, 255);
    internal static readonly Color Green = new Color32(103, 168, 125, 255);
    internal static readonly Color Red = new Color32(159, 49, 40, 255);
    internal static GUIStyle Ink(GUIStyle source, int size = 15, TextAnchor alignment = TextAnchor.MiddleLeft)
    {
        return new GUIStyle(source) { fontSize = size, alignment = alignment, wordWrap = true,
            normal = { textColor = IndustrialUiArt.Ink } };
    }
    internal static GUIStyle Light(GUIStyle source, int size = 15, TextAnchor alignment = TextAnchor.MiddleCenter)
    {
        return new GUIStyle(source) { fontSize = size, alignment = alignment, wordWrap = true,
            normal = { textColor = IndustrialUiArt.Parchment } };
    }
    internal static void Bed(Rect rect)
    {
        IndustrialUiArt.Fill(rect, Dark);
        IndustrialUiArt.Draw(new Rect(rect.x + 3, rect.y + 3, rect.width - 6, rect.height - 6), IndustrialUiArt.Surface.Steel, new Color(.72f,.75f,.73f));
        Bolt(new Vector2(rect.x + 7, rect.y + 7)); Bolt(new Vector2(rect.xMax - 7, rect.y + 7));
        Bolt(new Vector2(rect.x + 7, rect.yMax - 7)); Bolt(new Vector2(rect.xMax - 7, rect.yMax - 7));
    }
    internal static void Bolt(Vector2 point)
    {
        IndustrialPuzzleUi.Disc(point, 4, Gold);
        IndustrialPuzzleUi.Line(point + new Vector2(-2, 1), point + new Vector2(2, -1), 1.4f, Dark);
    }
    internal static void Border(Rect rect, Color color, float thickness = 2f)
    {
        IndustrialUiArt.Fill(new Rect(rect.x, rect.y, rect.width, thickness), color);
        IndustrialUiArt.Fill(new Rect(rect.x, rect.yMax - thickness, rect.width, thickness), color);
        IndustrialUiArt.Fill(new Rect(rect.x, rect.y, thickness, rect.height), color);
        IndustrialUiArt.Fill(new Rect(rect.xMax - thickness, rect.y, thickness, rect.height), color);
    }
    internal static void CircleMark(Rect rect, Color color)
    {
        Vector2 last = rect.center + new Vector2(rect.width * .5f, 0);
        for (int i = 1; i <= 36; i++)
        {
            float angle = i * Mathf.PI * 2f / 36f;
            Vector2 next = rect.center + new Vector2(Mathf.Cos(angle) * rect.width * .5f, Mathf.Sin(angle) * rect.height * .5f);
            IndustrialPuzzleUi.Line(last, next, 2f, color); last = next;
        }
    }
    internal static bool Key(Rect rect, string label, GUIStyle style, bool selected = false)
    {
        bool hover = rect.Contains(Event.current.mousePosition);
        IndustrialUiArt.Fill(rect, Dark);
        Rect face = new Rect(rect.x + 3, rect.y + 2, rect.width - 6, rect.height - 5);
        IndustrialUiArt.Fill(face, selected ? Gold : hover ? new Color32(122, 104, 74, 255) : new Color32(78, 87, 86, 255));
        Border(face, selected ? IndustrialUiArt.Parchment : new Color32(139, 140, 121, 255), 1);
        IndustrialUiArt.Label(face, label, selected ? IndustrialUiArt.StableText(new GUIStyle(style), IndustrialUiArt.Ink) : style);
        return GUI.Button(rect, GUIContent.none, GUIStyle.none);
    }
    internal static void Paper(Rect rect)
    {
        IndustrialUiArt.DrawFrame(rect, IndustrialUiArt.Frame.Document);
    }
}
