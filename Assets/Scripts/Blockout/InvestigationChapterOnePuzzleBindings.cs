using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Events;

/// <summary>Installs the new chapter-one mechanics on the authored rework floor plan.</summary>
internal static class InvestigationChapterOnePuzzleBindings
{
    internal static void Install(FactoryInvestigationLevel level)
    {
        InvestigationRoom hall=Room(level,"R13"),entry=Room(level,"R01"),canteen=Room(level,"R04"),wash=Room(level,"R03"),lockers=Room(level,"R02");
        if(hall==null||entry==null||canteen==null||wash==null||lockers==null)return;
        Renderer[] renderers=level.GetComponentsInChildren<Renderer>(true);
        Material steel=MaterialFor(renderers,"DarkSteel","Electrical panel"),wood=MaterialFor(renderers,"Timber","Timber worktop"),paper=MaterialFor(renderers,"Paper","Paper stack"),brass=MaterialFor(renderers,"SafetyOchre","Crane hook block");
        if(brass==null)brass=wood;
        // Crane controller, placed on the existing production service lane.
        var crane=Spot(hall,"Tavan vinci kumandası","crane-trace",new Vector3(14,1.25f,5.4f),new Vector3(14,0,3.8f),new Vector3(1.15f,1.7f,.9f));
        crane.kind=InvestigationSpot.SpotKind.Puzzle;
        Part(crane.transform,"Steel control pedestal",new Vector3(0,-.63f,0),new Vector3(.47f,1.2f,.48f),steel);
        Part(crane.transform,"Crane control housing",Vector3.zero,new Vector3(.92f,.58f,.63f),steel);
        Part(crane.transform,"Control face",new Vector3(0,.07f,-.33f),new Vector3(.78f,.43f,.07f),brass);
        Part(crane.transform,"X lever",new Vector3(-.22f,.07f,-.4f),new Vector3(.11f,.31f,.12f),steel);
        Part(crane.transform,"Y lever",new Vector3(.22f,.07f,-.4f),new Vector3(.11f,.31f,.12f),steel);
        var cranePuzzle=crane.gameObject.AddComponent<InvestigationCranePuzzle>();cranePuzzle.requiredEvidence="rifat-left";cranePuzzle.notReadyText="Şef Rıfat olay yerini koruyor. Önce Bant 3'e erişim sağlamalıyım.";
        foreach(var fuse in level.GetComponentsInChildren<InvestigationFusePuzzle>(true)){fuse.requiredEvidence="crane-trace";fuse.notReadyText="Bant 3 erişiminin önündeki kasaları vinçle güvenli platformlara taşımalıyım.";}
        // Reuse the original physical lathe, interaction collider and walk-up point.
        InvestigationSpot lathe=ByTitle(level,"P-04 torna istasyonu");
        if(lathe!=null){lathe.title="Torna tezgâhı";lathe.evidenceId="service-key-copy";var puzzle=lathe.gameObject.AddComponent<InvestigationLathePuzzle>();puzzle.requiredEvidence="broken-service-key";puzzle.notReadyText="Tornaya bağlayacağım parçanın kırık örneği henüz yok.";}
        // Existing samovar receives a real heating stage after the gasket replacement.
        InvestigationSpot samovar=ByEvidence(level,"samovar-leak");
        if(samovar!=null)
        {
            var use=samovar.GetComponent<InvestigationItemUse>();if(use!=null){use.evidenceId="samovar-gasket";use.evidenceTitle="Semaver contası takıldı";use.rewardItem="";use.successText="Conta yerine oturdu. Buhar kaçağı kesildi. Şimdi sıcaklık düğmesini ayarlayıp çayı demlemeliyim.";use.alreadyUsedText="Conta sağlam; semaveri ısıtmalıyım.";}
            var heat=samovar.gameObject.AddComponent<InvestigationSamovarPuzzle>();heat.requiredEvidence="samovar-gasket";heat.notReadyText="Semaver buhar kaçırıyor. Önce yedek basınç contasını takmalıyım.";
        }
        // Noticeboard, washroom mirror and removable drain are the physical bridge to the locker.
        var quota=Spot(canteen,"Haftalık kota panosu","quota-code",new Vector3(-32,2.05f,14.65f),new Vector3(-32,0,13.15f),new Vector3(2.6f,1.5f,.6f));
        var notice=Resources.Load<GameObject>("ChapterOnePolish/Prefabs/Noticeboard");
        if(notice!=null){var art=Object.Instantiate(notice,quota.transform).transform;art.localScale=new Vector3(.58f,.75f,1f);art.localPosition=new Vector3(0,-1.6875f,0);foreach(var child in art.GetComponentsInChildren<Transform>(true))child.gameObject.layer=quota.gameObject.layer;}
        else Part(quota.transform,"Pinned notice board",Vector3.zero,new Vector3(2.5f,1.35f,.12f),wood);
        if(notice==null)for(int i=0;i<3;i++)Part(quota.transform,"Quota sheet",new Vector3(-.78f+i*.78f,0,-.075f),new Vector3(.65f,1.02f,.025f),paper);
        Clue(quota,"","","Orhan'ın kota sicili 04-19. Dört haneli kayıt: 0419.","Orhan'ın kota kodu");
        Transform mirror=Find(wash.transform,"Ayna");
        var mirrorSpot=Spot(wash,"Buharlı ayna","mirror-code",mirror!=null?mirror.position:new Vector3(-39.6f,2.4f,-4),new Vector3(-37.3f,0,-4),new Vector3(2.1f,1f,.45f));
        if(mirror!=null){mirrorSpot.transform.rotation=mirror.rotation;mirrorSpot.approach.position=new Vector3(-37.3f,0,-4);}
        Clue(mirrorSpot,"showers-steam","Ayna kuru. Buhar hattı çalışınca burada bir iz kalıp kalmadığını görebilirim.","Buhar camı kapladı. Parmakla yazılmış silik +102 izi görünür oldu. Yağlı siyah ayak izleri ikinci duş kabininden soyunma odasına uzanıyor.","Buharlı aynadaki +102");
        var drain=Spot(wash,"İkinci duşun gider ızgarası","drain-inspection",new Vector3(-34.7f,.23f,.65f),new Vector3(-34.7f,0,-1.15f),new Vector3(1.2f,.7f,1.2f));
        var grate=new GameObject("Removable drain grate").transform;grate.SetParent(drain.transform,false);grate.gameObject.layer=drain.gameObject.layer;
        Part(grate,"Grate frame",Vector3.zero,new Vector3(.78f,.08f,.78f),steel);
        for(int i=-2;i<=2;i++)Part(grate,"Raised grate bar",new Vector3(i*.13f,.055f,0),new Vector3(.055f,.035f,.72f),brass);
        Transform drainVisual=grate;
        var drainClue=Clue(drain,"showers-steam","Buhar gelmeden izleri takip edemiyorum.","Siyah izler burada bitiyor. Gider ızgarasını İngiliz anahtarıyla kaldırabilirim.","Gider incelemesi");drainClue.evidenceId="";
        var drainUse=drain.gameObject.AddComponent<InvestigationItemUse>();drainUse.requiredItem="İngiliz anahtarı";drainUse.requiredEvidence="showers-steam";drainUse.notReadyText="Buhar hattı açılmadan izleri bulamam.";drainUse.successText="Izgaranın içinden siyah, tuzlu salgıyla lekelenmiş deri eldiven parçası ve kırık bir servis anahtarı çıktı. Bu sıradan işçi eldiveni değil.";drainUse.evidenceId="black-glove";drainUse.evidenceTitle="Siyah lekeli deri eldiven";drainUse.rewardItem="Siyah lekeli eldiven parçası";drainUse.alreadyUsedText="Izgara kaldırıldı. Eldiven ve kırık anahtar defterimde.";
        drainUse.onUsed=new UnityEvent();drainUse.onUsed.AddListener(()=>{level.RecordEvidence("broken-service-key","Kırık servis anahtarı","Orhan'ın dolap kilidine ait pirinç servis anahtarı giderde kırılmış. Torna için şablon olabilir.");FactoryAdventureSystem.Instance.AddInvestigationDocument("Kırık servis anahtarı");drainVisual.localRotation=Quaternion.Euler(65,0,0);});
        Transform cabinet=Find(lockers.transform,"Dolap 05");
        if(cabinet!=null){var locker=Spot(lockers,"Orhan'ın kilitli dolabı","orhan-secret-notebook",cabinet.TransformPoint(new Vector3(0,1.45f,-.65f)),cabinet.TransformPoint(new Vector3(0,0,-1.75f)),new Vector3(1.4f,2.2f,.5f));locker.transform.rotation=cabinet.rotation;locker.approach.position=cabinet.TransformPoint(new Vector3(0,0,-1.75f));locker.kind=InvestigationSpot.SpotKind.Puzzle;locker.gameObject.AddComponent<InvestigationLockerPuzzle>();}
        // Original NPC roots and portraits remain the normal entry point for the interrogation.
        foreach(var npc in level.GetComponentsInChildren<InvestigationNpcIdentity>(true))
            if(npc.StableId=="NPC_MEDIC"&&npc.interaction!=null)npc.interaction.gameObject.AddComponent<InvestigationMedicalPuzzle>();
        // The beginning and final repair use the same real workshop bench.
        InvestigationSpot bench=ByEvidence(level,"orhan-note");
        if(bench!=null)
        {
            var solder=bench.gameObject.AddComponent<InvestigationSolderPuzzle>();solder.requiredEvidence="deduction-complete";solder.notReadyText="Kırık erişim kartı ve cinayet çıkarımı tamamlandığında lehim tezgâhına döneceğim.";
            Part(bench.transform,"Soldering mat",new Vector3(.78f,.26f,.06f),new Vector3(.65f,.045f,.45f),steel);
            Part(bench.transform,"Solder iron handle",new Vector3(.96f,.36f,.06f),new Vector3(.25f,.09f,.09f),brass);
            Part(bench.transform,"Iron tip",new Vector3(.72f,.36f,.06f),new Vector3(.22f,.045f,.045f),steel);
        }
        // The card reader is an independent optional mechanic in the entry room.
        var table=Spot(entry,"Delikli kart ışık masası","hidden-shift-code",new Vector3(-38,1.67f,-23.4f),new Vector3(-38,0,-25.2f),new Vector3(1.4f,.65f,1.0f));table.kind=InvestigationSpot.SpotKind.Puzzle;
        Part(table.transform,"Light table casing",new Vector3(0,-.06f,0),new Vector3(1.35f,.18f,.85f),steel);
        Part(table.transform,"Backlit inspection glass",new Vector3(0,.045f,0),new Vector3(1.15f,.055f,.68f),paper);
        table.gameObject.AddComponent<InvestigationLightTablePuzzle>();
        InstallGates(level,hall,steel,brass);
    }

