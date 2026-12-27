using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;

/// <summary>Rebuilds the support rooms around R13 without moving the approved production art.</summary>
public static partial class FactoryInvestigationMapBuilder
{
    private const string PeripheralOutput = "Builds/FactoryRework/PeripheralRooms";
    private const string PeripheralFloorMesh = AssetRoot + "/Design/FactoryRework_Floor.asset";
    private const string PeripheralArchitecture = "00 / MİMARİ";
    private const string PeripheralRoomRoot = "01 / ÇEVRE ODALARI";
    private const string PeripheralProductionRoot = "02 / ANA ÜRETİM HOLÜ";
    private const string PeripheralTechnicalRoot = "03 / TEKNİK GEÇİŞ";
    private const string FurnitureGroup = "01 / MOBİLYA";
    private const string EquipmentGroup = "02 / EKİPMAN";
    private const string InteractionGroup = "03 / ETKİLEŞİMLER";
    private const string CharacterGroup = "04 / KARAKTERLER";
    private const string LightingGroup = "05 / AYDINLATMA";
    private const string SignGroup = "06 / TABELALAR";

    // Moderate expansion: 82 x 64 m overall, the original 46 x 30 m production hall is untouched.
    private static readonly Dictionary<string, Rect> PeripheralRoomBounds = new Dictionary<string, Rect>
    {
        { "R01", new Rect(-41,-33,18,12) },
        { "R02", new Rect(-41,-21,18,14) },
        { "R03", new Rect(-41,-7,18,10) },
        { "R04", new Rect(-41,3,18,12) },
        { "R05", new Rect(-41,15,18,16) },
        { "R06", new Rect(-23,15,15,16) },
        { "R07", new Rect(-8,15,15,16) },
        { "R08", new Rect(7,15,16,16) },
        { "R09", new Rect(23,4,18,27) },
        { "R10", new Rect(23,-33,18,37) },
        { "R11", new Rect(-18,-33,13,18) },
        { "R12", new Rect(-5,-33,13,18) },
    };

    [MenuItem("Tools/Crew/Vize/Rebuild Peripheral Factory Rooms")]
    public static void RebuildPeripheralRooms()
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play mode before rebuilding rooms.");
        var scene = EditorSceneManager.GetActiveScene();
        if (scene.path != ReworkScene) throw new InvalidOperationException("Open FactoryRework first.");
        if (scene.isDirty && !EditorSceneManager.SaveScene(scene))
            throw new InvalidOperationException("Existing scene changes could not be saved.");
        string backup=Path.Combine(Path.GetTempPath(),"FactoryRework_Peripheral_"+Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(backup);
        File.Copy(ReworkScene,Path.Combine(backup,"FactoryRework.unity"));
        File.Copy(ReworkNav,Path.Combine(backup,"FactoryReworkNavMesh.asset"));
        try { RebuildPeripheralRoomsCore(); }
        catch
        {
            RestorePeripheralSnapshot(backup);
            throw;
        }
    }

