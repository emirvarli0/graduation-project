using UnityEngine;

/// <summary>Two-axis, stop-to-stop cargo travel. The suspended load slides until a physical stop.</summary>
public sealed class InvestigationCranePuzzle : InvestigationPuzzlePanel
{
    private const int Size = 5;
    private static readonly Vector2Int[] Start = { new Vector2Int(1,2), new Vector2Int(4,2) };
    private static readonly Vector2Int[] Goals = { new Vector2Int(3,0), new Vector2Int(4,4) };
    private static readonly Vector2Int[] Stops = { new Vector2Int(4,1), new Vector2Int(0,3), new Vector2Int(1,4) };
    private readonly Vector2Int[] cargo = (Vector2Int[])Start.Clone();
    private int selected, moving = -1;
    private Vector2 from, to;
    private float moveStarted, moveDuration;
    protected override string Heading => "TAVAN VİNCİ / SEVKİYAT SAHASI";
    protected override string Instructions => "Bir kasayı seç, X/Y kumanda kolunu hareket ettir. Kanca, kasa veya durdurucuya kadar kayar. İki yükü işaretli park alanlarına taşı.";
    protected override string Hint => "İkinci kasa yerindeyken birincisini sağa kaydır. Böylece üstteki park hizasına gelirsin.";
    protected override string SolvedText => "Kasalar güvenli platformlarda. Orhan'ın ezilmiş yemek tası ortaya çıktı.";
    protected override void ResetPieces() { Start.CopyTo(cargo, 0); moving = -1; selected = 0; }

