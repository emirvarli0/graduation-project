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
    [Tooltip("The taped floor (x, z) he keeps the player out of until he leaves for tea.")]
    public Rect guardedArea;
    [Tooltip("The only opening in the tape, on the south side: x is its left end, y its right end.")]
    public Vector2 guardedOpening;
    [TextArea(2, 8)] public string claim;
    [TextArea(2, 6)] public string leavingText;
    [TextArea(2, 6)] public string canteenText;

    private Vector3 canteenPosition;
    private Quaternion canteenRotation;

    public bool Walking { get; private set; }
    private NavMeshObstacle closedOpening;
    private bool Guarding => closedOpening != null && closedOpening.enabled;
    /// <summary>Degrees left in the current turn, so the head can look into it.</summary>
    public float TurnRemaining { get; private set; }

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
        if (guardedArea.width <= 0f || guardedOpening.y <= guardedOpening.x) return;
        // He is one man in a wide opening, so the floor behind him closes too while he is on duty.
        var gate = new GameObject("Guarded opening / Bant 3");
        gate.transform.SetParent(transform.parent, false);
        gate.transform.SetPositionAndRotation(new Vector3((guardedOpening.x + guardedOpening.y) * .5f, 1f, guardedArea.yMin), Quaternion.identity);
        closedOpening = gate.AddComponent<NavMeshObstacle>();
        closedOpening.shape = NavMeshObstacleShape.Box;
        closedOpening.size = new Vector3(guardedOpening.y - guardedOpening.x, 2f, .3f);
        closedOpening.carving = true;
        closedOpening.carveOnlyStationary = false;
    }

    /// <summary>While he is on duty a walk into the taped area ends in front of him.</summary>
    public bool TurnsAway(FactoryInvestigationLevel level, Vector3 destination, out Vector3 inFront)
    {
        inFront = transform.position + Quaternion.Euler(guardEulerAngles) * Vector3.forward * 1.7f;
        if (!Guarding || Mathf.Abs(destination.y - guardPosition.y) > 1.5f ||
            !guardedArea.Contains(new Vector2(destination.x, destination.z))) return false;
        bool close = Vector3.Distance(level.player.transform.position, transform.position) < 5f;
        level.ShowToast(Walking ? "Rıfat henüz uzaklaşmadı. Biraz bekleyeyim." :
            close ? "Şef Rıfat: \"Dur orada! Şeridin gerisine geç, işine bak.\"" :
            "Şef Rıfat şeridin girişini tutuyor. Önce onu oradan uzaklaştırmalıyım.");
        if (close) GetComponent<InvestigationNpcRoutine>()?.Notice();
        return true;
    }

    private void OpenTape()
    {
        if (closedOpening != null) closedOpening.enabled = false;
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
        // The first path started beside the floor he was blocking. That space is free again now.
        yield return new WaitForSeconds(.15f);
        var direct = new NavMeshPath();
        if (NavMesh.SamplePosition(transform.position, out var start, 1.5f, NavMesh.AllAreas) &&
            NavMesh.SamplePosition(canteenPosition, out var end, 1.5f, NavMesh.AllAreas) &&
            NavMesh.CalculatePath(start.position, end.position, NavMesh.AllAreas, direct) &&
            direct.status == NavMeshPathStatus.PathComplete) path = direct;
        FactoryInvestigationLevel level = FactoryInvestigationLevel.Instance;
        Vector3 departure = transform.position;
        float currentSpeed = 0f, turnVelocity = 0f;
        float travelSpeed = Mathf.Min(walkSpeed, 2.05f);
        bool leftGuard = false;
        float blockedFor = 0f;
        Vector3[] corners = path.corners;
        for (int i = 0; i < corners.Length; i++)
        {
            Vector3 corner = corners[i];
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
                    TurnRemaining = 0f;
                    blockedFor += Time.deltaTime;
                    if (blockedFor >= 1.2f && blockedFor - Time.deltaTime < 1.2f)
                        level.ShowToast("Rıfat geçmek için yol bekliyor.");
                    yield return null;
                    continue;
                }
                blockedFor = 0f;
                TurnRemaining = InvestigationNpcRoutine.TurnAlongPath(transform, corners, i, ref turnVelocity);
                currentSpeed = Mathf.MoveTowards(currentSpeed, InvestigationNpcRoutine.PathSpeed(travelSpeed, TurnRemaining,
                    direction.magnitude, i == corners.Length - 1), Time.deltaTime * 2.8f);
                transform.position = Vector3.MoveTowards(transform.position, target, currentSpeed * Time.deltaTime);
                if (!leftGuard && (transform.position - departure).sqrMagnitude > 16f)
                {
                    leftGuard = true;
                    OpenTape();
                    level.RecordEvidence("rifat-left", "Rıfat çay almaya gitti", "Bant 3'ün başı boş kaldı.");
                }
                yield return null;
            }
        }
        float restYaw = canteenRotation.eulerAngles.y;
        while (Mathf.Abs(TurnRemaining = Mathf.DeltaAngle(transform.eulerAngles.y, restYaw)) > .5f)
        {
            transform.rotation = Quaternion.Euler(0f, InvestigationNpcRoutine.EaseYaw(transform.eulerAngles.y, restYaw, ref turnVelocity), 0f);
            yield return null;
        }
        TurnRemaining = 0f;
        transform.rotation = canteenRotation;
        OpenTape();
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
