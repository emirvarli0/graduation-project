using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

/// <summary>Work-order investigation used by the Sessizliğin Çarkları ground-floor mission.</summary>
public sealed class FactoryMaintenanceInvestigation : MonoBehaviour
{
    public enum Action { None, WorkOrder, Serial, Incident, Registry, StationMatch, Archive, ArchiveMatch, Repair, WrongStation, TechnicalGate, TechnicalArrival, Worker, Supervisor }
    private enum Page { None, Station, Archive, Repair, Complete }
    public FactoryInvestigationLevel level;
    public FactoryAdventureSystem inventory;
    public GameObject gateLeaf;
    public NavMeshLink gateLink;
    public Transform upperDestination;
    public Renderer statusLamp;
    public Material runningMaterial;
    public Transform runningRoller;
    public Vector3 runningAxis = Vector3.up;
    public TextMesh lineStatus;
    public TextMesh gateStatus;
    public Light runningLight;
    private Page page;
    private string feedback = "";
    private GUIStyle heading, body, button, small, warning;
    private Texture2D panel, buttonFill, buttonHover, buttonDown;
    public bool StationConfirmed { get; private set; }
    public bool ApprovalConfirmed { get; private set; }
    public bool WorkCompleted { get; private set; }
    public bool Arrived { get; private set; }
    /// <summary>The stair to the upper floor. The repaired access card or the closed work order opens it.</summary>
    public bool AccessOpen { get; private set; }
    public bool PanelOpen => page != Page.None;
    public bool HasOrder => level.HasEvidence("work-order");
    public string Objective => Arrived ? "Teknik denetim B-17: değişiklik emrinin sahibini bul." : WorkCompleted ? "Onay kaydınla teknik kata çık." : ApprovalConfirmed ? "P-03'e dön; güvenli bakım işlemini tamamla." : StationConfirmed ? "Arşivde sonradan değiştirilen kaydı ve onayı eşleştir." : level.HasEvidence("physical-serial") && level.HasEvidence("incident-form") ? "Kontrol odasında seri numarasını istasyonla eşleştir." : HasOrder ? "Şeritli olay yerine gir; seri numarası ve olay formunu incele." : "Bakım atölyesine git, vardiya iş emrini al.";

    private void Start()
    {
        if (gateLink != null) gateLink.activated = false;
        if (gateLeaf != null) gateLeaf.SetActive(true);
        if (runningLight != null) runningLight.enabled = false;
        if (!level.UsesChapterOneNotebook) level.ShowToast("Vardiya başladı. Bakım atölyesinde iş emrin hazır.", 6);
    }

