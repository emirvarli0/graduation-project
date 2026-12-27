using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>Three-floor cutaway, following camera, room map and a small investigation interaction scaffold.</summary>
public sealed partial class FactoryInvestigationLevel : MonoBehaviour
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
    private readonly Dictionary<string, int> evidence = new Dictionary<string, int>();
    private readonly List<KeyValuePair<string, string>> notebook = new List<KeyValuePair<string, string>>();
    private readonly List<string> visited = new List<string>();
    private string currentRoom = "Ana koridor";
    private InvestigationSpot openSpot;
    private bool mapOpen;
    private bool notebookOpen;
    private int mapFloor;
    private Vector2 notebookScroll, entryScroll;
    private int selectedEntry;
    private int unreadNotebookNotices;
    private enum NotebookSection { Tasks, Evidence, People, Deduction }
    private NotebookSection notebookSection = NotebookSection.Tasks;
    private readonly List<InvestigationNotebookPerson> notebookPeople = new List<InvestigationNotebookPerson>();
    private int selectedPerson;
    private Vector2 peopleScroll, personDetailScroll;
    private Material graphitePortraitMaterial;
    private readonly List<KeyValuePair<string, string>> notebookNotices = new List<KeyValuePair<string, string>>();
    private readonly List<InvestigationChapterOneObjectives.Task> activeObjectives = new List<InvestigationChapterOneObjectives.Task>();
    private readonly List<InvestigationChapterOneObjectives.Task> finishedObjectives = new List<InvestigationChapterOneObjectives.Task>();
    private readonly HashSet<string> announcedObjectives = new HashSet<string>();
    private readonly HashSet<string> announcedCompletions = new HashSet<string>();
    private Vector2 objectiveScroll, noticeScroll;
    private string lastLegacyObjective;
    private GUIStyle taskInk, finishedInk, notebookSectionStyle, fieldFeedbackStyle;
    private bool notebookNoticePending;
    private float notebookNoticeStartedAt = -100f;
    private AudioSource notebookAudio;
    private GUIStyle notebookTitleStyle, notebookKeyStyle, notebookTabStyle;
    private GUIStyle ink, inkHeading;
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
    public bool UsesChapterOneNotebook { get; private set; }
    public FactoryChapterMenu ChapterMenu { get; private set; }
    public FactoryChapterFeedback ChapterFeedback { get; private set; }
    public bool CameraOverrideActive { get; private set; }
    public void SetCameraOverride(bool active) { CameraOverrideActive = active; }
    internal float FollowCameraZoom => zoom;
    internal void AdjustFollowCameraZoom(float scrollSteps)
    {
        zoom = Mathf.Clamp(zoom - scrollSteps * 1.44f, 11.5f, 24f);
    }
    private bool TeamPanelOpen => FactoryAdventureSystem.PanelOpen || (FactoryGame.Instance != null && FactoryGame.Instance.PanelOpen) || (maintenanceInvestigation != null && maintenanceInvestigation.PanelOpen) || InvestigationPuzzlePanel.AnyOpen;
    public bool PanelOpen => (ChapterMenu != null && ChapterMenu.BlocksGame) || (player != null && player.InteractionAnimating) || openSpot != null || mapOpen || notebookOpen || TeamPanelOpen;
    public bool BlocksWorldInput
    {
        get
        {
            if (PanelOpen || BlueprintTransitioning) return true;
            if (FactoryAdventureSystem.PointerOverInventory) return true;
            if (!InvestigationInput.HasPointer) return false;
            Vector2 mouse = InvestigationInput.PointerPosition;
            Rect notebookButton = NotebookButtonRect();
            if (unreadNotebookNotices > 0)
            {
                notebookButton.yMin -= 16f;
            }
            if (notebookButton.Contains(new Vector2(mouse.x, Screen.height - mouse.y))) return true;
            if (UsesChapterOneNotebook && (BlueprintHudRect().Contains(new Vector2(mouse.x, Screen.height - mouse.y)) || (activeObjectives.Count > 0 && ObjectiveHudRect().Contains(new Vector2(mouse.x, Screen.height - mouse.y))))) return true;
            if (FactoryAdventureSystem.Instance != null) return mouse.x > Screen.width - 310 && (mouse.y < 58 || (maintenanceInvestigation != null && !UsesChapterOneNotebook && mouse.y > Screen.height - 108));
            return mouse.y > Screen.height - 78f;
        }
    }

    private void Awake()
    {
        Instance = this;
        Application.runInBackground = true;
        currentFloor = Mathf.Clamp(Mathf.RoundToInt(player.transform.position.y / FloorHeight), -1, 1);

        sceneCamera.transform.SetPositionAndRotation(player.transform.position + cameraOffset,
            Quaternion.LookRotation(-cameraOffset, Vector3.up));
        foreach (var pickup in GetComponentsInChildren<InvestigationPickup>(true))
        {
            var spot = pickup.GetComponent<InvestigationSpot>();
            if (spot != null && spot.evidenceId == "orhan-note")
            {
                UsesChapterOneNotebook = true;
                break;
            }
        }
        if (UsesChapterOneNotebook)
        {
            InvestigationChapterOnePuzzleBindings.Install(this);
            InitializeNotebookPeople();
            InitializeBlueprint();
            var roomCamera = gameObject.AddComponent<InvestigationReworkRoomCamera>();
            roomCamera.Initialize(this);
            foreach (var identity in GetComponentsInChildren<InvestigationNpcIdentity>(true))
            {
                if (identity.StableId != "NPC_SUPERVISOR" && identity.StableId != "NPC_MEDIC" &&
                    identity.StableId != "NPC_TECHNICIAN") continue;
                var routine = identity.GetComponent<InvestigationNpcRoutine>();
                if (routine == null) routine = identity.gameObject.AddComponent<InvestigationNpcRoutine>();
                routine.Initialize(this, identity);
            }
            ChapterFeedback = gameObject.AddComponent<FactoryChapterFeedback>();
            ChapterFeedback.Initialize(this);
            RefreshChapterObjectives();
            ChapterMenu = gameObject.AddComponent<FactoryChapterMenu>();
            ChapterMenu.Initialize(this);
            gameObject.AddComponent<FactoryChapterEnvironment>().Initialize(this);
            gameObject.AddComponent<FactoryWorldItems>().Initialize(this);
            player.GetComponentInChildren<GoatWorkerVisualMotion>(true)?.InitializeForInvestigation();
        }
        else ShowToast("Fabrikayı keşfet. Karakterlere ve eşyalara tıklayarak yaklaşabilirsin.", 7f);
        // Cache floor renderers after the NPC skins have been constructed.
        ApplyFloor(currentFloor);
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
        if (panelTexture != null) Destroy(panelTexture);
        if (notebookAudio != null) Destroy(notebookAudio);
        foreach (var person in notebookPeople)
        {
            if (person.GraphitePortrait == null) continue;
            person.GraphitePortrait.Release();
            Destroy(person.GraphitePortrait);
        }
        if (graphitePortraitMaterial != null) Destroy(graphitePortraitMaterial);
        if (blueprintDot != null) Destroy(blueprintDot);
        if (blueprintArrow != null) Destroy(blueprintArrow);
    }

    private void Update()
    {
        if ((ChapterMenu != null && ChapterMenu.BlocksGame) || (player != null && player.InteractionAnimating)) return;
        if (InvestigationInput.EscapePressed) { openSpot = null; mapOpen = false; notebookOpen = false; }
        if (!TeamPanelOpen && InvestigationInput.MapPressed) { mapOpen = !mapOpen; notebookOpen = false; openSpot = null; mapFloor = currentFloor; if (mapOpen) player.Stop(); }
        if (!TeamPanelOpen && InvestigationInput.NotebookPressed) ToggleNotebook();
        UpdateBlueprintMotion();
        RefreshLegacyNotebookObjective();
        if (notebookNoticePending && !TeamPanelOpen && !notebookOpen)
        {
            notebookNoticePending = false;
            notebookNoticeStartedAt = Time.unscaledTime;
            PlayNotebookPaper();
        }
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
            AdjustFollowCameraZoom(InvestigationInput.ScrollSteps);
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
        if (UsesChapterOneNotebook && sceneCamera.orthographic)
        {
            float depth = Vector3.Dot(direction, -sceneCamera.transform.forward);
            direction = -sceneCamera.transform.forward * Mathf.Max(.1f, depth);
        }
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
        if (UsesChapterOneNotebook && InvestigationChapterOnePuzzleBindings.TryUse(spot, item, this, inventory)) return true;
        var use = spot.GetComponent<InvestigationItemUse>();
        if (use != null) use.Use(item, this, inventory);
        else ShowToast(item + " burada işe yaramaz.");
        return true;
    }

    public bool HasEvidence(string id) => !string.IsNullOrEmpty(id) && evidence.ContainsKey(id);
    public void RecordEvidence(string id, string title, string description)
    {
        if (string.IsNullOrEmpty(id) || evidence.ContainsKey(id)) return;
        evidence.Add(id, notebook.Count);
        notebook.Add(new KeyValuePair<string, string>(title, description));
        selectedEntry = notebook.Count - 1;
        notebookScroll = entryScroll = Vector2.zero;

        RecordNotebookNotice("Yeni kanıt", title);
        if (UsesChapterOneNotebook) RefreshChapterObjectives();
    }

    public void RecordNotebookNotice(string title, string message)
    {
        if (string.IsNullOrEmpty(message)) return;
        if (notebookNotices.Count > 0)
        {
            var last = notebookNotices[notebookNotices.Count - 1];
            if (last.Key == title && last.Value == message) return;
        }

        notebookNotices.Add(new KeyValuePair<string, string>(title, message));
        noticeScroll = Vector2.zero;
        if (notebookOpen)
        {
            PlayNotebookPaper();
            return;
        }

        unreadNotebookNotices++;
        // Evidence often opens dialogue. Animate once the notebook control is visible.
        notebookNoticePending = true;
    }

    private void InitializeNotebookPeople()
    {
        var identities = GetComponentsInChildren<InvestigationNpcIdentity>(true);
        AddNotebookPerson(identities, "NPC_SUPERVISOR", "Ana üretim / Yemekhane",
            "rifat-statement", "rifat-left", "machine-log", "clue-1", "form-stamped");
        AddNotebookPerson(identities, "NPC_MEDIC", "Revir", "nermin-met", "medic-margin-note", "true-medical-note", "clue-3", "broken-access-card");
        AddNotebookPerson(identities, "NPC_TECHNICIAN", "Kazan dairesi",
            "ziya-met", "ziya-tea", "ziya-testimony", "showers-steam");
    }

    private void AddNotebookPerson(InvestigationNpcIdentity[] identities, string npcId, string workArea, params string[] evidenceIds)
    {
        foreach (var identity in identities)
        {
            if (identity.definition == null || identity.StableId != npcId) continue;
            notebookPeople.Add(new InvestigationNotebookPerson(identity.definition, workArea, evidenceIds));
            return;
        }
    }

    public void RecordNpcConversation(InvestigationNpcIdentity identity, string text, bool legacyWorkOrder)
    {
        if (!UsesChapterOneNotebook || identity == null || string.IsNullOrEmpty(identity.StableId)) return;
        for (int i = 0; i < notebookPeople.Count; i++)
        {
            var person = notebookPeople[i];
            if (person.Definition.npcId != identity.StableId) continue;

            bool alreadyMet = person.Met;
            if (!person.AddConversation(text, legacyWorkOrder)) return;

            selectedPerson = i;
            personDetailScroll = Vector2.zero;
            RecordNotebookNotice(alreadyMet ? "Kişi dosyası güncellendi" : "Yeni kişi kaydı",
                person.Definition.displayName);
            return;
        }
    }

    private bool TryGetNotebookEvidence(string id, out KeyValuePair<string, string> entry)
    {
        if (evidence.TryGetValue(id, out int index))
        {
            entry = notebook[index];
            return true;
        }
        entry = default;
        return false;
    }

    private Texture NotebookPortrait(InvestigationNotebookPerson person)
    {
        Texture source = person.Definition.dialoguePortrait;
        if (source == null) return null;
        if (person.GraphitePortrait != null && person.GraphitePortrait.IsCreated())
            return person.GraphitePortrait;
        if (Event.current.type != EventType.Repaint) return source;

        if (graphitePortraitMaterial == null)
        {
            Shader shader = Resources.Load<Shader>("Notebook/GraphitePortrait");
            if (shader == null || !shader.isSupported) return source;
            graphitePortraitMaterial = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
        }

        if (person.GraphitePortrait != null)
        {
            person.GraphitePortrait.Release();
            Destroy(person.GraphitePortrait);
        }
        float scale = Mathf.Min(1f, 512f / Mathf.Max(source.width, source.height));
        var target = new RenderTexture(Mathf.Max(1, Mathf.RoundToInt(source.width * scale)),
            Mathf.Max(1, Mathf.RoundToInt(source.height * scale)), 0, RenderTextureFormat.ARGB32)
        {
            name = person.Definition.npcId + " / Notebook portrait",
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp,
            hideFlags = HideFlags.HideAndDontSave
        };

        RenderTexture previous = RenderTexture.active;
        try
        {
            target.Create();
            Graphics.Blit(source, target, graphitePortraitMaterial);
        }
        finally
        {
            RenderTexture.active = previous;
        }
        person.GraphitePortrait = target;
        return target;
    }

    private void RefreshChapterObjectives()
    {
        activeObjectives.Clear();
        finishedObjectives.Clear();

        foreach (var task in InvestigationChapterOneObjectives.All)
        {
            if (HasEvidence(task.EvidenceId))
            {
                finishedObjectives.Add(task);
                if (announcedCompletions.Add(task.EvidenceId))
                {
                    RecordNotebookNotice("Görev tamamlandı", task.Title);
                    ChapterFeedback?.Task(task.Title);
                }
            }
            else if (task.IsAvailable(this))
            {
                activeObjectives.Add(task);
                if (announcedObjectives.Add(task.EvidenceId))
                    RecordNotebookNotice("Yeni görev", task.Title + "\n" + ObjectiveAction(task));
            }
        }
        objectiveScroll = Vector2.zero;
    }

    private void RefreshLegacyNotebookObjective()
    {
        if (!UsesChapterOneNotebook || maintenanceInvestigation == null || !maintenanceInvestigation.HasOrder) return;
        string objective = maintenanceInvestigation.Objective;
        if (objective == lastLegacyObjective) return;

        lastLegacyObjective = objective;
        RecordNotebookNotice("Vardiya kaydı (WO-17)", objective);
        objectiveScroll = Vector2.zero;
    }

    public void ClosePanels() { InvestigationPuzzlePanel.Close(); openSpot = null; mapOpen = false; notebookOpen = false; if (FactoryAdventureSystem.Instance != null) FactoryAdventureSystem.Instance.ClosePanels(); }
    public string InteractionText(InvestigationSpot spot)
    {
        string text = spot.description;
        if (!string.IsNullOrEmpty(spot.requiredEvidence) && HasEvidence(spot.requiredEvidence)) text += "\n\n" + spot.followup;
        return text;
    }
    public void ShowToast(string text, float duration = 3.5f)
    {
        toast = text;
        toastUntil = Time.unscaledTime + duration;
        if (UsesChapterOneNotebook) RecordNotebookNotice("Saha bildirimi", text);
    }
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
        notebookTitleStyle = new GUIStyle(GUI.skin.label) { font = IndustrialUiArt.Heading, fontSize = 14, fontStyle = FontStyle.Normal, alignment = TextAnchor.MiddleLeft };
        notebookTitleStyle.normal.textColor = new Color32(245, 239, 230, 255);
        notebookKeyStyle = new GUIStyle(GUI.skin.label) { font = IndustrialUiArt.Heading, fontSize = 10, alignment = TextAnchor.MiddleLeft };
        notebookKeyStyle.normal.textColor = new Color32(206, 178, 141, 255);
        notebookTabStyle = new GUIStyle(GUI.skin.label) { font = IndustrialUiArt.Heading, fontSize = 11, fontStyle = FontStyle.Normal, alignment = TextAnchor.MiddleCenter };
        notebookTabStyle.normal.textColor = new Color32(30, 41, 59, 255);
        fieldFeedbackStyle = new GUIStyle(small) { fontSize = 14 };
        fieldFeedbackStyle.normal.textColor = InvestigationHudSkin.Text;
    }

    private Rect NotebookButtonRect()
    {
        float y = FactoryAdventureSystem.Instance != null ? Screen.height - 48f : 18f;
        return new Rect(Screen.width - 155f, y, 135f, 38f);
    }

    private void ToggleNotebook()
    {
        notebookOpen = !notebookOpen;
        mapOpen = false;
        openSpot = null;
        if (!notebookOpen) return;

        player.Stop();
        unreadNotebookNotices = 0;
        notebookNoticePending = false;
        PlayNotebookPaper();
    }

    private void PlayNotebookPaper()
    {
        if (notebookAudio == null)
        {
            AudioClip paper = Resources.Load<AudioClip>("Audio/NotebookPaper");
            if (paper == null) return;
            notebookAudio = gameObject.AddComponent<AudioSource>();
            notebookAudio.playOnAwake = false;
            notebookAudio.spatialBlend = 0f;
            notebookAudio.volume = .42f;
            notebookAudio.clip = paper;
        }

        // Several pieces of evidence can arrive in the same interaction.
        if (!notebookAudio.isPlaying)
            notebookAudio.Play();
    }

    private void DrawNotebookButton()
    {
        Rect rect = NotebookButtonRect();
        Rect hit = rect;
        if (unreadNotebookNotices > 0) hit.yMin -= 16f;
        bool hover = hit.Contains(Event.current.mousePosition);
        if (GUI.Button(hit, GUIContent.none, GUIStyle.none))
            ToggleNotebook();

        InvestigationHudSkin.Slot(rect, notebookOpen, hover);
        float elapsed = Mathf.Max(0f, Time.unscaledTime - notebookNoticeStartedAt);
        float shake = unreadNotebookNotices > 0 && elapsed < .8f
            ? Mathf.Sin(elapsed * 45f) * 2.5f * (1f - elapsed / .8f) : 0f;
        IndustrialUiArt.DrawNotebookIcon(new Rect(rect.x + 4 + shake, rect.center.y - 16f, 32f, 32f));
        IndustrialUiArt.Label(new Rect(rect.x + 39, rect.y + 2, rect.width - 45, 20), "Defter", notebookTitleStyle);
        IndustrialUiArt.Label(new Rect(rect.x + 39, rect.y + 21, rect.width - 45, 13), "TAB / N", notebookKeyStyle);

        if (unreadNotebookNotices > 0)
        {
            float tabProgress = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / .32f));
            Rect tab = new Rect(rect.xMax - 57, rect.y + 3 - tabProgress * 17f, 51, 18);
            PaperRect(new Rect(tab.x + 1, tab.y + 2, tab.width, tab.height), new Color32(14, 18, 22, 155));
            PaperRect(tab, new Color32(217, 119, 6, 255));
            IndustrialUiArt.Draw(new Rect(tab.x + 2, tab.y + 2, tab.width - 4, tab.height - 3), IndustrialUiArt.Surface.Paper, new Color(1f, .83f, .54f));
            PaperRect(new Rect(tab.x + 5, tab.y - 2, 2, 8), new Color32(132, 45, 39, 255));
            string count = unreadNotebookNotices > 99 ? "99+" : unreadNotebookNotices.ToString();
            IndustrialUiArt.Label(tab, count + " YENİ", notebookTabStyle);
        }
    }

    private void OnGUI()
    {
        if ((ChapterMenu != null && ChapterMenu.BlocksGame) || (player != null && player.InteractionAnimating)) return;
        EnsureStyles();
        if (TeamPanelOpen) return;
        bool teamUI = FactoryAdventureSystem.Instance != null;
        float controlsY = teamUI ? Screen.height - 48 : 18;
        if (teamUI)
        {
            if (!UsesChapterOneNotebook) IndustrialUiArt.Label(new Rect(18, Screen.height - 40, Screen.width - 350, 32), FloorName(currentFloor) + " / " + currentRoom, small);
        }
        else
        {
            GUI.DrawTexture(new Rect(0, 0, Screen.width, 76), panelTexture);
            IndustrialUiArt.Label(new Rect(20, 8, Screen.width * 0.62f, 34), "FABRİKA  /  " + currentRoom, heading);
            IndustrialUiArt.Label(new Rect(28, 43, 600, 25), FloorName(currentFloor) + "   •   Sol tık: yürü / incele   •   Sağ tık: dur   •   Tekerlek: yakınlaştır", small);
        }
        if (UsesChapterOneNotebook)
        {
            if (!PanelOpen) { DrawBlueprintHud(); DrawObjectiveHud(); }
        }
        else if (GUI.Button(new Rect(Screen.width - 290, controlsY, 125, 38), "Harita  [M]", button)) { mapOpen = !mapOpen; notebookOpen = false; openSpot = null; mapFloor = currentFloor; if (mapOpen) player.Stop(); }
        DrawNotebookButton();
        if (mapOpen) DrawMap();
        else if (notebookOpen) DrawNotebook();
        else if (openSpot != null) DrawInteraction();
        else if (player.Hovered != null && InvestigationInput.HasPointer)
        {
            Vector2 point = InvestigationInput.PointerPosition;
            string held = FactoryAdventureSystem.Instance != null ? FactoryAdventureSystem.Instance.SelectedItem : null;
            string text = string.IsNullOrEmpty(held) ? player.Hovered.title : held + "  →  " + player.Hovered.title;
            float width = Mathf.Clamp(fieldFeedbackStyle.CalcSize(new GUIContent(text)).x + 12, 132, Mathf.Min(330, Screen.width - 24));
            Rect hint = new Rect(Mathf.Clamp(point.x + 18, 8, Screen.width - width - 8),
                Mathf.Clamp(Screen.height - point.y + 16, 8, Screen.height - 42), width, 32);
            if (UsesChapterOneNotebook)
            {
                DrawWorldUseHint(player.Hovered, point, held);
            }
            else
            {
                GUI.DrawTexture(hint, panelTexture);
                IndustrialUiArt.Label(hint, text, small);
            }
        }
        if (!notebookOpen && Time.unscaledTime < toastUntil)
        {
            Rect rect = new Rect(24, Screen.height - (UsesChapterOneNotebook ? 151f : 65f), Mathf.Min(UsesChapterOneNotebook ? 520f : 740f, Screen.width - 48), 42);
            if (UsesChapterOneNotebook)
            {
                InvestigationHudSkin.Panel(rect);
                PaperRect(new Rect(rect.x + 5, rect.y + 9, 2, rect.height - 18), InvestigationHudSkin.Accent);
                IndustrialUiArt.Label(rect, toast, fieldFeedbackStyle);
            }
            else
            {
                GUI.DrawTexture(rect, panelTexture);
                IndustrialUiArt.Label(rect, toast, small);
            }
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
        IndustrialUiArt.Label(new Rect(rect.x + 18, rect.y + 14, rect.width - 36, 46), openSpot.title, heading);
        IndustrialUiArt.Label(new Rect(rect.x + 18, rect.y + 65, rect.width - 36, rect.height - 135), InteractionText(openSpot), body);
        if (GUI.Button(new Rect(rect.xMax - 155, rect.yMax - 55, 130, 36), "Devam et", button)) openSpot = null;
    }

    private static void PaperRect(Rect rect, Color color)
    {
        Color previous = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = previous;
    }

    private void DrawNotebook()
    {
        if (ink == null)
        {
            ink = new GUIStyle(GUI.skin.label) { font = IndustrialUiArt.Handwritten, fontSize = 20, wordWrap = true, padding = new RectOffset(4, 4, 3, 3) };
            ink.normal.textColor = new Color32(30, 41, 59, 255);
            inkHeading = new GUIStyle(ink) { font = IndustrialUiArt.Heading, fontSize = 19, fontStyle = FontStyle.Normal };
            inkHeading.normal.textColor = new Color32(130, 61, 12, 255);
            taskInk = new GUIStyle(ink) { font = IndustrialUiArt.Heading, fontSize = 15, fontStyle = FontStyle.Normal };
            finishedInk = new GUIStyle(ink);
            finishedInk.normal.textColor = new Color32(99, 105, 100, 255);
            notebookSectionStyle = new GUIStyle(ink) { font = IndustrialUiArt.Heading, fontSize = 13, fontStyle = FontStyle.Normal, alignment = TextAnchor.MiddleCenter };
        }

        float width = Mathf.Min(1080f, Screen.width - 40f);
        float height = Mathf.Min(670f, Screen.height - 104f);
        Rect cover = new Rect((Screen.width - width) / 2, (Screen.height - height) / 2, width, height);
        PaperRect(new Rect(cover.x + 5, cover.y + 8, cover.width, cover.height), new Color32(16, 19, 20, 145));

        float top = UsesChapterOneNotebook ? 36f : 4f;
        Rect book = new Rect(cover.x, cover.y + top, cover.width, cover.height - top);
        IndustrialUiArt.Draw(book, IndustrialUiArt.Surface.Notebook);
        if (UsesChapterOneNotebook)
        {
            bool deductionAvailable = HasEvidence("clue-1") && HasEvidence("clue-2") && HasEvidence("clue-3");
            float tabWidth = Mathf.Min(218f, (cover.width - 82f) / (deductionAvailable ? 4f : 3f));
            DrawNotebookSectionTab(new Rect(cover.x + 33, cover.y + 5, tabWidth, 34), NotebookSection.Tasks, "GÖREVLER & BİLDİRİMLER");
            DrawNotebookSectionTab(new Rect(cover.x + 37 + tabWidth, cover.y + 5, tabWidth, 34), NotebookSection.Evidence, "KANITLAR");
            DrawNotebookSectionTab(new Rect(cover.x + 41 + tabWidth * 2f, cover.y + 5, tabWidth, 34), NotebookSection.People, "KİŞİ DOSYALARI");
            if (deductionAvailable) DrawNotebookSectionTab(new Rect(cover.x + 45 + tabWidth * 3f, cover.y + 5, tabWidth, 34), NotebookSection.Deduction, "ÇIKARIM PANOSU");
        }

        // The physical binding is part of the artwork. Keep all read/write content inside its pages.
        float sideMargin = Mathf.Clamp(book.width * .039f, 18f, 42f);
        float verticalMargin = Mathf.Clamp(book.height * .045f, 12f, 27f);
        Rect paper = new Rect(book.x + sideMargin, book.y + verticalMargin,
            book.width - sideMargin * 2f, book.height - verticalMargin * 2f);
        float binding = book.center.x;
        if (UsesChapterOneNotebook && notebookSection == NotebookSection.Tasks)
            DrawTaskAndNoticePages(paper, binding);
        else if (UsesChapterOneNotebook && notebookSection == NotebookSection.Deduction)
            DrawDeductionPages(paper, binding);
        else if (UsesChapterOneNotebook && notebookSection == NotebookSection.People)
            DrawPeoplePages(paper, binding);
        else
            DrawEvidencePages(paper, binding);

        if (IndustrialUiArt.PaperButton(new Rect(paper.xMax - 112, paper.yMax - 40, 112, 31), "KAPAT [ESC]", notebookSectionStyle))
            notebookOpen = false;
    }

    private void DrawNotebookSectionTab(Rect rect, NotebookSection section, string title)
    {
        bool selected = notebookSection == section;
        if (IndustrialUiArt.PaperButton(rect, title, notebookSectionStyle, selected) && !selected)
        {
            notebookSection = section;
            PlayNotebookPaper();
        }
    }

    private void DrawEvidencePages(Rect paper, float binding)
    {
        float left = paper.x + 10, right = binding + 34;
        float leftWidth = binding - left - 34, rightWidth = paper.xMax - right - 14;
        IndustrialUiArt.Label(new Rect(left, paper.y + 12, leftWidth, 38), "KANIT DİZİNİ", inkHeading);
        Rect list = new Rect(left, paper.y + 58, leftWidth, paper.height - 76);
        float rowWidth = Mathf.Max(1, list.width - 19);
        float listHeight = 0;
        for (int i = 0; i < notebook.Count; i++)
            listHeight += ink.CalcHeight(new GUIContent(notebook[i].Key), rowWidth - 12) + 14;
        notebookScroll = GUI.BeginScrollView(list, notebookScroll, new Rect(0, 0, rowWidth, Mathf.Max(list.height, listHeight)));
        float rowY = 0;
        for (int i = notebook.Count - 1; i >= 0; i--)
        {
            GUIContent title = new GUIContent(notebook[i].Key);
            float height = ink.CalcHeight(title, rowWidth - 12) + 14;
            Rect row = new Rect(0, rowY, rowWidth, height);
            if (i == selectedEntry)
                PaperRect(row, new Color32(217, 119, 6, 65));
            if (GUI.Button(row, GUIContent.none, GUIStyle.none))
            {
                selectedEntry = i;
                entryScroll = Vector2.zero;
            }
            IndustrialUiArt.Label(new Rect(6, rowY + 4, rowWidth - 12, height - 4), title, ink);
            rowY += height;
        }
        GUI.EndScrollView();

        Rect detail = new Rect(right, paper.y + 16, rightWidth, paper.height - 74);
        float textWidth = Mathf.Max(1, rightWidth - 19);
        string entryTitle = notebook.Count == 0 ? "İlk saha notu" : notebook[selectedEntry].Key;
        string note = notebook.Count == 0 ? "Bir belgeyi inceleyince kaydı burada açılır." : notebook[selectedEntry].Value;
        float titleHeight = inkHeading.CalcHeight(new GUIContent(entryTitle), textWidth);
        float noteHeight = ink.CalcHeight(new GUIContent(note), textWidth);
        entryScroll = GUI.BeginScrollView(detail, entryScroll, new Rect(0, 0, textWidth, Mathf.Max(detail.height, titleHeight + 14 + noteHeight)));
        IndustrialUiArt.Label(new Rect(0, 0, textWidth, titleHeight), entryTitle, inkHeading);
        IndustrialUiArt.Label(new Rect(0, titleHeight + 14, textWidth, noteHeight), note, ink);
        GUI.EndScrollView();
    }

    private float ObjectiveRowHeight(InvestigationChapterOneObjectives.Task task, float width)
    {
        return taskInk.CalcHeight(new GUIContent(task.Title), width - 24) +
            ink.CalcHeight(new GUIContent(ObjectiveAction(task)), width - 24) + 12;
    }

    private void DrawTaskAndNoticePages(Rect paper, float binding)
    {
        float left = paper.x + 10;
        float right = binding + 34;
        float leftWidth = binding - left - 34;
        float rightWidth = paper.xMax - right - 14;
        IndustrialUiArt.Label(new Rect(left, paper.y + 12, leftWidth, 38), "GÜNCEL HEDEFLER", inkHeading);
        IndustrialUiArt.Label(new Rect(right, paper.y + 12, rightWidth, 38), "BİLDİRİMLER", inkHeading);

        Rect tasksView = new Rect(left, paper.y + 58, leftWidth, paper.height - 76);
        float taskWidth = Mathf.Max(28, tasksView.width - 19);
        string noActive = "Şu anki yeni soruşturma adımları tamamlandı. Kanıtları gözden geçir.";
        float taskHeight = 0;
        foreach (var task in activeObjectives) taskHeight += ObjectiveRowHeight(task, taskWidth);
        if (activeObjectives.Count == 0) taskHeight += ink.CalcHeight(new GUIContent(noActive), taskWidth) + 12;

        float legacyHeight = lastLegacyObjective == null ? 0 :
            taskInk.CalcHeight(new GUIContent("Vardiya iş emri / WO-17"), taskWidth) +
            ink.CalcHeight(new GUIContent(lastLegacyObjective), taskWidth) + 18;
        taskHeight += legacyHeight + 38;
        foreach (var task in finishedObjectives)
            taskHeight += finishedInk.CalcHeight(new GUIContent(task.Title), taskWidth - 24) + 10;
        if (finishedObjectives.Count == 0) taskHeight += 38;

        objectiveScroll = GUI.BeginScrollView(tasksView, objectiveScroll,
            new Rect(0, 0, taskWidth, Mathf.Max(tasksView.height, taskHeight)));
        float y = 0;
        foreach (var task in activeObjectives)
        {
            float height = ObjectiveRowHeight(task, taskWidth);
            float titleHeight = taskInk.CalcHeight(new GUIContent(task.Title), taskWidth - 24);
            PaperRect(new Rect(3, y + 7, 9, 9), new Color32(217, 119, 6, 255));
            IndustrialUiArt.Label(new Rect(20, y, taskWidth - 24, titleHeight), task.Title, taskInk);
            IndustrialUiArt.Label(new Rect(20, y + titleHeight, taskWidth - 24, height - titleHeight - 10), ObjectiveAction(task), ink);
            PaperRect(new Rect(20, y + height - 5, taskWidth - 24, 1), new Color32(15, 61, 62, 45));
            y += height;
        }

        if (activeObjectives.Count == 0)
        {
            float height = ink.CalcHeight(new GUIContent(noActive), taskWidth);
            IndustrialUiArt.Label(new Rect(0, y, taskWidth, height), noActive, ink);
            y += height + 12;
        }

        if (legacyHeight > 0)
        {
            string legacyTitle = "Vardiya iş emri / WO-17";
            float titleHeight = taskInk.CalcHeight(new GUIContent(legacyTitle), taskWidth);
            PaperRect(new Rect(0, y, taskWidth, legacyHeight - 5), new Color32(180, 83, 9, 22));
            IndustrialUiArt.Label(new Rect(0, y, taskWidth, titleHeight), legacyTitle, taskInk);
            IndustrialUiArt.Label(new Rect(0, y + titleHeight, taskWidth, legacyHeight - titleHeight - 5), lastLegacyObjective, ink);
            y += legacyHeight;
        }

        IndustrialUiArt.Label(new Rect(0, y + 8, taskWidth, 30), "TAMAMLANANLAR", taskInk);
        y += 38;
        foreach (var task in finishedObjectives)
        {
            float height = finishedInk.CalcHeight(new GUIContent(task.Title), taskWidth - 24);
            IndustrialUiArt.Label(new Rect(0, y, 22, height), "✓", finishedInk);
            IndustrialUiArt.Label(new Rect(20, y, taskWidth - 20, height), task.Title, finishedInk);
            float lineWidth = Mathf.Min(taskWidth - 27, finishedInk.CalcSize(new GUIContent(task.Title)).x);
            PaperRect(new Rect(23, y + height * .52f, Mathf.Max(1, lineWidth), 1.5f), new Color32(99, 105, 100, 200));
            y += height + 10;
        }
        if (finishedObjectives.Count == 0)
            IndustrialUiArt.Label(new Rect(0, y, taskWidth, 38), "Henüz tamamlanan görev yok.", finishedInk);
        GUI.EndScrollView();

        Rect historyView = new Rect(right, paper.y + 58, rightWidth, paper.height - 114);
        float historyWidth = Mathf.Max(28, historyView.width - 19);
        float historyHeight = 0;
        foreach (var notice in notebookNotices)
            historyHeight += taskInk.CalcHeight(new GUIContent(notice.Key), historyWidth - 16) +
                ink.CalcHeight(new GUIContent(notice.Value), historyWidth - 16) + 16;

        noticeScroll = GUI.BeginScrollView(historyView, noticeScroll,
            new Rect(0, 0, historyWidth, Mathf.Max(historyView.height, historyHeight)));
        y = 0;
        for (int i = notebookNotices.Count - 1; i >= 0; i--)
        {
            var notice = notebookNotices[i];
            float titleHeight = taskInk.CalcHeight(new GUIContent(notice.Key), historyWidth - 16);
            float textHeight = ink.CalcHeight(new GUIContent(notice.Value), historyWidth - 16);
            PaperRect(new Rect(0, y + 4, 3, titleHeight + textHeight - 4), new Color32(180, 83, 9, 190));
            IndustrialUiArt.Label(new Rect(10, y, historyWidth - 16, titleHeight), notice.Key, taskInk);
            IndustrialUiArt.Label(new Rect(10, y + titleHeight, historyWidth - 16, textHeight), notice.Value, ink);
            y += titleHeight + textHeight + 16;
            PaperRect(new Rect(10, y - 7, historyWidth - 16, 1), new Color32(15, 61, 62, 45));
        }
        if (notebookNotices.Count == 0)
            IndustrialUiArt.Label(new Rect(0, 0, historyWidth, 60), "Yeni kayıtlar burada birikecek.", ink);
        GUI.EndScrollView();
    }

    private void DrawPersonPortrait(InvestigationNotebookPerson person, Rect rect)
    {
        PaperRect(rect, new Color32(125, 114, 100, 255));
        Rect inset = new Rect(rect.x + 2, rect.y + 2, rect.width - 4, rect.height - 4);
        IndustrialUiArt.Draw(inset, IndustrialUiArt.Surface.Paper, new Color(.97f, .96f, .93f));
        Texture portrait = NotebookPortrait(person);
        if (portrait != null)
            GUI.DrawTexture(new Rect(inset.x + 3, inset.y + 3, inset.width - 6, inset.height - 6),
                portrait, ScaleMode.ScaleToFit, true);
    }

    private float PersonEntryHeight(string title, string text, float width)
    {
        return taskInk.CalcHeight(new GUIContent(title), width - 16) +
            ink.CalcHeight(new GUIContent(text), width - 16) + 15;
    }

    private float DrawPersonEntry(string title, string text, float y, float width)
    {
        float titleHeight = taskInk.CalcHeight(new GUIContent(title), width - 16);
        float textHeight = ink.CalcHeight(new GUIContent(text), width - 16);
        PaperRect(new Rect(2, y + 4, 3, titleHeight + textHeight), new Color32(180, 83, 9, 190));
        IndustrialUiArt.Label(new Rect(10, y, width - 16, titleHeight), title, taskInk);
        IndustrialUiArt.Label(new Rect(10, y + titleHeight, width - 16, textHeight), text, ink);
        return y + titleHeight + textHeight + 15;
    }

    private void DrawPeoplePages(Rect paper, float binding)
    {
        float left = paper.x + 10;
        float right = binding + 34;
        float leftWidth = binding - left - 34;
        float rightWidth = paper.xMax - right - 14;
        IndustrialUiArt.Label(new Rect(left, paper.y + 12, leftWidth, 38), "PERSONEL DİZİNİ", inkHeading);
        IndustrialUiArt.Label(new Rect(right, paper.y + 12, rightWidth, 38), "KİŞİ DOSYASI", inkHeading);

        if (notebookPeople.Count == 0)
        {
            IndustrialUiArt.Label(new Rect(left, paper.y + 58, leftWidth, 80), "Personel kaydı bulunamadı.", ink);
            return;
        }

        Rect list = new Rect(left, paper.y + 58, leftWidth, paper.height - 76);
        float rowWidth = Mathf.Max(28, list.width - 19);
        const float rowHeight = 120f;
        peopleScroll = GUI.BeginScrollView(list, peopleScroll, new Rect(0, 0, rowWidth,
            Mathf.Max(list.height, notebookPeople.Count * rowHeight)));
        for (int i = 0; i < notebookPeople.Count; i++)
        {
            var person = notebookPeople[i];
            Rect row = new Rect(0, i * rowHeight, rowWidth, rowHeight - 8);
            if (selectedPerson == i)
                PaperRect(row, new Color32(217, 119, 6, 60));
            else
                PaperRect(row, new Color32(180, 83, 9, 12));

            if (GUI.Button(row, GUIContent.none, GUIStyle.none))
            {
                if (selectedPerson != i) PlayNotebookPaper();
                selectedPerson = i;
                personDetailScroll = Vector2.zero;
            }

            float portraitWidth = Mathf.Min(62f, rowWidth * .28f);
            DrawPersonPortrait(person, new Rect(row.x + 4, row.y + 5, portraitWidth, row.height - 10));
            float x = row.x + portraitWidth + 12, width = Mathf.Max(12, row.xMax - x - 4);
            IndustrialUiArt.Label(new Rect(x, row.y + 5, width, 33), person.Definition.displayName, taskInk);
            IndustrialUiArt.Label(new Rect(x, row.y + 37, width, 46), person.Definition.storyRole, ink);
            IndustrialUiArt.Label(new Rect(x, row.yMax - 24, width, 24), person.Met ? "Görüşüldü" : "Henüz görüşülmedi",
                person.Met ? taskInk : finishedInk);
        }
        GUI.EndScrollView();

        var selected = notebookPeople[selectedPerson];
        Rect detail = new Rect(right, paper.y + 58, rightWidth, paper.height - 114);
        float detailWidth = Mathf.Max(28, detail.width - 19);
        float photoWidth = Mathf.Min(104, detailWidth * .32f);
        float profileWidth = Mathf.Max(12, detailWidth - photoWidth - 14);
        string status = selected.Met ? "Görüşme kaydı mevcut" : "Henüz görüşülmedi";
        float nameHeight = inkHeading.CalcHeight(new GUIContent(selected.Definition.displayName), profileWidth);
        float roleHeight = ink.CalcHeight(new GUIContent(selected.Definition.storyRole), profileWidth);
        float areaHeight = ink.CalcHeight(new GUIContent(selected.WorkArea), profileWidth);
        float statusHeight = taskInk.CalcHeight(new GUIContent(status), profileWidth);
        float profileHeight = Mathf.Max(145, nameHeight + roleHeight + areaHeight + statusHeight + 20);

        const string noEvidence = "Bu kişiyle bağlantılı bir kanıt henüz kaydedilmedi.";
        const string noConversation = "Konuştuğunda tanıklıkların bu dosyada birikecek.";
        int evidenceCount = 0;
        float contentHeight = profileHeight + 64;
        foreach (string id in selected.EvidenceIds)
        {
            if (!TryGetNotebookEvidence(id, out var entry)) continue;
            evidenceCount++;
            string title = id == "clue-1" ? "ÇELİŞKİ / " + entry.Key : entry.Key;
            contentHeight += PersonEntryHeight(title, entry.Value, detailWidth);
        }
        if (evidenceCount == 0)
            contentHeight += ink.CalcHeight(new GUIContent(noEvidence), detailWidth) + 12;
        foreach (var entry in selected.Conversations)
            contentHeight += PersonEntryHeight(entry.Key, entry.Value, detailWidth);
        if (!selected.Met)
            contentHeight += ink.CalcHeight(new GUIContent(noConversation), detailWidth) + 12;

        personDetailScroll = GUI.BeginScrollView(detail, personDetailScroll,
            new Rect(0, 0, detailWidth, Mathf.Max(detail.height, contentHeight)));
        DrawPersonPortrait(selected, new Rect(2, 4, photoWidth, 132));
        float profileX = photoWidth + 12, y = 2;
        IndustrialUiArt.Label(new Rect(profileX, y, profileWidth, nameHeight), selected.Definition.displayName, inkHeading);
        y += nameHeight;
        IndustrialUiArt.Label(new Rect(profileX, y, profileWidth, roleHeight), selected.Definition.storyRole, ink);
        y += roleHeight;
        IndustrialUiArt.Label(new Rect(profileX, y, profileWidth, areaHeight), selected.WorkArea, ink);
        y += areaHeight;
        IndustrialUiArt.Label(new Rect(profileX, y, profileWidth, statusHeight), status, selected.Met ? taskInk : finishedInk);

        y = profileHeight;
        IndustrialUiArt.Label(new Rect(0, y, detailWidth, 32), "KANIT BAĞLANTILARI", taskInk);
        y += 32;
        foreach (string id in selected.EvidenceIds)
        {
            if (!TryGetNotebookEvidence(id, out var entry)) continue;
            string title = id == "clue-1" ? "ÇELİŞKİ / " + entry.Key : entry.Key;
            y = DrawPersonEntry(title, entry.Value, y, detailWidth);
        }
        if (evidenceCount == 0)
        {
            float height = ink.CalcHeight(new GUIContent(noEvidence), detailWidth);
            IndustrialUiArt.Label(new Rect(0, y, detailWidth, height), noEvidence, finishedInk);
            y += height + 12;
        }

        IndustrialUiArt.Label(new Rect(0, y, detailWidth, 32), "GÖRÜŞME NOTLARI", taskInk);
        y += 32;
        for (int i = selected.Conversations.Count - 1; i >= 0; i--)
        {
            var conversation = selected.Conversations[i];
            y = DrawPersonEntry(conversation.Key, conversation.Value, y, detailWidth);
        }
        if (!selected.Met)
            IndustrialUiArt.Label(new Rect(0, y, detailWidth, ink.CalcHeight(new GUIContent(noConversation), detailWidth)),
                noConversation, finishedInk);
        GUI.EndScrollView();
    }

    private void DrawMap()
    {
        if (UsesChapterOneNotebook) { DrawBlueprintMap(); return; }
        Rect rect = Panel(1050, 650);
        IndustrialUiArt.Label(new Rect(rect.x + 18, rect.y + 10, 500, 45), "FABRİKA  /  KAT PLANI", heading);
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
            IndustrialUiArt.Label(box, room.displayName, label);
        }
        GUI.color = old;
        if (rework) { /* Stair is named in its authored map region. */ }
        else if (openHallLayout)
            IndustrialUiArt.Label(ToMap(new Rect(17, -15, 6, 7)), "KAT 2\nKİLİTLİ", label);
        else
        {
            IndustrialUiArt.Label(ToMap(new Rect(-43, -14, 10, 28)), "A\nMERDİVEN", label);
            IndustrialUiArt.Label(ToMap(new Rect(33, -14, 10, 28)), "B\nMERDİVEN", label);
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
        IndustrialUiArt.Label(new Rect(rect.x + 24, rect.yMax - 78, rect.width - 210, 56), mapHint + "\nİncelediğin kayıtları defterden tekrar okuyabilirsin.", small);
        if (GUI.Button(new Rect(rect.xMax - 150, rect.yMax - 53, 125, 34), "Kapat", button)) mapOpen = false;
    }
}
