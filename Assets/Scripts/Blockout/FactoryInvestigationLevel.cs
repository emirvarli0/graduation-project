using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>Three-floor cutaway, following camera, room map and a small investigation interaction scaffold.</summary>
public sealed class FactoryInvestigationLevel : MonoBehaviour
{
    public const float FloorHeight = 8f;
    public const int GroundLayer = 9;
    public const int StairLayer = 11;
    public static FactoryInvestigationLevel Instance { get; private set; }
    public InvestigationPlayerController player;
    public Camera sceneCamera;
    public Transform[] floorRoots;
    public InvestigationRoom[] rooms;
    public InvestigationStairwell[] stairs;
    public Transform productionBelowGallery;
    public int currentFloor;
    public int previewFloor;
    public bool openHallLayout;
    public FactoryMaintenanceInvestigation maintenanceInvestigation;
    public Rect authoredMapBounds;

    private Renderer[][] floorRenderers;
    private Light[][] floorLights;
    private readonly HashSet<string> evidence = new HashSet<string>();
    private readonly List<string> notebook = new List<string>();
    private readonly List<string> visited = new List<string>();
    private string currentRoom = "Ana koridor";
    private InvestigationSpot openSpot;
    private bool mapOpen;
    private bool notebookOpen;
    private int mapFloor;
    private Vector2 notebookScroll;
    private string toast;
    private float toastUntil;
    private float zoom = 15.5f;
    private GUIStyle body, heading, small, label, button;
    private Texture2D panelTexture;
    private readonly Vector3 cameraOffset = new Vector3(-17f, 25f, -22f);
    private readonly List<InvestigationOccluder> occludedWalls = new List<InvestigationOccluder>();

    public int ClickMask => (1 << (GroundLayer + currentFloor)) | (1 << StairLayer);
    public string CurrentRoom => currentRoom;
    public int EvidenceCount => evidence.Count;
    public bool CameraOverrideActive { get; private set; }
    public void SetCameraOverride(bool active) { CameraOverrideActive = active; }
    private bool TeamPanelOpen => FactoryAdventureSystem.PanelOpen || (FactoryGame.Instance != null && FactoryGame.Instance.PanelOpen) || (maintenanceInvestigation != null && maintenanceInvestigation.PanelOpen) || InvestigationPuzzlePanel.AnyOpen;
    public bool PanelOpen => openSpot != null || mapOpen || notebookOpen || TeamPanelOpen;
    public bool BlocksWorldInput
    {
        get
        {
            if (PanelOpen) return true;
            if (FactoryAdventureSystem.PointerOverInventory) return true;
            if (!InvestigationInput.HasPointer) return false;
            Vector2 mouse = InvestigationInput.PointerPosition;
            if (FactoryAdventureSystem.Instance != null) return mouse.x > Screen.width - 310 && (mouse.y < 58 || (maintenanceInvestigation != null && mouse.y > Screen.height - 108));
            return mouse.y > Screen.height - 78f;
        }
    }

    private void Awake()
    {
        Instance = this;
        Application.runInBackground = true;
        currentFloor = Mathf.Clamp(Mathf.RoundToInt(player.transform.position.y / FloorHeight), -1, 1);
        ApplyFloor(currentFloor);
        sceneCamera.transform.SetPositionAndRotation(player.transform.position + cameraOffset,
            Quaternion.LookRotation(-cameraOffset, Vector3.up));
        ShowToast("Fabrikayı keşfet. Karakterlere ve eşyalara tıklayarak yaklaşabilirsin.", 7f);
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
        if (panelTexture != null) Destroy(panelTexture);
    }