    public void Interact(InvestigationSpot spot)
    {
        CloseChoice();
        switch (spot.maintenanceAction)
        {
            case Action.WorkOrder:
                Record(spot); inventory.AddInvestigationDocument("İş emri");
                inventory.ShowObservation(spot, spot.description); break;
            case Action.Serial:
            case Action.Incident:
            case Action.Registry:
            case Action.Archive:
                Record(spot); Observe(spot.title, spot.description); break;
            case Action.StationMatch:
                if (!HasOrder || !level.HasEvidence("physical-serial") || !level.HasEvidence("incident-form") || !level.HasEvidence("machine-register"))
                    Observe("İstasyon karşılaştırması", "İş emrini, olay yerindeki seri numarasını, olay formunu ve makine sicilini önce incelemeliyim.");
                else if (StationConfirmed) Observe("İstasyon karşılaştırması", "P-03 doğrulandı. Şimdi arşivde revizyon kaydını incelemeliyim.");
                else Open(Page.Station);
                break;
            case Action.ArchiveMatch:
                if (!StationConfirmed || !level.HasEvidence("revision-log")) Observe("Arşiv karşılaştırması", "Önce kontrol odasında istasyonu belirlemeli ve arşivdeki revizyon defterini okumalıyım.");
                else if (ApprovalConfirmed) Observe("Arşiv karşılaştırması", "22.26, teknik denetim B-17. Onay kaydı yanımda. P-03'e dönmeliyim.");
                else Open(Page.Archive);
                break;
            case Action.Repair:
                if (WorkCompleted) Observe("P-03", "Hat güvenli test durumunda, iş emri kapalı. Teknik kata geçebilirim.");
                else if (!ApprovalConfirmed) Observe("P-03", "İstasyonu ve değiştirilen kaydı doğrulamadan bakım emrini kapatamam. Önce kontrol ve arşiv kayıtlarını karşılaştırmalıyım.");
                else Open(Page.Repair);
                break;
            case Action.WrongStation:
                Observe(spot.title, spot.description + " Bu istasyonda bakım yapmam için doğrulanmış iş emri yok."); break;
            case Action.TechnicalGate:
                if (!AccessOpen) Observe("Teknik kat / erişim kapalı", level.UsesChapterOneNotebook
                    ? "Merdiven kilitli. Üst kat erişim kartı olmadan geçemem." : "Vardiya iş emri kapatılınca geçiş yetkisi açılacak.");
                else if (!level.player.WalkTo(upperDestination.position)) Observe("Teknik kat", "Geçişte açık bir yol bulunamadı.");
                break;
            case Action.TechnicalArrival:
                if (AccessOpen && Arrived && level.UsesChapterOneNotebook) Observe(spot.title, ArrivalText);
                else if (AccessOpen) ShowArrival();
                break;
            case Action.Worker:
                var identity = spot.GetComponent<InvestigationNpcIdentity>();
                if (level.UsesChapterOneNotebook && identity != null && identity.StableId == "NPC_MEDIC" && !HasOrder)
                {
                    inventory.ShowObservation(spot, "Ben Hemşire Nermin. Revir kayıtlarını şirketin prosedürlerine göre tutuyorum.");
                    break;
                }
                inventory.ShowObservation(spot, HasOrder ? "Gece vardiyasında P-03 durdu. Saat 22.10'da alarm verildi. Ardından bize kaza olduğunu söylediler.\n\nÖlen arkadaşımızın dolabı hâlâ boşaltılmadı." : "Yeni vardiyaya mı geldin? Teknisyen iş emrini bakım atölyesinde bekletiyor.", true);
                break;
            case Action.Supervisor:
                inventory.ShowObservation(spot, ApprovalConfirmed ? "Bu onay teknik denetimden gelmiş. Vardiya emrini kapatıp teknik kata çık. B-17 kaydını orada sorgulayabilirsin." : "Hat durduğu için iş yetişmiyor. İş emrinin gerisi teknik denetimin kayıtlarında.\n\nOlay yerindeki kayıtları dikkatle oku.", true);
                break;
            default: Record(spot); inventory.ShowObservation(spot, spot.description); break;
        }
    }

    private void Record(InvestigationSpot spot) => level.RecordEvidence(spot.evidenceId, spot.title, spot.description);
    private void Observe(string title, string text, bool playerSpeaking = true) => inventory.ShowObservation(title, text, playerSpeaking);
    private void Open(Page next) { inventory.ClosePanels(); page = next; feedback = ""; level.player.Stop(); }
    public void CloseChoice() { if (page != Page.Complete) { page = Page.None; feedback = ""; } }

    // Called by the same on-screen buttons and play-mode validation.
    public bool SubmitStation(string station)
    {
        if (page != Page.Station || !HasOrder || !level.HasEvidence("physical-serial") || !level.HasEvidence("incident-form") || !level.HasEvidence("machine-register")) return false;
        if (station != "P-03")
        {
            feedback = station == "P-02" ? "Seri uyuşmuyor. P-02'nin parçası DS-29; olay yerinde DS-18 okunuyor." : "Seri uyuşmuyor. P-04'ün parçası DS-52; olay yerinde DS-18 okunuyor.";
            return false;
        }
        StationConfirmed = true; CloseChoice();
        level.RecordEvidence("station-confirmed", "İstasyon eşleşmesi", "Sahadaki DS-18 seri numarası P-03 ile eşleşiyor. İş emrinde bu parçanın DS-47 ile değiştirildiği yazıyor; yapılan işlem kaydı doğru değil.");
        Observe("İstasyon doğrulandı", "DS-18 yalnızca P-03'e ait. Değişim yazılmış ama eski parça hâlâ üzerinde.\n\nArşivde bakım formunun revizyonunu incelemeliyim."); return true;
    }

    public bool SubmitRevision(int row)
    {
        if (page != Page.Archive || !StationConfirmed || !level.HasEvidence("revision-log")) return false;
        if (row != 1)
        {
            feedback = row == 0 ? "Saat uyuşmuyor. 21.45, olay saati 22.10'dan önce." : "İstasyon uyuşmuyor. 22.40 kaydı P-04'e ait.";
            return false;
        }
        ApprovalConfirmed = true; CloseChoice();
        inventory.AddInvestigationDocument("Onay B-17");
        level.RecordEvidence("approval-confirmed", "Teknik denetim onayı B-17", "P-03 bakım formu 22.26'da, 22.10'daki ölümden sonra değiştirildi. Onay birimi teknik denetim, imza kodu B-17. Değişikliği yapan kişinin kimliği üst katta araştırılmalı.");
        Observe("Onay kaydı alındı", "Kayıt ölümden 16 dakika sonra değiştirilmiş. Onay teknik denetim B-17 koduyla verilmiş.\n\nBelgeyi yanımda götürmeliyim. Önce P-03'ün güvenli bakımını tamamlayacağım."); return true;
    }

