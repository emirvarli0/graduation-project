using System.Collections.Generic;
using UnityEngine;

/// <summary>Draw three nonintersecting paths on the 5x5 burned access-card PCB.</summary>
public sealed class InvestigationSolderPuzzle : InvestigationPuzzlePanel
{
    private const int Size=5;
    private static readonly Vector2Int[] A={new Vector2Int(0,0),new Vector2Int(0,1),new Vector2Int(0,3)};
    private static readonly Vector2Int[] B={new Vector2Int(4,1),new Vector2Int(4,3),new Vector2Int(3,4)};
    private static readonly Vector2Int[] Burned={new Vector2Int(2,1),new Vector2Int(2,3)};
    private static readonly Color[] Colors={new Color32(230,86,67,255),new Color32(235,184,69,255),new Color32(91,181,221,255)};
    private static readonly string[] Names={"GÜÇ","VERİ","TOPRAK"};
    private readonly List<Vector2Int>[] routes={new List<Vector2Int>(),new List<Vector2Int>(),new List<Vector2Int>()};
    private int active=-1; private Vector2Int lastInput=new Vector2Int(-1,-1);private float sparkAt;private Vector2Int sparkCell;
    protected override string Heading=>"ATÖLYE / ERİŞİM KARTI LEHİMLEME";
    protected override string Instructions=>"Bir renkli pine tıkla; komşu hücrelerden sürükleyerek aynı renk pine bakır yol çek. Yanmış hücrelere ve başka devrelere dokunma.";
    protected override string Hint=>"Gücü üst kenardan, veriyi orta hattan, toprağı alt taraftan geçir. Bir önceki hücreye dönerek lehimi geri al.";
    protected override string SolvedText=>"Üç devre de sağlam. Erişim kartı hazır.";
    protected override void ResetPieces(){foreach(var route in routes)route.Clear();active=-1;lastInput=new Vector2Int(-1,-1);}
    private bool CompleteRoute(int i)=>routes[i].Count>1&&(routes[i][0]==A[i]?routes[i][routes[i].Count-1]==B[i]:routes[i][routes[i].Count-1]==A[i]);
    private void Touch(Vector2Int cell,bool click)
    {
        if(cell==lastInput&&!click)return;lastInput=cell;
        if(active>=0)
        {
            List<Vector2Int> route=routes[active];Vector2Int previous=route[route.Count-1];
            if(cell==previous)return;
            if(Mathf.Abs(cell.x-previous.x)+Mathf.Abs(cell.y-previous.y)==1)
            {
                int existing=route.IndexOf(cell);
                if(existing>=0){route.RemoveRange(existing+1,route.Count-existing-1);return;}
                foreach(var burned in Burned)if(burned==cell){Fault(cell,"Bu pad yanmış; etrafından dolaş.");return;}
                for(int i=0;i<routes.Length;i++)if(i!=active&&(routes[i].Contains(cell)||A[i]==cell||B[i]==cell)){Fault(cell,"Devre yolları kesişmemeli.");return;}
                route.Add(cell);sparkCell=cell;sparkAt=Time.unscaledTime;feedback="";
                if(CompleteRoute(active)){PlayMechanicCue(MechanicCue.Click);active=-1;}
                return;
            }
        }
        if(!click)return;
        for(int i=0;i<A.Length;i++)if(cell==A[i]||cell==B[i]){routes[i].Clear();routes[i].Add(cell);active=i;feedback="";return;}
        if(active>=0)feedback="Yalnızca bitişik lehim noktalarına ilerle.";
    }
    private void Fault(Vector2Int cell,string text){feedback=text;sparkCell=cell;sparkAt=Time.unscaledTime;PlayMechanicCue(MechanicCue.Spark);}
    private void Power()
    {
        for(int i=0;i<routes.Length;i++)if(!CompleteRoute(i)){feedback="Üç bağlantının da karşı pine ulaşması gerekli.";PlayMechanicCue(MechanicCue.Spark);return;}
        MarkSolved();var level=FactoryInvestigationLevel.Instance;var inventory=FactoryAdventureSystem.Instance;
        inventory.RemoveInvestigationItem("Kırık erişim kartı");inventory.AddInvestigationDocument("Onarılmış erişim kartı");
        level.RecordEvidence("card-repaired","Üst kat erişim kartı onarıldı","Güç, veri ve toprak hatları yeniden köprülendi. Kart, Arşiv ve Laboratuvar geçiş okuyucusunda kullanılabilir.");
        inventory.ShowObservation(GetComponent<InvestigationSpot>(),"Güç, veri ve toprak bağlı. Kartın ışığı yeşil. Koridordaki geçiş okuyucusuna dönmeliyim.");
    }
    protected override bool DrawPuzzle(Rect area)
    {
        var light=ChapterPuzzleArt.Light(body,14);float side=Mathf.Min(area.height-14,area.width*.61f);
        Rect pcb=new Rect(area.x+8,area.y+7,side,side);float c=side/Size;
        IndustrialUiArt.Fill(pcb,new Color32(25,63,46,255));ChapterPuzzleArt.Border(pcb,ChapterPuzzleArt.Gold,3);
        Vector2 Centre(Vector2Int p)=>new Vector2(pcb.x+(p.x+.5f)*c,pcb.y+(p.y+.5f)*c);
        for(int y=0;y<Size;y++)for(int x=0;x<Size;x++)
        {
            Vector2 p=Centre(new Vector2Int(x,y));IndustrialPuzzleUi.Disc(p,c*.14f,new Color32(151,111,56,255));IndustrialPuzzleUi.Disc(p,c*.075f,new Color32(53,82,53,255));
            if(x<Size-1)IndustrialPuzzleUi.Line(p,p+new Vector2(c,0),1,new Color32(114,150,94,80));
            if(y<Size-1)IndustrialPuzzleUi.Line(p,p+new Vector2(0,c),1,new Color32(114,150,94,80));
        }
        foreach(var p in Burned){Vector2 centre=Centre(p);IndustrialPuzzleUi.Disc(centre,c*.26f,new Color32(38,29,24,255));IndustrialPuzzleUi.Line(centre-new Vector2(9,9),centre+new Vector2(9,9),3,ChapterPuzzleArt.Red);IndustrialPuzzleUi.Line(centre+new Vector2(-9,9),centre+new Vector2(9,-9),3,ChapterPuzzleArt.Red);}
        for(int i=0;i<routes.Length;i++)
        {
            for(int j=1;j<routes[i].Count;j++)
            {
                Vector2 from=Centre(routes[i][j-1]),to=Centre(routes[i][j]);IndustrialPuzzleUi.Line(from,to,8,new Color32(126,73,30,255));IndustrialPuzzleUi.Line(from,to,5,Colors[i]);IndustrialPuzzleUi.Disc(to,4,Colors[i]);
            }
            foreach(var endpoint in new[]{A[i],B[i]}){Vector2 p=Centre(endpoint);IndustrialPuzzleUi.Disc(p,c*.22f,Colors[i]);IndustrialPuzzleUi.Disc(p,c*.12f,CompleteRoute(i)?ChapterPuzzleArt.Green:ChapterPuzzleArt.Gold);}
        }
        Event e=Event.current;
        if(pcb.Contains(e.mousePosition)&&(e.type==EventType.MouseDown&&e.button==0||e.type==EventType.MouseDrag&&e.button==0))
        {
            Vector2Int pos=new Vector2Int(Mathf.Clamp((int)((e.mousePosition.x-pcb.x)/c),0,4),Mathf.Clamp((int)((e.mousePosition.y-pcb.y)/c),0,4));if(e.type==EventType.MouseDrag&&active>=0)
            {
                var route=routes[active];Vector2Int previous=route[route.Count-1];Vector2Int delta=pos-previous;
                if(delta.x==0||delta.y==0)
                {
                    Vector2Int step=new Vector2Int(System.Math.Sign(delta.x),System.Math.Sign(delta.y));
                    int distance=Mathf.Abs(delta.x)+Mathf.Abs(delta.y);
                    for(int i=1;i<=distance&&active>=0;i++)
                    {
                        Vector2Int next=previous+step*i;Touch(next,false);
                        if(active>=0&&routes[active][routes[active].Count-1]!=next)break;
                    }
                }
                else Touch(pos,false);
            }
            else Touch(pos,true);
            e.Use();
        }
        float smoke=Mathf.Clamp01((Time.unscaledTime-sparkAt)/.45f);
        if(smoke<1&&sparkAt>0)for(int i=0;i<4;i++)IndustrialPuzzleUi.Disc(Centre(sparkCell)+new Vector2(i*3-5,-smoke*25),3+smoke*8,new Color(.83f,.88f,.80f,(1-smoke)*.23f));
        if(pcb.Contains(e.mousePosition)&&active>=0){IndustrialPuzzleUi.Line(e.mousePosition,e.mousePosition+new Vector2(15,-21),6,ChapterPuzzleArt.Gold);IndustrialPuzzleUi.Disc(e.mousePosition,3,new Color(1,.5f,.18f));}
        Rect bench=new Rect(pcb.xMax+13,area.y+7,area.xMax-pcb.xMax-18,side);ChapterPuzzleArt.Bed(bench);
        IndustrialUiArt.Label(new Rect(bench.x+7,bench.y+8,bench.width-14,29),"DEVRE TESTİ",light);
        for(int i=0;i<3;i++){float y=bench.y+51+i*42;IndustrialPuzzleUi.Disc(new Vector2(bench.x+21,y+12),8,Colors[i]);IndustrialUiArt.Label(new Rect(bench.x+35,y,bench.width-42,24),Names[i]+(CompleteRoute(i)?" ✓":"  —"),light);}
        if(ChapterPuzzleArt.Key(new Rect(bench.x+10,bench.yMax-43,bench.width-20,34),"AKIM VER",light)){Power();if(Solved)return false;}
        return true;
    }
}
