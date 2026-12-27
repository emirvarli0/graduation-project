using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Physical storybook props for pickups and machine rewards, synchronized with real evidence state.</summary>
public sealed class FactoryWorldItems : MonoBehaviour
{
    public static FactoryWorldItems Instance { get; private set; }
    private struct VisibleItem { public GameObject root; public Func<bool> visible; }
    private readonly List<VisibleItem> displays=new List<VisibleItem>();
    private readonly List<Mesh> generatedMeshes=new List<Mesh>();
    private Material steel,dark,brass,paper,wood,red,teal;
    private FactoryInvestigationLevel level;

    public void Initialize(FactoryInvestigationLevel owner)
    {
        Instance=this;level=owner;
        var renderers=level.GetComponentsInChildren<Renderer>(true);
        steel=MaterialFor(renderers,"BareSteel","Steel jamb"); dark=MaterialFor(renderers,"DarkSteel","Control console base");
        brass=MaterialFor(renderers,"SafetyOchre","Crane hook block");paper=MaterialFor(renderers,"Paper","Paper stack");
        wood=MaterialFor(renderers,"Timber","Timber worktop");red=MaterialFor(renderers,"Red","Valve wheel");teal=MaterialFor(renderers,"EnamelGreen","Cabinet door");
        Transform bench=Find(level.transform,"02 / Mekanik montaj tezgâhı");
        Transform orders=Find(level.transform,"01 / WO-17 iş emri masası");
        foreach(var pickup in level.GetComponentsInChildren<InvestigationPickup>(true))
        {
            InvestigationSpot spot=pickup.GetComponent<InvestigationSpot>();if(spot==null)continue;
            float spacing=.56f;int count=pickup.items!=null?pickup.items.Length:0;
            for(int i=0;i<count;i++)
            {
                Vector3 position=spot.transform.position+new Vector3((i-(count-1)*.5f)*spacing,.23f,0);
                Transform tabletop = NearBench(bench,spot.transform.position)?bench:NearBench(orders,spot.transform.position)?orders:null;
                if(tabletop!=null)position=tabletop.TransformPoint(new Vector3((i-(count-1)*.5f)*spacing,1.49f,-.39f));
                else position=OnSurface(position);
                Display(spot.transform,pickup.items[i],position,()=>!pickup.Taken,i*19f-19f);
            }
            if(spot.evidenceId=="orhan-note")Display(spot.transform,"Orhan'ın notu",OnSurface(spot.transform.position+new Vector3(0,.24f,.34f)),()=>!pickup.Taken,-12f);
        }
        foreach(var spot in level.GetComponentsInChildren<InvestigationSpot>(true))
        {
            if(spot.GetComponent<InvestigationGearPuzzle>()!=null)Display(spot.transform,"Vardiya çıktısı",OnSurface(spot.transform.position+new Vector3(.25f,.25f,0)),()=>!level.HasEvidence("shift-printout"),15f);
            if(spot.GetComponent<InvestigationWirePuzzle>()!=null)Display(spot.transform,"Sayaç logu",spot.transform.position+new Vector3(.32f,.17f,0),()=>!level.HasEvidence("machine-log"),-8f);
            if(spot.GetComponent<InvestigationSamovarPuzzle>()!=null)Display(spot.transform,"Sıcak termos çay",OnSurface(spot.transform.position+new Vector3(.45f,.2f,0)),()=>!level.HasEvidence("samovar-fixed"),0);
            if(spot.GetComponent<InvestigationLathePuzzle>()!=null)Display(spot.transform,"Ham pirinç parça",spot.transform.position+new Vector3(0,.37f,.2f),()=>!level.HasEvidence("service-key-copy"),90f);
            if(spot.GetComponent<InvestigationSolderPuzzle>()!=null)Display(spot.transform,"Kırık erişim kartı",OnSurface(spot.transform.position+new Vector3(.78f,.30f,.06f)),()=>level.HasEvidence("broken-access-card")&&!level.HasEvidence("card-repaired"),-12f);
            if(spot.GetComponent<InvestigationLightTablePuzzle>()!=null)
            {
                for(int i=0;i<3;i++)Display(spot.transform,"Delikli vardiya kartı",spot.transform.position+new Vector3((i-1)*.31f,.11f,0),()=>!level.HasEvidence("hidden-shift-code"),i*24f);
            }
            if(spot.evidenceId=="drain-inspection")
            {
                Display(spot.transform,"Siyah lekeli eldiven parçası",spot.transform.position+new Vector3(.19f,.10f,.08f),()=>level.HasEvidence("showers-steam")&&!level.HasEvidence("black-glove"),23f);
                Display(spot.transform,"Kırık servis anahtarı",spot.transform.position+new Vector3(-.16f,.10f,-.07f),()=>level.HasEvidence("showers-steam")&&!level.HasEvidence("broken-service-key"),-30f);
            }
            if(spot.GetComponent<InvestigationCranePuzzle>()!=null)Display(spot.transform,"Orhan'ın yemek tası",new Vector3(12.7f,.05f,7.2f),()=>level.HasEvidence("rifat-left")&&!level.HasEvidence("crane-trace"),20f);
        }
        // Documents lie on the physical infirmary desk; Nermin still owns the conversation and reward.
        Transform nurseDesk=Find(level.transform,"Hemşire kayıt masası");
        if(nurseDesk!=null)
        {
            Display(nurseDesk,"Muayene raporu",nurseDesk.TransformPoint(new Vector3(-.48f,1.53f,-.24f)),()=>!level.HasEvidence("true-medical-note"),-11f,false);
            Display(nurseDesk,"Kırık erişim kartı",nurseDesk.TransformPoint(new Vector3(.56f,1.53f,-.36f)),()=>level.HasEvidence("form-stamped")&&!level.HasEvidence("broken-access-card"),16f,false);
        }
        Refresh();
    }

