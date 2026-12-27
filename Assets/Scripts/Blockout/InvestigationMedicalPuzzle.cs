using UnityEngine;
using Stage = ToonPuzzleStage;

/// <summary>Mark the three falsified statements and match each to an acquired physical exhibit.</summary>
public sealed class InvestigationMedicalPuzzle : ToonPuzzlePanel
{
    private static readonly string[] Claims =
    {
        "22:15 — ÇALIŞAN BANDA KAPILMA / YÜKSEK VOLTAJ",
        "VÜCUTTA ELEKTRİK YANIĞI TESPİT EDİLDİ",
        "TIRNAK ALTLARINDA STANDART BESİN YAĞI"
    };
    private static readonly string[] Exhibits = { "Sayaç logu\n22:11'de bant durdu.", "Kenar notu\nYanık yok, ensede darbe.", "Siyah lekeli eldiven\nTuzlu, siyah kalıntı." };
    private readonly bool[] marked = new bool[3];
    private int selected = -1;
    private bool noteRead;
    protected override string Heading => "REVİR / FORM 42-B MUAYENE DOSYASI";
    protected override string Instructions => "Kırmızı kalemle rapordaki şüpheli ifadeyi işaretle, sonra sağdaki kanıtlardan karşılığını seç. Kenar notunu da incele.";
    protected override string Hint => "Ölüm saatini sayaçla, yanık iddiasını küçük el yazısı notla, kalıntıyı eldivenle karşılaştır.";
    protected override string SolvedText => "Gerçek muayene notu ve kırık kart defterimde.";
    protected override void ResetPieces(){System.Array.Clear(marked,0,marked.Length);selected=-1;}
    public override void Open(FactoryInvestigationLevel level,FactoryAdventureSystem inventory)
    {
        if(!Solved)level.RecordEvidence("nermin-met","Nermin'in istediği belge","Islak imzalı ve mühürlü Form 42-B olmadan Orhan'ın dosyası açılamıyor.");
        if(!Solved && !level.HasEvidence("form-stamped"))
        {
            inventory.ShowObservation(GetComponent<InvestigationSpot>(),"Form 42-B olmadan ne ölüye ne diriye bakarım. Vardiya amirinin ıslak imzalı, mühürlü sevk formu nerede?");
            return;
        }
        if(!Solved&&(!level.HasEvidence("machine-log")||!level.HasEvidence("black-glove")))
        {inventory.ShowObservation(GetComponent<InvestigationSpot>(),"Dosya hazır. Sayaç kaydını ve olay gecesinden kalan fiziksel kanıtı getirdiğinde inceleyebiliriz.");return;}
        base.Open(level,inventory);
    }
    private void Match(int exhibit)
    {
        if(selected<0){feedback="Önce rapordaki bir ifadeyi kırmızı kalemle işaretle.";return;}
        if(exhibit==1&&!noteRead){feedback="Kenar notunu önce rapor üzerinde incele.";return;}
        if(exhibit!=selected){feedback="Bu kanıt seçili ifadeyi çürütmüyor.";PlayMechanicCue(MechanicCue.Click);return;}
        marked[selected]=true;selected=-1;feedback="ÇELİŞKİ — kanıt dosyaya eklendi.";PlayMechanicCue(MechanicCue.Click);
        if(!marked[0]||!marked[1]||!marked[2])return;
        Settle("Üç çelişki de kanıtlandı.",Finish);
    }
    private void Finish()
    {
        MarkSolved();var level=FactoryInvestigationLevel.Instance;var inventory=FactoryAdventureSystem.Instance;
        level.RecordEvidence("true-medical-note","İmzalanmamış gerçek muayene notu","Elektrik yanığı yok. Ensede sert darbeye bağlı ölüm. Nermin üst yönetimden sahte kaza raporu yazma emri aldığını itiraf etti.");
        level.RecordEvidence("clue-3","Cinayet İpucu #3: Gerçek ölüm nedeni","Orhan kasten darbe ile öldürüldü. Üst kat ölüm raporunu örtbas ettirdi.");
        level.RecordEvidence("broken-access-card","Kırık üst kat erişim kartı","Orhan'ın tulumundan düşen kartın bakır bağlantıları kopuk. Atölyede onarılabilir.");
        inventory.AddInvestigationDocument("Gerçek muayene notu");inventory.AddInvestigationDocument("Kırık erişim kartı");
        inventory.ShowObservation(GetComponent<InvestigationSpot>(),"Bana yukarıdan kaza raporu yazmamı emrettiler. Korktum.\n\nOrhan'ı getirdiklerinde tulumundan kırık bir kart düştü. Onu ve gerçek muayene notunu al. Kimseye benden aldığını söyleme.");
    }
    // ---- Examination desk model ----------------------------------------------
    private static readonly Vector3[] Rows = { new Vector3(-1.85f, .68f, -.16f), new Vector3(-1.85f, .02f, -.16f), new Vector3(-1.85f, -1.04f, -.16f) };
    private static readonly Vector3 MarginNote = new Vector3(-1.85f, -.45f, -.16f);
    private readonly Transform[] circles = new Transform[3], pins = new Transform[3], cards = new Transform[3];
    private Transform pencil;

