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
    private int selectedWire;

    protected override string Heading => "BANT 3 / ARKA PANEL";
    protected override string Instructions => "Önce renkli kabloya, ardından çipteki uca tıkla. Multimetre okumasını kontrol et. Kablo seçmeden uca tıklarsan bağlantı sökülür.";
    protected override string Hint => "Bir kabloyu uca bağlayınca multimetre voltajını gösterir. 9 volt veren sarı.";
    protected override string SolvedText => "Sayaç logunu aldım.";
    protected override void ResetPieces() { System.Array.Clear(wire, 0, wire.Length); selectedWire = 0; }

    /// <summary>Put a wire (1-3, 0 for none) on a pin. A wire can only be on one pin.</summary>
    public bool Connect(int pin, int choice)
    {
        if (Solved || pin < 0 || pin > 2 || choice < 0 || choice > 3) return false;
        for (int i = 0; i < 3; i++) if (choice != 0 && wire[i] == choice) wire[i] = 0;
        wire[pin] = choice;
        PlayMechanicCue(MechanicCue.Click);
        feedback = "";
        return true;
    }

    public bool PowerUp()
    {
        if (Solved) return false;
        for (int i = 0; i < 3; i++)
            if (wire[i] != Answer[i]) { feedback = "Cızz! Çip okunmadı. Ölçümleri kontrol et."; PlayMechanicCue(MechanicCue.Spark); return false; }
        PlayMechanicCue(MechanicCue.Click);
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
        float rowHeight = (area.height - 58) / 3f;
        float sourceWidth = area.width * .27f, pinWidth = area.width * .34f;
        float sourceX = area.x, pinX = area.xMax - pinWidth;
        Color[] colors = { Color.clear, new Color32(174, 62, 47, 255),
            new Color32(222, 167, 62, 255), new Color32(75, 139, 177, 255) };

        IndustrialUiArt.Label(new Rect(sourceX, area.y, sourceWidth, 22), "KABLO SEÇ", body);
        IndustrialUiArt.Label(new Rect(pinX, area.y, pinWidth, 22), "HAFIZA ÇİPİ / UÇLAR", body);
        for (int pin = 0; pin < 3; pin++)
        {
            int choice = wire[pin];
            if (choice == 0) continue;
            float y0 = area.y + 24 + (choice - 1) * rowHeight + rowHeight * .4f;
            float y1 = area.y + 24 + pin * rowHeight + rowHeight * .4f;
            Vector2 a = new Vector2(sourceX + sourceWidth - 5, y0);
            Vector2 b = new Vector2(pinX, y1);
            Vector2 middle = new Vector2(Mathf.Lerp(a.x, b.x, .35f + pin * .12f), a.y);
            Vector2 turn = new Vector2(middle.x, b.y);
            IndustrialPuzzleUi.Line(a, middle, 7, IndustrialUiArt.Ink);
            IndustrialPuzzleUi.Line(middle, turn, 7, IndustrialUiArt.Ink);
            IndustrialPuzzleUi.Line(turn, b, 7, IndustrialUiArt.Ink);
            IndustrialPuzzleUi.Line(a, middle, 4, colors[choice]);
            IndustrialPuzzleUi.Line(middle, turn, 4, colors[choice]);
            IndustrialPuzzleUi.Line(turn, b, 4, colors[choice]);
        }

        for (int i = 0; i < 3; i++)
        {
            int choice = i + 1;
            float y = area.y + 24 + i * rowHeight;
            Rect lead = new Rect(sourceX, y, sourceWidth - 3, rowHeight * .76f);
            IndustrialUiArt.Draw(lead, IndustrialUiArt.Surface.Steel);
            IndustrialUiArt.Fill(new Rect(lead.x + 5, lead.y + 6, 5, lead.height - 12), colors[choice]);
            IndustrialUiArt.Label(new Rect(lead.x + 15, lead.y + 3, lead.width - 22, lead.height - 6), Wires[choice], body);
            IndustrialPuzzleUi.Disc(new Vector2(lead.xMax - 5, lead.center.y), 5, colors[choice]);
            if (selectedWire == choice)
                IndustrialUiArt.Fill(new Rect(lead.x, lead.yMax - 3, lead.width, 3), IndustrialUiArt.Accent);
            if (GUI.Button(lead, GUIContent.none, GUIStyle.none)) selectedWire = choice;

            Rect socket = new Rect(pinX, y, pinWidth, rowHeight * .76f);
            IndustrialUiArt.Draw(socket, IndustrialUiArt.Surface.Steel);
            IndustrialPuzzleUi.Disc(new Vector2(socket.x + 8, socket.center.y), 6,
                wire[i] == 0 ? IndustrialUiArt.Ink : colors[wire[i]]);
            IndustrialUiArt.Label(new Rect(socket.x + 18, socket.y + 3, socket.width - 22, 24), Pins[i], body);
            IndustrialUiArt.Label(new Rect(socket.x + 18, socket.y + 25, socket.width - 22, Mathf.Max(15, socket.height - 25)),
                "ÖLÇÜM: " + Readings[wire[i]], body);
            if (GUI.Button(socket, GUIContent.none, GUIStyle.none))
            {
                Connect(i, selectedWire);
                selectedWire = 0;
            }
        }

        IndustrialUiArt.DrawObject(new Rect(area.x, area.yMax - 48, 48, 48), IndustrialUiArt.ObjectArt.Multimeter);
        if (IndustrialUiArt.PaperButton(new Rect(area.x + 57, area.yMax - 32, area.width - 57, 32), "ENERJİ VER", button))
        {
            PowerUp();
            if (Solved) return false;
        }
        return true;
    }
}
