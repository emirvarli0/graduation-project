using UnityEngine;
using Stage = ToonPuzzleStage;

/// <summary>Boiler room puzzle: every valve moves two steam lines at once (GDD Chapter 1, puzzle 4).</summary>
public sealed class InvestigationValvePuzzle : ToonPuzzlePanel
{
    public const int Production = 0, Showers = 1, Central = 2;
    private const int Step = 10, ProductionTarget = 60, ShowerTarget = 80, CentralLimit = 90, Max = 120;
    private static readonly int[,] Valves = { { Production, Showers }, { Showers, Central }, { Production, Central } };
    private static readonly string[] LineNames = { "Üretim Isıtma", "Duşlar", "Merkez Tahliye" };
    private static readonly string[] Plates = { "Üretim · hedef 60", "Duşlar · hedef 80", "Merkez · en çok 90" };
    private static readonly int[] Start = { 50, 30, 70 };

    [TextArea(2, 8)] public string testimony;
    public InvestigationSpot witness;

    private readonly int[] pressure = (int[])Start.Clone();
    private float refusedAt = -10f;
    private int refusedValve;
    public int Pressure(int line) => pressure[line];

    protected override string Heading => "KAZAN DAİRESİ / VANA DENGELEME";
    protected override string Instructions => "Her vana iki hattı birden etkiler. Duşları 80, üretimi 60 PSI'a getir; Merkez hattını zorlama. Boruları izle.";
    protected override string Hint => "Önce 3. vanayı iki kez kıs. Sonrası 1 ve 2'de.";
    protected override string SolvedText => "Basınçlar dengede. Buhar duşlara ulaşıyor.";
    protected override void ResetPieces() => Start.CopyTo(pressure, 0);

    /// <summary>direction is +1 to open the valve, -1 to close it. Unsafe turns are refused.</summary>
    public bool Turn(int valve, int direction)
    {
        if (Solved || Locked || valve < 0 || valve > 2 || (direction != 1 && direction != -1)) return false;
        for (int i = 0; i < 2; i++)
        {
            int line = Valves[valve, i];
            int next = pressure[line] + direction * Step;
            if (next < 0 || next > (line == Central ? CentralLimit : Max))
            {
                feedback = "Tısss! " + LineNames[line] + " hattı bunu kaldırmaz. Vana yerine döndü.";
                PlayMechanicCue(MechanicCue.Steam);
                refusedAt = Time.unscaledTime;
                refusedValve = valve;
                if (stage != null) Burst(Wheels[valve] + new Vector3(0, .1f, -.7f), true);
                return false;
            }
        }
        for (int i = 0; i < 2; i++) pressure[Valves[valve, i]] += direction * Step;
        wheelTurn[valve] += direction * 90f;
        PlayMechanicCue(MechanicCue.Click);
        feedback = "";
        if (pressure[Production] == ProductionTarget && pressure[Showers] == ShowerTarget)
            Settle("Hat dengelendi. Buhar duşlara yürüyor.", Solve);
        return true;
    }

    private void Solve()
    {
        MarkSolved();
        var level = FactoryInvestigationLevel.Instance;
        level.RecordEvidence("ziya-testimony", "Usta Ziya'nın tanıklığı", testimony);
        level.RecordEvidence("showers-steam", "Duşlara buhar geldi", "Vana hattı dengelendi; sıcak buhar artık Duşlar odasına ulaşıyor.");
        if (witness == null) return;
        var use = witness.GetComponent<InvestigationItemUse>();
        if (use != null) use.alreadyUsedText = testimony;
        FactoryAdventureSystem.Instance.ShowObservation(witness, testimony);
    }

    // ---- Boiler panel model ------------------------------------------------
    private const float PipeZ = -.16f, WheelZ = -.42f;
    private static readonly Vector3[] Gauges = { new Vector3(-2.95f, .93f, 0), new Vector3(0, .93f, 0), new Vector3(2.95f, .93f, 0) };
    private static readonly Vector3[] Wheels = { new Vector3(-1.48f, -.47f, 0), new Vector3(1.48f, -.47f, 0), new Vector3(0, -1.06f, 0) };
    private static readonly Stage.Paint[] PipePaints = { Stage.Copper, Stage.Steel, Stage.Brass };
    private readonly Dial[] dials = new Dial[3];
    private readonly Transform[] lamps = new Transform[3], wheels = new Transform[3];
    private readonly Key[,] keys = new Key[3, 2];
    private readonly float[] wheelTurn = new float[3], wheelAngle = new float[3], wheelVelocity = new float[3];