    private static bool NearBench(Transform bench,Vector3 position)
    {
        if(bench==null)return false; Vector3 offset=bench.InverseTransformPoint(position);
        return Mathf.Abs(offset.x)<1.9f&&Mathf.Abs(offset.z)<1.3f;
    }
    private Vector3 OnSurface(Vector3 position)
    {
        if(Physics.Raycast(position+Vector3.up*1.15f,Vector3.down,out RaycastHit hit,1.7f,1<<FactoryInvestigationLevel.GroundLayer,QueryTriggerInteraction.Ignore)&&
            hit.point.y>position.y-.20f&&hit.point.y<position.y+.50f)position.y=hit.point.y+.025f;
        return position;
    }
    private void Display(Transform parent,string item,Vector3 world,Func<bool> visible,float yaw,bool clickable=true)
    {
        GameObject root=CreateModel(item,parent);root.transform.SetPositionAndRotation(world,Quaternion.Euler(0,yaw,0)); root.transform.localScale=Vector3.one*1.16f;
        if(clickable){var hit=root.AddComponent<BoxCollider>();hit.isTrigger=true;hit.center=new Vector3(0,.13f,0);hit.size=new Vector3(.48f,.30f,.62f);}
        displays.Add(new VisibleItem{root=root,visible=visible});
    }
    public void Refresh(){foreach(var display in displays)if(display.root!=null&&display.root.activeSelf!=display.visible())display.root.SetActive(display.visible());}
    private void Update()=>Refresh();

