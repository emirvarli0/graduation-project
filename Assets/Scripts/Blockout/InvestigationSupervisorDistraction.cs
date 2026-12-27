using System.Collections;
using UnityEngine;
using UnityEngine.AI;

/// <summary>Chief Rıfat guards Line 3 until the player talks him into leaving for tea (GDD Chapter 1).</summary>
public sealed class InvestigationSupervisorDistraction : InvestigationPuzzlePanel
{
    [Tooltip("Where he stands beside Line 3. His scene position is the canteen he walks back to.")]
    public Vector3 guardPosition;
    public Vector3 guardEulerAngles;
    public float walkSpeed = 4f;
    [TextArea(2, 8)] public string claim;
    [TextArea(2, 6)] public string leavingText;
    [TextArea(2, 6)] public string canteenText;

    private Vector3 canteenPosition;
    private Quaternion canteenRotation;

    public bool Walking { get; private set; }

    protected override string Heading => "ŞEF RIFAT";
    protected override string Instructions => "\"Hâlâ burada mısın? Şeridin gerisine geç, işine bak.\"";
    protected override string Hint => "Şef çayı kaçırmak istemez.";
    protected override string SolvedText => canteenText;
    protected override bool CanReset => false;
    protected override void ResetPieces() { }

    private void Start()
    {
        canteenPosition = transform.position;
        canteenRotation = transform.rotation;
        transform.SetPositionAndRotation(guardPosition, Quaternion.Euler(guardEulerAngles));
    }

    public override void Open(FactoryInvestigationLevel level, FactoryAdventureSystem inventory)
    {
        level.player.Stop();
        var spot = GetComponent<InvestigationSpot>();
        if (Solved)
        {
            if (level.HasEvidence("form-draft") && level.HasEvidence("machine-log") && !level.HasEvidence("form-stamped"))
            {
                inventory.ShowObservationChoice(spot, "Form 42-B mi? İmzamı her kâğıda atamam. Biz üretiriz, yaşam devam eder.",
                    "Sayaç 22:11'de durmuş. Müfettişler kota raporunu görürse ne olur?", StampForm);
                return;
            }
            inventory.ShowObservation(spot, canteenText);
            return;
        }
        bool firstTalk = !level.HasEvidence("rifat-statement");
        level.RecordEvidence("rifat-statement", "Şef Rıfat'ın iddiası", "Rıfat'a göre Orhan dün gece 22:15'te çalışan banda elini kaptırıp elektrik akımına kapıldı.");
        // He only becomes distractible once there is a reason to look at Line 3 more closely.
        if (firstTalk || !level.HasEvidence("shift-printout")) { inventory.ShowObservation(spot, claim); return; }
        level.ClosePanels();
        inventory.ShowObservationChoice(spot, "Hâlâ burada mısın? Şeridin gerisine geç, işine bak.",
            "Şef, çay yeni demlenmiş. Soğumadan yetişin.", SendForTea);
    }

    private bool StampForm()
    {
        var level = FactoryInvestigationLevel.Instance;
        var inventory = FactoryAdventureSystem.Instance;
        if (!level.HasEvidence("form-draft") || !level.HasEvidence("machine-log")) return false;
        level.RecordEvidence("form-stamped", "İmzalı ve mühürlü Form 42-B", "Makine sayacı vardiya raporuyla çelişiyor. Rıfat primini kaybetmemek için formu imzalayıp mühürledi.");
        inventory.AddInvestigationDocument("İmzalı Form 42-B");
        inventory.ShowObservation(GetComponent<InvestigationSpot>(), "Peki, peki! Müdürün haberi olmasın. Al şu mühürlü formu. Biz üretiriz, yaşam devam eder.");
        return true;
    }
    public bool SendForTea()
    {
        var level = FactoryInvestigationLevel.Instance;
        if (Solved || !level.HasEvidence("shift-printout")) return false;
        var path = new NavMeshPath();
        if (!NavMesh.SamplePosition(transform.position, out var from, 1.5f, NavMesh.AllAreas) ||
            !NavMesh.SamplePosition(canteenPosition, out var to, 1.5f, NavMesh.AllAreas) ||
            !NavMesh.CalculatePath(from.position, to.position, NavMesh.AllAreas, path) ||
            path.status != NavMeshPathStatus.PathComplete)
        {
            feedback = "Yemekhaneye giden yol kapalı. Şef şu anda yerinden ayrılamıyor.";
            var identity = GetComponent<InvestigationNpcIdentity>();
            FactoryAdventureSystem.Instance.ShowObservation(GetComponent<InvestigationSpot>().title, feedback, false,
                identity != null && identity.definition != null ? identity.definition.dialoguePortrait : null);
            return false;
        }

        MarkSolved();
        Walking = true;
        FactoryAdventureSystem.Instance.ShowObservation(GetComponent<InvestigationSpot>(), leavingText);
        StartCoroutine(WalkToCanteen(path));
        return true;
    }

