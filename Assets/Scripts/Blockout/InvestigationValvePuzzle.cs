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
                return false;
            }
        }
        for (int i = 0; i < 2; i++) pressure[Valves[valve, i]] += direction * Step;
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
        for (int line = 0; line < 3; line++)
            GUI.Label(new Rect(area.x, area.y + line * 30, area.width, 28), LineNames[line] + ":  " + pressure[line] + " PSI   (" + Targets[line] + ")", body);
        for (int valve = 0; valve < 3; valve++)
        {
            float y = area.y + 102 + valve * 46;
            GUI.Label(new Rect(area.x, y + 6, area.width - 240, 30), "Vana " + (valve + 1) + ":  " + LineNames[Valves[valve, 0]] + " + " + LineNames[Valves[valve, 1]], body);
            if (GUI.Button(new Rect(area.xMax - 220, y, 105, 36), "Kıs  -10", button)) { Turn(valve, -1); return false; }
            if (GUI.Button(new Rect(area.xMax - 105, y, 105, 36), "Aç  +10", button)) { Turn(valve, 1); return false; }
        }
        return true;
    }
}
