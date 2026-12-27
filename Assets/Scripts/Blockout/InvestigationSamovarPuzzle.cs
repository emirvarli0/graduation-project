using UnityEngine;
using Stage = ToonPuzzleStage;

/// <summary>Heat the repaired industrial samovar to a safe brewing temperature.</summary>
public sealed class InvestigationSamovarPuzzle : ToonPuzzlePanel
{
    private int heater;
    private float temperature=25f, brewed;
    protected override string Heading=>"YEMEKHANE / SANAYİ SEMAVERİ";
    protected override string Instructions=>"Yeni conta takıldı. Isıtıcı düğmesini çevir ve ibreyi 90–96 °C bölgesinde tut. Çay demlenince termosu doldur.";
    protected override string Hint=>"Yüksek ayar hızlı ısıtır. 90 dereceye yaklaşınca orta ayarla sıcaklığı sabitle.";
    protected override string SolvedText=>"Termos sıcak çayla dolduruldu.";
    protected override void ResetPieces(){heater=0;temperature=25;brewed=0;}
    protected override void Update()
    {
        base.Update();if(!IsOpen||Solved||Locked)return;
        float target=heater==0?25f:heater==1?93f:135f;
        temperature=Mathf.MoveTowards(temperature,target,Time.unscaledDeltaTime*(heater==2?30f:15f));
        if(temperature>105f){heater=0;brewed=0;feedback="Emniyet valfi açıldı. Sıcaklık düşerken tekrar ayarla.";PlayMechanicCue(MechanicCue.Steam);}
        if(temperature>=90f&&temperature<=96f)brewed=Mathf.Min(1,brewed+Time.unscaledDeltaTime*.38f);
        else brewed=Mathf.Max(0,brewed-Time.unscaledDeltaTime*.25f);
    }
    private void Fill()
    {
        if(brewed<1){feedback="Çay henüz demlenmedi.";PlayMechanicCue(MechanicCue.Click);return;}
        PlayMechanicCue(MechanicCue.Steam);
        Settle("Termos doluyor.",Serve,1.7f);
    }
    private void Serve()
    {
        MarkSolved();var level=FactoryInvestigationLevel.Instance;var inventory=FactoryAdventureSystem.Instance;
        level.RecordEvidence("samovar-fixed","Semaver onarıldı","Yeni conta ve doğru sıcaklıkla semaver çay demledi. Ziya'ya götürmek için termos doldurdum.");inventory.AddInvestigationDocument("Sıcak termos çay");inventory.ShowObservation(GetComponent<InvestigationSpot>(),"Çay hazır. Ziya'nın termosu sıcak.");
    }

    // ---- Samovar model -------------------------------------------------------
    private const float BrewWidth = 1.7f;
    private static readonly string[] Settings = { "KAPALI", "ORTA", "YÜKSEK" };
    private static readonly Vector3 Thermometer = new Vector3(-2.75f, .55f, 0);
    private readonly Key[] heat = new Key[3];
    private readonly Transform[] flames = new Transform[5];
    private Transform knob, tea, stream;
    private Dial dial;
    private Key fill;
    private float knobAngle = -60f, nextSteam;

