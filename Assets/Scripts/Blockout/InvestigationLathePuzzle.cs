using UnityEngine;
using Stage = ToonPuzzleStage;

/// <summary>Cut a blank to a matching five-band brass key profile using three shaped tools.</summary>
public sealed class InvestigationLathePuzzle : ToonPuzzlePanel
{
    private static readonly int[] Target = { 1, 3, 2, 4, 1 };
    private static readonly int[] RequiredTool = { 0, 1, 2, 1, 0 };
    private static readonly string[] Tips = { "DÜZ TÖRPÜ", "ÜÇGEN DİŞ", "YUVARLAK OLUK" };
    private readonly int[] depths = new int[5];
    private readonly int[] lastTool = new int[5];
    private int tool, lastBand = -1;
    private float cutTime;
    protected override string Heading => "TORNA / SERVİS ANAHTARI";
    protected override string Instructions => "Kırık parçanın şablonunu oku. Kesici ucu seç ve ham metalin bölgesine tıklayarak her geçişte bir kademe yont. Profil ve uç tipi eşleşmeli.";
    protected override string Hint => "Düz omuzlarda törpüyü, V şeklinde üçgen ucu, yuvarlak oyukta oluk ucunu kullan. Fazla kesersen sıfırla.";
    protected override string SolvedText => "Servis anahtarının kopyası hazır.";
    protected override void ResetPieces(){System.Array.Clear(depths,0,depths.Length);System.Array.Clear(lastTool,0,lastTool.Length);lastBand=-1;tool=0;}
    private void Cut(int band)
    {
        if(depths[band]>=5){feedback="Daha fazla yontulamaz.";return;}
        if(stage!=null)Burst(new Vector3(X(band),Axis-RadiusAt(depths[band]),WorkZ-.5f),false);
        depths[band]++;lastTool[band]=tool;lastBand=band;cutTime=Time.unscaledTime;
        PlayMechanicCue(MechanicCue.Click);
        feedback=depths[band]>Target[band]?"Fazla talaş aldın. Parçayı sıfırlayabilirsin.":"";
    }
    private void Check()
    {
        for(int i=0;i<Target.Length;i++) if(depths[i]!=Target[i]||lastTool[i]!=RequiredTool[i])
        {feedback="Profil şablona oturmadı. Derinlik ve kesici ucu kontrol et.";PlayMechanicCue(MechanicCue.Click);return;}
        PlayMechanicCue(MechanicCue.Click);Settle("Profil şablona tam oturdu.",Finish);
    }
    private void Finish()
    {
        MarkSolved(); var level=FactoryInvestigationLevel.Instance; var inventory=FactoryAdventureSystem.Instance;
        level.RecordEvidence("service-key-copy","Servis anahtarı kopyası","Kırık servis anahtarını şablon olarak kullanarak tornada yeni bir anahtar hazırladım. Orhan'ın dolabının koruyucu mandalını açabilirim.");
        inventory.AddInvestigationDocument("Servis anahtarı");
        inventory.ShowObservation(GetComponent<InvestigationSpot>(),"Profil tam oturdu. Yeni servis anahtarı hazır.");
    }
    // ---- Lathe model ---------------------------------------------------------
    private const float BandWidth = .76f, Full = .50f, Axis = -.28f, WorkZ = -.62f;
    private readonly Transform[] metal = new Transform[5], goals = new Transform[10], toolTips = new Transform[3];
    private readonly float[] radius = new float[5];
    private readonly Key[] toolKeys = new Key[3];
    private Transform chuck, holder;
    private Key measure;
    private float spin;

    private static float X(int band) => -2.35f + band * BandWidth;
    private static float RadiusAt(int depth) => Full - depth * .062f;

