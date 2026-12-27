using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Unity.AI.Navigation;
using Object = UnityEngine.Object;

public static class FactoryChapterOnePolishInstaller
{
    const string Models = "Assets/Art/ChapterOnePolish/Models";
    const string Prefabs = "Assets/Resources/ChapterOnePolish/Prefabs";
    const string Materials = "Assets/Art/ProductionHall/Materials";
    const string Nav = "Assets/Investigation/Navigation/FactoryReworkNavMesh.asset";
    private static readonly Dictionary<string,GameObject> Art = new Dictionary<string,GameObject>();
    private static int replacements;
    private static Dictionary<string,Material> Painted;

    [MenuItem("Tools/Crew/Art/Install Chapter One Final Polish")]
    private static void InstallMenu() => Debug.Log(Install());
    public static string Install()
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play mode before installation.");
        var scenePath = FactoryInvestigationMapBuilder.ReworkScene;
        if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().path != scenePath)
            EditorSceneManager.OpenScene(scenePath);
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        var level = Object.FindFirstObjectByType<FactoryInvestigationLevel>();
        if (level == null) throw new InvalidOperationException("Factory scene is missing.");
        Directory.CreateDirectory("Builds/ChapterOnePolish/Backup");
        Backup(scenePath, "FactoryRework.unity");
        Backup(Nav, "FactoryReworkNavMesh.asset");
        Painted=CreatePaintedMaterials();
        CreatePrefabs();
        replacements = 0;
        Transform Room(string id) => level.rooms.First(r => r.roomId == id).transform;
        void Change(string id, string name, string model) => Replace(Find(Room(id), name), model);
        Change("R01","01 / Personel kayıt masası","EntryDesk");
        Change("R01","02 / Kayıt dolabı","Locker");
        for(int i=1;i<=3;i++) Change("R01",$"Turnike {i:00}","Turnstile");
        var lockers=Room("R02");
        for(int i=1;i<=6;i++) Replace(Find(lockers,$"Dolap {i:00}"),"Locker");
        Change("R02","02 / Soyunma bankı A","CanteenBench");
        Change("R02","03 / Soyunma bankı B","CanteenBench");
        Remove(Find(lockers,"01 / Üniforma ve kayıt panosu"));
        for(int i=1;i<=3;i++)
        {
            Change("R03",$"Duş kabini {i:00}","ShowerFrame");
            Change("R03",$"Tuvalet {i:00}","Toilet");
            var table=Find(Room("R04"),$"Yemek masası {i:00} / banklar");
            Replace(Find(table,"Masa"),"CanteenTable"+i);
            Replace(Find(table,"Kuzey bankı"),"CanteenBench");
            Replace(Find(table,"Güney bankı"),"CanteenBench");
        }
        var sink=Find(Room("R03"),"El yıkama istasyonu");
        Replace(sink,"SinkStation");
        if(sink!=null) Marker(sink,"Ayna",new Vector3(0,2.4f,.53f));
        Change("R04","Erzak dolabı","OfficeCabinet");
        Change("R04","Servis tezgâhı","CanteenCounter");
        var samovar=Find(Room("R04"),"Semaver ve bardaklar");
        if(samovar!=null) { Replace(samovar,"Samovar",false); var model=Find(samovar,"VISUAL / Samovar"); if(model!=null)model.localPosition=Vector3.up*1.61f; }
        Change("R05","Müdür çalışma masası","OfficeDesk");
        Change("R05","Müdür sandalyesi","OfficeChair");
        Change("R05","Görüşme sandalyesi","OfficeChair");
        Change("R05","Duvar evrak rafı","WarehouseRack");
        Change("R05","Kilitli evrak dolabı","OfficeCabinet");
        Add(Room("R05"),"Dosya ve yazışma konsolu","ArchiveDesk",new Vector3(-36.8f,0,28.7f),0);
        Add(Room("R05"),"Yan evrak dolabı","OfficeCabinet",new Vector3(-32.9f,0,29.8f),0);
        for(int i=1;i<=4;i++) Change("R06",$"Kontrol konsolu {i:00}","ControlDesk");
        Change("R06","01 / Makine sicil masası","ControlDesk");
        Change("R06","02 / Karşılaştırma terminali","ControlDesk");
        for(int i=1;i<=3;i++) Change("R07",$"Arşiv rafı {i:00}","WarehouseRack");
        Change("R07","01 / Revizyon kayıt masası","ArchiveDesk");
        Change("R07","02 / Dosya karşılaştırma masası","ArchiveDesk");
        MoveReplace(Room("R08"),"Muayene yatağı 01 / perde","ExamBed",new Vector3(9.8f,0,27.8f),0);
        MoveReplace(Room("R08"),"Muayene yatağı 02 / perde","ExamBed",new Vector3(13.8f,0,27.8f),0);
        MoveReplace(Room("R08"),"Hemşire kayıt masası","NurseDesk",new Vector3(20.1f,0,24.4f),0);
        MoveReplace(Room("R08"),"Hemşire sandalyesi","NurseChair",new Vector3(18.85f,0,26.7f),0);
        Change("R08","İlaç ve malzeme dolabı","MedicineCabinet");
        for(int i=1;i<=3;i++)
        {
            Change("R09",$"Kalite kontrol tezgâhı {i:00}","LabDesk");
            Change("R09",$"Analiz konsolu {i:00}","BoilerPanel");
        }
        Change("R09","Numune kayıt rafı","WarehouseRack");
        for(int i=1;i<=4;i++)
        {
            Change("R10",$"Sevkiyat rafı {i:00}","WarehouseRack");
            Change("R10",$"Hazır sandık paleti {i:00}","PackedPallet");
        }
        MoveReplace(Room("R10"),"Sevkiyat kayıt tezgâhı","ShippingDesk",new Vector3(38.1f,0,1.0f),90);
        Add(Room("R10"),"Batı / sevkiyat bekleyen palet A","PackedPallet",new Vector3(26.3f,0,-26.5f),90);
        Add(Room("R10"),"Batı / sevkiyat bekleyen palet B","PackedPallet",new Vector3(26.3f,0,-19.2f),90);
        Add(Room("R10"),"Batı / sevkiyat bekleyen palet C","PackedPallet",new Vector3(26.3f,0,-13.2f),90);
        Add(Room("R10"),"Kuzey / yük bekleme rafı A","WarehouseRack",new Vector3(27.8f,0,2.4f),0);
        Add(Room("R10"),"Kuzey / yük bekleme rafı B","WarehouseRack",new Vector3(32.1f,0,2.4f),0);
        Change("R11","01 / WO-17 iş emri masası","OrderDesk");
        Change("R11","02 / Mekanik montaj tezgâhı","WorkshopBench");
        Change("R11","Takım rafı","ToolRack");
        Change("R11","Yedek parça dolabı","Locker");
        Change("R11","Bakım not panosu","Noticeboard");
        MoveReplace(Room("R12"),"01 / Buhar kazanı A","CompactBoiler",new Vector3(-1.6f,0,-28.4f),180);
        MoveReplace(Room("R12"),"02 / Buhar kazanı B","CompactBoiler",new Vector3(4.5f,0,-28.4f),180);
        Change("R12","03 / Vana ve basınç panosu","BoilerPanel");
        Remove(Find(Room("R12"),"04 / Ortak buhar hattı"));
        PolishFloor(level);
        UpgradeProduction(Room("R13"));
        PolishArchitecture(level);
        ConfigureMaterialLighting(level);
        var surface=level.GetComponent<NavMeshSurface>();
        var saved=AssetDatabase.LoadAssetAtPath<NavMeshData>(Nav);
        if(surface==null || saved==null) throw new InvalidOperationException("NavMesh surface/asset missing.");
        surface.RemoveData(); surface.navMeshData=null; surface.BuildNavMesh();
        var generated=surface.navMeshData;
        if(generated==null) throw new InvalidOperationException("NavMesh could not be baked.");
        surface.RemoveData(); EditorUtility.CopySerialized(generated,saved); surface.navMeshData=saved;
        surface.AddData(); Object.DestroyImmediate(generated); EditorUtility.SetDirty(saved); EditorUtility.SetDirty(surface);
        EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets();
        return $"Chapter One polish installed: {Art.Count} imported prefabs, {replacements} room replacements and additions. Navigation baked.";
    }

    [MenuItem("Tools/Crew/Art/Refresh Material Finish")]
    private static void RefreshMaterialFinishMenu()=>Debug.Log(RefreshMaterialFinish());

    public static string RefreshMaterialFinish()
    {
        if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play mode first.");
        var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if(scene.path!=FactoryInvestigationMapBuilder.ReworkScene)
            scene=EditorSceneManager.OpenScene(FactoryInvestigationMapBuilder.ReworkScene);
        var level=Object.FindFirstObjectByType<FactoryInvestigationLevel>();
        if(level==null)throw new InvalidOperationException("Factory level missing.");
        Painted=CreatePaintedMaterials();
        CreatePrefabs();
        PolishFloor(level);
        PolishArchitecture(level);
        ConfigureMaterialLighting(level);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        return $"Surface finish refreshed: {Painted.Count} material categories on {Art.Count} reusable prefabs. Floor zones and camera anti-aliasing installed.";
    }
    public static string RefreshGravePrefab()
    {
        if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play mode first.");
        Painted=Directory.GetFiles("Assets/Art/ChapterOnePolish/Materials","Painted_*.mat").Select(p=>AssetDatabase.LoadAssetAtPath<Material>(p.Replace(Path.DirectorySeparatorChar,'/'))).Where(m=>m!=null).ToDictionary(m=>m.name,m=>m);
        CreatePrefabs("MemorialGrave");
        AssetDatabase.SaveAssets();
        return "Upright engraved headstone prefab audited and saved.";
    }
    private static Dictionary<string,Material> CreatePaintedMaterials()
    {
        const string textures="Assets/Art/ChapterOnePolish/Textures";
        const string folder="Assets/Art/ChapterOnePolish/Materials";
        Directory.CreateDirectory(folder); AssetDatabase.Refresh();
        var library=new Dictionary<string,Material>();
        foreach(var file in Directory.GetFiles(textures,"*_Base.png"))
        {
            string name=Path.GetFileNameWithoutExtension(file).Replace("_Base","");
            string path=folder+"/Painted_"+name+".mat";
            var material=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(material==null)
            {
                material=new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material,path);
            }
            material.name=name;material.color=Color.white;
            string prefix=textures+"/"+name;
            material.SetTexture("_BaseMap",ImportTexture(prefix+"_Base.png",false,false));
            material.SetTexture("_BumpMap",ImportTexture(prefix+"_Normal.png",true,true));
            material.SetTexture("_MetallicGlossMap",ImportTexture(prefix+"_Metal.png",false,true));
            bool floor=IsFloorMaterial(name);
            bool matte=floor||name=="Concrete"||name=="Paper"||name=="Cardboard"||name=="Cork"||name.StartsWith("Fabric")||name=="Rubber";
            material.SetFloat("_BumpScale",floor?.12f:matte?.28f:.55f);
            material.SetFloat("_SpecularHighlights",matte?0f:1f);
            material.SetFloat("_EnvironmentReflections",matte?0f:1f);
            if(matte){material.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");material.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");}
            else {material.DisableKeyword("_SPECULARHIGHLIGHTS_OFF");material.DisableKeyword("_ENVIRONMENTREFLECTIONS_OFF");}
            Vector2 tile=name=="EntranceAsphalt"?Vector2.one:name=="ClinicalFloor"?new Vector2(8,6):floor?new Vector2(6,4.5f):Vector2.one;
            material.SetTextureScale("_BaseMap",tile);material.SetTextureScale("_BumpMap",tile);material.SetTextureScale("_MetallicGlossMap",tile);
            material.SetFloat("_Smoothness",1);
            material.SetFloat("_Metallic",1);
            material.EnableKeyword("_NORMALMAP");
            material.EnableKeyword("_METALLICSPECGLOSSMAP");
            EditorUtility.SetDirty(material);library[name]=material;
        }
        AssetDatabase.SaveAssets();
        return library;
    }
    private static bool IsFloorMaterial(string name)=>name=="FactoryFloor"||name=="ClinicalFloor"||name=="OfficeFloor"||name=="ServiceFloor"||name=="EntranceAsphalt";
    private static Texture2D ImportTexture(string path,bool normal,bool linear)
    {
        var importer=AssetImporter.GetAtPath(path) as TextureImporter;
        if(importer==null)throw new InvalidOperationException("Missing painted map "+path);
        var type=normal?TextureImporterType.NormalMap:TextureImporterType.Default;
        bool floor=IsFloorMaterial(Path.GetFileNameWithoutExtension(path).Replace("_Base","").Replace("_Normal","").Replace("_Metal",""));
        var compression=floor?TextureImporterCompression.Uncompressed:TextureImporterCompression.CompressedHQ;
        int anisotropy=floor?16:8;
        if(importer.textureType!=type||importer.sRGBTexture==linear||importer.wrapMode!=TextureWrapMode.Repeat||importer.anisoLevel!=anisotropy||importer.textureCompression!=compression||importer.mipmapFilter!=TextureImporterMipFilter.KaiserFilter)
        {
            importer.textureType=type;importer.sRGBTexture=!linear;importer.wrapMode=TextureWrapMode.Repeat;
            importer.mipmapEnabled=true;importer.mipmapFilter=TextureImporterMipFilter.KaiserFilter;
            importer.maxTextureSize=1024;importer.anisoLevel=anisotropy;importer.textureCompression=compression;
            importer.filterMode=FilterMode.Trilinear;importer.alphaIsTransparency=false;importer.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }
    private static void PolishFloor(FactoryInvestigationLevel level)
    {
        string[] surfaceNames={"FactoryFloor","ClinicalFloor","OfficeFloor","ServiceFloor"};
        const string surfacePath="Assets/Art/ChapterOnePolish/Materials/FactoryRework_SurfaceZones.asset";
        foreach(var filter in level.GetComponentsInChildren<MeshFilter>(true))
        {
            var source=filter.sharedMesh;
            if(source==null||source.name!="FactoryRework_Floor")continue;
            var renderer=filter.GetComponent<MeshRenderer>();if(renderer==null)continue;
            var vertices=source.vertices;
            var zones=new List<int>[surfaceNames.Length];for(int i=0;i<zones.Length;i++)zones[i]=new List<int>();
            for(int sub=0;sub<source.subMeshCount;sub++)
            {
                var indices=source.GetTriangles(sub);
                for(int i=0;i<indices.Length;i+=3)
                {
                    Vector3 center=filter.transform.TransformPoint((vertices[indices[i]]+vertices[indices[i+1]]+vertices[indices[i+2]])/3f);
                    var room=level.rooms.FirstOrDefault(r=>r!=null&&r.floor==0&&r.footprint.Contains(new Vector2(center.x,center.z)));
                    string id=room!=null?room.roomId:"";
                    int zone=id=="R03"||id=="R08"||id=="R09"?1:id=="R04"||id=="R05"?2:id=="R10"||id=="R11"||id=="R12"?3:0;
                    zones[zone].Add(indices[i]);zones[zone].Add(indices[i+1]);zones[zone].Add(indices[i+2]);
                }
            }
            var result=Object.Instantiate(source);result.name="FactoryRework_Floor";result.subMeshCount=zones.Length;
            for(int i=0;i<zones.Length;i++)result.SetTriangles(zones[i],i);
            result.RecalculateBounds();
            var stored=AssetDatabase.LoadAssetAtPath<Mesh>(surfacePath);
            if(stored==null){AssetDatabase.CreateAsset(result,surfacePath);stored=result;}
            else {EditorUtility.CopySerialized(result,stored);Object.DestroyImmediate(result);}
            filter.sharedMesh=stored;renderer.sharedMaterials=surfaceNames.Select(n=>Painted[n]).ToArray();
            EditorUtility.SetDirty(stored);EditorUtility.SetDirty(filter);EditorUtility.SetDirty(renderer);
        }
    }

    private static void ConfigureMaterialLighting(FactoryInvestigationLevel level)
    {
        var camera=level.sceneCamera;
        if(camera!=null)
        {
            var data=camera.GetUniversalAdditionalCameraData();
            data.antialiasing=AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            data.antialiasingQuality=AntialiasingQuality.High;
            camera.allowMSAA=true;EditorUtility.SetDirty(camera);EditorUtility.SetDirty(data);
        }
        var pipeline=AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/PC_RPAsset.asset");
        if(pipeline!=null){pipeline.renderScale=1.12f;pipeline.msaaSampleCount=4;EditorUtility.SetDirty(pipeline);}
        // Soft, broad overhead reflection reveals steel without turning anything into a mirror.
        const string path="Assets/Art/ChapterOnePolish/Materials/FactorySoftReflection.asset";
        var cube=AssetDatabase.LoadAssetAtPath<Cubemap>(path);
        if(cube==null)
        {
            const int size=64;
            cube=new Cubemap(size,TextureFormat.RGBAHalf,true){name="Factory overhead soft reflection",filterMode=FilterMode.Trilinear};
            var pixels=new Color[size*size];
            foreach(CubemapFace face in new[]{CubemapFace.PositiveX,CubemapFace.NegativeX,CubemapFace.PositiveY,CubemapFace.NegativeY,CubemapFace.PositiveZ,CubemapFace.NegativeZ})
            {
                for(int y=0;y<size;y++)for(int x=0;x<size;x++)
                {
                    float u=2*(x+.5f)/size-1,v=2*(y+.5f)/size-1;
                    Vector3 direction=face switch
                    {
                        CubemapFace.PositiveX=>new Vector3(1,-v,-u),CubemapFace.NegativeX=>new Vector3(-1,-v,u),
                        CubemapFace.PositiveY=>new Vector3(u,1,v),CubemapFace.NegativeY=>new Vector3(u,-1,-v),
                        CubemapFace.PositiveZ=>new Vector3(u,-v,1),_=>new Vector3(-u,-v,-1)
                    };
                    direction.Normalize();
                    Color ambient=Color.Lerp(new Color(.025f,.031f,.03f),new Color(.12f,.14f,.14f),Mathf.Clamp01(direction.y*.6f+.4f));
                    float key=Mathf.Pow(Mathf.Clamp01(Vector3.Dot(direction,new Vector3(-.25f,.88f,-.4f).normalized)),30);
                    float fill=Mathf.Pow(Mathf.Clamp01(Vector3.Dot(direction,new Vector3(.55f,.6f,.3f).normalized)),14);
                    pixels[y*size+x]=ambient+new Color(.77f,.68f,.53f)*key+new Color(.3f,.40f,.48f)*fill;
                    pixels[y*size+x].a=1;
                }
                cube.SetPixels(pixels,face);
            }
            cube.Apply(true,false);AssetDatabase.CreateAsset(cube,path);
        }
        RenderSettings.defaultReflectionMode=DefaultReflectionMode.Custom;
        RenderSettings.customReflectionTexture=cube;
        RenderSettings.reflectionIntensity=.56f;
    }
    // Keep the production hall's authored station roots, collision and hero press.
    private static void UpgradeProduction(Transform room)
    {
        var flow=Find(room,"MATERIAL FLOW / receiving to dispatch");
        var incident=Find(room,"INCIDENT / tape and evidence station");
        if(flow==null||incident==null)return;
        var machines=flow.Cast<Transform>().Where(t=>t.name=="Industrial lathe"||t.name=="P-02 / CUT SAW"||t.name=="P-04 / GEARED LATHE").OrderBy(t=>t.position.x).ToArray();
        if(machines.Length==2)
        {
            ProductionVisual(machines[0],"P02_CutSaw",Vector3.one);
            machines[0].name="P-02 / CUT SAW";
            ProductionVisual(machines[1],"P04_Lathe",Vector3.one);
            machines[1].name="P-04 / GEARED LATHE";
        }
        foreach(var crate in flow.Cast<Transform>().Where(t=>t.name=="Old timber crate assembly").ToArray())
        {
            var collider=crate.GetComponentInChildren<BoxCollider>();
            float width=collider!=null?collider.bounds.size.x:1.8f;
            ProductionVisual(crate,"TimberCrate",Vector3.one*width);
        }
        foreach(var table in flow.Cast<Transform>().Where(t=>t.name=="Work table"||t.name=="Document desk").ToArray())
            ProductionVisual(table,table.name=="Document desk"?"OrderDesk":"WorkshopBench",Vector3.one);
        var evidence=Find(incident,"Document desk");
        if(evidence!=null)ProductionVisual(evidence,"OrderDesk",Vector3.one);
        var stock=Find(flow,"Steel stock / billets");
        if(stock!=null)ProductionVisual(stock,"SteelStockPallet",Vector3.one);
        // Crane remains physically identical; use the detailed art only if it fits its existing origin.
    }

    private static void ProductionVisual(Transform root,string name,Vector3 scale)
    {
        var existing=root.Cast<Transform>().FirstOrDefault(t=>t.name=="VISUAL / "+name);
        if(existing!=null)Object.DestroyImmediate(existing.gameObject);
        GameObject prefab;
        if(!Art.TryGetValue(name,out prefab))
            prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/ProductionHall/Prefabs/"+name+".prefab");
        if(prefab==null)return;
        foreach(var part in root.GetComponentsInChildren<MeshRenderer>(true))
            if(part.GetComponentInParent<InvestigationSpot>()==null)Object.DestroyImmediate(part);
        var go=(GameObject)PrefabUtility.InstantiatePrefab(prefab);
        go.name="VISUAL / "+name;go.transform.SetParent(root,false);
        var originalScale=root.lossyScale;
        go.transform.localScale=new Vector3(scale.x/originalScale.x,scale.y/originalScale.y,scale.z/originalScale.z);
        foreach(var child in go.GetComponentsInChildren<Transform>(true))child.gameObject.layer=root.gameObject.layer;
        foreach(var renderer in go.GetComponentsInChildren<Renderer>(true))
        {
            var mats=renderer.sharedMaterials;
            for(int i=0;i<mats.Length;i++)
                if(mats[i]!=null&&Painted.TryGetValue(mats[i].name,out var painted))mats[i]=painted;
            renderer.sharedMaterials=mats;
        }
        replacements++;
    }
    private static void PolishArchitecture(FactoryInvestigationLevel level)
    {
        var aliases=new Dictionary<string,string>
        {
            {"WornBrick","FactoryWall"},{"BlackenedSteel","DarkSteel"},{"FactoryGreen","EnamelGreen"},
            {"OldTimber","Timber"},{"CoolMonitor","Blue"},{"WindowBlue","WindowGlass"},
            {"AgedPaper","Paper"},{"Brass","SafetyOchre"},{"OxideRed","Red"},{"FadedFabric","Leather"}
        };
        foreach(var renderer in level.GetComponentsInChildren<MeshRenderer>(true))
        {
            if(renderer.GetComponentInParent<InvestigationNpcIdentity>()!=null||
                renderer.GetComponentInParent<GoatWorkerVisualMotion>()!=null)continue;
            var mats=renderer.sharedMaterials;bool changed=false;
            for(int i=0;i<mats.Length;i++)
            {
                if(mats[i]!=null&&aliases.TryGetValue(mats[i].name,out var target)&&Painted.TryGetValue(target,out var art))
                {mats[i]=art;changed=true;}
            }
            if(changed){renderer.sharedMaterials=mats;EditorUtility.SetDirty(renderer);}
        }
    }
    static void Backup(string source,string filename)
    {
        string destination="Builds/ChapterOnePolish/Backup/"+filename;
        if(!File.Exists(destination)) File.Copy(source,destination);
    }

    static void CreatePrefabs(string onlyModel=null)
    {
        Directory.CreateDirectory(Prefabs);
        AssetDatabase.Refresh();
        Art.Clear();
        var materialLibrary=Painted;
        float frontCorrection=AuditFrontCorrection();
        foreach(string file in Directory.GetFiles(Models,"*.fbx"))
        {
            string path=file.Replace('\\','/'), name=Path.GetFileNameWithoutExtension(file);
            if(onlyModel!=null&&name!=onlyModel)continue;
            if(name=="MemorialCoat"&&AssetImporter.GetAtPath(path) is ModelImporter garmentImporter&&!garmentImporter.isReadable){garmentImporter.isReadable=true;garmentImporter.SaveAndReimport();}
            var source=AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if(source==null) throw new InvalidOperationException("Missing imported FBX: "+path);
            var root=new GameObject(name);
            try
            {
                var visual=(GameObject)PrefabUtility.InstantiatePrefab(source);
                visual.transform.SetParent(root.transform,false);
                if(name=="MemorialGrave"||name=="MemorialCoat") visual.transform.localRotation=Quaternion.Euler(0,frontCorrection,0)*visual.transform.localRotation;
                else if((!name.StartsWith("Memorial")&&!name.StartsWith("Puzzle"))||name=="MemorialTrail") visual.transform.localRotation=Quaternion.Euler(0,frontCorrection,0);
                foreach(var renderer in visual.GetComponentsInChildren<Renderer>(true))
                {
                    var assigned=renderer.sharedMaterials;
                    for(int i=0;i<assigned.Length;i++)
                    {
                        string imported=assigned[i]!=null?assigned[i].name:"";
                        var material=materialLibrary.FirstOrDefault(pair=>imported.Equals(pair.Key,StringComparison.OrdinalIgnoreCase)||imported.StartsWith(pair.Key+".",StringComparison.OrdinalIgnoreCase)).Value;
                        if(material==null)material=materialLibrary.FirstOrDefault(pair=>renderer.name.EndsWith("_"+pair.Key,StringComparison.OrdinalIgnoreCase)).Value;
                        assigned[i]=material!=null?material:materialLibrary["DarkSteel"];
                    }
                    renderer.sharedMaterials=assigned;
                    renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.On;
                    renderer.receiveShadows=true;
                }
                if(name=="MemorialGrave")
                {
                    var renderers=visual.GetComponentsInChildren<Renderer>(true);var bounds=renderers[0].bounds;
                    foreach(var renderer in renderers)bounds.Encapsulate(renderer.bounds);
                    if(bounds.size.y<1.2f||bounds.size.y<bounds.size.z)throw new InvalidOperationException("Headstone orientation invalid: "+bounds.size);
                    if(Mathf.Abs(bounds.min.y)>.03f)visual.transform.position+=Vector3.up*(root.transform.position.y-bounds.min.y);
                    Debug.Log("Upright memorial headstone verified: "+bounds.size);
                }
                Art[name]=PrefabUtility.SaveAsPrefabAsset(root,Prefabs+"/"+name+".prefab");
            }
            finally { Object.DestroyImmediate(root); }
        }
        AssetDatabase.SaveAssets();
    }
    private static float AuditFrontCorrection()
    {
        var asset=AssetDatabase.LoadAssetAtPath<GameObject>(Models+"/Locker.fbx");
        if(asset==null)throw new InvalidOperationException("Missing locker model for orientation calibration.");
        var sample=(GameObject)PrefabUtility.InstantiatePrefab(asset);
        try
        {
            var handle=sample.GetComponentsInChildren<Renderer>(true).FirstOrDefault(r=>r.name.EndsWith("_BareSteel"));
            if(handle==null)throw new InvalidOperationException("Locker handle mesh missing: cannot calibrate authored front.");
            float z=sample.transform.InverseTransformPoint(handle.bounds.center).z;
            float correction=z>0?180f:0f;
            Debug.Log($"Chapter One art front audit: handle local Z={z:0.000}, furniture correction={correction}");
            return correction;
        }
        finally{Object.DestroyImmediate(sample);}
    }
    static Transform Find(Transform root,string name) => root==null?null:root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t=>t.name==name);
    static void Remove(Transform root)
    {
        if(root!=null && root.GetComponentInChildren<InvestigationSpot>(true)==null) Object.DestroyImmediate(root.gameObject);
    }
    static void Marker(Transform parent,string name,Vector3 position)
    {
        var marker=new GameObject(name).transform; marker.SetParent(parent,false); marker.localPosition=position;
    }
    static void MoveReplace(Transform room,string name,string model,Vector3 position,float yaw)
    {
        var root=Find(room,name);
        if(root==null) { Add(room,name,model,position,yaw); return; }
        root.SetPositionAndRotation(position,Quaternion.Euler(0,yaw,0)); Replace(root,model);
    }
    static void Add(Transform room,string name,string model,Vector3 position,float yaw)
    {
        var group=room.Find("01 / MOBİLYA")??room;
        var root=Find(group,name);
        if(root==null) { root=new GameObject(name).transform; root.SetParent(group,false); }
        root.gameObject.layer=room.gameObject.layer;
        root.SetPositionAndRotation(position,Quaternion.Euler(0,yaw,0)); Replace(root,model);
    }
    static void Replace(Transform root,string model,bool collision=true)
    {
        if(root==null) { Debug.LogWarning("Chapter polish: missing room prop for "+model); return; }
        if(!Art.TryGetValue(model,out var prefab)||prefab==null) throw new InvalidOperationException("Missing prefab: "+model);
        foreach(var child in root.Cast<Transform>().ToArray())
            if(child.GetComponentInChildren<InvestigationSpot>(true)==null) Object.DestroyImmediate(child.gameObject);
        foreach(var c in root.GetComponents<Collider>()) Object.DestroyImmediate(c);
        var art=(GameObject)PrefabUtility.InstantiatePrefab(prefab);
        art.name="VISUAL / "+model; art.transform.SetParent(root,false);
        foreach(var t in art.GetComponentsInChildren<Transform>(true)) t.gameObject.layer=root.gameObject.layer;
        var bounds=new Bounds(); bool hasBounds=false;
        foreach(var r in art.GetComponentsInChildren<Renderer>())
        {
            Bounds world=r.bounds;
            for(int i=0;i<8;i++)
            {
                var p=root.InverseTransformPoint(world.center+Vector3.Scale(world.extents,new Vector3((i&1)==0?-1:1,(i&2)==0?-1:1,(i&4)==0?-1:1)));
                if(!hasBounds){bounds=new Bounds(p,Vector3.zero);hasBounds=true;}else bounds.Encapsulate(p);
            }
        }
        if(hasBounds&&collision)
        {
            var collisionRoot=new GameObject("COLLISION / footprint");collisionRoot.layer=root.gameObject.layer;collisionRoot.transform.SetParent(root,false);
            var collider=collisionRoot.AddComponent<BoxCollider>();
            collider.center=bounds.center; collider.size=bounds.size;
            var modifier=root.GetComponent<NavMeshModifier>()??root.gameObject.AddComponent<NavMeshModifier>();
            modifier.overrideArea=true; modifier.area=NavMesh.GetAreaFromName("Not Walkable");
        }
        replacements++;
    }
}
