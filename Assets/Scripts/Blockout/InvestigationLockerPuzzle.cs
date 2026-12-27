using UnityEngine;

/// <summary>Physical four-wheel locker lock, using both discovered numbers.</summary>
public sealed class InvestigationLockerPuzzle : InvestigationPuzzlePanel
{
    private readonly int[] digits=new int[4];
    protected override string Heading=>"ORHAN'IN DOLABI / MEKANİK KİLİT";
    protected override string Instructions=>"Servis anahtarı koruyucu kapağı açtı. Dört metal çarkı döndürerek kota listesi ve buharlı aynadaki sayıları birleştir.";
    protected override string Hint=>"Kota kodu 0419. Ayna bunun üzerine 102 eklemeyi söylüyor.";
    protected override string SolvedText=>"Orhan'ın dolabından not defteri ve sevk formu alındı.";
    protected override void ResetPieces()=>System.Array.Clear(digits,0,digits.Length);
    public override void Open(FactoryInvestigationLevel level,FactoryAdventureSystem inventory)
    {
        if(!Solved&&!level.HasEvidence("service-key-copy")){inventory.ShowObservation(GetComponent<InvestigationSpot>(),"Kilidin koruma kapağının servis anahtarı kırılmış. Tornada bir kopya yapmalıyım.");return;}
        if(!Solved&&(!level.HasEvidence("quota-code")||!level.HasEvidence("mirror-code"))){inventory.ShowObservation(GetComponent<InvestigationSpot>(),"Dört haneli dolap şifresi gerekiyor. Kota panosunu ve buharla kaplanan duş aynasını incelemeliyim.");return;}
        base.Open(level,inventory);
    }
    private void Confirm()
    {
        int code=digits[0]*1000+digits[1]*100+digits[2]*10+digits[3];
        if(code!=521){feedback="Mandal açılmadı. İki ipucunu yeniden kontrol et.";PlayMechanicCue(MechanicCue.Click);return;}
        MarkSolved();var level=FactoryInvestigationLevel.Instance;var inventory=FactoryAdventureSystem.Instance;
        level.RecordEvidence("orhan-secret-notebook","Orhan'ın kayıp sevkiyat defteri","Günde 500 kasa üretiliyor. Şehre 120 kasa gidiyor; kalan 380 kasa Bölüm 0 – Merkez hattına yönlendiriliyor.");
        level.RecordEvidence("form-draft","Yarım kalmış Form 42-B","Orhan'ın revir sevk kâğıdı tamamlanmamış. Vardiya amirinin ıslak imzası ve mührü gerekiyor.");
        level.RecordEvidence("clue-2","Cinayet İpucu #2: İz silme ve kayıp sevkiyat","Duşta bulunan siyah eldiven ve ayak izleri, dış kapısı olmayan duşlarda birinin izini yıkadığını gösteriyor. Orhan kayıp sevkiyatın peşindeydi.");
        inventory.AddInvestigationDocument("Orhan'ın cep defteri");inventory.AddInvestigationDocument("Form 42-B taslağı");
        inventory.ShowObservation(GetComponent<InvestigationSpot>(),"500 kasa üretiliyor ama şehre 120 kasa gidiyor. Kalanı Bölüm 0'a aktarıyorlar. Orhan bunun peşindeymiş. Dolapta yarım kalmış bir Form 42-B de var.");
    }
    protected override bool DrawPuzzle(Rect area)
    {
        Rect panel=new Rect(area.x+10,area.y+8,area.width-20,area.height-16);ChapterPuzzleArt.Bed(panel);
        var light=ChapterPuzzleArt.Light(body,18);var ink=ChapterPuzzleArt.Ink(body,16,TextAnchor.MiddleCenter);
        IndustrialUiArt.Label(new Rect(panel.x+12,panel.y+9,panel.width-24,31),"KOTA 0419     /     AYNA +102",light);
        float width=Mathf.Min(100,(panel.width-70)/4f);float height=Mathf.Min(120,panel.height-138);float x0=panel.center.x-2*width;
        for(int i=0;i<4;i++)
        {
            Rect dial=new Rect(x0+i*width+4,panel.center.y-height/2,width-8,height);IndustrialUiArt.Fill(dial,ChapterPuzzleArt.Dark);ChapterPuzzleArt.Border(dial,ChapterPuzzleArt.Gold,3);
            IndustrialUiArt.Label(new Rect(dial.x,dial.y,dial.width,dial.height*.3f),""+((digits[i]+9)%10),light);
            Rect centre=new Rect(dial.x+4,dial.y+dial.height*.32f,dial.width-8,dial.height*.36f);IndustrialUiArt.Fill(centre,IndustrialUiArt.Parchment);IndustrialUiArt.Label(centre,""+digits[i],new GUIStyle(ink){fontSize=25});
            IndustrialUiArt.Label(new Rect(dial.x,dial.y+dial.height*.7f,dial.width,dial.height*.3f),""+((digits[i]+1)%10),light);
            if(GUI.Button(new Rect(dial.x,dial.y,dial.width,dial.height*.5f),GUIContent.none,GUIStyle.none)){digits[i]=(digits[i]+9)%10;PlayMechanicCue(MechanicCue.Click);}
            if(GUI.Button(new Rect(dial.x,dial.center.y,dial.width,dial.height*.5f),GUIContent.none,GUIStyle.none)){digits[i]=(digits[i]+1)%10;PlayMechanicCue(MechanicCue.Click);}
        }
        if(ChapterPuzzleArt.Key(new Rect(panel.center.x-95,panel.yMax-48,190,36),"MANDALI ÇEK",light)){Confirm();if(Solved)return false;}
        return true;
    }
}