    private bool Blocked(Vector2Int cell, int index)
    {
        if (cell.x < 0 || cell.y < 0 || cell.x >= Size || cell.y >= Size) return true;
        foreach (var stop in Stops) if (stop == cell) return true;
        for (int i = 0; i < cargo.Length; i++) if (i != index && cargo[i] == cell) return true;
        return false;
    }
    private void Slide(Vector2Int direction)
    {
        if (moving >= 0 || Solved) return;
        Vector2Int arrival = cargo[selected];
        while (!Blocked(arrival + direction, selected)) arrival += direction;
        if (arrival == cargo[selected]) { feedback = "Kanca durdurucuya dayandı."; PlayMechanicCue(MechanicCue.Click); return; }
        from = cargo[selected]; to = arrival;
        cargo[selected] = arrival; moving = selected; moveStarted = Time.unscaledTime;
        moveDuration = .24f + Vector2.Distance(from, to) * .18f;
        PlayMechanicCue(MechanicCue.Click); feedback = "";
    }
    private bool Parked() => cargo[0] == Goals[0] && cargo[1] == Goals[1];
    private void Complete()
    {
        MarkSolved(); var level = FactoryInvestigationLevel.Instance; var inventory = FactoryAdventureSystem.Instance;
        level.RecordEvidence("crane-trace", "Orhan'ın ezilmiş yemek tası", "Kasaların altında olay gecesinden kalan sürüklenme izleri ve Orhan'ın ezilmiş yemek tası var. İçinden Bant 3 bakım etiketi çıktı.");
        inventory.AddInvestigationDocument("Bant 3 bakım etiketi");
        inventory.ShowObservation(GetComponent<InvestigationSpot>(), "Yükler kalktı. Ezilmiş yemek tasının içindeki bakım etiketini aldım. Bant 3'ün paneline ulaşabilirim.");
    }
    protected override bool DrawPuzzle(Rect area)
    {
        float side = Mathf.Min(area.height - 16, area.width * .56f);
        Rect board = new Rect(area.x + 7, area.y + 8, side, side);
        float cell = side / Size;
        ChapterPuzzleArt.Bed(board);
        Rect Cell(Vector2 position) => new Rect(board.x + position.x * cell + 3, board.y + position.y * cell + 3, cell - 6, cell - 6);
        var stamp = ChapterPuzzleArt.Light(body, 16);
        for (int y = 0; y < Size; y++) for (int x = 0; x < Size; x++)
        {
            Rect tile = Cell(new Vector2(x,y));
            IndustrialUiArt.Fill(tile, new Color32(64, 75, 75, 150));
            ChapterPuzzleArt.Border(tile, new Color32(117, 132, 126, 120), 1f);
        }
        for (int i = 0; i < Goals.Length; i++)
        {
            Rect tile = Cell(Goals[i]);
            ChapterPuzzleArt.Border(tile, cargo[i] == Goals[i] ? ChapterPuzzleArt.Green : ChapterPuzzleArt.Gold, 3f);
            IndustrialUiArt.Label(tile, ""+(char)('A'+i), stamp);
        }
        foreach (var stop in Stops)
        {
            Rect tile = Cell(stop); IndustrialUiArt.Fill(tile, ChapterPuzzleArt.Dark);
            for (float x = tile.x + 8; x < tile.xMax - 4; x += 9)
                IndustrialPuzzleUi.Line(new Vector2(x, tile.y + 3), new Vector2(Mathf.Min(x + 8,tile.xMax-2),tile.yMax-3), 3f, ChapterPuzzleArt.Gold);
        }
        float t = moving < 0 ? 1f : Mathf.Clamp01((Time.unscaledTime - moveStarted) / moveDuration);
        Vector2 hook = cargo[selected];
        for (int i = 0; i < cargo.Length; i++)
        {
            Vector2 pos = i == moving ? Vector2.Lerp(from,to,Mathf.SmoothStep(0,1,t)) : (Vector2)cargo[i];
            Rect crate = Cell(pos); crate = new Rect(crate.x + 4, crate.y + 4, crate.width - 8, crate.height - 8);
            IndustrialUiArt.Fill(new Rect(crate.x+3,crate.y+4,crate.width,crate.height),new Color(0,0,0,.35f));
            IndustrialUiArt.Fill(crate,new Color32(144,98,52,255));
            for (int slat=1;slat<4;slat++) IndustrialUiArt.Fill(new Rect(crate.x,crate.y+crate.height*slat/4f,crate.width,2),new Color32(90,61,38,255));
            ChapterPuzzleArt.Border(crate, i==selected ? ChapterPuzzleArt.Gold : new Color32(95,65,39,255),3);
            IndustrialPuzzleUi.Line(new Vector2(crate.x+4,crate.yMax-4),new Vector2(crate.xMax-4,crate.y+4),4,new Color32(188,135,69,255));
            IndustrialUiArt.Label(crate,""+(char)('A'+i),stamp);
            if (moving<0 && GUI.Button(crate,GUIContent.none,GUIStyle.none)) selected=i;
            if(i==selected) hook=pos;
        }
        Vector2 hc=Cell(hook).center;
        IndustrialPuzzleUi.Line(new Vector2(board.x,hc.y),new Vector2(board.xMax,hc.y),3f,new Color32(199,158,84,200));
        IndustrialPuzzleUi.Line(new Vector2(hc.x,board.y),new Vector2(hc.x,hc.y),2f,IndustrialUiArt.Parchment);
        IndustrialPuzzleUi.Disc(hc,7,ChapterPuzzleArt.Gold);
        IndustrialPuzzleUi.Disc(hc,3,ChapterPuzzleArt.Dark);
        if(moving>=0)
        {
            for(int i=0;i<5;i++) IndustrialPuzzleUi.Disc(hc+new Vector2((i-2)*5,9+t*12),3+t*5,new Color(.70f,.62f,.47f,(1-t)*.18f));
            if(t>=1f) {moving=-1;if(Parked()){Complete();return false;}}
        }
        Rect control = new Rect(board.xMax+18,area.y+9,area.xMax-board.xMax-25,side);
        ChapterPuzzleArt.Bed(control);
        IndustrialUiArt.Label(new Rect(control.x+12,control.y+12,control.width-24,32),"KUMANDA / X-Y",stamp);
        float key=Mathf.Min(73,Mathf.Min((control.width-32)/3f,(control.height-100)/3f));
        Vector2 c=new Vector2(control.center.x,control.center.y+5);
        Rect K(int x,int y)=>new Rect(c.x+x*key-key*.45f,c.y+y*key-key*.45f,key*.9f,key*.9f);
        if(ChapterPuzzleArt.Key(K(0,-1),"↑",stamp)) Slide(Vector2Int.down);
        if(ChapterPuzzleArt.Key(K(0,1),"↓",stamp)) Slide(Vector2Int.up);
        if(ChapterPuzzleArt.Key(K(-1,0),"←",stamp)) Slide(Vector2Int.left);
        if(ChapterPuzzleArt.Key(K(1,0),"→",stamp)) Slide(Vector2Int.right);
        IndustrialPuzzleUi.Disc(c,key*.30f,ChapterPuzzleArt.Gold);
        IndustrialPuzzleUi.Disc(c,key*.21f,ChapterPuzzleArt.Dark);
        IndustrialUiArt.Label(K(0,0),""+(char)('A'+selected),stamp);
        IndustrialUiArt.Label(new Rect(control.x+8,control.yMax-44,control.width-16,34),"PARK " + (cargo[0]==Goals[0]?"A ✓":"A —")+"   "+(cargo[1]==Goals[1]?"B ✓":"B —"),stamp);
        return true;
    }
}
