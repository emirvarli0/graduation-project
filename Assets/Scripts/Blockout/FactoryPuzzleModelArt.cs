using System.Collections.Generic;
using UnityEngine;

/// <summary>Live rotating 3D instruments using the same painted metal materials as the level.</summary>
internal sealed class FactoryPuzzleModelArt : MonoBehaviour
{
    private sealed class View
    {
        public Transform root, model;
        public Camera camera;
        public RenderTexture texture;
        public float lastDraw;
    }
    private const int Layer = 30;
    private static FactoryPuzzleModelArt instance;
    private readonly Dictionary<string,View> views=new Dictionary<string,View>();
    private int nextSlot;

    internal static bool Draw(Rect rect,string model,float angle)
    {
        if(!Application.isPlaying)return false;
        if(instance==null)
        {
            if(FactoryInvestigationLevel.Instance==null)return false;
            instance=new GameObject("Puzzle / live model instruments").AddComponent<FactoryPuzzleModelArt>();
            instance.transform.SetParent(FactoryInvestigationLevel.Instance.transform,false);
        }
        string key=model+":"+Mathf.RoundToInt(rect.center.x)+":"+Mathf.RoundToInt(rect.center.y);
        if(!instance.views.TryGetValue(key,out var view))
        {
            var prefab=Resources.Load<GameObject>("ChapterOnePolish/Prefabs/"+model);
            if(prefab==null)return false;
            if(instance.views.Count>=24) instance.ClearViews();
            view=instance.CreateView(prefab,model);
            instance.views.Add(key,view);
        }
        view.lastDraw=Time.unscaledTime;
        view.root.gameObject.SetActive(true);
        view.model.localRotation=Quaternion.Euler(0,angle,0);
        if(Event.current.type==EventType.Repaint)
            GUI.DrawTexture(rect,view.texture,ScaleMode.ScaleToFit,true);
        return true;
    }

    private View CreateView(GameObject prefab,string modelName)
    {
        var root=new GameObject(modelName+" / instrument").transform;
        root.SetParent(transform,false);root.localPosition=new Vector3(750+nextSlot++*12,0,0);
        var model=Instantiate(prefab,root).transform;
        var camera=new GameObject("Instrument camera").AddComponent<Camera>();
        camera.transform.SetParent(root,false);camera.transform.localPosition=new Vector3(0,2.8f,-.52f);
        camera.transform.rotation=Quaternion.LookRotation(root.TransformPoint(new Vector3(0,.12f,0))-camera.transform.position,Vector3.forward);
        camera.orthographic=true;camera.orthographicSize=modelName=="PuzzleBreaker"?.56f:.65f;
        camera.nearClipPlane=.1f;camera.farClipPlane=5f;camera.clearFlags=CameraClearFlags.SolidColor;
        camera.backgroundColor=new Color(.035f,.055f,.060f,0);camera.cullingMask=1<<Layer;camera.allowHDR=false;
        var texture=new RenderTexture(256,256,24,RenderTextureFormat.ARGB32){antiAliasing=2,name=modelName+" / live texture"};
        texture.Create();camera.targetTexture=texture;
        AddLight(root,new Vector3(-1,2,-1),new Color(.96f,.88f,.72f),1.7f);
        AddLight(root,new Vector3(1,1,1),new Color(.70f,.86f,1),1.1f);
        foreach(var t in root.GetComponentsInChildren<Transform>(true))t.gameObject.layer=Layer;
        return new View{root=root,model=model,camera=camera,texture=texture,lastDraw=Time.unscaledTime};
    }
    private static void AddLight(Transform root,Vector3 position,Color color,float intensity)
    {
        var light=new GameObject("Instrument fill").AddComponent<Light>();light.transform.SetParent(root,false);
        light.transform.localPosition=position;light.type=LightType.Point;light.range=4;light.color=color;light.intensity=intensity;light.cullingMask=1<<Layer;
    }
    private void LateUpdate()
    {
        foreach(var v in views.Values)
            if(v.root.gameObject.activeSelf&&Time.unscaledTime-v.lastDraw>.20f)v.root.gameObject.SetActive(false);
    }
    private void ClearViews()
    {
        foreach(var v in views.Values){v.texture.Release();Destroy(v.texture);Destroy(v.root.gameObject);}
        views.Clear();nextSlot=0;
    }
    private void OnDestroy(){ClearViews();if(instance==this)instance=null;}
}
