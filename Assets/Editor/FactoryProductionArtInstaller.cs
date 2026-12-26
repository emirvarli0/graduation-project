using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

/// <summary>Room R13 production-art approval pass. The exact logical interaction roots are preserved.</summary>
public static class FactoryProductionArtInstaller
{
    private const string AssetRoot="Assets/Art/ProductionHall";
    private const string NavPath="Assets/Investigation/Navigation/FactoryReworkNavMesh.asset";
    public const string Output="Builds/ProductionArt";
    private static Dictionary<string,Material> mats;
    private static readonly string[] ModelNames={"P03_Press","P02_CutSaw","P04_Lathe","TimberCrate","Workbench","EvidenceDeskProps","SteelStockPallet","OverheadCrane"};

    [MenuItem("Tools/Crew/Art/Install R13 Production Hall Review")]
    public static void Install()
    {
        if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play mode first.");
        if(EditorSceneManager.GetActiveScene().isDirty)throw new InvalidOperationException("Save the current scene before art installation.");
        var scene=EditorSceneManager.OpenScene(FactoryInvestigationMapBuilder.ReworkScene);
        var level=Object.FindFirstObjectByType<FactoryInvestigationLevel>();
        var room=level.rooms.First(r=>r.roomId=="R13");
        if(room.transform.Cast<Transform>().Any(t=>t.name=="ART / R13 review marker"))throw new InvalidOperationException("R13 art has already been installed. Use the saved scene for review.");
        Directory.CreateDirectory(Output); Directory.CreateDirectory(Output+"/Backup");
        if(!File.Exists(Output+"/Backup/FactoryRework_BeforeR13.unity"))File.Copy(FactoryInvestigationMapBuilder.ReworkScene,Output+"/Backup/FactoryRework_BeforeR13.unity",false);
        if(!File.Exists(Output+"/Backup/FactoryReworkNavMesh_BeforeR13.asset"))File.Copy(NavPath,Output+"/Backup/FactoryReworkNavMesh_BeforeR13.asset",false);
        CreateMaterialsAndPrefabs();
        var all=room.GetComponentsInChildren<Transform>(true);
        var flow=all.First(t=>t.name=="MATERIAL FLOW / receiving to dispatch");
        var incident=all.First(t=>t.name=="INCIDENT / tape and evidence station");
        var press=flow.Cast<Transform>().FirstOrDefault(t=>t.name=="P-03 / INCIDENT PRESS");
        var crane=all.First(t=>t.name=="OVERHEAD CRANE");
        var cutters=flow.Cast<Transform>().Where(t=>t.name=="Industrial lathe").OrderBy(t=>t.position.x).ToArray();
        Require(cutters.Length==2,"Expected cutting and lathe station roots.");
        Replace(press,"P03_Press",Vector3.one);
        Replace(cutters[0],"P02_CutSaw",Vector3.one);cutters[0].name="P-02 / CUT SAW";
        Replace(cutters[1],"P04_Lathe",Vector3.one);cutters[1].name="P-04 / GEARED LATHE";
        foreach(var crate in flow.Cast<Transform>().Where(t=>t.name=="Old timber crate assembly").ToArray())
        {
            var box=crate.GetComponentInChildren<BoxCollider>();float size=box.bounds.size.x;
            Replace(crate,"TimberCrate",Vector3.one*size);
        }
        foreach(var table in flow.Cast<Transform>().Where(t=>t.name=="Work table"||t.name=="Document desk").ToArray())
        {
            bool documents=table.name=="Document desk";Replace(table,"Workbench",Vector3.one);
            if(documents) AddModel(table,"EvidenceDeskProps",new Vector3(0,1.51f,0),Vector3.one*.8f);
        }
        var evidenceTable=incident.Find("Document desk");Replace(evidenceTable,"Workbench",Vector3.one);AddModel(evidenceTable,"EvidenceDeskProps",new Vector3(0,1.50f,0),Vector3.one);
        Replace(crane,"OverheadCrane",Vector3.one);
        foreach(var stock in flow.Cast<Transform>().Where(t=>t.name=="Steel stock / billets").ToArray())Object.DestroyImmediate(stock.gameObject);
        var stockRoot=NewGroup(flow,"STEEL STOCK / pallet and collision",new Vector3(-18,0,-7.5f));AddModel(stockRoot,"SteelStockPallet",Vector3.zero,Vector3.one);
        var stockCollision=stockRoot.gameObject.AddComponent<BoxCollider>();stockCollision.center=new Vector3(0,.52f,0);stockCollision.size=new Vector3(3,1.08f,1.22f);
        // Maintain the old press labels and interactive plate, and add a clean physical machine ID.
        AddText(press,"Machine badge / P-03","P-03",new Vector3(0,4.38f,-1.17f),.28f,new Color(.10f,.14f,.13f),true);
        AddText(cutters[0],"Machine badge / P-02","P-02",new Vector3(0,.60f,-1.14f),.22f,new Color(.91f,.82f,.56f),true);
        AddText(cutters[1],"Machine badge / P-04","P-04",new Vector3(-1.47f,2.16f,-.83f),.19f,new Color(.91f,.82f,.56f),true);
        var mission=level.maintenanceInvestigation;
        if(mission.runningRoller!=null) mission.runningRoller.GetComponent<Renderer>().sharedMaterial=mats["BareSteel"];
        // Surface is visual only. The existing continuous slab is still the floor collider/navigation source.
        var floor=GameObject.CreatePrimitive(PrimitiveType.Plane);floor.name="ART / worn production concrete";floor.layer=9;floor.transform.SetParent(room.transform,false);floor.transform.position=new Vector3(0,.008f,0);floor.transform.localScale=new Vector3(4.6f,1,3f);Object.DestroyImmediate(floor.GetComponent<Collider>());floor.GetComponent<MeshRenderer>().sharedMaterial=mats["Concrete"];
        // High hanging fixtures previously appeared as black disks from the follow camera; retain their actual lights.
        foreach(var part in room.transform.Cast<Transform>().Where(t=>t.name=="Pendant shade"||t.name=="Lamp diffuser").ToArray())Object.DestroyImmediate(part.gameObject);
        // Pool a warm readable light on the press while keeping every walkable route clear of extra colliders.
        var focus=NewGroup(room.transform,"LIGHT / press focus",new Vector3(-4.5f,5.9f,-2.7f));var light=focus.gameObject.AddComponent<Light>();light.type=LightType.Point;light.color=new Color(1f,.78f,.48f);light.range=12;light.intensity=18;light.shadows=LightShadows.None;light.cullingMask=1|1<<9;
        // Smaller practical lights make the canary tape and investigation worktop legible.
        var focus2=NewGroup(room.transform,"LIGHT / inspection desk",new Vector3(2.3f,4.2f,-3.5f));var light2=focus2.gameObject.AddComponent<Light>();light2.type=LightType.Point;light2.color=new Color(.82f,.91f,1);light2.range=7;light2.intensity=9;light2.shadows=LightShadows.None;light2.cullingMask=1|1<<9;
        NewGroup(room.transform,"ART / R13 review marker",Vector3.zero);
        // Audit imported materials and mesh extents before committing the review.
        Physics.SyncTransforms();Rebake(level);
        EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets();
        FactoryInvestigationMapBuilder.ValidateRework();Capture();
    }

