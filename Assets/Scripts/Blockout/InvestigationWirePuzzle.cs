using UnityEngine;

/// <summary>Feed the backup memory chip from the battery through three measured wires (GDD Chapter 1, puzzle 2).</summary>
public sealed class InvestigationWirePuzzle : InvestigationPuzzlePanel
{
    private static readonly string[] Pins = { "Besleme ucu (9 V ister)", "Veri ucu (5 V ister)", "Saat ucu (3,3 V ister)" };
    private static readonly string[] Wires = { "bağlı değil", "Kırmızı kablo", "Sarı kablo", "Mavi kablo" };
    private static readonly string[] Readings = { "—", "3,3 V", "9 V", "5 V" };
    private static readonly int[] Answer = { 2, 3, 1 };

    [TextArea(2, 8)] public string log;
    public string rewardItem = "Sayaç logu";

    private readonly int[] wire = new int[3];

    protected override string Heading => "BANT 3 / ARKA PANEL";
    protected override string Instructions => "Aküden hafıza çipine üç kablo gidiyor, her birinde farklı direnç var. Multimetreyle ölç, her uca doğru voltajı ver.";
    protected override string Hint => "Bir kabloyu uca bağlayınca multimetre voltajını gösterir. 9 volt veren sarı.";
    protected override string SolvedText => "Sayaç logunu aldım.";
    protected override void ResetPieces() => System.Array.Clear(wire, 0, wire.Length);

    /// <summary>Put a wire (1-3, 0 for none) on a pin. A wire can only be on one pin.</summary>
    public bool Connect(int pin, int choice)
    {
        if (Solved || pin < 0 || pin > 2 || choice < 0 || choice > 3) return false;
        for (int i = 0; i < 3; i++) if (choice != 0 && wire[i] == choice) wire[i] = 0;
        wire[pin] = choice;
        feedback = "";
        return true;
    }

    public bool PowerUp()
    {
        if (Solved) return false;
        for (int i = 0; i < 3; i++)
            if (wire[i] != Answer[i]) { feedback = "Cızz! Çip okunmadı. Ölçümleri kontrol et."; return false; }
        MarkSolved();
        var level = FactoryInvestigationLevel.Instance;
        var inventory = FactoryAdventureSystem.Instance;
        level.RecordEvidence("machine-log", "Makine sayacı logu", log);
        if (level.HasEvidence("shift-printout"))
            level.RecordEvidence("clue-1", "Cinayet İpucu #1: Çelişkili sayaç ve turnike kaydı", "Bant çalışmıyordu; Orhan'ın çalışan makineye kapılıp ölmesi fiziksel olarak imkânsız.");
        inventory.AddInvestigationDocument(rewardItem);
        inventory.ShowObservation(GetComponent<InvestigationSpot>(), log);
        return true;
    }

    protected override bool DrawPuzzle(Rect area)
    {
        for (int pin = 0; pin < 3; pin++)
        {
            float y = area.y + 10 + pin * 52;
            GUI.Label(new Rect(area.x, y + 8, 240, 30), Pins[pin], body);
            if (GUI.Button(new Rect(area.x + 250, y, 220, 40), Wires[wire[pin]], button)) Connect(pin, (wire[pin] + 1) % 4);
            GUI.Label(new Rect(area.x + 490, y + 8, area.width - 490, 30), "multimetre: " + Readings[wire[pin]], body);
        }
        if (GUI.Button(new Rect(area.x, area.y + 180, area.width, 42), "Enerji ver", button)) { PowerUp(); if (Solved) return false; }
        return true;
    }
}
