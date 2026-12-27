using UnityEngine;

/// <summary>Drawing primitives for the tactile factory puzzle panels. Puzzle state remains in the individual components.</summary>
internal static class IndustrialPuzzleUi
{
    private static Texture2D circle;

    internal static void Disc(Vector2 centre, float radius, Color color)
    {
        if (circle == null)
        {
            const int size = 64;
            circle = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "Puzzle instrument circle", hideFlags = HideFlags.HideAndDontSave,
                filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp
            };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(31.5f, 31.5f));
                pixels[y * size + x] = new Color32(255, 255, 255,
                    (byte)Mathf.RoundToInt(Mathf.Clamp01(31f - d) * 255));
            }
            circle.SetPixels32(pixels);
            circle.Apply();
        }
        Color previous = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(new Rect(centre.x - radius, centre.y - radius, radius * 2, radius * 2), circle);
        GUI.color = previous;
    }

    internal static void Line(Vector2 from, Vector2 to, float width, Color color)
    {
        Vector2 delta = to - from;
        if (delta.sqrMagnitude < .0001f) return;
        Matrix4x4 previous = GUI.matrix;
        GUIUtility.RotateAroundPivot(Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg, from);
        IndustrialUiArt.Fill(new Rect(from.x, from.y - width / 2, delta.magnitude, width), color);
        GUI.matrix = previous;
    }

    private static Vector2 Direction(float degrees)
    {
        float a = degrees * Mathf.Deg2Rad;
        return new Vector2(Mathf.Sin(a), -Mathf.Cos(a));
    }

    internal static void Gear(Rect rect, float angle)
    {
        Vector2 centre = rect.center;
        bool painted = FactoryPuzzleModelArt.Draw(rect,"PuzzleGear",angle) || IndustrialUiArt.DrawObject(rect, IndustrialUiArt.ObjectArt.Gear, angle);
        float r = Mathf.Min(rect.width, rect.height) * (painted ? .39f : .43f);
        Color steel = new Color32(125, 131, 130, 255);
        Color edge = new Color32(65, 73, 75, 255);
        if (!painted)
        {
            for (int i = 0; i < 12; i++)
            {
                float toothAngle = i * 30f + angle;
                Matrix4x4 old = GUI.matrix;
                GUIUtility.RotateAroundPivot(toothAngle, centre);
                IndustrialUiArt.Fill(new Rect(centre.x - r * .15f, centre.y - r * 1.12f, r * .30f, r * .31f), edge);
                IndustrialUiArt.Fill(new Rect(centre.x - r * .12f, centre.y - r * 1.08f, r * .24f, r * .24f), steel);
                GUI.matrix = old;
            }
            Disc(centre, r, edge);
            Disc(centre, r * .92f, steel);
            Disc(centre, r * .72f, new Color32(80, 89, 90, 255));
            for (int i = 0; i < 5; i++)
                Line(centre, centre + Direction(i * 72f + angle) * r * .72f, r * .15f, steel);
            Disc(centre, r * .24f, edge);
            Disc(centre, r * .15f, IndustrialUiArt.Brass);
        }
        Vector2 arrow = Direction(angle);
        Line(centre + arrow * r * .25f, centre + arrow * r * .86f, 4, IndustrialUiArt.Parchment);
        Line(centre + arrow * r * .86f, centre + Direction(angle - 12f) * r * .65f, 3, IndustrialUiArt.Parchment);
        Line(centre + arrow * r * .86f, centre + Direction(angle + 12f) * r * .65f, 3, IndustrialUiArt.Parchment);
    }

    internal static void Gauge(Rect rect, float value, float maximum, string unit, GUIStyle darkLabel, float needleValue)
    {
        Vector2 c = rect.center;
        bool painted = IndustrialUiArt.DrawObject(rect, IndustrialUiArt.ObjectArt.Gauge);
        float r = Mathf.Min(rect.width, rect.height) * (painted ? .40f : .47f);
        if (!painted)
        {
            Disc(c, r, new Color32(76, 54, 30, 255));
            Disc(c, r * .93f, new Color32(164, 119, 64, 255));
            Disc(c, r * .80f, IndustrialUiArt.Parchment);
        }
        for (int i = 0; i <= 10; i++)
        {
            Vector2 d = Direction(-130 + i * 26);
            Line(c + d * r * .59f, c + d * r * .74f, i % 5 == 0 ? 2.5f : 1.3f, IndustrialUiArt.Ink);
        }

        Vector2 needle = Direction(-130 + 260 * Mathf.Clamp01(needleValue / maximum));
        Line(c - needle * r * .12f, c + needle * r * .58f, 2.5f, new Color32(155, 45, 36, 255));
        Disc(c, r * .08f, IndustrialUiArt.Ink);
        IndustrialUiArt.Label(new Rect(c.x - r * .7f, c.y + r * .23f, r * 1.4f, 24), Mathf.RoundToInt(value) + " " + unit, darkLabel);
    }

    internal static void Wheel(Rect rect, float angle)
    {
        if (FactoryPuzzleModelArt.Draw(rect,"PuzzleValve",angle) || IndustrialUiArt.DrawObject(rect, IndustrialUiArt.ObjectArt.Valve, angle)) return;
        Vector2 c = rect.center;
        float r = Mathf.Min(rect.width, rect.height) * .40f;
        Disc(c, r, new Color32(72, 43, 23, 255));
        Disc(c, r * .88f, IndustrialUiArt.Brass);
        Disc(c, r * .65f, new Color32(35, 43, 46, 255));
        for (int i = 0; i < 5; i++)
            Line(c, c + Direction(i * 72f + angle) * r * .76f, r * .16f, IndustrialUiArt.Brass);
        Disc(c, r * .29f, new Color32(109, 70, 39, 255));
        Disc(c, r * .15f, new Color32(192, 153, 89, 255));
    }

    internal static void Switch(Rect rect, bool on, bool sealedSwitch)
    {
        IndustrialUiArt.DrawFrame(rect, IndustrialUiArt.Frame.Machine);
        Rect plate = new Rect(rect.center.x - rect.height * .5f, rect.y, rect.height, rect.height);
        if(!FactoryPuzzleModelArt.Draw(plate,"PuzzleBreaker",on?0:180)) IndustrialUiArt.DrawObject(plate, IndustrialUiArt.ObjectArt.Breaker);
        Vector2 c = rect.center;
        Rect slot = new Rect(c.x - 12, rect.y + 7, 24, rect.height - 14);
        IndustrialUiArt.Fill(slot, new Color32(19, 25, 27, 255));
        float leverY = on ? slot.y + 3 : slot.yMax - 21;
        IndustrialUiArt.Draw(new Rect(c.x - 8, leverY, 16, 18), IndustrialUiArt.Surface.Steel, on ? new Color(1f, .86f, .65f) : Color.white);
        IndustrialUiArt.Fill(new Rect(c.x - 7, leverY + 2, 14, 3), IndustrialUiArt.Parchment);
        Disc(new Vector2(rect.x + 10, rect.y + 10), 4, on ? new Color32(114, 173, 128, 255) : new Color32(144, 55, 44, 255));
        if (sealedSwitch)
        {
            for (float x = rect.x + 6; x < rect.xMax; x += 8)
                Line(new Vector2(x, rect.y + 2), new Vector2(x, rect.yMax - 2), 1.5f, new Color32(158, 52, 41, 215));
        }
    }
}
