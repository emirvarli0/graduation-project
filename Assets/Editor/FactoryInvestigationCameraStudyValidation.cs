using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

/// <summary>Exercises fixed compositions during real agent travel and restores the original camera.</summary>
public static class FactoryInvestigationCameraStudyValidation
{
    private static InvestigationCameraStudy study;
    private static int shot;
    private static Vector3 start, target;
    private static double deadline;
    private static readonly List<string> report = new List<string>();
    public static string Result { get; private set; }

    public static void Begin()
    {
        if (!EditorApplication.isPlaying) throw new InvalidOperationException("Camera checks need Play mode.");
        study = Object.FindFirstObjectByType<InvestigationCameraStudy>();
        if (study == null) throw new InvalidOperationException("Open the camera study first.");
        report.Clear(); shot = 0; Result = "Running";
        EditorApplication.update -= Tick;
        BeginShot();
        EditorApplication.update += Tick;
    }

    private static void BeginShot()
    {
        study.SelectShot(shot);
        start = study.level.player.transform.position;
        target = start + (shot == 0 ? Vector3.right * 2 : Vector3.back * 2);
        Require(study.level.player.WalkTo(target), "No complete walking path for shot " + (shot + 1));
        deadline = EditorApplication.timeSinceStartup + 8;
    }

    private static void Tick()
    {
        try
        {
            Require(EditorApplication.isPlaying && study != null, "Play mode ended during camera checks.");
            var camera = study.level.sceneCamera;
            var authored = study.shots[shot];
            Require(!camera.orthographic && study.level.CameraOverrideActive, "Perspective override was lost.");
            Require(Vector3.Distance(camera.transform.position, authored.position) < .01f, "Fixed camera moved during walking.");
            Require(Quaternion.Angle(camera.transform.rotation, Quaternion.LookRotation(authored.lookAt - authored.position)) < .1f, "Fixed camera rotation changed.");
            var agent = study.level.player.Agent;
            if (agent.pathPending || Vector3.Distance(study.level.player.transform.position, target) > .65f)
            {
                Require(EditorApplication.timeSinceStartup < deadline, "Walking timed out in shot " + (shot + 1));
                return;
            }
            Require(Vector3.Distance(start, study.level.player.transform.position) > 1.25f, "Player did not travel.");
            report.Add("PASS shot " + (shot + 1) + ": real NavMeshAgent travel with fixed perspective pose.");
            if (++shot < study.shots.Length) { BeginShot(); return; }
            study.UseFollowCamera();
            Require(!study.level.CameraOverrideActive && !study.useStudyCamera, "Follow override did not release.");
            Require(camera.orthographic == study.baselineOrthographic && Mathf.Abs(camera.fieldOfView - study.baselineFov) < .01f, "Original projection was not restored.");
            Require(Quaternion.Angle(camera.transform.rotation, study.baselineRotation) < .1f, "Original camera angle was not restored.");
            Require(Vector3.Distance(camera.transform.position - study.level.player.transform.position, study.baselineOffset) < .01f, "Original following offset was not restored.");
            Require(!study.interiorPreview.activeSelf, "Preview ceiling remained active in follow mode.");
            Require(Object.FindFirstObjectByType<FactoryAdventureSystem>() != null && study.level.player.GetComponent<FactoryGame>() != null, "Original team gameplay is missing.");
            report.Add("PASS original projection, rotation, following offset and preview visibility restored; original team systems present.");
            Result = "PASS all three fixed cameras, agent travel, and original camera restoration.";
            report.Add(Result);
            Finish();
            study.SelectShot(1);
        }
        catch (Exception error)
        {
            Result = "FAIL " + error.Message;
            report.Add(Result); Finish(); Debug.LogException(error);
        }
    }

    private static void Finish()
    {
        EditorApplication.update -= Tick;
        Directory.CreateDirectory(FactoryInvestigationCameraStudyBuilder.Output);
        File.WriteAllText(FactoryInvestigationCameraStudyBuilder.Output + "/play-mode-validation.txt", string.Join("\n", report));
    }
    private static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
