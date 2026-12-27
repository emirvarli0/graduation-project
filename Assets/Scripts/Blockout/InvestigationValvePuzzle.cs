using UnityEngine;

/// <summary>Boiler room puzzle: every valve moves two steam lines at once (GDD Chapter 1, puzzle 4).</summary>
[RequireComponent(typeof(InvestigationSpot))]
public sealed class InvestigationValvePuzzle : MonoBehaviour
{
    public const int Production = 0, Showers = 1, Central = 2;
    private const int Step = 10, ProductionTarget = 60, ShowerTarget = 80, CentralLimit = 90, Max = 120;
    private static readonly int[,] Valves = { { Production, Showers }, { Showers, Central }, { Production, Central } };
    private static readonly string[] LineNames = { "Üretim Isıtma", "Duşlar", "Merkez Tahliye" };
    private static readonly string[] Targets = { "hedef 60", "hedef 80", "en fazla 90" };
    private static readonly int[] Start = { 50, 30, 70 };

    public static bool AnyOpen => open != null;
    private static InvestigationValvePuzzle open;

    public string requiredEvidence = "ziya-tea";
    [TextArea(2, 4)] public string notReadyText = "Vanalarla rastgele oynamak istemiyorum. Önce Usta Ziya'yla konuşmalıyım.";
    [TextArea(2, 8)] public string testimony;
    public InvestigationSpot witness;

    private readonly int[] pressure = (int[])Start.Clone();
    private string feedback = "";
    private float openedAt;
    private GUIStyle heading, body, button;
    private Texture2D panel;

    public bool Solved { get; private set; }
    public int Pressure(int line) => pressure[line];

    public void Open(FactoryInvestigationLevel level, FactoryAdventureSystem inventory)
    {
        level.player.Stop();
        var spot = GetComponent<InvestigationSpot>();
        if (Solved) { inventory.ShowObservation(spot.title, "Basınçlar dengede. Buhar duşlara ulaşıyor.", true); return; }
        if (!level.HasEvidence(requiredEvidence)) { inventory.ShowObservation(spot.title, notReadyText, true); return; }
        level.ClosePanels();
        open = this;
        openedAt = Time.unscaledTime;
        feedback = "";
    }

    public static void Close() => open = null;

    public void ResetValves()
    {
        if (Solved) return;
        Start.CopyTo(pressure, 0);
        feedback = "Vanalar başlangıç konumunda.";
    }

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
        Solved = true;
        Close();
        var level = FactoryInvestigationLevel.Instance;
        level.RecordEvidence("ziya-testimony", "Usta Ziya'nın tanıklığı", testimony);
        level.RecordEvidence("showers-steam", "Duşlara buhar geldi", "Vana hattı dengelendi; sıcak buhar artık Duşlar odasına ulaşıyor.");
        if (witness == null) return;
        var use = witness.GetComponent<InvestigationItemUse>();
        if (use != null) use.alreadyUsedText = testimony;
        FactoryAdventureSystem.Instance.ShowObservation(witness, testimony);
    }

    private void Update()
    {
        if (open == this && InvestigationInput.EscapePressed) Close();
    }

    private void OnDisable()
    {
        if (open == this) Close();
    }

    private void OnGUI()
    {
        if (open != this) return;
        if (heading == null)
        {
            panel = new Texture2D(1, 1);
            panel.SetPixel(0, 0, new Color(.04f, .075f, .085f, .97f));
            panel.Apply();
            body = new GUIStyle(GUI.skin.label) { fontSize = 17, wordWrap = true, normal = { textColor = new Color(.91f, .89f, .81f) } };
            heading = new GUIStyle(body) { fontSize = 23, fontStyle = FontStyle.Bold, normal = { textColor = new Color(.96f, .78f, .46f) } };
            button = new GUIStyle(GUI.skin.button) { fontSize = 16 };
        }
        float w = Mathf.Min(760, Screen.width - 32), h = Mathf.Min(470, Screen.height - 32);
        Rect r = new Rect((Screen.width - w) / 2, (Screen.height - h) / 2, w, h);
        GUI.DrawTexture(r, panel);
        float x = r.x + 24, width = r.width - 48;
        GUI.Label(new Rect(x, r.y + 16, width, 34), "KAZAN DAİRESİ / VANA DENGELEME", heading);
        GUI.Label(new Rect(x, r.y + 56, width, 48), "Her vana iki hattı birden etkiler. Duşları 80, üretimi 60 PSI'a getir; Merkez hattını zorlama.", body);

        for (int line = 0; line < 3; line++)
            GUI.Label(new Rect(x, r.y + 112 + line * 30, width, 28), LineNames[line] + ":  " + pressure[line] + " PSI   (" + Targets[line] + ")", body);

        for (int valve = 0; valve < 3; valve++)
        {
            float y = r.y + 214 + valve * 46;
            GUI.Label(new Rect(x, y + 6, width - 240, 30), "Vana " + (valve + 1) + ":  " + LineNames[Valves[valve, 0]] + " + " + LineNames[Valves[valve, 1]], body);
            // Turning can solve and close the panel, so stop drawing right away.
            if (GUI.Button(new Rect(r.xMax - 244, y, 105, 36), "Kıs  -10", button)) { Turn(valve, -1); return; }
            if (GUI.Button(new Rect(r.xMax - 129, y, 105, 36), "Aç  +10", button)) { Turn(valve, 1); return; }
        }

        string hint = Time.unscaledTime - openedAt > 60f ? "Bakım el kitabı: Önce 3. vanayı iki kez kıs. Sonrası 1 ve 2'de." : "";
        GUI.Label(new Rect(x, r.y + 356, width, 48), feedback.Length > 0 ? feedback : hint, body);
        if (GUI.Button(new Rect(x, r.yMax - 52, 130, 36), "Sıfırla", button)) ResetValves();
        if (GUI.Button(new Rect(r.xMax - 154, r.yMax - 52, 130, 36), "Geri", button)) Close();
    }

    private void OnDestroy()
    {
        if (panel != null) Destroy(panel);
    }
}