    private protected override void Build()
    {
        Backdrop(Stage.Enamel, Stage.EnamelDark);
        Quaternion across = Quaternion.Euler(0, 90, 0);

        // The broken key, laid out as the template.
        stage.Add("Template", ToonMesh.Box(new Vector3(4.7f, .82f, .03f), .01f), Stage.Cream, new Vector3(-1.05f, 1.14f, -.04f), ink: .012f, shadowZ: 0);
        stage.Add("Key bow", ToonMesh.Torus(.17f, .055f), Stage.Brass, new Vector3(-3.05f, 1.24f, -.12f), ink: .012f);
        for (int i = 0; i < 5; i++)
        {
            stage.Add("Key profile", ToonMesh.Box(new Vector3(BandWidth, RadiusAt(Target[i]) * .78f, .08f), .012f), Stage.Brass, new Vector3(X(i), 1.24f, -.1f), ink: .012f);
            Shape(RequiredTool[i], Stage.Red, new Vector3(X(i), .87f, -.1f), null, .75f);
        }

        stage.Add("Headstock", ToonMesh.Box(new Vector3(.8f, 1.45f, .9f), .09f), Stage.Dull, new Vector3(-3.55f, Axis, -.45f), shadowZ: 0);
        chuck = stage.Group("Chuck", new Vector3(-2.97f, Axis, WorkZ));
        stage.Add("Chuck body", ToonMesh.Disc(.60f, .36f, .05f), Stage.Steel, Vector3.zero, chuck, across);
        for (int i = 0; i < 3; i++)
        {
            float a = i * 120f * Mathf.Deg2Rad;
            stage.Add("Jaw", ToonMesh.Box(new Vector3(.2f, .2f, .24f), .03f), Stage.Dull, new Vector3(.2f, Mathf.Sin(a) * .48f, Mathf.Cos(a) * .48f), chuck, Quaternion.Euler(-i * 120f, 0, 0));
        }
        for (int i = 0; i < 5; i++)
        {
            radius[i] = RadiusAt(depths[i]);
            metal[i] = stage.Group("Band", new Vector3(X(i), Axis, WorkZ));
            stage.Add("Metal", ToonMesh.Disc(1f, BandWidth, .02f, 40), Stage.Brass, Vector3.zero, metal[i], across, .014f);
            foreach (float a in new[] { 0f, 140f, 230f })
                stage.Add("Scratch", ToonMesh.Box(new Vector3(BandWidth * .8f, .035f, .01f), .002f), Stage.Copper,
                    Quaternion.Euler(a, 0, 0) * Vector3.back, metal[i], Quaternion.Euler(a, 0, 0), 0);
            for (int side = 0; side < 2; side++)
                goals[i * 2 + side] = stage.Add("Gauge line", ToonMesh.Box(new Vector3(BandWidth - .08f, .028f, .01f), .002f), Stage.Cream,
                    new Vector3(X(i), Axis + (side == 0 ? 1 : -1) * RadiusAt(Target[i]), WorkZ - .56f), ink: .008f);
            int band = i;
            Plate(new Vector3(X(i), .47f, -.3f), .66f, () => depths[band] + " / " + Target[band], .25f, .15f);
        }
        stage.Add("Tailstock", ToonMesh.Lathe(32, new Vector2(.02f, -.3f), new Vector2(.2f, 0), new Vector2(.26f, .05f), new Vector2(.26f, .3f)), Stage.Steel,
            new Vector3(1.36f, Axis, WorkZ), null, across);
        stage.Add("Rail", ToonMesh.Box(new Vector3(5.6f, .16f, .3f), .04f), Stage.Steel, new Vector3(-1.1f, -1.16f, -.2f), shadowZ: 0);

        holder = stage.Group("Tool holder", new Vector3(X(2), -1.0f, WorkZ));
        stage.Add("Holder", ToonMesh.Box(new Vector3(.46f, .20f, .4f), .04f), Stage.Red, new Vector3(0, -.12f, 0), holder);
        for (int i = 0; i < 3; i++) toolTips[i] = Shape(i, Stage.Steel, new Vector3(0, .08f, -.05f), holder, 1.05f);

        const float x = 2.95f;
        Plate(new Vector3(x, 1.38f, -.1f), 1.7f, () => "KESİCİ UÇLAR");
        for (int i = 0; i < 3; i++)
        {
            toolKeys[i] = AddKey("", new Vector3(x, .88f - i * .56f, 0), new Vector2(2.05f, .42f), Stage.Cream);
            Shape(i, Stage.Steel, new Vector3(-.78f, 0, -.11f), toolKeys[i].cap, 1.05f);
        }
        measure = AddKey("PROFİLİ ÖLÇ", new Vector3(x, -1.12f, 0), new Vector2(2.05f, .42f), Stage.Cream, .16f);
    }