    private void Update()
    {
        if (InvestigationInput.EscapePressed) { openSpot = null; mapOpen = false; notebookOpen = false; }
        if (!TeamPanelOpen && InvestigationInput.MapPressed) { mapOpen = !mapOpen; notebookOpen = false; openSpot = null; mapFloor = currentFloor; if (mapOpen) player.Stop(); }
        if (!TeamPanelOpen && InvestigationInput.NotebookPressed) { notebookOpen = !notebookOpen; mapOpen = false; openSpot = null; if (notebookOpen) player.Stop(); }
        int floor = Mathf.Clamp(Mathf.RoundToInt(player.transform.position.y / FloorHeight), -1, 1);
        if (floor != currentFloor) ApplyFloor(floor);
        currentRoom = openHallLayout ? "Üretim salonu" : "Ana koridor";
        foreach (var room in rooms)
        {
            if (room.floor != currentFloor || !room.Contains(player.transform.position)) continue;
            currentRoom = room.displayName;
            if (!visited.Contains(room.roomId)) visited.Add(room.roomId);
            break;
        }
        if (!CameraOverrideActive && !PanelOpen && InvestigationInput.HasPointer)
            zoom = Mathf.Clamp(zoom - InvestigationInput.ScrollSteps * 1.44f, 11.5f, 24f);
    }

    private void LateUpdate()
    {
        if (!CameraOverrideActive)
        {
            Vector3 target = player.transform.position + cameraOffset;
            sceneCamera.transform.position = Vector3.Lerp(sceneCamera.transform.position, target, 1f - Mathf.Exp(-6f * Time.deltaTime));
            sceneCamera.orthographicSize = Mathf.Lerp(sceneCamera.orthographicSize, zoom, 1f - Mathf.Exp(-7f * Time.deltaTime));
        }
        UpdateWallCutaway();
    }

    private void UpdateWallCutaway()
    {
        foreach (var wall in occludedWalls)
            if (wall != null && wall.gameObject.layer == GroundLayer + currentFloor) wall.SetHidden(false);
        occludedWalls.Clear();
        Vector3 focus = player.transform.position + Vector3.up * 1.2f;
        Vector3 direction = sceneCamera.transform.position - focus;
        foreach (var hit in Physics.SphereCastAll(focus, .35f, direction.normalized, direction.magnitude, 1 << (GroundLayer + currentFloor), QueryTriggerInteraction.Ignore))
        {
            var wall = hit.collider.GetComponent<InvestigationOccluder>();
            if (wall == null || occludedWalls.Contains(wall)) continue;
            wall.SetHidden(true); occludedWalls.Add(wall);
        }
    }

    public void ApplyFloor(int floor)
    {
        foreach (var wall in occludedWalls) if (wall != null) wall.SetHidden(false);
        occludedWalls.Clear();
        currentFloor = Mathf.Clamp(floor, -1, 1);
        if (floorRenderers == null)
        {
            floorRenderers = new Renderer[floorRoots.Length][];
            floorLights = new Light[floorRoots.Length][];
            for (int i = 0; i < floorRoots.Length; i++)
            {
                floorRenderers[i] = floorRoots[i].GetComponentsInChildren<Renderer>(true);
                floorLights[i] = floorRoots[i].GetComponentsInChildren<Light>(true);
            }
        }
        for (int i = 0; i < floorRoots.Length; i++)
        {
            foreach (var part in floorRenderers[i]) part.enabled = i == currentFloor + 1;
            foreach (var lamp in floorLights[i]) lamp.enabled = i == currentFloor + 1;
        }
        foreach (var stair in stairs) stair.ShowFor(currentFloor);
        // The upper observation void shows the actual lower room, without accepting clicks on its floor.
        if (currentFloor == 1 && productionBelowGallery != null)
        {
            foreach (var part in productionBelowGallery.GetComponentsInChildren<Renderer>(true)) part.enabled = true;
            foreach (var lamp in productionBelowGallery.GetComponentsInChildren<Light>(true)) lamp.enabled = true;
        }
        // The rework's upper arrival balcony overlooks the production floor. The click mask still
        // accepts only the upper level and the stair, so the visible lower floor is context only.
        if (currentFloor == 1 && maintenanceInvestigation != null)
        {
            foreach (var part in floorRenderers[1]) if (part != null) part.enabled = true;
            foreach (var lamp in floorLights[1]) if (lamp != null) lamp.enabled = lamp != maintenanceInvestigation.runningLight || maintenanceInvestigation.WorkCompleted;
        }
        if (sceneCamera != null) sceneCamera.cullingMask = (1 << 0) | ClickMask | (currentFloor == 1 ? 1 << GroundLayer : 0);
    }

