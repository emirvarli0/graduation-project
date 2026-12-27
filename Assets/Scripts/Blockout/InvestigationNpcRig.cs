using System.Collections.Generic;
using UnityEngine;

/// <summary>Articulated skin for the authored storybook meshes, including their ink contours.</summary>
public sealed class InvestigationNpcRig
{
    public enum Activity { None, GuardLedger, Records, PatientCheck, BoilerCheck, PanelCheck, TeaBreak, Reach, ToolUse, ReadNote }
    private enum Joint { Pelvis, Chest, Neck, Head, LeftArm, LeftElbow, LeftHand, RightArm, RightElbow, RightHand,
        LeftHip, LeftKnee, LeftFoot, RightHip, RightKnee, RightFoot, Tail, Held, CoatLeft, CoatRight }

    private struct Anatomy
    {
        public float hip, legWidth, ankle, neck, head, stride, armSwing, legSwing;
        public Vector3 shoulder, elbow, wrist;

        public Anatomy(float hip, float width, float ankle, float neck, float head,
            Vector3 shoulder, Vector3 elbow, Vector3 wrist, float stride, float armSwing, float legSwing)
        {
            this.hip = hip; legWidth = width; this.ankle = ankle;
            this.neck = neck; this.head = head;
            this.shoulder = shoulder; this.elbow = elbow; this.wrist = wrist;
            this.stride = stride; this.armSwing = armSwing; this.legSwing = legSwing;
        }
    }

    private readonly Anatomy anatomy;
    private readonly string role;
    private readonly Transform model;
    private readonly Transform[] bones;
    private readonly List<Mesh> meshes = new List<Mesh>();
    private Vector3 pelvisRest, previousPosition;
    private float phase, gait, workBlend, talkBlend, turnBlend, previousYaw;
    private readonly bool memorialPose;
    private bool positionKnown;
    // In-place turns: each foot keeps its world heading until it takes its own step.
    private const float FootTwistLimit = 24f, FootStepTime = .26f;
    private float leftFootYaw, rightFootYaw, footStepFrom, footStepTime, settleTime;
    private int steppingFoot;
    private float lookLead, lookLeadVelocity;
    private Activity activeActivity;
    private GameObject workProp, secondaryProp;

    public InvestigationNpcRig(InvestigationNpcIdentity identity) : this(
        identity.visualRoot != null && identity.visualRoot.childCount > 0 ? identity.visualRoot.GetChild(0) : null,
        identity.StableId, true) { }

    public InvestigationNpcRig(Transform character, string stableRole, bool workProps = false, bool memorial = false)
    {
        role = stableRole;memorialPose=memorial;bones=new Transform[memorial?20:18];
        model = character;
        if (model == null) return;
        anatomy = Profile(role);
        MeshRenderer[] sources = model.GetComponentsInChildren<MeshRenderer>(!memorialPose);
        BuildSkeleton();
        foreach (var source in sources) Skin(source);
        if (workProps) BuildWorkProps(sources);
    }

    public Transform RightHand => bones[(int)Joint.RightHand];
    public Transform LeftHand => bones[(int)Joint.LeftHand];
    public Transform HeadBone => bones[(int)Joint.Head];
    public Transform PelvisBone => bones[(int)Joint.Pelvis];
    // Joint positions follow ArtSource/BuildChapterOneNPCs.py. The model faces local -Z.
    private static Anatomy Profile(string id)
    {
        if (id == "PLAYER")
            return new Anatomy(.84f,.253f,.155f,1.29f,1.57f,
                new Vector3(.195f,1.24f,.036f),new Vector3(.333f,1.01f,-.025f),
                new Vector3(.365f,.79f,-.105f),1.96f,21f,31f);
        if (id == "NPC_MEDIC")
            return new Anatomy(1.00f, .198f, .20f, 1.57f, 2.10f,
                new Vector3(.17f, 1.52f, .03f), new Vector3(.28f, 1.27f, -.011f),
                new Vector3(.337f, .98f, -.082f), 1.32f, 18f, 27f);
        if (id == "NPC_TECHNICIAN")
            return new Anatomy(.72f, .264f, .16f, 1.23f, 1.42f,
                new Vector3(.24f, 1.22f, .016f), new Vector3(.35f, 1.03f, -.025f),
                new Vector3(.41f, .73f, -.098f), .85f, 13f, 23f);
        return new Anatomy(.83f, .30f, .18f, 1.41f, 1.54f,
            new Vector3(.25f, 1.34f, .045f), new Vector3(.40f, 1.15f, .015f),
            new Vector3(.46f, .84f, -.055f), 1.37f, 16f, 25f);
    }

    private Transform Bone(Joint joint, Transform parent, Vector3 modelPoint)
    {
        var bone = new GameObject(joint.ToString()).transform;
        bone.gameObject.layer = model.gameObject.layer;
        bone.SetParent(parent, false);
        bone.position = model.TransformPoint(modelPoint);
        bones[(int)joint] = bone;
        return bone;
    }

