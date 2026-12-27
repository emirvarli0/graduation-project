using UnityEngine;
using Stage = ToonPuzzleStage;

/// <summary>Rotate three punched translucent card fragments over the backlit inspection table.</summary>
public sealed class InvestigationLightTablePuzzle : ToonPuzzlePanel
{
    private static readonly Vector2Int[] Targets={new Vector2Int(0,1),new Vector2Int(1,3),new Vector2Int(2,0),new Vector2Int(3,4),new Vector2Int(4,2)};
    private static readonly Vector2Int[][] Extra={new[]{new Vector2Int(1,0),new Vector2Int(4,4)},new[]{new Vector2Int(0,4),new Vector2Int(3,0)},new[]{new Vector2Int(1,1),new Vector2Int(3,2)}};
    private readonly int[] rotations={1,2,3};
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
        PlayMechanicCue(MechanicCue.Click);Settle("Beş nokta da hizalandı. Kod okunuyor.",Finish);
    }
    private void Finish()
    {
        MarkSolved();var level=FactoryInvestigationLevel.Instance;var inventory=FactoryAdventureSystem.Instance;
        level.RecordEvidence("hidden-shift-code","Gece vardiyası gizli geçiş kodu","Kartların üst üste gelen delikleri, kontrol ve güvenlik odasının gece vardiyası kör nokta dizisini ortaya çıkardı: 2-4-1-5-3.");
        inventory.AddInvestigationDocument("Gizli geçiş kodu");inventory.ShowObservation(GetComponent<InvestigationSpot>(),"Beş nokta hizalandı. Gece vardiyasına ait gizli geçiş kodunu defterime kaydettim.");
    }
    // ---- Light table model ---------------------------------------------------
    private const float Cell = .60f, SmallCell = .155f;
    private static readonly Vector2 Table = new Vector2(-2.3f, 0);
    private static readonly Stage.Paint[] CardPaints = { new Stage.Paint(0x8FBDB2, 0x648B82), new Stage.Paint(0xCDB684, 0x98835A), new Stage.Paint(0xAFA5C6, 0x7E7696) };
    private readonly Transform[] cards = new Transform[3], samples = new Transform[3], rings = new Transform[5];
    private readonly Key[] turn = new Key[3];
    private readonly float[] angle = { 90, 180, 270 }, goalAngle = { 90, 180, 270 };
    private Key read;

    private static Vector3 At(Vector2Int cell, float z) => new Vector3(Table.x + (cell.x - 2) * Cell, Table.y - (cell.y - 2) * Cell, z);
    private static bool Punched(int card, int x, int y)
    {
        var cell = new Vector2Int(x, y);
        return System.Array.IndexOf(Targets, cell) >= 0 || System.Array.IndexOf(Extra[card], cell) >= 0;
    }

    private protected override void Build()
    {
        Backdrop(Stage.Enamel, Stage.EnamelDark);
        stage.Add("Table frame", ToonMesh.Box(new Vector3(3.36f, 3.3f, .14f), .06f), Stage.Black, new Vector3(Table.x, Table.y, -.07f), ink: .02f);
        stage.Add("Lit glass", ToonMesh.Box(new Vector3(3.1f, 3.1f, .04f), .01f), Stage.Glow, new Vector3(Table.x, Table.y, -.15f), ink: .01f);
        for (int i = 0; i < 3; i++)
        {
            int card = i;
            // Real holes: light only comes through where all three cards are open.
            cards[i] = stage.Add("Card", ToonMesh.PunchCard(5, Cell, .165f, .03f, (x, y) => Punched(card, x, y)), CardPaints[i],
                new Vector3(Table.x, Table.y, -.22f - i * .05f), ink: .008f);
            float row = 1.08f - i * .88f;
            stage.Add("Sample glass", ToonMesh.Box(new Vector3(.86f, .86f, .05f), .02f), Stage.Black, new Vector3(.62f, row, -.03f), ink: .012f);
            samples[i] = stage.Add("Sample", ToonMesh.PunchCard(5, SmallCell, .05f, .02f, (x, y) => Punched(card, x, y)), CardPaints[i], new Vector3(.62f, row, -.09f), ink: .006f);
            turn[i] = AddKey("", new Vector3(2.5f, row, 0), new Vector2(2.35f, .56f), CardPaints[i], .15f);
        }
        for (int i = 0; i < Targets.Length; i++)
            rings[i] = stage.Add("Reference", ToonMesh.Torus(.20f, .022f, 36, 8), Stage.Red, At(Targets[i], -.40f), ink: .01f);
        read = AddKey("OKU", new Vector3(2.5f, -1.42f, 0), new Vector2(2.35f, .32f), Stage.Cream, .17f);
    }

    private protected override void Animate(float dt)
    {
        int lit = 0;
        for (int i = 0; i < 3; i++)
        {
            goalAngle[i] = angle[i] + Mathf.DeltaAngle(angle[i], rotations[i] * 90f);
            angle[i] = Mathf.MoveTowards(angle[i], goalAngle[i], dt * 420f);
            cards[i].localRotation = samples[i].localRotation = Quaternion.Euler(0, 0, -angle[i]);
            turn[i].label = "PARÇA " + (i + 1) + " · " + rotations[i] * 90 + "°\nÇEVİR";
        }
        for (int i = 0; i < Targets.Length; i++)
        {
            bool open = OpenAt(Targets[i]);
            if (open) lit++;
            stage.Repaint(rings[i], open ? Stage.Green : Stage.Red);
        }
        read.label = "OKU · " + lit + " / 5";
    }

    private protected override void Interact()
    {
        for (int i = 0; i < 3; i++)
        {
            bool sample = stage.Over(samples[i].localPosition, new Vector2(.85f, .85f));
            if (!Clicked(turn[i], sample)) continue;
            rotations[i] = (rotations[i] + 1) % 4;
            PlayMechanicCue(MechanicCue.Click);
            feedback = "";
        }
        if (Clicked(read)) Confirm();
    }
}