    public bool CompleteMaintenance()
    {
        if (page != Page.Repair || !ApprovalConfirmed || !StationConfirmed || WorkCompleted) return false;
        WorkCompleted = true; CloseChoice();
        if (statusLamp != null) statusLamp.sharedMaterial = runningMaterial;
        if (runningLight != null) runningLight.enabled = true;
        if (lineStatus != null) { lineStatus.text = "P-03 / TEST HAZIR"; lineStatus.color = new Color(.45f, 1f, .65f); }
        OpenAccess();
        inventory.AddInvestigationDocument("Teknik kat yetkisi");
        level.RecordEvidence("order-closed", "İş emri kapandı", "P-03'te sıkışma giderildi, muhafaza ve emniyet kontrolü yapıldı, hat kontrollü test durumuna alındı. Teknik kata vardiya erişimi açıldı.");
        Observe("Vardiya tamamlandı", "Sıkışmayı giderdim. Koruyucu düzenek kontrol edildi; hat test için hazır. İş emri kapandı.\n\nTeknik kat açık. B-17 onayının sahibini bulmak için oraya çıkmalıyım."); return true;
    }

    public void OpenAccess()
    {
        AccessOpen = true;
        if (gateLeaf != null) gateLeaf.SetActive(false);
        if (gateLink != null) gateLink.activated = true;
        if (gateStatus != null) { gateStatus.text = "TEKNİK KAT / AÇIK"; gateStatus.color = new Color(.45f, 1f, .65f); }
    }

    private const string ArrivalText = "Üst kattayım. Nermin'i susturan emir buradan inmişti.\n\nOrhan'ın kayıp 380 kasasının izi de burada sürüyor olmalı. Bundan sonrası Bölüm 2: Kayıtların Ardındaki Üretim.";

    private void Update()
    {
        if (InvestigationInput.EscapePressed) CloseChoice();
        if (WorkCompleted && runningRoller != null) runningRoller.Rotate(runningAxis.sqrMagnitude > .01f ? runningAxis.normalized : Vector3.up, 65 * Time.deltaTime, Space.Self);
        if (AccessOpen && !Arrived && upperDestination != null && Vector3.Distance(level.player.transform.position, upperDestination.position) < 1.4f) ShowArrival();
    }

    private void ShowArrival()
    {
        if (Arrived) return;
        Arrived = true; inventory.ClosePanels(); level.player.Stop();
        if (!level.UsesChapterOneNotebook) { page = Page.Complete; return; }
        level.RecordEvidence("upper-floor-reached", "Üst kata çıkıldı", "Onarılan kart merdiveni açtı. Ölüm raporunu değiştirten emrin geldiği kattayım.");
        Observe("Üst kat", ArrivalText);
    }

    private void Styles()
    {
        if (heading != null) return;
        panel = Solid(new Color(.04f,.075f,.085f,.97f));
        buttonFill = Solid(new Color(.15f,.22f,.23f)); buttonHover = Solid(new Color(.24f,.35f,.34f)); buttonDown = Solid(new Color(.40f,.32f,.20f));
        heading = new GUIStyle(GUI.skin.label) { fontSize = 24, fontStyle = FontStyle.Bold, wordWrap = true, normal = { textColor = new Color(.96f,.78f,.46f) } };
        body = new GUIStyle(GUI.skin.label) { fontSize = 17, wordWrap = true, normal = { textColor = new Color(.91f,.89f,.81f) } };
        small = new GUIStyle(body) { fontSize = 14 };
        button = new GUIStyle(GUI.skin.button) { fontSize = 17, wordWrap = true, alignment = TextAnchor.MiddleLeft, padding = new RectOffset(16,16,8,8) };
        button.normal.background=buttonFill;button.hover.background=buttonHover;button.active.background=buttonDown;button.normal.textColor=body.normal.textColor;button.hover.textColor=Color.white;button.active.textColor=Color.white;
        warning = new GUIStyle(body) { normal = { textColor = new Color(1f,.66f,.43f) } };
    }

    private static Texture2D Solid(Color color)
    {
        var texture=new Texture2D(1,1);texture.SetPixel(0,0,color);texture.Apply();return texture;
    }

