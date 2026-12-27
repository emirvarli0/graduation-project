using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

/// <summary>One live factory scene for the title, pause and animated front-door transitions.</summary>
[DefaultExecutionOrder(-100)]
public sealed class FactoryChapterMenu : MonoBehaviour
{
    private enum Page { Title, Entering, Playing, Paused, Options, Controls, Credits, ConfirmRestart, ConfirmQuit, ExitApproach, Exiting }
    private Page page = Page.Title, returnPage = Page.Title;
    private static bool startAfterReload;
    private FactoryInvestigationLevel level;
    private InvestigationReworkRoomCamera roomCamera;
    private bool sessionStarted, initialized;
    private Vector3 inside = new Vector3(-35f,0,-31.1f), outside = new Vector3(-35f,0,-40.1f);
    private Vector3 walkTarget;
    private GUIStyle title, subtitle, navigation, paragraph, section, creditName, creditRole, creditSmall;
    private float volume = 1f, musicVolume = 1f, menuReveal, exitStartedAt;
    private bool fullscreen;
    private bool entryRequested, titleRequested;
    private float fadeStarted, revealStarted = -10f;
    private const float FadeDuration = .65f;
    private Texture2D gradient;
    private FactoryMemorialStage memorial;
    private FactoryMenuAmbience ambience;
    private FactoryGameMusic music;
    private bool TitlePresentation => page == Page.Title || (returnPage == Page.Title && page != Page.Playing && page != Page.Entering && page != Page.Exiting && page != Page.ExitApproach);

    public bool BlocksGame => initialized && page != Page.Playing;
    public bool EntranceView => initialized && (page == Page.Title || page == Page.Entering || page == Page.Exiting ||
        (returnPage == Page.Title && (page == Page.Options || page == Page.Controls || page == Page.Credits || page == Page.ConfirmQuit || page == Page.ConfirmRestart)));

    public void Initialize(FactoryInvestigationLevel owner)
    {
        level=owner;
        roomCamera=GetComponent<InvestigationReworkRoomCamera>();
        BuildEntrance();
        memorial=gameObject.AddComponent<FactoryMemorialStage>(); memorial.Initialize(owner);
        ambience=gameObject.AddComponent<FactoryMenuAmbience>();
        music=gameObject.AddComponent<FactoryGameMusic>();
        musicVolume=PlayerPrefs.GetFloat("Factory.MusicVolume",1f);ambience.UserVolume=music.UserVolume=musicVolume;
        volume=PlayerPrefs.GetFloat("Factory.MasterVolume",1f);AudioListener.volume=volume;
        fullscreen=PlayerPrefs.GetInt("Factory.Fullscreen",Screen.fullScreen?1:0)!=0;
        initialized=true;
    }

    private void Start()
    {
        if(!initialized)return;
        level.player.Stop();level.player.Agent.enabled=false;
        level.player.transform.SetPositionAndRotation(outside,Quaternion.LookRotation(Vector3.forward));
        if(roomCamera!=null)roomCamera.SnapEntranceView();
        if(startAfterReload){startAfterReload=false;StartEntryWalk();}
        else {page=Page.Title;Time.timeScale=0f;}
    }

    public void GetEntranceShot(out Vector3 focus,out Quaternion rotation,out float size)
    {
        rotation=Quaternion.Euler(43f,-28f,0f);
        focus=page==Page.Entering||page==Page.Exiting?level.player.transform.position+Vector3.up*.5f:
            new Vector3(-35f,1f,-34.9f)-rotation*Vector3.right*4.2f;
        size=page==Page.Entering||page==Page.Exiting?10.6f:12.4f;
    }

