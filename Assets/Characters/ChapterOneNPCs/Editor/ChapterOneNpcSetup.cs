using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;

/// <summary>Builds the three Chapter One NPC model prefabs using the playable goat's storybook pipeline.</summary>
public static class ChapterOneNpcSetup
{
    private const string Root = "Assets/Characters/ChapterOneNPCs";
    private const string ArtSource = "ArtSource/ChapterOneNPCs";
    private const string PortraitRoot = "Assets/Resources/Portraits/";
    private const string DefinitionRoot = "Assets/Investigation/NPCs/Definitions/";

    [MenuItem("Tools/Crew/Build Chapter One NPC Prefabs")]
    public static void Build()
    {
        BuildCharacter("Rifat_Badger", 2.03f);
        BuildCharacter("Nermin_Stork", 2.36f);
        BuildCharacter("Ziya_Turtle", 1.74f);
    }

    private static void BuildCharacter(string name, float height)
    {
        GoatWorkerSetup.BuildStorybookModel(
            Root + "/Generated/" + name,
            Root + "/Models/" + name + ".fbx",
            Root + "/" + name + ".json",
            Root + "/Prefabs/" + name + ".prefab",
            name,
            height,
            ArtSource + "/" + name + "_UnityImport.txt",
            ArtSource + "/" + name + "_UnityPreview.png");
    }

    [MenuItem("Tools/Crew/NPCs/Bind Chapter One Dialogue Portraits")]
    public static void BindDialoguePortraits()
    {
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        BindPortrait("NPC_SUPERVISOR", "RifatPortrait");
        BindPortrait("NPC_MEDIC", "NerminPortrait");
        BindPortrait("NPC_TECHNICIAN", "ZiyaPortrait");
        AssetDatabase.SaveAssets();
    }

    private static void BindPortrait(string id, string name)
    {
        string path = PortraitRoot + name + ".png";
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null) throw new InvalidOperationException("Missing dialogue portrait: " + path);
        importer.textureType = TextureImporterType.Default;
        importer.alphaSource = TextureImporterAlphaSource.FromInput;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.maxTextureSize = 1024;
        importer.filterMode = FilterMode.Bilinear;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.SaveAndReimport();
        var portrait = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        var definition = AssetDatabase.LoadAssetAtPath<InvestigationNpcDefinition>(DefinitionRoot + id + ".asset");
        if (definition == null || portrait == null) throw new InvalidOperationException("Missing portrait binding: " + id);
        definition.dialoguePortrait = portrait;
        EditorUtility.SetDirty(definition);
    }

    public static string PreviewDialogue(int character)
    {
        if (!EditorApplication.isPlaying) throw new InvalidOperationException("Enter Play mode to preview dialogue.");
        var ids = new[] { "NPC_SUPERVISOR", "NPC_MEDIC", "NPC_TECHNICIAN" };
        var filenames = new[] { "Rifat_Dialogue", "Nermin_Dialogue", "Ziya_Dialogue" };
        if (character < 0 || character >= ids.Length) throw new ArgumentOutOfRangeException(nameof(character));
        var level = UnityEngine.Object.FindFirstObjectByType<FactoryInvestigationLevel>();
        var identity = level.GetComponentsInChildren<InvestigationNpcIdentity>().Single(npc => npc.StableId == ids[character]);
        var inventory = FactoryAdventureSystem.Instance;
        level.ClosePanels();
        level.maintenanceInvestigation.CloseChoice();
        if (!level.player.Agent.Warp(identity.interaction.approach.position))
            throw new InvalidOperationException("The character's approach point cannot be reached.");
        var cameraOffset = new Vector3(-17, 25, -22);
        level.sceneCamera.transform.SetPositionAndRotation(level.player.transform.position + cameraOffset, Quaternion.LookRotation(-cameraOffset));
        identity.interaction.Interact();
        var portraitField = typeof(FactoryAdventureSystem).GetField("observationPortrait", BindingFlags.Instance | BindingFlags.NonPublic);
        var actual = portraitField?.GetValue(inventory) as Texture2D;
        var expected = identity.definition.dialoguePortrait;
        if (!FactoryAdventureSystem.PanelOpen || expected == null || actual != expected)
            throw new InvalidOperationException("Incorrect dialogue portrait for " + identity.definition.displayName);
        const string output = "Builds/FactoryRework/NPCs";
        Directory.CreateDirectory(output);
        ScreenCapture.CaptureScreenshot(output + "/" + filenames[character] + ".png");
        return "PASS " + identity.definition.displayName + " / " + actual.name + " selected by the normal witness interaction.";
    }
}
