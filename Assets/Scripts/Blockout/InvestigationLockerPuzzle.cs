using UnityEngine;
using Stage = ToonPuzzleStage;

/// <summary>Physical four-wheel locker lock, using both discovered numbers.</summary>
public sealed class InvestigationLockerPuzzle : ToonPuzzlePanel
{
    private readonly int[] digits=new int[4];
    protected override string Heading=>"ORHAN'IN DOLABI / MEKANİK KİLİT";
    protected override string Instructions=>"Servis anahtarı koruyucu kapağı açtı. Dört metal çarkı döndürerek kota listesi ve buharlı aynadaki sayıları birleştir.";
    protected override string Hint=>"Kota kodu 0419. Ayna bunun üzerine 102 eklemeyi söylüyor.";
    protected override string SolvedText=>"Orhan'ın dolabından not defteri ve sevk formu alındı.";
    protected override void ResetPieces()=>System.Array.Clear(digits,0,digits.Length);
    public override void Open(FactoryInvestigationLevel level,FactoryAdventureSystem inventory)
    {
        if(!Solved&&!level.HasEvidence("service-key-copy")){inventory.ShowObservation(GetComponent<InvestigationSpot>(),"Kilidin koruma kapağının servis anahtarı kırılmış. Tornada bir kopya yapmalıyım.");return;}
        if(!Solved&&(!level.HasEvidence("quota-code")||!level.HasEvidence("mirror-code"))){inventory.ShowObservation(GetComponent<InvestigationSpot>(),"Dört haneli dolap şifresi gerekiyor. Kota panosunu ve buharla kaplanan duş aynasını incelemeliyim.");return;}
        base.Open(level,inventory);
    }
    private void Confirm()
    {
        int code=digits[0]*1000+digits[1]*100+digits[2]*10+digits[3];
        if(code!=521){feedback="Mandal açılmadı. İki ipucunu yeniden kontrol et.";PlayMechanicCue(MechanicCue.Click);return;}
        PlayMechanicCue(MechanicCue.Click);Settle("Mandal açıldı.",Unlock);
    }
    private void Unlock()
    {
        MarkSolved();var level=FactoryInvestigationLevel.Instance;var inventory=FactoryAdventureSystem.Instance;
        level.RecordEvidence("orhan-secret-notebook","Orhan'ın kayıp sevkiyat defteri","Günde 500 kasa üretiliyor. Şehre 120 kasa gidiyor; kalan 380 kasa Bölüm 0 – Merkez hattına yönlendiriliyor.");
        level.RecordEvidence("form-draft","Yarım kalmış Form 42-B","Orhan'ın revir sevk kâğıdı tamamlanmamış. Vardiya amirinin ıslak imzası ve mührü gerekiyor.");
        level.RecordEvidence("clue-2","Cinayet İpucu #2: İz silme ve kayıp sevkiyat","Duşta bulunan siyah eldiven ve ayak izleri, dış kapısı olmayan duşlarda birinin izini yıkadığını gösteriyor. Orhan kayıp sevkiyatın peşindeydi.");
        inventory.AddInvestigationDocument("Orhan'ın cep defteri");inventory.AddInvestigationDocument("Form 42-B taslağı");
        inventory.ShowObservation(GetComponent<InvestigationSpot>(),"500 kasa üretiliyor ama şehre 120 kasa gidiyor. Kalanı Bölüm 0'a aktarıyorlar. Orhan bunun peşindeymiş. Dolapta yarım kalmış bir Form 42-B de var.");
    }
    // ---- Lock model ----------------------------------------------------------
    private const float Radius = .60f, WheelY = .30f, WheelZ = -.12f;
    private readonly Transform[] rims = new Transform[4];
    private readonly Key[] up = new Key[4], down = new Key[4];
    private readonly float[] roll = new float[4], rollVelocity = new float[4];
    private Transform bolt;
    private Key latch;
    private float opened;

    private static float X(int wheel) => -1.35f + wheel * .9f;

