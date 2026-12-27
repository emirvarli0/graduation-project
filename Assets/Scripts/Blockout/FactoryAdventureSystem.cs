using System.Collections.Generic;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;

/// <summary>Inventory, report quest, and three-gear mechanism for the connected factory rooms.</summary>
public sealed partial class FactoryAdventureSystem : MonoBehaviour
{
    public bool investigationOnly;
    public static FactoryAdventureSystem Instance { get; private set; }
    public static bool PanelOpen => Instance != null &&
        (Instance.dialogueOpen || Instance.pinOpen || Instance.puzzleOpen || Instance.containerOpen);
    public static bool PointerOverInventory
    {
        get
        {
            if (Instance != null && Instance.UsesToolbox) return Instance.PointerOverToolbox();
            int slots = InventorySlotCount();
            if (Instance == null || slots == 0 || Instance.dialogueOpen ||
                Instance.pinOpen || Instance.puzzleOpen || Instance.containerOpen)
                return false;
#if ENABLE_LEGACY_INPUT_MANAGER
            Vector2 mouse = Input.mousePosition;
#else
            if (Mouse.current == null) return false;
            Vector2 mouse = Mouse.current.position.ReadValue();
#endif
            Rect inventoryRect = InventoryRect(slots);
            inventoryRect.width = Mathf.Min(inventoryRect.width, Screen.width - 32f);
            return inventoryRect.Contains(new Vector2(mouse.x, Screen.height - mouse.y));
        }
    }

    [SerializeField] private Transform deskDrawer;
    [SerializeField] private GameObject chestKeyVisual;
    [SerializeField] private GameObject reportVisual;
    [SerializeField] private Transform chestLid;
    [SerializeField] private GameObject[] pickupGearVisuals = new GameObject[3];
    [SerializeField] private Transform[] installedGears = new Transform[3];
    [SerializeField] private Transform gateHinge;
    [SerializeField] private Collider gateCollider;
    [SerializeField] private NavMeshLink gateLink;
    [SerializeField] private Transform cabinetDoor;

