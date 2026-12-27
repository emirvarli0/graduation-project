using UnityEngine;

/// <summary>Rotate three punched translucent card fragments over the backlit inspection table.</summary>
public sealed class InvestigationLightTablePuzzle : InvestigationPuzzlePanel
{
    private static readonly Vector2Int[] Targets={new Vector2Int(0,1),new Vector2Int(1,3),new Vector2Int(2,0),new Vector2Int(3,4),new Vector2Int(4,2)};
    private static readonly Vector2Int[][] Extra={new[]{new Vector2Int(1,0),new Vector2Int(4,4)},new[]{new Vector2Int(0,4),new Vector2Int(3,0)},new[]{new Vector2Int(1,1),new Vector2Int(3,2)}};
    private readonly int[] rotations={1,2,3};
    private static readonly Color[] Tints={new Color32(164,207,197,100),new Color32(205,187,134,100),new Color32(185,178,204,100)};
    protected override string Heading=>"PERSONEL GİRİŞİ / IŞIK MASASI";
    protected override string Instructions=>"Üç yırtık delikli kartı ışıklı şablon üzerinde döndür. Beş kırmızı referans noktasından ışığın tüm katmanları geçmesini sağla.";
    protected override string Hint=>"Her kartın delikleri beş referans noktasına denk gelmeli. Sağdaki ayrı kartlardan dönme miktarını kontrol et.";
    protected override string SolvedText=>"Gizli gece vardiyası geçiş kodu çözüldü.";
    protected override void ResetPieces(){rotations[0]=1;rotations[1]=2;rotations[2]=3;}
    private static Vector2Int Rotate(Vector2Int p,int turns){for(int i=0;i<turns;i++)p=new Vector2Int(4-p.y,p.x);return p;}
    private bool Hole(int card,Vector2Int cell)
    {
        foreach(var point in Targets)if(Rotate(point,rotations[card])==cell)return true;
        foreach(var point in Extra[card])if(Rotate(point,rotations[card])==cell)return true;
        return false;
    }
    private bool OpenAt(Vector2Int cell)=>Hole(0,cell)&&Hole(1,cell)&&Hole(2,cell);
    private void Confirm()
    {
        foreach(var target in Targets)if(!OpenAt(target)){feedback="Beş ışığın da yanması gerekiyor.";return;}
        MarkSolved();var level=FactoryInvestigationLevel.Instance;var inventory=FactoryAdventureSystem.Instance;
        level.RecordEvidence("hidden-shift-code","Gece vardiyası gizli geçiş kodu","Kartların üst üste gelen delikleri, kontrol ve güvenlik odasının gece vardiyası kör nokta dizisini ortaya çıkardı: 2-4-1-5-3.");
        inventory.AddInvestigationDocument("Gizli geçiş kodu");inventory.ShowObservation(GetComponent<InvestigationSpot>(),"Beş nokta hizalandı. Gece vardiyasına ait gizli geçiş kodunu defterime kaydettim.");
    }
    protected override bool DrawPuzzle(Rect area)
    {
        float side=Mathf.Min(area.height-18,area.width*.56f);Rect table=new Rect(area.x+8,area.y+9,side,side);ChapterPuzzleArt.Bed(table);
        Rect glass=new Rect(table.x+12,table.y+12,table.width-24,table.height-24);IndustrialUiArt.Fill(glass,new Color32(207,172,86,255));float cell=glass.width/5;
        Vector2 Centre(Vector2Int p)=>new Vector2(glass.x+(p.x+.5f)*cell,glass.y+(p.y+.5f)*cell);
        for(int y=0;y<5;y++)for(int x=0;x<5;x++)
        {
            Vector2Int p=new Vector2Int(x,y);Rect r=new Rect(glass.x+x*cell+1,glass.y+y*cell+1,cell-2,cell-2);
            for(int i=0;i<3;i++)if(!Hole(i,p))IndustrialUiArt.Fill(r,Tints[i]);
            ChapterPuzzleArt.Border(r,new Color32(79,71,50,100),1);
        }
        int lit=0;foreach(var p in Targets){bool open=OpenAt(p);if(open)lit++;IndustrialPuzzleUi.Disc(Centre(p),cell*.24f,new Color32(104,56,31,255));IndustrialPuzzleUi.Disc(Centre(p),cell*.15f,open?new Color(1,.21f,.10f):new Color32(104,41,30,255));if(open)IndustrialPuzzleUi.Disc(Centre(p),cell*.065f,new Color(1,.87f,.47f));}
        Rect tray=new Rect(table.xMax+14,area.y+7,area.xMax-table.xMax-18,area.height-14);ChapterPuzzleArt.Bed(tray);
        var light=ChapterPuzzleArt.Light(body,14);float row=(tray.height-47)/3f;
        for(int i=0;i<3;i++)
        {
            Rect card=new Rect(tray.x+8,tray.y+7+i*row,tray.width-16,row-5);ChapterPuzzleArt.Paper(card);
            float small=Mathf.Min(card.height-9,card.width*.36f);Rect sample=new Rect(card.x+5,card.y+4,small,small);IndustrialUiArt.Fill(sample,Tints[i]);
            for(int yy=0;yy<5;yy++)for(int xx=0;xx<5;xx++)if(Hole(i,new Vector2Int(xx,yy)))IndustrialPuzzleUi.Disc(new Vector2(sample.x+(xx+.5f)*small/5,sample.y+(yy+.5f)*small/5),small*.061f,ChapterPuzzleArt.Dark);
            IndustrialUiArt.Label(new Rect(sample.xMax+5,card.y+3,card.xMax-sample.xMax-8,card.height-6),"PARÇA "+(i+1)+"\n↻ "+rotations[i]*90+"°",ChapterPuzzleArt.Ink(body,13,TextAnchor.MiddleCenter));
            if(GUI.Button(card,GUIContent.none,GUIStyle.none)){rotations[i]=(rotations[i]+1)%4;PlayMechanicCue(MechanicCue.Click);feedback="";}
        }
        if(ChapterPuzzleArt.Key(new Rect(tray.x+8,tray.yMax-37,tray.width-16,30),"OKU  "+lit+" / 5",light)){Confirm();if(Solved)return false;}
        return true;
    }
}