    private protected override void Build()
    {
        Backdrop(Stage.Locker, Stage.LockerDark);
        for (int i = 0; i < 4; i++)
            stage.Add("Vent", ToonMesh.Box(new Vector3(1.1f, .07f, .05f), .02f), Stage.LockerDark, new Vector3(-3.2f, -.62f - i * .2f, -.02f), ink: .01f);
        Note(new Vector3(-3.15f, .95f, -.06f), 4f, "KOTA\n0419");
        Note(new Vector3(-3.15f, .13f, -.06f), -3f, "AYNA\n+102");

        stage.Add("Lock body", ToonMesh.Box(new Vector3(4.0f, 2.45f, .22f), .07f), Stage.Dull, new Vector3(0, WheelY, -.11f), shadowZ: 0);
        Quaternion across = Quaternion.Euler(0, 90, 0);
        for (int i = 0; i < 4; i++)
        {
            var at = new Vector3(X(i), WheelY, WheelZ);
            stage.Add("Drum", ToonMesh.Disc(Radius, .60f, .02f, 48), Stage.Cream, at, null, across);
            rims[i] = stage.Group("Rims", at);
            foreach (float side in new[] { -.33f, .33f })
                stage.Add("Rim", ToonMesh.Gear(20, .62f, .68f, .10f), Stage.Brass, new Vector3(side, 0, 0), rims[i], across);
            up[i] = AddKey("", new Vector3(X(i), WheelY + .98f, -.2f), new Vector2(.52f, .26f), Stage.Cream);
            down[i] = AddKey("", new Vector3(X(i), WheelY - .98f, -.2f), new Vector2(.52f, .26f), Stage.Cream);
            Arrow(up[i], 0, .09f);
            Arrow(down[i], 180, .09f);
        }
        foreach (float side in new[] { -1f, 1f })
            stage.Add("Reading mark", ToonMesh.Extrude(.08f, new Vector2(-.12f, 0), new Vector2(.09f, .11f), new Vector2(.09f, -.11f)), Stage.Red,
                new Vector3(side * 1.9f, WheelY, -.5f), null, Quaternion.Euler(0, 0, side < 0 ? 180 : 0));

        stage.Add("Keeper", ToonMesh.Box(new Vector3(.5f, .9f, .56f), .06f), Stage.Steel, new Vector3(3.45f, WheelY, -.28f), shadowZ: 0);
        bolt = stage.Add("Bolt", ToonMesh.Box(new Vector3(1.6f, .3f, .2f), .05f), Stage.Brass, new Vector3(2.65f, WheelY, -.3f));
        latch = AddKey("MANDALI ÇEK", new Vector3(0, -1.36f, 0), new Vector2(2.2f, .36f), Stage.Cream, .17f);
    }

    private void Note(Vector3 at, float tilt, string text)
    {
        stage.Add("Note", ToonMesh.Box(new Vector3(1.15f, .68f, .02f), .005f), Stage.Cream, at, null, Quaternion.Euler(0, 0, tilt), .012f, 0);
        stage.Add("Tape", ToonMesh.Box(new Vector3(.4f, .14f, .015f), .004f), Stage.Yellow, at + new Vector3(0, .34f, -.02f), null, Quaternion.Euler(0, 0, -tilt), .008f);
        Caption(at + Vector3.back * .02f, 1.1f, .6f, .19f, () => text);
    }

    private void Step(int wheel, int by)
    {
        digits[wheel] = (digits[wheel] + by + 10) % 10;
        feedback = "";
        PlayMechanicCue(MechanicCue.Click);
    }

    private protected override void Animate(float dt)
    {
        for (int i = 0; i < 4; i++)
        {
            // Take the short way round between 9 and 0.
            float goal = roll[i] + Mathf.DeltaAngle(roll[i] * 36f, digits[i] * 36f) / 36f;
            roll[i] = Mathf.SmoothDamp(roll[i], goal, ref rollVelocity[i], .07f, Mathf.Infinity, dt);
            rims[i].localRotation = Quaternion.Euler(roll[i] * 36f, 0, 0);
        }
        opened = Mathf.MoveTowards(opened, Locked ? 1f : 0f, dt * 2.5f);
        bolt.localPosition = new Vector3(2.65f - .62f * Mathf.SmoothStep(0, 1, opened), WheelY, -.3f);
    }

    private protected override void Interact()
    {
        for (int i = 0; i < 4; i++)
        {
            if (Event.current.type == EventType.Repaint) DrawDigits(i);
            var face = new Vector3(X(i), WheelY, WheelZ - Radius);
            // Clicking the number above or below rolls that number to the middle.
            if (Clicked(up[i], false)) Step(i, 1);
            if (Clicked(down[i], false)) Step(i, -1);
            if (ClickedAt(face + Vector3.up * .33f, new Vector2(.75f, .60f))) Step(i, -1);
            if (ClickedAt(face + Vector3.down * .33f, new Vector2(.75f, .60f))) Step(i, 1);
        }
        if (Clicked(latch)) Confirm();
    }

    private void DrawDigits(int wheel)
    {
        int nearest = Mathf.RoundToInt(roll[wheel]);
        for (int k = nearest - 1; k <= nearest + 1; k++)
        {
            float angle = (roll[wheel] - k) * 36f;
            if (Mathf.Abs(angle) > 48f) continue;
            var at = new Vector3(X(wheel), WheelY + Mathf.Sin(angle * Mathf.Deg2Rad) * Radius, WheelZ - Mathf.Cos(angle * Mathf.Deg2Rad) * Radius);
            Write(at, .6f, .6f, Mathf.Lerp(.44f, .18f, Mathf.Abs(angle) / 40f), ((k % 10 + 10) % 10).ToString());
        }
    }
}
