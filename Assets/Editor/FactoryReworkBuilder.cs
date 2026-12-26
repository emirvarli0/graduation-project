using System;
using System.IO;
using System.Linq;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;

public static partial class FactoryInvestigationMapBuilder
{
    public const string ReworkScene = "Assets/Scenes/FactoryRework.unity";
    public const string ReworkOutput = "Builds/FactoryRework";
    private const string ReworkNav = AssetRoot + "/Navigation/FactoryReworkNavMesh.asset";
    private static FactoryMaintenanceInvestigation mission;
    private static Material safetyYellow, cautionBlack, warningRed, runningGreen;
    private static Transform reworkHall;

    [MenuItem("Tools/Crew/Vize/Build Sessizliğin Çarkları Rework")]
    public static void BuildRework()
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play mode first.");
        if (EditorSceneManager.GetActiveScene().isDirty) throw new InvalidOperationException("Save the active scene first.");
        // This is a generated mission scene, separate from the earlier approved open-hall experiment.
        EnsureFolder(AssetRoot + "/Navigation"); CreatePalette();
        safetyYellow = Mat("Rework_SafetyYellow", new Color(.94f,.67f,.12f), .05f,.25f);
        cautionBlack = Mat("Rework_CautionBlack", new Color(.10f,.12f,.12f),.1f,.15f);
        warningRed = Mat("Rework_StoppedRed",new Color(.85f,.13f,.08f),0,.4f,1f);
        runningGreen = Mat("Rework_TestGreen",new Color(.18f,.87f,.40f),0,.4f,1.3f);
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        rooms.Clear(); stairs.Clear();
        root=new GameObject("SESSİZLİĞİN ÇARKLARI / FACTORY MISSION").transform;
        level=root.gameObject.AddComponent<FactoryInvestigationLevel>(); level.openHallLayout=true; level.authoredMapBounds=new Rect(-36,-27,72,54);
        mission=root.gameObject.AddComponent<FactoryMaintenanceInvestigation>(); level.maintenanceInvestigation=mission; mission.level=level;
        level.floorRoots=new[] { Group(root,"00 / reserved",Vector3.zero), Group(root,"01 / ÜRETİM KATI",Vector3.zero), Group(root,"02 / TEKNİK DENETİM GİRİŞİ",Vector3.zero) };
        level.floorRoots[0].gameObject.layer=8; level.floorRoots[1].gameObject.layer=9; level.floorRoots[2].gameObject.layer=10;
        reworkHall=level.floorRoots[1];
        var shell=Group(reworkHall,"MİMARİ / dış kabuk ve zemin",Vector3.zero);
        Walkable(shell,"Continuous factory slab",new Vector3(0,-.3f,0),new Vector3(72,.6f,54),concrete);
        ReworkWall(shell,new Vector3(0,0,27),new Vector3(72,1,.35f),false);
        ReworkWall(shell,new Vector3(0,0,-27),new Vector3(72,1,.35f),true);
        ReworkWall(shell,new Vector3(-36,0,0),new Vector3(.35f,1,54),true);
        ReworkWall(shell,new Vector3(36,0,0),new Vector3(.35f,1,54),false);
        for(int x=-32;x<=32;x+=8) Window(shell,new Vector3(x,3.2f,26.78f));

        var entry=ReworkZone("R01","Personel girişi ve turnikeler",new Rect(-36,-27,13,10));
        var worker=ReworkZone("R02","Soyunma odası",new Rect(-36,-17,13,12));
        var wash=ReworkZone("R03","Duş ve tuvalet",new Rect(-36,-5,13,8));
        var canteen=ReworkZone("R04","Yemekhane ve mola",new Rect(-36,3,13,12));
        var admin=ReworkZone("R05","İdari ofisler / müdüriyet",new Rect(-36,15,13,12));
        var control=ReworkZone("R06","Kontrol ve güvenlik",new Rect(-23,15,15,12));
        var archive=ReworkZone("R07","Arşiv ve dosya odası",new Rect(-8,15,15,12));
        var medic=ReworkZone("R08","Revir",new Rect(7,15,16,12));
        var lab=ReworkZone("R09","Laboratuvar ve kalite kontrol",new Rect(23,4,13,23));
        var shipping=ReworkZone("R10","Depo ve sevkiyat",new Rect(23,-27,13,31));
        var maintenance=ReworkZone("R11","Bakım atölyesi",new Rect(-18,-27,13,12));
        var boiler=ReworkZone("R12","Kazan dairesi",new Rect(-5,-27,13,12));
        var production=ReworkZone("R13","Ana üretim holü",new Rect(-23,-15,46,30));
        var stairZone=ReworkZone("R14","Teknik kat geçişi",new Rect(8,-27,15,12));
        // Shared boundaries are authored once. The washroom has exactly one door through the locker room.
        var partitions=Group(reworkHall,"MİMARİ / iç bölmeler ve kapılar",Vector3.zero);
        Horizontal(partitions,-36,-23,-17,-30,"SOYUNMA",3.5f);
        Horizontal(partitions,-36,-23,-5,-32,"DUŞ / WC",3.2f);
        Horizontal(partitions,-36,-23,3,null,null);
        Horizontal(partitions,-36,-23,15,null,null);
        Vertical(partitions,-23,-27,-17,-22,"PERSONEL GİRİŞİ",3.5f);
        Vertical(partitions,-23,-17,-5,-11,"SOYUNMA",3.5f);
        Vertical(partitions,-23,-5,3,null,null);
        Vertical(partitions,-23,3,15,9,"YEMEKHANE",3.5f);
        Vertical(partitions,-23,15,27,20,"MÜDÜRİYET",3.5f);
        Horizontal(partitions,-23,-8,15,-16,"KONTROL",3.5f);
        Horizontal(partitions,-8,7,15,-.5f,"ARŞİV",3.5f);
        Horizontal(partitions,7,23,15,15,"REVİR",3.5f);
        Vertical(partitions,-8,15,27,null,null);
        Vertical(partitions,7,15,27,null,null);
        Vertical(partitions,23,15,27,null,null);
        Vertical(partitions,23,4,15,9,"KALİTE",3.5f);
        Vertical(partitions,23,-15,4,-7,"SEVKİYAT",4f);
        Vertical(partitions,23,-27,-15,null,null);
        Horizontal(partitions,23,36,4,null,null);
        Horizontal(partitions,-18,-5,-15,-11.5f,"BAKIM",3.6f);
        Horizontal(partitions,-5,8,-15,1.5f,"KAZAN",3.5f);
        Vertical(partitions,-18,-27,-15,null,null);
        Vertical(partitions,-5,-27,-15,null,null);