    private void Update()
    {
        if(!initialized)return;
        memorial?.SetVisible(TitlePresentation);
        ambience.Audible=TitlePresentation&&!entryRequested;
        music.Audible=!TitlePresentation&&page!=Page.Exiting;music.Ducked=level.PanelOpen&&page!=Page.Options;
        if(entryRequested||titleRequested)
        {
            if(Time.unscaledTime-fadeStarted<FadeDuration)return;
            if(entryRequested){entryRequested=false;StartEntryWalk();}
            else {titleRequested=false;page=Page.Title;returnPage=Page.Title;Time.timeScale=0f;menuReveal=0;memorial?.SetVisible(true);revealStarted=Time.unscaledTime;}
            return;
        }
        if(page==Page.Playing)
        {
            if(InvestigationInput.EscapePressed&&!level.PanelOpen){page=Page.Paused;returnPage=Page.Paused;Time.timeScale=0f;menuReveal=0;}
            return;
        }
        if(page==Page.ExitApproach)
        {
            if(InvestigationInput.EscapePressed || Time.unscaledTime-exitStartedAt>35f || !level.player.Agent.isOnNavMesh)
            {level.player.Stop();page=Page.Playing;level.ShowToast("Çıkış yürüyüşü durdu. Kapıya yeniden tıklayabilirsin.");return;}
            if(Vector3.Distance(level.player.transform.position,inside)<.8f||
                (!level.player.Agent.pathPending&&level.player.Agent.remainingDistance<=.45f))BeginExitWalk();
            return;
        }
        if(page==Page.Entering||page==Page.Exiting)
        {
            Transform player=level.player.transform;
            Vector3 direction=walkTarget-player.position;direction.y=0;
            if(direction.sqrMagnitude>.01f)
            {
                player.rotation=Quaternion.RotateTowards(player.rotation,Quaternion.LookRotation(direction.normalized),300f*Time.deltaTime);
                player.position=Vector3.MoveTowards(player.position,walkTarget,InvestigationPlayerController.WalkSpeed*Time.deltaTime);
            }
            if((player.position-walkTarget).sqrMagnitude<.015f)
            {
                player.position=walkTarget;
                if(page==Page.Entering)FinishEntry();else {titleRequested=true;fadeStarted=Time.unscaledTime;}
            }
            return;
        }
        menuReveal=Mathf.MoveTowards(menuReveal,1f,Time.unscaledDeltaTime*3.8f);
        if(InvestigationInput.EscapePressed)
        {
            if(page==Page.Paused)Resume();
            else if(page!=Page.Title){page=returnPage;menuReveal=1;}
        }
    }

    private void BeginEntry()
    { if(entryRequested)return;entryRequested=true;fadeStarted=Time.unscaledTime; }
    private void StartEntryWalk()
    {
        Time.timeScale=1;level.ClosePanels();
        level.player.Agent.enabled=false;
        level.player.transform.SetPositionAndRotation(outside,Quaternion.LookRotation(Vector3.forward));
        if(NavMesh.SamplePosition(inside,out NavMeshHit hit,2f,NavMesh.AllAreas)&&Mathf.Abs(hit.position.y)<.5f)inside=hit.position;
        walkTarget=inside;sessionStarted=true;page=Page.Entering;returnPage=Page.Title;
        memorial?.SetVisible(false);roomCamera?.SnapEntranceView();revealStarted=Time.unscaledTime;
    }

    private void FinishEntry()
    {
        var agent=level.player.Agent;agent.enabled=true;
        if(NavMesh.SamplePosition(inside,out NavMeshHit hit,2f,agent.areaMask))agent.Warp(hit.position);
        page=Page.Playing;level.ShowToast("Vardiya başladı. Bakım atölyesindeki tezgâhı incele.",4f);
    }

    public bool IsExteriorPoint(Vector3 point)=>point.z<-33.12f&&point.z>-45f&&Mathf.Abs(point.x+35f)<6.4f&&Mathf.Abs(point.y)<.7f;

    public bool RequestExit()
    {
        if(page!=Page.Playing)return false;
        if(NavMesh.SamplePosition(inside,out NavMeshHit hit,2f,level.player.Agent.areaMask))inside=hit.position;
        if(!level.player.WalkTo(inside))return false;
        page=Page.ExitApproach;exitStartedAt=Time.unscaledTime;return true;
    }

    private void BeginExitWalk()
    {
        level.player.Stop();level.player.Agent.enabled=false;walkTarget=outside;page=Page.Exiting;
    }

