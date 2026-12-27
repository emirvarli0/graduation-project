using System;
using System.Collections.Generic;
using Object = UnityEngine.Object;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>Rainy title diorama with the actual detective, fitted coat and original painted PBR artwork.</summary>
public sealed class FactoryMemorialStage : MonoBehaviour
{
    const int StageLayer=31;
    private Transform stage,goat,umbrella,shot,grippingGlove;
    private VolumeProfile memorialProfile;
    private Vector3 cameraOrigin;
    private float goatForwardSign=-1f;
    private InvestigationNpcRig rig;


    private readonly List<LineRenderer> rain=new List<LineRenderer>();
    private readonly List<Vector3> drops=new List<Vector3>();
    private FactoryRainSplashes splashes;
    private Renderer[] canopy;
    private float extraHits;
    private readonly List<Material> owned=new List<Material>();
    private readonly List<Mesh> ownedMeshes=new List<Mesh>();
    private readonly Dictionary<Material,Material> illuminated=new Dictionary<Material,Material>();
    private SkinnedMeshRenderer gripSkin;
    private int[] gripIndices;
    private Mesh gripBake;
    private readonly List<Vector3> bakedPositions=new List<Vector3>();
    public RenderTexture Texture {get;private set;}

    public void Initialize(FactoryInvestigationLevel level)
    {
        var original=level.player.GetComponentInChildren<GoatWorkerVisualMotion>(true);
        if(original==null||Resources.Load<GameObject>("ChapterOnePolish/Prefabs/MemorialGrave")==null)return;
        stage=new GameObject("TITLE / Orhan memorial").transform;stage.SetParent(transform,false);stage.localPosition=new Vector3(600,0,0);
        Model("MemorialGround",Vector3.zero,Vector3.one,0);
        BuildFlatGroundAndTrail();
        Vector3 gravePosition=new Vector3(2.45f,0,1.25f);
        Model("MemorialEarth",gravePosition+new Vector3(0,0,-.78f),Vector3.one,0);
        Model("MemorialGrave",gravePosition+new Vector3(0,0,.54f),Vector3.one,0);
        Model("MemorialFlowers",gravePosition+new Vector3(-.34f,.11f,-.50f),Vector3.one*1.12f,18);
        var helmet=Model("MemorialHardHat",gravePosition+new Vector3(.28f,.14f,-.88f),Vector3.one*.95f,198);
        if(helmet!=null)
        {
            helmet.localRotation=Quaternion.Euler(2,198,-4);
            var shells=helmet.GetComponentsInChildren<Renderer>();
            float bottom=float.PositiveInfinity;
            foreach(var shell in shells)bottom=Mathf.Min(bottom,shell.bounds.min.y);
            // Seat the brim into the earth mound at its actual contact elevation.
            if(!float.IsInfinity(bottom))helmet.position+=Vector3.up*(stage.TransformPoint(new Vector3(0,.093f,0)).y-bottom);
        }
        var rng=new System.Random(741);
        for(int i=0;i<16;i++)
        {
            float x=-8+i*1.25f,z=6.1f+(i%3)*2.4f; if(x>-.9f&&x<3.6f)z+=3f;
            Model("MemorialTree",new Vector3(x,0,z),Vector3.one*(.85f+(float)rng.NextDouble()*.45f),i*37);
        }
        Model("MemorialTree",new Vector3(6.25f,0,2.7f),Vector3.one*1.24f,38);
        Model("MemorialTree",new Vector3(-4.3f,0,2.1f),Vector3.one*1.08f,71);
        Model("MemorialTree",new Vector3(4.5f,0,6.9f),Vector3.one*1.08f,97);
        for(int i=0;i<53;i++)
        {
            float x=(float)rng.NextDouble()*16-7,z=(float)rng.NextDouble()*11-3;
            if((new Vector2(x,z)-new Vector2(1.55f,.65f)).sqrMagnitude<3.5f)continue;
            Model(i%5==0?"MemorialFern":"MemorialGrass",new Vector3(x,0,z),Vector3.one*(.65f+(float)rng.NextDouble()*.75f),i*67);
        }
        for(int i=0;i<6;i++)
        {
            float x=(float)rng.NextDouble()*13-6,z=(float)rng.NextDouble()*9-3;
            if((new Vector2(x,z)-new Vector2(2,.6f)).sqrMagnitude<2)continue;
            Model("MemorialPuddle",new Vector3(x,.018f,z),Vector3.one*(.75f+(float)rng.NextDouble()),i*33);
        }

        goat=Instantiate(original.gameObject,stage).transform;goat.name="Detective / actual character";
        var motion=goat.GetComponent<GoatWorkerVisualMotion>();if(motion!=null)motion.enabled=false;
        goat.localPosition=new Vector3(.83f,0,.15f);goat.localScale=original.transform.lossyScale;
        float actualFront=-1;
        foreach(var r in goat.GetComponentsInChildren<MeshRenderer>(true))
            if(r.name.Contains("Eye ivory")){actualFront=Mathf.Sign(goat.InverseTransformPoint(r.bounds.center).z);break;}
        goatForwardSign=actualFront;
        foreach(var part in goat.GetComponentsInChildren<Transform>(true))
        {
            string name=part.name.ToLowerInvariant();
            if(name.Contains("pointed tail")||name.Contains("pouch")||name.Contains("spanner")||name.Contains("utility belt")||name.Contains("worker badge")||name.Contains("badge numeral")||name.Contains("waistcoat button")||name.Contains("buckle"))part.gameObject.SetActive(false);
        }
        Vector3 gaze=stage.TransformPoint(gravePosition)-goat.position;gaze.y=0;
        goat.rotation=Quaternion.LookRotation(gaze.normalized)*(actualFront<0?Quaternion.Euler(0,180,0):Quaternion.identity);

        var coat=Model("MemorialCoat",Vector3.zero,Vector3.one,0,goat);
        Material cloth=FindMaterial(coat,"MemorialCloth");
        Material trim=FindMaterial(coat,"MemorialTrim");
        foreach(var renderer in goat.GetComponentsInChildren<MeshRenderer>(true))
        {
            if(coat!=null&&renderer.transform.IsChildOf(coat))continue;
            if(coat!=null&&(renderer.name=="Contour"||renderer.name=="SB_Vest"||renderer.name=="SB_VestEdge"||renderer.name=="SB_Shirt"||renderer.name=="SB_Cuff")){renderer.gameObject.SetActive(false);continue;}
            var mats=renderer.sharedMaterials;
            for(int i=0;i<mats.Length;i++)
            {
                if(mats[i]==null)continue;string name=mats[i].name;
                if(cloth!=null&&(name.Contains("Vest")||name.Contains("Shirt")||name.Contains("Trouser")||
                   name.Contains("Cuff")||renderer.name.Contains("Forearm and hand")))mats[i]=cloth;
                if(trim!=null&&(name.Contains("Belt")||name.Contains("Brass")||name.Contains("Buckle")))mats[i]=trim;
                if(mats[i]!=null&&mats[i].shader!=null&&mats[i].shader.name=="Crew/Goat Worker Storybook")mats[i]=IlluminatedCharacterMaterial(mats[i]);
            }
            renderer.sharedMaterials=mats;renderer.receiveShadows=true;
            RemoveWorkerAccessories(renderer);
            if(renderer.name.Contains("Head neck and ears")||renderer.name.Contains("Goat head")||renderer.name=="SB_Fur")SmoothFaceNormals(renderer);
            if(renderer.name.Contains("badge")||renderer.name.Contains("Badge")||renderer.name.Contains("pouch")||renderer.name.ToLowerInvariant().Contains("tail"))renderer.gameObject.SetActive(false);
        }
        FitMouthToMuzzle();
        // The continuous coat and original character are skinned together.
        rig=new InvestigationNpcRig(goat,"PLAYER",false,true);
        BindHandGrip();
        if(rig.RightHand!=null)grippingGlove=Model("MemorialGrip",new Vector3(0,-.012f,-.045f),Vector3.one*.91f,0,rig.RightHand);
        if(rig.LeftHand!=null)Model("MemorialRestHand",new Vector3(0,-.018f,0),Vector3.one*.95f,0,rig.LeftHand);
        var hat=Model("MemorialHat",new Vector3(0,1.75f,.015f),Vector3.one,0,goat);
        if(hat!=null&&rig.HeadBone!=null)hat.SetParent(rig.HeadBone,true);
        umbrella=Model("MemorialUmbrella",new Vector3(.9f,.9f,.1f),Vector3.one*1.20f,0);
        shot=new GameObject("Memorial camera").transform;shot.SetParent(stage,false);
        cameraOrigin=new Vector3(6.2f,3.22f,-8.7f);shot.localPosition=cameraOrigin;
        shot.rotation=Quaternion.LookRotation(stage.TransformPoint(new Vector3(-.18f,1.16f,.65f))-shot.position);
        var camera=shot.gameObject.AddComponent<Camera>();camera.orthographic=true;camera.orthographicSize=3.1f;
        camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.12f,.17f,.19f);
        camera.cullingMask=1<<StageLayer;camera.nearClipPlane=.1f;camera.farClipPlane=48;camera.allowHDR=true;camera.allowMSAA=true;
        var data=camera.GetUniversalAdditionalCameraData();data.antialiasing=AntialiasingMode.SubpixelMorphologicalAntiAliasing;data.antialiasingQuality=AntialiasingQuality.High;data.renderPostProcessing=true;data.volumeLayerMask=1<<StageLayer;
        var volume=new GameObject("Memorial / cinematic grade").AddComponent<Volume>();volume.transform.SetParent(stage,false);volume.isGlobal=true;volume.priority=20;
        memorialProfile=ScriptableObject.CreateInstance<VolumeProfile>();volume.sharedProfile=memorialProfile;
        var grade=memorialProfile.Add<ColorAdjustments>(true);grade.postExposure.Override(.12f);grade.contrast.Override(10);grade.saturation.Override(-7);
        var vignette=memorialProfile.Add<Vignette>(true);vignette.intensity.Override(.20f);vignette.smoothness.Override(.52f);
        Texture=new RenderTexture(1920,1080,24,RenderTextureFormat.ARGB32){name="Memorial live title",antiAliasing=4};Texture.Create();camera.targetTexture=Texture;
        MakeLight("Overcast blue key",new Vector3(1.55f,5.5f,-.45f),new Vector3(1.8f,.75f,.7f),new Color(.76f,.87f,1f),16f,8.5f,63f,true);
        MakeLight("Warm cemetery rim",new Vector3(5.3f,3.5f,3.3f),new Vector3(1.8f,1.0f,.8f),new Color(1f,.80f,.63f),8f,8f,65f,false);
        MakeLight("Soft face fill",new Vector3(5.4f,2.7f,-4.3f),new Vector3(1.8f,1.2f,.6f),new Color(.74f,.84f,.91f),2.1f,9f,76f,false);
        // Materials in Resources keep these shader variants in player builds; Shader.Find alone does not.
        var rainMaterial=new Material(Resources.Load<Material>("RuntimeMaterials/TransparentUnlit"));owned.Add(rainMaterial);
        rainMaterial.SetColor("_BaseColor",new Color(.61f,.75f,.80f,.56f));
        rainMaterial.SetFloat("_Surface",1);rainMaterial.SetInt("_SrcBlend",(int)BlendMode.SrcAlpha);rainMaterial.SetInt("_DstBlend",(int)BlendMode.OneMinusSrcAlpha);rainMaterial.SetInt("_ZWrite",0);rainMaterial.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");rainMaterial.renderQueue=(int)RenderQueue.Transparent;
        for(int i=0;i<162;i++)
        {
            var line=new GameObject("Rain / streak").AddComponent<LineRenderer>();line.transform.SetParent(stage,false);
            line.useWorldSpace=false;line.positionCount=2;line.startWidth=.010f;line.endWidth=.003f;
            line.sharedMaterial=rainMaterial;line.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            rain.Add(line);drops.Add(new Vector3((float)rng.NextDouble()*17-8,(float)rng.NextDouble()*8,(float)rng.NextDouble()*15-6));
        }
        splashes=new FactoryRainSplashes(stage);
        if(umbrella!=null)canopy=umbrella.GetComponentsInChildren<Renderer>();
        foreach(var child in stage.GetComponentsInChildren<Transform>(true))child.gameObject.layer=StageLayer;
        SetVisible(true);
    }

    // Build the walkway with an explicit Unity ground-plane mesh. No importer rotation can lift it.
    private void BuildFlatGroundAndTrail()
    {
        var groundPrefab=Resources.Load<GameObject>("ChapterOnePolish/Prefabs/MemorialGround");
        var groundMaterial=FindMaterial(groundPrefab!=null?groundPrefab.transform:null,"MemorialGround");
        var backdrop=GameObject.CreatePrimitive(PrimitiveType.Plane);
        backdrop.name="Ground / continuous landscape backdrop";backdrop.transform.SetParent(stage,false);
        backdrop.transform.localPosition=new Vector3(0,-.17f,0);backdrop.transform.localScale=new Vector3(12,1,12);
        Destroy(backdrop.GetComponent<Collider>());
        if(groundMaterial!=null)
        {
            var mat=new Material(groundMaterial);owned.Add(mat);mat.mainTextureScale=new Vector2(30,30);
            backdrop.GetComponent<Renderer>().sharedMaterial=mat;
        }
        var source=Resources.Load<GameObject>("ChapterOnePolish/Prefabs/MemorialTrail");
        var soil=FindMaterial(source!=null?source.transform:null,"MemorialSoil");
        if(soil==null)return;
        var vertices=new List<Vector3>();var uv=new List<Vector2>();var indices=new List<int>();
        const int rows=36;
        for(int i=0;i<rows;i++)
        {
            float t=i/(float)(rows-1),z=Mathf.Lerp(-5.2f,.31f,t);
            float x=.24f+1.78f*t*t+.12f*Mathf.Sin(t*8);
            float width=.63f+.07f*Mathf.Sin(t*16);
            for(int j=0;j<4;j++)
            {
                float u=j/3f;Vector3 p=new Vector3(x+Mathf.Lerp(-width,width,u),.018f,z);
                vertices.Add(p);uv.Add(new Vector2(p.x*.6f,p.z*.6f));
            }
        }
        for(int i=0;i<rows-1;i++)for(int j=0;j<3;j++)
        {
            int k=i*4+j;indices.Add(k);indices.Add(k+4);indices.Add(k+1);
            indices.Add(k+1);indices.Add(k+4);indices.Add(k+5);
        }
        var mesh=new Mesh{name="Memorial / flat worn dirt trail"};mesh.SetVertices(vertices);mesh.SetUVs(0,uv);mesh.SetTriangles(indices,0);mesh.RecalculateNormals();mesh.RecalculateBounds();ownedMeshes.Add(mesh);
        var obj=new GameObject("Ground / integrated dirt path");obj.transform.SetParent(stage,false);
        obj.AddComponent<MeshFilter>().sharedMesh=mesh;obj.AddComponent<MeshRenderer>().sharedMaterial=soil;
    }

    // The title uses the real stage illumination. The in-game detective's material assets are untouched.
    private Material IlluminatedCharacterMaterial(Material source)
    {
        if(illuminated.TryGetValue(source,out var existing))return existing;
        Color color=source.GetColor("_BaseColor");
        if(source.name.Contains("Muzzle")||source.name.Contains("Beard"))
            color=Color.Lerp(color,new Color(.776f,.725f,.612f),.34f);
        if(source.name.Contains("Fur")||source.name.Contains("Muzzle")||source.name.Contains("Beard"))
            color=Color.Lerp(color,new Color(.62f,.57f,.47f),.10f);
        var material=new Material(Resources.Load<Material>("RuntimeMaterials/MattLit")){name=source.name+" / shaded memorial"};
        material.color=color;material.SetFloat("_Metallic",0);material.SetFloat("_Smoothness",.09f);
        material.SetFloat("_SpecularHighlights",0);material.SetFloat("_EnvironmentReflections",0);
        material.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");material.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
        material.SetFloat("_ReceiveShadows",1);material.DisableKeyword("_RECEIVE_SHADOWS_OFF");
        owned.Add(material);illuminated[source]=material;return material;
    }

    // The existing goat batches by material, so remove the tool-belt/tail triangles using their
    // measured positions only from the memorial clone. The playable model retains its equipment.
    private void RemoveWorkerAccessories(MeshRenderer renderer)
    {
        var filter=renderer.GetComponent<MeshFilter>();if(filter==null||filter.sharedMesh==null||!filter.sharedMesh.isReadable)return;
        string name=renderer.name.ToLowerInvariant();
        bool fur=name.Contains("fur"),kit=name.Contains("steel")||name.Contains("leather")||name.Contains("brass")||name.Contains("belt")||name.Contains("seam")||name.Contains("ink");
        if(!fur&&!kit)return;
        var source=filter.sharedMesh;var vertices=source.vertices;Matrix4x4 toGoat=goat.worldToLocalMatrix*filter.transform.localToWorldMatrix;
        var result=Object.Instantiate(source);bool removed=false;
        for(int sub=0;sub<source.subMeshCount;sub++)
        {
            var tris=source.GetTriangles(sub);var keep=new List<int>();
            for(int i=0;i<tris.Length;i+=3)
            {
                Vector3 center=toGoat.MultiplyPoint3x4((vertices[tris[i]]+vertices[tris[i+1]]+vertices[tris[i+2]])/3f);
                bool tail=fur&&center.y<1.25f&&Mathf.Abs(center.x)<.18f&&center.z*goatForwardSign<-.09f;
                bool rightPalm=fur&&center.y<1.26f&&Mathf.Abs(center.x)>.18f;
                bool equipment=kit&&center.y>.47f&&center.y<1.31f;
                if(tail||equipment||rightPalm){removed=true;continue;}
                keep.Add(tris[i]);keep.Add(tris[i+1]);keep.Add(tris[i+2]);
            }
            result.SetTriangles(keep,sub);
        }
        if(removed){result.name=source.name+" / memorial outfit clearance";filter.sharedMesh=result;ownedMeshes.Add(result);}
        else Destroy(result);
    }
    // Project the original mouth pigment onto the actual sculpted face, preserving the drawn shape.
    private void FitMouthToMuzzle()
    {
        var ink=goat.Find("SB_Ink")?.GetComponent<MeshFilter>();
        var fur=goat.Find("SB_Fur")?.GetComponent<MeshFilter>();
        if(ink==null||fur==null||ink.sharedMesh==null||fur.sharedMesh==null)return;
        var head=fur.sharedMesh.vertices;
        var indices=fur.sharedMesh.triangles;
        var mouth=Object.Instantiate(ink.sharedMesh);
        var vertices=mouth.vertices;
        for(int i=0;i<vertices.Length;i++)
        {
            Vector3 p=vertices[i];
            if(p.y<1.34f||p.y>1.40f||p.z>-.25f)continue;
            float front=float.PositiveInfinity;
            for(int j=0;j<indices.Length;j+=3)
            {
                Vector3 a=head[indices[j]],b=head[indices[j+1]],c=head[indices[j+2]];
                if(p.y<Mathf.Min(a.y,Mathf.Min(b.y,c.y))||p.y>Mathf.Max(a.y,Mathf.Max(b.y,c.y)))continue;
                float det=(b.y-c.y)*(a.x-c.x)+(c.x-b.x)*(a.y-c.y);
                if(Mathf.Abs(det)<.00000001f)continue;
                float u=((b.y-c.y)*(p.x-c.x)+(c.x-b.x)*(p.y-c.y))/det;
                float v=((c.y-a.y)*(p.x-c.x)+(a.x-c.x)*(p.y-c.y))/det;
                float w=1-u-v;
                if(u>=0&&v>=0&&w>=0)front=Mathf.Min(front,u*a.z+v*b.z+w*c.z);
            }
            if(!float.IsInfinity(front))vertices[i]=new Vector3(p.x,p.y,front-.0015f);
            else vertices[i]=new Vector3(p.x*.96f,p.y,p.z+.015f);
        }
        mouth.vertices=vertices;mouth.RecalculateBounds();
        ink.sharedMesh=mouth;ownedMeshes.Add(mouth);
    }

    // Smooth matching vertices of the sculpted head, preserving intentional sharp features.
    private void SmoothFaceNormals(MeshRenderer renderer)
    {
        var filter=renderer.GetComponent<MeshFilter>();
        if(filter==null||filter.sharedMesh==null||!filter.sharedMesh.isReadable)return;
        var mesh=Object.Instantiate(filter.sharedMesh);mesh.name=filter.sharedMesh.name+" / unified face normals";
        var positions=mesh.vertices;var normals=mesh.normals;
        if(normals.Length!=positions.Length){Destroy(mesh);return;}
        var neighbours=new Dictionary<Vector3Int,List<int>>();
        for(int i=0;i<positions.Length;i++)
        {
            Vector3 p=positions[i];var key=new Vector3Int(Mathf.RoundToInt(p.x*10000),Mathf.RoundToInt(p.y*10000),Mathf.RoundToInt(p.z*10000));
            if(!neighbours.TryGetValue(key,out var group)){group=new List<int>();neighbours[key]=group;}group.Add(i);
        }
        var softened=(Vector3[])normals.Clone();
        foreach(var group in neighbours.Values)foreach(int i in group)
        {
            Vector3 sum=Vector3.zero;
            foreach(int j in group)if(Vector3.Dot(normals[i],normals[j])>-.15f)sum+=normals[j];
            if(sum.sqrMagnitude>.0001f)softened[i]=sum.normalized;
        }
        mesh.normals=softened;filter.sharedMesh=mesh;ownedMeshes.Add(mesh);
    }

    // Find the palm in the skinned hand itself so the umbrella does not float at the wrist.
    private void BindHandGrip()
    {
        if(rig?.RightHand==null)return;
        int best=0;
        foreach(var skin in goat.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            if(skin.sharedMesh==null||!skin.sharedMesh.isReadable)continue;
            int hand=Array.IndexOf(skin.bones,rig.RightHand);if(hand<0)continue;
            var weights=skin.sharedMesh.boneWeights;var selected=new List<int>();
            for(int i=0;i<weights.Length;i++)
            {
                var w=weights[i];float influence=(w.boneIndex0==hand?w.weight0:0)+(w.boneIndex1==hand?w.weight1:0)+(w.boneIndex2==hand?w.weight2:0)+(w.boneIndex3==hand?w.weight3:0);
                if(influence>.65f)selected.Add(i);
            }
            if(selected.Count>best){best=selected.Count;gripSkin=skin;gripIndices=selected.ToArray();}
        }
        if(gripSkin!=null){gripBake=new Mesh{name="Memorial palm pose"};ownedMeshes.Add(gripBake);}
    }

    private Vector3 GripPosition()
    {
        if(gripSkin!=null&&gripBake!=null&&gripIndices!=null&&gripIndices.Length>0)
        {
            gripSkin.BakeMesh(gripBake);gripBake.GetVertices(bakedPositions);
            Vector3 center=Vector3.zero;int count=0;
            foreach(int i in gripIndices)if(i<bakedPositions.Count){center+=bakedPositions[i];count++;}
            if(count>0)return gripSkin.transform.TransformPoint(center/count);
        }
        return rig.RightHand.TransformPoint(new Vector3(0,-.17f,0));
    }
    Material Surface(string prefabName,string materialName,Color tint,Vector2 tiling)
    {
        var prefab=Resources.Load<GameObject>("ChapterOnePolish/Prefabs/"+prefabName);
        Material source=FindMaterial(prefab!=null?prefab.transform:null,materialName);
        var material=source!=null?new Material(source):new Material(Shader.Find("Universal Render Pipeline/Lit"));
        material.color=tint;material.mainTextureScale=tiling;material.SetFloat("_Smoothness",.26f);owned.Add(material);return material;
    }
    static Material FindMaterial(Transform root,string name)
    {
        if(root==null)return null;
        foreach(var renderer in root.GetComponentsInChildren<Renderer>(true))
            foreach(var mat in renderer.sharedMaterials)
                if(mat!=null&&mat.name==name)return mat;
        return null;
    }
    Transform Model(string name,Vector3 position,Vector3 scale,float yaw,Transform parent=null)
    {
        var prefab=Resources.Load<GameObject>("ChapterOnePolish/Prefabs/"+name);if(prefab==null)return null;
        var instance=Instantiate(prefab,parent!=null?parent:stage).transform;
        instance.localPosition=position;instance.localRotation=Quaternion.Euler(0,yaw,0);instance.localScale=scale;return instance;
    }
    void MakeLight(string name,Vector3 position,Vector3 target,Color color,float intensity,float range,float angle,bool shadows)
    {
        var light=new GameObject(name).AddComponent<Light>();light.transform.SetParent(stage,false);
        light.transform.localPosition=position;light.transform.rotation=Quaternion.LookRotation(stage.TransformPoint(target)-light.transform.position);
        light.type=LightType.Spot;light.spotAngle=angle;light.innerSpotAngle=angle*.66f;light.range=range;light.intensity=intensity;
        light.color=color;light.cullingMask=1<<StageLayer;light.shadows=shadows?LightShadows.Soft:LightShadows.None;light.shadowStrength=.58f;
    }
    public void SetVisible(bool visible){if(stage!=null&&stage.gameObject.activeSelf!=visible)stage.gameObject.SetActive(visible);}
    void LateUpdate()
    {
        if(stage==null||!stage.gameObject.activeSelf)return;
        float t=Time.unscaledTime,dt=Time.unscaledDeltaTime;
        rig?.PoseMemorial(t);
        // The fitted sleeve is authored in the umbrella-holding rest pose.
        if(shot!=null){shot.localPosition=cameraOrigin+new Vector3(Mathf.Sin(t*.19f)*.12f,Mathf.Sin(t*.25f)*.025f,0);shot.rotation=Quaternion.LookRotation(stage.TransformPoint(new Vector3(-.18f,1.16f,.65f))-shot.position);}
        if(umbrella!=null&&rig?.RightHand!=null)
        {
            Vector3 palm=grippingGlove!=null?grippingGlove.position:GripPosition();umbrella.position=palm-Vector3.up*.09f;umbrella.localRotation=Quaternion.Euler(3+Mathf.Sin(t*1.8f)*2,0,Mathf.Sin(t*2.35f)*3);
        }
        dt=Mathf.Min(dt,.05f); // A long hitch must not push every drop below the ground at once.
        MeasureCanopy(out Vector3 cover,out float coverRadius);
        for(int i=0;i<rain.Count;i++)
        {
            Vector3 p=drops[i]+new Vector3(-1.5f,-8.8f,0)*dt;
            float across=new Vector2(p.x-cover.x,p.z-cover.z).magnitude/Mathf.Max(.01f,coverRadius);
            // The umbrella catches its own rain, so the ground below it stays dry.
            float roof=cover.y-.42f*across*across;
            if(across<1f&&p.y<roof&&drops[i].y>=roof-.05f){splashes.Hit(new Vector3(p.x,roof,p.z),false);p.y=-.001f;}
            else if(p.y<0&&across>=1f)splashes.Hit(new Vector3(p.x,0,p.z),true);
            if(p.y<0){p.y+=8;p.x+=1.5f;}if(p.x<-8)p.x+=17;
            drops[i]=p;rain[i].SetPosition(0,p);rain[i].SetPosition(1,p+new Vector3(.09f,.48f,0));
        }
        // Finer drops are too small to see in the air but still mark the ground in front of the camera.
        extraHits+=dt*210f;
        Vector3 side=shot.right,ahead=Vector3.ProjectOnPlane(shot.forward,Vector3.up).normalized;
        for(;extraHits>=1f;extraHits--)
        {
            Vector3 point=new Vector3(-.18f,0,.65f)+side*UnityEngine.Random.Range(-5.6f,5.6f)+ahead*UnityEngine.Random.Range(-9f,7f);point.y=0;
            if(new Vector2(point.x-cover.x,point.z-cover.z).magnitude>coverRadius)splashes.Hit(point,true);
        }
        splashes.Tick(dt,stage.InverseTransformDirection(shot.right),stage.InverseTransformDirection(shot.up));
    }
    private void MeasureCanopy(out Vector3 top,out float radius)
    {
        top=Vector3.down*100f;radius=.01f;
        if(canopy==null||canopy.Length==0)return;
        Bounds bounds=canopy[0].bounds;
        foreach(var part in canopy)bounds.Encapsulate(part.bounds);
        Vector3 centre=stage.InverseTransformPoint(bounds.center);
        top=new Vector3(centre.x,centre.y+bounds.extents.y,centre.z);radius=Mathf.Max(bounds.extents.x,bounds.extents.z);
    }
    void OnDestroy()
    {
        splashes?.Dispose();
        rig?.Dispose();if(Texture!=null){Texture.Release();Destroy(Texture);}
        foreach(var mat in owned)if(mat!=null)Destroy(mat);
        foreach(var mesh in ownedMeshes)if(mesh!=null)Destroy(mesh);
        if(memorialProfile!=null)Destroy(memorialProfile);
        if(stage!=null)Destroy(stage.gameObject);
    }
}