    private protected override void Build()
    {
        Backdrop(Stage.Enamel, Stage.EnamelDark);
        // Each valve has its own pipe colour, leading to the two lines it changes.
        Run(0, new Vector2(-2.72f, -.47f));
        Run(0, new Vector2(-.26f, -.47f));
        Run(1, new Vector2(.26f, -.47f));
        Run(1, new Vector2(2.72f, -.47f));
        Run(2, new Vector2(-3.24f, -1.06f));
        Run(2, new Vector2(3.24f, -1.06f));
        for (int i = 0; i < 3; i++)
        {
            int line = i;
            // Painted zones show the goal on the dial itself.
            float target = line == Production ? ProductionTarget : ShowerTarget;
            dials[i] = AddDial(Gauges[i], 1f, Max, 10, 3, pressure[i], line == Central
                ? new Zone(CentralLimit, Max, Stage.Red) : new Zone(target - 5, target + 5, Stage.Green));
            Caption(Gauges[i] + new Vector3(0, -.24f, -.25f), .9f, .22f, .15f, () => pressure[line].ToString());
            Plate(Gauges[i] + new Vector3(0, -.80f, -.30f), 1.9f, () => Plates[line]);
            lamps[i] = Lamp(Gauges[i] + new Vector3(.74f, .47f, 0));
            BuildValve(i);
        }
    }

    private void Run(int valve, Vector2 elbow)
    {
        const float radius = .085f;
        var paint = PipePaints[valve];
        var corner = new Vector3(elbow.x, elbow.y, PipeZ);
        stage.Pipe(new Vector3(Wheels[valve].x, Wheels[valve].y, PipeZ), corner, radius, paint, 0);
        stage.Pipe(corner, new Vector3(elbow.x, .5f, PipeZ), radius, paint, 0);
        stage.Add("Elbow", ToonMesh.Sphere(radius * 1.45f), paint, corner);
        stage.Add("Collar", ToonMesh.Disc(radius * 1.5f, .09f), paint, new Vector3(elbow.x, elbow.y + .22f, PipeZ), null,
            Quaternion.Euler(90, 0, 0));
    }

    private void BuildValve(int valve)
    {
        Vector3 at = Wheels[valve];
        stage.Add("Valve body", ToonMesh.Lathe(32, new Vector2(0, -.30f), new Vector2(.15f, -.30f), new Vector2(.19f, -.25f), new Vector2(.24f, 0)),
            PipePaints[valve], at, shadowZ: 0);
        wheels[valve] = stage.Group("Wheel", at + Vector3.forward * WheelZ);
        stage.Add("Rim", ToonMesh.Torus(.33f, .055f), Stage.Red, Vector3.zero, wheels[valve]);
        for (int i = 0; i < 3; i++)
            stage.Add("Spoke", ToonMesh.Box(new Vector3(.62f, .07f, .05f), .015f), Stage.Red, Vector3.zero, wheels[valve], Quaternion.Euler(0, 0, i * 60f));
        // A cream mark on the rim makes each quarter turn visible.
        stage.Add("Mark", ToonMesh.Box(new Vector3(.07f, .14f, .03f), .01f), Stage.Cream, new Vector3(0, .33f, -.055f), wheels[valve], ink: .008f);
        stage.Add("Hub", ToonMesh.Disc(.13f, .12f, .03f, 28), Stage.Brass, new Vector3(0, 0, -.05f), wheels[valve]);
        Caption(at + Vector3.forward * (WheelZ - .12f), .3f, .3f, .15f, () => (valve + 1).ToString());
        for (int side = 0; side < 2; side++)
            keys[valve, side] = AddKey(side == 0 ? "–" : "+", at + new Vector3(side == 0 ? -.71f : .71f, 0, 0), Vector2.one * .33f,
                side == 0 ? Stage.Red : Stage.Green, .26f, round: true);
    }

    private protected override void Animate(float dt)
    {
        float now = Time.unscaledTime, refused = now - refusedAt;
        for (int i = 0; i < 3; i++)
        {
            bool strained = refused < .6f && (Valves[refusedValve, 0] == i || Valves[refusedValve, 1] == i);
            Aim(dials[i], pressure[i], dt, strained ? 5f * (1f - refused / .6f) : 0f);
            bool good = i == Central ? pressure[i] <= CentralLimit : pressure[i] == (i == Production ? ProductionTarget : ShowerTarget);
            stage.Repaint(lamps[i], strained ? Stage.Red : good ? Stage.Green : Stage.Dull);

            wheelAngle[i] = Mathf.SmoothDamp(wheelAngle[i], wheelTurn[i], ref wheelVelocity[i], .13f, Mathf.Infinity, dt);
            float kick = refused < .4f && refusedValve == i ? Mathf.Sin(refused / .4f * Mathf.PI * 3f) * 9f * (1f - refused / .4f) : 0f;
            // Opening turns towards the player's right, matching the + key.
            wheels[i].localRotation = Quaternion.Euler(0, 0, -wheelAngle[i] + kick);
        }
    }

    private protected override void Interact()
    {
        for (int i = 0; i < 3; i++)
        for (int side = 0; side < 2; side++)
        {
            // Either half of the wheel does the same as the key beside it.
            Vector3 wheel = Wheels[i] + Vector3.forward * WheelZ;
            bool half = stage.Over(wheel, .42f) && Event.current.mousePosition.x < stage.Point(wheel).x == (side == 0);
            if (Clicked(keys[i, side], half)) Turn(i, side == 0 ? -1 : 1);
        }
    }
}
