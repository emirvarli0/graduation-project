using UnityEngine;
using UnityEngine.AI;

/// <summary>Drives a small storybook walk on the unrigged goat mesh.</summary>
public sealed class GoatWorkerVisualMotion : MonoBehaviour
{
    [SerializeField] private NavMeshAgent agent;
    [SerializeField, Min(0f)] private float strideHeight = 0.018f;
    [SerializeField, Min(0f)] private float strideFrequency = 9f;
    [SerializeField, Min(0f)] private float swayDegrees = 1.8f;
    [SerializeField, Range(0f, 1f)] private float legSwing = 0.34f;

    private InvestigationNpcRig investigationRig;
    private InvestigationNpcRig.Activity interactionActivity;
    private System.Action contact;
    private Vector3 reachPoint;
    private float interactionStarted, interactionDuration, crouchBlend;
    private bool interactionTalk, crouchRequested;
    private GameObject heldTool;
    public bool InteractionAnimating => contact != null;
    private Vector3 restPosition;
    private Quaternion restRotation;
    private Vector3 previousParentPosition;
    private float stridePhase;
    private float activity;
    private Renderer[] renderers;
    private MaterialPropertyBlock properties;
    private static readonly int WalkPhase = Shader.PropertyToID("_WalkPhase");
    private static readonly int WalkAmount = Shader.PropertyToID("_WalkAmount");

    private void Awake()
    {
        if (agent == null) agent = GetComponentInParent<NavMeshAgent>();
        restPosition = transform.localPosition;
        restRotation = transform.localRotation;
        previousParentPosition = transform.parent != null ? transform.parent.position : transform.position;
        renderers = GetComponentsInChildren<Renderer>(true);
        properties = new MaterialPropertyBlock();
    }

    public void InitializeForInvestigation()
    {
        if(investigationRig==null)investigationRig=new InvestigationNpcRig(transform,"PLAYER");
    }

    public bool BeginInteraction(InvestigationSpot spot,string selected,System.Action onContact)
    {
        if(investigationRig==null||spot==null||spot.kind==InvestigationSpot.SpotKind.Stairs||spot.kind==InvestigationSpot.SpotKind.Exit)return false;
        var pickup=spot.GetComponent<InvestigationPickup>();
        interactionTalk=spot.kind==InvestigationSpot.SpotKind.Witness;
        interactionActivity=interactionTalk?InvestigationNpcRig.Activity.None:
            pickup!=null&&!pickup.Taken?InvestigationNpcRig.Activity.Reach:
            (!string.IsNullOrEmpty(selected)||spot.GetComponent<InvestigationPuzzlePanel>()!=null)?InvestigationNpcRig.Activity.ToolUse:InvestigationNpcRig.Activity.ReadNote;
        reachPoint=FactoryWorldItems.Instance!=null?FactoryWorldItems.Instance.ReachPoint(spot):spot.transform.position;
        crouchRequested=!interactionTalk&&reachPoint.y-(transform.parent!=null?transform.parent.position.y:transform.position.y)<.75f;
        interactionDuration=interactionTalk ? .30f : crouchRequested ? .82f : .65f;interactionStarted=Time.time;contact=onContact;
        if(heldTool!=null)Destroy(heldTool);
        if(!interactionTalk&&!string.IsNullOrEmpty(selected)&&FactoryWorldItems.Instance!=null&&investigationRig.RightHand!=null)
        {
            heldTool=FactoryWorldItems.Instance.CreateModel(selected,investigationRig.RightHand);
            heldTool.transform.localPosition=new Vector3(0,-.045f,-.065f);
            heldTool.transform.localRotation=Quaternion.Euler(78,0,0);
            heldTool.transform.localScale=Vector3.one*.72f;
        }
        return true;
    }

    private void PoseInvestigation()
    {
        Vector3 world=transform.parent!=null?transform.parent.position:transform.position;
        bool busy=contact!=null;
        if(busy&&transform.parent!=null)
        {
            Vector3 direction=reachPoint-transform.parent.position;direction.y=0;
            if(direction.sqrMagnitude>.025f)transform.parent.rotation=Quaternion.RotateTowards(transform.parent.rotation,Quaternion.LookRotation(direction.normalized),410f*Time.deltaTime);
        }
        crouchBlend=Mathf.MoveTowards(crouchBlend,busy&&crouchRequested?1f:0f,Time.deltaTime*3f);
        bool talking=interactionTalk&&(busy||FactoryAdventureSystem.PanelOpen||InvestigationPuzzlePanel.AnyOpen);
        if(interactionTalk&&!talking)interactionTalk=false;
        investigationRig.Pose(world,busy?interactionActivity:InvestigationNpcRig.Activity.None,talking,0f,crouchBlend,Time.deltaTime);
        if(busy&&!interactionTalk&&(interactionActivity==InvestigationNpcRig.Activity.Reach||interactionActivity==InvestigationNpcRig.Activity.ToolUse))
        {
            float t=Mathf.Clamp01((Time.time-interactionStarted)/interactionDuration);
            investigationRig.ReachTowards(reachPoint,Mathf.SmoothStep(0,1,Mathf.Clamp01(t*1.5f))*.92f);
        }
        if(busy&&Time.time-interactionStarted>=interactionDuration)
        {
            var action=contact;contact=null;interactionActivity=InvestigationNpcRig.Activity.None;crouchRequested=false;
            if(heldTool!=null){Destroy(heldTool);heldTool=null;}
            action?.Invoke();
        }
    }
    private void LateUpdate()
    {
        if(investigationRig!=null){PoseInvestigation();return;}
        if (properties == null) properties = new MaterialPropertyBlock();
        if (renderers == null) renderers = GetComponentsInChildren<Renderer>(true);

        Vector3 parentPosition = transform.parent != null ? transform.parent.position : transform.position;
        Vector3 displacement = parentPosition - previousParentPosition;
        displacement.y = 0f;
        previousParentPosition = parentPosition;

        // Parent displacement also covers the controller's manual movement fallback.
        float speed = Time.deltaTime > 0f ? displacement.magnitude / Time.deltaTime : 0f;
        float targetActivity = Mathf.Clamp01(speed / Mathf.Max(0.1f, agent != null ? agent.speed : 3.2f));
        activity = Mathf.MoveTowards(activity, targetActivity, Time.deltaTime * 5f);
        if (activity > 0.001f) stridePhase += Time.deltaTime * strideFrequency * Mathf.Max(0.4f, targetActivity);

        float step = Mathf.Sin(stridePhase);
        transform.localPosition = restPosition + Vector3.up * (Mathf.Abs(step) * strideHeight * activity);
        transform.localRotation = restRotation * Quaternion.Euler(0f, 0f, step * swayDegrees * activity);
        for (int i = 0; i < renderers.Length; i++)
        {
            Renderer part = renderers[i];
            if (part == null) continue;
            part.GetPropertyBlock(properties);
            properties.SetFloat(WalkPhase, stridePhase);
            properties.SetFloat(WalkAmount, activity * legSwing);
            part.SetPropertyBlock(properties);
        }
    }
    private void OnDestroy(){investigationRig?.Dispose();}
}