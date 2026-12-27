using UnityEngine;

/// <summary>Boiler room puzzle: every valve moves two steam lines at once (GDD Chapter 1, puzzle 4).</summary>
public sealed class InvestigationValvePuzzle : InvestigationPuzzlePanel
{
    public const int Production = 0, Showers = 1, Central = 2;
    private const int Step = 10, ProductionTarget = 60, ShowerTarget = 80, CentralLimit = 90, Max = 120;
    private static readonly int[,] Valves = { { Production, Showers }, { Showers, Central }, { Production, Central } };
    private static readonly string[] LineNames = { "Üretim Isıtma", "Duşlar", "Merkez Tahliye" };
    private static readonly string[] Targets = { "hedef 60", "hedef 80", "en fazla 90" };
    private static readonly int[] Start = { 50, 30, 70 };

    [TextArea(2, 8)] public string testimony;
    public InvestigationSpot witness;

    private readonly int[] pressure = (int[])Start.Clone();
    private readonly float[] dialPressure = { 50f, 30f, 70f };
    private readonly float[] dialVelocity = new float[3];
    public int Pressure(int line) => pressure[line];

    protected override string Heading => "KAZAN DAİRESİ / VANA DENGELEME";
    protected override string Instructions => "Her vana iki hattı birden etkiler. Duşları 80, üretimi 60 PSI'a getir; Merkez hattını zorlama.";
    protected override string Hint => "Önce 3. vanayı iki kez kıs. Sonrası 1 ve 2'de.";
    protected override string SolvedText => "Basınçlar dengede. Buhar duşlara ulaşıyor.";
    protected override void ResetPieces() => Start.CopyTo(pressure, 0);

    /// <summary>direction is +1 to open the valve, -1 to close it. Unsafe turns are refused.</summary>
    public bool Turn(int valve, int direction)
    {
        if (Solved || valve < 0 || valve > 2 || (direction != 1 && direction != -1)) return false;
        for (int i = 0; i < 2; i++)
        {
            int line = Valves[valve, i];
            int next = pressure[line] + direction * Step;
            if (next < 0 || next > (line == Central ? CentralLimit : Max))
            {
                feedback = "Tısss! " + LineNames[line] + " hattı bunu kaldırmaz. Vana yerine döndü.";
                PlayMechanicCue(MechanicCue.Steam);
                return false;
            }
        }
        for (int i = 0; i < 2; i++) pressure[Valves[valve, i]] += direction * Step;
        PlayMechanicCue(MechanicCue.Click);
        feedback = "";
        if (pressure[Production] == ProductionTarget && pressure[Showers] == ShowerTarget) Solve();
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

    protected override bool DrawPuzzle(Rect area)
    {
        float column = area.width / 3f;
        var centred = new GUIStyle(body) { alignment = TextAnchor.MiddleCenter };
        float gaugeSize = Mathf.Min(column - 22, (area.height - 86) * .55f);
        float wheelSize = Mathf.Min(column - 28, area.height - gaugeSize - 82);
        for (int line = 0; line < 3; line++)
        {
            float x = area.x + column * line;
            IndustrialUiArt.Label(new Rect(x, area.y, column, 24), LineNames[line] + " • " + Targets[line], centred);
            Rect gauge = new Rect(x + (column - gaugeSize) * .5f, area.y + 24, gaugeSize, gaugeSize);
            if (Event.current.type == EventType.Repaint) dialPressure[line] = Mathf.SmoothDamp(dialPressure[line], pressure[line], ref dialVelocity[line], .2f, Mathf.Infinity, Time.unscaledDeltaTime);
            IndustrialPuzzleUi.Gauge(gauge, pressure[line], Max, "PSI", button, dialPressure[line]);

            float wheelY = gauge.yMax + 18;
            Rect wheel = new Rect(x + (column - wheelSize) * .5f, wheelY, wheelSize, wheelSize);
            IndustrialPuzzleUi.Line(new Vector2(gauge.center.x, gauge.yMax - 3),
                new Vector2(wheel.center.x, wheel.y + 4), 11, new Color32(119, 93, 61, 255));
            float angle = (dialPressure[Valves[line, 0]] + dialPressure[Valves[line, 1]]) * 3.6f;
            IndustrialPuzzleUi.Wheel(wheel, angle);
            var association = new GUIStyle(centred) { fontSize = 13 };
            string affected = line == 0 ? "Üretim + Duşlar" : line == 1 ? "Duşlar + Merkez" : "Üretim + Merkez";
            IndustrialUiArt.Label(new Rect(x, wheel.y - 17, column, 22), "VANA " + (line + 1) + " / " + affected, association);
            Rect minus = new Rect(wheel.x, wheel.y, wheel.width / 2, wheel.height);
            Rect plus = new Rect(wheel.center.x, wheel.y, wheel.width / 2, wheel.height);
            bool decrease = GUI.Button(minus, GUIContent.none, GUIStyle.none);
            bool increase = GUI.Button(plus, GUIContent.none, GUIStyle.none);
            float controlWidth = (column - 22) / 2;
            Rect low = new Rect(x + 10, wheel.yMax + 3, controlWidth, 28);
            Rect high = new Rect(low.xMax + 2, low.y, controlWidth, 28);
            decrease |= IndustrialUiArt.PaperButton(low, "KIS -10", button);
            increase |= IndustrialUiArt.PaperButton(high, "AÇ +10", button);
            if (decrease) { Turn(line, -1); if (Solved) return false; }
            if (increase) { Turn(line, 1); if (Solved) return false; }
        }
        return true;
    }
}
