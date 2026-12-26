using UnityEngine;

/// <summary>One persistent character identity, independent of its current visual model.</summary>
[CreateAssetMenu(menuName = "Investigation/NPC Definition")]
public sealed class InvestigationNpcDefinition : ScriptableObject
{
    [Tooltip("Permanent story ID. Keep this unchanged when replacing a model or renaming a character.")]
    public string npcId;
    public string displayName;
    [TextArea] public string storyRole;
    public Color placeholderColor = Color.white;
    [Tooltip("Optional visual-only prefab. Leave empty to use this character's coloured stickman.")]
    public GameObject modelPrefab;
    [Tooltip("Transparent portrait displayed when this character speaks in a dialogue.")]
    public Texture2D dialoguePortrait;
    public Vector3 modelLocalPosition;
    public Vector3 modelLocalEulerAngles;
    public Vector3 modelLocalScale = Vector3.one;
}
