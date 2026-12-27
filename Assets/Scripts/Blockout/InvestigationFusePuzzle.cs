using UnityEngine;
using Stage = ToonPuzzleStage;

/// <summary>Load balancing: feed the Line 3 memory panel without tripping the 100 A main fuse (GDD section 6).</summary>
public sealed class InvestigationFusePuzzle : ToonPuzzlePanel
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
        if (Solved || Locked || line < 0 || line >= on.Length) return false;
        if (!on[line] && Total + Loads[line] > Limit)
        {
            feedback = "Çat! Ana sigorta atacaktı; şalter geri düştü.";
            PlayMechanicCue(MechanicCue.Spark);
            trippedAt = Time.unscaledTime;
            trippedLine = line;
            if (stage != null) Burst(Breaker(line) + Vector3.back * .7f, false);
            return false;
        }
        on[line] = !on[line];
        PlayMechanicCue(MechanicCue.Click);
        feedback = "";
        if (on[Line3] && on[0] && on[1] && Total == Limit) Settle("Pano dengede. Bant 3'e güç gidiyor.", Solve);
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

    // ---- Fuse board model ----------------------------------------------------
    private static readonly Vector3 Meter = new Vector3(-3.05f, .72f, 0), Sealed = new Vector3(-3.05f, -.78f, 0);
    private readonly Transform[] levers = new Transform[6], lamps = new Transform[6];
    private readonly float[] tilt = new float[6];
    private Dial ammeter;
    private Transform cageLamp;
    private float trippedAt = -10f;
    private int trippedLine;

    private static Vector3 Breaker(int line) => new Vector3(-.95f + line % 3 * 1.98f, line < 3 ? 1.0f : -.55f, 0);

    private protected override void Build()
    {
        Backdrop(Stage.Enamel, Stage.EnamelDark);
        ammeter = AddDial(Meter, 1.22f, 120, 10, 2, Total, new Zone(96, 100, Stage.Green), new Zone(100, 120, Stage.Red));
        Caption(Meter + new Vector3(0, -.30f, -.3f), 1f, .25f, .17f, () => Total + " A");

        // The sealed central switch: always on, behind a red cage.
        stage.Add("Sealed box", ToonMesh.Box(new Vector3(1.55f, .92f, .3f), .05f), Stage.Black, Sealed + Vector3.back * .15f, shadowZ: 0);
        Lever(Sealed + Vector3.back * .3f, 1.3f).localRotation = Quaternion.Euler(40, 0, 0);
        cageLamp = Lamp(Sealed + new Vector3(.55f, .25f, -.3f));
        for (int i = -3; i <= 3; i++)
            stage.Add("Cage bar", ToonMesh.Box(new Vector3(.055f, .96f, .055f), .015f), Stage.Red, Sealed + new Vector3(.16f + i * .235f, .08f, -.76f), ink: .012f);
        foreach (float y in new[] { -.46f, .46f })
            stage.Add("Cage rail", ToonMesh.Box(new Vector3(1.62f, .09f, .09f), .02f), Stage.Red, Sealed + new Vector3(.16f, .08f + y, -.76f), ink: .012f);
        Plate(new Vector3(Sealed.x, -1.46f, -.1f), 1.8f, () => "MERKEZ · 70 A");

        for (int i = 0; i < 6; i++)
        {
            int line = i;
            Vector3 at = Breaker(i);
            stage.Add("Breaker", ToonMesh.Box(new Vector3(1.25f, .78f, .24f), .05f), Stage.Black, at + Vector3.back * .12f, shadowZ: 0);
            stage.Add("Slot", ToonMesh.Box(new Vector3(.24f, .62f, .05f), .02f), Stage.Dull, at + Vector3.back * .25f, ink: .01f);
            levers[i] = Lever(at + Vector3.back * .2f, 1f);
            tilt[i] = on[i] ? 42f : -42f;
            lamps[i] = Lamp(at + new Vector3(.42f, .18f, -.22f));
            Plate(at + new Vector3(0, -.62f, -.1f), 1.8f, () => Names[line] + "\n" + Loads[line] + " A", .38f, .13f);
        }
    }

    private Transform Lever(Vector3 at, float scale)
    {
        Transform lever = stage.Group("Lever", at);
        lever.localScale = Vector3.one * scale;
        stage.Add("Stem", ToonMesh.Disc(.055f, .34f, .01f, 20), Stage.Steel, Vector3.back * .17f, lever);
        stage.Add("Grip", ToonMesh.Sphere(.115f), Stage.Red, Vector3.back * .36f, lever);
        return lever;
    }

    private protected override void Animate(float dt)
    {
        float tripped = Time.unscaledTime - trippedAt;
        Aim(ammeter, Total + (tripped < .35f ? 14f : 0f), dt, tripped < .7f ? 5f : 0f);
        for (int i = 0; i < 6; i++)
        {
            bool tripping = tripped < .16f && trippedLine == i;
            tilt[i] = Mathf.MoveTowards(tilt[i], on[i] || tripping ? 42f : -42f, dt * 620f);
            levers[i].localRotation = Quaternion.Euler(tilt[i], 0, 0);
            stage.Repaint(lamps[i], tripped < .6f && trippedLine == i ? Stage.Red : on[i] ? Stage.Green : Stage.Dull);
        }
        stage.Repaint(cageLamp, Mathf.Repeat(Time.unscaledTime, 1.4f) < .9f ? Stage.Red : Stage.Dull);
    }

    private protected override void Interact()
    {
        for (int i = 0; i < 6; i++) if (ClickedAt(Breaker(i) + Vector3.back * .25f, new Vector2(1.3f, .85f))) Toggle(i);
    }
}
