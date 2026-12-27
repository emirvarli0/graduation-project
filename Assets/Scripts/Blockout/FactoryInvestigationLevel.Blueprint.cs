using System.Collections.Generic;
using UnityEngine;

public sealed partial class FactoryInvestigationLevel
{
    private readonly List<Transform> blueprintDoors = new List<Transform>();
    private readonly Dictionary<string, InvestigationSpot> blueprintGoals = new Dictionary<string, InvestigationSpot>();
    private InvestigationNpcIdentity[] blueprintNpcs;
    private GUIStyle blueprintHeading, blueprintCaption, blueprintMarker, blueprintChip, blueprintRoomLabel;
    private Texture2D blueprintDot, blueprintArrow;
    private float blueprintMotion;
    public bool BlueprintTransitioning => UsesChapterOneNotebook && !mapOpen && blueprintMotion > .001f;
    private static readonly Color BlueprintPaper = new Color32(22, 39, 40, 255);
    private static readonly Color BlueprintLine = new Color32(117, 155, 148, 255);
    private static readonly Color BlueprintYellow = new Color32(227, 176, 91, 255);

    private void InitializeBlueprint()
    {
        HideWorldLabels();
        foreach (var child in GetComponentsInChildren<Transform>(true))
        {
            if (child.name.StartsWith("DOOR / ", System.StringComparison.Ordinal)) blueprintDoors.Add(child);
        }
        blueprintNpcs = GetComponentsInChildren<InvestigationNpcIdentity>(true);
        foreach (var spot in GetComponentsInChildren<InvestigationSpot>(true))
        {
            AddBlueprintGoal(spot.evidenceId, spot);
            if (spot.maintenanceAction == FactoryMaintenanceInvestigation.Action.TechnicalGate) AddBlueprintGoal("upper-floor-reached", spot);
            var itemUse = spot.GetComponent<InvestigationItemUse>();
            if (itemUse != null) AddBlueprintGoal(itemUse.evidenceId, spot);
            if (spot.GetComponent<InvestigationGearPuzzle>() != null) AddBlueprintGoal("shift-printout", spot);
            if (spot.GetComponent<InvestigationFusePuzzle>() != null) AddBlueprintGoal("bant3-powered", spot);
            if (spot.GetComponent<InvestigationWirePuzzle>() != null) AddBlueprintGoal("machine-log", spot);
            if (spot.GetComponent<InvestigationValvePuzzle>() != null) AddBlueprintGoal("showers-steam", spot);
            if (spot.GetComponent<InvestigationMedicalPuzzle>() != null)
            {
                AddBlueprintGoal("nermin-met", spot);
                AddBlueprintGoal("true-medical-note", spot);
            }
            if (spot.GetComponent<InvestigationSolderPuzzle>() != null) AddBlueprintGoal("card-repaired", spot);
            if (spot.GetComponent<InvestigationSamovarPuzzle>() != null) AddBlueprintGoal("samovar-fixed", spot);
            if (spot.GetComponent<InvestigationLockerPuzzle>() != null) AddBlueprintGoal("form-draft", spot);
            if (spot.GetComponent<InvestigationSupervisorDistraction>() != null)
            {
                AddBlueprintGoal("rifat-statement", spot);
                AddBlueprintGoal("rifat-left", spot);
                AddBlueprintGoal("form-stamped", spot);
            }
        }
    }

    private void AddBlueprintGoal(string id, InvestigationSpot spot)
    {
        if (!string.IsNullOrEmpty(id)) blueprintGoals[id] = spot;
    }

    private void HideWorldLabels()
    {
        // Text is retained as gameplay metadata; no world-space text is rendered on any floor.
        foreach (var text in FindObjectsByType<TextMesh>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (text.gameObject.scene != gameObject.scene) continue;
            var renderer = text.GetComponent<Renderer>();
            if (renderer != null) renderer.forceRenderingOff = true;
        }
    }

    private void UpdateBlueprintMotion()
    {
        if (!UsesChapterOneNotebook) return;
        if (notebookOpen || TeamPanelOpen)
        {
            blueprintMotion = 0;
            return;
        }
        blueprintMotion = Mathf.MoveTowards(blueprintMotion, mapOpen ? 1f : 0f, Time.unscaledDeltaTime * 4.5f);
    }

