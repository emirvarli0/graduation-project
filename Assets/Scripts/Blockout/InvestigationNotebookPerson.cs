using System.Collections.Generic;
using UnityEngine;

/// <summary>Notebook data for a persistent NPC identity. Conversations are collected at the actual dialogue entry point.</summary>
internal sealed class InvestigationNotebookPerson
{
    internal readonly InvestigationNpcDefinition Definition;
    internal readonly string WorkArea;
    internal readonly string[] EvidenceIds;
    internal readonly List<KeyValuePair<string, string>> Conversations = new List<KeyValuePair<string, string>>();
    internal RenderTexture GraphitePortrait;

    internal InvestigationNotebookPerson(InvestigationNpcDefinition definition, string workArea, params string[] evidenceIds)
    {
        Definition = definition;
        WorkArea = workArea;
        EvidenceIds = evidenceIds;
    }

    internal bool Met => Conversations.Count > 0;

    internal bool AddConversation(string text, bool legacyWorkOrder)
    {
        if (string.IsNullOrWhiteSpace(text)) return false;
        string title = legacyWorkOrder ? "Vardiya kaydı / WO-17" : "Görüşme notu";
        foreach (var entry in Conversations)
            if (entry.Key == title && entry.Value == text) return false;

        Conversations.Add(new KeyValuePair<string, string>(title, text));
        return true;
    }
}