    private void BuildSkeleton()
    {
        var pelvis = Bone(Joint.Pelvis, model, new Vector3(0, anatomy.hip, 0));
        pelvisRest = pelvis.localPosition;
        var chest = Bone(Joint.Chest, pelvis, new Vector3(0, anatomy.hip + (anatomy.shoulder.y - anatomy.hip) * .58f, 0));
        var neck = Bone(Joint.Neck, chest, new Vector3(0, anatomy.neck, .015f));
        Bone(Joint.Head, neck, new Vector3(0, anatomy.head, -.075f));
        Bone(Joint.Tail, pelvis, new Vector3(0, anatomy.hip - .06f, .17f));
        if(memorialPose){Bone(Joint.CoatLeft,pelvis,new Vector3(-.10f,.78f,0));Bone(Joint.CoatRight,pelvis,new Vector3(.10f,.78f,0));}
        foreach (int side in new[] { -1, 1 })
        {
            bool left = side == -1;
            Vector3 Reflect(Vector3 point) => new Vector3(point.x * side, point.y, point.z);
            Vector3 shoulderPoint=Reflect(anatomy.shoulder),elbowPoint=Reflect(anatomy.elbow),wristPoint=Reflect(anatomy.wrist);
            if(memorialPose)
            {
                shoulderPoint=new Vector3(side*.235f,1.15f,.015f);
                elbowPoint=left?new Vector3(-.319f,.92f,-.045f):new Vector3(.355f,.965f,-.034f);
                wristPoint=left?new Vector3(-.350f,.756f,-.08f):new Vector3(.34f,1.035f,-.276f);
            }
            var arm = Bone(left ? Joint.LeftArm : Joint.RightArm, chest, shoulderPoint);
            var elbow = Bone(left ? Joint.LeftElbow : Joint.RightElbow, arm, elbowPoint);
            Bone(left ? Joint.LeftHand : Joint.RightHand, elbow, wristPoint);
            // Nermin carries her board on the left, Rıfat his ledger on the right.
            if (left == (role == "NPC_MEDIC")) Bone(Joint.Held, bones[(int)(left ? Joint.LeftHand : Joint.RightHand)], wristPoint);
            float hipX = anatomy.legWidth * .53f * side;
            float ankleX = (anatomy.legWidth * .66f + .012f) * side;
            var hip = Bone(left ? Joint.LeftHip : Joint.RightHip, pelvis, new Vector3(hipX, anatomy.hip, .015f));
            var knee = Bone(left ? Joint.LeftKnee : Joint.RightKnee, hip, new Vector3(ankleX, anatomy.hip * .51f, -.025f));
            Bone(left ? Joint.LeftFoot : Joint.RightFoot, knee, new Vector3(ankleX, anatomy.ankle, .015f));
        }
    }

    private void Skin(MeshRenderer source)
    {
        var filter = source.GetComponent<MeshFilter>();
        if (filter == null || filter.sharedMesh == null || !filter.sharedMesh.isReadable) return;
        Mesh mesh = Object.Instantiate(filter.sharedMesh);
        mesh.name = filter.sharedMesh.name + " / articulated";
        Vector3[] vertices = mesh.vertices;
        var weights = new BoneWeight[vertices.Length];
        Matrix4x4 toModel = model.worldToLocalMatrix * filter.transform.localToWorldMatrix;
        bool rigidShell = source.name.StartsWith("Ziya_Shell", System.StringComparison.Ordinal);
        for (int i = 0; i < vertices.Length; i++)
            weights[i] = rigidShell ? Weights(Joint.Chest, 1f, Joint.Pelvis, 0f) : memorialPose?MemorialWeight(source.name,toModel.MultiplyPoint3x4(vertices[i])):Weight(toModel.MultiplyPoint3x4(vertices[i]));
        if (role == "NPC_MEDIC" || role == "NPC_SUPERVISOR") HoldBoards(mesh, vertices, toModel, weights);
        var bindPoses = new Matrix4x4[bones.Length];
        for (int i = 0; i < bones.Length; i++) bindPoses[i] = bones[i].worldToLocalMatrix * filter.transform.localToWorldMatrix;
        mesh.bindposes = bindPoses;
        mesh.boneWeights = weights;
        meshes.Add(mesh);

        var child = new GameObject("Articulated skin");
        child.layer = source.gameObject.layer;
        child.transform.SetParent(source.transform, false);
        var skin = child.AddComponent<SkinnedMeshRenderer>();
        skin.sharedMesh = mesh;
        skin.sharedMaterials = source.sharedMaterials;
        skin.bones = bones;
        skin.rootBone = model;
        skin.quality = SkinQuality.Bone4;
        skin.shadowCastingMode = source.shadowCastingMode;
        skin.receiveShadows = source.receiveShadows;
        Bounds bounds = mesh.bounds;
        bounds.Expand(.65f);
        skin.localBounds = bounds;
        source.forceRenderingOff = true;
    }