    private Transform Shape(int tip, Stage.Paint paint, Vector3 at, Transform parent, float size)
    {
        float s = .13f * size;
        Mesh mesh = tip == 0 ? ToonMesh.Box(new Vector3(s * 2.2f, s * 1.5f, .08f), .015f)
            : tip == 1 ? ToonMesh.Extrude(.08f, new Vector2(0, s * 1.1f), new Vector2(s * 1.1f, -s * .8f), new Vector2(-s * 1.1f, -s * .8f))
            : ToonMesh.Disc(s, .08f, .015f, 28);
        return stage.Add("Tip " + tip, mesh, paint, at, parent, ink: .012f);
    }

    private protected override void Animate(float dt)
    {
        spin = Mathf.Repeat(spin + dt * (Locked ? 90f : 420f), 360f);
        chuck.localRotation = Quaternion.Euler(spin, 0, 0);
        for (int i = 0; i < 5; i++)
        {
            radius[i] = Mathf.MoveTowards(radius[i], RadiusAt(depths[i]), dt * .35f);
            metal[i].localScale = new Vector3(1, radius[i], radius[i]);
            // Rotating the painted scratches would shear with the scale, so only the end parts turn.
            for (int k = 1; k < metal[i].childCount; k++)
            {
                Quaternion turn = Quaternion.Euler(spin + k * 120f, 0, 0);
                metal[i].GetChild(k).localPosition = turn * Vector3.back;
                metal[i].GetChild(k).localRotation = turn;
            }
            Stage.Paint line = depths[i] == Target[i] ? Stage.Green : depths[i] > Target[i] ? Stage.Red : Stage.Cream;
            stage.Repaint(goals[i * 2], line);
            stage.Repaint(goals[i * 2 + 1], line);
        }
        int at = lastBand < 0 ? 2 : lastBand;
        float cut = Mathf.Clamp01((Time.unscaledTime - cutTime) / .38f);
        float reach = lastBand < 0 ? 0f : Mathf.Sin(cut * Mathf.PI);
        float rest = Axis - radius[at] - .30f;
        holder.localPosition = Vector3.Lerp(holder.localPosition, new Vector3(X(at), rest + reach * .13f, WorkZ), 1f - Mathf.Exp(-18f * dt));
        for (int i = 0; i < 3; i++)
        {
            if (toolTips[i].gameObject.activeSelf != (tool == i)) toolTips[i].gameObject.SetActive(tool == i);
            toolKeys[i].selected = tool == i;
        }
    }

    private protected override void Interact()
    {
        for (int i = 0; i < 5; i++) if (ClickedAt(new Vector3(X(i), Axis, WorkZ - .4f), new Vector2(BandWidth, 1.15f))) Cut(i);
        for (int i = 0; i < 3; i++)
        {
            if (Clicked(toolKeys[i])) { tool = i; PlayMechanicCue(MechanicCue.Click); }
            if (Event.current.type == EventType.Repaint) Write(toolKeys[i].cap.localPosition + new Vector3(.2f, 0, -.08f), 1.6f, .4f, .14f, Tips[i]);
        }
        if (Clicked(measure)) Check();
    }
}