    public void Interact(InvestigationSpot spot)
    {
        if (maintenanceInvestigation != null && spot.maintenanceAction != FactoryMaintenanceInvestigation.Action.None)
        {
            player.Stop();
            maintenanceInvestigation.Interact(spot);
            return;
        }
        if (spot.kind == InvestigationSpot.SpotKind.Stairs)
        {
            player.WalkTo(spot.destination);
            ShowToast(FloorName(spot.destinationFloor) + " merdivenine ilerleniyor.");
            return;
        }
        player.Stop();
        openSpot = spot;
        RecordEvidence(spot.evidenceId, spot.title, spot.description);
        if (FactoryAdventureSystem.Instance != null)
        {
            FactoryAdventureSystem.Instance.ShowObservation(spot, InteractionText(spot));
            openSpot = null;
        }
    }

    /// <summary>With an item selected, arriving at a spot uses that item instead of examining the spot.</summary>
    public bool TryUseSelectedItem(InvestigationSpot spot)
    {
        var inventory = FactoryAdventureSystem.Instance;
        if (inventory == null || spot.kind == InvestigationSpot.SpotKind.Stairs) return false;
        string item = inventory.SelectedItem;
        if (string.IsNullOrEmpty(item)) return false;
        player.Stop();
        var use = spot.GetComponent<InvestigationItemUse>();
        if (use != null) use.Use(item, this, inventory);
        else ShowToast(item + " burada işe yaramaz.");
        return true;
    }

    public bool HasEvidence(string id) => evidence.Contains(id);
    public void RecordEvidence(string id, string title, string description)
    {
        if (string.IsNullOrEmpty(id) || !evidence.Add(id)) return;
        notebook.Add(title + "\n" + description);
        ShowToast("Araştırma defterine eklendi: " + title);
    }
    public void ClosePanels() { InvestigationPuzzlePanel.Close(); openSpot = null; mapOpen = false; notebookOpen = false; if (FactoryAdventureSystem.Instance != null) FactoryAdventureSystem.Instance.ClosePanels(); }
    public string InteractionText(InvestigationSpot spot)
    {
        string text = spot.description;
        if (!string.IsNullOrEmpty(spot.requiredEvidence) && HasEvidence(spot.requiredEvidence)) text += "\n\n" + spot.followup;
        return text;
    }
    public void ShowToast(string text, float duration = 3.5f) { toast = text; toastUntil = Time.unscaledTime + duration; }
    public static string FloorName(int floor) => floor < 0 ? "Bodrum" : floor > 0 ? "Üst kat" : "Zemin kat";

    private void EnsureStyles()
    {
        if (body != null) return;
        panelTexture = new Texture2D(1, 1);
        panelTexture.SetPixel(0, 0, new Color(0.035f, 0.055f, 0.063f, 0.97f));
        panelTexture.Apply();
        body = new GUIStyle(GUI.skin.label) { fontSize = 17, wordWrap = true, padding = new RectOffset(10, 10, 8, 8) };
        body.normal.textColor = new Color(0.85f, 0.84f, 0.76f);
        heading = new GUIStyle(body) { fontSize = 23, fontStyle = FontStyle.Bold };
        heading.normal.textColor = new Color(0.91f, 0.71f, 0.39f);
        small = new GUIStyle(body) { fontSize = 13 };
        label = new GUIStyle(small) { alignment = TextAnchor.MiddleCenter, padding = new RectOffset(3, 3, 3, 3) };
        button = new GUIStyle(GUI.skin.button) { fontSize = 15, padding = new RectOffset(12, 12, 8, 8) };
    }