    public static void RestorePeripheralSnapshot(string backup)
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play mode before restoring the scene.");
        string sceneBackup=Path.Combine(backup,"FactoryRework.unity");
        string navBackup=Path.Combine(backup,"FactoryReworkNavMesh.asset");
        if(!File.Exists(sceneBackup)||!File.Exists(navBackup))
            throw new InvalidOperationException("The factory backup is missing.");
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        File.Copy(sceneBackup,ReworkScene,true);
        File.Copy(navBackup,ReworkNav,true);
        AssetDatabase.ImportAsset(ReworkNav,ImportAssetOptions.ForceUpdate|ImportAssetOptions.ForceSynchronousImport);
        AssetDatabase.ImportAsset(ReworkScene,ImportAssetOptions.ForceUpdate|ImportAssetOptions.ForceSynchronousImport);
        EditorSceneManager.OpenScene(ReworkScene);
    }

    private static void RebuildPeripheralRoomsCore()
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play mode before rebuilding rooms.");
        var scene = EditorSceneManager.GetActiveScene();
        if (scene.path != ReworkScene) throw new InvalidOperationException("Open FactoryRework first.");
        var map = Object.FindFirstObjectByType<FactoryInvestigationLevel>();
        if (map == null || map.maintenanceInvestigation == null) throw new InvalidOperationException("Factory mission is missing.");
        var production = map.rooms.Single(r => r.roomId == "R13");
        var technical = map.rooms.Single(r => r.roomId == "R14");
        var productionBefore = CaptureLayout(production.transform);
        var originalSpots = map.GetComponentsInChildren<InvestigationSpot>(true)
            .ToDictionary(spot => spot, spot => (spot.maintenanceAction, spot.evidenceId, spot.originalInteraction, spot.approach));
        if (scene.isDirty && !EditorSceneManager.SaveScene(scene))
            throw new InvalidOperationException("Existing scene changes could not be saved.");

        LoadReworkPalette();
        var ground = map.floorRoots[1];
        var architecture = GetOrCreateGroup(ground, PeripheralArchitecture);
        var peripheral = GetOrCreateGroup(ground, PeripheralRoomRoot);
        var main = GetOrCreateGroup(ground, PeripheralProductionRoot);
        var access = GetOrCreateGroup(ground, PeripheralTechnicalRoot);
        production.transform.SetParent(main, true);
        technical.transform.SetParent(access, true);
        var staging = Group(ground, "TEMP / room migration", Vector3.zero);

        DestroyGroup(ground, "MİMARİ / dış kabuk ve zemin");
        DestroyGroup(ground, "MİMARİ / iç bölmeler ve kapılar");
        foreach (Transform child in architecture.Cast<Transform>().ToArray()) Object.DestroyImmediate(child.gameObject);

        foreach (var room in PeripheralRoomBounds.OrderBy(pair => pair.Key)
            .Select(pair => map.rooms.Single(r => r.roomId == pair.Key)))
        {
            RebuildRoomHierarchy(room, peripheral, staging, PeripheralRoomBounds[room.roomId]);
            PopulatePeripheralRoom(room);
            AddRoomLighting(room);
            AddRoomSign(room);
        }
        Object.DestroyImmediate(staging.gameObject);
        OrganizeTechnicalAccess(technical);
        BuildPeripheralArchitecture(architecture, map);
        map.authoredMapBounds = new Rect(-41,-33,82,64);
        EditorUtility.SetDirty(map);

        // Existing player, stair, production machines and quest interaction components are reused.
        // The spawn remains at the existing entrance, clear of the relocated turnstiles.
        Physics.SyncTransforms();
        RebuildPeripheralNavigation(map);
        foreach (var pair in originalSpots)
        {
            var spot = pair.Key;
            var previous = pair.Value;
            if (spot == null || spot.maintenanceAction != previous.maintenanceAction ||
                spot.evidenceId != previous.evidenceId || spot.originalInteraction != previous.originalInteraction ||
                spot.approach != previous.approach)
                throw new InvalidOperationException("A factory interaction was lost during the rebuild.");
        }
        AssertProductionUnchanged(productionBefore);
        EditorSceneManager.MarkSceneDirty(scene);
        // The cast installer chooses clear, camera-visible approach positions in the rebuilt rooms.
        FactoryChapterOneNpcInstaller.InstallForLayout();
        AssertProductionUnchanged(productionBefore);
        VerifyPeripheralLayout(map);
        if(!EditorSceneManager.SaveScene(scene))throw new InvalidOperationException("The rebuilt scene could not be saved.");
        AssetDatabase.SaveAssets();
        FactoryChapterOneNpcInstaller.Capture(map);
        CapturePeripheralLayout(map);
        Selection.activeGameObject = peripheral.gameObject;
        var view = SceneView.lastActiveSceneView;
        if (view != null) view.LookAt(new Vector3(-27,0,5),map.sceneCamera.transform.rotation,26f,true);
    }

    private static void LoadReworkPalette()
    {
        Material Load(string name)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(AssetRoot + "/Materials/" + name + ".mat");
            if (material == null) throw new InvalidOperationException("Missing scene material: " + name);
            return material;
        }
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        brick=Load("WornBrick"); concrete=Load("Concrete"); officeFloor=Load("OfficeFloor");
        steel=Load("FactoryGreen"); dark=Load("BlackenedSteel"); wood=Load("OldTimber");
        paper=Load("AgedPaper"); brass=Load("Brass"); glass=Load("WindowBlue");
        red=Load("OxideRed"); glow=Load("WarmLamp"); safetyYellow=Load("Rework_SafetyYellow");
        materials["Blue"]=Load("CoolMonitor"); materials["Fabric"]=Load("FadedFabric");
    }

    private static Transform GetOrCreateGroup(Transform parent, string name)
    {
        var existing = parent.Cast<Transform>().FirstOrDefault(child=>child.name==name);
        return existing != null ? existing : Group(parent,name,Vector3.zero);
    }

    private static void DestroyGroup(Transform parent, string name)
    {
        foreach(var existing in parent.Cast<Transform>().Where(child=>child.name==name).ToArray())
            Object.DestroyImmediate(existing.gameObject);
    }

    private static Transform WorldGroup(Transform parent, string name, Vector3 position, float yaw = 0)
    {
        var assembly = Group(parent,name,Vector3.zero);
        assembly.SetPositionAndRotation(position,Quaternion.Euler(0,yaw,0));
        return assembly;
    }

    private static Transform Prop(InvestigationRoom room, string category, string name, float x, float z,
        Action<Transform> build, float yaw = 0)
    {
        var assembly = WorldGroup(GetOrCreateGroup(room.transform,category),name,new Vector3(x,0,z),yaw);
        build(assembly);
        return assembly;
    }

    private static void RebuildRoomHierarchy(InvestigationRoom room, Transform parent, Transform staging, Rect bounds)
    {
        var spots = room.GetComponentsInChildren<InvestigationSpot>(true).ToArray();
        foreach (var spot in spots)
        {
            if (spot.kind == InvestigationSpot.SpotKind.Witness)
            {
                var label = room.GetComponentsInChildren<TextMesh>(true)
                    .Where(text => text.text == spot.title)
                    .OrderBy(text => Vector3.Distance(text.transform.position,spot.transform.position))
                    .FirstOrDefault();
                if (label != null) label.transform.SetParent(spot.transform,true);
            }
            if (spot.approach != null) spot.approach.SetParent(spot.transform,true);
            spot.transform.SetParent(staging,true);
        }
        // The authored room furniture is rebuilt; the actual quest objects above remain the same objects.
        foreach (string generated in new[] { "ASSETS / mobilya ve ekipman", "LIGHTING", FurnitureGroup,
            EquipmentGroup, InteractionGroup, CharacterGroup, LightingGroup, SignGroup, "00 / ZEMİN" })
            DestroyGroup(room.transform,generated);
        foreach(var oldInteractions in room.transform.Cast<Transform>().Where(t=>t.name=="INTERACTIONS / deliller ve görevler" && t.childCount==0).ToArray())
            Object.DestroyImmediate(oldInteractions.gameObject);
        foreach(var oldAdditional in room.transform.Cast<Transform>().Where(t=>t.name=="07 / MEVCUT EK NESNELER").ToArray())
        {
            foreach(var child in oldAdditional.Cast<Transform>().ToArray())child.SetParent(room.transform,true);
            Object.DestroyImmediate(oldAdditional.gameObject);
        }
        foreach (Transform child in room.transform.Cast<Transform>().ToArray())
        {
            var label = child.GetComponent<TextMesh>();
            if (label != null && label.text.Equals(room.displayName.ToUpperInvariant(),StringComparison.Ordinal))
                Object.DestroyImmediate(child.gameObject);
        }
        // Preserve any unscripted, additional room assets and their world transforms.
        var extra = room.transform.Cast<Transform>().ToArray();
        foreach (var child in extra) child.SetParent(staging,true);
        room.transform.SetParent(parent,true);
        room.transform.position = new Vector3(bounds.center.x,0,bounds.center.y);
        room.transform.rotation = Quaternion.identity;
        room.footprint = bounds;
        EditorUtility.SetDirty(room);
        foreach (var spot in spots)
        {
            string category = spot.kind == InvestigationSpot.SpotKind.Witness ? CharacterGroup : InteractionGroup;
            spot.transform.SetParent(GetOrCreateGroup(room.transform,category),true);
        }
        if (extra.Length > 0)
        {
            var additional = GetOrCreateGroup(room.transform,"07 / MEVCUT EK NESNELER");
            foreach (var child in extra) child.SetParent(additional,true);
        }
        room.transform.SetSiblingIndex(Array.IndexOf(PeripheralRoomBounds.Keys.OrderBy(id=>id).ToArray(),room.roomId));
    }

    private static void PopulatePeripheralRoom(InvestigationRoom room)
    {
        switch (room.roomId)
        {
            case "R01": RebuildEntry(room); break;
            case "R02": RebuildLockers(room); break;
            case "R03": RebuildWashroom(room); break;
            case "R04": RebuildCanteen(room); break;
            case "R05": RebuildOffice(room); break;
            case "R06": RebuildControl(room); break;
            case "R07": RebuildArchive(room); break;
            case "R08": RebuildInfirmary(room); break;
            case "R09": RebuildLaboratory(room); break;
            case "R10": RebuildShipping(room); break;
            case "R11": RebuildWorkshop(room); break;
            case "R12": RebuildBoilerRoom(room); break;
        }
    }

    private static void RebuildEntry(InvestigationRoom r)
    {
        Prop(r,FurnitureGroup,"01 / Personel kayıt masası",-38.0f,-23.4f,g=>Desk(g,Vector3.zero,true));
        Prop(r,FurnitureGroup,"02 / Kayıt dolabı",-39.6f,-26.2f,g=>Cabinet(g,Vector3.zero,false),-90);
        Prop(r,EquipmentGroup,"01 / Dış giriş ve yön tabelası",-35,-32.8f,g=>
        {
            Box(g,"Çift kanatlı giriş kapısı",new Vector3(0,1.42f,0),new Vector3(4.6f,2.84f,.16f),steel,false);
            Text(g,"PERSONEL GİRİŞİ",new Vector3(0,3.25f,.14f),.22f,new Color(.94f,.78f,.5f),Quaternion.Euler(0,180,0));
        });
        for (int i=0;i<3;i++)
        {
            Prop(r,EquipmentGroup,$"Turnike {i+1:00}",-37.6f+i*3.2f,-29.0f,g=>
            {
                Box(g,"Turnike gövdesi",new Vector3(0,.65f,0),new Vector3(.55f,1.3f,.55f),steel);
                Box(g,"Kol",new Vector3(.55f,1.06f,0),new Vector3(1.1f,.08f,.08f),brass,false);
            });
        }
        Prop(r,SignGroup,"Girişte açık yürüme koridoru",-25.6f,-25.6f,g=>
            Box(g,"Geçiş işareti",new Vector3(0,.018f,0),new Vector3(2.6f,.025f,.12f),safetyYellow,false));
    }

    private static void RebuildLockers(InvestigationRoom r)
    {
        var bank=WorldGroup(GetOrCreateGroup(r.transform,FurnitureGroup),"01 / Batı duvarı dolap sırası",new Vector3(-39.8f,0,-19.3f),-90);
        for (int i=0;i<6;i++)
        {
            var cabinet=Group(bank,$"Dolap {i+1:00}",new Vector3(i*2.0f,0,0));
            Cabinet(cabinet,Vector3.zero,i==4);
        }
        Prop(r,FurnitureGroup,"02 / Soyunma bankı A",-35.5f,-17.0f,g=>Bench(g,Vector3.zero),90);
        Prop(r,FurnitureGroup,"03 / Soyunma bankı B",-35.5f,-11.2f,g=>Bench(g,Vector3.zero),90);
        Prop(r,EquipmentGroup,"01 / Üniforma ve kayıt panosu",-28.8f,-20.6f,g=>Noticeboard(g,new Vector3(0,2.3f,0)),180);
    }

    private static void RebuildWashroom(InvestigationRoom r)
    {
        for (int i=0;i<3;i++)
        {
            Prop(r,EquipmentGroup,$"Duş kabini {i+1:00}",-38.3f+i*3.6f,1.1f,g=>
            {
                Box(g,"Duş teknesi",new Vector3(0,.12f,0),new Vector3(2.5f,.24f,2.5f),officeFloor,false);
                Box(g,"Mahremiyet bölmesi",new Vector3(-1.35f,1.2f,0),new Vector3(.12f,2.4f,2.5f),steel);
                Cylinder(g,"Duş borusu",new Vector3(0,1.75f,1.15f),new Vector3(.1f,.8f,.1f),brass);
                Cylinder(g,"Duş başlığı",new Vector3(0,2.65f,.8f),new Vector3(.22f,.05f,.22f),steel);
            });
            Prop(r,EquipmentGroup,$"Tuvalet {i+1:00}",-25.3f,-4.4f+i*2.7f,g=>
            {
                Cylinder(g,"Klozet tabanı",new Vector3(0,.5f,0),new Vector3(.8f,.5f,1f),paper,true);
                Box(g,"Rezervuar",new Vector3(0,1.1f,.55f),new Vector3(.7f,.6f,.6f),paper);
                Box(g,"Yan bölme",new Vector3(-1.0f,1.15f,0),new Vector3(.10f,2.3f,2.0f),steel);
            },90);
        }
        Prop(r,EquipmentGroup,"El yıkama istasyonu",-39.5f,-4.0f,g=>
        {
            Box(g,"Lavabo tezgâhı",new Vector3(0,.9f,0),new Vector3(2.8f,1.4f,1f),steel);
            for(int i=-1;i<=1;i+=2)
            {
                Cylinder(g,"Lavabo",new Vector3(i*.65f,1.64f,0),new Vector3(.9f,.13f,.7f),paper,false);
                Cylinder(g,"Musluk",new Vector3(i*.65f,1.86f,.38f),new Vector3(.12f,.16f,.12f),brass,false);
            }
            Box(g,"Ayna",new Vector3(0,2.4f,.53f),new Vector3(2.3f,.9f,.045f),glass,false);
        },-90);
    }

    private static void RebuildCanteen(InvestigationRoom r)
    {
        // Three table groups around the perimeter leave the entrance and central conversation aisle free.
        var tables=new[]{new Vector2(-35.3f,5.8f),new Vector2(-35.3f,12.0f),new Vector2(-29.3f,12.0f)};
        for(int i=0;i<tables.Length;i++)
        {
            var t=tables[i];
            Prop(r,FurnitureGroup,$"Yemek masası {i+1:00} / banklar",t.x,t.y,g=>
            {
                Desk(Group(g,"Masa",Vector3.zero),Vector3.zero,false);
                Bench(Group(g,"Kuzey bankı",new Vector3(0,0,1.42f)),Vector3.zero);
                Bench(Group(g,"Güney bankı",new Vector3(0,0,-1.42f)),Vector3.zero);
            });
        }
        Prop(r,FurnitureGroup,"Servis tezgâhı",-39.4f,9,g=>
        {
            Box(g,"Servis dolabı",new Vector3(0,.75f,0),new Vector3(1.3f,1.5f,6.6f),steel);
            Box(g,"Tezgâh üstü",new Vector3(0,1.56f,0),new Vector3(1.5f,.16f,6.8f),wood,false);
        });
        Prop(r,EquipmentGroup,"Semaver ve bardaklar",-39.4f,10.7f,g=>
        {
            Cylinder(g,"Semaver gövdesi",new Vector3(0,2.02f,0),new Vector3(.92f,.38f,.92f),steel);
            Cylinder(g,"Semaver kapağı",new Vector3(0,2.43f,0),new Vector3(.96f,.07f,.96f),dark);
            Cylinder(g,"Kulp",new Vector3(0,2.55f,0),new Vector3(.22f,.07f,.22f),brass);
            Box(g,"Musluk",new Vector3(.51f,1.9f,0),new Vector3(.25f,.11f,.12f),brass,false);
            for(int i=0;i<3;i++) Cylinder(g,"Çay bardağı",new Vector3(0,1.76f,-.8f-i*.24f),new Vector3(.18f,.10f,.18f),paper,false);
        });
        Prop(r,FurnitureGroup,"Erzak dolabı",-25.1f,13.9f,g=>Cabinet(g,Vector3.zero,false));
    }

    private static void RebuildOffice(InvestigationRoom r)
    {
        Prop(r,FurnitureGroup,"Müdür çalışma masası",-30.4f,26.3f,g=>Desk(g,Vector3.zero,true));
        Prop(r,FurnitureGroup,"Müdür sandalyesi",-30.4f,28.0f,g=>Chair(g,Vector3.zero));
        Prop(r,FurnitureGroup,"Görüşme sandalyesi",-30.4f,24.3f,g=>Chair(g,Vector3.zero),180);
        Prop(r,FurnitureGroup,"Duvar evrak rafı",-39.7f,23.0f,g=>Shelf(g,Vector3.zero,4),-90);
        Prop(r,FurnitureGroup,"Kilitli evrak dolabı",-25.5f,29.6f,g=>Cabinet(g,Vector3.zero,true));
    }

    private static void RebuildControl(InvestigationRoom r)
    {
        for(int i=0;i<4;i++)
            Prop(r,EquipmentGroup,$"Kontrol konsolu {i+1:00}",-20.8f+i*3.5f,29.0f,g=>Monitor(g,Vector3.zero));
        PlaceWorkbench(r,"01 / Makine sicil masası",-19.0f,24.0f,true);
        PlaceWorkbench(r,"02 / Karşılaştırma terminali",-12.0f,24.0f,true);
        MoveInteraction(r,"machine-register",null,new Vector3(-19,1.55f,24.0f),new Vector3(-19,0,21.6f));
        MoveInteraction(r,null,FactoryMaintenanceInvestigation.Action.StationMatch,new Vector3(-12,1.55f,24.0f),new Vector3(-12,0,21.6f));
    }

    private static void RebuildArchive(InvestigationRoom r)
    {
        for(int i=0;i<3;i++)
            Prop(r,FurnitureGroup,$"Arşiv rafı {i+1:00}",-5.3f+i*5.2f,29.5f,g=>Shelf(g,Vector3.zero,4));
        PlaceWorkbench(r,"01 / Revizyon kayıt masası",-4.0f,24.0f,true);
        PlaceWorkbench(r,"02 / Dosya karşılaştırma masası",3.0f,24.0f,true);
        MoveInteraction(r,"revision-log",null,new Vector3(-4,1.55f,24),new Vector3(-4,0,21.6f));
        MoveInteraction(r,null,FactoryMaintenanceInvestigation.Action.ArchiveMatch,new Vector3(3,1.55f,24),new Vector3(3,0,21.6f));
    }

    private static void RebuildInfirmary(InvestigationRoom r)
    {
        Prop(r,FurnitureGroup,"Muayene yatağı 01 / perde",10.5f,26.7f,g=>Bed(g,Vector3.zero));
        Prop(r,FurnitureGroup,"Muayene yatağı 02 / perde",16.2f,26.7f,g=>Bed(g,Vector3.zero));
        Prop(r,FurnitureGroup,"Hemşire kayıt masası",20.7f,23.5f,g=>Desk(g,Vector3.zero,true));
        Prop(r,FurnitureGroup,"Hemşire sandalyesi",20.7f,20.55f,g=>Chair(g,Vector3.zero),180);
        Prop(r,FurnitureGroup,"İlaç ve malzeme dolabı",21.0f,29.5f,g=>Cabinet(g,Vector3.zero,true));
    }

    private static void RebuildLaboratory(InvestigationRoom r)
    {
        for(int i=0;i<3;i++)
        {
            Prop(r,FurnitureGroup,$"Kalite kontrol tezgâhı {i+1:00}",36.9f,10.5f+i*7.6f,g=>Desk(g,Vector3.zero,true),90);
            Prop(r,EquipmentGroup,$"Analiz konsolu {i+1:00}",39.0f,10.5f+i*7.6f,g=>Monitor(g,Vector3.zero),90);
        }
        Prop(r,FurnitureGroup,"Numune kayıt rafı",28.2f,29.5f,g=>Shelf(g,Vector3.zero,4));
    }

    private static void RebuildShipping(InvestigationRoom r)
    {
        for(int i=0;i<4;i++)
        {
            float z=-28.8f+i*7.2f;
            Prop(r,FurnitureGroup,$"Sevkiyat rafı {i+1:00}",39.5f,z,g=>Shelf(g,Vector3.zero,4),90);
            Prop(r,EquipmentGroup,$"Hazır sandık paleti {i+1:00}",35.4f,z,g=>
            {
                for(int j=0;j<2;j++)
                {
                    var crate=Group(g,$"Ahşap kasa {j+1:00}",new Vector3(0,0,(j-.5f)*2.05f));
                    AddRoomPrefab(crate,"TimberCrate",Vector3.zero,Vector3.one*1.6f,true);
                }
            });
        }
        PlaceWorkbench(r,"Sevkiyat kayıt tezgâhı",29.2f,-4.3f,true);
        Prop(r,EquipmentGroup,"Yükleme kapısı",33.4f,-32.7f,g=>
        {
            Box(g,"Çelik kepenk",new Vector3(0,2.1f,0),new Vector3(7.3f,4.2f,.15f),steel,false);
            for(float y=.4f;y<4.1f;y+=.4f) Box(g,"Kepenk çıtası",new Vector3(0,y,.09f),new Vector3(7.3f,.045f,.05f),dark,false);
        });
    }

    private static void RebuildWorkshop(InvestigationRoom r)
    {
        PlaceWorkbench(r,"01 / WO-17 iş emri masası",-14.5f,-27.4f,true);
        PlaceWorkbench(r,"02 / Mekanik montaj tezgâhı",-8.5f,-27.4f,false);
        Prop(r,FurnitureGroup,"Takım rafı",-16.0f,-31.5f,g=>Shelf(g,Vector3.zero,4),180);
        Prop(r,FurnitureGroup,"Yedek parça dolabı",-6.3f,-31.5f,g=>Cabinet(g,Vector3.zero,false),180);
        Prop(r,EquipmentGroup,"Bakım not panosu",-11.5f,-32.7f,g=>Noticeboard(g,new Vector3(0,2.5f,0)),180);
        MoveInteraction(r,"work-order",null,new Vector3(-14.5f,1.55f,-27.4f),new Vector3(-14.5f,0,-25.0f));
    }

    private static void RebuildBoilerRoom(InvestigationRoom r)
    {
        // The tanks are kept well behind the entry and the character's conversation area.
        Prop(r,EquipmentGroup,"01 / Buhar kazanı A",-1.6f,-27.6f,g=>Boiler(g,Vector3.zero));
        Prop(r,EquipmentGroup,"02 / Buhar kazanı B",4.5f,-27.6f,g=>Boiler(g,Vector3.zero));
        Prop(r,EquipmentGroup,"03 / Vana ve basınç panosu",6.8f,-21.8f,g=>Panel(g,Vector3.zero),90);
        Prop(r,EquipmentGroup,"04 / Ortak buhar hattı",-0.2f,-30.8f,g=>
        {
            var pipe= Cylinder(g,"Yatay ana hat",new Vector3(1.4f,3.9f,0),new Vector3(.32f,3.3f,.32f),steel,false);
            pipe.transform.localRotation=Quaternion.Euler(0,0,90);
            foreach(float x in new[]{-1.5f,4.3f}) Cylinder(g,"Dikey bağlantı",new Vector3(x,2.9f,0),new Vector3(.23f,1.0f,.23f),brass,false);
        });
    }

    private static void PlaceWorkbench(InvestigationRoom room,string name,float x,float z,bool documents)
    {
        Prop(room,FurnitureGroup,name,x,z,g=>
        {
            AddRoomPrefab(g,"Workbench",Vector3.zero,Vector3.one,true);
            if (documents) AddRoomPrefab(g,"EvidenceDeskProps",new Vector3(0,1.50f,0),Vector3.one,false);
        });
    }

    private static void AddRoomPrefab(Transform assembly,string asset,Vector3 localPosition,Vector3 scale,bool physical)
    {
        var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/ProductionHall/Prefabs/"+asset+".prefab");
        if(prefab==null)throw new InvalidOperationException("Missing reusable factory asset: "+asset);
        var instance=(GameObject)PrefabUtility.InstantiatePrefab(prefab);
        instance.name="VISUAL / "+asset;
        instance.transform.SetParent(assembly,false);
        instance.transform.localPosition=localPosition;
        instance.transform.localRotation=Quaternion.identity;
        instance.transform.localScale=scale;
        SetLayer(instance.transform,assembly.gameObject.layer);
        if(!physical)return;
        var collision=Group(assembly,"PHYSICS / collider",Vector3.zero);
        var box=collision.gameObject.AddComponent<BoxCollider>();
        if(asset=="Workbench")
        {
            box.size=new Vector3(3.2f,1.51f,1.69f);
            box.center=new Vector3(0,.755f,0);
        }
        else
        {
            box.size=Vector3.Scale(new Vector3(1,.99f,1.12f),scale);
            box.center=localPosition+Vector3.up*box.size.y*.5f;
        }
    }

    private static void MoveInteraction(InvestigationRoom room,string evidence,FactoryMaintenanceInvestigation.Action? action,
        Vector3 position,Vector3 approach)
    {
        var spot=room.GetComponentsInChildren<InvestigationSpot>(true).First(s=>
            s.kind!=InvestigationSpot.SpotKind.Witness && (evidence!=null ? s.evidenceId==evidence : s.maintenanceAction==action));
        spot.transform.position=position;
        spot.approach.position=approach;
        EditorUtility.SetDirty(spot);
    }

    private static void AddRoomLighting(InvestigationRoom room)
    {
        var lights=GetOrCreateGroup(room.transform,LightingGroup);
        var bounds=room.footprint;
        bool wide=bounds.width>16 || bounds.height>18;
        var offsets=wide ? new[]{new Vector2(-bounds.width*.18f,-bounds.height*.16f),new Vector2(bounds.width*.18f,bounds.height*.16f)}
            : new[]{Vector2.zero};
        for(int i=0;i<offsets.Length;i++)
        {
            var fixture=Group(lights,$"Tavan ışığı {i+1:00}",new Vector3(offsets[i].x,4.8f,offsets[i].y));
            var light=fixture.gameObject.AddComponent<Light>();
            light.type=LightType.Point;
            light.color=room.roomId=="R08"||room.roomId=="R09" ? new Color(.91f,.93f,1f) : new Color(1f,.82f,.62f);
            light.intensity=wide ? 26f : 33f;
            light.range=wide ? 13f : 15f;
            light.shadows=LightShadows.None;
            light.cullingMask=(1<<room.gameObject.layer)|1|(1<<FactoryInvestigationLevel.StairLayer);
        }
    }

    private static void AddRoomSign(InvestigationRoom room)
    {
        var signs=GetOrCreateGroup(room.transform,SignGroup);
        Text(signs,room.displayName.ToUpperInvariant(),new Vector3(0,.035f,-room.footprint.height*.14f),
            .32f,new Color(.88f,.79f,.61f),Quaternion.Euler(90,0,0));
    }

    private static void OrganizeTechnicalAccess(InvestigationRoom room)
    {
        // Keep the locked stair structure and gate interaction with the original transforms.
        var architecture=GetOrCreateGroup(room.transform,"00 / MERDİVEN SINIRLARI");
        foreach(var child in room.transform.Cast<Transform>().ToArray())
        {
            if(child==architecture || child.GetComponentsInChildren<InvestigationSpot>(true).Length>0 ||
                child.name=="LIGHTING" || child.GetComponent<TextMesh>()!=null)continue;
            if(child.name.StartsWith("Wall",StringComparison.Ordinal))child.SetParent(architecture,true);
        }
    }

    private static void BuildPeripheralArchitecture(Transform architecture,FactoryInvestigationLevel map)
    {
        var shell=Group(architecture,"01 / DIŞ KABUK",Vector3.zero);
        var partitions=Group(architecture,"02 / ORTAK DUVARLAR VE KAPILAR",Vector3.zero);
        var floor=Group(architecture,"03 / ZEMİN YÜZEYLERİ",Vector3.zero);
        void H(Transform parent,string name,float x0,float x1,float z,float? door,string label,float width=4.2f)
        {
            Horizontal(Group(parent,name,Vector3.zero),x0,x1,z,door,label,width);
        }
        void V(Transform parent,string name,float x,float z0,float z1,float? door,string label,float width=4.2f)
        {
            Vertical(Group(parent,name,Vector3.zero),x,z0,z1,door,label,width);
        }
        ReworkWall(Group(shell,"Kuzey cephe",Vector3.zero),new Vector3(0,0,31),new Vector3(82,1,.35f),false);
        ReworkWall(Group(shell,"Batı cephe",Vector3.zero),new Vector3(-41,0,-1),new Vector3(.35f,1,64),true);
        ReworkWall(Group(shell,"Doğu cephe",Vector3.zero),new Vector3(41,0,-1),new Vector3(.35f,1,64),false);
        H(shell,"Güney / personel ve bakım",-41,8,-33,null,null);
        H(shell,"Güney / teknik geçiş",8,23,-27,null,null);
        H(shell,"Güney / sevkiyat",23,41,-33,null,null);
        V(shell,"Teknik geçiş / batı kısa cephe",8,-33,-27,null,null);
        V(shell,"Teknik geçiş / doğu kısa cephe",23,-33,-27,null,null);
        var windows=Group(shell,"Kuzey pencere dizisi",Vector3.zero);
        for(int x=-36;x<=36;x+=8)Window(Group(windows,"Pencere "+x,Vector3.zero),new Vector3(x,3.2f,30.78f));

        H(partitions,"R01 - R02",-41,-23,-21,-33,"SOYUNMA");
        H(partitions,"R02 - R03",-41,-23,-7,-33,"DUŞ / WC");
        H(partitions,"R03 - R04",-41,-23,3,null,null);
        H(partitions,"R04 - R05",-41,-23,15,null,null);
        V(partitions,"Personel / servis koridoru",-23,-33,-21,-26,"PERSONEL GİRİŞİ");
        V(partitions,"Soyunma / üretim",-23,-21,-7,-12,"SOYUNMA");
        V(partitions,"Duş / üretim kapalı sınır",-23,-7,3,null,null);
        V(partitions,"Yemekhane / üretim",-23,3,15,9,"YEMEKHANE");
        V(partitions,"Müdüriyet / kontrol",-23,15,31,23,"MÜDÜRİYET");
        H(partitions,"Kontrol / üretim",-23,-8,15,-16,"KONTROL");
        H(partitions,"Arşiv / üretim",-8,7,15,-.5f,"ARŞİV");
        H(partitions,"Revir / üretim",7,23,15,15,"REVİR");
        V(partitions,"Kontrol - arşiv",-8,15,31,null,null);
        V(partitions,"Arşiv - revir",7,15,31,null,null);
        V(partitions,"Revir - kalite",23,15,31,null,null);
        V(partitions,"Kalite / üretim",23,4,15,9,"KALİTE");
        V(partitions,"Sevkiyat / üretim",23,-15,4,-7,"SEVKİYAT",4.5f);
        V(partitions,"Sevkiyat / teknik sınır",23,-27,-15,null,null);
        H(partitions,"Sevkiyat - kalite",23,41,4,null,null);
        H(partitions,"Bakım / üretim",-18,-5,-15,-11.5f,"BAKIM");
        H(partitions,"Kazan / üretim",-5,8,-15,1.5f,"KAZAN");
        V(partitions,"Servis koridoru / bakım",-18,-33,-15,null,null);
        V(partitions,"Bakım - kazan",-5,-33,-15,null,null);

        var rectangles=new List<(Rect bounds,bool clean)>();
        foreach(var room in map.rooms.Where(r=>r.floor==0))
        {
            var collisionParent=room.roomId=="R13"||room.roomId=="R14"
                ? floor : GetOrCreateGroup(room.transform,"00 / ZEMİN");
            AddFloorCollision(collisionParent,room.roomId,room.footprint);
            rectangles.Add((room.footprint,room.roomId=="R03"||room.roomId=="R08"));
        }
        var service=new Rect(-23,-33,5,18);
        AddFloorCollision(floor,"Servis koridoru",service);
        rectangles.Add((service,false));
        BuildFloorSurface(floor,rectangles);
    }

    private static void AddFloorCollision(Transform parent,string name,Rect rect)
    {
        var floor=WorldGroup(parent,"WALKABLE / "+name,new Vector3(rect.center.x,-.3f,rect.center.y));
        floor.gameObject.AddComponent<BlockoutWalkable>();
        var collider=floor.gameObject.AddComponent<BoxCollider>();
        collider.size=new Vector3(rect.width,.6f,rect.height);
    }

    private static void BuildFloorSurface(Transform parent,List<(Rect bounds,bool clean)> rectangles)
    {
        var vertices=new List<Vector3>();
        var uv=new List<Vector2>();
        var standard=new List<int>();var clean=new List<int>();
        foreach(var item in rectangles)
        {
            int start=vertices.Count;var r=item.bounds;
            // World-aligned texture coordinates preserve the original material's floor tile scale.
            var corners=new[]{new Vector3(r.xMin,0,r.yMin),new Vector3(r.xMin,0,r.yMax),
                new Vector3(r.xMax,0,r.yMax),new Vector3(r.xMax,0,r.yMin)};
            vertices.AddRange(corners);
            uv.AddRange(corners.Select(p=>new Vector2((p.x+36f)/72f,(p.z+27f)/54f)));
            (item.clean?clean:standard).AddRange(new[]{start,start+1,start+2,start,start+2,start+3});
        }
        EnsureFolder(AssetRoot+"/Design");
        var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(PeripheralFloorMesh);
        bool created=mesh==null;
        if(created)mesh=new Mesh{name="FactoryRework_Floor"};
        mesh.Clear();mesh.SetVertices(vertices);mesh.SetUVs(0,uv);
        mesh.subMeshCount=2;mesh.SetTriangles(standard,0);mesh.SetTriangles(clean,1);
        mesh.RecalculateNormals();mesh.RecalculateBounds();
        if(created)AssetDatabase.CreateAsset(mesh,PeripheralFloorMesh);else EditorUtility.SetDirty(mesh);
        var surface=Group(parent,"VISUAL / kesintisiz beton ve temiz oda zemini",Vector3.zero);
        surface.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
        surface.gameObject.AddComponent<MeshRenderer>().sharedMaterials=new[]{concrete,officeFloor};
    }

    private static void RebuildPeripheralNavigation(FactoryInvestigationLevel map)
    {
        var surface=map.GetComponent<NavMeshSurface>();
        var stored=AssetDatabase.LoadAssetAtPath<NavMeshData>(ReworkNav);
        if(stored==null)throw new InvalidOperationException("Factory navigation asset missing.");
        surface.RemoveData();surface.navMeshData=null;surface.BuildNavMesh();
        var generated=surface.navMeshData;
        if(generated==null)throw new InvalidOperationException("Navigation rebuild failed.");
        surface.RemoveData();EditorUtility.CopySerialized(generated,stored);stored.name="FactoryReworkNavMesh";
        surface.navMeshData=stored;surface.AddData();Object.DestroyImmediate(generated);
        EditorUtility.SetDirty(surface);EditorUtility.SetDirty(stored);
    }

    private static Dictionary<Transform,(Vector3 position,Quaternion rotation,Vector3 scale)> CaptureLayout(Transform transform)
    {
        return transform.GetComponentsInChildren<Transform>(true).ToDictionary(t=>t,t=>(t.position,t.rotation,t.lossyScale));
    }

    private static void AssertProductionUnchanged(Dictionary<Transform,(Vector3 position,Quaternion rotation,Vector3 scale)> before)
    {
        foreach(var pair in before)
        {
            var item=pair.Key;var saved=pair.Value;
            if(item==null||Vector3.Distance(item.position,saved.position)>.001f||
                Quaternion.Angle(item.rotation,saved.rotation)>.01f||Vector3.Distance(item.lossyScale,saved.scale)>.001f)
                throw new InvalidOperationException("The approved main production layout was changed.");
        }
    }

    private static void VerifyPeripheralLayout(FactoryInvestigationLevel map)
    {
        var rows=new List<string>();
        foreach(var room in map.rooms.Where(r=>PeripheralRoomBounds.ContainsKey(r.roomId)))
        {
            if(room.footprint!=PeripheralRoomBounds[room.roomId]||
                room.transform.parent.name!=PeripheralRoomRoot)
                throw new InvalidOperationException("Room hierarchy or bounds mismatch: "+room.roomId);
            rows.Add(room.roomId+" / "+room.displayName+" / "+room.footprint.width+" × "+room.footprint.height+" m");
        }
        string routes=ValidateRework();
        if(File.ReadAllLines(ReworkOutput+"/routes.txt").Any(line=>line.StartsWith("FAIL",StringComparison.Ordinal)))
            throw new InvalidOperationException("Room rebuild introduced a navigation regression: "+routes);
        Directory.CreateDirectory(PeripheralOutput);
        File.WriteAllLines(PeripheralOutput+"/validation.txt",new[]{
            "PASS: 12 rebuilt peripheral rooms; production and existing interaction roots preserved; "+routes}.Concat(rows));
    }

    private static void CapturePeripheralLayout(FactoryInvestigationLevel map)
    {
        Directory.CreateDirectory(PeripheralOutput);
        Camera camera=map.sceneCamera;
        var oldPosition=camera.transform.position;var oldRotation=camera.transform.rotation;
        float oldSize=camera.orthographicSize;bool oldOrtho=camera.orthographic;
        try
        {
            var center=map.authoredMapBounds.center;
            camera.orthographic=true;camera.orthographicSize=35f;
            camera.transform.SetPositionAndRotation(new Vector3(center.x,110,center.y),Quaternion.Euler(90,0,0));
            Render(camera,PeripheralOutput+"/00-floor-plan.png",1900,1500);
            camera.orthographicSize=42f;
            var focus=new Vector3(center.x,0,center.y);
            camera.transform.SetPositionAndRotation(focus+new Vector3(-55,70,-67),Quaternion.LookRotation(new Vector3(55,-70,67)));
            Render(camera,PeripheralOutput+"/01-overview.png",1920,1080);
            foreach(var room in map.rooms.Where(r=>PeripheralRoomBounds.ContainsKey(r.roomId)))
            {
                var target=new Vector3(room.footprint.center.x,0,room.footprint.center.y);
                camera.orthographicSize=Mathf.Max(8.2f,Mathf.Max(room.footprint.width,room.footprint.height)*.60f);
                camera.transform.SetPositionAndRotation(target+new Vector3(-17,25,-22),Quaternion.LookRotation(new Vector3(17,-25,22)));
                Render(camera,PeripheralOutput+"/"+room.roomId+".png",1280,900);
            }
        }
        finally
        {
            camera.transform.SetPositionAndRotation(oldPosition,oldRotation);
            camera.orthographicSize=oldSize;camera.orthographic=oldOrtho;
        }
    }

    [MenuItem("Tools/Crew/Vize/Review Peripheral Room Layout")]
    public static string ReviewPeripheralLayout()
    {
        var map=Object.FindFirstObjectByType<FactoryInvestigationLevel>();
        var results=new List<string>();
        foreach(var room in map.rooms.Where(r=>PeripheralRoomBounds.ContainsKey(r.roomId)))
        {
            var target=new Vector3(room.footprint.center.x,0,room.footprint.center.y);
            var path=new NavMeshPath();
            bool sampled=NavMesh.SamplePosition(target,out var end,3,NavMesh.AllAreas);
            if(sampled)NavMesh.CalculatePath(map.player.transform.position,end.position,NavMesh.AllAreas,path);
            results.Add(room.roomId+" center="+target+" sample="+(sampled?end.position.ToString():"missing")+
                " path="+path.status+" corners="+string.Join(" > ",path.corners.Select(c=>c.ToString())));
        }
        CapturePeripheralLayout(map);
        File.WriteAllLines(PeripheralOutput+"/navigation-diagnostic.txt",results);
        return string.Join("\n",results);
    }
}