    private static Vector3 Card(int i) => new Vector3(2.35f, 1.06f - i * 1.06f, -.1f);

    private protected override void Build()
    {
        Backdrop(Stage.Wood, Stage.DarkWood);
        stage.Add("Clipboard", ToonMesh.Box(new Vector3(4.35f, 3.35f, .08f), .05f), Stage.DarkWood, new Vector3(-1.85f, -.02f, -.05f), ink: .022f, shadowZ: 0);
        stage.Add("Report", ToonMesh.Box(new Vector3(4.05f, 3.05f, .03f), .006f), Stage.Cream, new Vector3(-1.85f, -.08f, -.12f), ink: .01f);
        stage.Add("Clip", ToonMesh.Box(new Vector3(1.2f, .24f, .16f), .05f), Stage.Steel, new Vector3(-1.85f, 1.54f, -.2f));
        Caption(new Vector3(-1.85f, 1.20f, -.14f), 3.8f, .3f, .19f, () => "MUAYENE RAPORU · ORHAN");
        for (int i = 0; i < 3; i++)
        {
            int row = i;
            stage.Add("Rule", ToonMesh.Box(new Vector3(3.7f, .014f, .004f), .001f), Stage.Dull, new Vector3(-1.85f, i == 0 ? .98f : i == 1 ? .36f : -.72f, -.14f), ink: 0);
            Caption(Rows[i], 3.5f, .5f, .155f, () => Claims[row]);
            circles[i] = stage.Add("Red circle", Ellipse(1.9f, .30f), Stage.Red, Rows[i] + Vector3.back * .03f, ink: 0, smooth: true);

            Vector3 at = Card(i);
            cards[i] = stage.Add("Exhibit", ToonMesh.Box(new Vector3(3.1f, .94f, .03f), .008f), Stage.Cream, at, null, Quaternion.Euler(0, 0, i == 1 ? 1f : -1f), .014f, 0);
            pins[i] = stage.Add("Pin", ToonMesh.Sphere(.075f), Stage.Red, at + new Vector3(0, .38f, -.08f), ink: .012f);
            Caption(at + new Vector3(.42f, -.05f, -.02f), 2.1f, .85f, .16f, () => row == 1 && !noteRead ? "Kenar notu\nÖnce belgeyi incele." : Exhibits[row]);
        }
        Vector3 prop = Card(0) + new Vector3(-1.08f, -.02f, -.14f);
        stage.Add("Counter", ToonMesh.Box(new Vector3(.62f, .5f, .22f), .05f), Stage.Black, prop);
        stage.Add("Display", ToonMesh.Box(new Vector3(.48f, .2f, .03f), .01f), Stage.Amber, prop + new Vector3(0, .06f, -.12f), ink: .008f);
        Caption(prop + new Vector3(0, .06f, -.14f), .6f, .2f, .15f, () => "22:11");
        prop = Card(1) + new Vector3(-1.08f, -.02f, -.06f);
        stage.Add("Scrap", ToonMesh.Box(new Vector3(.52f, .58f, .02f), .004f), Stage.Yellow, prop, null, Quaternion.Euler(0, 0, 6), .012f);
        for (int i = 0; i < 3; i++)
            stage.Add("Writing", ToonMesh.Box(new Vector3(i == 2 ? .22f : .36f, .025f, .004f), .001f), Stage.Ink, prop + new Vector3(i == 2 ? -.07f : 0, .13f - i * .12f, -.014f), null, Quaternion.Euler(0, 0, 6), 0);
        prop = Card(2) + new Vector3(-1.08f, -.1f, -.12f);
        stage.Add("Palm", ToonMesh.Box(new Vector3(.36f, .34f, .14f), .06f), Stage.Black, prop);
        for (int i = 0; i < 4; i++)
            stage.Add("Finger", ToonMesh.Box(new Vector3(.085f, .27f, .1f), .035f), Stage.Black, prop + new Vector3(-.135f + i * .09f, .26f + (i == 1 || i == 2 ? .04f : 0), 0), null, Quaternion.Euler(0, 0, 6 - i * 4), .012f);
        stage.Add("Thumb", ToonMesh.Box(new Vector3(.09f, .24f, .1f), .035f), Stage.Black, prop + new Vector3(.24f, .05f, 0), null, Quaternion.Euler(0, 0, -38), .012f);
        stage.Add("Cuff", ToonMesh.Box(new Vector3(.40f, .1f, .16f), .03f), Stage.Dull, prop + Vector3.down * .2f, ink: .012f);

        pencil = stage.Group("Red pencil", Vector3.zero);
        Transform body = stage.Group("Pencil body", Vector3.zero, pencil);
        body.localRotation = Quaternion.FromToRotation(Vector3.back, new Vector3(.55f, .7f, -.7f).normalized);
        stage.Add("Lead", ToonMesh.Lathe(16, new Vector2(.055f, -.2f), new Vector2(.004f, 0)), Stage.Cream, Vector3.zero, body, ink: .01f);
        stage.Add("Shaft", ToonMesh.Disc(.06f, .85f, .01f, 6), Stage.Red, Vector3.back * .62f, body, ink: .014f);
        stage.Add("Ferrule", ToonMesh.Disc(.065f, .1f, .01f, 20), Stage.Brass, Vector3.back * 1.08f, body, ink: .01f);
        pencil.gameObject.SetActive(false);
    }

