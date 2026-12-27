using UnityEngine;

/// <summary>Cut a blank to a matching five-band brass key profile using three shaped tools.</summary>
public sealed class InvestigationLathePuzzle : InvestigationPuzzlePanel
{
    private static readonly int[] Target = { 1, 3, 2, 4, 1 };
    private static readonly int[] RequiredTool = { 0, 1, 2, 1, 0 };
    private static readonly string[] Tips = { "DÜZ TÖRPÜ", "ÜÇGEN DİŞ", "YUVARLAK OLUK" };
    private readonly int[] depths = new int[5];
    private readonly int[] lastTool = new int[5];
    private int tool, lastBand = -1;
    private float cutTime;
    protected override string Heading => "TORNA / SERVİS ANAHTARI";
    protected override string Instructions => "Kırık parçanın şablonunu oku. Kesici ucu seç ve ham metalin bölgesine tıklayarak her geçişte bir kademe yont. Profil ve uç tipi eşleşmeli.";
    protected override string Hint => "Düz omuzlarda törpüyü, V şeklinde üçgen ucu, yuvarlak oyukta oluk ucunu kullan. Fazla kesersen sıfırla.";
    protected override string SolvedText => "Servis anahtarının kopyası hazır.";
    protected override void ResetPieces(){System.Array.Clear(depths,0,depths.Length);System.Array.Clear(lastTool,0,lastTool.Length);lastBand=-1;tool=0;}
    private void Cut(int band)
    {
        if(depths[band]>=5){feedback="Daha fazla yontulamaz.";return;}
        depths[band]++;lastTool[band]=tool;lastBand=band;cutTime=Time.unscaledTime;
        PlayMechanicCue(MechanicCue.Click);
        feedback=depths[band]>Target[band]?"Fazla talaş aldın. Parçayı sıfırlayabilirsin.":"";
    }
    private void Check()
    {
        for(int i=0;i<Target.Length;i++) if(depths[i]!=Target[i]||lastTool[i]!=RequiredTool[i])
        {feedback="Profil şablona oturmadı. Derinlik ve kesici ucu kontrol et.";PlayMechanicCue(MechanicCue.Click);return;}
        MarkSolved(); var level=FactoryInvestigationLevel.Instance; var inventory=FactoryAdventureSystem.Instance;
        level.RecordEvidence("service-key-copy","Servis anahtarı kopyası","Kırık servis anahtarını şablon olarak kullanarak tornada yeni bir anahtar hazırladım. Orhan'ın dolabının koruyucu mandalını açabilirim.");
        inventory.AddInvestigationDocument("Servis anahtarı");
        inventory.ShowObservation(GetComponent<InvestigationSpot>(),"Profil tam oturdu. Yeni servis anahtarı hazır.");
    }
    private void Tip(Rect r,int shape,Color colour)
    {
        if(shape==0) IndustrialUiArt.Fill(new Rect(r.x+3,r.y+4,r.width-6,r.height-8),colour);
        else if(shape==1){IndustrialPuzzleUi.Line(new Vector2(r.x+3,r.y+4),new Vector2(r.center.x,r.yMax-3),5,colour);IndustrialPuzzleUi.Line(new Vector2(r.xMax-3,r.y+4),new Vector2(r.center.x,r.yMax-3),5,colour);}
        else IndustrialPuzzleUi.Disc(r.center,Mathf.Min(r.width,r.height)*.36f,colour);
    }
    protected override bool DrawPuzzle(Rect area)
    {
        var light=ChapterPuzzleArt.Light(body,14);var ink=ChapterPuzzleArt.Ink(body,13,TextAnchor.MiddleCenter);
        float toolsWidth=Mathf.Min(208,area.width*.29f);Rect machine=new Rect(area.x+5,area.y+4,area.width-toolsWidth-18,area.height-8);
        Rect tools=new Rect(machine.xMax+12,area.y+4,toolsWidth-2,area.height-8);ChapterPuzzleArt.Bed(machine);ChapterPuzzleArt.Bed(tools);
        Rect template=new Rect(machine.x+12,machine.y+10,machine.width-24,68);ChapterPuzzleArt.Paper(template);
        IndustrialUiArt.Label(new Rect(template.x+5,template.y+3,template.width-10,21),"KIRIK ANAHTAR / ŞABLON",ink);
        float left=machine.x+55, width=machine.width-82, bandWidth=width/5f;
        float cy=machine.y+machine.height*.54f;float maxRadius=Mathf.Min(48,machine.height*.14f);
        for(int i=0;i<5;i++)
        {
            float x=left+i*bandWidth;float targetRadius=maxRadius-Target[i]*(maxRadius*.105f);
            Rect target=new Rect(x,template.y+35-targetRadius*.28f,bandWidth-2,targetRadius*.56f);
            IndustrialUiArt.Fill(target,ChapterPuzzleArt.Gold);Tip(new Rect(target.center.x-8,template.yMax-19,16,16),RequiredTool[i],ChapterPuzzleArt.Dark);
            float radius=maxRadius-depths[i]*(maxRadius*.105f);
            Rect metal=new Rect(x,cy-radius,bandWidth-1,radius*2);
            IndustrialUiArt.Fill(metal,new Color32(143,111,66,255));
            IndustrialUiArt.Fill(new Rect(metal.x,metal.y+3,metal.width,Mathf.Max(3,metal.height*.25f)),new Color32(213,166,95,255));
            for(int stripe=0;stripe<3;stripe++)
            {
                float yy=metal.y+Mathf.Repeat(Time.unscaledTime*44f+stripe*metal.height/3f,metal.height);
                IndustrialUiArt.Fill(new Rect(metal.x,yy,metal.width,2f),new Color(1,.85f,.60f,.21f));
            }
            ChapterPuzzleArt.Border(new Rect(x,cy-targetRadius,bandWidth-1,targetRadius*2),new Color32(217,165,73,230),1.5f);
            IndustrialUiArt.Label(new Rect(x,cy+maxRadius+6,bandWidth,23),depths[i]+" / "+Target[i],light);
            if(GUI.Button(new Rect(x,cy-maxRadius-5,bandWidth,maxRadius*2+10),GUIContent.none,GUIStyle.none))Cut(i);
        }
        Rect chuck=new Rect(machine.x+12,cy-maxRadius-10,38,maxRadius*2+20);IndustrialUiArt.Fill(chuck,ChapterPuzzleArt.Dark);ChapterPuzzleArt.Border(chuck,ChapterPuzzleArt.Gold,2f);
        for(int i=0;i<4;i++)IndustrialUiArt.Fill(new Rect(chuck.x+4,chuck.y+7+i*chuck.height/4f,chuck.width-8,4),ChapterPuzzleArt.Metal);
        if(lastBand>=0)
        {
            Vector2 p=new Vector2(left+(lastBand+.5f)*bandWidth,cy+maxRadius);Tip(new Rect(p.x-14,p.y+31,28,28),tool,ChapterPuzzleArt.Gold);
            float t=Mathf.Clamp01((Time.unscaledTime-cutTime)/.38f);
            if(t<1)for(int i=0;i<7;i++)IndustrialPuzzleUi.Line(p,p+new Vector2((i-3)*9,-t*28-i%2*9),2,new Color(1,.65f,.22f,1-t));
        }
        IndustrialUiArt.Label(new Rect(tools.x+5,tools.y+8,tools.width-10,25),"KESİCİ UÇLAR",light);
        float row=(tools.height-87)/3f;
        for(int i=0;i<3;i++)
        {
            Rect r=new Rect(tools.x+9,tools.y+38+i*row,tools.width-18,row-5);
            if(ChapterPuzzleArt.Key(r,"",light,i==tool))tool=i;
            Tip(new Rect(r.x+10,r.y+6,Mathf.Min(35,r.width*.25f),r.height-12),i,ChapterPuzzleArt.Gold);
            IndustrialUiArt.Label(new Rect(r.x+49,r.y,r.width-53,r.height),Tips[i],light);
        }
        if(ChapterPuzzleArt.Key(new Rect(tools.x+9,tools.yMax-41,tools.width-18,33),"PROFİLİ ÖLÇ",light)){Check();if(Solved)return false;}
        return true;
    }
}
