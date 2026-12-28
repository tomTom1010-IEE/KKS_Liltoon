using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public sealed partial class Series
{
    Cubemap MapRoom()
    {
        const int n=64;
        var map=new Cubemap(n,TextureFormat.RGBA32,true);
        var faces=new[]{new Color(.84f,.2f,.15f),new Color(.14f,.68f,.12f),new Color(.1f,.68f,.76f),
            new Color(.85f,.72f,.05f),new Color(.44f,.32f,.37f),new Color(.15f,.25f,.86f)};
        var pixels=new Color[n*n];
        for(int j=0;j<faces.Length;j++){
            for(int i=0;i<n*n;i++){
                int x=i%n,y=i/n;
                var c=faces[j]*((x/8+y/8)%2==0 ? 0.34f : 0.92f);
                if(x<2||y<2||x==n-2||y==n-2)c=new Color(.82f,.82f,.82f);
                c.a=1;
                pixels[i]=c;
            }
            map.SetPixels(pixels,(CubemapFace)j);
        }
        map.Apply(true,false);
        return map;
    }

    ReflectionProbe FixtureProbe(string key,Cubemap map,float x)
    {
        var p=new GameObject(key).AddComponent<ReflectionProbe>();
        p.transform.position=new Vector3(x,.45f,-.20f);
        p.mode=ReflectionProbeMode.Custom;
        p.size=new Vector3(5f,4f,4f);
        p.center=Vector3.zero;
        p.customBakedTexture=map;
        p.intensity=1;
        p.blendDistance=.50f;
        p.importance=1;
        p.boxProjection=false;
        return p;
    }
    Color[] InspectProbe(Material m,string id, Color[] previous,bool change)
    {
        var buffer=Snap(m,id,previous,change);
        var probes=new List<ReflectionProbeBlendInfo>();
        ball.GetClosestReflectionProbes(probes);
        string info=id+" "+ball.reflectionProbeUsage+" sample="+buffer[128*N+130].ToString("F4");
        foreach(var entry in probes)
            info+=" "+entry.probe.name+"="+entry.weight+" box="+entry.probe.boxProjection;
        tests.WriteLine("DATA\t"+info);
        return buffer;
    }
    IEnumerator ProbeMatrix()
    {
        tests.WriteLine("DATA\ttier="+Graphics.activeTier);
        QualitySettings.realtimeReflectionProbes=true;
        RenderSettings.reflectionIntensity=1;
        var room=MapRoom();
        var hot=Cube(new Color(.92f,.15f,.04f));
        var cool=Cube(new Color(.04f,.55f,.91f));
        foreach(string name in new[]{"lilToon", Skin, "lilToonTransparent","lilToonKKSHair"}){
            var m=MaterialFor(name);
            T(m,"_MainTex",Pattern("solid",(u,v)=>new Color(.03f,.03f,.03f,1f)));
            C(m,"_Color",Color.white);C(m,"_Col0",Color.white);
            F(m,"_UseShadow",0);F(m,"_UseBumpMap",0);F(m,"_UseReflection",1);
            F(m,"_ApplySpecular",0);F(m,"_ApplyReflection",1);F(m,"_ReflectionNormalStrength",0);
            F(m,"_ReflectionCubeEnableLighting",0);F(m,"_Reflectance",.84f);F(m,"_Smoothness",.97f);
            C(m,"_ReflectionColor",Color.white);C(m,"_ReflectionCubeColor",Color.white);
            T(m,"_ReflectionCubeTex",cool);
            ball.reflectionProbeUsage=ReflectionProbeUsage.BlendProbes;
            F(m,"_ReflectionCubeOverride",1);
            var force=InspectProbe(m,"manual",empty,true);
            F(m,"_ReflectionCubeOverride",0);
            var unbound=InspectProbe(m,"empty",force,false);
            var p=FixtureProbe("room",room,-.96f);
            yield return null;yield return null;
            var orig=InspectProbe(m,"single",unbound,true);
            p.boxProjection=true;
            yield return null;yield return null;
            var parallax=InspectProbe(m,"box",orig,true);
            Expect(Distance(parallax,orig)>.01f,name+" parallax changed room");
            p.boxProjection=false;
            yield return null;yield return null;
            var flat=InspectProbe(m,"flat",parallax,false);
            Expect(Distance(flat,orig)<.0001f,name+" box restores");
            var q=FixtureProbe("warm",hot,.96f);
            yield return null;yield return null;
            var blend=InspectProbe(m,"blend",flat,true);
            p.enabled=false;
            yield return null;yield return null;
            var onlyHot=InspectProbe(m,"onlyHot",flat,true);
            var avg=new Color[N*N];
            for(int i=0;i<avg.Length;i++)avg[i]=(flat[i]+onlyHot[i])*.50f;
            Expect(Distance(blend,avg)<.0005f && Distance(blend,flat)>.01f && Distance(blend,onlyHot)>.01f,name+" 50/50 room and warm");
            tests.WriteLine("DATA\t"+name+" vs manual="+Distance(force,unbound)+" box delta="+Distance(flat,parallax)+
                " mixed to warm="+Distance(blend,onlyHot)+" mixed to room="+Distance(blend,flat)+" mixed to 50/50="+Distance(blend,avg));
            p.enabled=true;
            yield return null;yield return null;
            var again=InspectProbe(m,"again",blend,false);
            Expect(Distance(again,blend)<.0001f,name+" two probes restored");
            ball.reflectionProbeUsage=ReflectionProbeUsage.Simple;
            p.importance=100;
            yield return null;yield return null;
            var simple=InspectProbe(m,"simple",orig,false);
            Expect(Distance(simple,orig)<.0001f,name+" dominant room in simple mode");
            ball.reflectionProbeUsage=ReflectionProbeUsage.BlendProbes;
            F(m,"_ReflectionCubeOverride",1);
            var explicitMap=InspectProbe(m,"override",force,false);
            Expect(Distance(explicitMap,force)<.0001f,name+" force overrides two");
            Destroy(p.gameObject);Destroy(q.gameObject);
            Drop(m);
            yield return null;
        }
        Destroy(room);Destroy(hot);Destroy(cool);
    }
}