    private static Mesh Ellipse(float width, float height)
    {
        var points = new Vector3[48];
        for (int i = 0; i < points.Length; i++)
        {
            float a = i * Mathf.PI * 2f / points.Length;
            // A slight wobble keeps it hand drawn.
            points[i] = new Vector3(Mathf.Cos(a) * (width + Mathf.Sin(a * 3f) * .02f), Mathf.Sin(a) * (height + Mathf.Cos(a * 2f) * .02f), 0);
        }
        return ToonMesh.Tube(points, .017f, true);
    }

    private protected override void Animate(float dt)
    {
        for (int i = 0; i < 3; i++)
        {
            bool shown = selected == i || marked[i];
            if (circles[i].gameObject.activeSelf != shown) circles[i].gameObject.SetActive(shown);
            stage.Repaint(pins[i], marked[i] ? Stage.Green : Stage.Red);
        }
        bool holding = selected >= 0 && PointerInside;
        if (pencil.gameObject.activeSelf != holding) pencil.gameObject.SetActive(holding);
        if (holding) pencil.localPosition = stage.Unproject(Pointer, -.3f);
    }

    private protected override void Interact()
    {
        if (Event.current.type == EventType.Repaint)
        {
            Write(MarginNote, 3.6f, .3f, .17f, "el yazısı: yanık izi yok, ensede sert darbe", font: IndustrialUiArt.Handwritten);
            for (int i = 0; i < 3; i++) if (marked[i]) Write(Card(i) + new Vector3(.95f, .33f, -.03f), 1.1f, .2f, .13f, "ÇELİŞKİ");
        }
        if (ClickedAt(MarginNote, new Vector2(3.8f, .32f)))
        {
            noteRead = true;
            FactoryInvestigationLevel.Instance.RecordEvidence("medic-margin-note", "Raporun kenar notu", "Yanık izi yok, ensede sert darbe.");
            feedback = "Kenar notu okunup kanıt kartına eklendi.";
            PlayMechanicCue(MechanicCue.Click);
        }
        for (int i = 0; i < 3; i++)
        {
            if (!marked[i] && ClickedAt(Rows[i], new Vector2(3.9f, .58f))) { selected = i; PlayMechanicCue(MechanicCue.Click); }
            if (!marked[i] && ClickedAt(Card(i), new Vector2(3.1f, .94f))) Match(i);
        }
    }
}