    public Vector3 ReachPoint(InvestigationSpot spot)
    {
        if(spot==null)return Vector3.zero;
        foreach(var display in displays)
            if(display.root!=null&&display.root.activeInHierarchy&&display.root.transform.IsChildOf(spot.transform)&&Vector3.Distance(display.root.transform.position,spot.transform.position)<1.5f)
                return display.root.transform.position+Vector3.up*.10f;
        return spot.transform.position;
    }
    public GameObject CreateModel(string item,Transform parent)
    {
        var root=new GameObject("Item / "+item);root.layer=parent.gameObject.layer;root.transform.SetParent(parent,false);
        string name=item.ToLowerInvariant();
        if(item=="İngiliz anahtarı"||name.Contains("ngiliz anahtar"))
        {
            Box(root.transform,"Forged handle",new Vector3(0,.035f,0),new Vector3(.075f,.065f,.36f),steel);
            Box(root.transform,"Jaw base",new Vector3(0,.035f,.21f),new Vector3(.19f,.065f,.10f),steel);
            for(int sign=-1;sign<=1;sign+=2)Box(root.transform,"Jaw",new Vector3(sign*.071f,.035f,.27f),new Vector3(.055f,.065f,.12f),steel);
            Box(root.transform,"Handle end",new Vector3(0,.035f,-.21f),new Vector3(.12f,.065f,.1f),steel);
        }
        else if(name.Contains("multimetre"))
        {
            Box(root.transform,"Rubber meter body",new Vector3(0,.065f,0),new Vector3(.32f,.13f,.43f),brass);
            Box(root.transform,"Instrument face",new Vector3(0,.137f,0),new Vector3(.27f,.018f,.37f),dark);
            Box(root.transform,"LCD glass",new Vector3(0,.151f,.093f),new Vector3(.20f,.011f,.10f),paper);
            Cylinder(root.transform,"Selector",new Vector3(0,.16f,-.065f),new Vector3(.115f,.025f,.115f),steel);
            Box(root.transform,"Red probe",new Vector3(.222f,.025f,-.01f),new Vector3(.033f,.04f,.31f),red);
            Box(root.transform,"Black probe",new Vector3(-.222f,.025f,.01f),new Vector3(.033f,.04f,.31f),dark);
        }
        else if(name.Contains("conta")) Ring(root.transform,new Vector3(0,.04f,0),.145f,.042f,dark);
        else if(name.Contains("termos"))
        {
            Cylinder(root.transform,"Insulated flask",new Vector3(0,.20f,0),new Vector3(.23f,.20f,.23f),teal);
            Cylinder(root.transform,"Brass cap",new Vector3(0,.42f,0),new Vector3(.24f,.04f,.24f),brass);
            Box(root.transform,"Handle",new Vector3(.14f,.22f,0),new Vector3(.075f,.19f,.08f),dark);
        }
        else if(name.Contains("eldiven"))
        {
            Box(root.transform,"Leather palm",new Vector3(0,.035f,0),new Vector3(.19f,.07f,.23f),dark);
            for(int i=0;i<4;i++)Box(root.transform,"Finger",new Vector3(-.072f+i*.048f,.037f,.15f),new Vector3(.038f,.06f,.105f),dark);
            var thumb=Box(root.transform,"Thumb",new Vector3(-.125f,.036f,.035f),new Vector3(.06f,.065f,.12f),dark);thumb.transform.localRotation=Quaternion.Euler(0,-42,0);
            Box(root.transform,"Cuff",new Vector3(0,.05f,-.13f),new Vector3(.20f,.09f,.075f),wood);
        }
        else if(name.Contains("anahtar")||name.Contains("pirinç parça"))
        {
            Ring(root.transform,new Vector3(0,.025f,-.11f),.065f,.02f,brass);
            Box(root.transform,"Blank key shaft",new Vector3(0,.028f,.05f),new Vector3(.065f,.055f,.29f),brass);
            for(int i=0;i<3;i++)Box(root.transform,"Key teeth",new Vector3(.046f,.026f,.08f+i*.043f),new Vector3(.06f,.05f,.025f),brass);
        }
        else if(name.Contains("kart"))
        {
            Box(root.transform,"Card substrate",new Vector3(0,.016f,0),new Vector3(.30f,.032f,.20f),teal);
            for(int i=0;i<3;i++)Box(root.transform,"Copper trace",new Vector3(-.08f+i*.08f,.037f,0),new Vector3(.012f,.008f,.15f),brass);
            Box(root.transform,"Integrated chip",new Vector3(0,.046f,-.025f),new Vector3(.07f,.026f,.055f),dark);
        }
        else if(name.Contains("yemek tası"))
        {
            Cylinder(root.transform,"Dented tin",new Vector3(0,.07f,0),new Vector3(.33f,.07f,.28f),steel);
            Cylinder(root.transform,"Tin lid",new Vector3(.06f,.15f,0),new Vector3(.30f,.015f,.26f),dark);
        }
        else
        {
            bool book=name.Contains("defter");Box(root.transform,book?"Leather notebook":"Folded document",new Vector3(0,.026f,0),new Vector3(.30f,.035f,.38f),book?wood:paper);
            Box(root.transform,"Paper insert",new Vector3(0,.048f,0),new Vector3(.255f,.012f,.335f),paper);
            for(int i=0;i<3;i++)Box(root.transform,"Ink rule",new Vector3(0,.057f,.075f-i*.065f),new Vector3(.17f,.002f,.006f),dark);
        }
        return root;
    }

