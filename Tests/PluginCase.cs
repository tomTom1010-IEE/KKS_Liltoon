#if !UNITY_2019_1_OR_NEWER
using System;
using System.Collections;
using System.IO;
using System.Reflection;
using UnityEngine;
using LilToon.KK;

public sealed partial class Series
{
    byte[] ImageFixture(int i)
    {
        const int w=64;
        var t=new Texture2D(w,w,TextureFormat.RGBA32,false);
        var p=new Color32[w*w];
        for(int j=0;j<p.Length;j++){
            int x=j%w,y=j/w;
            p[j]=new Color32((byte)((x*i*5+i*31)%250+5),(byte)((y*3+i*16)%250+5),
                (byte)((x*7+y*5+i*41)%250+5),255);
        }
        t.SetPixels32(p);t.Apply();
        var png=t.EncodeToPNG();
        Destroy(t);return png;
    }
    static float Route(Material m,Layout layout,string key)
    {
        for(int i=0;i<layout.Count;i++)
            if(layout[i].Name==key)return m.GetVector(Layout.IndexPrefix+(i/4))[i%4];
        throw new Exception("Missing route "+key);
    }
    IEnumerator PluginCase()
    {
        var go=ball.gameObject;
        const string name="LiveME";
        using(var me=new Me(output)){
            me.Prepare();me.Dependencies();me.Bind(library);
            var plugin=Assembly.LoadFrom(Path.Combine(Environment.GetEnvironmentVariable("LTKK_RUNTIME"),"KK_LilToon.dll"))
                .GetType("LilToon.KK.Plugin",true);
            var host=new GameObject("Cache host");
            DontDestroyOnLoad(host);
            bool events=mode=="events";
            var component=StartHost(host,plugin,events);
            yield return null;yield return null;
            Expect(component && component.enabled && Count(plugin,"Hooks")== (events?4:2),"ME hooks "+Count(plugin,"Hooks"));
            var cacheField=plugin.GetField("cache",BindingFlags.NonPublic|BindingFlags.Instance);
            var runtime=(PageCache)cacheField.GetValue(component);
            if(runtime==null)throw new Exception("Cache not started");
            var t1=me.Import(ImageFixture(1));
            var m0=MaterialFor("lilToon");m0.name=name;
            Expect(me.Set(go,name,"_MainTex",main),"set main");
            Expect(me.Scalar(go,name,"AsUnlit",1),"set unlit");
            Expect(me.Tint(go,name,"Color",new Color(.5f,.25f,.75f,.91f)),"ME color");
            var m=ball.sharedMaterial;
            Expect(m.GetColor("_Color")==new Color(.5f,.25f,.75f,.91f),"ME color roundtrip");
            var baseFrame=Record("lilToon","tinted",empty,true);
            me.Tint(go,name,"Color",Color.white);
            Expect(me.Set(go,name,"_Emission2ndMap",t1) && me.Scalar(go,name,"UseEmission2nd",1),"ME emission 2");
            m=ball.sharedMaterial;
            float until=Time.realtimeSinceStartup+4;
            while(Time.realtimeSinceStartup<until && (Route(m,standard,"_Emission2ndMap")<.5f || !runtime.Ready(m)))yield return null;
            Expect(m.GetTexture("_Emission2ndMap")==t1 && runtime.Ready(m) && Route(m,standard,"_Emission2ndMap")>.5f,"ME discovered and bound");
            var a=Record("lilToon","original",baseFrame,true);
            int first=Status(plugin).Uploaded;
            Expect(me.ST(go,name,"_Emission2ndMap",true,new Vector2(25,30)) &&
                me.ST(go,name,"_Emission2ndMap",false,new Vector2(-.38f,.17f)),"ME scaling");
            for(int j=0;j<8;j++)yield return null;
            var b=Record("lilToon","tiled",a,true);
            Expect(Status(plugin).Uploaded==first && m.GetTextureScale("_Emission2ndMap")==new Vector2(25,30),"ST without re-upload");
            // Import and replace in one update, as in Studio's ME file picker.
            // A preloaded texture already has a completed mip chain.
            var t2=me.Import(ImageFixture(4));
            Expect(RenderTexture.active==t2 && t2.useMipMap && t2.autoGenerateMips,"fresh ME import still bound");
            Expect(me.Set(go,name,"_Emission2ndMap",t2),"replace source");
            for(int j=0;j<120 && (Status(plugin).Uploaded==first || !runtime.Ready(m));j++)yield return null;
            Expect(m.GetTexture("_Emission2ndMap")==t2 && Status(plugin).Uploaded>first && runtime.Ready(m),"swap propagated");
            var replaced=Record("lilToon","replaced",b,true);
            // Compare the first cached render against direct sampling, before
            // the plugin has a chance to replan on the next LateUpdate.
            var direct=new Material(m);
            T(direct,"_EmissionMap",t2);
            direct.SetTextureScale("_EmissionMap",m.GetTextureScale("_Emission2ndMap"));
            direct.SetTextureOffset("_EmissionMap",m.GetTextureOffset("_Emission2ndMap"));
            F(direct,"_UseEmission2nd",0);F(direct,"_UseEmission",1);
            ball.sharedMaterial=direct;
            float diff=Distance(replaced,ReadFrame());
            ball.sharedMaterial=m;Destroy(direct);
            Expect(diff<.0002f,"fresh replacement direct vs page "+diff);

            string copy=me.Copy(go,name);
            Expect(!string.IsNullOrEmpty(copy) && ball.sharedMaterials.Length==2,"ME copy");
            m=ball.sharedMaterials[0];
            var clone=ball.sharedMaterials[1];
            tests.WriteLine("DATA\tME clone "+copy+" materials "+m.name+" "+clone.name);
            until=Time.realtimeSinceStartup+4;
            while(!runtime.Ready(clone) && Time.realtimeSinceStartup<until)yield return null;
            Expect(clone!=m && clone.GetTexture("_Emission2ndMap")==t2 && runtime.Ready(clone),"copied material restored");
            Expect(me.Set(go,copy,"_Emission2ndMap",t1),"ME edit clone");
            // ME calls renderer.materials, which may instantiate its newly added copy.
            var prior=clone;
            clone=ball.sharedMaterials[1];m=ball.sharedMaterials[0];
            until=Time.realtimeSinceStartup+4;
            do{yield return null;}while(!runtime.Ready(clone) && Time.realtimeSinceStartup<until);
            tests.WriteLine("DATA\tME reinstanced clone="+(clone!=prior));
            Expect(m.GetTexture("_Emission2ndMap")==t2 && clone.GetTexture("_Emission2ndMap")==t1 && runtime.Ready(clone),"independent clones");
            ball.sharedMaterials=new[]{clone};
            var copyImage=Record("lilToon","copy",replaced,true);
            ball.sharedMaterials=new[]{m};
            var origImage=Record("lilToon","originalAgain",copyImage,true);
            Expect(Distance(copyImage,b)<.0001f && Distance(origImage,replaced)<.0001f,"independent rendered copy and original");
            if(prior!=clone)Destroy(prior);

            // No yield between CopyMaterial and SetTexture: ME may reinstance
            // the new slot twice. Check the first rendered frame, not just Ready.
            string next=me.Copy(go,name);
            var temporary=ball.sharedMaterials[1];
            Assert(me.Set(go,next,"_Emission2ndMap",t1),"same-frame clone assignment");
            var edited=ball.sharedMaterials[1];m=ball.sharedMaterials[0];
            yield return null;
            ball.sharedMaterials=new[]{edited};
            Expect(runtime.Ready(edited) && Distance(b,ReadFrame())<.0001f,"first frame uses edited clone, not inherited page or fallback");
            ball.sharedMaterials=new[]{m};
            Expect(m.GetTexture("_Emission2ndMap")==t2 && Distance(replaced,ReadFrame())<.0001f,"same-frame edit leaves original intact");
            if(temporary!=edited)Destroy(temporary);
            Destroy(edited);

            bool swapped=false;
            foreach(string to in new[]{Skin,"lilToonTransparent",Liquid,Skin,"lilToon"}){
                Expect(me.Switch(go,name,to),"ME SetShader "+to);
                m=ball.sharedMaterial;
                Expect(m.shader==library[to].shader && m.GetTexture("_MainTex")==main,"shader changed "+to);
                if(to==Liquid || to==Skin){
                    until=Time.realtimeSinceStartup+3;
                    while(!m.GetTexture("_Texture2") && Time.realtimeSinceStartup<until)yield return null;
                    Expect(m.GetTexture("_Texture2") && m.GetTexture("_Texture3"),"default liquid on switch "+to);
                    if(to==Skin)Expect(m.GetTexture("_LiquidNormalMap") && m.GetTexture("_LiquidPatternTex"),"custom fallback");
                    if(to==Liquid){Expect(me.Set(go,name,"_Texture2",t1),"ME replaces built-in liquid");swapped=true;}
                }
                if(to==Liquid){yield return null;continue;}
                var layout=to==Skin?skin:standard;
                Expect(me.Set(go,name,"_Emission2ndMap",t2) && me.Scalar(go,name,"UseEmission2nd",1),"set active "+to);
                until=Time.realtimeSinceStartup+3.25f;
                do{yield return null;}while(Time.realtimeSinceStartup<until && (!runtime.Ready(m) || Route(m,layout,"_Emission2ndMap")<.5f));
                Expect(m.GetFloat(Layout.Marker)==layout.Key && runtime.Ready(m) && Route(m,layout,"_Emission2ndMap")>.5f,
                    "new layout "+to+" key "+m.GetFloat(Layout.Marker));
                if(to==Skin && swapped)Expect(m.GetTexture("_Texture2")==t1,"ME liquid preserved");
            }
            var stat=Status(plugin);
            Expect(Count(plugin,"Notifications")>=8,"ME notifications "+Count(plugin,"Notifications"));
            Expect(stat.Failed==0 && stat.Blocked==0 && stat.Unsupported==0,"plugin stats");
            Log("ME pages="+stat.Allocated+" uploads="+stat.Uploaded+" reuse="+stat.Reused+" shared="+stat.Shared);
            component.enabled=false;
            yield return null;
            Expect(Count(plugin,"Hooks")==0,"hooks removed");
            Expect(m.GetTexture("_Emission2ndMap")==t2 && Route(m,standard,"_Emission2ndMap")==0,"cleanup preserves user data");
            ball.sharedMaterial=null;ball.enabled=false;Destroy(host);Destroy(clone);Destroy(m);
            if(m0!=m)Destroy(m0);
            yield return null;
        }
    }
}
#endif