    private IEnumerator WalkToCanteen(NavMeshPath path)
    {
        // Finish the exchange before he turns and walks away.
        while (FactoryAdventureSystem.PanelOpen) yield return null;
        FactoryInvestigationLevel level = FactoryInvestigationLevel.Instance;
        Vector3 departure = transform.position;
        float currentSpeed = 0f;
        float travelSpeed = Mathf.Min(walkSpeed, 2.05f);
        bool leftGuard = false;
        float blockedFor = 0f;
        foreach (var corner in path.corners)
        {
            Vector3 target = new Vector3(corner.x, transform.position.y, corner.z);
            while ((target - transform.position).sqrMagnitude > .0064f)
            {
                Vector3 direction = target - transform.position;
                Vector3 toPlayer = level.player.transform.position - transform.position;
                toPlayer.y = 0f;
                if (level.currentFloor == 0 && toPlayer.magnitude < 1.25f &&
                    Vector3.Dot(direction.normalized, toPlayer.normalized) > .35f)
                {
                    currentSpeed = 0f;
                    blockedFor += Time.deltaTime;
                    if (blockedFor >= 1.2f && blockedFor - Time.deltaTime < 1.2f)
                        level.ShowToast("Rıfat geçmek için yol bekliyor.");
                    yield return null;
                    continue;
                }
                blockedFor = 0f;
                Quaternion facing = Quaternion.LookRotation(direction.normalized, Vector3.up);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, facing, 150f * Time.deltaTime);
                float alignment = Quaternion.Angle(transform.rotation, facing);
                float desiredSpeed = alignment > 45f ? 0f : travelSpeed * Mathf.Clamp01(direction.magnitude / .75f);
                currentSpeed = Mathf.MoveTowards(currentSpeed, desiredSpeed, Time.deltaTime * 2.8f);
                if (alignment < 45f)
                    transform.position = Vector3.MoveTowards(transform.position, target, currentSpeed * Time.deltaTime);
                if (!leftGuard && (transform.position - departure).sqrMagnitude > 16f)
                {
                    leftGuard = true;
                    level.RecordEvidence("rifat-left", "Rıfat çay almaya gitti", "Bant 3'ün başı boş kaldı.");
                }
                yield return null;
            }
        }
        while (Quaternion.Angle(transform.rotation, canteenRotation) > .5f)
        {
            transform.rotation = Quaternion.RotateTowards(transform.rotation, canteenRotation, 100f * Time.deltaTime);
            yield return null;
        }
        transform.rotation = canteenRotation;
        if (!leftGuard) level.RecordEvidence("rifat-left", "Rıfat çay almaya gitti", "Bant 3'ün başı boş kaldı.");
        Walking = false;
    }

    protected override bool DrawPuzzle(Rect area)
    {
        if (IndustrialUiArt.PaperButton(new Rect(area.x, area.y + 20, area.width, 48), "\"Şef, yemekhanede çay yeni demlenmiş. Soğumadan yetişin.\"", button)) { SendForTea(); return false; }
        if (IndustrialUiArt.PaperButton(new Rect(area.x, area.y + 80, area.width, 48), "\"Tamam şef, uzaklaşıyorum.\"", button)) { Close(); return false; }
        return true;
    }
}
