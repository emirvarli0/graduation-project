using UnityEngine;

/// <summary>Heat the repaired industrial samovar to a safe brewing temperature.</summary>
public sealed class InvestigationSamovarPuzzle : InvestigationPuzzlePanel
{
    private int heater;
    private float temperature=25f, brewed;
    protected override string Heading=>"YEMEKHANE / SANAYİ SEMAVERİ";
    protected override string Instructions=>"Yeni conta takıldı. Isıtıcı düğmesini çevir ve ibreyi 90–96 °C bölgesinde tut. Çay demlenince termosu doldur.";
    protected override string Hint=>"Yüksek ayar hızlı ısıtır. 90 dereceye yaklaşınca orta ayarla sıcaklığı sabitle.";
    protected override string SolvedText=>"Termos sıcak çayla dolduruldu.";
    protected override void ResetPieces(){heater=0;temperature=25;brewed=0;}
    protected override void Update()
    {
        base.Update();if(!IsOpen||Solved)return;
        float target=heater==0?25f:heater==1?93f:135f;
        temperature=Mathf.MoveTowards(temperature,target,Time.unscaledDeltaTime*(heater==2?30f:15f));
        if(temperature>105f){heater=0;brewed=0;feedback="Emniyet valfi açıldı. Sıcaklık düşerken tekrar ayarla.";PlayMechanicCue(MechanicCue.Steam);}
        if(temperature>=90f&&temperature<=96f)brewed=Mathf.Min(1,brewed+Time.unscaledDeltaTime*.38f);
        else brewed=Mathf.Max(0,brewed-Time.unscaledDeltaTime*.25f);
    }
    protected override bool DrawPuzzle(Rect area)
    {
        var light=ChapterPuzzleArt.Light(body,15);float size=Mathf.Min(area.height*.63f,area.width*.32f);
        Rect gauge=new Rect(area.x+area.width*.11f,area.y+8,size,size);IndustrialPuzzleUi.Gauge(gauge,temperature,135,"°C",button,temperature);
        Rect bodyRect=new Rect(area.x+area.width*.44f,area.y+12,area.width*.51f,area.height-24);ChapterPuzzleArt.Bed(bodyRect);
        IndustrialUiArt.Label(new Rect(bodyRect.x+5,bodyRect.y+14,bodyRect.width-10,26),"ISITICI",light);
        Rect wheel=new Rect(bodyRect.center.x-48,bodyRect.y+40,96,96);IndustrialPuzzleUi.Wheel(wheel,heater*90f);
        float w=(bodyRect.width-28)/3f;
        for(int i=0;i<3;i++)if(ChapterPuzzleArt.Key(new Rect(bodyRect.x+10+i*w,wheel.yMax+7,w-3,32),i==0?"KAPALI":i==1?"ORTA":"YÜKSEK",light,heater==i)){heater=i;PlayMechanicCue(MechanicCue.Click);}
        Rect bar=new Rect(gauge.x,gauge.yMax+15,gauge.width,12);IndustrialUiArt.Fill(bar,ChapterPuzzleArt.Dark);IndustrialUiArt.Fill(new Rect(bar.x,bar.y,bar.width*brewed,bar.height),ChapterPuzzleArt.Green);
        IndustrialUiArt.Label(new Rect(bar.x-5,bar.yMax+4,bar.width+10,26),brewed>=1?"ÇAY HAZIR":"DEMLENİYOR",light);
        if(ChapterPuzzleArt.Key(new Rect(bodyRect.x+10,bodyRect.yMax-43,bodyRect.width-20,34),"TERMOSU DOLDUR",light))
        {
            if(brewed<1){feedback="Çay henüz demlenmedi.";return true;}
            MarkSolved();var level=FactoryInvestigationLevel.Instance;var inventory=FactoryAdventureSystem.Instance;
            level.RecordEvidence("samovar-fixed","Semaver onarıldı","Yeni conta ve doğru sıcaklıkla semaver çay demledi. Ziya'ya götürmek için termos doldurdum.");inventory.AddInvestigationDocument("Sıcak termos çay");inventory.ShowObservation(GetComponent<InvestigationSpot>(),"Çay hazır. Ziya'nın termosu sıcak.");return false;
        }
        return true;
    }
}
