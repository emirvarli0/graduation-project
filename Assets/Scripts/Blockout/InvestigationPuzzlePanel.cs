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
    private GUIStyle heading, instruction, footerLabel;

    private float openedAt;
    private bool hintShown;
    protected enum MechanicCue { Click, Spark, Steam }
    private AudioSource mechanismAudio;
    private MechanicCue lastFault;
    private float faultEffectUntil;

    protected abstract string Heading { get; }
    protected abstract string Instructions { get; }
    protected abstract string Hint { get; }
    protected abstract string SolvedText { get; }
    /// <summary>Draw the puzzle below the instructions. Return false once a click closed the window.</summary>
    protected abstract bool DrawPuzzle(Rect area);
    protected abstract void ResetPieces();
    protected virtual bool CanReset => true;
    /// <summary>Set while a finished puzzle plays its last movement.</summary>
    protected virtual bool Locked => false;
    /// <summary>Puzzles with a modelled stage show sparks and steam on the model itself.</summary>
    protected virtual bool DrawsOwnFaults => false;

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
        hintShown = false;
        feedback = "";
    }

    public static void Close() => open = null;

    public void ResetPuzzle()
    {
        if (Solved || Locked) return;
        ResetPieces();
        feedback = "Her şey başlangıç konumunda.";
        PlayMechanicCue(MechanicCue.Click);
    }

    protected void MarkSolved()
    {
        Solved = true;
        if (!(this is InvestigationSupervisorDistraction)) FactoryInvestigationLevel.Instance?.ChapterFeedback?.Puzzle(Heading,SolvedText);
        Close();
    }

    protected virtual void Update()
    {
        if (open == this && InvestigationInput.EscapePressed) Close();
        if (open == this && InvestigationInput.HintPressed) hintShown = true;
    }

    private void OnDisable()
    {
        if (open == this) Close();
    }

    protected void PlayMechanicCue(MechanicCue cue)
    {
        if (cue != MechanicCue.Click)
        {
            lastFault = cue;
            faultEffectUntil = Time.unscaledTime + .45f;
        }

        string asset = cue == MechanicCue.Spark ? "ElectricalSnap" :
            cue == MechanicCue.Steam ? "SteamHiss" : "MachineClick";
        AudioClip clip = Resources.Load<AudioClip>("Audio/" + asset);
        if (clip == null) return;
        if (mechanismAudio == null)
        {
            mechanismAudio = gameObject.AddComponent<AudioSource>();
            mechanismAudio.playOnAwake = false;
            mechanismAudio.spatialBlend = 0;
            mechanismAudio.volume = .44f;
        }
        mechanismAudio.clip = clip;
        mechanismAudio.Play();
    }

    private void DrawMechanicFault(Rect panelRect, Rect work)
    {
        if (Event.current.type != EventType.Repaint || Time.unscaledTime >= faultEffectUntil) return;
        float remaining = Mathf.Clamp01((faultEffectUntil - Time.unscaledTime) / .45f);
        float timer = 1f - remaining;
        Vector2 origin = new Vector2(work.xMax - 18, work.y + 16);
        if (lastFault == MechanicCue.Spark)
        {
            Color warning = new Color(1f, .54f, .13f, remaining * .8f);
            IndustrialUiArt.Fill(new Rect(panelRect.x, panelRect.y, panelRect.width, 3), warning);
            IndustrialUiArt.Fill(new Rect(panelRect.xMax - 3, panelRect.y, 3, panelRect.height), warning);
            for (int i = 0; i < 7; i++)
            {
                float angle = i * 51.4f * Mathf.Deg2Rad;
                Vector2 direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                IndustrialPuzzleUi.Line(origin + direction * (5 + timer * 18),
                    origin + direction * (13 + timer * 35), 2, warning);
            }
        }
        else if (lastFault == MechanicCue.Steam)
        {
            for (int i = 0; i < 5; i++)
            {
                Vector2 point = origin + new Vector2(i * 6 - 26, -timer * 25 - i * 3);
                IndustrialPuzzleUi.Disc(point, 5 + timer * 11 + i,
                    new Color(.86f, .88f, .84f, remaining * .18f));
            }
        }
    }

    private bool FooterButton(Rect rect,string label,bool selected)
    {
        InvestigationHudSkin.Slot(rect,selected,rect.Contains(Event.current.mousePosition));
        IndustrialUiArt.Label(rect,label,footerLabel);
        return GUI.Button(rect,GUIContent.none,GUIStyle.none);
    }
    private void OnGUI()
    {
        if (open != this) return;
        if (heading == null)
        {
            body = new GUIStyle(GUI.skin.label)
            {
                fontSize = 16, wordWrap = true,
                normal = { textColor = IndustrialUiArt.Parchment }
            };
            heading = new GUIStyle(body)
            {
                font = IndustrialUiArt.Heading, fontSize = 22,
                normal = { textColor = InvestigationHudSkin.Text }
            };
            button = new GUIStyle(GUI.skin.label)
            {
                font = IndustrialUiArt.Heading, fontSize = 14,
                alignment = TextAnchor.MiddleCenter, wordWrap = true,
                normal = { textColor = IndustrialUiArt.Ink }
            };
            instruction = new GUIStyle(GUI.skin.label)
            {
                fontSize = 16, wordWrap = true,
                normal = { textColor = InvestigationHudSkin.Muted }
            };
            footerLabel=IndustrialUiArt.StableText(new GUIStyle(button){normal={textColor=InvestigationHudSkin.Text}});
        }

        float w = Mathf.Min(900, Screen.width - 32), h = Mathf.Min(585, Screen.height - 32);
        Rect r = new Rect((Screen.width - w) / 2, (Screen.height - h) / 2, w, h);
        IndustrialUiArt.Fill(new Rect(r.x + 5, r.y + 7, r.width, r.height), new Color32(10, 13, 16, 160));
        InvestigationHudSkin.Panel(r);
        Rect header = new Rect(r.x + 13, r.y + 12, r.width - 26, 86);
        InvestigationHudSkin.Slot(header,false,false);
        IndustrialUiArt.Fill(new Rect(header.x + 5, header.y + 8, 3, header.height - 16), IndustrialUiArt.Brass);
        IndustrialUiArt.Label(new Rect(header.x + 18, header.y + 6, header.width - 28, 29), Heading, heading);
        IndustrialUiArt.Label(new Rect(header.x + 18, header.y + 34, header.width - 28, 48), Instructions, instruction);

        float x = r.x + 24, width = r.width - 48;
        Rect work = new Rect(x, r.y + 109, width, Mathf.Max(110, r.height - 231));
        if (!DrawPuzzle(work)) return;
        if (!DrawsOwnFaults) DrawMechanicFault(r, work);

        bool showHint = hintShown || Time.unscaledTime - openedAt > 60f;
        IndustrialUiArt.Label(new Rect(x, r.yMax - 117, width, 32), feedback, body);
        if (showHint)
        {
            Rect note = new Rect(x, r.yMax - 83, width, 35);
            IndustrialUiArt.Fill(note, new Color32(58,67,57,235));
            IndustrialUiArt.Fill(new Rect(note.x,note.y,3,note.height), InvestigationHudSkin.Accent);
            IndustrialUiArt.Label(new Rect(note.x+8,note.y+1,note.width-16,note.height-2), "İpucu · " + Hint, body);
        }
        else IndustrialUiArt.Label(new Rect(x, r.yMax - 83, width, 34), "Takıldığında bakım el kitabını açabilirsin. [H]", body);
        if (FooterButton(new Rect(r.center.x-83,r.yMax-40,166,30), "İPUCU  [H]",hintShown)) hintShown = true;
        if (CanReset && FooterButton(new Rect(x, r.yMax - 40, 130, 30), "SIFIRLA", false)) ResetPuzzle();
        if (FooterButton(new Rect(r.xMax - 154, r.yMax - 40, 130, 30), "GERİ", false)) Close();
    }
}