    private void Resume(){Time.timeScale=1f;page=Page.Playing;}
    private void NewRun()
    {
        Time.timeScale=1f;startAfterReload=true;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
    private void OpenSub(Page next){returnPage=page;page=next;}
    private void MainMenuFromPause(){level.ClosePanels();level.player.Stop();level.player.Agent.enabled=false;level.player.transform.SetPositionAndRotation(outside,Quaternion.LookRotation(Vector3.forward));level.ApplyFloor(0);page=Page.Title;returnPage=Page.Title;Time.timeScale=0f;menuReveal=0;roomCamera?.SnapEntranceView();}

    // Preview requests are editor-only and never skip the title in a player build.
#if UNITY_EDITOR
    public void SkipForEditorPreview()
    {
        Time.timeScale=1f;level.player.Agent.enabled=true;
        if(NavMesh.SamplePosition(inside,out NavMeshHit hit,3f,level.player.Agent.areaMask))level.player.Agent.Warp(hit.position);
        page=Page.Playing;sessionStarted=true;
    }
#endif

    private void BuildEntrance()
    {
        Transform shell=Find(level.transform,"Güney / personel ve bakım");
        // Keep both wall segments and their trim, leaving the authored outer entrance physically open.
        if(shell!=null)
        {
            var children=new System.Collections.Generic.List<Transform>();
            foreach(Transform child in shell)children.Add(child);
            foreach(var original in children)
            {
                float min=original.position.x-original.localScale.x*.5f,max=original.position.x+original.localScale.x*.5f;
                float lo=-37.35f,hi=-32.65f;
                if(min>=lo||max<=hi)continue;
                var right=Instantiate(original.gameObject,shell).transform;right.name=original.name+" / east of entrance";
                ScaleWall(original,min,lo);ScaleWall(right,hi,max);
            }
        }
        Transform entryModel=Find(level.transform,"Çift kanatlı giriş kapısı");
        Material doorMat=entryModel!=null?entryModel.GetComponent<Renderer>()?.sharedMaterial:null;
        if(entryModel!=null)entryModel.gameObject.SetActive(false);
        Transform floor=level.floorRoots[1];
        Transform group=new GameObject("00 / PERSONEL DIŞ GİRİŞİ").transform;group.SetParent(floor,false);group.gameObject.layer=FactoryInvestigationLevel.GroundLayer;
        Material stone=null; foreach(var mesh in level.GetComponentsInChildren<MeshFilter>(true)) if(mesh.sharedMesh!=null&&mesh.sharedMesh.name=="FactoryRework_Floor"){stone=mesh.GetComponent<Renderer>()?.sharedMaterial;break;}
        if(stone==null)stone=FindMaterial(level.transform,"Wall");
        Material metal=doorMat??FindMaterial(level.transform,"Steel jamb");
        Material trim=FindMaterial(level.transform,"Threshold stripe")??metal;
        Material dark=FindMaterial(level.transform,"Lintel / department sign")??metal;
        var apron=Part(group,"Exterior walkable apron",new Vector3(-35,-.21f,-38.4f),new Vector3(12.2f,.42f,10.8f),stone,true);
        apron.AddComponent<BlockoutWalkable>();
        Part(group,"Entrance step",new Vector3(-35,.026f,-33),new Vector3(4.75f,.045f,.44f),metal,false);
        foreach(float x in new[]{-37.4f,-32.6f})
        {
            Part(group,"Door jamb",new Vector3(x,1.5f,-33),new Vector3(.22f,3,.38f),metal,true);
            Part(group,"Open steel door leaf",new Vector3(x,1.42f,-34.08f),new Vector3(.15f,2.82f,2.18f),metal,true);
            Part(group,"Open leaf lower panel",new Vector3(x, .6f,-34.08f),new Vector3(.18f,.95f,2.05f),dark,false);
        }
        Part(group,"Entrance lintel",new Vector3(-35,3.10f,-33),new Vector3(5.02f,.28f,.55f),metal,false);
        Part(group,"Left path stripe",new Vector3(-37.7f,.018f,-38.2f),new Vector3(.09f,.025f,9.1f),trim,false);
        Part(group,"Right path stripe",new Vector3(-32.3f,.018f,-38.2f),new Vector3(.09f,.025f,9.1f),trim,false);
        BuildExteriorArt(group,apron);
        // A dedicated exit target supplements normal clicks on the walkable exterior ground.
        var exit=new GameObject("Personel çıkışı");exit.layer=FactoryInvestigationLevel.GroundLayer;exit.transform.SetParent(group,false);exit.transform.position=new Vector3(-35,1.4f,-33.2f);
        var spot=exit.AddComponent<InvestigationSpot>();spot.title="Fabrikadan çık";spot.kind=InvestigationSpot.SpotKind.Exit;
        var approach=new GameObject("Approach / personel çıkışı").transform;approach.SetParent(exit.transform,false);approach.position=inside;spot.approach=approach;
        var trigger=exit.AddComponent<BoxCollider>();trigger.isTrigger=true;trigger.size=new Vector3(3.6f,2.5f,.35f);
        exit.AddComponent<FactoryEntranceExit>();
    }

    private void BuildExteriorArt(Transform group,GameObject walkableApron)
    {
        var portal=Resources.Load<GameObject>("ChapterOnePolish/Prefabs/EntrancePortal");
        var yard=Resources.Load<GameObject>("ChapterOnePolish/Prefabs/EntranceYard");
        if(yard!=null)
        {
            var visual=Instantiate(yard,group).transform;visual.name="VISUAL / concrete entrance yard";
            visual.position=new Vector3(-35,0,-33);
            foreach(var child in visual.GetComponentsInChildren<Transform>(true))child.gameObject.layer=FactoryInvestigationLevel.GroundLayer;
            var renderer=walkableApron.GetComponent<Renderer>();if(renderer!=null)renderer.forceRenderingOff=true;
            var fern=Resources.Load<GameObject>("ChapterOnePolish/Prefabs/MemorialFern");
            if(fern!=null)
            {
                for(int side=-1;side<=1;side+=2)for(int i=0;i<2;i++)for(int j=-1;j<=1;j++)
                {
                    var plant=Instantiate(fern,group).transform;plant.name="VISUAL / entrance planter foliage";
                    plant.position=new Vector3(-35+side*7.0f+j*.50f,.83f,-33-(i==0?2.6f:6.9f));plant.localScale=Vector3.one*1.9f;
                    foreach(var child in plant.GetComponentsInChildren<Transform>(true))child.gameObject.layer=FactoryInvestigationLevel.GroundLayer;
                }
            }
        }
        if(portal!=null)
        {
            foreach(var renderer in group.GetComponentsInChildren<Renderer>(true))
            {
                string n=renderer.name;
                if(n=="Door jamb"||n=="Open steel door leaf"||n=="Open leaf lower panel"||n=="Entrance lintel"||n=="Entrance step")renderer.forceRenderingOff=true;
            }
            var frame=Instantiate(portal,group).transform;frame.name="VISUAL / rounded open steel entrance";
            frame.position=new Vector3(-35,0,-33);
            foreach(var child in frame.GetComponentsInChildren<Transform>(true))child.gameObject.layer=FactoryInvestigationLevel.GroundLayer;
        }
        for(int side=-1;side<=1;side+=2)
        {
            var light=new GameObject("LIGHT / warm doorway").AddComponent<Light>();light.transform.SetParent(group,false);
            light.transform.position=new Vector3(-35+side*2.42f,2.7f,-33.5f);
            light.transform.rotation=Quaternion.LookRotation(new Vector3(-35+side*1.0f,0,-35.5f)-light.transform.position);
            light.type=LightType.Spot;light.range=6.3f;light.spotAngle=72f;light.innerSpotAngle=49f;
            light.color=new Color(1f,.80f,.55f);light.intensity=6.8f;light.shadows=LightShadows.None;
            light.cullingMask=(1<<FactoryInvestigationLevel.GroundLayer)|(1<<0);
        }
    }
    private static void ScaleWall(Transform wall,float a,float b){Vector3 scale=wall.localScale;scale.x=b-a;wall.localScale=scale;Vector3 p=wall.position;p.x=(a+b)*.5f;wall.position=p;}
    private static Transform Find(Transform root,string name){foreach(var t in root.GetComponentsInChildren<Transform>(true))if(t.name==name)return t;return null;}
    private static Material FindMaterial(Transform root,string name){var t=Find(root,name);return t!=null?t.GetComponent<Renderer>()?.sharedMaterial:null;}
    private static GameObject Part(Transform root,string name,Vector3 position,Vector3 scale,Material material,bool collider)
    {
        var item=GameObject.CreatePrimitive(PrimitiveType.Cube);item.name=name;item.layer=FactoryInvestigationLevel.GroundLayer;item.transform.SetParent(root,false);item.transform.position=position;item.transform.localScale=scale;
        if(material!=null)item.GetComponent<Renderer>().sharedMaterial=material;
        if(!collider){var c=item.GetComponent<Collider>();c.enabled=false;Destroy(c);}return item;
    }

    private void EnsureStyles()
    {
        if(title!=null)return;
        title=IndustrialUiArt.StableText(new GUIStyle(GUI.skin.label){font=IndustrialUiArt.Heading,fontSize=44,wordWrap=true,normal={textColor=IndustrialUiArt.Parchment}});
        subtitle=IndustrialUiArt.StableText(new GUIStyle(GUI.skin.label){font=IndustrialUiArt.Handwritten,fontSize=24,wordWrap=true,normal={textColor=InvestigationHudSkin.Accent}});
        navigation=IndustrialUiArt.StableText(new GUIStyle(GUI.skin.label){font=IndustrialUiArt.Heading,fontSize=18,alignment=TextAnchor.MiddleLeft,wordWrap=true,padding=new RectOffset(15,12,0,0),normal={textColor=IndustrialUiArt.Parchment}});
        paragraph=IndustrialUiArt.StableText(new GUIStyle(GUI.skin.label){fontSize=16,wordWrap=true,normal={textColor=InvestigationHudSkin.Text}});
        section=IndustrialUiArt.StableText(new GUIStyle(paragraph){font=IndustrialUiArt.Heading,fontSize=20,normal={textColor=InvestigationHudSkin.Accent}});
        gradient=new Texture2D(128,1,TextureFormat.RGBA32,false){hideFlags=HideFlags.HideAndDontSave,wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
        for(int x=0;x<128;x++)gradient.SetPixel(x,0,new Color(.035f,.052f,.055f,Mathf.Lerp(.94f,0,Mathf.SmoothStep(0,1,x/127f))));gradient.Apply();
    }
    private bool MenuButton(Rect rect,string text)
    {
        bool hovered=rect.Contains(Event.current.mousePosition);InvestigationHudSkin.Slot(rect,false,hovered);
        IndustrialUiArt.Fill(new Rect(rect.x+3,rect.y+4,3,rect.height-8),hovered?InvestigationHudSkin.Accent:new Color32(94,111,101,255));
        IndustrialUiArt.Label(rect,text,navigation);return GUI.Button(rect,GUIContent.none,GUIStyle.none)&&!entryRequested&&!titleRequested;
    }
    private void OnGUI()
    {
        if(!initialized)return;
        if(page==Page.Playing||page==Page.Entering||page==Page.Exiting||page==Page.ExitApproach){DrawFade();return;}
        EnsureStyles();int depth=GUI.depth;GUI.depth=-100;
        if(TitlePresentation && memorial!=null && memorial.Texture!=null) GUI.DrawTexture(new Rect(0,0,Screen.width,Screen.height),memorial.Texture,ScaleMode.ScaleAndCrop);
        IndustrialUiArt.Fill(new Rect(0,0,Screen.width,Screen.height),new Color(.015f,.023f,.026f,page==Page.Paused ? .42f : .20f));
        GUI.DrawTexture(new Rect(0,0,Screen.width*.62f,Screen.height),gradient);
        float w=Mathf.Clamp(Screen.width*.33f,300,510);float x=Mathf.Max(22,Screen.width*.055f)-25f*(1f-Mathf.SmoothStep(0,1,menuReveal));float h=Mathf.Min(Screen.height-76,590);float y=(Screen.height-h)*.5f;
        Rect panel=new Rect(x,y,w,h);InvestigationHudSkin.Panel(panel);IndustrialUiArt.Fill(new Rect(x+6,y+14,3,h-28),InvestigationHudSkin.Accent);
        float left=x+23,content=w-46;title.fontSize=Mathf.Clamp(Mathf.RoundToInt(w*.10f),31,46);
        IndustrialUiArt.Label(new Rect(left,y+18,content,112),"FABRİKANIN\nKALBİ",title);IndustrialUiArt.Label(new Rect(left,y+127,content,35),"Bölüm 1 · Rutin Kaza",subtitle);
        IndustrialUiArt.Fill(new Rect(left,y+169,content,1),new Color32(131,128,94,180));
        float yy=y+185;float bh=Mathf.Clamp((h-224)/6f,30f,47f);Rect Next(){Rect r=new Rect(left,yy,content,bh);yy+=bh+6;return r;}
        if(page==Page.Title)
        {
            if(sessionStarted&&MenuButton(Next(),"VARDİYAYA DEVAM ET"))BeginEntry();
            if(MenuButton(Next(),sessionStarted?"YENİ OYUN":"VARDİYAYA BAŞLA")){if(sessionStarted)OpenSub(Page.ConfirmRestart);else BeginEntry();}
            if(MenuButton(Next(),"AYARLAR"))OpenSub(Page.Options);
            if(MenuButton(Next(),"KONTROLLER"))OpenSub(Page.Controls);
            if(MenuButton(Next(),"HAKKINDA"))OpenSub(Page.Credits);
            if(MenuButton(Next(),"ÇIKIŞ"))OpenSub(Page.ConfirmQuit);
        }
        else if(page==Page.Paused)
        {
            if(MenuButton(Next(),"DEVAM ET"))Resume();
            if(MenuButton(Next(),"AYARLAR"))OpenSub(Page.Options);
            if(MenuButton(Next(),"KONTROLLER"))OpenSub(Page.Controls);
            if(MenuButton(Next(),"YENİDEN BAŞLAT"))OpenSub(Page.ConfirmRestart);
            if(MenuButton(Next(),"ANA MENÜYE DÖN"))MainMenuFromPause();
        }
        else if(page==Page.Options)
        {
            IndustrialUiArt.Label(new Rect(left,yy,content,28),"AYARLAR",section);yy+=39;
            IndustrialUiArt.Label(new Rect(left,yy,content,26),"Ana ses · %"+Mathf.RoundToInt(volume*100),paragraph);yy+=28;
            float changed=GUI.HorizontalSlider(new Rect(left+3,yy,content-6,28),volume,0,1);if(!Mathf.Approximately(changed,volume)){volume=changed;AudioListener.volume=volume;PlayerPrefs.SetFloat("Factory.MasterVolume",volume);}yy+=44;
            IndustrialUiArt.Label(new Rect(left,yy,content,26),"Müzik ve ortam sesi · %"+Mathf.RoundToInt(musicVolume*100),paragraph);yy+=28;
            changed=GUI.HorizontalSlider(new Rect(left+3,yy,content-6,28),musicVolume,0,1);if(!Mathf.Approximately(changed,musicVolume)){musicVolume=changed;ambience.UserVolume=music.UserVolume=musicVolume;PlayerPrefs.SetFloat("Factory.MusicVolume",musicVolume);}yy+=44;
            bool full=GUI.Toggle(new Rect(left,yy,content,28),fullscreen,"Tam ekran");if(full!=fullscreen){fullscreen=full;PlayerPrefs.SetInt("Factory.Fullscreen",fullscreen?1:0);if(!Application.isEditor)Screen.fullScreen=fullscreen;}yy+=43;
            if(MenuButton(Next(),"GERİ"))page=returnPage;
        }
        else if(page==Page.Credits)
        {
            float back=y+h-58;
            DrawCredits(new Rect(left,yy,content,back-8-yy));yy=back;
            if(MenuButton(Next(),"GERİ"))page=returnPage;
        }
        else if(page==Page.Controls)
        {
            IndustrialUiArt.Label(new Rect(left,yy,content,30),"KONTROLLER",section);yy+=36;
            string text="Sol tık · Yürü / etkileşime gir\nSağ tık · Dur\nTekerlek · Yakınlaştır\nTab / N · Defter\nM · Harita\nH · Bulmaca ipucu\nEsc · Duraklat / kapat";
            IndustrialUiArt.Label(new Rect(left,yy,content,Mathf.Min(210,h-258)),text,paragraph);yy=y+h-58;
            if(MenuButton(Next(),"GERİ"))page=returnPage;
        }
        else
        {
            IndustrialUiArt.Label(new Rect(left,yy,content,64),page==Page.ConfirmRestart?"Vardiyayı baştan başlat? Bu vardiyadaki ilerleme sıfırlanır.":"Oyundan çıkmak istediğine emin misin?",paragraph);yy+=76;
            if(MenuButton(Next(),page==Page.ConfirmRestart?"YENİDEN BAŞLAT":"OYUNDAN ÇIK"))
            {if(page==Page.ConfirmRestart)NewRun();else {Time.timeScale=1f;
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying=false;
#else
                Application.Quit();
#endif
            }}
            if(MenuButton(Next(),"VAZGEÇ"))page=returnPage;
        }
        GUI.depth=depth;DrawFade();
    }
    private static readonly string[][] Team=
    {
        new[]{"Level Designer · Game Artist","Emir Varlı"},
        new[]{"Game Designer · Developer · Programmer","Mehmet Emir Eser","Doğuş Gülay","Emir Öztekin"}
    };
    // The wind recording is CC BY 4.0, so its line has to stay on this page.
    private const string SoundCredit="Menü rüzgârı: \"windy evening on the cemetery\", inchadney (freesound.org), CC BY 4.0, düzenlendi.";

    private void DrawCredits(Rect area)
    {
        if(creditName==null)
        {
            creditName=IndustrialUiArt.StableText(new GUIStyle(paragraph){font=IndustrialUiArt.Heading,fontSize=17,wordWrap=false,normal={textColor=IndustrialUiArt.Parchment}});
            creditRole=IndustrialUiArt.StableText(new GUIStyle(paragraph){fontSize=14,normal={textColor=InvestigationHudSkin.Accent}});
            creditSmall=IndustrialUiArt.StableText(new GUIStyle(paragraph){fontSize=12,normal={textColor=new Color32(158,170,162,255)}});
        }
        float soundHeight=creditSmall.CalcHeight(new GUIContent(SoundCredit),area.width);
        float teamHeight=0;
        foreach(var group in Team)teamHeight+=creditRole.CalcHeight(new GUIContent(group[0]),area.width-14)+(group.Length-1)*24+14;
        const string story="Kunduz Orhan'ın ölümünü araştıran bir bakım görevlisinin hikâyesi. Mezuniyet projesi.";
        float storyHeight=paragraph.CalcHeight(new GUIContent(story),area.width);
        float yy=area.y;
        IndustrialUiArt.Label(new Rect(area.x,yy,area.width,28),"HAKKINDA",section);yy+=32;
        // On a short window the names and the sound credit take priority over the summary.
        if(32+storyHeight+12+teamHeight+soundHeight<=area.height)
        {IndustrialUiArt.Label(new Rect(area.x,yy,area.width,storyHeight),story,paragraph);yy+=storyHeight+12;}
        foreach(var group in Team)
        {
            float roleHeight=creditRole.CalcHeight(new GUIContent(group[0]),area.width-14),height=roleHeight+(group.Length-1)*24;
            IndustrialUiArt.Fill(new Rect(area.x,yy+2,3,height-2),InvestigationHudSkin.Accent);
            IndustrialUiArt.Label(new Rect(area.x+14,yy,area.width-14,roleHeight),group[0],creditRole);
            for(int i=1;i<group.Length;i++)IndustrialUiArt.Label(new Rect(area.x+14,yy+roleHeight+(i-1)*24,area.width-14,24),group[i],creditName);
            yy+=height+14;
        }
        IndustrialUiArt.Label(new Rect(area.x,area.yMax-soundHeight,area.width,soundHeight),SoundCredit,creditSmall);
    }
    private void DrawFade()
    {
        float alpha=entryRequested||titleRequested?Mathf.SmoothStep(0,1,Mathf.Clamp01((Time.unscaledTime-fadeStarted)/FadeDuration)):
            1f-Mathf.SmoothStep(0,1,Mathf.Clamp01((Time.unscaledTime-revealStarted)/FadeDuration));
        if(alpha<=.001f)return;
        int depth=GUI.depth;GUI.depth=-1000;
        IndustrialUiArt.Fill(new Rect(0,0,Screen.width,Screen.height),new Color(.018f,.025f,.027f,alpha));GUI.depth=depth;
    }
    private void OnDestroy(){Time.timeScale=1f;if(gradient!=null)Destroy(gradient);}
}
