using UnityEngine;

/// <summary>Mark the three falsified statements and match each to an acquired physical exhibit.</summary>
public sealed class InvestigationMedicalPuzzle : InvestigationPuzzlePanel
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
        MarkSolved();var level=FactoryInvestigationLevel.Instance;var inventory=FactoryAdventureSystem.Instance;
        level.RecordEvidence("true-medical-note","İmzalanmamış gerçek muayene notu","Elektrik yanığı yok. Ensede sert darbeye bağlı ölüm. Nermin üst yönetimden sahte kaza raporu yazma emri aldığını itiraf etti.");
        level.RecordEvidence("clue-3","Cinayet İpucu #3: Gerçek ölüm nedeni","Orhan kasten darbe ile öldürüldü. Üst kat ölüm raporunu örtbas ettirdi.");
        level.RecordEvidence("broken-access-card","Kırık üst kat erişim kartı","Orhan'ın tulumundan düşen kartın bakır bağlantıları kopuk. Atölyede onarılabilir.");
        inventory.AddInvestigationDocument("Gerçek muayene notu");inventory.AddInvestigationDocument("Kırık erişim kartı");
        inventory.ShowObservation(GetComponent<InvestigationSpot>(),"Bana yukarıdan kaza raporu yazmamı emrettiler. Korktum.\n\nOrhan'ı getirdiklerinde tulumundan kırık bir kart düştü. Onu ve gerçek muayene notunu al. Kimseye benden aldığını söyleme.");
    }
    protected override bool DrawPuzzle(Rect area)
    {
        var ink=ChapterPuzzleArt.Ink(body,15);var small=ChapterPuzzleArt.Ink(body,12);var centre=ChapterPuzzleArt.Ink(body,14,TextAnchor.MiddleCenter);
        Rect report=new Rect(area.x+3,area.y+4,area.width*.58f,area.height-8); Rect evidence=new Rect(report.xMax+13,report.y,area.xMax-report.xMax-17,report.height);
        ChapterPuzzleArt.Paper(report);ChapterPuzzleArt.Bed(evidence);
        IndustrialUiArt.Label(new Rect(report.x+14,report.y+9,report.width-28,30),"MUAYENE RAPORU / ORHAN",centre);
        float row=(report.height-54)/3f;
        for(int i=0;i<3;i++)
        {
            Rect r=new Rect(report.x+12,report.y+41+i*row,report.width-24,row-5);
            IndustrialUiArt.Fill(new Rect(r.x,r.yMax-2,r.width,1),new Color32(141,111,73,150));
            IndustrialUiArt.Label(new Rect(r.x+4,r.y+3,r.width-10,i==1?r.height-31:r.height-8),Claims[i],ink);
            if(selected==i||marked[i])ChapterPuzzleArt.CircleMark(new Rect(r.x+1,r.y+1,r.width-5,i==1?r.height-30:r.height-5),ChapterPuzzleArt.Red);
            if(marked[i])IndustrialUiArt.Label(new Rect(r.xMax-104,r.yMax-23,103,21),"✓ ÇELİŞKİ",new GUIStyle(small){normal={textColor=ChapterPuzzleArt.Red}});
            Rect claimHit=new Rect(r.x,r.y,r.width,i==1?r.height-29:r.height);
            if(!marked[i]&&GUI.Button(claimHit,GUIContent.none,GUIStyle.none))selected=i;
            if(i==1)
            {
                Rect note=new Rect(r.x+3,r.yMax-29,r.width-8,26);
                IndustrialUiArt.Label(note,"el yazısı: yanık izi yok, ensede sert darbe",new GUIStyle(small){font=IndustrialUiArt.Handwritten,normal={textColor=new Color32(72,66,54,255)}});
                if(GUI.Button(note,GUIContent.none,GUIStyle.none))
                {
                    noteRead=true;FactoryInvestigationLevel.Instance.RecordEvidence("medic-margin-note","Raporun kenar notu","Yanık izi yok, ensede sert darbe.");feedback="Kenar notu okunup kanıt kartına eklendi.";
                }
            }
        }
        IndustrialUiArt.Label(new Rect(evidence.x+9,evidence.y+9,evidence.width-18,26),"İĞNELENMİŞ DELİLLER",ChapterPuzzleArt.Light(body,13));
        float cardH=(evidence.height-47)/3f;
        for(int i=0;i<3;i++)
        {
            Rect card=new Rect(evidence.x+10,evidence.y+40+i*cardH,evidence.width-20,cardH-7);ChapterPuzzleArt.Paper(card);
            IndustrialPuzzleUi.Disc(new Vector2(card.center.x,card.y+5),4,ChapterPuzzleArt.Red);
            IndustrialUiArt.Label(new Rect(card.x+9,card.y+11,card.width-18,card.height-14),i==1&&!noteRead?"Kenar notu\nÖnce belgeyi incele.":Exhibits[i],ink);
            if(marked[i])ChapterPuzzleArt.Border(card,ChapterPuzzleArt.Green,2);
            if(GUI.Button(card,GUIContent.none,GUIStyle.none)){Match(i);if(Solved)return false;}
        }
        if(selected>=0)
        {
            Vector2 p=Event.current.mousePosition;IndustrialPuzzleUi.Line(p,p+new Vector2(13,-23),5,ChapterPuzzleArt.Red);
            IndustrialPuzzleUi.Line(p,p+new Vector2(2,-4),2,ChapterPuzzleArt.Dark);
        }
        return true;
    }
}
