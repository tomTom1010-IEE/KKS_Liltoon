using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;

public sealed partial class Series
{
    IEnumerator LightCases()
    {
        var lights=new Light[6];
        for(int i=0;i<lights.Length;i++){
            var light=new GameObject("Lamp").AddComponent<Light>();
            light.type=LightType.Point;
            float a=i*1.03f;
            light.transform.position=new Vector3(1.37f*Mathf.Sin(a),1.24f*Mathf.Cos(a),-1.21f);
            light.color=new Color(.35f+.41f*Wave(.1f*i),.26f+.65f*Wave(.72f*i),.85f-.087f*i);
            light.intensity=.69f-.058f*i;
            light.range=3.7f;
            light.renderMode=LightRenderMode.Auto;light.enabled=false;
            lights[i]=light;
        }
        sun.intensity=.31f;
        foreach(var name in new[]{"lilToon",Skin,"lilToonTransparent","lilToonLite"}){
            var m=MaterialFor(name);
            F(m,"_UseEmission",0);F(m,"_UseReflection",0);F(m,"_UseShadow",0);
            F(m,"_LightMinLimit",.02f);F(m,"_LightMaxLimit",1);F(m,"_VertexLightStrength",1);
            var low=Snap(m,"low",empty,true);
            F(m,"_LightMinLimit",.73f);var floor=Snap(m,"floor",low,true);
            F(m,"_LightMinLimit",.01f);
            sun.intensity=1.4f;
            F(m,"_LightMaxLimit",.56f);var cap=Snap(m,"cap",floor,true);
            F(m,"_LightMaxLimit",1);sun.intensity=.31f;
            F(m,"_AsUnlit",1);Snap(m,"asUnlit",cap,true);F(m,"_AsUnlit",0);
            RenderSettings.ambientLight=new Color(.39f,.23f,.19f);
            yield return null;
            Snap(m,"ambient",low,true);
            // 5.6 applies the project gamma conversion at RenderSettings;
            // 2019 takes a linear flat ambient value. Exercise both contracts.
            var tint=new Color(.39f,.23f,.19f);
#if UNITY_2019_1_OR_NEWER
            RenderSettings.ambientLight=tint.linear;
#else
            RenderSettings.ambientLight=tint;
#endif
            yield return null;
            Snap(m,"ambientLinear",low,true);
            RenderSettings.ambientLight=Color.black;
            foreach(var light in lights)light.enabled=true;
            Color[] first=null,last=null;
            foreach(int count in new[]{1,2,3,4,5,8}){
                QualitySettings.pixelLightCount=count;
                var render=Snap(m,"pixel"+count,low,true);
                if(first==null)first=render;
                last=render;
            }
            Expect(Distance(first,last)>.0004f,name+" pixel 1/8 "+Distance(first,last));
            foreach(var light in lights)light.enabled=false;
            QualitySettings.pixelLightCount=4;
            var spot=lights[0];spot.enabled=true;spot.type=LightType.Spot;spot.spotAngle=58;
            spot.renderMode=LightRenderMode.ForcePixel;spot.intensity=1.04f;
            spot.transform.rotation=Quaternion.LookRotation(-spot.transform.position);
            Snap(m,"spot",low,true);
            spot.enabled=false;spot.type=LightType.Point;spot.renderMode=LightRenderMode.Auto;spot.intensity=.69f;
            RenderSettings.fogColor=new Color(.92f,.25f,.15f);RenderSettings.fog=true;
            RenderSettings.fogStartDistance=.4f;RenderSettings.fogEndDistance=4.5f;RenderSettings.fogDensity=.37f;
            foreach(FogMode mode in new[]{FogMode.Linear,FogMode.Exponential,FogMode.ExponentialSquared}){
                RenderSettings.fogMode=mode;
#if UNITY_2019_1_OR_NEWER
                // Released 1.0.5 was built with automatic fog stripping.
                var fog=Snap(m,"fog"+mode,low,false);
                Expect(Distance(fog,low)<.0001f,"KKS stripped fog "+name+" "+mode);
#else
                var fog=Snap(m,"fog"+mode,low,true);
                Expect(Diff(fog[N*N/2+N/2],low[N*N/2+N/2])>.01f,"actual fog on "+name+" "+mode);
#endif
            }
            RenderSettings.fog=false;
            Drop(m);yield return null;
        }
        foreach(var light in lights)Destroy(light.gameObject);
    }
}