    private static GameObject Box(Transform root,string name,Vector3 position,Vector3 scale,Material mat)=>Primitive(root,name,PrimitiveType.Cube,position,scale,mat);
    private static GameObject Cylinder(Transform root,string name,Vector3 position,Vector3 scale,Material mat)=>Primitive(root,name,PrimitiveType.Cylinder,position,scale,mat);
    private static GameObject Primitive(Transform root,string name,PrimitiveType type,Vector3 position,Vector3 scale,Material mat)
    {
        var item=GameObject.CreatePrimitive(type);item.name=name;item.layer=root.gameObject.layer;item.transform.SetParent(root,false);item.transform.localPosition=position;item.transform.localScale=scale;
        if(mat!=null)item.GetComponent<Renderer>().sharedMaterial=mat;var col=item.GetComponent<Collider>();if(col!=null){col.enabled=false;UnityEngine.Object.Destroy(col);}return item;
    }
    private void Ring(Transform parent,Vector3 position,float radius,float tube,Material mat)
    {
        const int around=20,side=7;var vertices=new Vector3[around*side];var triangles=new int[around*side*6];int at=0;
        for(int i=0;i<around;i++)for(int j=0;j<side;j++)
        {
            float a=i*2*Mathf.PI/around,b=j*2*Mathf.PI/side;vertices[i*side+j]=new Vector3(Mathf.Cos(a)*(radius+tube*Mathf.Cos(b)),tube*Mathf.Sin(b),Mathf.Sin(a)*(radius+tube*Mathf.Cos(b)));
            int next=((i+1)%around)*side+j,k=i*side+(j+1)%side,nextK=((i+1)%around)*side+(j+1)%side,current=i*side+j;
            triangles[at++]=current;triangles[at++]=k;triangles[at++]=next;triangles[at++]=k;triangles[at++]=nextK;triangles[at++]=next;
        }
        var mesh=new Mesh{name="Low-poly tool ring"};mesh.vertices=vertices;mesh.triangles=triangles;mesh.RecalculateNormals();mesh.RecalculateBounds();generatedMeshes.Add(mesh);
        var obj=new GameObject("Forged ring");obj.layer=parent.gameObject.layer;obj.transform.SetParent(parent,false);obj.transform.localPosition=position;obj.AddComponent<MeshFilter>().sharedMesh=mesh;obj.AddComponent<MeshRenderer>().sharedMaterial=mat;
    }
    private static Transform Find(Transform root,string name){foreach(var t in root.GetComponentsInChildren<Transform>(true))if(t.name==name)return t;return null;}
    private static Material MaterialFor(Renderer[] renderers,string materialName,string legacyRenderer)
    {
        foreach(var r in renderers) foreach(var m in r.sharedMaterials) if(m!=null&&m.name==materialName)return m;
        foreach(var r in renderers)if(r.name==legacyRenderer&&r.sharedMaterial!=null)return r.sharedMaterial;
        return renderers.Length>0?renderers[0].sharedMaterial:null;
    }
    private void OnDestroy(){if(Instance==this)Instance=null;foreach(var mesh in generatedMeshes)if(mesh!=null)Destroy(mesh);}
}
