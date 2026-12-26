using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;

public static class FactoryInvestigationDoorCameraValidation
{
    private static InvestigationRoomCameraController controller;
    private static int roomIndex, phase, transitionsBeforeWalk;
    private static Vector3 target, lastPosition;
    private static double deadline;
    private static float speed, acceleration;
    private static readonly List<string> report = new List<string>();
    public static string Result { get; private set; }

    public static string Validate()
    {
        var rig = Object.FindFirstObjectByType<InvestigationRoomCameraController>();
        Require(rig != null && rig.rooms.Length == 17, "Expected 17 doorway camera setups.");
        int samples = 0;
        foreach (var view in rig.rooms)
        {
            Require(view.shots.Length >= 4 && view.interior.GetComponentsInChildren<Collider>(true).Length == 0, "Interior previews must not alter collisions.");
            Rect b = view.room.footprint;
            foreach (float aspect in new[] { 16f / 9, 16f / 10, 4f / 3 })
            {
                float savedAspect = rig.level.sceneCamera.aspect; rig.level.sceneCamera.aspect = aspect;
                for (float x = b.xMin + .7f; x < b.xMax - .5f; x += 1.25f)
                for (float z = b.yMin + .7f; z < b.yMax - .5f; z += 1.25f)
                {
                    Vector3 point = new Vector3(x, view.room.floor * 8, z);
                    if (!NavMesh.SamplePosition(point, out var hit, .25f, NavMesh.AllAreas)) continue;
                    int band = view.Depth(point) > 6.3f ? 1 : 0;
                    int shot = rig.ChooseShot(view, point, band, -1);
                    Require(InvestigationRoomCameraController.Fits(view.shots[shot], point, aspect, .04f),
                        view.room.roomId + ": uncovered walkable point " + point + " at aspect " + aspect);
                    samples++;
                }
                rig.level.sceneCamera.aspect = savedAspect;
            }
            int index = Array.IndexOf(rig.rooms, view);
            Vector3 near = view.doorway - Vector3.forward * view.inwardSign * .55f;
            Require(rig.ResolveRoom(near, view.room.floor, -1) == index, "Door approach did not enter " + view.room.roomId);
            foreach (float depth in new[] { -.7f, -1.1f, -.6f, -1.3f, -.7f })
                Require(rig.ResolveRoom(view.doorway + Vector3.forward * view.inwardSign * depth, view.room.floor, index) == index, "Door boundary oscillates in " + view.room.roomId);
            Require(rig.ResolveRoom(view.doorway - Vector3.forward * view.inwardSign * 1.9f, view.room.floor, index) == -1, "Door exit did not release " + view.room.roomId);
            Require(rig.ResolveRoom(near + Vector3.right * 3, view.room.floor, -1) == -1, "Room camera activated through a solid wall.");
            Require(rig.ResolveRoom(near, view.room.floor == 0 ? 1 : 0, -1) == -1, "Camera activated on another floor.");
        }
        string result = "PASS: 17 doors, entrance/exit hysteresis, wall and floor isolation; " + samples + " walkable full-figure framing samples across 16:9, 16:10 and 4:3.";
        Directory.CreateDirectory(FactoryInvestigationDoorCameraBuilder.Output);
        File.WriteAllText(FactoryInvestigationDoorCameraBuilder.Output + "/validation.txt", result);
        return result;
    }

    public static void Begin()
    {
        Require(EditorApplication.isPlaying, "Door walking checks need Play mode.");
        controller = Object.FindFirstObjectByType<InvestigationRoomCameraController>();
        Require(controller != null, "Automatic door-camera scene is not open.");
        report.Clear(); roomIndex = 0; phase = 0; Result = "Running";
        var agent = controller.level.player.Agent; speed = agent.speed; acceleration = agent.acceleration;
        agent.speed = 14; agent.acceleration = 80;
        EditorApplication.update -= Tick;
        PrepareRoom(); EditorApplication.update += Tick;
    }

    private static void PrepareRoom()
    {
        var view = controller.rooms[roomIndex];
        var level = controller.level;
        level.player.Stop(); level.ClosePanels();
        Require(level.player.Agent.Warp(view.doorway - Vector3.forward * view.inwardSign * 2.4f), "Test could not reach corridor start.");
        level.ApplyFloor(view.room.floor); controller.RefreshCamera();
        Require(controller.ActiveRoom == null && level.sceneCamera.orthographic, "Corridor did not use isometric follow.");
        target = view.doorway + Vector3.forward * view.inwardSign * 9.4f;
        Require(level.player.WalkTo(target), "No complete room-entry path for " + view.room.roomId);
        transitionsBeforeWalk = controller.TransitionCount; phase = 0;
        lastPosition = level.player.transform.position; deadline = EditorApplication.timeSinceStartup + 8;
    }