    private static InvestigationRoom Room(FactoryInvestigationLevel level,string id){foreach(var room in level.rooms)if(room!=null&&room.roomId==id)return room;return null;}
    private static InvestigationSpot ByEvidence(FactoryInvestigationLevel level,string id){foreach(var spot in level.GetComponentsInChildren<InvestigationSpot>(true))if(spot.evidenceId==id)return spot;return null;}
    private static InvestigationSpot ByTitle(FactoryInvestigationLevel level,string title){foreach(var spot in level.GetComponentsInChildren<InvestigationSpot>(true))if(spot.title==title)return spot;return null;}
    private static Transform Find(Transform root,string name){foreach(var child in root.GetComponentsInChildren<Transform>(true))if(child.name==name)return child;return null;}
    private static Material MaterialFor(Renderer[] list,string materialName,string name){foreach(var r in list)foreach(var m in r.sharedMaterials)if(m!=null&&m.name==materialName)return m;foreach(var r in list)if(r.name==name&&r.sharedMaterial!=null)return r.sharedMaterial;return list.Length>0?list[0].sharedMaterial:null;}
    private static InvestigationSpot Spot(InvestigationRoom room,string title,string evidence,Vector3 pos,Vector3 approach,Vector3 size)
    {
        Transform parent=room.transform.Find("03 / ETKİLEŞİMLER");if(parent==null){parent=new GameObject("03 / ETKİLEŞİMLER").transform;parent.SetParent(room.transform,false);}
        var root=new GameObject(title);root.layer=room.gameObject.layer;root.transform.SetParent(parent,false);root.transform.position=pos;
        var spot=root.AddComponent<InvestigationSpot>();spot.title=title;spot.evidenceId=evidence;spot.kind=InvestigationSpot.SpotKind.Evidence;
        var marker=new GameObject("Approach / "+title).transform;marker.SetParent(root.transform,false);marker.position=approach;spot.approach=marker;
        var hit=root.AddComponent<BoxCollider>();hit.isTrigger=true;hit.size=size;return spot;
    }
    private static InvestigationChapterEvidence Clue(InvestigationSpot spot,string required,string locked,string text,string title)
    {var clue=spot.gameObject.AddComponent<InvestigationChapterEvidence>();clue.prerequisite=required;clue.lockedText=locked;clue.observation=text;clue.evidenceId=spot.evidenceId;clue.evidenceTitle=title;return clue;}
    private static GameObject Part(Transform parent,string name,Vector3 position,Vector3 scale,Material material,bool solid=false)
    {
        var obj=GameObject.CreatePrimitive(PrimitiveType.Cube);obj.name=name;obj.layer=parent.gameObject.layer;obj.transform.SetParent(parent,false);obj.transform.localPosition=position;obj.transform.localScale=scale;
        if(material!=null)obj.GetComponent<Renderer>().sharedMaterial=material;var collider=obj.GetComponent<Collider>();if(!solid){collider.enabled=false;Object.Destroy(collider);}return obj;
    }
    private static void InstallGates(FactoryInvestigationLevel level,InvestigationRoom hall,Material steel,Material brass)
    {
        var gates=new List<GameObject>();var readers=new List<InvestigationChapterAccess>();
        foreach(string doorName in new[]{"DOOR / ARŞİV","DOOR / KALİTE"})
        {
            Transform door=Find(level.transform,doorName);if(door==null)continue;
            var gate=Part(door,"Chapter 2 access gate",new Vector3(0,1.42f,0),new Vector3(4.06f,2.82f,.17f),steel,true);
            var obstacle=gate.AddComponent<NavMeshObstacle>();obstacle.shape=NavMeshObstacleShape.Box;obstacle.size=Vector3.one;obstacle.carving=true;gates.Add(gate);
            Vector3 readPos=door.position-door.forward*.50f+door.right*1.37f+Vector3.up*1.45f;
            var reader=Spot(hall,"Üst kat kart okuyucusu","chapter-one-complete",readPos,door.position-door.forward*1.95f,new Vector3(.8f,1.0f,.6f));reader.kind=InvestigationSpot.SpotKind.Puzzle;reader.transform.rotation=door.rotation;reader.approach.position=door.position-door.forward*1.95f;
            Part(reader.transform,"Reader housing",Vector3.zero,new Vector3(.48f,.68f,.23f),steel);Part(reader.transform,"Contact plate",new Vector3(0,.09f,-.14f),new Vector3(.25f,.22f,.04f),brass);
            readers.Add(reader.gameObject.AddComponent<InvestigationChapterAccess>());
        }
        foreach(var reader in readers)reader.gates=gates.ToArray();
    }

