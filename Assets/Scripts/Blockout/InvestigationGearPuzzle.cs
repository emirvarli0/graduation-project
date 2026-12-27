using UnityEngine;

/// <summary>Jammed shift recorder: line up three meshed gears (GDD Chapter 1, puzzle 1).</summary>
public sealed class InvestigationGearPuzzle : InvestigationPuzzlePanel
{
    private static readonly string[] Positions = { "üstte", "sağda", "altta", "solda" };
    private static readonly string[] Arrows = { "▲", "►", "▼", "◄" };
    private static readonly string[] Names = { "Sol dişli", "Orta dişli", "Sağ dişli" };
    private static readonly string[] Drives = { "ortayı da döndürür", "sağı da döndürür", "tek başına döner" };
    private static readonly int[] Start = { 3, 1, 1 };

    [TextArea(2, 8)] public string printout;
    public string rewardItem = "Vardiya çıktısı";

    private readonly int[] notch = (int[])Start.Clone();
    public int Notch(int gear) => notch[gear];

    protected override string Heading => "PERSONEL GİRİŞİ / VARDİYA KAYIT MAKİNESİ";
    protected override string Instructions => "Rulo sıkışmış. Üç dişlinin işaretini de üste getir. Dişliler birbirine geçmiş; yalnızca bir yöne dönüyorlar.";
    protected override string Hint => "Soldan sağa git: önce sol dişliyi üste getir, sonra ortayı, en son sağı.";
    protected override string SolvedText => "Rulo kurtarıldı. Çıktı bende.";
    protected override void ResetPieces() => Start.CopyTo(notch, 0);

    /// <summary>One click forward. The left gear drives the middle one, the middle drives the right one.</summary>
    public bool Turn(int gear)
    {
        if (Solved || gear < 0 || gear > 2) return false;
        notch[gear] = (notch[gear] + 1) % 4;
        if (gear < 2) notch[gear + 1] = (notch[gear + 1] + 1) % 4;
        feedback = "Klik.";
        if (notch[0] == 0 && notch[1] == 0 && notch[2] == 0) Solve();
        return true;
    }

    private void Solve()
    {
        MarkSolved();
        var level = FactoryInvestigationLevel.Instance;
        var inventory = FactoryAdventureSystem.Instance;
        level.RecordEvidence("shift-printout", "Vardiya çıktısı", printout);
        inventory.AddInvestigationDocument(rewardItem);
        inventory.ShowObservation(GetComponent<InvestigationSpot>(), printout);
    }

    protected override bool DrawPuzzle(Rect area)
    {
        float column = area.width / 3f;
        var big = new GUIStyle(body) { fontSize = 56, alignment = TextAnchor.MiddleCenter };
        var centred = new GUIStyle(body) { alignment = TextAnchor.MiddleCenter };
        for (int gear = 0; gear < 3; gear++)
        {
            float x = area.x + gear * column;
            GUI.Label(new Rect(x, area.y, column, 28), Names[gear], centred);
            GUI.Label(new Rect(x, area.y + 36, column, 80), Arrows[notch[gear]], big);
            GUI.Label(new Rect(x, area.y + 118, column, 26), "işaret " + Positions[notch[gear]], centred);
            GUI.Label(new Rect(x, area.y + 146, column, 26), Drives[gear], centred);
            if (GUI.Button(new Rect(x + 16, area.y + 184, column - 32, 40), "Çevir", button)) { Turn(gear); if (Solved) return false; }
        }
        return true;
    }
}
