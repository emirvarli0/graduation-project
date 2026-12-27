using System.Collections.Generic;
using UnityEngine;
using Stage = ToonPuzzleStage;

/// <summary>Draw three nonintersecting paths on the 5x5 burned access-card PCB.</summary>
public sealed class InvestigationSolderPuzzle : ToonPuzzlePanel
{
    private const int Size=5;
    private static readonly Vector2Int[] A={new Vector2Int(0,0),new Vector2Int(0,1),new Vector2Int(0,3)};
    private static readonly Vector2Int[] B={new Vector2Int(4,1),new Vector2Int(4,3),new Vector2Int(3,4)};
    private static readonly Vector2Int[] Burned={new Vector2Int(2,1),new Vector2Int(2,3)};
    private static readonly string[] Names={"GÜÇ","VERİ","TOPRAK"};
    private readonly List<Vector2Int>[] routes={new List<Vector2Int>(),new List<Vector2Int>(),new List<Vector2Int>()};
    private int active=-1; private Vector2Int lastInput=new Vector2Int(-1,-1);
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
                route.Add(cell);feedback="";
                if(CompleteRoute(active)){PlayMechanicCue(MechanicCue.Click);active=-1;}
                return;
            }
        }
        if(!click)return;
        for(int i=0;i<A.Length;i++)if(cell==A[i]||cell==B[i]){routes[i].Clear();routes[i].Add(cell);active=i;feedback="";return;}
        if(active>=0)feedback="Yalnızca bitişik lehim noktalarına ilerle.";
    }
    private void Fault(Vector2Int cell,string text){feedback=text;if(stage!=null)Burst(At(cell,-.6f),false);PlayMechanicCue(MechanicCue.Spark);}
    private void Power()
    {
        for(int i=0;i<routes.Length;i++)if(!CompleteRoute(i)){feedback="Üç bağlantının da karşı pine ulaşması gerekli.";PlayMechanicCue(MechanicCue.Spark);return;}
        PlayMechanicCue(MechanicCue.Click);active=-1;Settle("Üç hat da akım taşıyor. Kart yandı.",Finish);
    }
    private void Finish()
    {
        MarkSolved();var level=FactoryInvestigationLevel.Instance;var inventory=FactoryAdventureSystem.Instance;
        inventory.RemoveInvestigationItem("Kırık erişim kartı");inventory.AddInvestigationDocument("Onarılmış erişim kartı");
        level.RecordEvidence("card-repaired","Üst kat erişim kartı onarıldı","Güç, veri ve toprak hatları yeniden köprülendi. Kart, Arşiv ve Laboratuvar geçiş okuyucusunda kullanılabilir.");
        inventory.ShowObservation(GetComponent<InvestigationSpot>(),"Güç, veri ve toprak bağlı. Kartın ışığı yeşil. Koridordaki geçiş okuyucusuna dönmeliyim.");
    }
    // ---- Circuit board model -------------------------------------------------
    private const float Cell = .64f, RouteZ = -.24f;
    private static readonly Vector2 Board = new Vector2(-1.75f, 0);
    private static readonly Stage.Paint[] RoutePaints = { Stage.Red, Stage.Yellow, Stage.Blue };
    private readonly Transform[] tracks = new Transform[3], lamps = new Transform[3];
    private readonly Mesh[] trackMeshes = new Mesh[3];
    private readonly int[] drawn = new int[3];
    private readonly Transform[,] cores = new Transform[3, 2];
    private Transform iron, cardLamp;
    private Key power;

    private static Vector3 At(Vector2Int cell, float z) => new Vector3(Board.x + (cell.x - 2) * Cell, Board.y - (cell.y - 2) * Cell, z);

    private protected override void Build()
    {
        Backdrop(Stage.Wood, Stage.DarkWood);
        stage.Add("Card", ToonMesh.Box(new Vector3(Cell * 5 + .16f, Cell * 5 + .10f, .12f), .05f), Stage.Board, new Vector3(Board.x, Board.y, -.08f), ink: .022f, shadowZ: 0);
        Mesh across = ToonMesh.Box(new Vector3(Cell, .022f, .01f), .002f), along = ToonMesh.Box(new Vector3(.022f, Cell, .01f), .002f), pad = ToonMesh.Disc(.09f, .04f, .01f, 24);
        for (int y = 0; y < Size; y++)
        for (int x = 0; x < Size; x++)
        {
            var cell = new Vector2Int(x, y);
            if (x < Size - 1) stage.Add("Etch", across, Stage.Green, At(cell, -.145f) + Vector3.right * Cell * .5f, ink: 0);
            if (y < Size - 1) stage.Add("Etch", along, Stage.Green, At(cell, -.145f) + Vector3.down * Cell * .5f, ink: 0);
            stage.Add("Pad", pad, Stage.Copper, At(cell, -.16f), ink: .008f);
        }
        foreach (var burned in Burned)
        {
            stage.Add("Scorch", ToonMesh.Disc(.25f, .04f, .01f, 28), Stage.Ink, At(burned, -.17f), ink: 0);
            foreach (float a in new[] { 45f, -45f })
                stage.Add("Cross", ToonMesh.Box(new Vector3(.36f, .06f, .03f), .01f), Stage.Red, At(burned, -.21f), null, Quaternion.Euler(0, 0, a), .008f);
        }
        for (int i = 0; i < 3; i++)
        {
            trackMeshes[i] = ToonMesh.Tube(new[] { Vector3.zero, Vector3.right * .01f }, .055f);
            tracks[i] = stage.Add("Solder", trackMeshes[i], RoutePaints[i], Vector3.zero, ink: .014f, smooth: true);
            tracks[i].gameObject.SetActive(false);
            for (int end = 0; end < 2; end++)
            {
                Vector3 at = At(end == 0 ? A[i] : B[i], -.21f);
                stage.Add("Pin", ToonMesh.Disc(.19f, .16f, .04f), RoutePaints[i], at);
                cores[i, end] = stage.Add("Core", ToonMesh.Disc(.09f, .05f, .012f, 24), Stage.Cream, at + Vector3.back * .1f, ink: .008f);
            }
        }

        const float x0 = 2.45f;
        stage.Add("Tester", ToonMesh.Box(new Vector3(2.6f, 3.0f, .18f), .08f), Stage.Dull, new Vector3(x0, 0, -.09f), shadowZ: 0);
        Plate(new Vector3(x0, 1.16f, -.2f), 2.0f, () => "DEVRE TESTİ", .32f, .17f);
        for (int i = 0; i < 3; i++)
        {
            int route = i;
            float y = .60f - i * .44f;
            stage.Add("Colour", ToonMesh.Box(new Vector3(.24f, .24f, .08f), .03f), RoutePaints[i], new Vector3(x0 - .95f, y, -.21f), ink: .012f);
            Caption(new Vector3(x0 - .02f, y, -.2f), 1.4f, .3f, .17f, () => Names[route], true, TextAnchor.MiddleLeft);
            lamps[i] = Lamp(new Vector3(x0 + .92f, y, -.18f));
        }
        cardLamp = Lamp(new Vector3(x0, -.66f, -.18f));
        power = AddKey("AKIM VER", new Vector3(x0, -1.12f, -.12f), new Vector2(2.0f, .4f), Stage.Cream, .17f);

        iron = stage.Group("Soldering iron", Vector3.zero);
        Transform pen = stage.Group("Pen", Vector3.zero, iron);
        pen.localRotation = Quaternion.FromToRotation(Vector3.back, new Vector3(.62f, .62f, -.75f).normalized);
        stage.Add("Tip", ToonMesh.Lathe(24, new Vector2(.075f, -.34f), new Vector2(.06f, -.12f), new Vector2(.012f, 0)), Stage.Copper, Vector3.zero, pen, ink: .012f);
        stage.Add("Barrel", ToonMesh.Disc(.08f, .4f, .02f, 24), Stage.Steel, Vector3.back * .5f, pen, ink: .012f);
        stage.Add("Grip", ToonMesh.Disc(.13f, .75f, .05f, 28), Stage.Blue, Vector3.back * 1.05f, pen);
        iron.gameObject.SetActive(false);
    }

    private protected override void Animate(float dt)
    {
        bool all = true;
        for (int i = 0; i < 3; i++)
        {
            int state = routes[i].Count == 0 ? 0 : routes[i].Count * 100 + routes[i][routes[i].Count - 1].x * 10 + routes[i][routes[i].Count - 1].y;
            if (state != drawn[i])
            {
                drawn[i] = state;
                tracks[i].gameObject.SetActive(routes[i].Count > 1);
                if (routes[i].Count > 1) ToonMesh.Tube(Trace(routes[i]), .06f, false, trackMeshes[i]);
            }
            bool complete = CompleteRoute(i);
            all &= complete;
            stage.Repaint(lamps[i], complete ? Stage.Green : Stage.Dull);
            for (int end = 0; end < 2; end++) stage.Repaint(cores[i, end], complete ? Stage.Green : active == i ? Stage.Glow : Stage.Cream);
        }
        stage.Repaint(cardLamp, Locked ? Stage.Green : all ? Stage.Yellow : Stage.Red);
        Vector3 tip = PointerInside ? stage.Unproject(Pointer, RouteZ - .12f) : Vector3.zero;
        bool working = active >= 0 && PointerInside && OnBoard(tip);
        if (iron.gameObject.activeSelf != working) iron.gameObject.SetActive(working);
        if (working) iron.localPosition = tip;
    }

    /// <summary>Corners are rounded so the solder reads as one bead.</summary>
    private static System.Collections.Generic.List<Vector3> Trace(System.Collections.Generic.List<Vector2Int> cells)
    {
        var points = new System.Collections.Generic.List<Vector3> { At(cells[0], RouteZ) };
        for (int i = 1; i < cells.Count - 1; i++)
        {
            Vector3 a = At(cells[i - 1], RouteZ), b = At(cells[i], RouteZ), c = At(cells[i + 1], RouteZ);
            Vector3 enter = b + (a - b) * .28f, leave = b + (c - b) * .28f;
            for (int k = 0; k <= 4; k++) { float t = k / 4f; points.Add(Vector3.Lerp(Vector3.Lerp(enter, b, t), Vector3.Lerp(b, leave, t), t)); }
        }
        points.Add(At(cells[cells.Count - 1], RouteZ));
        return points;
    }

    private static bool OnBoard(Vector3 p) => Mathf.Abs(p.x - Board.x) < Cell * 2.5f && Mathf.Abs(p.y - Board.y) < Cell * 2.5f;

    private protected override void Interact()
    {
        if (Clicked(power)) { Power(); return; }
        Event e = Event.current;
        if (Locked || !PointerInside || e.button != 0 || e.type != EventType.MouseDown && e.type != EventType.MouseDrag) return;
        Vector3 p = stage.Unproject(e.mousePosition, -.18f);
        if (!OnBoard(p)) return;
        var pos = new Vector2Int(Mathf.Clamp(Mathf.FloorToInt((p.x - Board.x) / Cell + 2.5f), 0, 4), Mathf.Clamp(Mathf.FloorToInt((Board.y - p.y) / Cell + 2.5f), 0, 4));
        if (e.type == EventType.MouseDown) Touch(pos, true);
        else if (active >= 0) DragTo(pos);
        e.Use();
    }

    private void DragTo(Vector2Int pos)
    {
        var route = routes[active];
        Vector2Int previous = route[route.Count - 1], delta = pos - previous;
        if (delta.x != 0 && delta.y != 0) { Touch(pos, false); return; }
        // A fast drag can skip cells, so walk through each one.
        var step = new Vector2Int(System.Math.Sign(delta.x), System.Math.Sign(delta.y));
        int distance = Mathf.Abs(delta.x) + Mathf.Abs(delta.y);
        for (int i = 1; i <= distance && active >= 0; i++)
        {
            Vector2Int next = previous + step * i;
            Touch(next, false);
            if (active >= 0 && routes[active][routes[active].Count - 1] != next) break;
        }
    }
}