    private Rect BlueprintHudRect()
    {
        float width = Mathf.Min(Screen.width - 36f, Mathf.Clamp(Screen.width * .145f, 216f, 288f));
        float height = (width - 24f) * 64f / 82f + 58f;
        return new Rect(Screen.width - width - 18, 18, width, height);
    }

    private Rect BlueprintExpandedRect()
    {
        float height = Mathf.Min(648f, Screen.height - 104f);
        float width = Mathf.Min(Screen.width - 60f, (height - 125f) * 82f / 64f + 36f);
        return new Rect((Screen.width - width) * .5f, (Screen.height - height) * .5f, width, height);
    }

    private Rect BlueprintDisplayRect()
    {
        Rect small = BlueprintHudRect(), big = BlueprintExpandedRect();
        float t = Mathf.SmoothStep(0, 1, blueprintMotion);
        return new Rect(Mathf.Lerp(small.x, big.x, t), Mathf.Lerp(small.y, big.y, t),
            Mathf.Lerp(small.width, big.width, t), Mathf.Lerp(small.height, big.height, t));
    }

    private void EnsureBlueprintStyles()
    {
        if (blueprintHeading != null) return;
        blueprintHeading = new GUIStyle(GUI.skin.label)
        {
            font = IndustrialUiArt.Heading, fontSize = 14, alignment = TextAnchor.MiddleLeft,
            normal = { textColor = InvestigationHudSkin.Text }
        };
        blueprintCaption = new GUIStyle(GUI.skin.label)
        {
            fontSize = 13, alignment = TextAnchor.MiddleLeft,
            normal = { textColor = InvestigationHudSkin.Text }
        };
        blueprintChip = new GUIStyle(blueprintCaption)
        {
            fontSize = 12, alignment = TextAnchor.MiddleCenter,
            normal = { textColor = InvestigationHudSkin.Muted }
        };
        blueprintRoomLabel = new GUIStyle(blueprintCaption)
        {
            alignment = TextAnchor.MiddleCenter, wordWrap = true, clipping = TextClipping.Clip,
            padding = new RectOffset(0, 0, 0, 0)
        };
        blueprintMarker = new GUIStyle(blueprintHeading)
        {
            alignment = TextAnchor.MiddleCenter, fontSize = 15,
            normal = { textColor = BlueprintYellow }
        };
    }

    private void DrawBlueprintHud() => DrawBlueprintCard(false);

    private void DrawBlueprintMap() => DrawBlueprintCard(true);

    private void DrawBlueprintCard(bool expanded)
    {
        EnsureBlueprintStyles();
        Rect rect = BlueprintDisplayRect();
        float t = Mathf.SmoothStep(0, 1, blueprintMotion);

        if (t > .01f)
            PaperRect(new Rect(0, 0, Screen.width, Screen.height), new Color(0.04f, 0.07f, 0.07f, t * .28f));
        InvestigationHudSkin.Panel(rect);

        if (!expanded && t < .12f && GUI.Button(rect, GUIContent.none, GUIStyle.none))
        {
            mapOpen = true;
            notebookOpen = false;
            openSpot = null;
            mapFloor = currentFloor;
            player.Stop();
        }

        float closeWidth = Mathf.Lerp(30, 82, t);
        Rect close = new Rect(rect.xMax - closeWidth - 10, rect.y + 8, closeWidth, 24);
        InvestigationHudSkin.Pill(close);
        IndustrialUiArt.Label(close, t > .75f ? "KAPAT · M" : "M", blueprintChip);
        if (expanded && GUI.Button(close, GUIContent.none, GUIStyle.none)) mapOpen = false;

        IndustrialUiArt.Label(new Rect(rect.x + 13, rect.y + 7, rect.width - closeWidth - 28, 26),
            t > .8f ? "FABRİKA KAT PLANI" : "KAT PLANI", blueprintHeading);
        float planTop = Mathf.Lerp(39, 74, t);
        float footer = Mathf.Lerp(32, 62, t);
        if (expanded && t > .83f)
        {
            Rect ground = new Rect(rect.x + 13, rect.y + 39, 116, 26);
            Rect upper = new Rect(ground.xMax + 7, ground.y, 116, 26);
            InvestigationHudSkin.Slot(ground, mapFloor == 0, ground.Contains(Event.current.mousePosition));
            IndustrialUiArt.Label(ground, "ZEMİN", blueprintChip);
            if (GUI.Button(ground, GUIContent.none, GUIStyle.none)) mapFloor = 0;

            bool unlocked = currentFloor == 1 || maintenanceInvestigation != null && maintenanceInvestigation.AccessOpen;
            InvestigationHudSkin.Slot(upper, mapFloor == 1, unlocked && upper.Contains(Event.current.mousePosition));
            IndustrialUiArt.Label(upper, unlocked ? "TEKNİK KAT" : "TEKNİK · KİLİTLİ", blueprintChip);
            if (unlocked && GUI.Button(upper, GUIContent.none, GUIStyle.none)) mapFloor = 1;
        }

        Rect plan = new Rect(rect.x + 10, rect.y + planTop, rect.width - 20, rect.height - planTop - footer);
        string roomName = DrawBlueprintPlan(plan, expanded ? mapFloor : currentFloor, t > .75f);
        PaperRect(new Rect(rect.x + 13, plan.yMax + 4, rect.width - 26, 1), new Color32(88, 121, 113, 100));

        float labelY = plan.yMax + 8;
        IndustrialUiArt.Label(new Rect(rect.x + 14, labelY, rect.width - 28, 23), roomName, blueprintCaption);
        if (expanded && t > .83f)
        {
            float legendY = labelY + 25;
            DrawMapLegend(new Rect(rect.x + 14, legendY, rect.width - 28, 22));
        }
    }

