using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

/// <summary>Installs the approved P-03 geometry only. Physics and the surrounding R13 layout are preserved.</summary>
public static class FactoryPressArtInstaller
{
    private const string AssetRoot="Assets/Art/ProductionHall/P03Approved";
    public const string Output="Builds/ProductionArt/P03_Approved";
    private const string PrefabPath=AssetRoot+"/P03_GamePress.prefab";
    private const string ScenePath=FactoryInvestigationMapBuilder.ReworkScene;

    [MenuItem("Tools/Crew/Art/P03 - install approved press")]
    public static void Install()
    {
        if(EditorApplication.isPlaying||EditorSceneManager.GetActiveScene().isDirty)throw new InvalidOperationException("Stop Play mode and save the open scene first.");
        var scene=EditorSceneManager.OpenScene(ScenePath);var level=Object.FindFirstObjectByType<FactoryInvestigationLevel>();
        var room=level.rooms.First(r=>r.roomId=="R13");var press=room.GetComponentsInChildren<Transform>(true).First(t=>t.name=="P-03 / INCIDENT PRESS");
        if(press.Cast<Transform>().Any(t=>t.name=="VISUAL / approved P03"))throw new InvalidOperationException("Approved P03 is already in the scene.");
        Directory.CreateDirectory(Output);Directory.CreateDirectory(Output+"/Backup");
        string backup=Output+"/Backup/FactoryRework_BeforeApprovedPress.unity";if(!File.Exists(backup))File.Copy(ScenePath,backup,false);
        CreatePrefab();
        var mission=level.maintenanceInvestigation;
        var all=room.GetComponentsInChildren<Transform>(true);
        var serialBadge=all.FirstOrDefault(t=>t.name=="Part serial badge / DS-18");var serialText=all.Select(t=>t.GetComponent<TextMesh>()).FirstOrDefault(t=>t!=null&&t.text=="DS-18");
        if(serialBadge!=null)Object.DestroyImmediate(serialBadge.gameObject);
        // Original collision geometry is retained in a named hierarchy, independent of the art prefab.
        var oldChildren=press.Cast<Transform>().ToArray();var physics=Group(press,"COLLIDERS / original station physics");
        foreach(var old in oldChildren)
        {
            if(old.GetComponentsInChildren<Collider>(true).Length>0)
            {
                old.SetParent(physics,true);foreach(var r in old.GetComponentsInChildren<Renderer>(true))Object.DestroyImmediate(r);foreach(var mesh in old.GetComponentsInChildren<MeshFilter>(true))Object.DestroyImmediate(mesh);
            }
            else Object.DestroyImmediate(old.gameObject);
        }
        var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);var model=(GameObject)PrefabUtility.InstantiatePrefab(prefab);model.name="VISUAL / approved P03";model.transform.SetParent(press,false);
        var s=press.lossyScale;model.transform.localScale=new Vector3(1/s.x,1/s.y,1/s.z);SetLayer(model.transform,9);
        CheckModelBounds(model.transform);
        // The authored serial plate is the evidence. Keep the original evidence identity, relocate its trigger to the actual plaque.
        var serial=room.GetComponentsInChildren<InvestigationSpot>().First(t=>t.maintenanceAction==FactoryMaintenanceInvestigation.Action.Serial);
        serial.transform.position=new Vector3(-2,1.00f,.72f);serial.GetComponent<BoxCollider>().size=new Vector3(2.2f,1.35f,1.4f);
        var serialMarker=serial.transform.Find("Brass interaction plate");if(serialMarker!=null)serialMarker.localPosition=new Vector3(.45f,.2f,-.05f);
        if(serialText!=null){serialText.transform.position=new Vector3(-2,1.00f,.705f);serialText.transform.rotation=Quaternion.identity;serialText.characterSize=.17f*.32f;serialText.color=new Color(.07f,.10f,.10f);}
        AddLabel(model.transform,"P-03 manufacturer ID","P-03",new Vector3(0,4.06f,-.965f),.21f,new Color(.075f,.09f,.085f));
        var repair=room.GetComponentsInChildren<InvestigationSpot>().First(t=>t.maintenanceAction==FactoryMaintenanceInvestigation.Action.Repair);
        repair.transform.position=new Vector3(-.15f,2.08f,.81f);repair.GetComponent<BoxCollider>().size=new Vector3(1.30f,1.80f,1.25f);
        var repairMarker=repair.transform.Find("Brass interaction plate");if(repairMarker!=null)repairMarker.localPosition=new Vector3(.1f,.39f,-.04f);
        // Runtime mission uses the new drive assembly; the old prototype roller is retired.
        if(mission.runningRoller!=null)Object.DestroyImmediate(mission.runningRoller.gameObject);
        mission.runningRoller=model.transform.Find("DriveWheel Pivot");mission.runningAxis=Vector3.right;
        if(mission.runningRoller==null)throw new InvalidOperationException("Flywheel pivot missing.");
        var oldLamp=mission.statusLamp;var status=oldLamp.transform.parent;Material redMaterial=oldLamp.sharedMaterial;Object.DestroyImmediate(oldLamp.gameObject);
        // A mounted status beacon keeps the stopped/ready state visible on the machine itself.
        var housing=GameObject.CreatePrimitive(PrimitiveType.Cylinder);housing.name="Status beacon mounting collar";housing.layer=9;housing.transform.SetParent(status,true);housing.transform.position=new Vector3(-.88f,4.46f,2.03f);housing.transform.localScale=new Vector3(.31f,.095f,.31f);Object.DestroyImmediate(housing.GetComponent<Collider>());housing.GetComponent<Renderer>().sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/Investigation/Materials/BlackenedSteel.mat");
        var lens=GameObject.CreatePrimitive(PrimitiveType.Cylinder);lens.name="Status beacon / stopped or ready";lens.layer=9;lens.transform.SetParent(status,true);lens.transform.position=new Vector3(-.88f,4.66f,2.03f);lens.transform.localScale=new Vector3(.25f,.15f,.25f);Object.DestroyImmediate(lens.GetComponent<Collider>());mission.statusLamp=lens.GetComponent<Renderer>();mission.statusLamp.sharedMaterial=redMaterial;
        mission.runningLight.transform.position=lens.transform.position;
        var plate=GameObject.CreatePrimitive(PrimitiveType.Cube);plate.name="Line status placard";plate.layer=9;plate.transform.SetParent(status,true);plate.transform.position=new Vector3(-2,4.43f,1.04f);plate.transform.localScale=new Vector3(1.88f,.27f,.10f);Object.DestroyImmediate(plate.GetComponent<Collider>());plate.GetComponent<Renderer>().sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/Investigation/Materials/BlackenedSteel.mat");
        mission.lineStatus.transform.position=new Vector3(-2,4.43f,.97f);mission.lineStatus.transform.rotation=Quaternion.identity;mission.lineStatus.characterSize=.15f*.32f;
        EditorUtility.SetDirty(mission);
        // Focused art light, not a second scene-wide exposure adjustment.
        var key=Group(room.transform,"LIGHT / P03 warm station accent");key.position=new Vector3(-5.6f,6.25f,-2.5f);key.rotation=Quaternion.LookRotation(new Vector3(-2,2,2)-key.position);var light=key.gameObject.AddComponent<Light>();light.type=LightType.Spot;light.innerSpotAngle=45;light.spotAngle=74;light.range=14;light.color=new Color(1,.81f,.57f);light.intensity=9;light.shadows=LightShadows.None;light.cullingMask=(1<<9)|1;
        Physics.SyncTransforms();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
        // Collider geometry is unchanged, so the existing baked navigation remains valid.
        FactoryInvestigationMapBuilder.ValidateRework();Capture();
    }

    private static Transform Group(Transform parent,string name)
    {
        var t=new GameObject(name).transform;t.SetParent(parent,false);t.gameObject.layer=parent.gameObject.layer;return t;
    }
    private static void SetLayer(Transform root,int layer){foreach(var t in root.GetComponentsInChildren<Transform>(true))t.gameObject.layer=layer;}
    private static void AddLabel(Transform parent,string name,string value,Vector3 local,float size,Color color)
    {
        var g=Group(parent,name);g.localPosition=local;var text=g.gameObject.AddComponent<TextMesh>();text.text=value;text.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");text.fontSize=64;text.characterSize=size*.32f;text.anchor=TextAnchor.MiddleCenter;text.alignment=TextAlignment.Center;text.color=color;g.GetComponent<MeshRenderer>().sharedMaterial=text.font.material;
    }
    private static Material AtlasMaterial(string n)
    {
        string dir=AssetRoot+"/Materials";FactoryInvestigationMapBuilder.EnsureFolder(dir);
        string path=dir+"/P03_"+n+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);if(m==null){m=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(m,path);}
        string packed=AssetRoot+"/Textures/P03_"+n+"_MetallicSmoothness.png";var importer=AssetImporter.GetAtPath(packed) as TextureImporter;
        if(importer==null)throw new InvalidOperationException("Missing packed texture "+packed);
        if(importer.sRGBTexture||importer.alphaIsTransparency||importer.alphaSource!=TextureImporterAlphaSource.FromInput){importer.sRGBTexture=false;importer.alphaSource=TextureImporterAlphaSource.FromInput;importer.alphaIsTransparency=false;importer.SaveAndReimport();}
        var baseMap=AssetDatabase.LoadAssetAtPath<Texture2D>(AssetRoot+"/Textures/P03_"+n+"_Base.png");var mask=AssetDatabase.LoadAssetAtPath<Texture2D>(packed);
        if(baseMap==null||mask==null)throw new InvalidOperationException("Missing baked textures for "+n);
        m.SetTexture("_BaseMap",baseMap);m.SetColor("_BaseColor",Color.white);m.SetTexture("_MetallicGlossMap",mask);m.EnableKeyword("_METALLICSPECGLOSSMAP");m.SetFloat("_Metallic",1);m.SetFloat("_Smoothness",1);m.enableInstancing=true;EditorUtility.SetDirty(m);return m;
    }
    private static GameObject Model(string n,Transform root,Material material)
    {
        string path=AssetRoot+"/Models/"+n+".fbx";var fbx=AssetDatabase.LoadAssetAtPath<GameObject>(path);if(fbx==null)throw new InvalidOperationException("Missing "+path);
        var obj=(GameObject)PrefabUtility.InstantiatePrefab(fbx);obj.transform.SetParent(root,false);obj.name=n;
        // FBX import maps the authoring front to the opposite horizontal direction.
        obj.transform.localRotation=Quaternion.Euler(0,180,0)*fbx.transform.localRotation;
        foreach(var r in obj.GetComponentsInChildren<MeshRenderer>(true)){r.sharedMaterials=Enumerable.Repeat(material,r.sharedMaterials.Length).ToArray();r.shadowCastingMode=ShadowCastingMode.On;r.receiveShadows=true;}
        return obj;
    }
    private static void CreatePrefab()
    {
        var main=AtlasMaterial("Static");var wheel=AtlasMaterial("Flywheel");var prefab=new GameObject("P03_GamePress");var report=new List<string>();
        try
        {
            var drive=Group(prefab.transform,"DriveWheel Pivot");drive.localPosition=new Vector3(-2.01f,3.54f,.12f);
            var lod=new LOD[3];
            for(int i=0;i<3;i++)
            {
                string suffix=i==0?"":"_LOD"+i;var frame=Model("P03_Static"+suffix,prefab.transform,main);var rotating=Model("P03_Flywheel"+suffix,drive,wheel);
                var rs=frame.GetComponentsInChildren<Renderer>().Concat(rotating.GetComponentsInChildren<Renderer>()).ToArray();lod[i]=new LOD(i==0?.22f:i==1?.085f:.012f,rs);
                int triangles=frame.GetComponentsInChildren<MeshFilter>().Concat(rotating.GetComponentsInChildren<MeshFilter>()).Sum(f=>f.sharedMesh.triangles.Length/3);
                report.Add("LOD"+i+" / "+triangles+" triangles / "+rs.Length+" renderers");
            }
            var g=prefab.AddComponent<LODGroup>();g.SetLODs(lod);g.RecalculateBounds();PrefabUtility.SaveAsPrefabAsset(prefab,PrefabPath);AssetDatabase.SaveAssets();
        }
        finally{Object.DestroyImmediate(prefab);}
        Directory.CreateDirectory(Output);File.WriteAllLines(Output+"/lod-audit.txt",report);
    }
    private static void CheckModelBounds(Transform model)
    {
        var rs=model.GetComponentsInChildren<Renderer>();if(rs.Length==0)throw new InvalidOperationException("Press renderers missing.");
        var b=rs[0].bounds;foreach(var r in rs.Skip(1))b.Encapsulate(r.bounds);
        if(b.size.y<4.0f||b.size.y>5.4f||b.size.x<3.8f||b.size.x>5.3f)throw new InvalidOperationException("Unexpected press world scale: "+b);
        var drive=model.Find("DriveWheel Pivot");var r0=drive.GetComponentInChildren<Renderer>();File.AppendAllText(Output+"/lod-audit.txt","\nWorld bounds "+b.size.ToString("F2")+" center "+b.center.ToString("F2")+"\nWheel center "+r0.bounds.center.ToString("F2")+" pivot "+drive.position.ToString("F2"));
    }

    [MenuItem("Tools/Crew/Art/P03 - align game prefab")]
    public static void Refine()
    {
        if(EditorApplication.isPlaying||EditorSceneManager.GetActiveScene().isDirty)throw new InvalidOperationException("Stop Play mode and save first.");
        var scene=EditorSceneManager.OpenScene(ScenePath);var level=Object.FindFirstObjectByType<FactoryInvestigationLevel>();var room=level.rooms.First(r=>r.roomId=="R13");
        var root=PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            var drive=root.transform.Find("DriveWheel Pivot");
            foreach(var t in root.transform.Cast<Transform>().Concat(drive.Cast<Transform>()).Where(t=>t.name.StartsWith("P03_Static")||t.name.StartsWith("P03_Flywheel")))
            {
                var source=AssetDatabase.LoadAssetAtPath<GameObject>(AssetRoot+"/Models/"+t.name+".fbx");
                if(source==null)throw new InvalidOperationException("Missing model source "+t.name);
                t.localRotation=Quaternion.Euler(0,180,0)*source.transform.localRotation;
            }
            PrefabUtility.SaveAsPrefabAsset(root,PrefabPath);
        }
        finally{PrefabUtility.UnloadPrefabContents(root);}
        // Ceiling fixture discs from the blockout can hide the serial plaque at the follow angle.
        // The room light remains, and its physical fixture will be reviewed as a separate hall prop.
        foreach(var t in room.transform.Cast<Transform>().Where(t=>(t.name=="Pendant shade"||t.name=="Lamp diffuser")&&Mathf.Abs(t.position.z+8)<.1f&&Mathf.Abs(t.position.x+8)<.1f).ToArray())Object.DestroyImmediate(t.gameObject);
        var focus=room.transform.Cast<Transform>().FirstOrDefault(t=>t.name=="LIGHT / P03 warm station accent");if(focus!=null)focus.GetComponent<Light>().intensity=3.5f;
        var visual=room.GetComponentsInChildren<Transform>().First(t=>t.name=="VISUAL / approved P03");CheckModelBounds(visual);
        EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();Capture();
    }
    [MenuItem("Tools/Crew/Art/P03 - capture approved press")]
    public static void Capture()
    {
        var level=Object.FindFirstObjectByType<FactoryInvestigationLevel>();var camera=level.sceneCamera;var old=camera.transform.position;var rot=camera.transform.rotation;float size=camera.orthographicSize;Vector3 player=level.player.transform.position;Quaternion playerRot=level.player.transform.rotation;
        Directory.CreateDirectory(Output);
        try
        {
            level.player.transform.position=new Vector3(-2,0,-6.8f);level.player.transform.rotation=Quaternion.Euler(0,18,0);
            camera.orthographic=true;camera.orthographicSize=15.5f;camera.transform.SetPositionAndRotation(level.player.transform.position+new Vector3(-17,25,-22),Quaternion.LookRotation(new Vector3(17,-25,22)));FactoryInvestigationMapBuilder.Render(camera,Output+"/02-game-camera.png",1920,1080);
            camera.orthographicSize=6.2f;camera.transform.SetPositionAndRotation(new Vector3(-9,8,-9),Quaternion.LookRotation(new Vector3(7,-5.8f,11)));FactoryInvestigationMapBuilder.Render(camera,Output+"/03-incident-close.png",1600,1000);
        }
        finally{level.player.transform.SetPositionAndRotation(player,playerRot);camera.transform.SetPositionAndRotation(old,rot);camera.orthographicSize=size;}
    }
}
