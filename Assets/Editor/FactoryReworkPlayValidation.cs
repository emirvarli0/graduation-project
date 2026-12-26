using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;

/// <summary>Runs the production mission with real NavMesh movement and the normal interaction handlers.</summary>
public static class FactoryReworkPlayValidation
{
    private static FactoryInvestigationLevel map;
    private static FactoryMaintenanceInvestigation mission;
    private static InvestigationSpot[] sequence;
    private static int index, phase;
    private static double deadline, settledAt;
    private static float originalSpeed, originalAcceleration, originalTimeScale;
    private static readonly List<string> report = new List<string>();
    public static string Result { get; private set; }

    public static void Begin()
    {
        if (!EditorApplication.isPlaying) throw new InvalidOperationException("Play mode required.");
        map=Object.FindFirstObjectByType<FactoryInvestigationLevel>(); mission=map.maintenanceInvestigation;
        if (mission==null || mission.HasOrder) throw new InvalidOperationException("Start a fresh rework session.");
        var all=map.GetComponentsInChildren<InvestigationSpot>();
        InvestigationSpot Find(FactoryMaintenanceInvestigation.Action a) => all.First(s=>s.maintenanceAction==a);
        sequence=new[] { Find(FactoryMaintenanceInvestigation.Action.TechnicalGate), all.First(s=>s.title=="Vardiya iş emri WO-17"), Find(FactoryMaintenanceInvestigation.Action.Serial), Find(FactoryMaintenanceInvestigation.Action.Incident), Find(FactoryMaintenanceInvestigation.Action.StationMatch), Find(FactoryMaintenanceInvestigation.Action.Registry), Find(FactoryMaintenanceInvestigation.Action.StationMatch), Find(FactoryMaintenanceInvestigation.Action.Archive), Find(FactoryMaintenanceInvestigation.Action.ArchiveMatch), Find(FactoryMaintenanceInvestigation.Action.Repair), Find(FactoryMaintenanceInvestigation.Action.TechnicalGate) };
        report.Clear();index=0;phase=0;Result="Running";originalTimeScale=Time.timeScale;originalSpeed=map.player.Agent.speed;originalAcceleration=map.player.Agent.acceleration;
        map.player.Agent.speed=18;map.player.Agent.acceleration=90;Time.timeScale=2;
        Require(!CanReach(mission.upperDestination.position),"Technical landing accessible before the investigation.");
        report.Add("PASS initial upper landing locked");
        EditorApplication.update-=Tick;BeginWalk();EditorApplication.update+=Tick;
    }
    private static void BeginWalk()
    {
        map.ClosePanels();mission.CloseChoice();
        var spot=sequence[index];Require(map.player.WalkTo(spot.approach.position),"Walk to "+spot.title+" refused");
        phase=0;deadline=EditorApplication.timeSinceStartup+14;
    }
    private static bool CanReach(Vector3 target)
    {
        var path=new NavMeshPath();return map.player.Agent.CalculatePath(target,path)&&path.status==NavMeshPathStatus.PathComplete;
    }
    private static bool FindScreenHit(InvestigationSpot spot,out Vector2 pixel)
    {
        var camera=map.sceneCamera; var box=spot.GetComponent<Collider>(); var b=box.bounds;
        foreach(float x in new[]{0f,-.35f,.35f}) foreach(float y in new[]{0f,.35f,-.35f}) foreach(float z in new[]{0f,-.35f,.35f})
        {
            Vector3 world=b.center+Vector3.Scale(b.size,new Vector3(x,y,z));var p=camera.WorldToScreenPoint(world);
            if(p.z<=0 || p.x<0 || p.y<0 || p.x>camera.pixelWidth || p.y>camera.pixelHeight) continue;
            if(map.player.TryResolvePointer(p,out var found,out _)&&found==spot){pixel=p;return true;}
        }
        pixel=default;return false;
    }
    private static void Tick()
    {
        try
        {
            Require(EditorApplication.isPlaying&&map!=null,"Play session ended.");
            Require(EditorApplication.timeSinceStartup<deadline,"Timed out at stage "+index+", phase "+phase+" / "+sequence[Math.Min(index,sequence.Length-1)].title);
            var spot=sequence[index];
            if(phase==0)
            {
                if(map.player.Agent.pathPending || Vector3.Distance(map.player.transform.position,spot.approach.position)>.8f)return;
                phase=1;settledAt=EditorApplication.timeSinceStartup+.7;return;
            }
            if(phase==1)
            {
                if(EditorApplication.timeSinceStartup<settledAt)return;
                Physics.SyncTransforms();Require(FindScreenHit(spot,out _),"Normal follow camera cannot pick "+spot.title+" from "+map.player.transform.position);
                Require(map.player.Approach(spot),"Approach failed for "+spot.title);phase=2;settledAt=EditorApplication.timeSinceStartup+.20;return;
            }
            if(phase==2)
            {
                if(EditorApplication.timeSinceStartup<settledAt)return;
                switch(index)
                {
                    case 0: Require(FactoryAdventureSystem.PanelOpen && !mission.WorkCompleted && !mission.gateLink.activated,"Locked gate feedback missing"); break;
                    case 1: Require(mission.HasOrder&&mission.inventory.HasInvestigationDocument("İş emri"),"Work order missing"); break;
                    case 2: Require(map.HasEvidence("physical-serial"),"Physical serial not recorded");break;
                    case 3: Require(map.HasEvidence("incident-form"),"Incident time not recorded");break;
                    case 4: Require(FactoryAdventureSystem.PanelOpen&&!mission.StationConfirmed,"Station matching bypassed missing registry");break;
                    case 5: Require(map.HasEvidence("machine-register"),"Registry not recorded");break;
                    case 6:
                        Require(mission.PanelOpen,"Station choices missing");Require(!mission.SubmitStation("P-02")&&!mission.StationConfirmed,"Wrong station accepted");Require(!mission.SubmitStation("P-04")&&!mission.StationConfirmed,"Wrong station accepted");
                        phase=4;settledAt=EditorApplication.timeSinceStartup+.8;ScreenCapture.CaptureScreenshot(FactoryInvestigationMapBuilder.ReworkOutput+"/04-station-feedback.png");return;
                    case 7: Require(map.HasEvidence("revision-log"),"Archive record not added");break;
                    case 8:
                        Require(mission.PanelOpen,"Revision choices missing");Require(!mission.SubmitRevision(0)&&!mission.ApprovalConfirmed,"Incorrect time accepted");Require(!mission.SubmitRevision(2)&&!mission.ApprovalConfirmed,"Incorrect station accepted");
                        phase=4;settledAt=EditorApplication.timeSinceStartup+.8;ScreenCapture.CaptureScreenshot(FactoryInvestigationMapBuilder.ReworkOutput+"/05-archive-feedback.png");return;
                    case 9:
                        Require(mission.PanelOpen&&mission.CompleteMaintenance()&&mission.WorkCompleted,"Maintenance refused");Require(!mission.gateLeaf.activeSelf&&mission.gateLink.activated&&mission.statusLamp.sharedMaterial==mission.runningMaterial&&mission.inventory.HasInvestigationDocument("Teknik kat yetkisi"),"Gate/status/inventory did not update");
                        Require(CanReach(mission.upperDestination.position),"Upper landing still unreachable after unlock");report.Add("PASS work order closed; visible line state changed; gate/link unlocked; upper route exists");break;
                    case 10: phase=3;deadline=EditorApplication.timeSinceStartup+18;return;
                }
                report.Add("PASS walked and picked: "+spot.title);index++;BeginWalk();return;
            }
            if(phase==4)
            {
                if(EditorApplication.timeSinceStartup<settledAt)return;
                if(index==6){Require(mission.SubmitStation("P-03")&&mission.StationConfirmed,"Correct station rejected");report.Add("PASS both station errors recoverable; P-03 confirmed");}
                else {Require(mission.SubmitRevision(1)&&mission.ApprovalConfirmed&&mission.inventory.HasInvestigationDocument("Onay B-17"),"Correct revision rejected");report.Add("PASS both archive errors recoverable; approval carried in inventory");}
                report.Add("PASS walked and picked: "+spot.title); index++;BeginWalk(); return;
            }
            if(phase==3&&mission.Arrived)
            {
                Require(map.currentFloor==1,"Arrival did not activate technical floor");report.Add("PASS clicked stair access, physically walked to upper landing and reached ending / B-17 objective");
                ScreenCapture.CaptureScreenshot(FactoryInvestigationMapBuilder.ReworkOutput+"/06-technical-arrival.png");Finish(true,null);
            }
        }
        catch(Exception e){Finish(false,e.Message);}
    }
    private static void Finish(bool ok,string reason)
    {
        EditorApplication.update-=Tick;if(map!=null){map.player.Stop();map.player.Agent.speed=originalSpeed;map.player.Agent.acceleration=originalAcceleration;}Time.timeScale=originalTimeScale;
        Result=ok?"PASS end-to-end mission via real walking, camera picking, wrong-answer recovery and upper-floor arrival":"FAIL "+reason;
        Directory.CreateDirectory(FactoryInvestigationMapBuilder.ReworkOutput);File.WriteAllLines(FactoryInvestigationMapBuilder.ReworkOutput+"/play-mode-mission.txt",new[]{Result}.Concat(report));Debug.Log("[Factory rework] "+Result);
    }
    private static void Require(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
}
