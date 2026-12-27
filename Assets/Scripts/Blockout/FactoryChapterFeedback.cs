using System.Collections.Generic;
using UnityEngine;

/// <summary>Queued diegetic completion feedback. It waits until an open dialogue or puzzle is dismissed.</summary>
public sealed class FactoryChapterFeedback : MonoBehaviour
{
    private struct Notice { public string heading, detail; public bool puzzle; }
    private readonly Queue<Notice> pending=new Queue<Notice>();
    private FactoryInvestigationLevel level;
    private AudioSource audioSource;
    private Notice current;
    private float visibleUntil, appearedAt;
    private GUIStyle headingStyle,detailStyle;
    public void Initialize(FactoryInvestigationLevel owner){level=owner;audioSource=gameObject.AddComponent<AudioSource>();audioSource.playOnAwake=false;audioSource.spatialBlend=0;audioSource.volume=.64f;}
    public void Puzzle(string title,string detail)
    {
        pending.Enqueue(new Notice{heading="BULMACA TAMAMLANDI",detail=detail,puzzle=true});
        var sound=Resources.Load<AudioClip>("Audio/PuzzleComplete"); if(sound!=null && audioSource!=null)audioSource.PlayOneShot(sound);
    }
    public void Task(string title)=>pending.Enqueue(new Notice{heading="GÖREV TAMAMLANDI",detail=title,puzzle=false});
    private void Update()
    {
        if(level==null||level.PanelOpen||level.ChapterMenu!=null&&level.ChapterMenu.BlocksGame)return;
        if(Time.unscaledTime<visibleUntil||pending.Count==0)return;
        current=pending.Dequeue();appearedAt=Time.unscaledTime;visibleUntil=appearedAt+(current.puzzle?4.2f:3.1f);
        AudioClip sound=Resources.Load<AudioClip>(current.puzzle?"Audio/PuzzleComplete":"Audio/TaskComplete");
        if(sound!=null&&!current.puzzle)audioSource.PlayOneShot(sound);
    }
    private void OnGUI()
    {
        if(level==null||level.PanelOpen||Time.unscaledTime>=visibleUntil)return;
        if(headingStyle==null)
        {
            headingStyle=IndustrialUiArt.StableText(new GUIStyle(GUI.skin.label){font=IndustrialUiArt.Heading,fontSize=15,normal={textColor=new Color32(183,221,168,255)}});
            detailStyle=IndustrialUiArt.StableText(new GUIStyle(GUI.skin.label){fontSize=15,wordWrap=true,normal={textColor=InvestigationHudSkin.Text}});
        }
        float width=Mathf.Min(467,Screen.width-42),height=84;
        float slide=Mathf.SmoothStep(0,1,Mathf.Clamp01((Time.unscaledTime-appearedAt)/.27f));
        Rect rect=new Rect((Screen.width-width)*.5f,18-14*(1-slide),width,height);
        InvestigationHudSkin.Panel(rect);IndustrialUiArt.Fill(new Rect(rect.x+7,rect.y+12,3,rect.height-24),new Color32(140,188,125,255));
        IndustrialPuzzleUi.Disc(new Vector2(rect.x+30,rect.y+28),12,new Color32(58,100,75,255));
        IndustrialPuzzleUi.Line(new Vector2(rect.x+24,rect.y+28),new Vector2(rect.x+29,rect.y+33),2.5f,IndustrialUiArt.Parchment);
        IndustrialPuzzleUi.Line(new Vector2(rect.x+29,rect.y+33),new Vector2(rect.x+37,rect.y+23),2.5f,IndustrialUiArt.Parchment);
        IndustrialUiArt.Label(new Rect(rect.x+50,rect.y+10,rect.width-62,24),current.heading,headingStyle);
        IndustrialUiArt.Label(new Rect(rect.x+50,rect.y+35,rect.width-63,43),current.detail,detailStyle);
        IndustrialUiArt.Fill(new Rect(rect.x+12,rect.yMax-5,(rect.width-24)*Mathf.Clamp01((visibleUntil-Time.unscaledTime)/(visibleUntil-appearedAt)),2),new Color32(139,183,124,255));
    }
}
