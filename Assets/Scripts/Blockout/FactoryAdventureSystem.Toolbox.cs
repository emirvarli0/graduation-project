using System.Collections.Generic;
using UnityEngine;

public sealed partial class FactoryAdventureSystem
{
    private const float ToolboxCell = 98f;
    private bool toolboxOpen;
    private float toolboxMotion;
    private int toolboxFirstItem;
    private GUIStyle toolboxTitle, toolboxCaption, toolboxSmall;
    private Texture2D hudToolIcons;
    private readonly Dictionary<string, Texture2D> toolboxIcons = new Dictionary<string, Texture2D>();

    private bool UsesToolbox => investigationOnly && FactoryInvestigationLevel.Instance != null &&
        FactoryInvestigationLevel.Instance.UsesChapterOneNotebook;

    private void UpdateToolboxMotion()
    {
        if (!UsesToolbox) return;
        // At most one new icon a frame, away from OnGUI because it renders a camera.
        foreach (string item in inventory)
        {
            if (toolboxIcons.ContainsKey(item) || !ToonItemIcons.Has(item)) continue;
            toolboxIcons.Add(item, ToonItemIcons.Create(item));
            break;
        }
        toolboxMotion = Mathf.MoveTowards(toolboxMotion, toolboxOpen ? 1f : 0f, Time.unscaledDeltaTime * 5f);
    }

    private Rect ToolboxDockRect()
    {
        float t = Mathf.SmoothStep(0f, 1f, toolboxMotion);
        bool narrow = Screen.width < 620;
        float available = Mathf.Max(140, Screen.width - (narrow ? 36 : 190));
        float openWidth = Mathf.Min(available, Mathf.Max(236, 112 + inventory.Count * ToolboxCell));
        float width = Mathf.Lerp(148, openWidth, t);
        float height = Mathf.Lerp(50, 84, t);
        float bottom = narrow ? Mathf.Lerp(14, 60, t) : 15f;
        return new Rect(18, Screen.height - bottom - height, width, height);
    }

    private bool PointerOverToolbox()
    {
        if (!InvestigationInput.HasPointer || FactoryInvestigationLevel.Instance.PanelOpen) return false;
        Vector2 mouse = InvestigationInput.PointerPosition;
        return ToolboxDockRect().Contains(new Vector2(mouse.x, Screen.height - mouse.y));
    }

    private void EnsureToolboxStyles()
    {
        if (toolboxTitle != null) return;
        hudToolIcons = Resources.Load<Texture2D>("IndustrialUI/HudToolIcons");
        toolboxTitle = new GUIStyle(GUI.skin.label)
        {
            font = IndustrialUiArt.Heading, fontSize = 14, alignment = TextAnchor.MiddleLeft,
            normal = { textColor = InvestigationHudSkin.Text }
        };
        toolboxCaption = new GUIStyle(GUI.skin.label)
        {
            fontSize = 12, alignment = TextAnchor.MiddleCenter, wordWrap = true, clipping = TextClipping.Clip,
            normal = { textColor = InvestigationHudSkin.Text }
        };
        toolboxSmall = new GUIStyle(toolboxCaption)
        {
            fontSize = 11, alignment = TextAnchor.MiddleLeft,
            normal = { textColor = InvestigationHudSkin.Muted }
        };
    }

    private static int HudToolIndex(string item)
    {
        switch (item)
        {
            case "İngiliz anahtarı": return 0;
            case "Multimetre": return 1;
            case "Yedek basınç contası": return 2;
            case "Sıcak termos çay": return 3;
            case "Vardiya çıktısı": return 4;
            case "Sayaç logu": return 5;
            case "Teknik kat yetkisi": return 6;
            case "İş emri":
            case "Maintenance report": return 8;
            default: return -1;
        }
    }

    private bool DrawHudToolIcon(Rect rect, int index)
    {
        if (hudToolIcons == null || index < 0) return false;
        const float cell = 1f / 3f;
        float side = Mathf.Min(rect.width, rect.height);
        Rect square = new Rect(rect.center.x - side * .5f, rect.center.y - side * .5f, side, side);
        GUI.DrawTextureWithTexCoords(square, hudToolIcons,
            new Rect(index % 3 * cell, (2 - index / 3) * cell, cell, cell), true);
        return true;
    }

    private void DrawToolboxItem(Rect rect, string item)
    {
        if (DrawHudToolIcon(rect, HudToolIndex(item))) return;
        Texture2D icon = ItemIcon(item);
        if (icon != null) GUI.DrawTexture(rect, icon, ScaleMode.ScaleToFit, true);
    }

