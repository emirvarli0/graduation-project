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
        if (Solved) { inventory.ShowObservation(spot, canteenText); return; }
        bool firstTalk = !level.HasEvidence("rifat-statement");
        level.RecordEvidence("rifat-statement", "Şef Rıfat'ın iddiası", "Rıfat'a göre Orhan dün gece 22:15'te çalışan banda elini kaptırıp elektrik akımına kapıldı.");
        // He only becomes distractible once there is a reason to look at Line 3 more closely.
        if (firstTalk || !level.HasEvidence("shift-printout")) { inventory.ShowObservation(spot, claim); return; }
        base.Open(level, inventory);
    }

    public bool SendForTea()
    {
        var level = FactoryInvestigationLevel.Instance;
        if (Solved || !level.HasEvidence("shift-printout")) return false;
        MarkSolved();
        level.RecordEvidence("rifat-left", "Rıfat çay almaya gitti", "Bant 3'ün başı boş kaldı.");
        FactoryAdventureSystem.Instance.ShowObservation(GetComponent<InvestigationSpot>(), leavingText);
        StartCoroutine(WalkToCanteen());
        return true;
    }

    private IEnumerator WalkToCanteen()
    {
        Walking = true;
        var path = new NavMeshPath();
        if (NavMesh.SamplePosition(transform.position, out var from, 2f, NavMesh.AllAreas) &&
            NavMesh.SamplePosition(canteenPosition, out var to, 2f, NavMesh.AllAreas) &&
            NavMesh.CalculatePath(from.position, to.position, NavMesh.AllAreas, path))
        {
            foreach (var corner in path.corners)
            {
                Vector3 target = new Vector3(corner.x, canteenPosition.y, corner.z);
                while ((target - transform.position).sqrMagnitude > .01f)
                {
                    Vector3 direction = target - transform.position;
                    transform.rotation = Quaternion.LookRotation(new Vector3(direction.x, 0, direction.z).normalized);
                    transform.position = Vector3.MoveTowards(transform.position, target, walkSpeed * Time.deltaTime);
                    yield return null;
                }
            }
        }
        transform.SetPositionAndRotation(canteenPosition, canteenRotation);
        Walking = false;
    }

    protected override bool DrawPuzzle(Rect area)
    {
        if (GUI.Button(new Rect(area.x, area.y + 20, area.width, 48), "\"Şef, yemekhanede çay yeni demlenmiş. Soğumadan yetişin.\"", button)) { SendForTea(); return false; }
        if (GUI.Button(new Rect(area.x, area.y + 80, area.width, 48), "\"Tamam şef, uzaklaşıyorum.\"", button)) { Close(); return false; }
        return true;
    }
}
