using UnityEngine;

/// <summary>Shared frame for mini puzzle windows: one open at a time, evidence lock, Reset, Back and a late hint.</summary>
[RequireComponent(typeof(InvestigationSpot))]
public abstract class InvestigationPuzzlePanel : MonoBehaviour
{
    public static bool AnyOpen => open != null;
    private static InvestigationPuzzlePanel open;

    [Tooltip("Evidence needed before the puzzle can be opened.")]
    public string requiredEvidence;
    [TextArea(2, 4)] public string notReadyText;

    public bool Solved { get; private set; }
    public bool IsOpen => open == this;
    protected string feedback = "";
    protected GUIStyle body, button;
    private GUIStyle heading;
    private Texture2D panel;
    private float openedAt;

    protected abstract string Heading { get; }
    protected abstract string Instructions { get; }
    protected abstract string Hint { get; }
    protected abstract string SolvedText { get; }
    /// <summary>Draw the puzzle below the instructions. Return false once a click closed the window.</summary>
    protected abstract bool DrawPuzzle(Rect area);
    protected abstract void ResetPieces();
    protected virtual bool CanReset => true;

    public virtual void Open(FactoryInvestigationLevel level, FactoryAdventureSystem inventory)
    {
        level.player.Stop();
        var spot = GetComponent<InvestigationSpot>();
        if (Solved) { inventory.ShowObservation(spot.title, SolvedText, true); return; }
        if (!string.IsNullOrEmpty(requiredEvidence) && !level.HasEvidence(requiredEvidence))
        {
            // Without its own lock text the spot just describes what is wrong with it.
            if (string.IsNullOrEmpty(notReadyText)) { level.RecordEvidence(spot.evidenceId, spot.title, spot.description); inventory.ShowObservation(spot, spot.description); }
            else inventory.ShowObservation(spot.title, notReadyText, true);
            return;
        }
        level.ClosePanels();
        open = this;
        openedAt = Time.unscaledTime;
        feedback = "";
    }

    public static void Close() => open = null;

    public void ResetPuzzle()
    {
        if (Solved) return;
        ResetPieces();
        feedback = "Her şey başlangıç konumunda.";
    }

    protected void MarkSolved()
    {
        Solved = true;
        Close();
    }

    protected virtual void Update()
    {
        if (open == this && InvestigationInput.EscapePressed) Close();
    }

    private void OnDisable()
    {
        if (open == this) Close();
    }

    private void OnGUI()
    {
        if (open != this) return;
        if (heading == null)
        {
            panel = new Texture2D(1, 1);
            panel.SetPixel(0, 0, new Color(.04f, .075f, .085f, .97f));
            panel.Apply();
            body = new GUIStyle(GUI.skin.label) { fontSize = 17, wordWrap = true, normal = { textColor = new Color(.91f, .89f, .81f) } };
            heading = new GUIStyle(body) { fontSize = 23, fontStyle = FontStyle.Bold, normal = { textColor = new Color(.96f, .78f, .46f) } };
            button = new GUIStyle(GUI.skin.button) { fontSize = 16 };
        }
        float w = Mathf.Min(760, Screen.width - 32), h = Mathf.Min(470, Screen.height - 32);
        Rect r = new Rect((Screen.width - w) / 2, (Screen.height - h) / 2, w, h);
        GUI.DrawTexture(r, panel);
        float x = r.x + 24, width = r.width - 48;
        GUI.Label(new Rect(x, r.y + 16, width, 34), Heading, heading);
        GUI.Label(new Rect(x, r.y + 56, width, 48), Instructions, body);
        // A move can solve the puzzle and close the window, so stop drawing right away.
        if (!DrawPuzzle(new Rect(x, r.y + 112, width, 240))) return;
        string hint = Time.unscaledTime - openedAt > 60f ? "Bakım el kitabı: " + Hint : "";
        GUI.Label(new Rect(x, r.y + 356, width, 48), feedback.Length > 0 ? feedback : hint, body);
        if (CanReset && GUI.Button(new Rect(x, r.yMax - 52, 130, 36), "Sıfırla", button)) ResetPuzzle();
        if (GUI.Button(new Rect(r.xMax - 154, r.yMax - 52, 130, 36), "Geri", button)) Close();
    }

    private void OnDestroy()
    {
        if (panel != null) Destroy(panel);
    }
}