    private const string CabinetCode = "4826";
    private readonly List<string> inventory = new List<string>();
    private string selectedItem;
    private bool dialogueOpen;
    private bool pinOpen;
    private bool puzzleOpen;
    private bool containerOpen;
    private bool reportRequested;
    private bool reportDelivered;
    private bool codeKnown;
    private bool chestKeyTaken;
    private bool drawerOpen;
    private bool chestOpen;
    private bool cabinetOpen;
    private bool gateOpen;
    private readonly bool[] gearsInstalled = new bool[3];
    private string pinInput = string.Empty;
    private string pinMessage = string.Empty;
    private string puzzleMessage;
    private int draggedGearIndex = -1;
    private Vector2 dragPosition;
    private float gateProgress;
    private float cabinetOpenProgress;
    private GUIStyle bodyStyle;
    private GUIStyle titleStyle;
    private GUIStyle buttonStyle;
    private Texture2D panelTexture;
    private Texture2D buttonTexture;
    private Texture2D gearTexture;
    private Texture2D keyTexture;
    private Texture2D playerPortrait;     // Resources/Portraits/PlayerPortrait (transparent PNG)
    private Texture2D technicianPortrait; // Resources/Portraits/TechnicianPortrait (placeholder until real art)
    private Quaternion gateClosedRotation;
    private Quaternion cabinetClosedRotation;
    private Vector3 chestClosedEuler;
    private Vector3 drawerClosedPosition;
    private enum ContainerType { None, Drawer, Chest, Cabinet }
    private ContainerType openContainer;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        if (gateHinge != null) gateClosedRotation = gateHinge.localRotation;
        if (cabinetDoor != null) cabinetClosedRotation = cabinetDoor.localRotation;
        if (chestLid != null) chestClosedEuler = chestLid.localEulerAngles;
        if (deskDrawer != null) drawerClosedPosition = deskDrawer.localPosition;
        for (int i = 0; i < installedGears.Length; i++)
            if (installedGears[i] != null) installedGears[i].gameObject.SetActive(false);
        if (chestKeyVisual != null) chestKeyVisual.SetActive(false);
        for (int i = 0; i < pickupGearVisuals.Length && i < 2; i++)
            if (pickupGearVisuals[i] != null) pickupGearVisuals[i].SetActive(false);
        if (gateCollider != null) gateCollider.enabled = true;
        if (gateLink != null) gateLink.activated = false;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
        if (panelTexture != null) Destroy(panelTexture);
        if (buttonTexture != null) Destroy(buttonTexture);
        if (gearTexture != null) Destroy(gearTexture);
        if (keyTexture != null) Destroy(keyTexture);
        DestroyToolboxIcons();
    }

    public bool Interact(string action)
    {
        if (string.IsNullOrEmpty(action)) return false;
        switch (action)
        {
            case "technician": InteractTechnician(); return true;
            case "officeDrawer": OpenDrawer(); return true;
            case "chestKey": Collect("Chest key", chestKeyVisual); return true;
            case "maintenanceReport": CollectReport(); return true;
            case "codeCabinet": OpenCabinet(); return true;
            case "gear1": CollectGear(0); return true;
            case "gear2": CollectGear(1); return true;
            case "gear3": CollectGear(2); return true;
            case "gearChest": OpenChest(); return true;
            case "gearSlot1":
            case "gearSlot2":
            case "gearSlot3": OpenGearPuzzle(); return true;
            case "gearGate":
                SetFeedback(gateOpen ? "Mekanizma kapıyı açtı." : "Kapı mekanizma çalışmadan açılmıyor.");
                return true;
            default: return false;
        }
    }

    private void InteractTechnician()
    {
        pinOpen = false;
        if (selectedItem == "Maintenance report" && reportRequested && !reportDelivered)
        {
            DeliverReport();
            return;
        }
        if (reportDelivered)
        {
            ShowDialogue(DialoguePage.Code, new DialogueLine(false, CodeReminderText));
            return;
        }
        if (!reportRequested)
            ShowDialogue(DialoguePage.Intro, new DialogueLine(false, IntroText));
        else if (inventory.Contains("Maintenance report"))
            ShowDialogue(DialoguePage.ReportReady, new DialogueLine(false, ReportReadyText));
        else
            ShowDialogue(DialoguePage.Reminder, new DialogueLine(false, ReminderText));
    }

    private const string IntroText = "Ofisteki bakım raporunu bulup bana getirir misin? Raporda dolabın açma kodu da olmalı.";
    private const string ReminderText = "Bakım raporu ofiste, çalışma masasının yakınında. Bulunca bana geri getir.";
    private const string ReportReadyText = "Bakım raporunu bulmuşsun. Hattı tekrar devreye almam için bu çok işime yarayacak.";
    private const string ThanksText = "Teşekkür ederim. Şifreli dolabın kodu 4826. İçindeki parça mekanizmaya uyabilir.";
    private const string CodeReminderText = "Yardımın için tekrar teşekkürler. Dolabın kodu 4826.";

    private enum DialoguePage { Intro, Reminder, ReportReady, Thanks, Code, Farewell, Observation }
    private DialoguePage dialoguePage;
    private string observationSpeaker;
    private Texture2D observationPortrait;
    private System.Func<bool> observationChoice;
    private string observationChoiceText;

    /// <summary>Resolve the current witness's portrait through its persistent identity.</summary>
    public void ShowObservation(InvestigationSpot spot, string text)
    {
        ShowObservation(spot, text, false);
    }

    public void ShowObservation(InvestigationSpot spot, string text, bool legacyWorkOrder)
    {
        bool playerSpeaking = spot.kind != InvestigationSpot.SpotKind.Witness;
        var identity = spot.GetComponent<InvestigationNpcIdentity>();
        Texture2D portrait = !playerSpeaking && identity != null && identity.definition != null
            ? identity.definition.dialoguePortrait
            : null;
        if (investigationOnly && !playerSpeaking && identity != null && FactoryInvestigationLevel.Instance != null)
            FactoryInvestigationLevel.Instance.RecordNpcConversation(identity, text, legacyWorkOrder);

        ShowObservation(spot.title, text, playerSpeaking, portrait);
    }

    /// <summary>Additional map witnesses share the team's existing portrait dialogue UI.</summary>
    public void ShowObservation(string speaker, string text, bool playerSpeaking, Texture2D portrait = null)
    {
        ClosePanels();
        string[] paragraphs = text.Split(new[] { "\n\n" }, System.StringSplitOptions.RemoveEmptyEntries);
        var lines = new DialogueLine[paragraphs.Length];
        for (int i = 0; i < paragraphs.Length; i++) lines[i] = new DialogueLine(playerSpeaking, paragraphs[i]);
        ShowDialogue(DialoguePage.Observation, lines);
        observationSpeaker = speaker;
        observationPortrait = portrait;
    }

    public void ShowObservationChoice(InvestigationSpot spot, string text, string choice, System.Func<bool> choose)
    {
        ShowObservation(spot, text);
        observationChoiceText = choice;
        observationChoice = choose;
    }
    public void ClosePanels()
    {
        dialogueOpen = false; pinOpen = false; puzzleOpen = false; containerOpen = false;
        observationChoice = null;
        draggedGearIndex = -1;
    }

    public void AcceptReportQuest()
    {
        if (!dialogueOpen || dialoguePage != DialoguePage.Intro) return;
        reportRequested = true;
        PushNotice(NoticeKind.NewQuest, "YENİ GÖREV", "Ofisteki bakım raporunu bul ve teknisyene getir.", 4.5f);
        if (reportVisual != null) reportVisual.SetActive(true);
        ShowDialogue(DialoguePage.Reminder,
            new DialogueLine(true, "Bakım raporunu bulup getireceğim."),
            new DialogueLine(false, ReminderText));
    }

    public bool SubmitCabinetCode(string code)
    {
        if (!codeKnown) { SetFeedback("Önce teknisyenden kodu öğren."); return false; }
        if (code != CabinetCode) { pinInput = string.Empty; pinMessage = "Kod yanlış."; return false; }
        cabinetOpen = true; cabinetOpenProgress = 0f; pinOpen = false; pinMessage = string.Empty;
        SetFeedback("Dolap açıldı. İçini görmek için dolaba tekrar tıkla.");
        return true;
    }

    // A conversation is a list of lines; each line is spoken either by the player (portrait on
    // the left) or by the NPC (portrait on the right). Only the current speaker is shown.
    private struct DialogueLine
    {
        public bool player;
        public string text;
        public DialogueLine(bool player, string text) { this.player = player; this.text = text; }
    }
    private readonly List<DialogueLine> dialogueLines = new List<DialogueLine>();
    private int dialogueLineIndex;
    private Vector2 dialogueTextScroll;
    private int lastScrolledLine = -1;

    private void ShowDialogue(DialoguePage page, params DialogueLine[] lines)
    {
        observationSpeaker = null; observationPortrait = null;
        observationChoice = null;
        dialoguePage = page;
        dialogueLines.Clear();
        dialogueLines.AddRange(lines);
        dialogueLineIndex = 0;
        dialogueTextScroll = Vector2.zero; lastScrolledLine = -1;
        dialogueOpen = true;
    }

    private void OpenDrawer()
    {
        if (drawerOpen)
        {
            OpenContainer(ContainerType.Drawer);
            return;
        }
        drawerOpen = true;
        if (deskDrawer != null) deskDrawer.localPosition = drawerClosedPosition + new Vector3(0f, 0f, -0.42f);
        SetFeedback("Çekmece açıldı. İçini görmek için tekrar tıkla.");
    }

    private void Collect(string item, GameObject visual)
    {
        if (visual != null && !visual.activeInHierarchy)
        {
            SetFeedback("Önce çekmeceyi aç.");
            return;
        }
        if (inventory.Contains(item))
        {
            SetFeedback("Bu eşya zaten envanterinde.");
            return;
        }
        AddItem(item);
        if (visual != null) visual.SetActive(false);
        SetFeedback(item + " envantere eklendi.");
    }

    private void OpenChest()
    {
        if (chestOpen)
        {
            OpenContainer(ContainerType.Chest);
            return;
        }
        if (selectedItem != "Chest key")
        {
            SetFeedback("Sandık kilitli. Envanterden anahtarı seçip sandığa tıkla.");
            return;
        }
        RemoveItem("Chest key");
        chestOpen = true;
        if (chestLid != null) chestLid.localEulerAngles = chestClosedEuler + new Vector3(-72f, 0f, 0f);
        SetFeedback("Sandık açıldı. İçini görmek için tekrar tıkla.");
    }

    private void OpenCabinet()
    {
        if (cabinetOpen)
        {
            OpenContainer(ContainerType.Cabinet);
            return;
        }

        dialogueOpen = false;
        pinInput = string.Empty;
        pinMessage = string.Empty;
        pinOpen = true;
        if (!codeKnown) SetFeedback("Dört haneli kodu teknisyenden öğrenmelisin.");
    }

    private void OpenContainer(ContainerType type)
    {
        if (type == ContainerType.Drawer && !drawerOpen) return;
        if (type == ContainerType.Chest && !chestOpen) return;
        if (type == ContainerType.Cabinet && !cabinetOpen) return;
        dialogueOpen = false;
        pinOpen = false;
        puzzleOpen = false;
        openContainer = type;
        containerOpen = true;
    }

    private void CollectReport()
    {
        if (!reportRequested)
        {
            SetFeedback("Önce teknisyenle konuş.");
            return;
        }
        if (reportDelivered || inventory.Contains("Maintenance report"))
        {
            SetFeedback("Bakım raporu sende ya da teslim edilmiş.");
            return;
        }
        AddItem("Maintenance report");
        if (reportVisual != null) reportVisual.SetActive(false);
        PushNotice(NoticeKind.Progress, "GÖREV GÜNCELLENDİ", "Bakım raporu bulundu. Teknisyene götür.", 3.5f);
    }

    private void CollectGear(int index)
    {
        if (index < 0 || index >= pickupGearVisuals.Length) return;
        if (index == 0 && !chestOpen)
        {
            SetFeedback("Çark sandıkta. Önce anahtarla aç.");
            return;
        }
        if (index == 1 && !cabinetOpen)
        {
            SetFeedback("Çark şifreli dolabın içinde.");
            return;
        }
        string name = GearItemName(index);
        if (inventory.Contains(name) || gearsInstalled[index])
        {
            SetFeedback("Bu çarkı zaten aldın.");
            return;
        }
        AddItem(name);
        if (pickupGearVisuals[index] != null) pickupGearVisuals[index].SetActive(false);
        SetFeedback(name + " envantere eklendi.");
    }

    private void AddItem(string item)
    {
        if (!inventory.Contains(item))
        {
            inventory.Add(item);
            if (UsesToolbox && inventory.Count == 1) toolboxOpen = true;
        }
        // In the investigation the player picks the item to use; picking it up must not arm it.
        if (!investigationOnly) selectedItem = item;
    }

    public void AddInvestigationDocument(string item) => AddItem(item);
    public bool HasInvestigationDocument(string item) => inventory.Contains(item);
    public void RemoveInvestigationItem(string item) => RemoveItem(item);
    public string SelectedItem => selectedItem;
    public void ClearSelection() => selectedItem = null;
    public void ToggleSelection(string item) => selectedItem = selectedItem == item || !inventory.Contains(item) ? null : item;

    private void RemoveItem(string item)
    {
        inventory.Remove(item);
        if (selectedItem == item) selectedItem = !investigationOnly && inventory.Count > 0 ? inventory[inventory.Count - 1] : null;
    }

    private void OpenGearPuzzle()
    {
        if (gateOpen)
        {
            SetFeedback("Mekanizma zaten çalışıyor.");
            return;
        }
        puzzleOpen = true;
        dialogueOpen = false;
        pinOpen = false;
        draggedGearIndex = -1;
        puzzleMessage = "Eksik çarkları doğru yuvalara sürükle.";
    }

    private void PlaceGearInPuzzle(int gearIndex, int slot)
    {
        if (slot < 0 || slot >= gearsInstalled.Length || gearIndex < 0 || gearIndex >= 3) return;
        if (gearsInstalled[slot])
        {
            puzzleMessage = "Bu yuvada zaten bir çark var.";
            return;
        }

        string item = GearItemName(gearIndex);
        if (!inventory.Contains(item)) return;
        if (gearIndex != slot)
        {
            puzzleMessage = "Bu çark yuvaya oturmuyor. Diş ölçülerini karşılaştır.";
            return;
        }

        RemoveItem(item);
        gearsInstalled[slot] = true;
        if (installedGears[slot] != null) installedGears[slot].gameObject.SetActive(true);
        puzzleMessage = item + " doğru yuvaya oturdu.";
        int installedCount = (gearsInstalled[0] ? 1 : 0) + (gearsInstalled[1] ? 1 : 0) + (gearsInstalled[2] ? 1 : 0);
        if (installedCount < 3)
            PushNotice(NoticeKind.Progress, "GÖREV GÜNCELLENDİ", "Çark yerine oturdu (" + installedCount + "/3).", 3f);
        if (gearsInstalled[0] && gearsInstalled[1] && gearsInstalled[2])
        {
            puzzleOpen = false;
            gateProgress = 0.001f;
            SetFeedback("Mekanizma çalışmaya başladı.");
        }
    }

    private static string GearItemName(int index)
    {
        return index == 0 ? "Gear I" : index == 1 ? "Gear II" : "Gear III";
    }

    private void Update()
    {
        UpdateToolboxMotion();
        UpdateNotices();
        if (investigationOnly && selectedItem != null &&
            (InvestigationInput.RightPressed || InvestigationInput.EscapePressed)) ClearSelection();
        if (cabinetOpen && cabinetDoor != null && cabinetOpenProgress < 1f)
        {
            cabinetOpenProgress = Mathf.MoveTowards(cabinetOpenProgress, 1f, Time.deltaTime / 0.42f);
            float t = Mathf.SmoothStep(0f, 1f, cabinetOpenProgress);
            cabinetDoor.localRotation = Quaternion.Slerp(cabinetClosedRotation,
                cabinetClosedRotation * Quaternion.Euler(0f, 85f, 0f), t);
        }

        if (gateProgress > 0f && !gateOpen)
        {
            gateProgress += Time.deltaTime / 1.6f;
            float t = Mathf.Clamp01(gateProgress);
            for (int i = 0; i < installedGears.Length; i++)
                if (installedGears[i] != null)
                    installedGears[i].Rotate(Vector3.forward, (i % 2 == 0 ? 1f : -1f) * 180f * Time.deltaTime, Space.Self);
            if (gateHinge != null)
                gateHinge.localRotation = Quaternion.Slerp(gateClosedRotation,
                    gateClosedRotation * Quaternion.Euler(0f, -92f, 0f), t);
            if (t >= 1f)
            {
                gateOpen = true;
                gateProgress = 0f;
                if (gateCollider != null) gateCollider.enabled = false;
                if (gateLink != null) gateLink.activated = true;
                PushNotice(NoticeKind.Success, "GÖREV TAMAMLANDI", "Mekanizma çalıştı ve kapı açıldı. Tebrikler!", 5f);
            }
        }

        bool escape = Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
#if ENABLE_LEGACY_INPUT_MANAGER
        escape |= Input.GetKeyDown(KeyCode.Escape);
#endif
        if (escape) { dialogueOpen = false; pinOpen = false; puzzleOpen = false; containerOpen = false; draggedGearIndex = -1; }
    }

    private void OnGUI()
    {
        if (FactoryInvestigationLevel.Instance != null && FactoryInvestigationLevel.Instance.ChapterMenu != null && FactoryInvestigationLevel.Instance.ChapterMenu.BlocksGame) return;
        if (titleStyle == null) MakeStyles();
        DrawInventory();
        if (dialogueOpen) DrawDialogue();
        if (pinOpen) DrawPinPad();
        if (puzzleOpen) DrawGearPuzzle();
        if (containerOpen) DrawContainer();
        if (!investigationOnly) DrawObjectiveTracker();
        DrawNotice();
    }

    private void MakeStyles()
    {
        panelTexture = SolidTexture(new Color(0.055f, 0.075f, 0.078f, 0.97f));
        playerPortrait = Resources.Load<Texture2D>("Portraits/PlayerPortrait");
        technicianPortrait = Resources.Load<Texture2D>("Portraits/TechnicianPortrait");
        buttonTexture = SolidTexture(new Color(0.14f, 0.18f, 0.18f, 1f));
        gearTexture = CreateGearTexture(128, 12);
        keyTexture = CreateKeyTexture(128);
        titleStyle = new GUIStyle(GUI.skin.label) { fontSize = 20, fontStyle = FontStyle.Bold, normal = { textColor = new Color(0.9f, 0.72f, 0.43f) } };
        bodyStyle = new GUIStyle(GUI.skin.label) { fontSize = 17, wordWrap = true, normal = { textColor = new Color(0.88f, 0.87f, 0.78f) } };
        buttonStyle = new GUIStyle(GUI.skin.button) { fontSize = 15, alignment = TextAnchor.MiddleLeft, padding = new RectOffset(12, 8, 6, 6), normal = { textColor = Color.white, background = buttonTexture } };
        MakeDialogueStyles();
    }

    // ---- Dialogue UI: dark navy panel, name tab, option rows (style of the "Menus and Dialogs" sample) ----
    private static readonly Color UiBorder = new Color32(0x5B, 0x6A, 0x85, 255);
    private static readonly Color UiBorderInner = new Color32(0x3D, 0x49, 0x60, 255);
    private static readonly Color UiAccent = new Color32(0x4A, 0x9E, 0xFF, 255);
    private static readonly Color UiText = new Color32(0xE6, 0xEC, 0xF7, 255);

    private GUIStyle dialogueTextStyle;
    private GUIStyle dialogueNameStyle;
    private GUIStyle optionStyle;
    private GUIStyle dlgPanelStyle, dlgInnerStyle, dlgTabStyle;
    private Texture2D dlgPanelTex, dlgInnerTex, dlgTabTex, dlgArrowTex, dlgRadioTex, dlgRadioFilledTex;

    private void MakeDialogueStyles()
    {
        dlgPanelTex = CreateRoundedTexture(48, 12, new Color32(0x24, 0x2B, 0x3A, 250), UiBorder, 2f);
        dlgInnerTex = CreateRoundedTexture(32, 8, new Color(0f, 0f, 0f, 0f), UiBorderInner, 2f);
        dlgTabTex = CreateRoundedTexture(32, 9, new Color32(0x2F, 0x39, 0x4D, 255), UiBorder, 2f);
        dlgArrowTex = CreateArrowTexture(32, UiAccent);
        dlgRadioTex = CreateRoundedTexture(32, 16, new Color(0f, 0f, 0f, 0f), UiText, 3f);
        dlgRadioFilledTex = CreateRoundedTexture(32, 16, UiAccent, UiAccent, 3f);

        Texture2D normal = CreateRoundedTexture(48, 10, new Color32(0x2F, 0x3A, 0x4D, 255), UiBorder, 2f);
        Texture2D hover = CreateRoundedTexture(48, 10, new Color32(0x35, 0x4A, 0x6B, 255), UiAccent, 2f);
        Texture2D pressed = CreateRoundedTexture(48, 10, new Color32(0x2D, 0x50, 0x86, 255), UiAccent, 2f);

        MakeInventoryStyles();
        MakeNoticeStyles();
        dlgPanelStyle = SlicedStyle(dlgPanelTex, 12);
        dlgInnerStyle = SlicedStyle(dlgInnerTex, 8);
        dlgTabStyle = SlicedStyle(dlgTabTex, 9);

        dialogueTextStyle = new GUIStyle(GUI.skin.label) { fontSize = 21, wordWrap = true, normal = { textColor = UiText } };
        dialogueNameStyle = new GUIStyle(GUI.skin.label) { fontSize = 18, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft, normal = { textColor = UiText } };
        optionStyle = new GUIStyle(GUI.skin.button)
        {
            fontSize = 18,
            alignment = TextAnchor.MiddleLeft,
            border = new RectOffset(12, 12, 12, 12),
            padding = new RectOffset(44, 12, 4, 4),
            normal = { background = normal, textColor = UiText },
            hover = { background = hover, textColor = Color.white },
            active = { background = pressed, textColor = Color.white },
            focused = { background = normal, textColor = UiText },
            onNormal = { background = normal, textColor = UiText }
        };
    }

    private static GUIStyle SlicedStyle(Texture2D texture, int corner)
    {
        return new GUIStyle { border = new RectOffset(corner, corner, corner, corner), normal = { background = texture } };
    }

    // Anti-aliased rounded rectangle (fill + border), meant to be 9-sliced. radius == size / 2 gives a circle.
    private static Texture2D CreateRoundedTexture(int size, int radius, Color fill, Color border, float borderWidth)
    {
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            hideFlags = HideFlags.HideAndDontSave,
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };
        Color32[] pixels = new Color32[size * size];
        float half = size * 0.5f;
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float qx = Mathf.Abs(x + 0.5f - half) - (half - radius);
            float qy = Mathf.Abs(y + 0.5f - half) - (half - radius);
            float dist = new Vector2(Mathf.Max(qx, 0f), Mathf.Max(qy, 0f)).magnitude + Mathf.Min(Mathf.Max(qx, qy), 0f) - radius;
            float outer = Mathf.Clamp01(0.5f - dist);
            float inner = Mathf.Clamp01(0.5f - (dist + borderWidth));
            Color c = Color.Lerp(border, fill, inner);
            c.a *= outer;
            pixels[y * size + x] = c;
        }
        texture.SetPixels32(pixels);
        texture.Apply();
        return texture;
    }

    // Downward-pointing triangle ("press to continue" marker).
    private static Texture2D CreateArrowTexture(int size, Color color)
    {
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            hideFlags = HideFlags.HideAndDontSave,
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };
        Color32[] pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            // Texture row 0 is the bottom: the tip is at the bottom, the wide edge at the top.
            float halfWidth = (y + 0.5f) / size * size * 0.5f;
            Color c = color;
            c.a = Mathf.Clamp01(halfWidth - Mathf.Abs(x + 0.5f - size * 0.5f) + 0.5f);
            pixels[y * size + x] = c;
        }
        texture.SetPixels32(pixels);
        texture.Apply();
        return texture;
    }

    private static Texture2D SolidTexture(Color color)
    {
        var texture = new Texture2D(1, 1, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave };
        texture.SetPixel(0, 0, color);
        texture.Apply();
        return texture;
    }

    // ---- Inventory: a row of square slots with a small caption underneath ----
    private const string WrenchItem = "İngiliz anahtarı";
    private const float SlotSize = 64f, SlotCell = 88f, SlotCaptionHeight = 20f;
    private GUIStyle slotStyle, slotSelectedStyle, slotCaptionStyle, slotLetterStyle;
    private Texture2D reportIconTexture, wrenchIconTexture;

    // The wrench is carried by FactoryGame, everything else lives in this list; both show up as slots here.
    private static int InventorySlotCount()
    {
        if (Instance == null) return 0;
        bool wrench = FactoryGame.Instance != null && FactoryGame.Instance.CarryingWrench;
        return Instance.inventory.Count + (wrench ? 1 : 0);
    }

    private static Rect InventoryRect(int slots)
    {
        return new Rect(16f, 16f, slots * SlotCell, SlotSize + 4f + SlotCaptionHeight);
    }

    private static string ItemCaption(string item)
    {
        switch (item)
        {
            case "Maintenance report": return "Bakım raporu";
            case "Chest key": return "Sandık anahtarı";
            case "Gear I": return "Dişli I";
            case "Gear II": return "Dişli II";
            case "Gear III": return "Dişli III";
            case "Yedek basınç contası": return "Conta";
            case "Sıcak termos çay": return "Termos çay";
            default: return item;
        }
    }

    private Texture2D ItemIcon(string item)
    {
        if (item.StartsWith("Gear")) return gearTexture;
        if (item == "Chest key") return keyTexture;
        if (item == "Maintenance report") return reportIconTexture;
        if (item == WrenchItem) return wrenchIconTexture;
        if (UsesToolbox && TryGetToolboxIcon(item, out Texture2D toolIcon)) return toolIcon;
        if (investigationOnly) return item == "Teknik kat yetkisi" ? keyTexture : reportIconTexture;
        return null;
    }

    private void DrawInventory()
    {
        if (UsesToolbox) { DrawToolbox(); return; }
        if (dialogueOpen || pinOpen || puzzleOpen || containerOpen || InvestigationPuzzlePanel.AnyOpen) return;
        bool wrench = FactoryGame.Instance != null && FactoryGame.Instance.CarryingWrench;
        int slots = inventory.Count + (wrench ? 1 : 0);
        if (slots == 0) return;
        Rect area = InventoryRect(slots);
        // On a very narrow screen shrink the cell so the row still fits.
        float cell = Mathf.Min(SlotCell, (Screen.width - 32f) / slots);

        for (int i = 0; i < slots; i++)
        {
            string item = i < inventory.Count ? inventory[i] : WrenchItem;
            bool selected = item == selectedItem;
            float cellX = area.x + i * cell;
            Rect slot = new Rect(cellX + (cell - SlotSize) * .5f, area.y, SlotSize, SlotSize);

            GUI.color = Color.white;
            if (GUI.Button(slot, GUIContent.none, selected ? slotSelectedStyle : slotStyle))
            {
                if (investigationOnly) ToggleSelection(item);
                else selectedItem = item;
            }

            Texture2D icon = ItemIcon(item);
            Rect iconRect = new Rect(slot.x + 12f, slot.y + 12f, SlotSize - 24f, SlotSize - 24f);
            GUI.color = selected ? Color.white : UiText;
            if (icon != null) GUI.DrawTexture(iconRect, icon, ScaleMode.ScaleToFit, true);
            else IndustrialUiArt.Label(slot, item.Substring(0, 1).ToUpperInvariant(), slotLetterStyle);

            GUI.color = selected ? Color.white : new Color32(0x9A, 0xA6, 0xBA, 255);
            IndustrialUiArt.Label(new Rect(cellX, slot.yMax + 2f, cell, SlotCaptionHeight), ItemCaption(item), slotCaptionStyle);
        }
        GUI.color = Color.white;
    }

    private void MakeInventoryStyles()
    {
        Texture2D normal = CreateRoundedTexture(48, 8, new Color32(0x1E, 0x25, 0x33, 245), UiBorder, 2f);
        Texture2D hover = CreateRoundedTexture(48, 8, new Color32(0x2C, 0x3B, 0x58, 250), UiAccent, 2f);
        Texture2D selected = CreateRoundedTexture(48, 8, new Color32(0x2D, 0x4A, 0x7A, 255), UiAccent, 4f);
        slotStyle = SlicedStyle(normal, 10);
        slotStyle.hover.background = hover;
        slotStyle.active.background = selected;
        slotSelectedStyle = SlicedStyle(selected, 10);
        slotCaptionStyle = new GUIStyle(GUI.skin.label) { fontSize = 12, alignment = TextAnchor.UpperCenter, clipping = TextClipping.Overflow };
        slotLetterStyle = new GUIStyle(GUI.skin.label) { fontSize = 28, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, normal = { textColor = UiText } };
        reportIconTexture = CreateReportIcon(64);
        wrenchIconTexture = CreateWrenchIcon(64);
    }

    // Simple white silhouettes (tinted at draw time).
    private static Texture2D CreateReportIcon(int size)
    {
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            hideFlags = HideFlags.HideAndDontSave, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp
        };
        Color32[] pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            bool paper = x >= 14 && x < 50 && y >= 6 && y < 58;
            bool line = x >= 21 && x < 43 && ((y >= 18 && y < 21) || (y >= 28 && y < 31) || (y >= 38 && y < 41) || (y >= 48 && y < 51));
            pixels[y * size + x] = paper && !line ? new Color32(255, 255, 255, 255) : new Color32(255, 255, 255, 0);
        }
        texture.SetPixels32(pixels);
        texture.Apply();
        return texture;
    }

    private static Texture2D CreateWrenchIcon(int size)
    {
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            hideFlags = HideFlags.HideAndDontSave, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp
        };
        Color32[] pixels = new Color32[size * size];
        Vector2 head = new Vector2(size * 0.68f, size * 0.68f);
        Vector2 tail = new Vector2(size * 0.14f, size * 0.14f);
        Vector2 axis = (head - tail).normalized;
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
            float along = Vector2.Dot(p - tail, axis);
            float across = Vector2.Dot(p - tail, new Vector2(-axis.y, axis.x));
            bool handle = along >= 0f && along <= (head - tail).magnitude && Mathf.Abs(across) <= size * 0.065f;
            float headDist = (p - head).magnitude;
            bool jaw = headDist <= size * 0.2f;
            // Open jaw: a slot cut into the head, pointing away from the handle.
            float headAlong = Vector2.Dot(p - head, axis);
            float headAcross = Vector2.Dot(p - head, new Vector2(-axis.y, axis.x));
            bool notch = headAlong > 0f && Mathf.Abs(headAcross) <= size * 0.075f;
            bool inside = handle || (jaw && !notch);
            pixels[y * size + x] = inside ? new Color32(255, 255, 255, 255) : new Color32(255, 255, 255, 0);
        }
        texture.SetPixels32(pixels);
        texture.Apply();
        return texture;
    }

    private void DrawContainer()
    {
        float width = Mathf.Min(700f, Screen.width - 32f);
        float height = Mathf.Min(470f, Screen.height - 32f);
        Rect box = new Rect((Screen.width - width) * 0.5f, (Screen.height - height) * 0.5f, width, height);
        Color oldColor = GUI.color;
        GUI.color = new Color(0f, 0f, 0f, 0.72f);
        GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
        GUI.color = Color.white;
        GUI.DrawTexture(box, panelTexture);

        string title = openContainer == ContainerType.Drawer ? "ÇEKMECE İÇİ" :
            openContainer == ContainerType.Chest ? "SANDIK İÇİ" : "ŞİFRELİ DOLAP İÇİ";
        IndustrialUiArt.Label(new Rect(box.x + 26f, box.y + 18f, width - 52f, 30f), title, titleStyle);
        IndustrialUiArt.Label(new Rect(box.x + 26f, box.y + 54f, width - 52f, 26f),
            "İçindeki eşyayı seçerek envantere ekle.", bodyStyle);

        Rect interior = new Rect(box.x + 28f, box.y + 94f, width - 56f, height - 158f);
        GUI.color = new Color(0.075f, 0.09f, 0.088f, 1f);
        GUI.DrawTexture(interior, buttonTexture);
        GUI.color = new Color(0.35f, 0.27f, 0.16f, 1f);
        for (int shelf = 0; shelf < 3; shelf++)
        {
            float y = interior.y + interior.height * (0.28f + shelf * 0.25f);
            GUI.DrawTexture(new Rect(interior.x + 28f, y, interior.width - 56f, 3f), Texture2D.whiteTexture);
        }
        GUI.color = Color.white;

        string itemName;
        string displayName;
        string itemStatus;
        Texture2D icon;
        bool alreadyTaken;
        switch (openContainer)
        {
            case ContainerType.Drawer:
                itemName = "Chest key";
                displayName = "Sandık anahtarı";
                icon = keyTexture;
                alreadyTaken = chestKeyTaken || inventory.Contains(itemName);
                itemStatus = inventory.Contains(itemName) ? "Envanterinde" : chestOpen ? "Sandık açmak için kullanıldı" : "Alındı";
                break;
            case ContainerType.Chest:
                itemName = GearItemName(0);
                displayName = "Birinci çark • büyük";
                icon = gearTexture;
                alreadyTaken = inventory.Contains(itemName) || gearsInstalled[0];
                itemStatus = gearsInstalled[0] ? "Mekanizmaya takıldı" : "Envanterinde";
                break;
            case ContainerType.Cabinet:
                itemName = GearItemName(1);
                displayName = "İkinci çark • orta";
                icon = gearTexture;
                alreadyTaken = inventory.Contains(itemName) || gearsInstalled[1];
                itemStatus = gearsInstalled[1] ? "Mekanizmaya takıldı" : "Envanterinde";
                break;
            default:
                GUI.color = oldColor;
                return;
        }

        float cardWidth = Mathf.Min(330f, interior.width - 32f);
        Rect card = new Rect(interior.center.x - cardWidth * 0.5f,
            interior.center.y - 67f, cardWidth, 142f);
        GUI.DrawTexture(card, panelTexture);
        Rect iconRect = new Rect(card.x + 18f, card.y + 20f, 100f, 100f);
        GUI.color = alreadyTaken ? new Color(0.45f, 0.45f, 0.42f, 0.7f) : new Color(1f, 0.78f, 0.36f, 1f);
        if (icon != null) GUI.DrawTexture(iconRect, icon, ScaleMode.ScaleToFit, true);
        GUI.color = Color.white;
        IndustrialUiArt.Label(new Rect(card.x + 132f, card.y + 30f, card.width - 148f, 48f), displayName, titleStyle);
        IndustrialUiArt.Label(new Rect(card.x + 132f, card.y + 82f, card.width - 148f, 34f),
            alreadyTaken ? itemStatus : "Üstüne tıkla ve al", bodyStyle);

        if (!alreadyTaken && GUI.Button(card, GUIContent.none, GUIStyle.none))
        {
            if (openContainer == ContainerType.Drawer)
            {
                chestKeyTaken = true;
                Collect("Chest key", null);
            }
            else if (openContainer == ContainerType.Chest) CollectGear(0);
            else CollectGear(1);
        }

        if (GUI.Button(new Rect(box.x + width - 132f, box.y + height - 48f, 104f, 32f), "Kapat", buttonStyle))
            containerOpen = false;
        GUI.color = oldColor;
    }

    private void DrawGearPuzzle()
    {
        float width = Mathf.Min(940f, Screen.width - 32f);
        float height = Mathf.Min(620f, Screen.height - 32f);
        Rect box = new Rect((Screen.width - width) * .5f, (Screen.height - height) * .5f, width, height);
        Color oldColor = GUI.color;
        GUI.color = new Color(0f, 0f, 0f, 0.78f);
        GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
        GUI.color = Color.white;
        GUI.DrawTexture(box, panelTexture);
        IndustrialUiArt.Label(new Rect(box.x + 28f, box.y + 20f, width - 120f, 32f), "DİŞLİ MEKANİZMASI", titleStyle);
        IndustrialUiArt.Label(new Rect(box.x + 28f, box.y + 55f, width - 56f, 32f),
            "Bulduğun çarkları uygun ölçüdeki yuvalara sürükle.", bodyStyle);

        float gap = 18f;
        float socketWidth = (width - 80f - gap * 2f) / 3f;
        float socketY = box.y + 112f;
        float socketHeight = Mathf.Min(202f, height * 0.36f);
        Rect[] socketRects = new Rect[3];
        for (int i = 0; i < 3; i++)
        {
            Rect socket = new Rect(box.x + 22f + i * (socketWidth + gap), socketY, socketWidth, socketHeight);
            socketRects[i] = socket;
            GUI.color = new Color(0.11f, 0.14f, 0.14f, 1f);
            GUI.DrawTexture(socket, buttonTexture);
            float ghostSize = 112f - i * 18f;
            Rect ghostRect = new Rect(socket.center.x - ghostSize * 0.5f,
                socket.y + 22f + (108f - ghostSize) * 0.5f, ghostSize, ghostSize);
            GUI.color = new Color(0.69f, 0.54f, 0.32f, 0.9f);
            GUI.DrawTexture(ghostRect, gearTexture);
            float installedSize = ghostSize * 0.78f;
            GUI.color = gearsInstalled[i] ? new Color(0.92f, 0.69f, 0.31f, 1f) : new Color(0.34f, 0.39f, 0.37f, 0.8f);
            GUI.DrawTexture(new Rect(socket.center.x - installedSize * 0.5f, ghostRect.center.y - installedSize * 0.5f,
                installedSize, installedSize), gearTexture);
            GUI.color = Color.white;
            IndustrialUiArt.Label(new Rect(socket.x + 8f, socket.y + 138f, socket.width - 16f, 26f),
                "YUVA " + (i + 1) + "  •  " + GearSizeName(i), bodyStyle);
            IndustrialUiArt.Label(new Rect(socket.x + 8f, socket.y + 164f, socket.width - 16f, 24f),
                gearsInstalled[i] ? "Çark yerinde" : "Eksik", bodyStyle);
        }

        float trayY = socketY + socketHeight + 25f;
        IndustrialUiArt.Label(new Rect(box.x + 28f, trayY, width - 56f, 25f), "BULUNAN ÇARKLAR", titleStyle);
        Rect[] gearRects = new Rect[3];
        float gearWidth = Mathf.Min(220f, (width - 72f) / 3f);
        for (int i = 0; i < 3; i++)
        {
            float x = box.x + 26f + i * (gearWidth + 10f);
            Rect itemRect = new Rect(x, trayY + 34f, gearWidth, 88f);
            gearRects[i] = itemRect;
            bool available = inventory.Contains(GearItemName(i));
            GUI.color = available ? new Color(0.18f, 0.22f, 0.21f, 1f) : new Color(0.095f, 0.11f, 0.11f, 1f);
            GUI.DrawTexture(itemRect, buttonTexture);
            float trayIconSize = 60f - i * 10f;
            GUI.color = available ? new Color(0.91f, 0.67f, 0.31f, 1f) : new Color(0.32f, 0.35f, 0.33f, 0.55f);
            GUI.DrawTexture(new Rect(itemRect.x + 40f - trayIconSize * 0.5f,
                itemRect.y + 44f - trayIconSize * 0.5f, trayIconSize, trayIconSize), gearTexture);
            GUI.color = Color.white;
            IndustrialUiArt.Label(new Rect(itemRect.x + 76f, itemRect.y + 14f, itemRect.width - 84f, 24f),
                GearItemName(i), bodyStyle);
            IndustrialUiArt.Label(new Rect(itemRect.x + 76f, itemRect.y + 42f, itemRect.width - 84f, 22f),
                available ? GearSizeName(i) : "Bulunmadı", bodyStyle);
        }

        if (!string.IsNullOrEmpty(puzzleMessage))
            IndustrialUiArt.Label(new Rect(box.x + 28f, box.y + height - 53f, width - 170f, 28f), puzzleMessage, bodyStyle);

        if (Event.current.type == EventType.MouseDown && Event.current.button == 0)
        {
            for (int i = 0; i < gearRects.Length; i++)
            {
                if (!gearRects[i].Contains(Event.current.mousePosition) || !inventory.Contains(GearItemName(i))) continue;
                draggedGearIndex = i;
                dragPosition = Event.current.mousePosition;
                Event.current.Use();
                break;
            }
        }
        else if (Event.current.type == EventType.MouseDrag && draggedGearIndex >= 0)
        {
            dragPosition = Event.current.mousePosition;
            Event.current.Use();
        }
        else if (Event.current.type == EventType.MouseUp && draggedGearIndex >= 0)
        {
            int droppedSlot = -1;
            for (int i = 0; i < socketRects.Length; i++)
                if (socketRects[i].Contains(Event.current.mousePosition)) { droppedSlot = i; break; }
            if (droppedSlot >= 0) PlaceGearInPuzzle(draggedGearIndex, droppedSlot);
            draggedGearIndex = -1;
            Event.current.Use();
        }

        if (draggedGearIndex >= 0 && Event.current.type == EventType.Repaint)
        {
            dragPosition = Event.current.mousePosition;
            GUI.color = new Color(1f, 0.76f, 0.38f, 0.92f);
            GUI.DrawTexture(new Rect(dragPosition.x - 32f, dragPosition.y - 32f, 64f, 64f), gearTexture);
        }

        if (GUI.Button(new Rect(box.x + width - 112f, box.y + height - 50f, 84f, 32f), "Kapat", buttonStyle))
        {
            puzzleOpen = false;
            draggedGearIndex = -1;
        }
        GUI.color = oldColor;
    }

    private static string GearSizeName(int index)
    {
        return index == 0 ? "Büyük" : index == 1 ? "Orta" : "Küçük";
    }

    private static Texture2D CreateGearTexture(int size, int teeth)
    {
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            hideFlags = HideFlags.HideAndDontSave,
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };
        Color32[] pixels = new Color32[size * size];
        float center = (size - 1) * 0.5f;
        float maxRadius = size * 0.46f;
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float dx = x - center;
            float dy = y - center;
            float angle = Mathf.Atan2(dy, dx);
            float phase = Mathf.Repeat(angle / (Mathf.PI * 2f) * teeth, 1f);
            float toothProfile = phase < 0.24f || phase > 0.76f ? 0.88f : 1f;
            float radius = Mathf.Sqrt(dx * dx + dy * dy) / maxRadius;
            bool inside = radius <= toothProfile && radius >= 0.19f;
            pixels[y * size + x] = inside ? new Color32(255, 255, 255, 255) : new Color32(255, 255, 255, 0);
        }
        texture.SetPixels32(pixels);
        texture.Apply();
        return texture;
    }

    private static Texture2D CreateKeyTexture(int size)
    {
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            hideFlags = HideFlags.HideAndDontSave,
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };
        Color32[] pixels = new Color32[size * size];
        float center = (size - 1) * 0.5f;
        float outerRadius = size * 0.22f;
        float innerRadius = size * 0.12f;
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float dx = x - size * 0.29f;
            float dy = y - center;
            float radius = Mathf.Sqrt(dx * dx + dy * dy);
            bool ring = radius <= outerRadius && radius >= innerRadius;
            bool shaft = x >= size * 0.47f && x <= size * 0.91f &&
                y >= center - size * 0.055f && y <= center + size * 0.055f;
            bool tooth = x >= size * 0.72f && x <= size * 0.81f &&
                y >= center + size * 0.04f && y <= center + size * 0.19f;
            pixels[y * size + x] = ring || shaft || tooth
                ? new Color32(255, 255, 255, 255)
                : new Color32(255, 255, 255, 0);
        }
        texture.SetPixels32(pixels);
        texture.Apply();
        return texture;
    }

    private void DrawDialogue()
    {
        if (dialogueLines.Count == 0) { dialogueOpen = false; return; }
        dialogueLineIndex = Mathf.Clamp(dialogueLineIndex, 0, dialogueLines.Count - 1);
        DialogueLine line = dialogueLines[dialogueLineIndex];
        bool lastLine = dialogueLineIndex >= dialogueLines.Count - 1;

        // Layout: an inner text frame on top, option rows (last line only) underneath.
        const float frameInset = 8f, optionGap = 6f;
        float optionHeight = Screen.width < 1000 ? 52f : 44f;
        int optionCount = !lastLine ? 0 : (dialoguePage == DialoguePage.Intro || observationChoice != null ? 2 : 1);
        const float margin = 16f, portraitOverlap = 34f;
        float width = Mathf.Min(780f, Screen.width - margin * 2f);
        float boxX = (Screen.width - width) * .5f;
        var portrait = SpeakerPortrait(line.player);
        if (portrait != null && boxX + portraitOverlap < 160f)
        {
            // On smaller game windows reserve one side for the current speaker instead of hiding the portrait.
            float reserve = Mathf.Clamp(Screen.width * .22f, 100f, 190f);
            width = Mathf.Min(width, Screen.width - margin * 2f - reserve + portraitOverlap);
            boxX = line.player ? Screen.width - margin - width : margin;
        }
        float frameHeight = Mathf.Max(112f, dialogueTextStyle.CalcHeight(new GUIContent(line.text), Mathf.Max(80f, width - 92f)) + 38f);
        frameHeight = Mathf.Min(frameHeight, Mathf.Max(112f, Screen.height - 160f - optionCount * (optionHeight + optionGap)));
        float height = frameInset + frameHeight + (optionCount > 0 ? 10f + optionCount * (optionHeight + optionGap) : 0f) + frameInset;
        Rect box = new Rect(boxX, Screen.height - height - 28f, width, height);
        Rect frame = new Rect(box.x + frameInset, box.y + frameInset, width - frameInset * 2f, frameHeight);
        GUI.color = Color.white;
        GUI.Box(box, GUIContent.none, dlgPanelStyle);
        GUI.Box(frame, GUIContent.none, dlgInnerStyle);

        // Only the current speaker's portrait is visible: the player on the left, the NPC on
        // the right. It stands beside the panel, overlaps its edge and rises above it.
        DrawSpeakerPortrait(box, line.player, portrait);

        // Name tab on the speaker's side, with the little blue marker.
        string speaker = line.player ? "FABRİKA İŞÇİSİ" : "VARDİYA TEKNİSYENİ";
        if (!line.player && dialoguePage == DialoguePage.Observation && !string.IsNullOrEmpty(observationSpeaker)) speaker = observationSpeaker.ToUpperInvariant();
        float tabWidth = Mathf.Min(width - 28f, dialogueNameStyle.CalcSize(new GUIContent(speaker)).x + 58f);
        float tabX = line.player ? box.x + 14f : box.xMax - 14f - tabWidth;
        Rect tab = new Rect(tabX, box.y - 34f, tabWidth, 38f);
        GUI.Box(tab, GUIContent.none, dlgTabStyle);
        GUI.color = UiAccent;
        GUI.DrawTexture(new Rect(tab.x + 16f, tab.y + 13f, 8f, 8f), Texture2D.whiteTexture);
        GUI.color = Color.white;
        IndustrialUiArt.Label(new Rect(tab.x + 34f, tab.y, tabWidth - 40f, 34f), speaker, dialogueNameStyle);

        const float inset = 46f;
        float textWidth = width - inset * 2f;
        if (lastScrolledLine != dialogueLineIndex) { dialogueTextScroll = Vector2.zero; lastScrolledLine = dialogueLineIndex; }
        float available = Mathf.Max(20f, frameHeight - 28f);
        float needed = dialogueTextStyle.CalcHeight(new GUIContent(line.text), Mathf.Max(40f,textWidth - 18f));
        Rect textView = new Rect(box.x + inset, frame.y + 11f, Mathf.Max(40,textWidth), available);
        bool overflow = needed > available;
        if (overflow)
        {
            dialogueTextScroll = GUI.BeginScrollView(textView, dialogueTextScroll, new Rect(0,0,textView.width-18,needed+6));
            IndustrialUiArt.Label(new Rect(0,0,textView.width-20,needed+3),line.text,dialogueTextStyle);
            GUI.EndScrollView();
        }
        else IndustrialUiArt.Label(textView,line.text,dialogueTextStyle);

        if (!lastLine)
        {
            // Click anywhere on the text frame (or press Space/Enter) to continue.
            bool key = Event.current.type == EventType.KeyDown &&
                (Event.current.keyCode == KeyCode.Space || Event.current.keyCode == KeyCode.Return || Event.current.keyCode == KeyCode.KeypadEnter);
            if (key) Event.current.Use();
            Rect continueHit = overflow ? new Rect(frame.xMax-48f,frame.yMax-34f,42f,28f) : frame;
            bool clicked = GUI.Button(continueHit, GUIContent.none, GUIStyle.none);
            float bob = Mathf.Sin(Time.unscaledTime * 5f) * 3f;
            GUI.DrawTexture(new Rect(frame.xMax - 40f, frame.yMax - 34f + bob, 18f, 15f), dlgArrowTex);
            if (clicked || key) dialogueLineIndex++;
            return;
        }

        float optionY = frame.yMax + 10f;
        Rect firstOption = new Rect(box.x + frameInset, optionY, width - frameInset * 2f, optionHeight);
        Rect secondOption = new Rect(firstOption.x, optionY + optionHeight + optionGap, firstOption.width, optionHeight);
        switch (dialoguePage)
        {
            case DialoguePage.Intro:
                if (OptionRow(firstOption, "Bakım raporunu bulup getireceğim."))
                {
                    AcceptReportQuest();
                }
                else if (OptionRow(secondOption, "Şimdilik değil."))
                {
                    ShowDialogue(DialoguePage.Farewell,
                        new DialogueLine(true, "Şimdilik değil."),
                        new DialogueLine(false, "Peki, hazır olunca bana uğra."));
                }
                break;
            case DialoguePage.ReportReady:
                if (OptionRow(firstOption, "Bakım raporunu teslim et.")) DeliverReport();
                break;
            default:
                if (observationChoice != null)
                {
                    if (OptionRow(firstOption, observationChoiceText)) observationChoice.Invoke();
                    else if (OptionRow(secondOption, "Şimdilik değil.")) { dialogueOpen = false; observationChoice = null; }
                }
                else if (OptionRow(firstOption, "Tamam.")) dialogueOpen = false;
                break;
        }
    }

    // One selectable answer: rounded row with a radio dot that fills in on hover.
    private bool OptionRow(Rect rect, string label)
    {
        bool clicked = GUI.Button(rect, label, optionStyle);
        bool hovered = rect.Contains(Event.current.mousePosition);
        GUI.DrawTexture(new Rect(rect.x + 16f, rect.y + rect.height * .5f - 7f, 14f, 14f), hovered ? dlgRadioFilledTex : dlgRadioTex);
        return clicked;
    }

    private Texture2D SpeakerPortrait(bool playerSpeaking)
    {
        if (playerSpeaking) return playerPortrait;
        if (dialoguePage == DialoguePage.Observation && observationPortrait != null) return observationPortrait;
        return technicianPortrait;
    }

    private void DrawSpeakerPortrait(Rect box, bool playerSpeaking, Texture2D portrait)
    {
        if (portrait == null) return;

        const float overlap = 34f; // how far the portrait reaches over the panel edge
        float aspect = (float)portrait.width / portrait.height;
        float height = Mathf.Min(300f, box.yMax - 8f);
        float roomOnSide = playerSpeaking ? box.x + overlap : Screen.width - box.xMax + overlap;
        float portraitWidth = height * aspect;
        if (portraitWidth > roomOnSide)
        {
            portraitWidth = roomOnSide;
            height = portraitWidth / aspect;
        }
        if (portraitWidth < 90f) return; // no space on a very narrow screen

        float x = playerSpeaking ? box.x + overlap - portraitWidth : box.xMax - overlap;
        GUI.color = Color.white;
        GUI.DrawTexture(new Rect(x, box.yMax - height, portraitWidth, height), portrait, ScaleMode.ScaleToFit, true);
    }

    private void DeliverReport()
    {
        RemoveItem("Maintenance report");
        reportDelivered = true;
        codeKnown = true;
        PushNotice(NoticeKind.Success, "GÖREV TAMAMLANDI", "Bakım raporu teslim edildi. Dolap kodunu öğrendin.", 4.5f);
        PushNotice(NoticeKind.NewQuest, "YENİ GÖREV", "Üç çarkı bul ve mekanizmayı çalıştır.", 4.5f);
        ShowDialogue(DialoguePage.Thanks,
            new DialogueLine(true, "Bakım raporunu buldum, buyur."),
            new DialogueLine(false, ThanksText));
    }

    private void DrawPinPad()
    {
        float width = Mathf.Min(380f, Screen.width - 32f);
        float height = 480f;
        Rect box = new Rect((Screen.width - width) * .5f, (Screen.height - height) * .5f, width, height);
        GUI.color = Color.white;
        GUI.DrawTexture(box, panelTexture);
        IndustrialUiArt.Label(new Rect(box.x + 24f, box.y + 18f, width - 48f, 26f), "ŞİFRELİ DOLAP", titleStyle);
        IndustrialUiArt.Label(new Rect(box.x + 24f, box.y + 50f, width - 48f, 38f), codeKnown ? "Dört haneli kodu gir." : "Kodu teknisyenden öğrenmelisin.", bodyStyle);
        string visiblePin = new string('•', pinInput.Length).PadRight(4, '—');
        IndustrialUiArt.Label(new Rect(box.x + 24f, box.y + 90f, width - 48f, 36f), visiblePin, titleStyle);
        if (!string.IsNullOrEmpty(pinMessage))
            IndustrialUiArt.Label(new Rect(box.x + 24f, box.y + 116f, width - 48f, 24f), pinMessage, bodyStyle);
        float cell = 64f, gap = 8f, startX = box.x + (width - (cell * 3f + gap * 2f)) * .5f, startY = box.y + 148f;
        for (int number = 1; number <= 9; number++)
        {
            int n = number;
            int index = number - 1;
            Rect b = new Rect(startX + (index % 3) * (cell + gap), startY + (index / 3) * (cell + gap), cell, cell);
            if (GUI.Button(b, number.ToString(), buttonStyle) && codeKnown && pinInput.Length < 4) pinInput += n.ToString();
        }
        if (GUI.Button(new Rect(startX, startY + 3f * (cell + gap), cell, 40f), "Sil", buttonStyle)) pinInput = string.Empty;
        if (GUI.Button(new Rect(startX + cell + gap, startY + 3f * (cell + gap), cell, 40f), "0", buttonStyle) && codeKnown && pinInput.Length < 4) pinInput += "0";
        if (GUI.Button(new Rect(startX + (cell + gap) * 2f, startY + 3f * (cell + gap), cell, 40f), "Aç", buttonStyle))
        {
            SubmitCabinetCode(pinInput);
        }
        if (GUI.Button(new Rect(box.x + 24f, box.y + height - 48f, width - 48f, 34f), "Kapat", buttonStyle)) pinOpen = false;
    }

    // ---- Notices (toasts) and the objective tracker, same look as the dialogue panel ----
    private enum NoticeKind { Info, Progress, NewQuest, Success }
    private struct Notice
    {
        public NoticeKind kind;
        public string title;
        public string text;
        public float duration;
    }

    private static readonly Color UiAmber = new Color32(0xFF, 0xC8, 0x57, 255);
    private static readonly Color UiSuccess = new Color32(0x5B, 0xD6, 0x8A, 255);

    private readonly Queue<Notice> noticeQueue = new Queue<Notice>();
    private Notice currentNotice;
    private bool hasNotice;
    private float noticeAge;
    private GUIStyle noticeTextStyle;
    private Texture2D dlgCheckTex;

    private bool AnyPanelOpen => dialogueOpen || pinOpen || puzzleOpen || containerOpen;

    // Plain one-line hint ("Sandık açıldı", "Bu eşya zaten envanterinde" ...).
    private void SetFeedback(string message)
    {
        PushNotice(NoticeKind.Info, "BİLGİ", message, 3f);
    }

    private void PushNotice(NoticeKind kind, string title, string text, float duration)
    {
        var level = FactoryInvestigationLevel.Instance;
        if (investigationOnly && level != null && level.UsesChapterOneNotebook)
        {
            if (kind == NoticeKind.Info) level.ShowToast(text, duration);
            else level.RecordNotebookNotice(title, text);
            return;
        }

        var notice = new Notice { kind = kind, title = title, text = text, duration = duration };
        if (hasNotice && currentNotice.kind == notice.kind && currentNotice.text == text) { noticeAge = 0f; return; }
        // A new hint replaces an old hint straight away; quest notices wait their turn.
        if (hasNotice && kind == NoticeKind.Info && currentNotice.kind == NoticeKind.Info)
        {
            currentNotice = notice;
            noticeAge = 0f;
            return;
        }
        noticeQueue.Enqueue(notice);
        while (noticeQueue.Count > 4) noticeQueue.Dequeue();
    }

    // Notices only count down while no panel covers the screen, so none is missed behind a dialogue.
    private void UpdateNotices()
    {
        if (AnyPanelOpen) return;
        if (!hasNotice && noticeQueue.Count > 0)
        {
            currentNotice = noticeQueue.Dequeue();
            hasNotice = true;
            noticeAge = 0f;
        }
        if (!hasNotice) return;
        noticeAge += Time.unscaledDeltaTime;
        if (noticeAge >= currentNotice.duration) hasNotice = false;
    }

    private static Color NoticeAccent(NoticeKind kind)
    {
        return kind == NoticeKind.NewQuest ? UiAmber : kind == NoticeKind.Success ? UiSuccess : UiAccent;
    }

    // Panel with a name tab on top (marker + title), like the dialogue box. `box` is the panel itself.
    private void DrawTitledPanel(Rect box, string title, Color accent, bool check)
    {
        GUI.Box(box, GUIContent.none, dlgPanelStyle);
        GUI.Box(new Rect(box.x + 6f, box.y + 6f, box.width - 12f, box.height - 12f), GUIContent.none, dlgInnerStyle);

        float tabWidth = dialogueNameStyle.CalcSize(new GUIContent(title)).x + (check ? 78f : 58f);
        Rect tab = new Rect(box.x + 24f, box.y - 34f, tabWidth, 38f);
        GUI.Box(tab, GUIContent.none, dlgTabStyle);
        Color previous = GUI.color;
        GUI.color = new Color(accent.r, accent.g, accent.b, previous.a);
        if (check) GUI.DrawTexture(new Rect(tab.x + 12f, tab.y + 8f, 18f, 18f), dlgCheckTex);
        else GUI.DrawTexture(new Rect(tab.x + 16f, tab.y + 13f, 8f, 8f), Texture2D.whiteTexture);
        GUI.color = previous;
        IndustrialUiArt.Label(new Rect(tab.x + (check ? 38f : 34f), tab.y, tabWidth - 40f, 34f), title, dialogueNameStyle);
    }

    private void DrawNotice()
    {
        if (!hasNotice || AnyPanelOpen) return;
        const float slideTime = 0.3f, fadeTime = 0.4f;
        float slide = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(noticeAge / slideTime));
        float fade = Mathf.Clamp01((currentNotice.duration - noticeAge) / fadeTime);

        float width = Mathf.Min(520f, Screen.width - 32f);
        float textHeight = noticeTextStyle.CalcHeight(new GUIContent(currentNotice.text), width - 44f);
        float height = Mathf.Max(60f, textHeight + 28f);
        Rect box = new Rect((Screen.width - width) * .5f, 56f - (1f - slide) * 90f, width, height);

        bool success = currentNotice.kind == NoticeKind.Success;
        Color accent = NoticeAccent(currentNotice.kind);
        GUI.color = new Color(1f, 1f, 1f, fade);
        DrawTitledPanel(box, currentNotice.title, accent, success);
        GUI.color = new Color(1f, 1f, 1f, fade);
        IndustrialUiArt.Label(new Rect(box.x + 22f, box.y + 14f, width - 44f, textHeight), currentNotice.text, noticeTextStyle);
        GUI.color = Color.white;
    }

    // Always-visible current objective, top right.
    private string CurrentObjective(out string detail)
    {
        detail = null;
        if (gateOpen) return null;
        if (!reportRequested) return "Vardiya teknisyeniyle konuş.";
        if (!reportDelivered)
            return inventory.Contains("Maintenance report")
                ? "Bakım raporunu teknisyene teslim et."
                : "Ofiste bakım raporunu bul.";
        int installed = 0;
        for (int i = 0; i < gearsInstalled.Length; i++) if (gearsInstalled[i]) installed++;
        detail = "Yerleştirilen çark: " + installed + "/3";
        return "Üç çarkı bul ve mekanizmayı çalıştır.";
    }

    private void DrawObjectiveTracker()
    {
        if (AnyPanelOpen) return;
        string objective = CurrentObjective(out string detail);
        if (objective == null) return;

        float width = Mathf.Min(330f, Screen.width - 32f);
        float textHeight = noticeTextStyle.CalcHeight(new GUIContent(objective), width - 44f);
        float detailHeight = detail != null ? 22f : 0f;
        Rect box = new Rect(Screen.width - width - 16f, 56f, width, textHeight + detailHeight + 28f);
        GUI.color = Color.white;
        DrawTitledPanel(box, "GÖREV", UiAmber, false);
        IndustrialUiArt.Label(new Rect(box.x + 22f, box.y + 14f, width - 44f, textHeight), objective, noticeTextStyle);
        if (detail != null)
        {
            GUI.color = new Color32(0x9A, 0xA6, 0xBA, 255);
            IndustrialUiArt.Label(new Rect(box.x + 22f, box.y + 14f + textHeight, width - 44f, 22f), detail, slotCaptionStyle2);
            GUI.color = Color.white;
        }
    }

    private void MakeNoticeStyles()
    {
        noticeTextStyle = new GUIStyle(GUI.skin.label) { fontSize = 18, wordWrap = true, normal = { textColor = UiText } };
        slotCaptionStyle2 = new GUIStyle(GUI.skin.label) { fontSize = 14, normal = { textColor = Color.white } };
        dlgCheckTex = CreateCheckTexture(32);
    }

    private GUIStyle slotCaptionStyle2;

    private static Texture2D CreateCheckTexture(int size)
    {
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            hideFlags = HideFlags.HideAndDontSave, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp
        };
        Vector2 a = new Vector2(size * 0.16f, size * 0.52f);
        Vector2 b = new Vector2(size * 0.42f, size * 0.26f);
        Vector2 c = new Vector2(size * 0.86f, size * 0.74f);
        float thickness = size * 0.075f;
        Color32[] pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
            float d = Mathf.Min(SegmentDistance(p, a, b), SegmentDistance(p, b, c));
            pixels[y * size + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(thickness - d + 0.5f));
        }
        texture.SetPixels32(pixels);
        texture.Apply();
        return texture;
    }

    private static float SegmentDistance(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 ab = b - a;
        float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
        return (p - (a + ab * t)).magnitude;
    }
}
