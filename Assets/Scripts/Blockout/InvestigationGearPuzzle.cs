using UnityEngine;
using Stage = ToonPuzzleStage;

/// <summary>Jammed shift recorder: line up three meshed gears (GDD Chapter 1, puzzle 1).</summary>
public sealed class InvestigationGearPuzzle : ToonPuzzlePanel
{
    private static readonly string[] Drives = { "ortayı da döndürür", "sağı da döndürür", "tek başına döner" };
    private static readonly int[] Start = { 3, 1, 1 };

    [TextArea(2, 8)] public string printout;
    public string rewardItem = "Vardiya çıktısı";

    private readonly int[] notch = (int[])Start.Clone();
    private readonly float[] gearAngle = { 270f, 90f, 90f };
    private readonly float[] targetAngle = { 270f, 90f, 90f };
    public int Notch(int gear) => notch[gear];

    protected override string Heading => "PERSONEL GİRİŞİ / VARDİYA KAYIT MAKİNESİ";
    protected override string Instructions => "Rulo sıkışmış. Üç dişlinin kırmızı işaretini de üstteki oka getir. Dişliler birbirine geçmiş; yalnızca bir yöne dönüyorlar.";
    protected override string Hint => "Soldan sağa git: önce sol dişliyi üste getir, sonra ortayı, en son sağı.";
    protected override string SolvedText => "Rulo kurtarıldı. Çıktı bende.";
    protected override void ResetPieces() { Start.CopyTo(notch, 0); for (int i = 0; i < 3; i++) gearAngle[i] = targetAngle[i] = Start[i] * 90f; }

    /// <summary>One click forward. The left gear drives the middle one, the middle drives the right one.</summary>
    public bool Turn(int gear)
    {
        if (Solved || Locked || gear < 0 || gear > 2) return false;
        notch[gear] = (notch[gear] + 1) % 4;
        targetAngle[gear] += 90f;
        if (gear < 2) { notch[gear + 1] = (notch[gear + 1] + 1) % 4; targetAngle[gear + 1] += 90f; }
        feedback = "Klik.";
        PlayMechanicCue(MechanicCue.Click);
        if (notch[0] == 0 && notch[1] == 0 && notch[2] == 0) Settle("Rulo kurtuldu, çıktı geliyor.", Solve, 1.5f);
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

    // ---- Recorder model ------------------------------------------------------
    private static readonly Vector3[] Axles = { new Vector3(-2.75f, .28f, -.26f), new Vector3(-.99f, .28f, -.42f), new Vector3(.77f, .28f, -.26f) };
    private static readonly Stage.Paint[] GearPaints = { Stage.Brass, Stage.Steel, Stage.Copper };
    private readonly Transform[] gears = new Transform[3], arrows = new Transform[3];
    private readonly Key[] keys = new Key[3];
    private Transform paper;
    private float paperOut;

    private protected override void Build()
    {
        Backdrop(Stage.Enamel, Stage.EnamelDark);
        for (int i = 0; i < 3; i++)
        {
            Vector3 at = Axles[i];
            gears[i] = stage.Group("Gear", at);
            // The middle gear is offset by half a tooth so all three mesh.
            Quaternion mesh = Quaternion.Euler(0, 0, i == 1 ? 15f : 0f);
            stage.Add("Teeth", ToonMesh.Gear(12, .80f, .97f, .16f), GearPaints[i], Vector3.zero, gears[i], mesh, shadowZ: 0);
            stage.Add("Web", ToonMesh.Disc(.62f, .05f, .015f, 48), Stage.Dull, Vector3.back * .09f, gears[i], ink: .01f);
            stage.Add("Hub", ToonMesh.Disc(.22f, .14f, .035f), GearPaints[i], Vector3.back * .13f, gears[i]);
            stage.Add("Mark", ToonMesh.Disc(.095f, .06f, .015f, 28), Stage.Red, new Vector3(0, .68f, -.10f), gears[i], ink: .012f);
            arrows[i] = stage.Add("Goal", ToonMesh.Extrude(.08f, new Vector2(0, -.13f), new Vector2(-.14f, .10f), new Vector2(.14f, .10f)),
                Stage.Cream, new Vector3(at.x, 1.42f, -.1f), shadowZ: 0);
            int gear = i;
            Plate(new Vector3(at.x, -.93f, -.1f), 1.62f, () => Drives[gear], .25f, .13f);
            keys[i] = AddKey("ÇEVİR", new Vector3(at.x, -1.33f, 0), new Vector2(1.2f, .32f), Stage.Cream);
        }

        // The jammed roll and its slot.
        const float x = 2.95f;
        stage.Add("Housing", ToonMesh.Box(new Vector3(1.75f, 1.05f, .5f), .08f), Stage.EnamelDark, new Vector3(x, .92f, -.25f), shadowZ: 0);
        stage.Add("Roll", ToonMesh.Disc(.30f, 1.25f, .03f), Stage.Cream, new Vector3(x, 1.0f, -.52f), null, Quaternion.Euler(0, 90, 0));
        stage.Add("Core", ToonMesh.Disc(.10f, 1.5f, .02f), Stage.Brass, new Vector3(x, 1.0f, -.52f), null, Quaternion.Euler(0, 90, 0));
        paper = stage.Group("Printout", new Vector3(x, .35f, -.34f));
        stage.Add("Paper", ToonMesh.Box(new Vector3(1.15f, 1.5f, .02f), .005f), Stage.Cream, new Vector3(0, .28f, 0), paper, ink: .012f);
        for (int i = 0; i < 7; i++)
            stage.Add("Print", ToonMesh.Box(new Vector3(i % 3 == 1 ? .55f : .85f, .035f, .004f), .001f), Stage.Dull,
                new Vector3(i % 3 == 1 ? -.15f : 0, .78f - i * .18f, -.014f), paper, ink: 0);
        stage.Add("Slot", ToonMesh.Box(new Vector3(1.45f, .16f, .2f), .04f), Stage.Brass, new Vector3(x, .42f, -.48f));
    }

    private protected override void Animate(float dt)
    {
        for (int i = 0; i < 3; i++)
        {
            gearAngle[i] = Mathf.MoveTowards(gearAngle[i], targetAngle[i], dt * 420f);
            // Meshed neighbours turn opposite ways.
            gears[i].localRotation = Quaternion.Euler(0, 0, i == 1 ? gearAngle[i] : -gearAngle[i]);
            stage.Repaint(arrows[i], notch[i] == 0 ? Stage.Green : Stage.Cream);
        }
        paperOut = Mathf.MoveTowards(paperOut, Locked ? 1f : 0f, dt * 1.3f);
        paper.localPosition = new Vector3(2.95f, .35f - paperOut * 1.0f, -.34f);
    }

    private protected override void Interact()
    {
        for (int i = 0; i < 3; i++) if (Clicked(keys[i], stage.Over(Axles[i], .85f))) Turn(i);
    }
}