    internal static bool TryUse(InvestigationSpot spot,string item,FactoryInvestigationLevel level,FactoryAdventureSystem inventory)
    {
        var access=spot.GetComponent<InvestigationChapterAccess>();if(access!=null&&item=="Onarılmış erişim kartı"){inventory.ClearSelection();access.Read(level,inventory);return true;}
        // The stair gate takes the same card as the two door readers.
        if(spot.maintenanceAction==FactoryMaintenanceInvestigation.Action.TechnicalGate&&item=="Onarılmış erişim kartı")
        {var reader=level.GetComponentInChildren<InvestigationChapterAccess>();if(reader!=null){inventory.ClearSelection();reader.Read(level,inventory);return true;}}
        var supervisor=spot.GetComponent<InvestigationSupervisorDistraction>();if(supervisor!=null&&item=="Sayaç logu"){inventory.ClearSelection();supervisor.Open(level,inventory);return true;}
        var puzzle=spot.GetComponent<InvestigationPuzzlePanel>();
        bool valid=puzzle is InvestigationLathePuzzle&&item=="Kırık servis anahtarı"||puzzle is InvestigationLockerPuzzle&&item=="Servis anahtarı"||puzzle is InvestigationMedicalPuzzle&&item=="İmzalı Form 42-B"||puzzle is InvestigationSolderPuzzle&&item=="Kırık erişim kartı";
        if(!valid)return false;inventory.ClearSelection();puzzle.Open(level,inventory);return true;
    }
}