    private protected override void Build()
    {
        Backdrop(Stage.Enamel, Stage.EnamelDark);
        dial = AddDial(Thermometer, 1.38f, 135, 15, 3, temperature, new Zone(90, 96, Stage.Green), new Zone(105, 135, Stage.Red));
        Caption(Thermometer + new Vector3(0, -.36f, -.3f), 1f, .25f, .18f, () => Mathf.RoundToInt(temperature) + " °C");
        stage.Add("Sight glass", ToonMesh.Box(new Vector3(BrewWidth + .12f, .26f, .12f), .05f), Stage.Black, new Vector3(Thermometer.x, -.72f, -.06f), shadowZ: 0);
        tea = stage.Group("Tea level", new Vector3(Thermometer.x - BrewWidth * .5f, -.72f, -.15f));
        stage.Add("Tea", ToonMesh.Box(new Vector3(BrewWidth, .15f, .05f), .01f), Stage.Amber, new Vector3(BrewWidth * .5f, 0, 0), tea, ink: 0);
        Plate(new Vector3(Thermometer.x, -1.16f, -.1f), 1.8f, () => brewed >= 1 ? "ÇAY HAZIR" : temperature >= 90 && temperature <= 96 ? "DEMLENİYOR" : temperature > 96 ? "ÇOK SICAK" : "SOĞUK");

        // Turned around the vertical axis; the first profile point is the top.
        Quaternion upright = Quaternion.FromToRotation(Vector3.forward, Vector3.down);
        Vector3 at = new Vector3(-.05f, -.05f, -.75f);
        stage.Add("Samovar", ToonMesh.Lathe(48, new Vector2(0, -.80f), new Vector2(.40f, -.78f), new Vector2(.48f, -.70f), new Vector2(.62f, -.62f),
            new Vector2(.70f, -.35f), new Vector2(.70f, .10f), new Vector2(.58f, .48f), new Vector2(.36f, .70f), new Vector2(.32f, .82f), new Vector2(.55f, .95f), new Vector2(.55f, 1.05f), new Vector2(0, 1.05f)),
            Stage.Brass, at, null, upright, .024f, 0);
        foreach (float y in new[] { .42f, -.18f })
            stage.Add("Hoop", ToonMesh.Torus(.70f, .035f), Stage.Copper, at + new Vector3(0, y, 0), null, upright, .012f);
        stage.Add("Chimney", ToonMesh.Disc(.20f, .42f, .03f), Stage.Copper, at + new Vector3(0, .95f, 0), null, upright);
        stage.Add("Crown", ToonMesh.Torus(.22f, .05f), Stage.Brass, at + new Vector3(0, 1.15f, 0), null, upright);
        foreach (float side in new[] { -1f, 1f })
        {
            stage.Add("Handle", ToonMesh.Torus(.17f, .045f), Stage.DarkWood, at + new Vector3(side * .84f, .16f, 0));
            stage.Add("Foot", ToonMesh.Sphere(.11f), Stage.Copper, at + new Vector3(side * .4f, -1.12f, -.2f));
        }
        stage.Pipe(at + new Vector3(.30f, -.38f, -.45f), at + new Vector3(.55f, -.38f, -.85f), .07f, Stage.Copper);
        stage.Add("Tap", ToonMesh.Box(new Vector3(.09f, .30f, .09f), .025f), Stage.Red, at + new Vector3(.55f, -.24f, -.85f));
        for (int i = 0; i < flames.Length; i++)
            flames[i] = stage.Add("Heater", ToonMesh.Sphere(.09f), Stage.Dull, at + new Vector3((i - 2) * .17f, -.78f, -.52f), ink: .01f);

        Vector3 flask = at + new Vector3(.78f, -1.02f, -.85f);
        stage.Add("Thermos", ToonMesh.Lathe(32, new Vector2(.12f, -.36f), new Vector2(.15f, -.32f), new Vector2(.15f, -.24f), new Vector2(.21f, -.16f), new Vector2(.21f, .30f), new Vector2(0, .30f)),
            Stage.Blue, flask, null, upright);
        stage.Add("Thermos band", ToonMesh.Torus(.21f, .03f), Stage.Steel, flask + Vector3.down * .16f, null, upright, .01f);
        stream = stage.Add("Tea stream", ToonMesh.Disc(.035f, .4f, .005f, 16), Stage.Amber, at + new Vector3(.62f, -.54f, -.86f), null, upright, .008f);
        stream.gameObject.SetActive(false);

        const float x = 2.75f;
        Plate(new Vector3(x, 1.38f, -.1f), 1.3f, () => "ISITICI");
        stage.Add("Knob seat", ToonMesh.Disc(.50f, .10f, .03f, 48), Stage.Dull, new Vector3(x, .70f, -.05f), shadowZ: 0);
        knob = stage.Group("Knob", new Vector3(x, .70f, -.24f));
        stage.Add("Knob body", ToonMesh.Gear(18, .37f, .41f, .24f), Stage.Red, Vector3.zero, knob);
        stage.Add("Knob face", ToonMesh.Disc(.28f, .08f, .025f), Stage.Red, Vector3.back * .13f, knob);
        stage.Add("Pointer", ToonMesh.Box(new Vector3(.06f, .30f, .04f), .012f), Stage.Cream, new Vector3(0, .16f, -.18f), knob, ink: .008f);
        for (int i = 0; i < 3; i++)
            heat[i] = AddKey(Settings[i], new Vector3(x + (i - 1) * .82f, -.22f, 0), new Vector2(.72f, .34f), Stage.Cream, .125f);
        fill = AddKey("TERMOSU DOLDUR", new Vector3(x, -1.02f, 0), new Vector2(2.2f, .42f), Stage.Cream, .16f);
    }

    private protected override void Animate(float dt)
    {
        Aim(dial, temperature, dt, temperature > 100f ? 3f : 0f);
        tea.localScale = new Vector3(Mathf.Max(.001f, brewed), 1, 1);
        knobAngle = Mathf.Lerp(knobAngle, (heater - 1) * 60f, 1f - Mathf.Exp(-14f * dt));
        knob.localRotation = Quaternion.Euler(0, 0, -knobAngle);
        for (int i = 0; i < 3; i++) heat[i].selected = heater == i;
        for (int i = 0; i < flames.Length; i++)
        {
            stage.Repaint(flames[i], heater == 0 ? Stage.Dull : heater == 1 ? Stage.Yellow : Stage.Red);
            flames[i].localScale = Vector3.one * (heater == 0 ? 1f : 1.1f + .12f * heater * Mathf.Sin(Time.unscaledTime * 9f + i * 1.9f));
        }
        if (stream.gameObject.activeSelf != Locked) stream.gameObject.SetActive(Locked);
        if (temperature > 88f && Time.unscaledTime > nextSteam)
        {
            nextSteam = Time.unscaledTime + (temperature > 97f ? .8f : 1.7f);
            Burst(new Vector3(-.05f, 1.15f, -.75f), true);
        }
    }

    private protected override void Interact()
    {
        for (int i = 0; i < 3; i++) if (Clicked(heat[i])) { heater = i; PlayMechanicCue(MechanicCue.Click); }
        if (ClickedAt(knob.localPosition, Vector2.one * .85f)) { heater = (heater + 1) % 3; PlayMechanicCue(MechanicCue.Click); }
        if (Clicked(fill)) Fill();
    }
}
