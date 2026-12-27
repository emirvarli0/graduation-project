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
            return false;
        }
        on[line] = !on[line];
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
        GUI.Label(new Rect(area.x, area.y + 6, area.width, 26), "AMPERMETRE:  " + Total + " / " + Limit + " A", body);
        for (int i = 0; i < on.Length; i++)
        {
            float x = area.x + (i % 2) * (area.width / 2), y = area.y + 38 + (i / 2) * 44;
            if (GUI.Button(new Rect(x, y, area.width / 2 - 8, 38), Names[i] + "  (" + Loads[i] + " A)  —  " + (on[i] ? "AÇIK" : "kapalı"), button)) { Toggle(i); if (Solved) return false; }
        }
        GUI.enabled = false;
        GUI.Button(new Rect(area.x, area.y + 176, area.width, 38), "[MÜHÜRLÜ]  BÖLÜM 0 – MERKEZ  (" + CentralLoad + " A)  —  AÇIK", button);
        GUI.enabled = true;
        return true;
    }
}