    private static string ShortToolCaption(string item)
    {
        switch (item)
        {
            case "Siyah lekeli eldiven parçası": return "Eldiven parçası";
            case "Bant 3 bakım etiketi": return "Bakım etiketi";
            case "Kırık servis anahtarı": return "Kırık anahtar";
            case "Orhan'ın cep defteri": return "Cep defteri";
            case "İmzalı Form 42-B": return "Mühürlü 42-B";
            case "Gerçek muayene notu": return "Muayene notu";
            case "Kırık erişim kartı": return "Kırık kart";
            case "Onarılmış erişim kartı": return "Erişim kartı";
            case "Gizli geçiş kodu": return "Geçiş kodu";
            case "İngiliz anahtarı": return "Anahtar";
            case "Form 42-B taslağı": return "42-B taslağı";
            case "Yedek basınç contası": return "Conta";
            case "Sıcak termos çay": return "Termos";
            case "Vardiya çıktısı": return "Vardiya kaydı";
            case "Teknik kat yetkisi": return "Geçiş kartı";
            default: return ItemCaption(item);
        }
    }

    private void DrawToolbox()
    {
        var level = FactoryInvestigationLevel.Instance;
        if (level == null || level.PanelOpen || level.BlueprintTransitioning) return;
        EnsureToolboxStyles();

        Rect dock = ToolboxDockRect();
        InvestigationHudSkin.Panel(dock);
        float t = Mathf.SmoothStep(0f, 1f, toolboxMotion);
        float handleWidth = Mathf.Lerp(136f, 94f, t);
        Rect handle = new Rect(dock.x + 6, dock.y + 6, handleWidth, dock.height - 12);
        bool hover = handle.Contains(Event.current.mousePosition);
        if (hover) InvestigationHudSkin.Slot(handle, false, true);
        if (GUI.Button(handle, GUIContent.none, GUIStyle.none)) toolboxOpen = !toolboxOpen;

        Rect bagIcon = new Rect(handle.x + 3, handle.center.y - 15, 30, 30);
        DrawHudToolIcon(bagIcon, 7);
        float textX = bagIcon.xMax + 1;
        IndustrialUiArt.Label(new Rect(textX, handle.center.y - 18, handle.xMax - textX, 20), "ÇANTA", toolboxTitle);
        IndustrialUiArt.Label(new Rect(textX, handle.center.y + 2, handle.xMax - textX, 15),
            inventory.Count + " eşya", toolboxSmall);

        if (toolboxMotion > .78f)
        {
            Rect items = new Rect(handle.xMax + 8, dock.y + 7, Mathf.Max(0, dock.xMax - handle.xMax - 15), dock.height - 14);
            if (items.width >= 40)
            {
                IndustrialUiArt.Fill(new Rect(handle.xMax + 3, dock.y + 12, 1, dock.height - 24),
                    new Color32(91, 113, 108, 130));
                DrawToolboxItems(items);
            }
        }

        if (!string.IsNullOrEmpty(selectedItem) && InvestigationInput.HasPointer && !level.BlocksWorldInput)
        {
            Vector2 mouse = InvestigationInput.PointerPosition;
            Rect cursorArt = new Rect(Mathf.Clamp(mouse.x - 42f, 0, Screen.width - 38),
                Mathf.Clamp(Screen.height - mouse.y + 8, 0, Screen.height - 38), 38, 38);
            DrawToolboxItem(cursorArt, selectedItem);
        }
    }

