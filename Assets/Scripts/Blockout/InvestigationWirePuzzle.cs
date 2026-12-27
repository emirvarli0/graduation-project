using UnityEngine;
using Stage = ToonPuzzleStage;

/// <summary>Feed the backup memory chip from the battery through three measured wires (GDD Chapter 1, puzzle 2).</summary>
public sealed class InvestigationWirePuzzle : ToonPuzzlePanel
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
    protected override string Instructions => "Renkli kabloyu tutup çipteki bir uca tak. Ölçülen voltajı ucun istediğiyle karşılaştır. Takılı kabloya tıklarsan söker.";
    protected override string Hint => "Bir kabloyu uca bağlayınca multimetre voltajını gösterir. 9 volt veren sarı.";
    protected override string SolvedText => "Sayaç logunu aldım.";
    protected override void ResetPieces() { System.Array.Clear(wire, 0, wire.Length); selectedWire = 0; }

    /// <summary>Put a wire (1-3, 0 for none) on a pin. A wire can only be on one pin.</summary>
    public bool Connect(int pin, int choice)
    {
        if (Solved || Locked || pin < 0 || pin > 2 || choice < 0 || choice > 3) return false;
        for (int i = 0; i < 3; i++) if (choice != 0 && wire[i] == choice) wire[i] = 0;
        wire[pin] = choice;
        PlayMechanicCue(MechanicCue.Click);
        feedback = "";
        return true;
    }

    public bool PowerUp()
    {
        if (Solved || Locked) return false;
        for (int i = 0; i < 3; i++)
            if (wire[i] != Answer[i]) { feedback = "Cızz! Çip okunmadı. Ölçümleri kontrol et."; PlayMechanicCue(MechanicCue.Spark); if (stage != null) Burst(Pin(i) + Vector3.back * .3f, false); return false; }
        PlayMechanicCue(MechanicCue.Click);
        Settle("Çip uyandı. Sayaç kaydı okunuyor.", Solve);
        return true;
    }

    private void Solve()
    {
        MarkSolved();
        var level = FactoryInvestigationLevel.Instance;
        var inventory = FactoryAdventureSystem.Instance;
        level.RecordEvidence("machine-log", "Makine sayacı logu", log);
        if (level.HasEvidence("shift-printout"))
            level.RecordEvidence("clue-1", "Cinayet İpucu #1: Çelişkili sayaç ve turnike kaydı", "Bant çalışmıyordu; Orhan'ın çalışan makineye kapılıp ölmesi fiziksel olarak imkânsız.");
        inventory.AddInvestigationDocument(rewardItem);
        inventory.ShowObservation(GetComponent<InvestigationSpot>(), log);
    }

    // ---- Rear panel model ----------------------------------------------------
    private const float PlugZ = -.42f;
    private static readonly Stage.Paint[] WirePaints = { Stage.Red, Stage.Yellow, Stage.Blue };
    private readonly Transform[] cables = new Transform[3], plugs = new Transform[3];
    private readonly Mesh[] cableMeshes = new Mesh[3];
    private readonly Vector3[] ends = new Vector3[3], velocity = new Vector3[3], drawn = new Vector3[3], route = new Vector3[22];
    private Transform chipLamp;
    private Key power;
    private Vector2 pickedAt;

    private static Vector3 Source(int i) => new Vector3(-2.42f, .98f - i * .8f, -.3f);
    private static Vector3 Pin(int i) => new Vector3(1.28f, .98f - i * .8f, PlugZ);
    private static Vector3 Loose(int i) => new Vector3(-1.35f, .72f - i * .8f, PlugZ);

    private protected override void Build()
    {
        Backdrop(Stage.Enamel, Stage.EnamelDark);
        stage.Add("Battery", ToonMesh.Box(new Vector3(1.5f, 2.55f, .4f), .08f), Stage.Black, new Vector3(-3.2f, .18f, -.2f), shadowZ: 0);
        stage.Add("Battery band", ToonMesh.Box(new Vector3(1.54f, .3f, .43f), .04f), Stage.Copper, new Vector3(-3.2f, 1.28f, -.2f), ink: .012f);
        Caption(new Vector3(-3.2f, 1.28f, -.45f), 1.5f, .3f, .15f, () => "YEDEK AKÜ", true);
        stage.Add("Circuit board", ToonMesh.Box(new Vector3(2.75f, 2.55f, .1f), .03f), Stage.Board, new Vector3(2.55f, .18f, -.05f), shadowZ: 0);
        for (int i = 0; i < 3; i++)
        {
            int index = i;
            Vector3 from = Source(i);
            stage.Add("Gland", ToonMesh.Disc(.17f, .2f, .04f), WirePaints[i], from + Vector3.back * .12f);
            Plate(new Vector3(-3.3f, from.y, -.42f), 1.2f, () => Wires[index + 1].Replace(" kablo", "").ToUpper(new System.Globalization.CultureInfo("tr-TR")), .27f, .14f);

            Vector3 pin = Pin(i);
            stage.Add("Track", ToonMesh.Box(new Vector3(.7f, .06f, .02f), .005f), Stage.Copper, new Vector3(1.62f, pin.y, -.11f), ink: 0);
            stage.Add("Socket", ToonMesh.Box(new Vector3(.36f, .36f, .2f), .05f), Stage.Dull, new Vector3(pin.x, pin.y, -.18f), shadowZ: 0);
            stage.Add("Contact", ToonMesh.Disc(.1f, .06f, .015f, 24), Stage.Brass, new Vector3(pin.x, pin.y, -.29f));
            Plate(new Vector3(2.78f, pin.y, -.15f), 2.1f, () => Pins[index].Replace(" (", " · ").Replace(")", "") + "\nÖlçüm: " + Readings[wire[index]], .5f, .145f);

            ends[i] = Loose(i);
            cableMeshes[i] = ToonMesh.Tube(Route(i), .065f);
            cables[i] = stage.Add("Cable", cableMeshes[i], WirePaints[i], Vector3.zero, smooth: true);
            plugs[i] = stage.Group("Plug", ends[i]);
            stage.Add("Body", ToonMesh.Box(new Vector3(.34f, .22f, .2f), .05f), WirePaints[i], new Vector3(-.12f, 0, 0), plugs[i]);
            stage.Add("Tip", ToonMesh.Box(new Vector3(.18f, .11f, .1f), .02f), Stage.Brass, new Vector3(.13f, 0, 0), plugs[i]);
        }
        power = AddKey("ENERJİ VER", new Vector3(0, -1.38f, 0), new Vector2(2.1f, .36f), Stage.Cream, .17f);
        chipLamp = Lamp(new Vector3(1.4f, -1.38f, 0));
    }

    private Vector3[] Route(int i)
    {
        Vector3 a = Source(i), b = ends[i];
        float reach = .4f + Mathf.Abs(b.x - a.x) * .3f, sag = Mathf.Clamp(.65f - Mathf.Abs(b.y - a.y) * .25f, .1f, .65f);
        Vector3 c0 = a + new Vector3(reach, -sag, -.25f), c1 = b + new Vector3(-reach, -sag * .6f, -.1f);
        for (int k = 0; k < route.Length; k++)
        {
            float t = k / (route.Length - 1f), u = 1f - t;
            route[k] = u * u * u * a + 3f * u * u * t * c0 + 3f * u * t * t * c1 + t * t * t * b;
        }
        return route;
    }

    private protected override void Animate(float dt)
    {
        for (int i = 0; i < 3; i++)
        {
            Vector3 goal = Loose(i);
            for (int pin = 0; pin < 3; pin++) if (wire[pin] == i + 1) goal = Pin(pin) + new Vector3(-.05f, 0, 0);
            if (selectedWire == i + 1 && PointerInside)
            {
                goal = stage.Unproject(Pointer, PlugZ - .25f);
                goal.x = Mathf.Clamp(goal.x, -1.9f, 3.9f); goal.y = Mathf.Clamp(goal.y, -1.6f, 1.6f);
            }
            ends[i] = Vector3.SmoothDamp(ends[i], goal, ref velocity[i], .06f, Mathf.Infinity, dt);
            plugs[i].localPosition = ends[i];
            if ((drawn[i] - ends[i]).sqrMagnitude < 1e-6f) continue;
            drawn[i] = ends[i];
            ToonMesh.Tube(Route(i), .065f, false, cableMeshes[i]);
        }
        stage.Repaint(chipLamp, Locked ? Stage.Green : Stage.Dull);
    }

    private protected override void Interact()
    {
        // Drag a plug to a socket, or click the plug and then the socket.
        bool dropped = selectedWire != 0 && !Locked && Event.current.type == EventType.MouseUp && Event.current.button == 0
            && Vector2.Distance(Event.current.mousePosition, pickedAt) > 14f;
        if (Event.current.type == EventType.MouseDown) pickedAt = Event.current.mousePosition;
        for (int pin = 0; pin < 3; pin++)
        {
            bool over = stage.Over(new Vector3(2.45f, Pin(pin).y, -.2f), new Vector2(2.85f, .66f));
            if (!(dropped && over) && !(!Locked && Stage.Pressed(over))) continue;
            int held = selectedWire;
            // An empty hand picks the plug back up.
            if (held == 0) { selectedWire = wire[pin]; if (wire[pin] != 0) Connect(pin, 0); }
            else { Connect(pin, held); selectedWire = 0; }
            return;
        }
        for (int i = 0; i < 3; i++)
        {
            Vector3 from = Source(i);
            if (!ClickedAt(new Vector3(-3.1f, from.y, -.35f), new Vector2(1.75f, .6f)) && !ClickedAt(ends[i], new Vector2(.65f, .45f))) continue;
            for (int pin = 0; pin < 3; pin++) if (wire[pin] == i + 1) Connect(pin, 0);
            selectedWire = selectedWire == i + 1 ? 0 : i + 1;
            return;
        }
        if (Clicked(power)) { selectedWire = 0; PowerUp(); }
        else if (!Locked && Stage.Pressed(PointerInside)) selectedWire = 0;
    }
}