    private void OnGUI()
    {
        EnsureStyles();
        if (TeamPanelOpen) return;
        bool teamUI = FactoryAdventureSystem.Instance != null;
        float controlsY = teamUI ? Screen.height - 48 : 18;
        if (teamUI)
            GUI.Label(new Rect(18, Screen.height - 40, Screen.width - 350, 32), FloorName(currentFloor) + " / " + currentRoom, small);
        else
        {
            GUI.DrawTexture(new Rect(0, 0, Screen.width, 76), panelTexture);
            GUI.Label(new Rect(20, 8, Screen.width * 0.62f, 34), "FABRİKA  /  " + currentRoom, heading);
            GUI.Label(new Rect(28, 43, 600, 25), FloorName(currentFloor) + "   •   Sol tık: yürü / incele   •   Sağ tık: dur   •   Tekerlek: yakınlaştır", small);
        }
        if (GUI.Button(new Rect(Screen.width - 290, controlsY, 125, 38), "Harita  [M]", button)) { mapOpen = !mapOpen; notebookOpen = false; openSpot = null; mapFloor = currentFloor; if (mapOpen) player.Stop(); }
        if (GUI.Button(new Rect(Screen.width - 155, controlsY, 135, 38), "Defter  [Tab]", button)) { notebookOpen = !notebookOpen; mapOpen = false; openSpot = null; if (notebookOpen) player.Stop(); }
        if (mapOpen) DrawMap();
        else if (notebookOpen) DrawNotebook();
        else if (openSpot != null) DrawInteraction();
        else if (player.Hovered != null && InvestigationInput.HasPointer)
        {
            Vector2 point = InvestigationInput.PointerPosition;
            Rect hint = new Rect(Mathf.Clamp(point.x + 18, 8, Screen.width - 278), Mathf.Clamp(Screen.height - point.y + 16, 82, Screen.height - 58), 270, 48);
            GUI.DrawTexture(hint, panelTexture);
            string held = FactoryAdventureSystem.Instance != null ? FactoryAdventureSystem.Instance.SelectedItem : null;
            GUI.Label(hint, string.IsNullOrEmpty(held) ? player.Hovered.title : held + "  →  " + player.Hovered.title, small);
        }
        if (Time.unscaledTime < toastUntil)
        {
            Rect rect = new Rect(24, Screen.height - 65, Mathf.Min(740, Screen.width - 48), 46);
            GUI.DrawTexture(rect, panelTexture);
            GUI.Label(rect, toast, small);
        }
    }

    private Rect Panel(float width, float height)
    {
        width = Mathf.Min(width, Screen.width - 48);
        height = Mathf.Min(height, Screen.height - 120);
        Rect rect = new Rect((Screen.width - width) / 2, (Screen.height - height) / 2 + 24, width, height);
        GUI.DrawTexture(rect, panelTexture);
        return rect;
    }

    private void DrawInteraction()
    {
        Rect rect = Panel(790, 315);
        GUI.Label(new Rect(rect.x + 18, rect.y + 14, rect.width - 36, 46), openSpot.title, heading);
        GUI.Label(new Rect(rect.x + 18, rect.y + 65, rect.width - 36, rect.height - 135), InteractionText(openSpot), body);
        if (GUI.Button(new Rect(rect.xMax - 155, rect.yMax - 55, 130, 36), "Devam et", button)) openSpot = null;
    }

    private void DrawNotebook()
    {
        Rect rect = Panel(850, 610);
        GUI.Label(new Rect(rect.x + 20, rect.y + 10, rect.width - 40, 45), "ARAŞTIRMA DEFTERİ", heading);
        Rect view = new Rect(rect.x + 20, rect.y + 66, rect.width - 40, rect.height - 125);
        notebookScroll = GUI.BeginScrollView(view, notebookScroll, new Rect(0, 0, view.width - 25, Mathf.Max(view.height, notebook.Count * 125)));
        if (notebook.Count == 0) GUI.Label(new Rect(8, 8, view.width - 40, 80), "İncelediğin kayıtlar ve bulgular burada birikecek.", body);
        for (int i = 0; i < notebook.Count; i++) GUI.Label(new Rect(8, i * 125, view.width - 40, 120), notebook[i], body);
        GUI.EndScrollView();
        if (GUI.Button(new Rect(rect.xMax - 150, rect.yMax - 48, 125, 34), "Kapat", button)) notebookOpen = false;
    }