    private void DrawMapLegend(Rect rect)
    {
        float width = rect.width / 4f;
        IndustrialUiArt.Label(new Rect(rect.x, rect.y, width, rect.height), "OYUNCU", blueprintChip);
        IndustrialUiArt.Label(new Rect(rect.x + width, rect.y, width, rect.height), "KİŞİLER", blueprintChip);
        IndustrialUiArt.Label(new Rect(rect.x + width * 2, rect.y, width, rect.height), "HEDEF", blueprintChip);
        IndustrialUiArt.Label(new Rect(rect.x + width * 3, rect.y, width, rect.height), "KİLİTLİ GEÇİŞ", blueprintChip);
        PaperRect(new Rect(rect.x + width * .18f, rect.y + 8, 6, 6), BlueprintYellow);
        PaperRect(new Rect(rect.x + width * 1.18f, rect.y + 8, 6, 6), BlueprintLine);
        PaperRect(new Rect(rect.x + width * 2.20f, rect.y + 7, 5, 8), BlueprintYellow);
        DrawBlueprintLock(new Vector2(rect.x + width * 3.10f, rect.y + 11));
    }

    private string DrawBlueprintPlan(Rect plan, int floor, bool expanded)
    {
        blueprintMarker.fontSize = expanded ? 17 : 13;
        InvestigationHudSkin.Slot(plan, false, false);
        Color grid = new Color32(120, 159, 151, expanded ? (byte)26 : (byte)13);
        for (float x = plan.x + 8; x < plan.xMax; x += 22)
            PaperRect(new Rect(x, plan.y, 1, plan.height), grid);
        for (float y = plan.y + 8; y < plan.yMax; y += 22)
            PaperRect(new Rect(plan.x, y, plan.width, 1), grid);

        Rect bounds = authoredMapBounds;
        if (bounds.width <= 0 || bounds.height <= 0) bounds = new Rect(-41, -33, 82, 64);
        float scale = Mathf.Min((plan.width - 12) / bounds.width, (plan.height - 12) / bounds.height);
        Vector2 origin = new Vector2(plan.center.x - bounds.center.x * scale, plan.center.y + bounds.center.y * scale);
        Vector2 Position(Vector3 point) => new Vector2(origin.x + point.x * scale, origin.y - point.z * scale);
        Rect WorldRect(Rect world) => new Rect(origin.x + world.xMin * scale, origin.y - world.yMax * scale,
            world.width * scale, world.height * scale);

        string hovered = floor == currentFloor ? CurrentRoom : FloorName(floor);
        Vector2 mouse = Event.current.mousePosition;
        if (floor == 0)
        {
            Rect corridor = WorldRect(new Rect(-23, -33, 5, 18));
            BlueprintRoom(corridor, false, false, true);
            if (corridor.Contains(mouse)) hovered = "Servis koridoru";
        }

        foreach (var room in rooms)
        {
            if (room.floor != floor) continue;
            Rect box = WorldRect(room.footprint);
            bool isCurrent = floor == currentFloor && room.Contains(player.transform.position);
            bool isHover = box.Contains(mouse);
            bool discovered = visited.Contains(room.roomId) || isCurrent;
            BlueprintRoom(box, isCurrent, isHover, discovered);
            DrawRoomName(box, room, discovered, expanded, isCurrent);
            if (isHover) hovered = discovered ? room.displayName : "?";
            if ((room.roomId == "R14" && maintenanceInvestigation != null && !maintenanceInvestigation.AccessOpen) ||
                ((room.roomId == "R07" || room.roomId == "R09") && !HasEvidence("chapter-one-complete")))
                DrawBlueprintLock(new Vector2(box.xMax - 8, box.yMin + 9));
        }

        // Door frames come from the authored scene, including the internal locker-room/shower door.
        foreach (var door in blueprintDoors)
        {
            if (door == null || Mathf.RoundToInt(door.position.y / FloorHeight) != floor) continue;
            Vector2 p = Position(door.position);
            float length = Mathf.Max(3, 4.2f * scale);
            bool horizontal = Mathf.Abs(door.right.x) > Mathf.Abs(door.right.z);
            float thickness = expanded ? 3f : 2f;
            PaperRect(horizontal ? new Rect(p.x - length / 2, p.y - thickness / 2, length, thickness) :
                new Rect(p.x - thickness / 2, p.y - length / 2, thickness, length), new Color32(169, 194, 179, 255));
        }

        if (blueprintNpcs != null)
        foreach (var npc in blueprintNpcs)
        {
            if (npc == null || npc.definition == null || Mathf.RoundToInt(npc.transform.position.y / FloorHeight) != floor)
                continue;
            Vector2 p = Position(npc.transform.position);
            PaperRect(new Rect(p.x - 2, p.y - 4, 4, 4), BlueprintLine);
            PaperRect(new Rect(p.x - 3, p.y + 1, 6, 5), BlueprintLine);
        }

        foreach (var task in activeObjectives)
        {
            if (!blueprintGoals.TryGetValue(task.EvidenceId, out var spot) || spot == null) continue;
            Vector3 goal = spot.approach != null ? spot.approach.position : spot.transform.position;
            if (Mathf.RoundToInt(goal.y / FloorHeight) != floor) continue;
            Vector2 p = Position(goal);
            var chosen = CurrentHudObjective();
            bool highlighted = chosen != null && chosen.EvidenceId == task.EvidenceId;
            if (highlighted)
            {
                float radius = expanded ? 10f : 6f;
                IndustrialPuzzleUi.Disc(p, radius + Mathf.Sin(Time.unscaledTime*3f)*1.2f, new Color(0.89f,.68f,.34f,.28f));
                IndustrialPuzzleUi.Disc(p, radius*.66f, BlueprintYellow);
                IndustrialUiArt.Label(new Rect(p.x-8,p.y-9,16,18), "!", IndustrialUiArt.StableText(new GUIStyle(blueprintMarker), IndustrialUiArt.Ink));
            }
            else IndustrialUiArt.Label(new Rect(p.x + 1, p.y - 12, 13, 18), "!", blueprintMarker);
        }

        if (floor == currentFloor)
        {
            Vector2 point = Position(player.transform.position);
            float pulse = (expanded ? 10f : 7f) + 1.4f * Mathf.Sin(Time.unscaledTime * 3.5f);
            if (blueprintDot == null)
            {
                const int size = 24;
                blueprintDot = new Texture2D(size, size, TextureFormat.RGBA32, false)
                {
                    name = "Blueprint player dot", hideFlags = HideFlags.HideAndDontSave,
                    filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp
                };
                var pixels = new Color32[size * size];
                for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float distance = Vector2.Distance(new Vector2(x, y), new Vector2(11.5f, 11.5f));
                    pixels[y * size + x] = new Color32(255, 255, 255, distance <= 10.5f ? (byte)255 : (byte)0);
                }
                blueprintDot.SetPixels32(pixels);
                blueprintDot.Apply();
            }
            Color old = GUI.color;
            GUI.color = BlueprintYellow;
            GUI.DrawTexture(new Rect(point.x - pulse / 2, point.y - pulse / 2, pulse, pulse), blueprintDot);
            GUI.color = old;
            Matrix4x4 previous = GUI.matrix;
            float angle = Mathf.Atan2(player.transform.forward.x, player.transform.forward.z) * Mathf.Rad2Deg;
            GUIUtility.RotateAroundPivot(angle, point);
            if (blueprintArrow == null)
            {
                const int size = 32;
                blueprintArrow = new Texture2D(size, size, TextureFormat.RGBA32, false)
                {
                    hideFlags = HideFlags.HideAndDontSave, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp
                };
                var pixels = new Color32[size * size];
                for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float limit = (30f - y) * .40f;
                    bool inside = y >= 5 && y <= 30 && Mathf.Abs(x - 15.5f) <= limit;
                    pixels[y * size + x] = inside ? new Color32(255, 255, 255, 255) : new Color32(0, 0, 0, 0);
                }
                blueprintArrow.SetPixels32(pixels);
                blueprintArrow.Apply();
            }
            Color arrowColor = GUI.color;
            GUI.color = BlueprintYellow;
            float arrowSize = expanded ? 15f : 12f;
            GUI.DrawTexture(new Rect(point.x - arrowSize / 2, point.y - arrowSize - pulse / 2, arrowSize, arrowSize), blueprintArrow);
            GUI.color = arrowColor;
            GUI.matrix = previous;
        }
        return hovered;
    }

    private void BlueprintRoom(Rect rect, bool current, bool hover, bool discovered)
    {
        PaperRect(rect, new Color32(100, 137, 131, 210));
        if (rect.width <= 2f || rect.height <= 2f) return;
        Color fill = current ? new Color32(61, 91, 83, 220) :
            hover ? new Color32(54, 77, 73, 230) : discovered ? new Color32(35, 53, 52, 235) : new Color32(24, 36, 36, 235);
        PaperRect(new Rect(rect.x + 1, rect.y + 1, rect.width - 2, rect.height - 2), fill);
    }

    private void DrawRoomName(Rect box, InvestigationRoom room, bool discovered, bool expanded, bool current)
    {
        if (box.width < 12 || box.height < 10) return;
        string title = discovered ? (expanded ? room.displayName : ShortRoomName(room)) : "?";
        Rect labelRect = new Rect(box.x + 2, box.y + 2, box.width - 4, box.height - 4);
        blueprintRoomLabel.normal.textColor = current ? BlueprintYellow : discovered ? InvestigationHudSkin.Text : BlueprintLine;
        blueprintRoomLabel.fontSize = discovered ? (expanded ? 14 : 9) : (expanded ? 22 : 13);
        var content = new GUIContent(title);
        int minimum = expanded ? 9 : 7;
        while (blueprintRoomLabel.fontSize > minimum && blueprintRoomLabel.CalcHeight(content, labelRect.width) > labelRect.height)
            blueprintRoomLabel.fontSize--;
        IndustrialUiArt.Label(labelRect, content, blueprintRoomLabel);
    }

    private static string ShortRoomName(InvestigationRoom room)
    {
        switch (room.roomId)
        {
            case "R01": return "Giriş";
            case "R02": return "Soyunma";
            case "R03": return "Duş/WC";
            case "R04": return "Yemek";
            case "R05": return "Ofis";
            case "R06": return "Kontrol";
            case "R07": return "Arşiv";
            case "R08": return "Revir";
            case "R09": return "Lab.";
            case "R10": return "Depo";
            case "R11": return "Bakım";
            case "R12": return "Kazan";
            case "R13": return "Üretim holü";
            case "R14": return "Teknik";
            case "T01": return "Denetim";
            default: return room.displayName;
        }
    }
    private void DrawBlueprintLock(Vector2 p)
    {
        PaperRect(new Rect(p.x - 3, p.y - 7, 6, 6), BlueprintLine);
        PaperRect(new Rect(p.x - 2, p.y - 6, 4, 4), BlueprintPaper);
        PaperRect(new Rect(p.x - 5, p.y - 3, 10, 8), BlueprintYellow);
        PaperRect(new Rect(p.x - 1, p.y - 1, 2, 4), BlueprintPaper);
    }
}