    private static void Require(bool ok,string msg){if(!ok)throw new InvalidOperationException(msg);}
    private static Transform NewGroup(Transform parent,string name,Vector3 world)
    {
        var g=new GameObject(name).transform;g.SetParent(parent,false);g.position=world;g.gameObject.layer=parent.gameObject.layer;return g;
    }
    private static void CreateMaterialsAndPrefabs()
    {
        FactoryInvestigationMapBuilder.EnsureFolder(AssetRoot+"/Materials");FactoryInvestigationMapBuilder.EnsureFolder(AssetRoot+"/Prefabs");
        mats=new Dictionary<string,Material>();
        foreach(string name in new[]{"EnamelGreen","MachineOlive","DarkSteel","BareSteel","SafetyOchre","Timber","Concrete","Rust","Paper","Rubber","Red","Blue"})
        {
            string path=AssetRoot+"/Materials/"+name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(m==null){m=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(m,path);}
            var tex=AssetDatabase.LoadAssetAtPath<Texture2D>(AssetRoot+"/Textures/"+name+".png");
            Color color=name=="Red"?new Color(.58f,.12f,.08f):name=="Blue"?new Color(.13f,.24f,.29f):Color.white;
            if(tex!=null && (name=="EnamelGreen"||name=="MachineOlive"||name=="DarkSteel"||name=="Rust"))color=new Color(1.25f,1.25f,1.25f,1);
            if(name=="Concrete")color=new Color(1.25f,1.25f,1.25f,1);
            m.SetColor("_BaseColor",color);m.SetTexture("_BaseMap",tex);m.SetFloat("_Metallic", name=="BareSteel"?.40f:name=="DarkSteel"?.24f:name=="EnamelGreen"||name=="MachineOlive"?.12f:0);m.SetFloat("_Smoothness",name=="BareSteel"?.38f:name=="Timber"||name=="Concrete"||name=="Paper"?.12f:.24f);
            m.SetTextureScale("_BaseMap",name=="Concrete"?new Vector2(6,4):Vector2.one);m.enableInstancing=true;EditorUtility.SetDirty(m);mats.Add(name,m);
        }
        var report=new List<string>();
        foreach(string name in ModelNames)
        {
            var model=AssetDatabase.LoadAssetAtPath<GameObject>(AssetRoot+"/Models/"+name+".fbx");Require(model!=null,"Missing FBX for "+name);
            var prefabRoot=new GameObject(name);
            try
            {
                var visual=(GameObject)PrefabUtility.InstantiatePrefab(model);visual.transform.SetParent(prefabRoot.transform,false);
                foreach(var renderer in visual.GetComponentsInChildren<MeshRenderer>(true))
                {
                    var assigned=renderer.sharedMaterials.Select(old=>
                    {
                        string key=mats.Keys.FirstOrDefault(k=>old!=null&&old.name.Equals(k,StringComparison.OrdinalIgnoreCase));
                        if(key==null)key=mats.Keys.FirstOrDefault(k=>renderer.name.EndsWith("_"+k,StringComparison.OrdinalIgnoreCase));
                        Require(key!=null,"Unmapped material "+renderer.name+" / "+(old!=null?old.name:"null"));return mats[key];
                    }).ToArray();renderer.sharedMaterials=assigned;renderer.shadowCastingMode=ShadowCastingMode.On;renderer.receiveShadows=true;
                }
                var renderers=visual.GetComponentsInChildren<Renderer>();var bounds=renderers[0].bounds;foreach(var item in renderers.Skip(1))bounds.Encapsulate(item.bounds);
                int triangles=visual.GetComponentsInChildren<MeshFilter>().Sum(x=>x.sharedMesh.triangles.Length/3);
                report.Add(name+" | "+triangles+" triangles | "+renderers.Length+" material meshes | bounds "+bounds.size.ToString("F2")+" center "+bounds.center.ToString("F2"));
                PrefabUtility.SaveAsPrefabAsset(prefabRoot,AssetRoot+"/Prefabs/"+name+".prefab");
            }
            finally {Object.DestroyImmediate(prefabRoot);}
        }
        Directory.CreateDirectory(Output);File.WriteAllLines(Output+"/model-audit.txt",report);
    }
    private static GameObject AddModel(Transform parent,string name,Vector3 worldOffset,Vector3 worldScale)
    {
        var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(AssetRoot+"/Prefabs/"+name+".prefab");Require(prefab!=null,"Missing prefab "+name);
        var mesh=(GameObject)PrefabUtility.InstantiatePrefab(prefab);mesh.name="VISUAL / "+name;mesh.transform.SetParent(parent,false);mesh.transform.position=parent.position+worldOffset;mesh.transform.rotation=parent.rotation;
        Vector3 p=parent.lossyScale;mesh.transform.localScale=new Vector3(worldScale.x/p.x,worldScale.y/p.y,worldScale.z/p.z);
        foreach(var t in mesh.GetComponentsInChildren<Transform>(true))t.gameObject.layer=parent.gameObject.layer;
        return mesh;
    }
    private static void Replace(Transform original,string name,Vector3 worldScale)
    {
        Require(original!=null,"Missing placement for "+name);
        var old=original.Cast<Transform>().ToArray();
        var collision=NewGroup(original,"COLLIDERS / existing physics",original.position);collision.localRotation=Quaternion.identity;collision.localScale=Vector3.one;
        foreach(var t in old)
        {
            if(t.GetComponentsInChildren<Collider>(true).Length>0)
            {
                t.SetParent(collision,true);foreach(var r in t.GetComponentsInChildren<Renderer>(true))Object.DestroyImmediate(r);
                foreach(var f in t.GetComponentsInChildren<MeshFilter>(true))Object.DestroyImmediate(f);
            }
            else Object.DestroyImmediate(t.gameObject);
        }
        AddModel(original,name,Vector3.zero,worldScale);
        if(collision.childCount==0)Object.DestroyImmediate(collision.gameObject);
    }
    private static void AddText(Transform parent,string name,string value,Vector3 worldOffset,float characterSize,Color color,bool compensateScale)
    {
        var g=NewGroup(parent,name,parent.position+worldOffset);g.rotation=Quaternion.identity;
        if(compensateScale){var p=parent.lossyScale;g.localScale=new Vector3(1/p.x,1/p.y,1/p.z);}
        var text=g.gameObject.AddComponent<TextMesh>();text.text=value;text.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");text.fontSize=64;text.characterSize=characterSize*.32f;text.anchor=TextAnchor.MiddleCenter;text.alignment=TextAlignment.Center;text.color=color;g.GetComponent<MeshRenderer>().sharedMaterial=text.font.material;
    }
    private static void Rebake(FactoryInvestigationLevel level)
    {
        var surface=level.GetComponent<NavMeshSurface>();var saved=AssetDatabase.LoadAssetAtPath<NavMeshData>(NavPath);surface.RemoveData();surface.navMeshData=null;surface.BuildNavMesh();var generated=surface.navMeshData;surface.RemoveData();EditorUtility.CopySerialized(generated,saved);surface.navMeshData=saved;surface.AddData();Object.DestroyImmediate(generated);EditorUtility.SetDirty(surface);EditorUtility.SetDirty(saved);
    }

