using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

/// <summary>Regression of the original report, inventory, container and gear chain in the new map.</summary>
public static class FactoryInvestigationTeamValidation
{
    private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    private static FactoryAdventureSystem adventure;
    private static double deadline;
    public static string Result { get; private set; }
    private static T Field<T>(string name) => (T)typeof(FactoryAdventureSystem).GetField(name, Private).GetValue(adventure);
    private static void Invoke(string name, params object[] args) => typeof(FactoryAdventureSystem).GetMethod(name, Private).Invoke(adventure, args);
    private static void Require(bool ok, string message) { if (!ok) throw new InvalidOperationException(message); }

    public static void Begin()
    {
        Require(EditorApplication.isPlaying, "Team regression requires Play mode.");
        adventure = Object.FindFirstObjectByType<FactoryAdventureSystem>();
        Require(adventure != null, "Original adventure system is not installed.");
        Require(!Field<bool>("reportRequested"), "Restart Play mode before the team regression.");
        adventure.Interact("technician");
        Require(FactoryAdventureSystem.PanelOpen, "Original portrait dialogue did not open.");
        adventure.AcceptReportQuest();
        Require(Field<bool>("reportRequested"), "Original quest acceptance failed.");
        adventure.ClosePanels();
        adventure.Interact("maintenanceReport");
        Require(Field<List<string>>("inventory").Contains("Maintenance report"), "Report did not enter the original inventory.");
        adventure.Interact("technician");
        Invoke("DeliverReport");
        Require(Field<bool>("reportDelivered") && Field<bool>("codeKnown"), "Report delivery did not unlock the original code.");
        Require(!Field<List<string>>("inventory").Contains("Maintenance report"), "Delivered report remained in inventory.");
        adventure.ClosePanels();
        adventure.Interact("officeDrawer"); adventure.Interact("officeDrawer");
        Require(Field<bool>("containerOpen"), "Original drawer interior did not open.");
        // The original container card invokes Collect(item, null); exercise the same handler.
        Invoke("Collect", "Chest key", null);
        Require(Field<List<string>>("inventory").Contains("Chest key"), "Drawer key was not collected.");
        adventure.ClosePanels();
        typeof(FactoryAdventureSystem).GetField("selectedItem", Private).SetValue(adventure, "Chest key");
        adventure.Interact("gearChest"); adventure.Interact("gearChest");
        Require(Field<bool>("chestOpen") && Field<bool>("containerOpen"), "Key did not open original chest and interior.");
        adventure.Interact("gear1");
        adventure.ClosePanels();
        adventure.Interact("codeCabinet");
        Require(!adventure.SubmitCabinetCode("0000"), "Wrong code incorrectly accepted.");
        Require(adventure.SubmitCabinetCode("4826"), "Original correct code was rejected.");
        adventure.Interact("codeCabinet");
        Require(Field<bool>("containerOpen"), "Original code-cabinet interior did not open.");
        adventure.Interact("gear2"); adventure.ClosePanels(); adventure.Interact("gear3");
        foreach (string item in new[] { "Gear I", "Gear II", "Gear III" }) Require(Field<List<string>>("inventory").Contains(item), item + " missing from original inventory.");
        adventure.Interact("gearSlot1");
        Invoke("PlaceGearInPuzzle", 0, 1);
        Require(!Field<bool[]>("gearsInstalled")[1], "Wrong-sized gear was accepted.");
        for (int i = 0; i < 3; i++) Invoke("PlaceGearInPuzzle", i, i);
        Require(Field<float>("gateProgress") > 0, "Original gate animation did not start.");
        deadline = EditorApplication.timeSinceStartup + 12;
        Result = null;
        EditorApplication.update -= Finish;
        EditorApplication.update += Finish;
    }

    private static void Finish()
    {
        if (adventure != null && !Field<bool>("gateOpen") && EditorApplication.timeSinceStartup < deadline) return;
        try
        {
            Require(adventure != null && Field<bool>("gateOpen"), "Gate animation did not finish.");
            Require(!Field<Collider>("gateCollider").enabled, "Opened gate collider remained closed.");
            Require(Field<Unity.AI.Navigation.NavMeshLink>("gateLink").activated, "Opened gate did not enable its route.");
            Result = "PASS: original portrait dialogue; report quest acceptance/delivery; inventory; drawer key; chest interior; wrong/correct cabinet PIN; all three gears; wrong socket rejected; gate animation, collider and navigation unlock.";
        }
        catch (Exception error) { Result = "FAIL: " + error.Message; }
        finally
        {
            EditorApplication.update -= Finish;
            File.WriteAllText(FactoryInvestigationMapBuilder.PreviewRoot + "/team-gameplay-validation.txt", Result);
            Debug.Log("[Investigation team gameplay] " + Result);
            adventure = null;
        }
    }
}