    private static void Tick()
    {
        try
        {
            Require(EditorApplication.isPlaying && controller != null, "Play mode ended during door checks.");
            var view = controller.rooms[roomIndex]; var level = controller.level; var agent = level.player.Agent;
            controller.RefreshCamera();
            Require(Vector3.Distance(level.player.transform.position, lastPosition) < 1.5f, "Camera change teleported the character.");
            lastPosition = level.player.transform.position;
            if (view.Depth(lastPosition) > 0 && phase == 0)
            {
                Require(controller.ActiveRoom == view && !level.sceneCamera.orthographic, "Door crossing did not activate the room camera.");
                Require(Vector3.Distance(agent.pathEndPosition, target) < .5f, "Camera cut changed the walking destination.");
            }
            if (agent.pathPending || Vector3.Distance(lastPosition, target) > .6f)
            {
                Require(EditorApplication.timeSinceStartup < deadline, "Walk timed out in " + view.room.roomId + " phase " + phase);
                return;
            }
            if (phase == 0)
            {
                Require(controller.ActiveRoom == view && level.CameraOverrideActive, "Interior camera did not remain active.");
                Require(InvestigationRoomCameraController.Fits(view.shots[controller.ActiveShotIndex], lastPosition, level.sceneCamera.aspect, .04f), "Player cropped at interior destination.");
                // Approach the door so its outward-facing composition exposes a clickable corridor floor.
                phase = 1; target = view.doorway + Vector3.forward * view.inwardSign * 2.5f;
                Require(level.player.WalkTo(target), "No return path to the door."); deadline = EditorApplication.timeSinceStartup + 8; return;
            }
            if (phase == 1)
            {
                Vector3 outside = view.doorway - Vector3.forward * view.inwardSign * 2.4f;
                Physics.SyncTransforms();
                Vector3 screen = level.sceneCamera.WorldToScreenPoint(outside);
                Require(screen.z > 0 && screen.x > 0 && screen.x < level.sceneCamera.pixelWidth && screen.y > 0 && screen.y < level.sceneCamera.pixelHeight,
                    view.room.roomId + ": corridor exit is outside the door camera frame.");
                bool resolved = level.player.TryResolvePointer(screen, out var spot, out var picked);
                Require(resolved && spot == null && Vector3.Distance(picked, outside) < .15f,
                    view.room.roomId + ": perspective click ray cannot reach the corridor floor. resolved=" + resolved + " spot=" + (spot != null ? spot.title : "none") + " picked=" + picked + " target=" + outside + " ray=" +
                    string.Join(" -> ", Physics.RaycastAll(level.sceneCamera.ScreenPointToRay(screen), 100, level.ClickMask, QueryTriggerInteraction.Collide).OrderBy(x => x.distance).Take(6).Select(x => x.collider.name + " " + x.point)));
                phase = 2; target = outside;
                Require(level.player.WalkTo(picked), "Could not walk to the corridor target picked through the room camera.");
                deadline = EditorApplication.timeSinceStartup + 8; return;
            }
            Require(controller.ActiveRoom == null && !level.CameraOverrideActive && level.sceneCamera.orthographic, "Exit did not restore isometric follow.");
            Require(Quaternion.Angle(level.sceneCamera.transform.rotation, controller.baselineRotation) < .1f, "Isometric camera angle was not restored.");
            Require(controller.TransitionCount > transitionsBeforeWalk, "No automatic transitions happened.");
            report.Add("PASS " + view.room.roomId + ": continuous walk in/out, destination preserved, no teleport, perspective exit picking, isometric restored.");
            if (++roomIndex < controller.rooms.Length) { PrepareRoom(); return; }
            Require(Object.FindFirstObjectByType<FactoryAdventureSystem>() != null && level.player.GetComponent<FactoryGame>() != null, "Original team gameplay systems missing.");
            Result = "PASS all 17 room entrances/exits, perspective picking, stable destinations and original gameplay presence.";
            report.Add(Result); Finish();
            level.player.Agent.Warp(new Vector3(-8, 0, .8f)); level.ApplyFloor(0); controller.RefreshCamera();
        }
        catch (Exception error) { Result = "FAIL " + error.Message; report.Add(Result); Finish(); Debug.LogException(error); }
    }

    private static void Finish()
    {
        EditorApplication.update -= Tick;
        if (controller != null) { controller.level.player.Stop(); controller.level.player.Agent.speed = speed; controller.level.player.Agent.acceleration = acceleration; }
        Directory.CreateDirectory(FactoryInvestigationDoorCameraBuilder.Output);
        File.WriteAllText(FactoryInvestigationDoorCameraBuilder.Output + "/play-mode-validation.txt", string.Join("\n", report));
    }

    public static void Capture()
    {
        Require(!EditorApplication.isPlaying, "Stop Play mode before rendering references.");
        var rig = Object.FindFirstObjectByType<InvestigationRoomCameraController>();
        Require(rig != null, "Door camera scene is not open.");
        Directory.CreateDirectory(FactoryInvestigationDoorCameraBuilder.Output);
        foreach (var sample in new[] {
            ("01-corridor", new Vector3(-8, 0, .8f)), ("02-doorway", new Vector3(-8, 0, 3.4f)),
            ("03-room", new Vector3(-9, 0, 12)), ("04-evidence", new Vector3(-8, 0, 13.2f)),
            ("05-exit", new Vector3(-8, 0, .8f)) })
        {
            rig.level.player.transform.position = sample.Item2; rig.level.ApplyFloor(0); rig.RefreshCamera();
            rig.level.sceneCamera.aspect = 16f / 9;
            FactoryInvestigationMapBuilder.Render(rig.level.sceneCamera, FactoryInvestigationDoorCameraBuilder.Output + "/" + sample.Item1 + ".png", 1920, 1080);
        }
        // Capture is reversible and does not change the saved scene.
        rig.level.player.transform.position = new Vector3(-8, 0, .8f); rig.level.ApplyFloor(0); rig.RefreshCamera();
    }

    private static void Require(bool ok, string message) { if (!ok) throw new InvalidOperationException(message); }
}
