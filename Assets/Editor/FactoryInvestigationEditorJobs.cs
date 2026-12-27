using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

/// <summary>Local editor job mailbox for reproducible generation and verification. No runtime dependency.</summary>
[InitializeOnLoad]
public static class FactoryInvestigationEditorJobs
{
    [Serializable] private sealed class Request { public string action; public int floor; public string path; }
    [Serializable] private sealed class Result { public bool success; public string action; public string message; }
    private const string RequestPath = "Temp/FactoryInvestigationCommand.json";
    private const string ResultPath = "Temp/FactoryInvestigationResult.json";
    static FactoryInvestigationEditorJobs()
    {
        if (AssetDatabase.IsAssetImportWorkerProcess()) return;
        EditorApplication.update += Tick;
    }

    private static void Tick()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating || !File.Exists(RequestPath)) return;
        var request = JsonUtility.FromJson<Request>(File.ReadAllText(RequestPath));
        File.Delete(RequestPath);
        try
        {
            string message;
            switch (request.action)
            {
                case "art-p03-install": FactoryPressArtInstaller.Install(); message = "Approved P03 hero model installed and captured."; break;
                case "art-p03-capture": FactoryPressArtInstaller.Capture(); message = "P03 captures saved."; break;
                case "art-p03-refine": FactoryPressArtInstaller.Refine(); message = "P03 orientation and readibility refined."; break;
                case "art-r13-install": FactoryProductionArtInstaller.Install(); message = "Production hall art installed and captured."; break;
                case "art-r13-reopen": EditorSceneManager.OpenScene(FactoryInvestigationMapBuilder.ReworkScene); message = "Reopened the last saved rework scene for art installation retry."; break;
                case "art-r13-capture": FactoryProductionArtInstaller.Capture(); message = "Production hall review captured."; break;
                case "art-r13-axes": message = FactoryProductionArtInstaller.AuditOrientation(); break;
                case "art-r13-hold": FactoryProductionArtInstaller.RestorePreReview(); message = "First art review preserved; playable baseline restored for model-only approval."; break;
                case "rework-build": FactoryInvestigationMapBuilder.BuildRework(); message = "Factory rework generated and saved."; break;
                case "rework-peripheral-build": FactoryInvestigationMapBuilder.RebuildPeripheralRooms(); message = "Peripheral rooms rebuilt, organized and navigation-tested."; break;
                case "rework-peripheral-review": message = FactoryInvestigationMapBuilder.ReviewPeripheralLayout(); break;
                case "rework-peripheral-restore": FactoryInvestigationMapBuilder.RestorePeripheralSnapshot(request.path); message = "Factory room snapshot restored."; break;
                case "rework-smoke": FactoryReworkPlayValidation.Begin(); message = "Mission walking and interaction validation started."; break;
                case "rework-validate": message = FactoryInvestigationMapBuilder.ValidateRework(); break;
                case "rework-capture": FactoryInvestigationMapBuilder.CaptureRework(); message = "Rework captures saved."; break;
                case "rework-player-build": message = FactoryInvestigationMapBuilder.BuildReworkPlayer(); break;
                case "open-hall-build": FactoryInvestigationMapBuilder.BuildOpenHall(); message = "Open production hall created."; break;
                case "open-hall-refine": FactoryInvestigationMapBuilder.RefineOpenHall(); message = "Open hall placements refined and rebaked."; break;
                case "open-hall-validate": message = FactoryInvestigationMapBuilder.ValidateOpenHall(); break;
                case "open-hall-capture": FactoryInvestigationMapBuilder.CaptureOpenHall(); message = "Open hall captured."; break;
                case "vize-prepare": FactoryVizeSliceBuilder.Prepare(); message = "Separate four-room production baseline prepared; final story and art pending."; break;
                case "vize-validate": message = FactoryVizeSliceBuilder.Validate(); break;
                case "vize-capture": FactoryVizeSliceBuilder.Capture(); message = "Vize baseline previews captured."; break;
                case "build": FactoryInvestigationMapBuilder.Build(); message = "Map generated and saved."; break;
                case "camera-study": FactoryInvestigationCameraStudyBuilder.Build(); message = "Separate step-one camera study scene saved."; break;
                case "camera-capture": FactoryInvestigationCameraStudyBuilder.CaptureAndValidate(); message = "Three camera study shots rendered and validated."; break;
                case "camera-smoke": FactoryInvestigationCameraStudyValidation.Begin(); message = "Camera play-mode checks started."; break;
                case "camera-doors": FactoryInvestigationDoorCameraBuilder.Build(); message = "Automatic cameras prepared for 17 room doors."; break;
                case "door-validate": message = FactoryInvestigationDoorCameraValidation.Validate(); break;
                case "door-smoke": FactoryInvestigationDoorCameraValidation.Begin(); message = "Door camera walking checks started."; break;
                case "door-capture": FactoryInvestigationDoorCameraValidation.Capture(); message = "Door camera reference images rendered."; break;
                case "npc-install": FactoryInvestigationNpcInstaller.UpdateScenes(); message = "Six unique story NPCs updated across factory and camera scenes."; break;
                case "chapter-one-npc-build": ChapterOneNpcSetup.Build(); message = "The three Chapter One storybook NPC prefabs were built and rendered."; break;
                case "chapter-one-npc-install": FactoryChapterOneNpcInstaller.Install(); message = "Chapter One NPCs are placed and validated in FactoryRework."; break;
                case "chapter-one-portrait-bind": ChapterOneNpcSetup.BindDialoguePortraits(); message = "All three dialogue portraits are bound to their NPC identities."; break;
                case "chapter-one-portrait-preview": message = ChapterOneNpcSetup.PreviewDialogue(request.floor); break;
                case "npc-validate": message = FactoryInvestigationNpcInstaller.ValidateOpenScene(); break;
                case "npc-capture": FactoryInvestigationNpcInstaller.CaptureRoster(); message = "NPC roster preview rendered."; break;
                case "memorial-grave-refresh": message = FactoryChapterOnePolishInstaller.RefreshGravePrefab(); break;
                case "surface-finish-refresh": message = FactoryChapterOnePolishInstaller.RefreshMaterialFinish(); break;
                case "final-polish-install": message = FactoryChapterOnePolishInstaller.Install(); break;
                case "visual-capture": ScreenCapture.CaptureScreenshot(request.path); message = "Game view screenshot requested."; break;
                case "visual-room": message = FactoryVisualReview.MoveToRoom(request.path); break;
                case "visual-start": FactoryVisualReview.StartEntry(); message = "Title entry started."; break;
                case "refresh": AssetDatabase.Refresh(); message = "Assets refreshed."; break;
                case "validate": message = FactoryInvestigationValidation.Validate(); break;
                case "capture": FactoryInvestigationMapBuilder.Capture(); message = "Preview PNGs rendered."; break;
                case "deduction-preview": message = OpenDeductionPreview(); break;
                case "play": EditorApplication.isPlaying = true; message = "Entering Play mode."; break;
                case "stop": EditorApplication.isPlaying = false; message = "Leaving Play mode."; break;
                case "smoke": FactoryInvestigationValidation.BeginSmoke(); message = "Play-mode travel test started."; break;
                case "team-test": FactoryInvestigationTeamValidation.Begin(); message = "Original team quest regression started."; break;
                case "team-ui":
                    var originalUI = Object.FindFirstObjectByType<FactoryAdventureSystem>();
                    if (!EditorApplication.isPlaying || originalUI == null) throw new InvalidOperationException("Original UI preview needs Play mode.");
                    originalUI.Interact("technician");
                    ScreenCapture.CaptureScreenshot(FactoryInvestigationMapBuilder.PreviewRoot + "/original-team-dialogue.png");
                    message = "Original portrait dialogue opened and screenshot requested.";
                    break;
                case "floor": FactoryInvestigationMapBuilder.ViewFloor(request.floor); message = "Floor preview changed."; break;
                case "save": EditorSceneManager.SaveOpenScenes(); AssetDatabase.SaveAssets(); message = "Scene and assets saved."; break;
                case "status":
                    var map = Object.FindFirstObjectByType<FactoryInvestigationLevel>();
                    message = "scene=" + EditorSceneManager.GetActiveScene().path + "; playing=" + EditorApplication.isPlaying + "; paused=" + EditorApplication.isPaused + "; timeScale=" + Time.timeScale + "; map=" + (map != null) + "; smoke=" + FactoryInvestigationValidation.SmokeResult;
                    if (EditorApplication.isPlaying && map != null) message += "\n" + map.player.DescribePointer() + "\nLast click: " + map.player.LastClickDiagnosis;
                    message += "\nCamera study: " + FactoryInvestigationCameraStudyValidation.Result;
                    message += "\nDoor cameras: " + FactoryInvestigationDoorCameraValidation.Result;
                    break;
                default: throw new InvalidOperationException("Unknown investigation editor job: " + request.action);
            }
            File.WriteAllText(ResultPath, JsonUtility.ToJson(new Result { success = true, action = request.action, message = message }, true));
        }
        catch (Exception error)
        {
            File.WriteAllText(ResultPath, JsonUtility.ToJson(new Result { success = false, action = request.action, message = error.ToString() }, true));
            Debug.LogException(error);
        }
    }
    /// <summary>Opens the live deduction UI with sample chapter evidence. Play state only.</summary>
    private static string OpenDeductionPreview()
    {
        if (!EditorApplication.isPlaying) throw new InvalidOperationException("Deduction preview requires Play mode.");
        var level = Object.FindFirstObjectByType<FactoryInvestigationLevel>();
        if (level == null || !level.UsesChapterOneNotebook) throw new InvalidOperationException("FactoryRework chapter-one level is not ready.");
        level.ChapterMenu?.SkipForEditorPreview();
        level.ClosePanels();
        level.player.Stop();
        level.RecordEvidence("orhan-note", "Orhan'ın notu", "Bant 3'ün sayacına bak; giren hammaddeyle çıkan sevkiyat tutmuyor.");
        level.RecordEvidence("shift-printout", "Vardiya çıktısı", "22:08'de Merkez kartı giriş yaptı; 22:12–22:15 voltaj düşüşü var.");
        level.RecordEvidence("machine-log", "Makine sayacı logu", "Bant 3, 22:11'de durdurulmuştu.");
        level.RecordEvidence("clue-1", "Çelişkili sayaç ve turnike kaydı", "Bant 22:15'te çalışmıyordu.");
        level.RecordEvidence("black-glove", "Siyah lekeli eldiven", "Duş giderinde üst düzey üniformaya ait tuzlu, siyah kalıntılı eldiven.");
        level.RecordEvidence("orhan-secret-notebook", "Orhan'ın kayıp sevkiyat defteri", "500 kasa üretim; 120 şehre, 380 Bölüm 0'a.");
        level.RecordEvidence("clue-2", "İz silme ve kayıp sevkiyat", "Soyunma odasından geçilerek duşta iz temizlendi; Orhan sevkiyatı araştırıyordu.");
        level.RecordEvidence("true-medical-note", "Gerçek muayene notu", "Yanık izi yok, ensede sert darbe.");
        level.RecordEvidence("clue-3", "Gerçek ölüm nedeni", "Kasten darbe ve örtbas emri.");
        level.RecordEvidence("broken-access-card", "Kırık erişim kartı", "Orhan'ın tulumundan çıkan erişim kartı.");
        var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
        var section = typeof(FactoryInvestigationLevel).GetField("notebookSection", flags);
        section.SetValue(level, Enum.Parse(section.FieldType, "Deduction"));
        typeof(FactoryInvestigationLevel).GetField("notebookOpen", flags).SetValue(level, true);
        typeof(FactoryInvestigationLevel).GetField("unreadNotebookNotices", flags).SetValue(level, 0);
        EditorApplication.ExecuteMenuItem("Window/General/Game");
        return "Deduction board opened in Play mode with unsolved evidence connections.";
    }
}