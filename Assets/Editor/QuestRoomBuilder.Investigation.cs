using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

/// <summary>Places the existing gameplay modules into the new rooms, reusing the original builders and systems.</summary>
public static partial class QuestRoomBuilder
{
    public static void InstallInvestigationGameplay(FactoryInvestigationLevel map)
    {
        var office = map.rooms.First(x => x.roomId == "U04");
        var shipping = map.rooms.First(x => x.roomId == "G08");
        var workshop = map.rooms.First(x => x.roomId == "G07");
        Material floor = LoadMaterial("Assets/Blockout/Materials/Blockout_IllustratedFloor.mat");
        Material wall = LoadMaterial("Assets/Blockout/Materials/Blockout_Walls.mat");
        Material frame = LoadMaterial("Assets/Blockout/Materials/Blockout_Prop_Frame.mat");
        Material metal = LoadMaterial("Assets/Blockout/Materials/Blockout_Prop_Metal.mat");
        Material inset = LoadMaterial("Assets/Blockout/Materials/Blockout_Prop_Inset.mat");
        Material amber = LoadMaterial("Assets/Blockout/Materials/Blockout_Prop_Amber.mat");
        Material violet = LoadMaterial("Assets/Blockout/Materials/Blockout_Prop_Anomaly.mat");
        Material teal = LoadMaterial("Assets/Blockout/Materials/Blockout_Player_Teal.mat");

        CreateConnectedWorkshop(floor, wall, frame, metal, inset, amber, teal,
            out Transform drawer, out GameObject key, out GameObject report, out Transform cabinet,
            out GameObject[] officeGears);
        Transform officeModule = drawer.parent;
        officeModule.name = "TEAM GAMEPLAY / original office, drawer and code cabinet";
        officeModule.SetParent(office.transform, false); officeModule.localPosition = Vector3.zero; officeModule.localRotation = Quaternion.identity;
        RemovePrototypeShell(officeModule);
        PrepareOriginalModule(officeModule, office.gameObject.layer);
        AdjustApproach(officeModule, "chestKey", new Vector3(-2.05f, .02f, -.3f));
        AdjustApproach(officeModule, "gear2", new Vector3(-4.25f, .02f, -1));

        CreateGearRoom(floor, wall, frame, metal, inset, amber, violet,
            out Transform[] installed, out Transform gate, out Collider gateCollider,
            out Unity.AI.Navigation.NavMeshLink gateLink, out GameObject[] gearPickups, out Transform lid);
        Transform gearModule = gate.parent;
        gearModule.name = "TEAM GAMEPLAY / original chest, gear puzzle and gate";
        gearModule.SetParent(shipping.transform, false); gearModule.localPosition = Vector3.zero; gearModule.localRotation = Quaternion.identity;
        RemovePrototypeShell(gearModule);
        // The original gate now closes a rear storage alcove, leaving the large room and stair route open.
        AddBlock(gearModule, "Storage partition / west", new Vector3(-5, 2.2f, 4.85f), new Vector3(6, 4.4f, .3f), wall);
        AddBlock(gearModule, "Storage partition / east", new Vector3(5, 2.2f, 4.85f), new Vector3(6, 4.4f, .3f), wall);
        PrepareOriginalModule(gearModule, shipping.gameObject.layer);
        AdjustApproach(gearModule, "gear1", new Vector3(2.8f, .02f, -3.1f));
        foreach (Transform crate in shipping.transform.Cast<Transform>().Where(x => x.name == "Old timber crate assembly" && Mathf.Abs(x.localPosition.x) < 2))
            crate.localPosition = new Vector3(-5, 1.7f, 5.5f);
        // Keep the existing shipping desk's approach clear of the original chest.
        var delivery = shipping.GetComponentsInChildren<InvestigationSpot>(true).First(x => x.title == "Teslim belgeleri");
        shipping.transform.Find("Document desk").localPosition += Vector3.left * 3;
        delivery.transform.localPosition += Vector3.left * 3;
        delivery.approach.localPosition += Vector3.left * 3;
        // The old gate opened across a 2.2m threshold; these endpoints clear the thicker gate and navmesh erosion.
        gateLink.startPoint = new Vector3(0, .05f, -1.5f); gateLink.endPoint = new Vector3(0, .05f, 1.5f);

        GameObject thirdGear = CreatePickup(workshop.transform, "Gear III pickup", new Vector3(-4, 1.6f, -.5f), "gear3", metal, violet);
        PrepareOriginalModule(thirdGear.transform, workshop.gameObject.layer);
        foreach (var interaction in thirdGear.GetComponentsInChildren<BlockoutInteractable>(true))
            interaction.approachPoint.position = workshop.transform.TransformPoint(new Vector3(-4, .02f, -2.8f));

        var system = new GameObject("Factory Adventure System / original team UI and quest");
        system.transform.SetParent(map.transform, false);
        var adventure = system.AddComponent<FactoryAdventureSystem>();
        var serialized = new SerializedObject(adventure);
        serialized.FindProperty("deskDrawer").objectReferenceValue = drawer;
        serialized.FindProperty("chestKeyVisual").objectReferenceValue = key;
        serialized.FindProperty("reportVisual").objectReferenceValue = report;
        serialized.FindProperty("chestLid").objectReferenceValue = lid;
        SetObjectArray(serialized.FindProperty("pickupGearVisuals"), gearPickups[0], officeGears[1], thirdGear);
        SetTransformArray(serialized.FindProperty("installedGears"), installed);
        serialized.FindProperty("gateHinge").objectReferenceValue = gate;
        serialized.FindProperty("gateCollider").objectReferenceValue = gateCollider;
        serialized.FindProperty("gateLink").objectReferenceValue = gateLink;
        serialized.FindProperty("cabinetDoor").objectReferenceValue = cabinet;
        serialized.ApplyModifiedPropertiesWithoutUndo();

        var technician = workshop.GetComponentsInChildren<InvestigationSpot>(true).First(x => x.title == "Teknisyen");
        BindOriginal(technician, "technician", BlockoutInteractable.FactoryRole.None);
        InstallOriginalFactoryStations(map, workshop, frame, metal, amber, teal);
    }

