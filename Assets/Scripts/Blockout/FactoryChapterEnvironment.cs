using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>Readable room lighting and targeted corrections to the authored factory furniture.</summary>
public sealed class FactoryChapterEnvironment : MonoBehaviour
{
    private FactoryInvestigationLevel level;
    private readonly List<Light> roomLights = new List<Light>();
    private float nextShadowRefresh;

    public void Initialize(FactoryInvestigationLevel owner)
    {
        level=owner;
        foreach(var renderer in level.GetComponentsInChildren<Renderer>(true))
        {
            // Decorative lamp meshes and old floating interaction plates are unnecessary with physical props.
            if(renderer.name=="Pendant shade"||renderer.name=="Lamp diffuser"||renderer.name=="Brass interaction plate")
                renderer.forceRenderingOff=true;
        }
        // The cabinet and shelving fronts were facing the south wall of the workshop.
        FaceIntoRoom("R11","Yedek parça dolabı",180f);
        FaceIntoRoom("R11","Takım rafı",180f);
        // Separate the legacy maintenance note board from the wall so its papers face the work area.
        FaceIntoRoom("R11","Bakım not panosu",180f);
        // Preserve the approved production line and repair only the known inward-facing assets.
        FaceIntoRoom("R01","02 / Kayıt dolabı",-90f);
        FaceIntoRoom("R08","İlaç ve malzeme dolabı",0f);
        OrientWallFurniture();
        foreach(var light in level.GetComponentsInChildren<Light>(true))
        {
            if(light.type==LightType.Directional)
            {
                light.transform.rotation=Quaternion.Euler(52f,-38f,0f);
                light.color=new Color(.86f,.87f,.91f);light.intensity=1.03f;
                light.shadows=LightShadows.Soft;light.shadowStrength=.55f;light.shadowBias=.055f;light.shadowNormalBias=.30f;
            }
            else if(light.name.StartsWith("Tavan ışığı")||light.name=="Warm/cool practical light")
            {
                light.type=LightType.Spot;light.transform.rotation=Quaternion.Euler(90,0,0);
                light.spotAngle=145f;light.innerSpotAngle=105f;
                light.range=Mathf.Max(12f,light.range);light.intensity=Mathf.Clamp(light.intensity*.58f,11f,18f);
                light.color=Color.Lerp(light.color,new Color(.98f,.85f,.68f),.28f);
                light.shadows=LightShadows.None;light.shadowStrength=.38f;light.shadowBias=.065f;light.shadowNormalBias=.30f;
                roomLights.Add(light);
            }
        }
        RenderSettings.ambientMode=AmbientMode.Trilight;
        RenderSettings.ambientSkyColor=new Color(.37f,.40f,.43f);
        RenderSettings.ambientEquatorColor=new Color(.29f,.32f,.32f);
        RenderSettings.ambientGroundColor=new Color(.21f,.20f,.18f);
        foreach(var volume in level.GetComponentsInChildren<Volume>(true))
        {
            if(volume.sharedProfile==null||!volume.isGlobal)continue;
            var profile=volume.profile;
            if(profile.TryGet<ColorAdjustments>(out var colours))
            {colours.postExposure.Override(.05f);colours.contrast.Override(8f);colours.saturation.Override(-9f);}
            if(profile.TryGet<Vignette>(out var vignette))vignette.intensity.Override(.12f);
        }
    }

    private void FaceIntoRoom(string roomId,string objectName,float yaw)
    {
        foreach(var room in level.rooms)
        {
            if(room==null||room.roomId!=roomId)continue;
            foreach(var child in room.GetComponentsInChildren<Transform>(true))
                if(child.name==objectName){child.rotation=Quaternion.Euler(0,yaw,0);return;}
        }
    }

    private void OrientWallFurniture()
    {
        foreach(var room in level.rooms)
        {
            if(room==null||room.roomId=="R13"||room.floor!=0)continue;
            foreach(string groupName in new[]{"01 / MOBİLYA","02 / EKİPMAN"})
            {
                Transform group=room.transform.Find(groupName);if(group==null)continue;
                foreach(Transform furniture in group)
                {
                    string name=furniture.name.ToLowerInvariant();
                    if(!name.Contains("dolabı")&&!name.Contains("rafı")&&!name.Contains("konsolu")&&!name.Contains("panosu"))continue;
                    Vector3 p=furniture.position;Rect bounds=room.footprint;
                    float nearest=float.PositiveInfinity;Vector3 wall=Vector3.zero;
                    void Consider(float distance,Vector3 direction){if(distance>=0&&distance<nearest){nearest=distance;wall=direction;}}
                    Consider(p.x-bounds.xMin,Vector3.left);Consider(bounds.xMax-p.x,Vector3.right);
                    Consider(p.z-bounds.yMin,Vector3.back);Consider(bounds.yMax-p.z,Vector3.forward);
                    // Authored cabinet, rack and console fronts are local -Z. Only reverse an item
                    // facing its nearby wall; do not move furniture or disturb its navigation footprint.
                    if(nearest<1.8f&&Vector3.Dot(-furniture.forward,wall)>.8f)furniture.rotation=Quaternion.Euler(0,180,0)*furniture.rotation;
                }
            }
        }
    }
    private void Update()
    {
        if(level==null||level.player==null||Time.unscaledTime<nextShadowRefresh)return;
        nextShadowRefresh=Time.unscaledTime+.4f;
        Vector3 player=level.player.transform.position;
        // The nearest two practical fixtures cast soft local shadows. Others remain fill lights.
        Light first=null,second=null;float d1=float.PositiveInfinity,d2=float.PositiveInfinity;
        foreach(var light in roomLights)
        {
            if(light==null||!light.enabled)continue;
            float distance=(light.transform.position-player).sqrMagnitude;
            if(distance<d1){second=first;d2=d1;first=light;d1=distance;}else if(distance<d2){second=light;d2=distance;}
        }
        foreach(var light in roomLights)
        {
            if(light==null)continue;
            LightShadows target=light==first||light==second?LightShadows.Soft:LightShadows.None;
            if(light.shadows!=target)light.shadows=target;
        }
    }
}