    [MenuItem("Tools/Crew/Art/Capture R13 Production Hall Review")]
    public static void Capture()
    {
        var map=Object.FindFirstObjectByType<FactoryInvestigationLevel>();Require(map!=null&&map.maintenanceInvestigation!=null,"Open FactoryRework first.");
        var camera=map.sceneCamera;var old=camera.transform.position;var rot=camera.transform.rotation;float size=camera.orthographicSize;bool ortho=camera.orthographic;float fov=camera.fieldOfView;Vector3 player=map.player.transform.position; var playerRot=map.player.transform.rotation;
        Directory.CreateDirectory(Output);
        try
        {
            camera.orthographic=true;camera.orthographicSize=15.5f;map.player.transform.position=new Vector3(-5.5f,0,-7.3f);map.player.transform.rotation=Quaternion.Euler(0,25,0);
            camera.transform.SetPositionAndRotation(map.player.transform.position+new Vector3(-17,25,-22),Quaternion.LookRotation(new Vector3(17,-25,22)));FactoryInvestigationMapBuilder.Render(camera,Output+"/01-game-camera.png",1920,1080);
            camera.orthographicSize=11.5f;camera.transform.SetPositionAndRotation(new Vector3(-12,15,-18),Quaternion.LookRotation(new Vector3(10,-13,17)));FactoryInvestigationMapBuilder.Render(camera,Output+"/02-incident-cell.png",1920,1080);
            camera.orthographicSize=6.5f;camera.transform.SetPositionAndRotation(new Vector3(-8,8,-8),Quaternion.LookRotation(new Vector3(6,-5.4f,10)));FactoryInvestigationMapBuilder.Render(camera,Output+"/03-hero-press.png",1600,1000);
            camera.orthographicSize=23;camera.transform.SetPositionAndRotation(new Vector3(-26,36,-34),Quaternion.LookRotation(new Vector3(26,-32,34)));FactoryInvestigationMapBuilder.Render(camera,Output+"/04-hall-overview.png",1920,1080);
        }
        finally{map.player.transform.SetPositionAndRotation(player,playerRot);camera.transform.SetPositionAndRotation(old,rot);camera.orthographic=ortho;camera.orthographicSize=size;camera.fieldOfView=fov;}
    }