    private void DrawToolboxItems(Rect area)
    {
        const float cell = ToolboxCell;
        int count = inventory.Count;
        if (count == 0)
        {
            IndustrialUiArt.Label(area, "Henüz eşya yok", toolboxCaption);
            return;
        }

        int capacity = Mathf.Max(1, Mathf.FloorToInt(area.width / cell));
        bool paged = count > capacity;
        if (paged) capacity = Mathf.Max(1, Mathf.FloorToInt((area.width - 38) / cell));
        int maxStart = Mathf.Max(0, count - capacity);
        toolboxFirstItem = Mathf.Clamp(toolboxFirstItem, 0, maxStart);

        float x = area.x;
        if (paged)
        {
            Rect previous = new Rect(area.x, area.center.y - 13, 16, 26);
            InvestigationHudSkin.Pill(previous);
            if (GUI.Button(previous, GUIContent.none, GUIStyle.none) && toolboxFirstItem > 0) toolboxFirstItem--;
            IndustrialUiArt.Label(previous, "‹", toolboxCaption);
            x += 20;
        }

        string hoveredItem = null;
        for (int i = 0; i < capacity && toolboxFirstItem + i < count; i++)
        {
            string item = inventory[toolboxFirstItem + i];
            Rect slot = new Rect(x + i * cell, area.y, cell - 5, area.height);
            bool selected = selectedItem == item;
            bool hover = slot.Contains(Event.current.mousePosition);
            InvestigationHudSkin.Slot(slot, selected, hover);
            if (GUI.Button(slot, GUIContent.none, GUIStyle.none)) ToggleSelection(item);
            Rect iconRect = new Rect(slot.center.x - 19, slot.y + 5, 38, 38);
            DrawToolboxItem(iconRect, item);
            Rect captionRect = new Rect(slot.x + 3, slot.y + 40, slot.width - 6, slot.height - 42);
            var fitted = new GUIStyle(toolboxCaption) { fontSize = 12, clipping = TextClipping.Clip, wordWrap = true };
            string captionText = ShortToolCaption(item);
            while (fitted.fontSize > 9 && fitted.CalcHeight(new GUIContent(captionText), captionRect.width) > captionRect.height) fitted.fontSize--;
            IndustrialUiArt.Label(captionRect, captionText, fitted);
            if (hover) hoveredItem = item;
        }

        if (paged)
        {
            Rect next = new Rect(area.xMax - 16, area.center.y - 13, 16, 26);
            InvestigationHudSkin.Pill(next);
            if (GUI.Button(next, GUIContent.none, GUIStyle.none) && toolboxFirstItem < maxStart) toolboxFirstItem++;
            IndustrialUiArt.Label(next, "›", toolboxCaption);
        }

        if (hoveredItem != null)
        {
            float width = Mathf.Min(248, toolboxCaption.CalcSize(new GUIContent(hoveredItem)).x + 20);
            float tooltipHeight = Mathf.Max(27, toolboxCaption.CalcHeight(new GUIContent(hoveredItem),width-16)+10);
            Rect label = new Rect(area.x, area.y - tooltipHeight - 6, width, tooltipHeight);
            InvestigationHudSkin.Pill(label);
            IndustrialUiArt.Label(new Rect(label.x+8,label.y+3,label.width-16,label.height-6), hoveredItem, toolboxCaption);
        }
    }

    private bool TryGetToolboxIcon(string item, out Texture2D icon)
    {
        if (toolboxIcons.TryGetValue(item, out icon)) return true;
        if (item != "Multimetre" && item != "Yedek basınç contası" && item != "Sıcak termos çay") return false;

        const int size = 64;
        var pixels = new Color32[size * size];
        Color32 dark = new Color32(30, 41, 59, 255);
        Color32 brass = new Color32(180, 83, 9, 255);
        Color32 paper = new Color32(245, 239, 230, 255);
        Color32 steel = new Color32(143, 151, 151, 255);
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            Color32 color = new Color32(0, 0, 0, 0);
            if (item == "Multimetre")
            {
                if (x >= 11 && x <= 47 && y >= 13 && y <= 56) color = dark;
                if (x >= 14 && x <= 44 && y >= 16 && y <= 53) color = brass;
                if (x >= 18 && x <= 40 && y >= 38 && y <= 49) color = new Color32(181, 205, 181, 255);
                float radius = Vector2.Distance(new Vector2(x, y), new Vector2(29, 28));
                if (radius < 8) color = dark;
                if (radius < 5 && x >= 29 && y >= 28) color = paper;
                if (x >= 19 && x <= 22 && y >= 4 && y <= 16) color = new Color32(151, 40, 32, 255);
                if (x >= 35 && x <= 38 && y >= 4 && y <= 16) color = steel;
            }
            else if (item == "Yedek basınç contası")
            {
                float radius = Vector2.Distance(new Vector2(x, y), new Vector2(31.5f, 31.5f));
                if (radius >= 15 && radius <= 25) color = radius < 18 || radius > 23 ? brass : steel;
            }
            else
            {
                if (x >= 19 && x <= 44 && y >= 6 && y <= 55) color = dark;
                if (x >= 22 && x <= 41 && y >= 10 && y <= 47) color = new Color32(15, 61, 62, 255);
                if (x >= 25 && x <= 29 && y >= 13 && y <= 44) color = steel;
                if (x >= 20 && x <= 43 && y >= 47 && y <= 54) color = brass;
                if (x >= 24 && x <= 39 && y >= 54 && y <= 58) color = steel;
            }
            pixels[y * size + x] = color;
        }

        icon = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            name = item + " / toolbox icon", hideFlags = HideFlags.HideAndDontSave,
            filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp
        };
        icon.SetPixels32(pixels);
        icon.Apply();
        toolboxIcons.Add(item, icon);
        return true;
    }

    private void DestroyToolboxIcons()
    {
        foreach (var icon in toolboxIcons.Values)
            if (icon != null) Destroy(icon);
        toolboxIcons.Clear();
    }
}