    private void DrawMap()
    {
        Rect rect = Panel(1050, 650);
        GUI.Label(new Rect(rect.x + 18, rect.y + 10, 500, 45), "FABRİKA  /  KAT PLANI", heading);
        bool rework = maintenanceInvestigation != null;
        for (int floor = -1; floor <= 1; floor++)
            if ((!openHallLayout || floor == 0 || (rework && floor == 1 && maintenanceInvestigation.WorkCompleted)) && GUI.Button(new Rect(rect.x + 24 + (openHallLayout ? floor : floor + 1) * 145, rect.y + 65, 135, 36), FloorName(floor), button)) mapFloor = floor;
        Rect plan = new Rect(rect.x + 42, rect.y + 130, rect.width - 84, rect.height - 218);
        Rect bounds = rework ? authoredMapBounds : new Rect(-24, -16, 48, 32);
        float scale = rework ? Mathf.Min(plan.width / (bounds.width + 4), plan.height / (bounds.height + 4)) : openHallLayout ? Mathf.Min(plan.width / 52f, plan.height / 36f) : Mathf.Min(plan.width / 88f, plan.height / 46f);
        Vector2 origin = new Vector2(plan.center.x - (rework ? bounds.center.x * scale : 0), plan.center.y + (rework ? bounds.center.y * scale : 0));
        Rect ToMap(Rect world) => new Rect(origin.x + world.xMin * scale, origin.y - world.yMax * scale, world.width * scale, world.height * scale);
        var old = GUI.color;
        GUI.color = new Color(0.28f, 0.32f, 0.32f);
        if (!rework || mapFloor == 0) GUI.DrawTexture(ToMap(openHallLayout ? bounds : new Rect(-34, -3, 68, 6)), Texture2D.whiteTexture);
        foreach (var room in rooms)
        {
            if (room.floor != mapFloor) continue;
            Rect box = ToMap(room.footprint);
            GUI.color = visited.Contains(room.roomId) ? new Color(0.35f, 0.43f, 0.41f) : new Color(0.19f, 0.25f, 0.27f);
            GUI.DrawTexture(box, Texture2D.whiteTexture);
            GUI.color = old;
            GUI.Box(box, GUIContent.none);
            GUI.Label(box, room.displayName, label);
        }
        GUI.color = old;
        if (rework) { /* Stair is named in its authored map region. */ }
        else if (openHallLayout)
            GUI.Label(ToMap(new Rect(17, -15, 6, 7)), "KAT 2\nKİLİTLİ", label);
        else
        {
            GUI.Label(ToMap(new Rect(-43, -14, 10, 28)), "A\nMERDİVEN", label);
            GUI.Label(ToMap(new Rect(33, -14, 10, 28)), "B\nMERDİVEN", label);
        }
        if (mapFloor == currentFloor)
        {
            Vector3 p = player.transform.position;
            GUI.color = new Color(1f, 0.7f, 0.25f);
            GUI.DrawTexture(new Rect(origin.x + p.x * scale - 5, origin.y - p.z * scale - 5, 10, 10), Texture2D.whiteTexture);
            GUI.color = old;
        }
        string mapHint = openHallLayout ? "Sarı işaret: sen   •   Üst kata erişim kilitli." : "Sarı işaret: sen   •   A / B: katları bağlayan merdivenler";
        if (rework && maintenanceInvestigation.WorkCompleted) mapHint = "Sarı işaret: sen   •   Teknik kat erişimi açık.";
        GUI.Label(new Rect(rect.x + 24, rect.yMax - 78, rect.width - 210, 56), mapHint + "\nİncelediğin kayıtları defterden tekrar okuyabilirsin.", small);
        if (GUI.Button(new Rect(rect.xMax - 150, rect.yMax - 53, 125, 34), "Kapat", button)) mapOpen = false;
    }
}
