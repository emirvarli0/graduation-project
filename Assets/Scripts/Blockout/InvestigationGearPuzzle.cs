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
    private readonly float[] gearAngle = { 270f, 90f, 90f };
    private readonly float[] targetAngle = { 270f, 90f, 90f };
    public int Notch(int gear) => notch[gear];

    protected override string Heading => "PERSONEL GİRİŞİ / VARDİYA KAYIT MAKİNESİ";
    protected override string Instructions => "Rulo sıkışmış. Üç dişlinin işaretini de üste getir. Dişliler birbirine geçmiş; yalnızca bir yöne dönüyorlar.";
    protected override string Hint => "Soldan sağa git: önce sol dişliyi üste getir, sonra ortayı, en son sağı.";
    protected override string SolvedText => "Rulo kurtarıldı. Çıktı bende.";
    protected override void ResetPieces() { Start.CopyTo(notch, 0); for (int i = 0; i < 3; i++) gearAngle[i] = targetAngle[i] = Start[i] * 90f; }

    /// <summary>One click forward. The left gear drives the middle one, the middle drives the right one.</summary>
    public bool Turn(int gear)
    {
        if (Solved || gear < 0 || gear > 2) return false;
        notch[gear] = (notch[gear] + 1) % 4;
        targetAngle[gear] += 90f;
        if (gear < 2) { notch[gear + 1] = (notch[gear + 1] + 1) % 4; targetAngle[gear + 1] += 90f; }
        feedback = "Klik.";
        PlayMechanicCue(MechanicCue.Click);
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
        var centred = new GUIStyle(body) { alignment = TextAnchor.MiddleCenter };
        float gearSize = Mathf.Min(column - 30, area.height - 88);
        for (int gear = 0; gear < 3; gear++)
        {
            float x = area.x + gear * column;
            IndustrialUiArt.Label(new Rect(x, area.y, column, 28), Names[gear], centred);
            Rect gearRect = new Rect(x + (column - gearSize) * .5f, area.y + 30, gearSize, gearSize);
            if (Event.current.type == EventType.Repaint) gearAngle[gear] = Mathf.MoveTowards(gearAngle[gear], targetAngle[gear], Time.unscaledDeltaTime * 620f);
            IndustrialPuzzleUi.Gear(gearRect, gearAngle[gear]);
            bool rotate = GUI.Button(gearRect, GUIContent.none, GUIStyle.none);
            Rect control = new Rect(x + 18, gearRect.yMax + 4, column - 36, 30);
            rotate |= IndustrialUiArt.PaperButton(control, "ÇEVİR", button);
            IndustrialUiArt.Label(new Rect(x, control.yMax + 3, column, 30),
                "İşaret " + Positions[notch[gear]] + " • " + Drives[gear], centred);
            if (rotate) { Turn(gear); if (Solved) return false; }
        }
        return true;
    }
}
