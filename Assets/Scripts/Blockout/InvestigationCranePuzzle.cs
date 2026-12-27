using UnityEngine;
using Stage = ToonPuzzleStage;

/// <summary>Two-axis, stop-to-stop cargo travel. The suspended load slides until a physical stop.</summary>
public sealed class InvestigationCranePuzzle : ToonPuzzlePanel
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
        if (moving >= 0 || Solved || Locked) return;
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
    // ---- Yard model ----------------------------------------------------------
    private const float Cell = .64f, BeamZ = -1.05f;
    private static readonly Vector2 Board = new Vector2(-2.15f, 0);
    private readonly Transform[] crates = new Transform[2], lamps = new Transform[2];
    private readonly Transform[,] marks = new Transform[2, 4];
    private readonly Key[] move = new Key[4];
    private static readonly Vector2Int[] Directions = { Vector2Int.down, Vector2Int.right, Vector2Int.up, Vector2Int.left };
    private Transform beam, trolley, stick;
    private Vector2 hook = Start[0], lean;

    private static Vector3 At(Vector2 cell, float z) => new Vector3(Board.x + (cell.x - 2) * Cell, Board.y - (cell.y - 2) * Cell, z);

    private protected override void Build()
    {
        Backdrop(Stage.Enamel, Stage.EnamelDark);
        stage.Add("Yard", ToonMesh.Box(new Vector3(Cell * 5 + .12f, Cell * 5 + .12f, .08f), .03f), Stage.Black, new Vector3(Board.x, Board.y, -.04f), ink: .02f);
        Mesh tile = ToonMesh.Box(new Vector3(Cell - .05f, Cell - .05f, .04f), .012f);
        for (int y = 0; y < Size; y++)
        for (int x = 0; x < Size; x++)
            stage.Add("Floor", tile, Stage.Dull, At(new Vector2(x, y), -.09f), ink: 0);
        for (int i = 0; i < 2; i++)
        {
            Vector3 goal = At(Goals[i], -.125f);
            for (int k = 0; k < 4; k++)
            {
                bool flat = k < 2;
                marks[i, k] = stage.Add("Park line", ToonMesh.Box(flat ? new Vector3(Cell - .06f, .06f, .02f) : new Vector3(.06f, Cell - .06f, .02f), .004f), Stage.Yellow,
                    goal + (flat ? Vector3.up : Vector3.right) * (k % 2 == 0 ? 1 : -1) * (Cell * .5f - .07f), ink: 0);
            }
            int index = i;
            Caption(goal, .5f, .5f, .28f, () => cargo[index] == Goals[index] && moving != index ? "" : "AB"[index].ToString(), true);
        }
        foreach (var stop in Stops)
        {
            Vector3 at = At(stop, -.24f);
            stage.Add("Stop", ToonMesh.Box(new Vector3(.52f, .52f, .28f), .06f), Stage.Yellow, at);
            for (int k = -1; k <= 1; k++)
                stage.Add("Stripe", ToonMesh.Box(new Vector3(.075f, .5f - Mathf.Abs(k) * .16f, .012f), .003f), Stage.Ink, at + new Vector3(k * .15f, 0, -.145f), null, Quaternion.Euler(0, 0, -35), 0);
        }
        for (int i = 0; i < 2; i++)
        {
            crates[i] = stage.Group("Crate", At(cargo[i], -.36f));
            stage.Add("Core", ToonMesh.Box(new Vector3(.46f, .46f, .42f), .02f), Stage.DarkWood, Vector3.zero, crates[i], ink: .012f);
            for (int k = -1; k <= 1; k++)
                stage.Add("Plank", ToonMesh.Box(new Vector3(.45f, .13f, .03f), .01f), Stage.Wood, new Vector3(0, k * .15f, -.215f), crates[i], ink: .008f);
            foreach (float side in new[] { -.2f, .2f })
                stage.Add("Batten", ToonMesh.Box(new Vector3(.07f, .5f, .04f), .012f), Stage.Wood, new Vector3(side, 0, -.24f), crates[i], ink: .01f);
        }
        foreach (float side in new[] { -1f, 1f })
            stage.Add("Runway", ToonMesh.Box(new Vector3(.12f, Cell * 5 + .2f, .16f), .03f), Stage.Steel, new Vector3(Board.x + side * (Cell * 2.5f + .13f), 0, BeamZ + .12f));
        beam = stage.Add("Beam", ToonMesh.Box(new Vector3(Cell * 5 + .5f, .11f, .12f), .03f), Stage.Brass, At(new Vector2(2, 2), BeamZ));
        trolley = stage.Group("Trolley", At(cargo[0], BeamZ));
        stage.Add("Carriage", ToonMesh.Box(new Vector3(.27f, .22f, .16f), .04f), Stage.Red, Vector3.zero, trolley);
        stage.Add("Hook", ToonMesh.Torus(.07f, .022f, 24, 8), Stage.Steel, new Vector3(0, 0, .32f), trolley, ink: .01f);

        const float pad = 2.35f;
        stage.Add("Pendant", ToonMesh.Box(new Vector3(2.9f, 2.35f, .14f), .08f), Stage.Dull, new Vector3(pad, .42f, -.07f), shadowZ: 0);
        for (int i = 0; i < 4; i++)
        {
            Vector2 d = Directions[i];
            move[i] = AddKey("", new Vector3(pad + d.x * .78f, .42f - d.y * .78f, -.12f), new Vector2(.52f, .52f), Stage.Cream);
            Arrow(move[i], i * 90f, .15f);
        }
        stage.Add("Stick seat", ToonMesh.Disc(.36f, .1f, .03f), Stage.Black, new Vector3(pad, .42f, -.18f));
        stick = stage.Group("Stick", new Vector3(pad, .42f, -.2f));
        stage.Add("Stem", ToonMesh.Disc(.06f, .4f, .01f, 20), Stage.Steel, Vector3.back * .2f, stick);
        stage.Add("Ball", ToonMesh.Sphere(.21f, 28), Stage.Red, Vector3.back * .46f, stick);
        for (int i = 0; i < 2; i++)
        {
            int index = i;
            float left = pad - .75f + i * 1.5f;
            Plate(new Vector3(left + .1f, -1.26f, -.1f), 1.05f, () => "PARK " + "AB"[index], .32f, .16f);
            lamps[i] = Lamp(new Vector3(left - .60f, -1.26f, 0));
        }
    }

    private protected override void Animate(float dt)
    {
        float t = moving < 0 ? 1f : Mathf.Clamp01((Time.unscaledTime - moveStarted) / moveDuration);
        for (int i = 0; i < 2; i++)
        {
            bool sliding = i == moving;
            Vector2 cell = sliding ? Vector2.Lerp(from, to, Mathf.SmoothStep(0, 1, t)) : (Vector2)cargo[i];
            float lift = sliding ? Mathf.Clamp01(Mathf.Min(t, 1f - t) * 6f) * .12f : 0f;
            crates[i].localPosition = At(cell, -.36f - lift);
            // The load swings back a little while it travels.
            Vector2 way = sliding ? (to - from).normalized * Mathf.Sin(t * Mathf.PI * 2f) * 7f : Vector2.zero;
            crates[i].localRotation = Quaternion.Euler(way.y, way.x, 0);
            if (i == selected) hook = sliding ? cell : Vector2.MoveTowards(hook, cell, dt * 9f);
            bool parked = cargo[i] == Goals[i] && !sliding;
            stage.Repaint(lamps[i], parked ? Stage.Green : Stage.Dull);
            for (int k = 0; k < 4; k++) stage.Repaint(marks[i, k], parked ? Stage.Green : Stage.Yellow);
        }
        trolley.localPosition = At(hook, BeamZ);
        beam.localPosition = new Vector3(Board.x, trolley.localPosition.y, BeamZ + .02f);
        lean = Vector2.Lerp(lean, moving >= 0 ? (to - from).normalized : Vector2.zero, 1f - Mathf.Exp(-16f * dt));
        stick.localRotation = Quaternion.Euler(-lean.y * 24f, lean.x * -24f, 0);
        if (moving < 0 || t < 1f) return;
        moving = -1;
        if (Parked()) { PlayMechanicCue(MechanicCue.Click); Settle("İki yük de yerinde.", Complete); }
    }

    private protected override void Interact()
    {
        for (int i = 0; i < 4; i++) if (Clicked(move[i])) Slide(Directions[i]);
        for (int i = 0; i < 2; i++)
        {
            Vector3 top = crates[i].localPosition + Vector3.back * .27f;
            if (moving < 0 && ClickedAt(top, Vector2.one * .56f)) { selected = i; PlayMechanicCue(MechanicCue.Click); }
        }
        if (moving < 0 && ClickedAt(stick.localPosition + Vector3.back * .46f, Vector2.one * .45f)) { selected = 1 - selected; PlayMechanicCue(MechanicCue.Click); }
        if (Event.current.type != EventType.Repaint) return;
        for (int i = 0; i < 2; i++) if (i != selected) Write(crates[i].localPosition + Vector3.back * .27f, .4f, .4f, .26f, "AB"[i].ToString(), true);
        Write(trolley.localPosition + Vector3.back * .09f, .4f, .3f, .2f, "AB"[selected].ToString(), true);
        Write(stick.localPosition + stick.localRotation * Vector3.back * .67f, .4f, .4f, .24f, "AB"[selected].ToString(), true);
    }
}