    private static void RemovePrototypeShell(Transform module)
    {
        foreach (Transform child in module.Cast<Transform>().ToArray())
        {
            string n = child.name.ToLowerInvariant();
            if (child.GetComponent<BlockoutWalkable>() != null || n.Contains("wall") || n.Contains("beam") ||
                n.Contains("passage rail") || n.Contains("entry arch")) Object.DestroyImmediate(child.gameObject);
        }
    }

    private static void PrepareOriginalModule(Transform module, int layer)
    {
        foreach (Transform item in module.GetComponentsInChildren<Transform>(true))
        {
            if (item.gameObject.layer == 2 && item.GetComponent<Collider>() != null)
                item.gameObject.AddComponent<InvestigationClickThrough>();
            item.gameObject.layer = layer;
            var lamp = item.GetComponent<Light>(); if (lamp != null) lamp.cullingMask = (1 << layer) | 1;
        }
        foreach (var original in module.GetComponentsInChildren<BlockoutInteractable>(true)) WrapOriginal(original);
    }

    private static InvestigationSpot WrapOriginal(BlockoutInteractable original)
    {
        var spot = original.GetComponent<InvestigationSpot>();
        if (spot == null) spot = original.gameObject.AddComponent<InvestigationSpot>();
        spot.kind = original.adventureAction == "technician" ? InvestigationSpot.SpotKind.Witness : InvestigationSpot.SpotKind.Puzzle;
        spot.title = ActionTitle(original.adventureAction);
        spot.description = string.IsNullOrEmpty(original.observation) ? spot.title : original.observation;
        spot.approach = original.approachPoint; spot.originalInteraction = original;
        return spot;
    }

