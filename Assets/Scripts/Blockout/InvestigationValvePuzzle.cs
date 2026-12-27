using UnityEngine;

/// <summary>Boiler room puzzle: every valve moves two steam lines at once (GDD Chapter 1, puzzle 4).</summary>
public sealed class InvestigationValvePuzzle : InvestigationPuzzlePanel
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
    private const float SettleTime = 1.1f;
    private ToonPuzzleStage stage;
    private float settledAt = -1f, refusedAt = -10f;
    private int refusedValve;
    private bool Settling => settledAt >= 0f && !Solved;

    private readonly float[] dialPressure = { 50f, 30f, 70f };
    private readonly float[] dialVelocity = new float[3];
    public int Pressure(int line) => pressure[line];

    protected override bool DrawsOwnFaults => true;
    protected override string Heading => "KAZAN DAİRESİ / VANA DENGELEME";
    protected override string Instructions => "Her vana iki hattı birden etkiler. Duşları 80, üretimi 60 PSI'a getir; Merkez hattını zorlama. Boruları izle.";
    protected override string Hint => "Önce 3. vanayı iki kez kıs. Sonrası 1 ve 2'de.";
    protected override string SolvedText => "Basınçlar dengede. Buhar duşlara ulaşıyor.";
    protected override void ResetPieces() { if (!Settling) Start.CopyTo(pressure, 0); }

    /// <summary>direction is +1 to open the valve, -1 to close it. Unsafe turns are refused.</summary>
    public bool Turn(int valve, int direction)
    {
        if (Solved || Settling || valve < 0 || valve > 2 || (direction != 1 && direction != -1)) return false;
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
                return false;
            }
        }
        for (int i = 0; i < 2; i++) pressure[Valves[valve, i]] += direction * Step;
        wheelTurn[valve] += direction * 90f;
        PlayMechanicCue(MechanicCue.Click);
        feedback = "";
        if (pressure[Production] == ProductionTarget && pressure[Showers] == ShowerTarget)
        {
            // Let the needles reach the green before the window closes.
            settledAt = Time.unscaledTime;
            feedback = "Hat dengelendi. Buhar duşlara yürüyor.";
        }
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
    private const float DialStart = -130f, DialSweep = 260f, PipeZ = -.16f, WheelZ = -.42f;
    private static readonly Vector3[] Gauges = { new Vector3(-2.95f, .93f, 0), new Vector3(0, .93f, 0), new Vector3(2.95f, .93f, 0) };
    private static readonly Vector3[] Wheels = { new Vector3(-1.48f, -.47f, 0), new Vector3(1.48f, -.47f, 0), new Vector3(0, -1.06f, 0) };
    private static readonly ToonPuzzleStage.Paint[] PipePaints = { ToonPuzzleStage.Copper, ToonPuzzleStage.Steel, ToonPuzzleStage.Brass };
    private readonly Transform[] needles = new Transform[3], lamps = new Transform[3], wheels = new Transform[3], puffs = new Transform[6];
    private readonly Transform[,] keys = new Transform[3, 2];
    private readonly float[] wheelTurn = new float[3], wheelAngle = new float[3], wheelVelocity = new float[3];
    private readonly float[,] keyPress = new float[3, 2];
    private int hoveredKey = -1;
    private GUIStyle dialText, plateText, keyText;

    private static float DialAngle(float value) => DialStart + DialSweep * Mathf.Clamp01(value / Max);

    private void BuildStage()
    {
        stage = new ToonPuzzleStage("Vana panosu", 1.77f, FactoryInvestigationLevel.Instance.transform);
        stage.Add("Wall", ToonMesh.Box(new Vector3(14f, 7f, .2f), .02f), ToonPuzzleStage.EnamelDark, new Vector3(0, 0, .24f), ink: 0);
        stage.Add("Panel", ToonMesh.Box(new Vector3(8.2f, 3.38f, .2f), .05f), ToonPuzzleStage.Enamel, new Vector3(0, 0, .1f), ink: .025f);
        foreach (float x in new[] { -3.95f, 3.95f })
        foreach (float y in new[] { -1.54f, 1.54f })
            stage.Add("Bolt", ToonMesh.Disc(.065f, .08f), ToonPuzzleStage.Brass, new Vector3(x, y, -.03f), shadowZ: 0);

        // Each valve has its own pipe colour, leading to the two lines it changes.
        Run(0, new Vector2(-2.72f, -.47f), new Vector2(-2.72f, .5f));
        Run(0, new Vector2(-.26f, -.47f), new Vector2(-.26f, .5f));
        Run(1, new Vector2(.26f, -.47f), new Vector2(.26f, .5f));
        Run(1, new Vector2(2.72f, -.47f), new Vector2(2.72f, .5f));
        Run(2, new Vector2(-3.24f, -1.06f), new Vector2(-3.24f, .5f));
        Run(2, new Vector2(3.24f, -1.06f), new Vector2(3.24f, .5f));
        for (int i = 0; i < 3; i++) { BuildGauge(i); BuildValve(i); }
        for (int i = 0; i < puffs.Length; i++)
        {
            puffs[i] = stage.Add("Steam", ToonMesh.Sphere(.2f, 16), ToonPuzzleStage.Steam, Vector3.zero);
            puffs[i].gameObject.SetActive(false);
        }
    }

    private void Run(int valve, Vector2 elbow, Vector2 end)
    {
        const float radius = .085f;
        var paint = PipePaints[valve];
        var corner = new Vector3(elbow.x, elbow.y, PipeZ);
        stage.Pipe(new Vector3(Wheels[valve].x, Wheels[valve].y, PipeZ), corner, radius, paint, 0);
        stage.Pipe(corner, new Vector3(end.x, end.y, PipeZ), radius, paint, 0);
        stage.Add("Elbow", ToonMesh.Sphere(radius * 1.45f), paint, corner);
        stage.Add("Collar", ToonMesh.Disc(radius * 1.5f, .09f), paint, new Vector3(elbow.x, elbow.y + .22f, PipeZ), null,
            Quaternion.Euler(90, 0, 0));
    }

    private void BuildGauge(int line)
    {
        Transform gauge = stage.Group("Gauge " + LineNames[line], Gauges[line]);
        stage.Add("Case", ToonMesh.Lathe(48, new Vector2(.49f, -.24f), new Vector2(.53f, -.34f), new Vector2(.59f, -.34f),
            new Vector2(.64f, -.26f), new Vector2(.64f, 0)), ToonPuzzleStage.Brass, Vector3.zero, gauge, ink: .022f, shadowZ: 0);
        stage.Add("Face", ToonMesh.Disc(.53f, .04f, .005f, 48), ToonPuzzleStage.Cream, new Vector3(0, 0, -.22f), gauge, ink: 0);
        // Painted zones show the goal on the dial itself.
        bool limit = line == Central;
        float target = line == Production ? ProductionTarget : ShowerTarget;
        stage.Add("Zone", ToonMesh.Band(.37f, .47f, DialAngle(limit ? CentralLimit : target - 5), DialAngle(limit ? Max : target + 5)),
            limit ? ToonPuzzleStage.Red : ToonPuzzleStage.Green, new Vector3(0, 0, -.244f), gauge, ink: 0);
        for (int i = 0; i <= 12; i++)
        {
            float angle = DialAngle(i * 10);
            bool major = i % 3 == 0;
            stage.Add("Tick", ToonMesh.Box(new Vector3(major ? .022f : .012f, major ? .10f : .06f, .004f), .001f), ToonPuzzleStage.Ink,
                ToonMesh.Clock(angle) * (major ? .42f : .44f) + Vector3.back * .249f, gauge, Quaternion.Euler(0, 0, -angle), 0);
        }
        needles[line] = stage.Group("Needle", new Vector3(0, 0, -.27f), gauge);
        stage.Add("Blade", ToonMesh.Box(new Vector3(.034f, .44f, .015f), .004f), ToonPuzzleStage.Red, new Vector3(0, .15f, 0), needles[line], ink: .006f);
        stage.Add("Pivot", ToonMesh.Disc(.055f, .05f, .012f, 24), ToonPuzzleStage.Brass, new Vector3(0, 0, -.02f), needles[line], ink: .008f);
        stage.Add("Plate", ToonMesh.Box(new Vector3(1.9f, .27f, .08f), .025f), ToonPuzzleStage.Cream, new Vector3(0, -.80f, -.30f), gauge, ink: .016f, shadowZ: 0);
        stage.Add("Lamp socket", ToonMesh.Disc(.115f, .12f), ToonPuzzleStage.Steel, new Vector3(.74f, .47f, -.06f), gauge, shadowZ: 0);
        lamps[line] = stage.Add("Lamp", ToonMesh.Sphere(.08f), ToonPuzzleStage.Dull, new Vector3(.74f, .47f, -.13f), gauge, ink: .012f);
    }

    private void BuildValve(int valve)
    {
        Vector3 at = Wheels[valve];
        stage.Add("Valve body", ToonMesh.Lathe(32, new Vector2(0, -.30f), new Vector2(.15f, -.30f), new Vector2(.19f, -.25f), new Vector2(.24f, 0)),
            PipePaints[valve], at, shadowZ: 0);
        wheels[valve] = stage.Group("Wheel", at + Vector3.forward * WheelZ);
        stage.Add("Rim", ToonMesh.Torus(.33f, .055f), ToonPuzzleStage.Red, Vector3.zero, wheels[valve]);
        for (int i = 0; i < 3; i++)
            stage.Add("Spoke", ToonMesh.Box(new Vector3(.62f, .07f, .05f), .015f), ToonPuzzleStage.Red, Vector3.zero, wheels[valve], Quaternion.Euler(0, 0, i * 60f));
        // A cream mark on the rim makes each quarter turn visible.
        stage.Add("Mark", ToonMesh.Box(new Vector3(.07f, .14f, .03f), .01f), ToonPuzzleStage.Cream, new Vector3(0, .33f, -.055f), wheels[valve], ink: .008f);
        stage.Add("Hub", ToonMesh.Disc(.13f, .12f, .03f, 28), ToonPuzzleStage.Brass, new Vector3(0, 0, -.05f), wheels[valve]);
        for (int side = 0; side < 2; side++)
        {
            Vector3 key = KeyPosition(valve, side);
            stage.Add("Key ring", ToonMesh.Disc(.215f, .14f, .03f), ToonPuzzleStage.Dull, new Vector3(key.x, key.y, -.22f), shadowZ: 0);
            keys[valve, side] = stage.Add("Key", ToonMesh.Disc(.165f, .14f, .035f), side == 0 ? ToonPuzzleStage.Red : ToonPuzzleStage.Green, key);
        }
    }

    private static Vector3 KeyPosition(int valve, int side) => Wheels[valve] + new Vector3(side == 0 ? -.71f : .71f, 0, -.32f);

    protected override void Update()
    {
        base.Update();
        if (Settling && Time.unscaledTime - settledAt > SettleTime) Solve();
        if (stage == null) return;
        stage.Tick(IsOpen);
        if (!IsOpen) return;
        float now = Time.unscaledTime, dt = Time.unscaledDeltaTime, refused = now - refusedAt;
        for (int i = 0; i < 3; i++)
        {
            dialPressure[i] = Mathf.SmoothDamp(dialPressure[i], pressure[i], ref dialVelocity[i], .2f, Mathf.Infinity, dt);
            bool strained = refused < .6f && (Valves[refusedValve, 0] == i || Valves[refusedValve, 1] == i);
            float tremble = strained ? Mathf.Sin(now * 70f) * 5f * (1f - refused / .6f) : Mathf.Sin(now * 2.3f + i) * .6f;
            needles[i].localRotation = Quaternion.Euler(0, 0, -DialAngle(dialPressure[i]) + tremble);
            bool good = i == Central ? pressure[i] <= CentralLimit : pressure[i] == (i == Production ? ProductionTarget : ShowerTarget);
            stage.Repaint(lamps[i], strained ? ToonPuzzleStage.Red : good ? ToonPuzzleStage.Green : ToonPuzzleStage.Dull);

            wheelAngle[i] = Mathf.SmoothDamp(wheelAngle[i], wheelTurn[i], ref wheelVelocity[i], .13f, Mathf.Infinity, dt);
            float kick = refused < .4f && refusedValve == i ? Mathf.Sin(refused / .4f * Mathf.PI * 3f) * 9f * (1f - refused / .4f) : 0f;
            // Opening turns towards the player's right, matching the + key.
            wheels[i].localRotation = Quaternion.Euler(0, 0, -wheelAngle[i] + kick);
            for (int side = 0; side < 2; side++)
            {
                keyPress[i, side] = Mathf.MoveTowards(keyPress[i, side], 0f, dt * 5f);
                float raise = hoveredKey == i * 2 + side && !Settling ? 1.1f : 1f;
                keys[i, side].localPosition = KeyPosition(i, side) + Vector3.forward * .08f * keyPress[i, side];
                keys[i, side].localScale = Vector3.Lerp(keys[i, side].localScale, new Vector3(raise, raise, 1f), dt * 14f);
            }
        }
        for (int i = 0; i < puffs.Length; i++)
        {
            float t = (refused - i * .05f) / .75f;
            bool visible = t > 0f && t < 1f;
            if (puffs[i].gameObject.activeSelf != visible) puffs[i].gameObject.SetActive(visible);
            if (!visible) continue;
            puffs[i].localPosition = Wheels[refusedValve] + new Vector3((i - 2.5f) * .16f * (1f + t), .1f + t * (.7f + i % 3 * .16f), -.7f);
            puffs[i].localScale = Vector3.one * Mathf.Sin(t * Mathf.PI) * (.8f + i % 2 * .35f);
        }
    }

    protected override bool DrawPuzzle(Rect area)
    {
        if (stage == null) BuildStage();
        if (dialText == null)
        {
            dialText = IndustrialUiArt.StableText(new GUIStyle(button) { wordWrap = false });
            plateText = new GUIStyle(dialText);
            keyText = IndustrialUiArt.StableText(new GUIStyle(dialText), IndustrialUiArt.Parchment);
        }
        stage.Draw(area);
        dialText.fontSize = Mathf.Max(8, Mathf.RoundToInt(stage.Scale * .15f));
        plateText.fontSize = Mathf.Max(8, Mathf.RoundToInt(stage.Scale * .135f));
        keyText.fontSize = Mathf.Max(10, Mathf.RoundToInt(stage.Scale * .26f));
        for (int i = 0; i < 3; i++)
        {
            stage.Label(Gauges[i] + new Vector3(0, -.24f, -.25f), .9f, .22f, pressure[i].ToString(), dialText);
            stage.Label(Gauges[i] + new Vector3(0, -.80f, -.35f), 1.9f, .27f, Plates[i], plateText);
            stage.Label(Wheels[i] + new Vector3(0, 0, WheelZ - .12f), .3f, .3f, (i + 1).ToString(), dialText);
        }

        int over = -1;
        for (int i = 0; i < 3; i++)
        for (int side = 0; side < 2; side++)
        {
            Vector3 key = KeyPosition(i, side) + Vector3.back * .08f;
            stage.Label(key, .4f, .4f, side == 0 ? "–" : "+", keyText);
            // Either half of the wheel does the same as the key beside it.
            bool wheelHalf = stage.Over(Wheels[i] + Vector3.forward * WheelZ, .42f) &&
                Event.current.mousePosition.x < stage.Point(Wheels[i] + Vector3.forward * WheelZ).x == (side == 0);
            if (!wheelHalf && !stage.Over(key, .21f)) continue;
            over = i * 2 + side;
            if (!ToonPuzzleStage.Pressed(true)) continue;
            keyPress[i, side] = 1f;
            Turn(i, side == 0 ? -1 : 1);
        }
        if (Event.current.type == EventType.Repaint) hoveredKey = over;
        return true;
    }

    private void OnDestroy() => stage?.Dispose();
}