    public static string AuditOrientation()
    {
        var map=Object.FindFirstObjectByType<FactoryInvestigationLevel>();
        var room=map.rooms.First(r=>r.roomId=="R13");
        return string.Join("\n",room.GetComponentsInChildren<MeshRenderer>(true)
            .Where(x=>x.name.Contains("EvidenceDeskProps_Blue")||x.name.Contains("P03_Press_SafetyOchre")||x.name.Contains("OverheadCrane_SafetyOchre"))
            .Select(x=>x.name+" world center "+x.bounds.center.ToString("F2")+" parent "+x.transform.parent.position.ToString("F2")));
    }

    public static void RestorePreReview()
    {
        if(EditorApplication.isPlaying||EditorSceneManager.GetActiveScene().isDirty)
            throw new InvalidOperationException("Save any current scene changes and stop Play mode first.");
        string scenePath=FactoryInvestigationMapBuilder.ReworkScene;
        string sceneBackup=Output+"/Backup/FactoryRework_BeforeR13.unity";
        string navBackup=Output+"/Backup/FactoryReworkNavMesh_BeforeR13.asset";
        Require(File.Exists(sceneBackup)&&File.Exists(navBackup),"Original R13 baseline backup is missing.");
        // Preserve the unapproved iteration, and restore the tested scene while geometry is reviewed separately.
        string review=Output+"/Backup/FactoryRework_R13FirstPass.unity";
        if(!File.Exists(review)) File.Copy(scenePath,review,false);
        string reviewNav=Output+"/Backup/FactoryReworkNavMesh_R13FirstPass.asset";
        if(!File.Exists(reviewNav)) File.Copy(NavPath,reviewNav,false);
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        File.Copy(sceneBackup,scenePath,true);File.Copy(navBackup,NavPath,true);
        AssetDatabase.ImportAsset(NavPath,ImportAssetOptions.ForceUpdate|ImportAssetOptions.ForceSynchronousImport);
        AssetDatabase.ImportAsset(scenePath,ImportAssetOptions.ForceUpdate|ImportAssetOptions.ForceSynchronousImport);
        EditorSceneManager.OpenScene(scenePath);
    }
}