    /// <summary>The carried board is a stack of thin separate slabs beside the hand. Each must stay flat, so it
    /// follows one bone instead of the smooth body weights.</summary>
    private void HoldBoards(Mesh mesh, Vector3[] vertices, Matrix4x4 toModel, BoneWeight[] weights)
    {
        var parent = new int[vertices.Length];
        var welded = new Dictionary<Vector3, int>();
        for (int i = 0; i < parent.Length; i++)
        {
            if (!welded.TryGetValue(vertices[i], out parent[i])) { welded.Add(vertices[i], i); parent[i] = i; }
        }
        int Root(int i) { while (parent[i] != i) { parent[i] = parent[parent[i]]; i = parent[i]; } return i; }
        int[] triangles = mesh.triangles;
        for (int i = 0; i < triangles.Length; i += 3)
        {
            int root = Root(triangles[i]);
            parent[Root(triangles[i + 1])] = root;
            parent[Root(triangles[i + 2])] = root;
        }
        var parts = new Dictionary<int, List<int>>();
        for (int i = 0; i < parent.Length; i++)
        {
            int root = Root(i);
            if (!parts.TryGetValue(root, out var members)) parts.Add(root, members = new List<int>());
            members.Add(i);
        }
        float side = role == "NPC_MEDIC" ? -1f : 1f;
        foreach (var members in parts.Values)
        {
            if (members.Count < 80 || members.Count > 120) continue;
            var bounds = new Bounds(toModel.MultiplyPoint3x4(vertices[members[0]]), Vector3.zero);
            foreach (int i in members) bounds.Encapsulate(toModel.MultiplyPoint3x4(vertices[i]));
            if (bounds.center.x * side < anatomy.wrist.x - .05f || Mathf.Abs(bounds.center.y - anatomy.wrist.y) > .28f) continue;
            foreach (int i in members) weights[i] = Weights(Joint.Held, 1f, Joint.Pelvis, 0f);
        }
    }