        // Personel, sanitary and social furniture faces the corresponding approach aisles.
        var e=Decor(entry); Desk(e,new Vector3(-33,0,-24),true);
        Box(e,"Personnel entry double door / visual",new Vector3(-30,1.42f,-26.78f),new Vector3(3.7f,2.84f,.16f),steel,false);
        Text(e,"PERSONEL GİRİŞİ",new Vector3(-30,3.25f,-26.64f),.20f,new Color(.94f,.78f,.5f),Quaternion.Euler(0,180,0));
        for(int i=0;i<3;i++)
        {
            float x=-33+i*3; Box(e,"Turnstile pedestal",new Vector3(x, .65f,-20),new Vector3(.55f,1.3f,.55f),steel);
            Box(e,"Turnstile arm",new Vector3(x+.55f,1.06f,-20),new Vector3(1.1f,.08f,.08f),brass,false);
        }
        for(int i=0;i<6;i++) Cabinet(Decor(worker),new Vector3(-35+(i%2)*2f,0,-15.2f+(i/2)*3),false);
        Bench(Decor(worker),new Vector3(-29.5f,0,-12.5f)); Bench(Decor(worker),new Vector3(-29.5f,0,-8.5f));
        Witness(worker,"Vardiya işçisi",new Vector3(-26.5f,0,-9),"",null,null); SetWitnessAction(worker,FactoryMaintenanceInvestigation.Action.Worker);
        var w=Decor(wash);
        for(int i=0;i<3;i++)
        {
            float x=-34+i*3.6f; Box(w,"Shower tray",new Vector3(x,.12f,1.3f),new Vector3(2.5f,.24f,2.5f),officeFloor);
            Box(w,"Shower divider",new Vector3(x-1.35f,1.2f,1.3f),new Vector3(.12f,2.4f,2.5f),steel,false);
            Cylinder(w,"Shower pipe",new Vector3(x,1.75f,2.7f),new Vector3(.1f,.8f,.1f),brass);
            Cylinder(w,"Toilet pedestal",new Vector3(x,.5f,-3.1f),new Vector3(.8f,.5f,1f),paper,true);
            Box(w,"Toilet cistern",new Vector3(x,1.1f,-4.2f),new Vector3(.7f,.6f,.6f),paper);
        }
        Desk(w,new Vector3(-24.3f,0,-1),false);
        var c=Decor(canteen);
        foreach(float x in new[]{-32f,-27f}) foreach(float z in new[]{6f,11f}) { Desk(c,new Vector3(x,0,z),false); Bench(c,new Vector3(x,0,z+1.6f)); }
        Box(c,"Serving bar",new Vector3(-34.6f,1,9),new Vector3(1.4f,2,8),steel); Cabinet(c,new Vector3(-26,0,13.4f),false);
        var a=Decor(admin); Desk(a,new Vector3(-31,0,23.7f),true); Chair(a,new Vector3(-31,0,25.2f)); Shelf(a,new Vector3(-34,0,18),4); Cabinet(a,new Vector3(-25.5f,0,25.4f),true);
        Witness(admin,"Vardiya sorumlusu",new Vector3(-28,0,21),"",null,null); SetWitnessAction(admin,FactoryMaintenanceInvestigation.Action.Supervisor);
        var ctrl=Decor(control);
        for(int i=0;i<4;i++) Monitor(ctrl,new Vector3(-21+i*3.5f,0,25));
        Desk(ctrl,new Vector3(-19,0,20),true); Desk(ctrl,new Vector3(-12,0,20),true); Chair(ctrl,new Vector3(-15,0,23));
        MissionSpot(control,"Makine sicili",FactoryMaintenanceInvestigation.Action.Registry,new Vector3(-19,1.55f,20),new Vector3(-19,0,17.8f),"Makine sicili: P-02 kesim / DS-29. P-03 pres / DS-18. P-04 torna / DS-52. P-03 için olay öncesi takılı parça DS-18.","machine-register");
        MissionSpot(control,"İstasyon karşılaştırma terminali",FactoryMaintenanceInvestigation.Action.StationMatch,new Vector3(-12,1.55f,20),new Vector3(-12,0,17.8f),"Sahadaki seri numarasını makine siciliyle eşleştir.");
        var ar=Decor(archive); foreach(float x in new[]{-5f,0f,5f}) Shelf(ar,new Vector3(x,0,25),4);
        Desk(ar,new Vector3(-4,0,20),true); Desk(ar,new Vector3(3,0,20),true);
        MissionSpot(archive,"Revizyon defteri",FactoryMaintenanceInvestigation.Action.Archive,new Vector3(-4,1.55f,20),new Vector3(-4,0,17.8f),"21.45: P-03 rutin kontrol, Bakım A-04.\n\n22.26: P-03 parça değişimi, Teknik denetim B-17.\n\n22.40: P-04 yağlama, Bakım A-08.","revision-log");
        MissionSpot(archive,"Revizyon karşılaştırması",FactoryMaintenanceInvestigation.Action.ArchiveMatch,new Vector3(3,1.55f,20),new Vector3(3,0,17.8f),"Olay saatiyle revizyon kayıtlarını karşılaştır.");
        var med=Decor(medic); Bed(med,new Vector3(10.5f,0,23)); Bed(med,new Vector3(16,0,23)); Desk(med,new Vector3(20.5f,0,20),true); Cabinet(med,new Vector3(21,0,25.5f),true);
        var l=Decor(lab); foreach(float z in new[]{8f,15f,22f}) { Desk(l,new Vector3(31,0,z),true); Monitor(l,new Vector3(34,0,z)); } Shelf(l,new Vector3(26,0,25),4);
        var sh=Decor(shipping); for(int i=0;i<4;i++){ Shelf(sh,new Vector3(34,0,-23+i*6),4); Crate(sh,new Vector3(31,0,-23+i*6),2f); }
        Desk(sh,new Vector3(27,0,-7),true); Box(sh,"Loading shutter",new Vector3(30,2.1f,-26.65f),new Vector3(7,4.2f,.15f),steel,false);
        var m=Decor(maintenance); Desk(m,new Vector3(-15,0,-23.8f),true); Desk(m,new Vector3(-8,0,-23.8f),false); Shelf(m,new Vector3(-16,0,-26),4); Cabinet(m,new Vector3(-6,0,-25),false); Noticeboard(m,new Vector3(-9,2.5f,-26.65f));
        Witness(maintenance,"Teknisyen",new Vector3(-9,0,-19),"İş emri WO-17. P-03'te parça sıkışması var. Formda yeni parça DS-47 takıldığı yazıyor. Olay yerindeki istasyonu kontrol et.",null,null);
        var tech=maintenance.GetComponentsInChildren<InvestigationSpot>().First(s=>s.kind==InvestigationSpot.SpotKind.Witness); tech.maintenanceAction=FactoryMaintenanceInvestigation.Action.WorkOrder; tech.evidenceId="work-order";
        MissionSpot(maintenance,"Vardiya iş emri WO-17",FactoryMaintenanceInvestigation.Action.WorkOrder,new Vector3(-15,1.55f,-23.8f),new Vector3(-15,0,-21.5f),"WO-17 / vardiya görevi. P-03 pres hattı durmuş; sebep parça sıkışması. Formda DS-18'in DS-47 ile değiştirildiği yazıyor. Olay yerindeki gerçek seri numarasını kontrol et.","work-order");
        var b=Decor(boiler); Boiler(b,new Vector3(-1,0,-23.3f)); Boiler(b,new Vector3(4.8f,0,-23.3f)); Panel(b,new Vector3(6,0,-18));

