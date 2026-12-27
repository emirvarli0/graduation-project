using UnityEngine;

/// <summary>Load balancing: feed the Line 3 memory panel without tripping the 100 A main fuse (GDD section 6).</summary>
public sealed class InvestigationFusePuzzle : InvestigationPuzzlePanel
{
    public const int Line3 = 5;
    private const int Limit = 100, CentralLoad = 70;
    private static readonly string[] Names = { "Aydınlatma", "Kazan pompası", "Yemekhane", "Havalandırma", "Bant 1-2", "Bant 3 hafıza paneli" };
    private static readonly int[] Loads = { 8, 12, 9, 7, 14, 10 };
    private static readonly bool[] Start = { false, false, true, true, true, false };

    private readonly bool[] on = (bool[])Start.Clone();
    private float dialLoad = 100f, dialVelocity;
    public bool IsOn(int line) => on[line];
    public int Total
    {
        get
        {
            int total = CentralLoad;
            for (int i = 0; i < Loads.Length; i++) if (on[i]) total += Loads[i];
            return total;
        }
    }

    protected override string Heading => "ANA ÜRETİM / SİGORTA PANOSU";
    protected override string Instructions => "100 A'i geçersen ana sigorta atar. Aydınlatma ve kazan pompası açık kalmalı; Bant 3 hafıza paneline güç ver, gereksiz hatları kapat.";
    protected override string Hint => "Şirket kurallarına göre 100 Amper'i aşarsan maaşından kesilir. Önce yemekhaneyi, havalandırmayı ve Bant 1-2'yi kapat.";
    protected override string SolvedText => "Bant 3 hafıza paneline güç gidiyor. Pano dengede.";
    protected override void ResetPieces() => Start.CopyTo(on, 0);

    public bool Toggle(int line)
    {
        if (Solved || line < 0 || line >= on.Length) return false;
        if (!on[line] && Total + Loads[line] > Limit)
        {
            feedback = "Çat! Ana sigorta atacaktı; şalter geri düştü.";
            PlayMechanicCue(MechanicCue.Spark);
            return false;
        }
        on[line] = !on[line];
        PlayMechanicCue(MechanicCue.Click);
        feedback = "";
        if (on[Line3] && on[0] && on[1] && Total == Limit) Solve();
        return true;
    }

    private void Solve()
    {
        MarkSolved();
        var level = FactoryInvestigationLevel.Instance;
        level.RecordEvidence("bolum0-power", "Bölüm 0 – Merkez şalteri", "Kırmızı kafesle mühürlü şalter fabrikanın elektriğinin %70'ini çekiyor.");
        level.RecordEvidence("bant3-powered", "Bant 3 paneline güç verildi", "Sigorta panosu dengelendi; Bant 3 hafıza paneli besleniyor.");
        FactoryAdventureSystem.Instance.ShowObservation(GetComponent<InvestigationSpot>(), "Bant 3 paneline güç gitti.\n\nAma şu mühürlü \"Bölüm 0 – Merkez\" şalteri... Fabrikanın elektriğinin yüzde yetmişini tek başına çekiyor.");
    }

    protected override bool DrawPuzzle(Rect area)
    {
        float gaugeWidth = Mathf.Min(170, area.width * .25f);
        float gaugeSize = Mathf.Min(gaugeWidth - 8, area.height * .54f);
        IndustrialUiArt.Label(new Rect(area.x, area.y, gaugeWidth, 24), "ANA BESLEME / 100 A", body);
        if (Event.current.type == EventType.Repaint) dialLoad = Mathf.SmoothDamp(dialLoad, Total, ref dialVelocity, .17f, Mathf.Infinity, Time.unscaledDeltaTime);
        IndustrialPuzzleUi.Gauge(new Rect(area.x + (gaugeWidth - gaugeSize) / 2, area.y + 25, gaugeSize, gaugeSize),
            Total, 120, "A", button, dialLoad);
        Rect sealedBox = new Rect(area.x + 5, area.y + 31 + gaugeSize, gaugeWidth - 10, Mathf.Max(44, area.height - gaugeSize - 62));
        IndustrialPuzzleUi.Switch(new Rect(sealedBox.x + 8, sealedBox.y, sealedBox.width - 16, Mathf.Min(54, sealedBox.height)), true, true);
        IndustrialUiArt.Label(new Rect(sealedBox.x, sealedBox.y + Mathf.Min(54, sealedBox.height) + 2, sealedBox.width, 40),
            "MÜHÜRLÜ MERKEZ · 70 A", body);

        float x0 = area.x + gaugeWidth + 12, rightWidth = area.width - gaugeWidth - 12;
        float column = rightWidth / 3f, row = area.height / 2f;
        for (int line = 0; line < on.Length; line++)
        {
            float x = x0 + (line % 3) * column, y = area.y + (line / 3) * row;
            IndustrialUiArt.Label(new Rect(x + 4, y, column - 8, 40), Names[line] + "\n" + Loads[line] + " A", body);
            Rect toggle = new Rect(x + 8, y + 42, column - 16, Mathf.Min(79, row - 69));
            IndustrialPuzzleUi.Switch(toggle, on[line], false);
            IndustrialUiArt.Label(new Rect(toggle.x, toggle.yMax + 2, toggle.width, 22), on[line] ? "AÇIK" : "KAPALI", body);
            if (GUI.Button(toggle, GUIContent.none, GUIStyle.none))
            {
                Toggle(line);
                if (Solved) return false;
            }
        }
        return true;
    }
}