    private static float Smooth(float a, float b, float value) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a, b, value));

    // The playable prefab batches mesh parts by material. In the memorial, use their actual
    // model-space positions, so all facial details move with the same rigid head.
    private BoneWeight MemorialWeight(string part,Vector3 position)
    {
        float y=position.y,x=Mathf.Abs(position.x);
        if(part.Contains("MemorialCoat")||part.Contains("Garment"))return GarmentWeight(position);
        if(part=="SB_Beard"||part=="SB_Ink"||part=="SB_Nose"||part=="SB_Ear"||
           part=="SB_EyeWhite"||part=="SB_Iris"||part.StartsWith("SB_Horn")||
           part=="SB_Seam"&&position.y>1.20f)
            return Weights(Joint.Head,1f,Joint.Neck,0f);
        if(y>=1.335f || y>=1.19f && position.z<-.17f && x<.22f)
            return Weights(Joint.Head,1f,Joint.Neck,0f);
        if(y>=1.13f&&x<.15f)
        {
            float neck=Smooth(1.13f,1.27f,y),head=Smooth(1.24f,1.335f,y);
            return Weights(Joint.Chest,1-neck,Joint.Neck,neck*(1-head),Joint.Head,neck*head);
        }
        bool left=position.x<0;
        Joint arm=left?Joint.LeftArm:Joint.RightArm;
        Joint elbow=left?Joint.LeftElbow:Joint.RightElbow;
        Joint hand=left?Joint.LeftHand:Joint.RightHand;
        if(x>.235f&&y>=.595f&&y<=1.25f)
        {
            if(y<.85f)
            {
                float forearm=Smooth(.69f,.80f,y);
                return Weights(elbow,forearm,hand,1f-forearm);
            }
            float upper=Smooth(.90f,1.12f,y);
            return Weights(arm,upper,elbow,1f-upper);
        }
        return Weight(position);
    }
    private BoneWeight GarmentWeight(Vector3 position)
    {
        float y=position.y,x=Mathf.Abs(position.x);
        bool left=position.x<0;
        if(x>.205f&&y>.72f&&y<1.27f)
        {
            Joint upper=left?Joint.LeftArm:Joint.RightArm;
            Joint lower=left?Joint.LeftElbow:Joint.RightElbow;
            float arm=Smooth(.205f,.32f,x);
            float elbow=left?1-Smooth(.86f,1.02f,y):Mathf.Max(1-Smooth(.97f,1.115f,y),Smooth(.06f,.17f,-position.z));
            return Weights(Joint.Chest,1-arm,upper,arm*(1-elbow),lower,arm*elbow);
        }
        if(y<.82f)
        {
            float hem=1-Smooth(.28f,.82f,y);
            float right=Smooth(-.09f,.09f,position.x);
            return Weights(Joint.Pelvis,1-hem,Joint.CoatLeft,hem*(1-right),Joint.CoatRight,hem*right);
        }
        float chest=Smooth(.80f,1.10f,y);
        return Weights(Joint.Pelvis,1-chest,Joint.Chest,chest);
    }
    private BoneWeight Weight(Vector3 vertex)
    {
        float x = Mathf.Abs(vertex.x), y = vertex.y;
        // The visible carapace and its ink contour ride together on the torso.
        if (role == "NPC_TECHNICIAN" && vertex.z > .12f && y > .54f && y < 1.49f && x < .43f)
            return Weights(Joint.Chest, 1f, Joint.Pelvis, 0f);
        // Tails hang from the hips; leg weights would fling them about with every step.
        if ((role == "NPC_MEDIC" || role == "NPC_SUPERVISOR") && vertex.z > .125f && x < .15f && y > (role == "NPC_MEDIC" ? .55f : .70f) && y < anatomy.hip + .03f)
        {
            float tail = Smooth(.19f, .24f, vertex.z);
            return Weights(Joint.Pelvis, 1f - tail, Joint.Tail, tail);
        }
        bool left = vertex.x < 0f;
        Joint hip = left ? Joint.LeftHip : Joint.RightHip;
        Joint knee = left ? Joint.LeftKnee : Joint.RightKnee;
        Joint foot = left ? Joint.LeftFoot : Joint.RightFoot;
        if (y < anatomy.hip - .015f && (x < anatomy.wrist.x - .105f || y < anatomy.wrist.y - .16f))
        {
            float ankle = Smooth(anatomy.ankle - .045f, anatomy.ankle + .055f, y);
            float kneecap = anatomy.hip * .51f;
            if (y < kneecap - .08f) return Weights(foot, 1f - ankle, knee, ankle);
            float thigh = Smooth(kneecap - .08f, kneecap + .095f, y);
            float pelvis = Smooth(anatomy.hip - .22f, anatomy.hip - .015f, y);
            return Weights(knee, (1f - thigh) * (1f - pelvis), hip, thigh * (1f - pelvis), Joint.Pelvis, pelvis);
        }

        // A single continuous spatial weight field keeps pigment seams and outlines in register.
        float armX = y > anatomy.elbow.y
            ? Mathf.Lerp(anatomy.elbow.x, anatomy.shoulder.x, Mathf.InverseLerp(anatomy.elbow.y, anatomy.shoulder.y, y))
            : Mathf.Lerp(anatomy.wrist.x, anatomy.elbow.x, Mathf.InverseLerp(anatomy.wrist.y, anatomy.elbow.y, y));
        float armWeight = Smooth(armX - .085f, armX + .025f, x) *
            (1f - Smooth(anatomy.shoulder.y + .04f, anatomy.shoulder.y + .15f, y)) *
            (1f - Smooth(.11f, .27f, vertex.z));
        if (role != "PLAYER" && y < anatomy.shoulder.y - .10f)
        {
            // Below the armpit the sleeve hangs right beside the coat. Measure from the arm itself, so its
            // inner side bends with it instead of stretching back to the waist.
            var side = new Vector3(x, y, vertex.z);
            float fromArm = y > anatomy.elbow.y ? FromSegment(side, anatomy.elbow, anatomy.shoulder)
                : FromSegment(side, anatomy.wrist + (anatomy.wrist - anatomy.elbow) * .6f, anatomy.elbow);
            float radius = role == "NPC_MEDIC" ? .072f : .092f;
            float own = 1f - Smooth(radius, radius + .022f, fromArm);
            armWeight = Mathf.Lerp(armWeight, own, Smooth(anatomy.shoulder.y - .10f, anatomy.shoulder.y - .20f, y));
        }
        // Hands extend slightly below the pelvis on these models; the trouser branch above
        // only covers the central legs. Outer vertices are evaluated by the arms below.
        if (armWeight > .001f && y >= anatomy.wrist.y - .16f)
        {
            Joint arm = left ? Joint.LeftArm : Joint.RightArm;
            Joint elbow = left ? Joint.LeftElbow : Joint.RightElbow;
            Joint hand = left ? Joint.LeftHand : Joint.RightHand;
            float elbowBlend = Smooth(anatomy.elbow.y - .10f, anatomy.elbow.y + .10f, y);
            if (y > anatomy.wrist.y + .08f)
                return Weights(Joint.Chest, 1f - armWeight, arm, armWeight * elbowBlend, elbow, armWeight * (1f - elbowBlend));
            float wristBlend = Smooth(anatomy.wrist.y - .065f, anatomy.wrist.y + .075f, y);
            return Weights(Joint.Chest, 1f - armWeight, elbow, armWeight * wristBlend, hand, armWeight * (1f - wristBlend));
        }
        float neck = Smooth(anatomy.neck - .035f, anatomy.neck + .10f, y);
        if (neck > .001f)
        {
            float head = Smooth(anatomy.head - .075f, anatomy.head + .09f, y);
            return Weights(Joint.Chest, 1f - neck, Joint.Neck, neck * (1f - head), Joint.Head, neck * head);
        }
        float chest = Smooth(anatomy.hip + .03f, anatomy.hip + .26f, y);
        return Weights(Joint.Pelvis, 1f - chest, Joint.Chest, chest);
    }

    private static float FromSegment(Vector3 point, Vector3 a, Vector3 b)
    {
        Vector3 along = b - a;
        return Vector3.Distance(point, a + along * Mathf.Clamp01(Vector3.Dot(point - a, along) / along.sqrMagnitude));
    }

    private static BoneWeight Weights(Joint a, float wa, Joint b, float wb, Joint c = Joint.Pelvis, float wc = 0f)
    {
        if (wa < wb) { (a, b) = (b, a); (wa, wb) = (wb, wa); }
        if (wb < wc) { (b, c) = (c, b); (wb, wc) = (wc, wb); }
        if (wa < wb) { (a, b) = (b, a); (wa, wb) = (wb, wa); }
        return new BoneWeight { boneIndex0 = (int)a, weight0 = wa,
            boneIndex1 = (int)b, weight1 = wb, boneIndex2 = (int)c, weight2 = wc };
    }

    private void BuildWorkProps(MeshRenderer[] sources)
    {
        Material Pigment(string suffix)
        {
            foreach (var renderer in sources)
                foreach (var material in renderer.sharedMaterials)
                    if (material != null && material.name.EndsWith("_" + suffix, System.StringComparison.Ordinal)) return material;
            return sources.Length > 0 ? sources[0].sharedMaterial : null;
        }
        if (sources.Length == 0) return;
        Transform left = bones[(int)Joint.LeftHand];
        Transform right = bones[(int)Joint.RightHand];
        if (role == "NPC_MEDIC")
        {
            workProp = Prop("Patient record clipboard", left, new Vector3(.10f, .025f, -.135f));
            Part(workProp.transform, "Board", PrimitiveType.Cube, Vector3.zero, new Vector3(.27f, .018f, .36f), Pigment("Leather"));
            Part(workProp.transform, "Patient record", PrimitiveType.Cube, new Vector3(0, .013f, -.012f), new Vector3(.235f, .007f, .30f), Pigment("Ivory"));
            Part(workProp.transform, "Clip", PrimitiveType.Cube, new Vector3(0, .025f, .14f), new Vector3(.10f, .023f, .035f), Pigment("Steel"));
            secondaryProp = Prop("Record pencil", right, new Vector3(0, -.045f, -.06f));
            Part(secondaryProp.transform, "Pencil", PrimitiveType.Cylinder, Vector3.zero, new Vector3(.012f, .075f, .012f), Pigment("Leather"), Quaternion.Euler(82f, 0, 0));
        }
        else if (role == "NPC_TECHNICIAN")
        {
            workProp = Prop("Inspection spanner", right, new Vector3(0, -.065f, -.06f));
            Part(workProp.transform, "Handle", PrimitiveType.Cube, new Vector3(0, 0, -.09f), new Vector3(.032f, .025f, .20f), Pigment("Steel"));
            Part(workProp.transform, "Jaw base", PrimitiveType.Cube, new Vector3(0, 0, -.20f), new Vector3(.092f, .027f, .043f), Pigment("Steel"));
            Part(workProp.transform, "Jaw left", PrimitiveType.Cube, new Vector3(-.034f, 0, -.237f), new Vector3(.025f, .027f, .062f), Pigment("Steel"));
            Part(workProp.transform, "Jaw right", PrimitiveType.Cube, new Vector3(.034f, 0, -.237f), new Vector3(.025f, .027f, .062f), Pigment("Steel"));
        }
        else
        {
            workProp = Prop("Tea glass", right, new Vector3(0, -.035f, -.09f));
            Part(workProp.transform, "Glass", PrimitiveType.Cylinder, Vector3.zero, new Vector3(.115f, .075f, .115f), Pigment("Ivory"));
            Part(workProp.transform, "Tea", PrimitiveType.Cylinder, new Vector3(0, .074f, 0), new Vector3(.095f, .004f, .095f), Pigment("Leather"));
        }
        if (workProp != null) workProp.SetActive(false);
        if (secondaryProp != null) secondaryProp.SetActive(false);
    }

    private static GameObject Prop(string name, Transform parent, Vector3 position)
    {
        var prop = new GameObject(name);
        prop.layer = parent.gameObject.layer;
        prop.transform.SetParent(parent, false);
        prop.transform.localPosition = position;
        return prop;
    }

    private static void Part(Transform parent, string name, PrimitiveType type, Vector3 position, Vector3 scale,
        Material material, Quaternion? rotation = null)
    {
        var part = GameObject.CreatePrimitive(type);
        part.name = name;
        part.layer = parent.gameObject.layer;
        part.transform.SetParent(parent, false);
        part.transform.localPosition = position;
        part.transform.localScale = scale;
        part.transform.localRotation = rotation ?? Quaternion.identity;
        part.GetComponent<Renderer>().sharedMaterial = material;
        var collider = part.GetComponent<Collider>();
        if (collider != null) { collider.enabled = false; Object.Destroy(collider); }
    }

    public void Pose(Vector3 worldPosition, Activity activity, bool talking, float seated, float crouched, float dt, float turnRemaining = 0f)
    {
        if (model == null || dt <= 0f) return;
        Vector3 displacement = worldPosition - previousPosition;
        displacement.y = 0f;
        float distance = positionKnown && displacement.magnitude < 1.3f ? displacement.magnitude : 0f;
        float yaw = model.eulerAngles.y;
        float yawStep = positionKnown ? Mathf.DeltaAngle(previousYaw,yaw) : 0f;
        if (!positionKnown) leftFootYaw = rightFootYaw = yaw;
        previousYaw = yaw;
        previousPosition = worldPosition;
        positionKnown = true;
        float speed = distance / dt;
        float standing = 1f - Mathf.Max(seated, crouched);
        turnBlend = Mathf.MoveTowards(turnBlend, Mathf.Clamp01((Mathf.Abs(yawStep)/dt-20f)/120f)*(1f-Mathf.Clamp01(speed/.9f))*standing,dt*4f);
        float walking = Mathf.Clamp01(speed / 1.15f)*standing;
        bool plantsFeet = role != "PLAYER";
        gait = Mathf.MoveTowards(gait, plantsFeet ? walking : Mathf.Max(walking,turnBlend*.28f), dt * 4f);
        if (plantsFeet) StepFeet(yaw, yawStep / dt, speed < .25f && standing > .9f, dt);
        // The gaze leads, the shoulders follow, and the hips and feet arrive last.
        lookLead = Mathf.SmoothDamp(lookLead, Mathf.Clamp(turnRemaining, -75f, 75f) * standing, ref lookLeadVelocity, .13f, Mathf.Infinity, dt);
        if (activity != Activity.None) activeActivity = activity;
        workBlend = Mathf.MoveTowards(workBlend, activity != Activity.None ? 1f : 0f, dt * 2.6f);
        talkBlend = Mathf.MoveTowards(talkBlend, talking && standing > .9f ? 1f : 0f, dt * 2.5f);
        // Stepping back to a chair runs the same stride in reverse.
        float travel = plantsFeet && Vector3.Dot(displacement, -model.forward) < 0f ? -distance : distance;
        phase = Mathf.Repeat(phase + travel / anatomy.stride * Mathf.PI * 2f + (plantsFeet ? 0f : Mathf.Abs(yawStep)*.045f*turnBlend), Mathf.PI * 2f);
        float t = Time.time + (role == "NPC_MEDIC" ? 1.7f : role == "NPC_TECHNICIAN" ? 3.4f : 0f);
        float idle = 1f - gait;
        float work = workBlend * idle;
        float talk = talkBlend * idle;
        float step = Mathf.Sin(phase);
        float nod = Mathf.Sin(t * 1.4f);

        float upper = anatomy.hip * .49f;
        float lower = anatomy.hip * .51f - anatomy.ankle;
        SeatAngles(out float lowerHip, out float sitHip);
        float crouchDrop = (upper + lower) * (1f - Mathf.Cos(48f * Mathf.Deg2Rad));
        float pelvisDrop = upper * (1f - Mathf.Cos(lowerHip * seated * Mathf.Deg2Rad)) + crouchDrop * crouched;
        bones[(int)Joint.Pelvis].localPosition = pelvisRest + Vector3.up *
            (Mathf.Abs(step) * .027f * gait + Mathf.Sin(t * 1.9f) * .005f * idle - pelvisDrop);
        Rotate(Joint.Pelvis, 1.5f * gait, step * 3f * gait + (plantsFeet ? 0f : Mathf.Clamp(yawStep*1.3f,-5,5)*turnBlend), step * 1.6f * gait);
        float planted = plantsFeet ? (1f - gait) * standing : 0f;
        float lift = Mathf.Sin(Mathf.Clamp01(footStepTime / FootStepTime) * Mathf.PI) * planted;
        PoseLeg(Joint.LeftHip, Joint.LeftKnee, Joint.LeftFoot, phase, sitHip, seated, crouched,
            Mathf.DeltaAngle(yaw, leftFootYaw) * planted, steppingFoot < 0 ? lift : 0f);
        PoseLeg(Joint.RightHip, Joint.RightKnee, Joint.RightFoot, phase + Mathf.PI, sitHip, seated, crouched,
            Mathf.DeltaAngle(yaw, rightFootYaw) * planted, steppingFoot > 0 ? lift : 0f);

        float gesture = Mathf.SmoothStep(0f, 1f, Mathf.Max(0f, Mathf.Sin(t * 1.15f)));
        float leftArm = 0, rightArm = 0, leftElbow = 0, rightElbow = 0, leftRoll = 0, rightRoll = 0;
        float chestLean = 0, headDown = 0;
        switch (activeActivity)
        {
            case Activity.GuardLedger:
                headDown = 8f + 4f * gesture; rightElbow = 12f; rightArm = 6f; chestLean = 3f; break;
            case Activity.Records:
                headDown = 18f; chestLean = 7f; leftArm = 23f; rightArm = 29f + 5f * gesture;
                leftElbow = 57f; rightElbow = 52f + 7f * gesture; leftRoll = 22f; rightRoll = -24f; break;
            case Activity.PatientCheck:
                headDown = 13f; chestLean = 10f; rightArm = 24f + 8f * gesture; rightElbow = 25f; rightRoll = -10f; break;
            case Activity.BoilerCheck:
                headDown = 8f; chestLean = 9f; rightArm = 27f + 7f * gesture; rightElbow = 33f; break;
            case Activity.PanelCheck:
                headDown = 10f; chestLean = 12f; rightArm = 34f + 8f * gesture; rightElbow = 30f + 8f * gesture; leftArm = 9f; break;
            case Activity.TeaBreak:
                headDown = 3f * gesture; rightArm = 10f + 30f * gesture; rightElbow = 28f + 45f * gesture; rightRoll = -11f; break;
            case Activity.Reach:
                headDown=10f;chestLean=11f;rightArm=55f;rightElbow=20f;rightRoll=-10f;break;
            case Activity.ToolUse:
                headDown=12f;chestLean=8f;rightArm=40f+6f*gesture;rightElbow=33f+12f*gesture;leftArm=18f;leftElbow=22f;break;
            case Activity.ReadNote:
                headDown=18f;leftArm=22f;leftElbow=52f;rightArm=22f;rightElbow=40f;leftRoll=18f;rightRoll=-18f;break;
        }

        // Lean over the feet on the way down and up, then settle back.
        chestLean *= work;
        chestLean += Mathf.Sin(seated * Mathf.PI) * 20f;
        Rotate(Joint.Tail, -118f * Smooth(0f, .55f, seated), 0f, 0f);
        Rotate(Joint.Chest, -2f * gait - chestLean - 10f * crouched, -step * 4f * gait + lookLead * .2f, -step * 1.3f * gait);
        Rotate(Joint.Neck, 1.5f * nod * idle - headDown * .35f * work, 2f * Mathf.Sin(t * .7f) * idle + lookLead * .2f, 0f);
        Rotate(Joint.Head, nod * (2f + talk * 4f) * idle - headDown * .65f * work,
            3f * Mathf.Sin(t * 1.1f) * talk + lookLead * .3f, 1.5f * nod * idle);
        Rotate(Joint.LeftArm, -step * anatomy.armSwing * gait + work * leftArm + talk * gesture * 12f, 0f, work * leftRoll);
        Rotate(Joint.RightArm, step * anatomy.armSwing * gait + work * rightArm, 0f, work * rightRoll);
        Rotate(Joint.LeftElbow, (6f + 7f * Mathf.Max(0f, -step)) * gait + work * leftElbow + talk * gesture * 20f, 0f, 0f);
        Rotate(Joint.RightElbow, (6f + 7f * Mathf.Max(0f, step)) * gait + work * rightElbow, 0f, 0f);
        Rotate(Joint.LeftHand, -4f * work * gesture, 0f, 0f);
        Rotate(Joint.RightHand, 3f * work * gesture, activeActivity == Activity.Records ? work * Mathf.Sin(t * 6f) * 5f : 0f, 0f);

        bool propVisible = workBlend > .45f && (activeActivity == Activity.Records && seated > .65f ||
            activeActivity == Activity.TeaBreak && seated > .65f ||
            activeActivity == Activity.BoilerCheck || activeActivity == Activity.PanelCheck);
        // The carried board is put away while the same hand works with something else.
        bones[(int)Joint.Held].localScale = propVisible ? Vector3.one * .0001f : Vector3.one;
        if (workProp != null)
        {
            if (workProp.activeSelf != propVisible) workProp.SetActive(propVisible);
            if (propVisible && activeActivity == Activity.Records)
                workProp.transform.rotation = model.rotation * Quaternion.Euler(-12f, 0, 0);
            else if (propVisible && activeActivity == Activity.TeaBreak)
                workProp.transform.rotation = model.rotation;
        }
        if (secondaryProp != null && secondaryProp.activeSelf != propVisible) secondaryProp.SetActive(propVisible);
    }

    /// <summary>Hip angles that rest the thighs on a 0.75 m seat. Short legs bend further and hang.</summary>
    private void SeatAngles(out float lowerHip, out float legHip)
    {
        float upper = anatomy.hip * .49f, lower = anatomy.hip * .51f - anatomy.ankle;
        float pelvis = Mathf.Min(anatomy.hip, .92f / Mathf.Max(.1f, model.lossyScale.y));
        float drop = Mathf.Clamp(pelvis - anatomy.ankle - lower, 0f, upper);
        lowerHip = Mathf.Acos(Mathf.Clamp01(drop / upper)) * Mathf.Rad2Deg;
        legHip = Mathf.Max(lowerHip, 52f);
    }

    /// <summary>How far the feet stand in front of the hips while sitting down, in world units.</summary>
    public float SeatReach(float seated)
    {
        if (model == null) return 0f;
        SeatAngles(out _, out float legHip);
        return anatomy.hip * .49f * Mathf.Sin(legHip * seated * Mathf.Deg2Rad) * model.lossyScale.y;
    }

    private void StepFeet(float bodyYaw, float yawRate, bool standingStill, float dt)
    {
        if (!standingStill)
        {
            steppingFoot = 0; footStepTime = 0f; settleTime = 0f;
            leftFootYaw = Mathf.MoveTowardsAngle(leftFootYaw, bodyYaw, 300f * dt);
            rightFootYaw = Mathf.MoveTowardsAngle(rightFootYaw, bodyYaw, 300f * dt);
            return;
        }
        if (steppingFoot == 0)
        {
            float left = Mathf.Abs(Mathf.DeltaAngle(bodyYaw, leftFootYaw));
            float right = Mathf.Abs(Mathf.DeltaAngle(bodyYaw, rightFootYaw));
            float twist = Mathf.Max(left, right);
            // Once the body has stopped, bring a slightly twisted foot back underneath it.
            settleTime = Mathf.Abs(yawRate) < 8f && twist > 5f ? settleTime + dt : 0f;
            if (twist > FootTwistLimit || settleTime > .12f)
            {
                steppingFoot = left >= right ? -1 : 1;
                footStepFrom = steppingFoot < 0 ? leftFootYaw : rightFootYaw;
                footStepTime = 0f; settleTime = 0f;
            }
        }
        if (steppingFoot != 0)
        {
            footStepTime += dt;
            float progress = Mathf.Clamp01(footStepTime / FootStepTime);
            // Land slightly ahead of the turn so the foot does not need to move again at once.
            float landing = bodyYaw + Mathf.Clamp(yawRate * .14f, -20f, 20f);
            float heading = Mathf.LerpAngle(footStepFrom, landing, Mathf.SmoothStep(0f, 1f, progress));
            if (steppingFoot < 0) leftFootYaw = heading; else rightFootYaw = heading;
            if (progress >= 1f) { steppingFoot = 0; footStepTime = 0f; }
        }
        leftFootYaw = bodyYaw + Mathf.Clamp(Mathf.DeltaAngle(bodyYaw, leftFootYaw), -48f, 48f);
        rightFootYaw = bodyYaw + Mathf.Clamp(Mathf.DeltaAngle(bodyYaw, rightFootYaw), -48f, 48f);
    }

    private void PoseLeg(Joint hip, Joint knee, Joint foot, float cycle, float sitHip, float seated, float crouched,
        float twist, float lift)
    {
        float swing = Mathf.Sin(cycle);
        float bend = Mathf.Max(0f, Mathf.Sin(cycle + .7f));
        float hipAngle = swing * anatomy.legSwing * gait + sitHip * seated + 48f * crouched + 24f * lift;
        float kneeAngle = -bend * 38f * gait - sitHip * seated - 96f * crouched - 46f * lift;
        Rotate(hip, hipAngle, twist, 0f);
        Rotate(knee, kneeAngle, 0f, 0f);
        Rotate(foot, -hipAngle - kneeAngle + kneeAngle * .35f * gait, 0f, 0f);
    }
    // Two-bone reach keeps the hand aimed at a real object without extending the arm unnaturally.
    public void PoseMemorial(float t)
    {
        if(model==null)return;
        float breath=Mathf.Sin(t*1.8f);
        bones[(int)Joint.Pelvis].localPosition=pelvisRest+Vector3.up*(breath*.006f);
        Rotate(Joint.Pelvis,1f,0f,0f);
        Rotate(Joint.Chest,5f+breath,0f,-2f);
        Rotate(Joint.Neck,4f,0f,0f);
        Rotate(Joint.Head,7f+breath*.6f,0f,.6f);
        Rotate(Joint.LeftArm,1f+breath,0f,1f);
        Rotate(Joint.LeftElbow,3f,0f,0f);
        Rotate(Joint.RightArm,-2f+breath*.5f,0f,0f);
        Rotate(Joint.RightElbow,2f,0f,0f);
        Rotate(Joint.RightHand,0f,0f,0f);
        if(memorialPose){Rotate(Joint.CoatLeft,3f+Mathf.Sin(t*2.1f)*3f,0,-2f+Mathf.Sin(t*1.7f)*2f);Rotate(Joint.CoatRight,3f+Mathf.Sin(t*2.1f+.8f)*3f,0,2f+Mathf.Sin(t*1.7f+.8f)*2f);}
    }
    public void HoldUmbrella(Vector3 target)
    {
        Transform shoulder=bones[(int)Joint.RightArm],elbow=bones[(int)Joint.RightElbow],hand=bones[(int)Joint.RightHand];
        if(shoulder==null||elbow==null||hand==null)return;
        Vector3 start=shoulder.position,delta=target-start;
        if(delta.sqrMagnitude<.001f)return;
        float upper=Vector3.Distance(start,elbow.position),lower=Vector3.Distance(elbow.position,hand.position);
        float distance=Mathf.Clamp(delta.magnitude,Mathf.Abs(upper-lower)+.01f,upper+lower-.01f);
        Vector3 direction=delta.normalized;
        Vector3 bend=Vector3.ProjectOnPlane(model.right*.50f+Vector3.down,direction).normalized;
        float along=(upper*upper+distance*distance-lower*lower)/(2*distance);
        Vector3 elbowGoal=start+direction*along+bend*Mathf.Sqrt(Mathf.Max(0,upper*upper-along*along));
        shoulder.rotation=Quaternion.FromToRotation(elbow.position-start,elbowGoal-start)*shoulder.rotation;
        Vector3 handGoal=start+direction*distance;
        elbow.rotation=Quaternion.FromToRotation(hand.position-elbow.position,handGoal-elbow.position)*elbow.rotation;
        hand.rotation=Quaternion.Slerp(hand.rotation,Quaternion.FromToRotation(hand.up,Vector3.up)*hand.rotation,.72f);
    }
    public void ReachTowards(Vector3 worldTarget, float weight)
    {
        Transform shoulder=bones[(int)Joint.RightArm],elbow=bones[(int)Joint.RightElbow],hand=bones[(int)Joint.RightHand];
        if(shoulder==null||elbow==null||hand==null||weight<=0f)return;
        Vector3 start=shoulder.position,toTarget=worldTarget-start;
        if(toTarget.sqrMagnitude<.0001f)return;
        float upper=Vector3.Distance(start,elbow.position),lower=Vector3.Distance(elbow.position,hand.position);
        float distance=Mathf.Clamp(toTarget.magnitude,Mathf.Abs(upper-lower)+.005f,upper+lower-.005f);
        Vector3 direction=toTarget.normalized;
        Vector3 bend=Vector3.ProjectOnPlane(-model.right+Vector3.down*.45f,direction).normalized;
        if(bend.sqrMagnitude<.001f)bend=Vector3.ProjectOnPlane(model.up,direction).normalized;
        float along=(upper*upper+distance*distance-lower*lower)/(2*distance);
        Vector3 desiredElbow=start+direction*along+bend*Mathf.Sqrt(Mathf.Max(0,upper*upper-along*along));
        Quaternion shoulderTarget=Quaternion.FromToRotation(elbow.position-start,desiredElbow-start)*shoulder.rotation;
        shoulder.rotation=Quaternion.Slerp(shoulder.rotation,shoulderTarget,weight);
        Vector3 end=start+direction*distance;
        Quaternion elbowTarget=Quaternion.FromToRotation(hand.position-elbow.position,end-elbow.position)*elbow.rotation;
        elbow.rotation=Quaternion.Slerp(elbow.rotation,elbowTarget,weight);
    }
    private void Rotate(Joint joint, float x, float y, float z) => bones[(int)joint].localRotation = Quaternion.Euler(x, y, z);

    public void Dispose()
    {
        foreach (Mesh mesh in meshes) if (mesh != null) Object.Destroy(mesh);
    }
}