        BuildReworkProduction(production);
        BuildReworkStair(stairZone);
        foreach(var room in rooms.Where(r=>r.floor==0 && r.roomId!="R13"))
        {
            Rect bounds=room.footprint; var lp=Group(room.transform,"LIGHTING",Vector3.zero);
            Lamp(lp,new Vector3(bounds.center.x,4.3f,bounds.center.y),new Color(1,.77f,.5f),5.2f,15f);
            Text(room.transform,room.displayName.ToUpperInvariant(),new Vector3(bounds.center.x,.04f,bounds.center.y),.25f,new Color(.82f,.76f,.59f),Quaternion.Euler(90,0,0));
        }
        level.rooms=rooms.ToArray();level.stairs=stairs.ToArray();
        CreateCameraAndAtmosphere(); CreatePlayer(); level.player.transform.position=new Vector3(-30,0,-25);
        level.player.transform.rotation=Quaternion.Euler(0,30,0);
        var system=Group(root,"UI / inventory and portrait dialogue",Vector3.zero).gameObject.AddComponent<FactoryAdventureSystem>(); system.investigationOnly=true; mission.inventory=system;
        level.ApplyFloor(0); level.previewFloor=0; level.sceneCamera.transform.position=level.player.transform.position+new Vector3(-17,25,-22);
        var surface=root.gameObject.AddComponent<NavMeshSurface>(); surface.collectObjects=CollectObjects.Children;surface.useGeometry=NavMeshCollectGeometry.PhysicsColliders;surface.layerMask=(1<<9)|(1<<10)|(1<<11);surface.overrideVoxelSize=true;surface.voxelSize=.12f;
        Physics.SyncTransforms(); surface.BuildNavMesh(); var saved=AssetDatabase.LoadAssetAtPath<NavMeshData>(ReworkNav);
        if(saved==null) AssetDatabase.CreateAsset(surface.navMeshData,ReworkNav);
        else { var generated=surface.navMeshData;surface.RemoveData();EditorUtility.CopySerialized(generated,saved);surface.navMeshData=saved;surface.AddData();Object.DestroyImmediate(generated);EditorUtility.SetDirty(saved); }
        EditorUtility.SetDirty(surface);EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene,ReworkScene);AssetDatabase.SaveAssets();
        var buildScenes=EditorBuildSettings.scenes.Where(s=>s.path!=ReworkScene).ToList();buildScenes.Insert(0,new EditorBuildSettingsScene(ReworkScene,true));EditorBuildSettings.scenes=buildScenes.ToArray();
        RebuildPeripheralRooms();
        ValidateRework(); CaptureRework();
    }

    private static InvestigationRoom ReworkZone(string id,string name,Rect bounds,int floor=0)
    {
        var r=Group(level.floorRoots[floor+1],id+" / "+name,Vector3.zero).gameObject.AddComponent<InvestigationRoom>();
        r.roomId=id;r.displayName=name;r.floor=floor;r.footprint=bounds;r.puzzleAnchors=Array.Empty<Transform>();r.characterAnchors=Array.Empty<Transform>();rooms.Add(r);return r;
    }
    private static Transform Decor(InvestigationRoom r)
    {
        var existing=r.transform.Find("ASSETS / mobilya ve ekipman"); return existing!=null?existing:Group(r.transform,"ASSETS / mobilya ve ekipman",Vector3.zero);
    }
    private static void ReworkWall(Transform p,Vector3 at,Vector3 size,bool cutaway)
    {
        int before=p.childCount;Wall(p,"Wall",at,size,cutaway);
        if(cutaway) p.GetChild(before).gameObject.AddComponent<InvestigationClickThrough>();
    }
    private static void Horizontal(Transform p,float min,float max,float z,float? door,string label,float width=3.5f)
    {
        if(!door.HasValue){ ReworkWall(p,new Vector3((min+max)/2,0,z),new Vector3(max-min,1,.3f),true); return; }
        float lo=door.Value-width/2,hi=door.Value+width/2;
        if(lo>min) ReworkWall(p,new Vector3((min+lo)/2,0,z),new Vector3(lo-min,1,.3f),true);
        if(hi<max) ReworkWall(p,new Vector3((hi+max)/2,0,z),new Vector3(max-hi,1,.3f),true);
        DoorCue(p,new Vector3(door.Value,0,z),false,width,label);
    }
    private static void Vertical(Transform p,float x,float min,float max,float? door,string label,float width=3.5f)
    {
        if(!door.HasValue){ ReworkWall(p,new Vector3(x,0,(min+max)/2),new Vector3(.3f,1,max-min),true);return; }
        float lo=door.Value-width/2,hi=door.Value+width/2;
        if(lo>min) ReworkWall(p,new Vector3(x,0,(min+lo)/2),new Vector3(.3f,1,lo-min),true);
        if(hi<max) ReworkWall(p,new Vector3(x,0,(hi+max)/2),new Vector3(.3f,1,max-hi),true);
        DoorCue(p,new Vector3(x,0,door.Value),true,width,label);
    }
    private static void DoorCue(Transform parent,Vector3 at,bool turned,float width,string label)
    {
        var door=Group(parent,"DOOR / "+label,at); if(turned)door.localRotation=Quaternion.Euler(0,90,0);
        foreach(float x in new[]{-width/2,width/2}) Box(door,"Steel jamb",new Vector3(x,1.45f,0),new Vector3(.18f,2.9f,.28f),steel,false);
        Box(door,"Threshold stripe",new Vector3(0,.025f,0),new Vector3(width,.025f,.32f),safetyYellow,false);
        Box(door,"Lintel / department sign",new Vector3(0,3.2f,0),new Vector3(width+.4f,.45f,.18f),dark,false);
        Text(door,label,new Vector3(0,3.2f,-.12f),.15f,new Color(.98f,.86f,.58f),Quaternion.identity);
    }
    private static void SetWitnessAction(InvestigationRoom r,FactoryMaintenanceInvestigation.Action action)
    { r.GetComponentsInChildren<InvestigationSpot>().First(s=>s.kind==InvestigationSpot.SpotKind.Witness).maintenanceAction=action; }
    private static InvestigationSpot MissionSpot(InvestigationRoom r,string title,FactoryMaintenanceInvestigation.Action action,Vector3 at,Vector3 approach,string description,string id=null,Vector3? hitSize=null)
    {
        var container=r.transform.Find("INTERACTIONS / deliller ve görevler"); if(container==null) container=Group(r.transform,"INTERACTIONS / deliller ve görevler",Vector3.zero);
        var obj=Group(container,title,at); var spot=obj.gameObject.AddComponent<InvestigationSpot>(); spot.title=title;spot.description=description;spot.evidenceId=id;spot.maintenanceAction=action;spot.kind=string.IsNullOrEmpty(id)?InvestigationSpot.SpotKind.Puzzle:InvestigationSpot.SpotKind.Evidence;
        spot.approach=Group(container,"APPROACH / "+title,approach);var collider=obj.gameObject.AddComponent<BoxCollider>();collider.isTrigger=true;collider.size=hitSize??new Vector3(2.5f,1.7f,1.8f);
        Box(obj,"Brass interaction plate",new Vector3(0,.55f,0),new Vector3(.35f,.13f,.22f),brass,false);return spot;
    }

    private static void BuildReworkProduction(InvestigationRoom p)
    {
        var d=Decor(p); var flow=Group(d,"MATERIAL FLOW / receiving to dispatch",Vector3.zero);
        for(int i=0;i<3;i++) Crate(flow,new Vector3(-18,0,-4+i*4),2f);
        Machine(flow,new Vector3(-12,0,1.5f),true); Machine(flow,new Vector3(10,0,1.5f),true);
        Machine(flow,new Vector3(-2,0,2),false); var press=flow.GetChild(flow.childCount-1);press.name="P-03 / INCIDENT PRESS";
        press.localScale=new Vector3(1.35f,1.05f,1.3f);
        for(int i=0;i<3;i++) { Desk(flow,new Vector3(-12+i*10,0,8),false); Crate(flow,new Vector3(-8+i*10,0,8),1.5f); }
        Desk(flow,new Vector3(18,0,1.5f),true); Crate(flow,new Vector3(19,0,5.5f),1.8f);
        for(int i=0;i<4;i++) Box(flow,"Steel stock / billets",new Vector3(-18,.85f+i*.3f,-7.5f),new Vector3(3,.25f,1.25f),steel,false);
        var crane=Group(d,"OVERHEAD CRANE",Vector3.zero);
        foreach(float x in new[]{-16f,16f}) foreach(float z in new[]{-8f,9f}) Box(crane,"Crane column",new Vector3(x,3.3f,z),new Vector3(.5f,6.6f,.5f),dark);
        foreach(float x in new[]{-16f,16f}) Box(crane,"Crane runway",new Vector3(x,6.4f,.5f),new Vector3(.55f,.55f,19),dark,false);
        Box(crane,"Gantry bridge",new Vector3(0,6.1f,7),new Vector3(32.5f,.55f,.7f),safetyYellow,false);
        Cylinder(crane,"Crane cable",new Vector3(0,5.5f,7),new Vector3(.06f,.55f,.06f),dark);
        Box(crane,"Crane hook block",new Vector3(0,4.8f,7),new Vector3(.5f,.4f,.4f),brass,false);
        var routes=Group(p.transform,"PEDESTRIAN LOOP / painted",Vector3.zero);
        foreach(float z in new[]{-11f,12f}) Box(routes,"Walkway stripe",new Vector3(0,.02f,z),new Vector3(43,.025f,.12f),safetyYellow,false);
        foreach(float x in new[]{-21f,21f}) Box(routes,"Walkway stripe",new Vector3(x,.02f,.5f),new Vector3(.12f,.025f,23),safetyYellow,false);
        foreach(float x in new[]{-14f,-5f,5f,14f}) foreach(float z in new[]{-7.5f,10f}) Box(routes,"Industrial lane dash",new Vector3(x,.024f,z),new Vector3(2.5f,.02f,.10f),brass,false);
        // Material flow is marked independently of the surrounding pedestrian route.
        foreach(float x in new[]{-15f,5.5f,14f})
        {
            Box(routes,"Material direction / shaft",new Vector3(x,.028f,1.5f),new Vector3(1.25f,.02f,.15f),brass,false);
            foreach(float sign in new[]{-1f,1f})
            {
                var head=Box(routes,"Material direction / arrowhead",new Vector3(x+.54f,.03f,1.5f+sign*.23f),new Vector3(.65f,.02f,.14f),brass,false);
                head.transform.localRotation=Quaternion.Euler(0,-sign*45,0);
            }
        }
        Text(routes,"HAM MADDE",new Vector3(-18,.04f,-6.1f),.22f,new Color(.67f,.81f,.76f),Quaternion.Euler(90,0,0));
        Text(routes,"KALİTE / SEVKİYAT",new Vector3(18,.04f,-4.7f),.22f,new Color(.67f,.81f,.76f),Quaternion.Euler(90,0,0));
        for(float x=-18;x<=20;x+=2)
            Box(routes,"Material service lane dash",new Vector3(x,.028f,-8.5f),new Vector3(1.15f,.018f,.13f),brass,false);
        Text(routes,"SERVİS / HAM MADDE",new Vector3(11,.04f,-8.05f),.18f,new Color(.83f,.57f,.34f),Quaternion.Euler(90,0,0));
        var scene=Group(p.transform,"INCIDENT / tape and evidence station",Vector3.zero);
        // Four tape segments, one 3.6 m opening at the south face. Physical boundaries extend to the slab.
        Tape(scene,new Vector3(-7.2f,0,-5.6f),new Vector3(-7.2f,0,5.2f));
        Tape(scene,new Vector3(3.5f,0,-5.6f),new Vector3(3.5f,0,5.2f));
        Tape(scene,new Vector3(-7.2f,0,5.2f),new Vector3(3.5f,0,5.2f));
        Tape(scene,new Vector3(-7.2f,0,-5.6f),new Vector3(-3.8f,0,-5.6f));
        Tape(scene,new Vector3(-.2f,0,-5.6f),new Vector3(3.5f,0,-5.6f));
        Text(scene,"OLAY YERİ / GİRİŞ",new Vector3(-2,.035f,-6.2f),.22f,new Color(1,.79f,.34f),Quaternion.Euler(90,0,0));
        BodyOutline(scene,new Vector3(-4.3f,.035f,-2.1f));
        Desk(scene,new Vector3(1.5f,0,-2.1f),true);
        Box(scene,"Part serial badge / DS-18",new Vector3(-2,1.6f,.32f),new Vector3(.85f,.3f,.09f),paper,false);
        Text(scene,"DS-18",new Vector3(-2,1.6f,.26f),.15f,new Color(.06f,.1f,.12f),Quaternion.identity);
        MissionSpot(p,"Eski parça üzerindeki seri numarası",FactoryMaintenanceInvestigation.Action.Serial,new Vector3(-2,1.65f,.22f),new Vector3(-2,0,-1.6f),"P-03'ün üzerindeki parçanın kazınmış etiketi DS-18. İş emrinde DS-47 ile değiştirildiği yazıyor. Fiziksel parça değişmemiş.","physical-serial",new Vector3(2.4f,1.6f,1.25f));
        MissionSpot(p,"Olay formu ve ölüm saati",FactoryMaintenanceInvestigation.Action.Incident,new Vector3(1.5f,1.55f,-2.1f),new Vector3(1.5f,0,-4.2f),"İşçi ölüm saati 22.10. Olay yeri P-03. Formda ilk açıklama: parça sıkışması ve iş kazası. Parça etiketini bakım kaydıyla karşılaştırmalıyım.","incident-form");
        MissionSpot(p,"P-03 bakım kumandası",FactoryMaintenanceInvestigation.Action.Repair,new Vector3(.25f,1.55f,2),new Vector3(1.6f,0,.8f),"P-03 durdu. İş emrini ve onay kaydını doğrula.",null,new Vector3(1.3f,2f,1.5f));
        MissionSpot(p,"P-02 kesim istasyonu",FactoryMaintenanceInvestigation.Action.WrongStation,new Vector3(-12,1.65f,.1f),new Vector3(-12,0,-1.9f),"P-02 / DS-29.");
        MissionSpot(p,"P-04 torna istasyonu",FactoryMaintenanceInvestigation.Action.WrongStation,new Vector3(10,1.65f,.1f),new Vector3(10,0,-1.9f),"P-04 / DS-52.");
        var signal=Group(scene,"LINE STATUS / stopped to test-ready",new Vector3(-2,4.95f,1.5f));
        mission.statusLamp=Box(signal,"Status lamp",Vector3.zero,new Vector3(.55f,.55f,.55f),warningRed,false).GetComponent<Renderer>();
        Text(signal,"P-03 / DURDU",new Vector3(0,.4f,-.55f),.25f,new Color(1,.47f,.3f),Quaternion.identity);mission.lineStatus=signal.GetComponentInChildren<TextMesh>();
        var lamp=Group(signal,"Test indicator light",Vector3.zero).gameObject.AddComponent<Light>();lamp.type=LightType.Point;lamp.color=new Color(.4f,1,.6f);lamp.range=4;lamp.intensity=5;lamp.enabled=false;mission.runningLight=lamp;
        mission.runningRoller=Cylinder(scene,"Guarded test roller",new Vector3(-2,2.2f,1.2f),new Vector3(.65f,.8f,.65f),brass).transform;mission.runningRoller.localRotation=Quaternion.Euler(0,0,90);mission.runningMaterial=runningGreen;
        Box(mission.runningRoller,"Roller index stripe",new Vector3(.48f,0,0),new Vector3(.05f,1.6f,.10f),cautionBlack,false);
        foreach(float x in new[]{-17f,-8f,2f,12f,19f}) foreach(float z in new[]{-8f,6f}) Lamp(p.transform,new Vector3(x,5.7f,z),new Color(1,.76f,.47f),4.4f,13f);
    }
    private static void Tape(Transform p,Vector3 a,Vector3 b)
    {
        Vector3 delta=b-a;float len=delta.magnitude;var g=Group(p,"Tape barrier",(a+b)/2);g.localRotation=Quaternion.LookRotation(delta);
        var strip=Box(g,"Yellow safety tape",new Vector3(0,1.05f,0),new Vector3(.07f,.13f,len),safetyYellow);var collider=strip.GetComponent<BoxCollider>();collider.size=new Vector3(1,2.1f/.13f,1);collider.center=new Vector3(0,0,0);strip.AddComponent<InvestigationClickThrough>();
        for(float z=-len/2+.35f;z<len/2;z+=.8f) Box(g,"Black tape stripe",new Vector3(.004f,1.05f,z),new Vector3(.075f,.135f,.2f),cautionBlack,false);
        foreach(float z in new[]{-len/2,len/2}) { Cylinder(g,"Stanchion",new Vector3(0,.59f,z),new Vector3(.075f,.59f,.075f),dark,false); Cylinder(g,"Stanchion base",new Vector3(0,.05f,z),new Vector3(.35f,.05f,.35f),dark,false); }
    }
    private static void BuildReworkStair(InvestigationRoom zone)
    {
        var g=Group(root,"STAIR / technical access",Vector3.zero);g.gameObject.layer=11;var stair=g.gameObject.AddComponent<InvestigationStairwell>();stair.lowerFloor=0;stairs.Add(stair);
        // A two-flight physical stair with the original navigable ramp construction.
        Ramp(g,new Vector3(13,2,-20.1f),9.2f,4,false); Ramp(g,new Vector3(18,6,-20.1f),9.2f,4,true);
        Walkable(g,"Mid landing",new Vector3(15.5f,3.8f,-25.55f),new Vector3(7.8f,.4f,2.6f),concrete);
        for(int i=0;i<20;i++) { float t=(i+.5f)/20;Box(g,"Flight one tread",new Vector3(13,4*t-.04f,-15.5f-9.2f*t),new Vector3(2.8f,.12f,.48f),steel,false);Box(g,"Flight two tread",new Vector3(18,4+4*t-.04f,-24.7f+9.2f*t),new Vector3(2.8f,.12f,.48f),steel,false); }
        foreach(float x in new[]{11.45f,14.55f}) StairRail(g,x,0,-15.5f,-24.7f,0,4);
        foreach(float x in new[]{16.45f,19.55f}) StairRail(g,x,0,-24.7f,-15.5f,4,8);
        Horizontal(zone.transform,8,11.2f,-15,null,null);Horizontal(zone.transform,14.8f,23,-15,null,null);
        Vertical(zone.transform,8,-27,-15,null,null);
        // Fence off the under-stair service footprint and keep the access opening as its only entry.
        var gate=Box(g,"TECHNICAL ACCESS / locked gate",new Vector3(13,1.65f,-15),new Vector3(3.75f,3.3f,.28f),dark);mission.gateLeaf=gate;
        gate.AddComponent<InvestigationClickThrough>();
        var link=Group(g,"Access link / activated by work order",Vector3.zero).gameObject.AddComponent<NavMeshLink>();link.startPoint=new Vector3(13,.04f,-13.7f);link.endPoint=new Vector3(13,.34f,-16.3f);link.width=2.1f;link.bidirectional=true;link.activated=false;mission.gateLink=link;
        var gateSign=Group(g,"Access status sign",new Vector3(13,3.65f,-14.7f));Text(gateSign,"TEKNİK KAT / KİLİTLİ",Vector3.zero,.22f,new Color(1,.63f,.28f),Quaternion.identity);mission.gateStatus=gateSign.GetComponentInChildren<TextMesh>();
        MissionSpot(zone,"Teknik kat geçişi",FactoryMaintenanceInvestigation.Action.TechnicalGate,new Vector3(13,1.7f,-15),new Vector3(13,0,-12.8f),"İş emri kapanınca teknik kat erişimi açılır.",null,new Vector3(3.7f,2.8f,1.4f));
        var top=ReworkZone("T01","Teknik denetim / giriş",new Rect(14,-16,8,8),1);var d=Decor(top);
        Walkable(d,"Upper floor arrival landing",new Vector3(18,7.7f,-11.7f),new Vector3(8,.6f,8.6f),concrete);
        Box(d,"Upper wall north",new Vector3(18,9.8f,-7.45f),new Vector3(8,3.6f,.3f),brick);
        Box(d,"Upper side west",new Vector3(14,9,-11.7f),new Vector3(.25f,2,8.6f),steel);
        Box(d,"Upper side east",new Vector3(22,9,-11.7f),new Vector3(.25f,2,8.6f),steel);
        Monitor(d,new Vector3(20.4f,8,-9.0f));
        Text(d,"TEKNİK DENETİM / B-17",new Vector3(18,10,-7.7f),.3f,new Color(.86f,.75f,.48f),Quaternion.identity);
        Lamp(d,new Vector3(18,12,-11),new Color(.70f,.86f,1),4.4f,12);
        mission.upperDestination=Group(d,"Technical arrival",new Vector3(18,8,-10));
        MissionSpot(top,"Teknik denetim / sonraki hedef",FactoryMaintenanceInvestigation.Action.TechnicalArrival,new Vector3(18,9,-8.4f),new Vector3(18,8,-10),"B-17 onayını veren birimi belirle.");
    }

    [MenuItem("Tools/Crew/Vize/Validate Rework")]
    public static string ValidateRework()
    {
        var map=Object.FindFirstObjectByType<FactoryInvestigationLevel>(); if(map==null||map.maintenanceInvestigation==null) throw new InvalidOperationException("Open FactoryRework first.");
        var rows=new System.Collections.Generic.List<string>();Vector3 start=map.player.transform.position;
        foreach(var room in map.rooms.Where(r=>r.floor==0 && r.roomId!="R14"))
        {
            Vector3 center=new Vector3(room.footprint.center.x,0,room.footprint.center.y); var path=new NavMeshPath();bool ok=NavMesh.SamplePosition(center,out var end,3,NavMesh.AllAreas)&&NavMesh.CalculatePath(start,end.position,NavMesh.AllAreas,path)&&path.status==NavMeshPathStatus.PathComplete;
            rows.Add((ok?"PASS ":"FAIL ")+"Room "+room.displayName);
        }
        foreach(var spot in map.GetComponentsInChildren<InvestigationSpot>().Where(s=>s.approach!=null && s.maintenanceAction!=FactoryMaintenanceInvestigation.Action.TechnicalArrival))
        {
            var path=new NavMeshPath();bool ok=NavMesh.SamplePosition(spot.approach.position,out var end,.65f,NavMesh.AllAreas)&&NavMesh.CalculatePath(start,end.position,NavMesh.AllAreas,path)&&path.status==NavMeshPathStatus.PathComplete;
            rows.Add((ok?"PASS ":"FAIL ")+"Spot "+spot.title+" @ "+spot.approach.position);
        }
        var locked=new NavMeshPath();NavMesh.CalculatePath(start,map.maintenanceInvestigation.upperDestination.position,NavMesh.AllAreas,locked);rows.Add((locked.status!=NavMeshPathStatus.PathComplete?"PASS ":"FAIL ")+"Technical landing unreachable before work closure");
        var insideStair = new NavMeshPath();
        NavMesh.CalculatePath(start, new Vector3(15.5f, 0, -20), NavMesh.AllAreas, insideStair);
        rows.Add((insideStair.status != NavMeshPathStatus.PathComplete ? "PASS " : "FAIL ") + "Locked stair footprint cannot be reached from production");
        foreach(var outside in new[] { new Vector3(-9,0,0), new Vector3(6,0,0), new Vector3(-2,0,6.8f) })
        {
            var path=new NavMeshPath();bool ok=NavMesh.CalculatePath(outside,new Vector3(-2,0,-1.6f),NavMesh.AllAreas,path)&&path.status==NavMeshPathStatus.PathComplete;
            bool opening=false;
            for(int i=1;i<path.corners.Length;i++)
            {
                var a=path.corners[i-1];var b=path.corners[i];
                if(a.z < -5.6f && b.z >= -5.6f)
                {
                    float x=Mathf.Lerp(a.x,b.x,(-5.6f-a.z)/(b.z-a.z));
                    opening=x > -3.8f && x < -.2f;
                }
            }
            rows.Add((ok&&opening?"PASS ":"FAIL ")+"Tape approach from "+outside+" uses the only opening");
        }
        string summary=rows.Count(x=>x.StartsWith("PASS"))+"/"+rows.Count+" route/access checks";Directory.CreateDirectory(ReworkOutput);File.WriteAllLines(ReworkOutput+"/routes.txt",new[]{summary}.Concat(rows));return summary;
    }
    [MenuItem("Tools/Crew/Vize/Capture Rework")]
    public static void CaptureRework()
    {
        var map=Object.FindFirstObjectByType<FactoryInvestigationLevel>();var camera=map.sceneCamera;var old=camera.transform.position;var rot=camera.transform.rotation;float size=camera.orthographicSize;
        Directory.CreateDirectory(ReworkOutput);
        try { camera.orthographic=true;camera.orthographicSize=30;camera.transform.SetPositionAndRotation(new Vector3(0,95,0),Quaternion.Euler(90,0,0));Render(camera,ReworkOutput+"/01-plan.png",2200,1600);camera.orthographicSize=34;camera.transform.SetPositionAndRotation(new Vector3(-42,56,-54),Quaternion.LookRotation(new Vector3(42,-56,54)));Render(camera,ReworkOutput+"/02-isometric.png",1920,1080);camera.orthographicSize=13;camera.transform.SetPositionAndRotation(new Vector3(-17,25,-26),Quaternion.LookRotation(new Vector3(17,-25,22)));Render(camera,ReworkOutput+"/03-incident.png",1920,1080); }
        finally {camera.transform.SetPositionAndRotation(old,rot);camera.orthographicSize=size;}
    }

    [MenuItem("Tools/Crew/Vize/Build Rework Windows Player")]
    public static string BuildReworkPlayer()
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play mode before a player build.");
        if(!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone,BuildTarget.StandaloneWindows64)) throw new InvalidOperationException("Windows player build support is unavailable in this editor.");
        string folder=ReworkOutput+"/Windows";Directory.CreateDirectory(folder);
        var options=new BuildPlayerOptions {scenes=new[]{ReworkScene},locationPathName=folder+"/SessizliginCarklari.exe",target=BuildTarget.StandaloneWindows64,options=BuildOptions.None};
        var report=BuildPipeline.BuildPlayer(options);string result="Windows build: "+report.summary.result+" / "+report.summary.totalErrors+" errors / "+report.summary.totalWarnings+" warnings / "+report.summary.totalSize+" bytes";
        File.WriteAllText(ReworkOutput+"/windows-build.txt",result);return result;
    }
}