    private static string ActionTitle(string action)
    {
        if (string.IsNullOrEmpty(action)) return "İncele";
        switch (action)
        {
            case "officeDrawer": return "Masa çekmecesi";
            case "chestKey": return "Sandık anahtarı";
            case "maintenanceReport": return "Bakım raporu";
            case "codeCabinet": return "Şifreli dolap";
            case "gearChest": return "Kilitli dişli sandığı";
            case "gearGate": return "Mekanik kapı";
            case "technician": return "Teknisyen";
            default: return action.StartsWith("gearSlot") ? "Dişli mekanizması" : "Dişli parçası";
        }
    }

    private static void AdjustApproach(Transform module, string action, Vector3 point)
    {
        foreach (var original in module.GetComponentsInChildren<BlockoutInteractable>(true))
            if (original.adventureAction == action && original.approachPoint != null) original.approachPoint.position = module.TransformPoint(point);
    }

    private static BlockoutInteractable BindOriginal(InvestigationSpot spot, string action, BlockoutInteractable.FactoryRole role)
    {
        var original = spot.gameObject.AddComponent<BlockoutInteractable>();
        original.adventureAction = action; original.factoryRole = role; original.approachPoint = spot.approach;
        original.displayName = spot.title; spot.originalInteraction = original;
        return original;
    }

    private static void InstallOriginalFactoryStations(FactoryInvestigationLevel map, InvestigationRoom workshop,
        Material frame, Material metal, Material amber, Material teal)
    {
        var all = map.GetComponentsInChildren<InvestigationSpot>(true);
        BindOriginal(all.First(x => x.title == "İşçi dolabı"), null, BlockoutInteractable.FactoryRole.Locker);
        BindOriginal(all.First(x => x.title == "Ana dağıtım panosu"), null, BlockoutInteractable.FactoryRole.Circuit);
        var repairSpot = all.First(x => x.title == "Pres güvenlik düzeneği");
        var machine = BindOriginal(repairSpot, null, BlockoutInteractable.FactoryRole.Machine);
        var noteSpot = all.First(x => x.evidenceId == "shift-record");
        BindOriginal(noteSpot, null, BlockoutInteractable.FactoryRole.Note);

        var wrench = new GameObject("Original world wrench"); wrench.transform.SetParent(workshop.transform, false);
        wrench.transform.localPosition = new Vector3(.7f, 1.65f, 6);
        AddPart(wrench.transform, "Wrench handle", PrimitiveType.Cube, Vector3.zero, new Vector3(.15f, .09f, .8f), metal);
        AddPart(wrench.transform, "Wrench head", PrimitiveType.Cube, new Vector3(0, 0, .48f), new Vector3(.48f, .1f, .3f), amber);
        var interaction = AddPuzzleTrigger(workshop.transform, "Wrench interaction", new Vector3(.7f, 1.65f, 6), new Vector3(1.1f, .8f, 1.3f), null, new Vector3(.7f, .02f, 3.8f));
        interaction.factoryRole = BlockoutInteractable.FactoryRole.Wrench;
        PrepareOriginalModule(wrench.transform, workshop.gameObject.layer);
        PrepareOriginalModule(interaction.transform, workshop.gameObject.layer);
        interaction.GetComponent<InvestigationSpot>().title = "İngiliz anahtarı / yaklaş ve E ile al";

        var lamp = AddPart(machine.transform, "Original repair status lamp", PrimitiveType.Sphere, Vector3.up * .8f, Vector3.one * .3f, amber).GetComponent<Renderer>();
        lamp.gameObject.layer = machine.gameObject.layer;
        var game = map.player.gameObject.AddComponent<FactoryGame>();
        var data = new SerializedObject(game);
        data.FindProperty("sceneCamera").objectReferenceValue = map.sceneCamera;
        data.FindProperty("wrench").objectReferenceValue = interaction;
        data.FindProperty("worldWrench").objectReferenceValue = wrench;
        data.FindProperty("machine").objectReferenceValue = machine;
        data.FindProperty("machineLamp").objectReferenceValue = lamp;
        data.FindProperty("repairedLampMaterial").objectReferenceValue = teal;
        data.ApplyModifiedPropertiesWithoutUndo();
    }
}