    private void OnGUI()
    {
        if (FactoryInvestigationLevel.Instance != null && FactoryInvestigationLevel.Instance.ChapterMenu != null && FactoryInvestigationLevel.Instance.ChapterMenu.BlocksGame) return;
        Styles();
        if (page == Page.None)
        {
            if (!level.UsesChapterOneNotebook && !FactoryAdventureSystem.PanelOpen && !level.PanelOpen)
            {
                Rect hud = new Rect(Screen.width - 310, 8, 300, 100);
                GUI.DrawTexture(hud, panel); IndustrialUiArt.Label(new Rect(hud.x+10,hud.y+5,280,22), "VARDİYA / " + (WorkCompleted ? "TAMAMLANDI" : "İŞ EMRİ"), small);
                IndustrialUiArt.Label(new Rect(hud.x+10,hud.y+28,280,67), Objective, body);
            }
            return;
        }
        float w = Mathf.Min(page==Page.Complete ? 740 : 820, Screen.width-40), h = Mathf.Min(page==Page.Complete ? 300 : 500, Screen.height-36);
        Rect r = new Rect((Screen.width-w)/2,page==Page.Complete ? Screen.height-h-40 : (Screen.height-h)/2,w,h);
        GUI.DrawTexture(r,panel);
        float x=r.x+24, y=r.y+18, width=r.width-48;
        string title = page == Page.Station ? "KONTROL / MAKİNE SİCİLİ" : page == Page.Archive ? "ARŞİV / REVİZYON KARŞILAŞTIRMASI" : page == Page.Repair ? "P-03 / BAKIM İŞ EMRİ" : "SESSİZLİĞİN ÇARKLARI";
        IndustrialUiArt.Label(new Rect(x,y,width,42), title, heading);
        string context = page == Page.Station ? "Olay yerinde DS-18 okundu. İş emri yeni parça DS-47 diyor. Hangi istasyon eski seri numarasıyla eşleşiyor?" : page == Page.Archive ? "Olay 22.10'da P-03'te gerçekleşti. Hangi revizyon olaydan sonra aynı istasyonun bakım formunu değiştirdi?" : page == Page.Repair ? "P-03 doğrulandı. B-17 onay kaydı envanterde. Sıkışmayı gider, muhafazayı kontrol et ve iş emrini güvenli test durumunda kapat." : "ÜRETİM KATI TAMAMLANDI\n\nTeknik denetim B-17 onayı ölümden sonra verilmiş. Yeni hedef: kaydı değiştiren kişiyi veya birimi belirle. Sonraki aşamada yönetimin verdiği değişiklik emrinin izini sür.";
        IndustrialUiArt.Label(new Rect(x,y+55,width,page == Page.Complete ? h-110 : 90),context,body);
        float optionY=y+150;
        if (page == Page.Station)
        {
            if (GUI.Button(new Rect(x,optionY,width,48),"P-02   /   DS-29   /   Kesim",button)) SubmitStation("P-02");
            if (GUI.Button(new Rect(x,optionY+56,width,48),"P-03   /   DS-18   /   Pres",button)) SubmitStation("P-03");
            if (GUI.Button(new Rect(x,optionY+112,width,48),"P-04   /   DS-52   /   Torna",button)) SubmitStation("P-04");
        }
        else if (page == Page.Archive)
        {
            if (GUI.Button(new Rect(x,optionY,width,48),"21.45  /  P-03  /  Rutin kontrol  /  Bakım A-04",button)) SubmitRevision(0);
            if (GUI.Button(new Rect(x,optionY+56,width,48),"22.26  /  P-03  /  Parça değişimi  /  Teknik denetim B-17",button)) SubmitRevision(1);
            if (GUI.Button(new Rect(x,optionY+112,width,48),"22.40  /  P-04  /  Yağlama  /  Bakım A-08",button)) SubmitRevision(2);
        }
        else if (page == Page.Repair)
        {
            if (GUI.Button(new Rect(x,optionY,width,58),"Bakımı uygula ve iş emrini kapat",button)) CompleteMaintenance();
        }
        else if (page == Page.Complete)
        {
            if (GUI.Button(new Rect(x,r.yMax-70,width,46),"Yeniden başlat",button)) SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
        if (page != Page.None && page != Page.Complete)
        {
            IndustrialUiArt.Label(new Rect(x, r.yMax-115,width,65),feedback,warning);
            if (GUI.Button(new Rect(x,r.yMax-46,190,34),"Geri / tekrar incele",button)) CloseChoice();
        }
    }

    private void OnDestroy() { foreach(var texture in new[]{panel,buttonFill,buttonHover,buttonDown}) if(texture!=null) Destroy(texture); }
}
