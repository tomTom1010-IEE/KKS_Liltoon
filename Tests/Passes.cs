using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;

public sealed partial class Series
{
    Material Plate(Texture t,int queue)
    {
        var m=new Material(library["lilToon"]);
        T(m,"_MainTex",t);F(m,"_Cull",0);F(m,"_AsUnlit",1);F(m,"_UseOutline",0);
        m.renderQueue=queue;
        return m;
    }
    IEnumerator Passes()
    {
        // A second surface writes reference 2 only on the left, behind the test sphere.
        var stencil=Panel("eyes",new Vector3(-1,0,1.1f),2,4);
        var writer=Plate(gradient,1980);
        F(writer,"_StencilRef",2);F(writer,"_StencilPass",2);F(writer,"_StencilComp",8);
        stencil.sharedMaterial=writer;
        var hair=MaterialFor(Front);
        F(hair,"_KKSFrontHairOpacity",0);
        var noHair=Snap(hair,"eye0",empty,true);
        F(hair,"_KKSFrontHairOpacity",1);
        var opaque=Snap(hair,"eye1",noHair,true);
        F(hair,"_KKSFrontHairOpacity",.35f);
        var hairMix=Snap(hair,"eye35",opaque,true);
        float left=Delta(opaque,noHair,0,126),right=Delta(opaque,noHair,130,N);
        float partial=Delta(hairMix,noHair,0,126);
        Expect(left>.005f && right<.0001f && partial>.001f && partial<left*.94f,
            "hair stencil L/R/mix "+left+" "+right+" "+partial);
        Drop(hair);stencil.enabled=false;Destroy(stencil.gameObject);Destroy(writer);
        yield return null;

        // The late green probe is behind the object, but drawn after transparent color.
        // Disable color-pass depth writes to isolate the depth-only behavior.
        var probe=Panel("depth probe",new Vector3(0,0,1.15f),4,4);
        var green=Pattern("green",(u,v)=>new Color(.013f,.85f,.028f,1));
        var late=Plate(green,3950);
        probe.sharedMaterial=late;
        var semi=Pattern("50pct",(u,v)=>new Color(.7f,.15f,.14f,.5f));
        var reference=ReadFrame();
        foreach(string family in new[]{"lilToonTransparent","lilToonTwoPassTransparent"}){
            float regular=0,regularOnly=0;
            foreach(bool hard in new[]{false,true}){
                var m=MaterialFor(family+(hard?"FullDepth":""));
                T(m,"_MainTex",semi);
                F(m,"_ZWrite",0);F(m,"_OutlineZWrite",0);F(m,"_PreZWrite",1);
                F(m,"_PreColorMask",0);F(m,"_PreCull",0);
                F(m,"_PreCutoff",.001f);F(m,"_SubpassCutoff",.001f);
                var shot=Snap(m,"depth",reference,true);
                int blocked=0;
                for(int i=0;i<shot.Length;i++)if(Diff(shot[i],reference[i])>.02f)blocked++;
                tests.WriteLine("DATA\tdepth "+m.shader.name+" "+blocked);
                if(!hard)regular=blocked;
                else if(family=="lilToonTransparent")
                    Expect(regular>9000 && blocked>regular*1.25f && blocked>32000,"depth dither/full "+family+" "+regular+"/"+blocked);
                else
                    Expect(regular>32000 && blocked==regular,"two-pass FORWARD_BACK writes depth "+regular+"/"+blocked);
                // Built-in Forward does not automatically run this named DepthOnly pass.
                ball.enabled=false;
                var command=new CommandBuffer();
                int index=m.FindPass("DEPTH_ONLY");
                if(index<0)throw new Exception("depth pass missing");
                command.DrawMesh(sphere,Matrix4x4.identity,m,0,index);
                cam.AddCommandBuffer(CameraEvent.AfterForwardOpaque,command);
                var only=Record(m.shader.name,"depthOnly",reference,true);
                cam.RemoveCommandBuffer(CameraEvent.AfterForwardOpaque,command);
                command.Release();
                int count=0;
                for(int i=0;i<only.Length;i++)if(Diff(only[i],reference[i])>.02f)count++;
                if(!hard)regularOnly=count;
                else Expect(regularOnly>9000 && count>regularOnly*1.25f && count>32000,"depth-only dither/full "+family+" "+regularOnly+"/"+count);
                Drop(m);
            }
        }
        probe.enabled=false;Destroy(probe.gameObject);Destroy(late);
        yield return null;

        var tess=MaterialFor("lilToonTessellation");
        Mesh low=MakeSphere(12,8);
        var mf=ball.GetComponent<MeshFilter>();
        mf.sharedMesh=low;
        F(tess,"_TessFactorMax",1);F(tess,"_TessStrength",0);
        var lowShot=Snap(tess,"low",empty,true);
        F(tess,"_TessEdge",2);F(tess,"_TessFactorMax",6);F(tess,"_TessStrength",1);
        Snap(tess,"high",lowShot,true);
        mf.sharedMesh=sphere;Drop(tess);Destroy(low);
        var cut=MaterialFor("lilToonCutout");
        var solid=Snap(cut,"solid",empty,true);
        V(cut,"_DissolveParams",new Vector4(1,0,.51f,.04f));T(cut,"_DissolveMask",mask);
        C(cut,"_DissolveColor",new Color(.4f,.7f,.12f,1));
        Snap(cut,"dissolve",solid,true);Drop(cut);
        foreach(string name in new[]{"lilToonRefraction","lilToonRefractionBlur","lilToonGem"}){
            var m=MaterialFor(name);
            F(m,"_RefractionStrength",0);F(m,"_Smoothness",.1f);
            var flat=Snap(m,"flat",empty,true);
            F(m,"_RefractionStrength",.21f);
            var bent=Snap(m,"bent",flat,true);
            tests.WriteLine("DATA\tgrab "+name+" "+Distance(flat,bent));
            Drop(m);
        }
        yield return null;

        var point=new GameObject("Point").AddComponent<Light>();
        point.type=LightType.Point;point.range=5;point.transform.position=new Vector3(.91f,.72f,-1.37f);
        point.color=new Color(1,.31f,.12f,1);point.intensity=1.32f;point.enabled=false;
        sun.intensity=.29f;
        foreach(string name in new[]{"lilToon",Skin,"lilToonTessellation","lilToonLite",Liquid}){
            var m=MaterialFor(name);
            if(name==Liquid){T(m,"_Texture2",mask);T(m,"_liquidmask",region);F(m,"_liquidftop",1.8f);C(m,"_LiquidColor",Color.white);}
            F(m,"_UseShadow",0);F(m,"_UseReflection",0);F(m,"_UseEmission",0);
            F(m,"_LightMinLimit",.02f);F(m,"_LightMaxLimit",2);
            F(m,"_VertexLightStrength",1);
            var key=Snap(m,"key",empty,true);
            point.renderMode=LightRenderMode.ForcePixel;point.enabled=true;
            var add=Snap(m,"point",key,true);
            point.renderMode=LightRenderMode.ForceVertex;
            var vertex=Snap(m,"vertex",key,true);
            F(m,"_VertexLightStrength",0);
            var off=Snap(m,"vertexOff",vertex,true);
            Expect(Distance(off,key)<.001f,"vertex strength zero "+name+" "+Distance(off,key));
            tests.WriteLine("DATA\tpoint/vertex "+name+" "+Distance(key,add)+" "+Distance(key,vertex));
            point.enabled=false;
            Drop(m);yield return null;
        }
        Destroy(point.gameObject);
        sun.intensity=.82f;
        sun.shadows=LightShadows.Hard;
        sun.shadowStrength=1;sun.shadowBias=.015f;sun.shadowNormalBias=.05f;
        sun.transform.rotation=Quaternion.Euler(14,12,0);
        var blocker=Panel("occluder",new Vector3(-.32f,.48f,-1.52f),.94f,.48f);
        blocker.shadowCastingMode=ShadowCastingMode.ShadowsOnly;
        var caster=Plate(region,2010);
        F(caster,"_AsUnlit",0);blocker.sharedMaterial=caster;
        var receiver=Surface("opaque base",sphere);
        receiver.enabled=false;
        var ground=Plate(main,2000);receiver.sharedMaterial=ground;
        foreach(string name in new[]{"lilToon",Skin,"lilToonTessellation",Liquid}){
            receiver.enabled=name==Liquid;
            var m=MaterialFor(name);
            if(name==Liquid){T(m,"_Texture2",mask);T(m,"_liquidmask",region);F(m,"_liquidftop",1.8f);C(m,"_LiquidColor",Color.white);}
            F(m,"_UseReflection",0);F(m,"_UseEmission",0);Shadow(m);F(m,"_ShadowBorder",.42f);
            F(m,"_ShadowReceive",0);
            var before=Snap(m,"noReceive",empty,true);
            F(m,"_ShadowReceive",1);
            var after=Snap(m,"receive",before,name!=Liquid);
            tests.WriteLine("DATA\tshadow "+name+" "+Distance(before,after));
            if(name==Liquid){
                // Preserve the original transparent queue. Also isolate BRP's
                // screen-space shadow selection from the toon shading math.
                Expect(Distance(before,after)<.0001f,"transparent queue KKS reference");
                m.renderQueue=2480;
                F(m,"_ShadowReceive",0);
                var lowQueue=Snap(m,"queue2480",empty,true);
                F(m,"_ShadowReceive",1);
                var lowReceive=Snap(m,"queue2480Receive",lowQueue,true);
                tests.WriteLine("DATA\tshadow at 2480 "+Distance(lowQueue,lowReceive));
            }
            Drop(m);yield return null;
        }
        receiver.enabled=false;Destroy(receiver.gameObject);Destroy(ground);
        blocker.enabled=false;Destroy(blocker.gameObject);Destroy(caster);
    }
}
