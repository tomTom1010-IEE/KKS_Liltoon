#if !UNITY_2019_1_OR_NEWER
using System;
using System.Collections;
using System.IO;
using System.Reflection;
using UnityEngine;
using LilToon.KK;

public sealed partial class Series
{
    static Material NativeMaterial(AssetBundle bundle,string prefab,string name)
    {
        var asset=bundle.LoadAsset<GameObject>(prefab);
        if(!asset)throw new Exception(prefab);
        // Read renderer references on the asset, never instantiate the game prefab.
        foreach(var r in asset.GetComponentsInChildren<Renderer>(true))
            foreach(var m in r.sharedMaterials)if(m && m.name==name)return m;
        throw new Exception(name);
    }
    IEnumerator NativeHair()
    {
        var dir=Path.Combine(Environment.GetEnvironmentVariable("LTKK_GAME"),"abdata/chara");
        var head=AssetBundle.LoadFromFile(Path.Combine(dir,"bo_head_00.unity3d"));
        var front=AssetBundle.LoadFromFile(Path.Combine(dir,"bo_hair_f_00.unity3d"));
        const string label="cf_m_hair_f_01_00";
        var eye=NativeMaterial(head,"p_cf_head_00","cf_m_sirome_00");
        var hair=NativeMaterial(front,"p_cf_hair_f_01",label);
        Expect(eye.shader.name=="Shader Forge/toon_eyew_lod0" && eye.renderQueue==2901 && eye.shader.isSupported,"stock eye");
        Expect(hair.shader.name=="Shader Forge/main_hair_front" && hair.renderQueue==2850,"stock hair");
        var panel=Panel("left eye",new Vector3(-.96f,0,1.1f),1.92f,4);
        var writer=new Material(eye);
        T(writer,"_MainTex",Texture2D.whiteTexture);
        panel.sharedMaterial=writer;
        var original=new Material(hair);
        original.name=label;
        T(original,"_MainTex",Texture2D.whiteTexture);
        ball.sharedMaterial=original;
        ball.enabled=true;
        using(var me=new Me(output)){
            me.Prepare();me.Dependencies();me.Bind(library);
            var plugin=Assembly.LoadFrom(Path.Combine(Environment.GetEnvironmentVariable("LTKK_RUNTIME"),"KK_LilToon.dll"))
                .GetType("LilToon.KK.Plugin",true);
            var host=new GameObject("hair test");
            var component=StartHost(host,plugin,false);
            Expect(me.Switch(ball.gameObject,label,Front),"ME native hair switch");
            var m=ball.sharedMaterial;
            Expect(m.shader==library[Front].shader && m.renderQueue==2850,"native front queue "+m.renderQueue);
            Expect(m.GetFloat("_DstBlend")==10 && m.GetFloat("_Cutoff")<.002f && m.GetFloat("_StencilRef")==2,
                "native hair preset dst="+m.GetFloat("_DstBlend")+" cutoff="+m.GetFloat("_Cutoff"));
            Expect(m.GetColor("_Color")==hair.GetColor("_Color"),"native hair color retained");
            yield return null;yield return null;
            foreach(int q in new[]{2801,2901}){
                writer.renderQueue=q;
                Color[] before=empty,zero=null,one=null;
                foreach(float a in new[]{0f,1f,.35f}){
                    Expect(me.Scalar(ball.gameObject,label,"KKSFrontHairOpacity",a),"ME front opacity "+a);
                    var shot=Record(Front,"eye"+q+"_"+Mathf.RoundToInt(100*a),before,a==0 || q==2801);
                    if(a==0)zero=shot;
                    if(a==1)one=shot;
                    before=shot;
                }
                float l=Delta(zero,one,0,126),r=Delta(zero,one,130,N),mid=Delta(zero,before,0,126);
                Expect(r<.0001f && (q==2801?l>.005f && mid>.001f && mid<l*.94f:l<.0001f && mid<.0001f),
                    "native eye "+q+" L/R/mix "+l+" "+r+" "+mid);
            }
            Expect(eye.renderQueue==2901 && hair.shader.name=="Shader Forge/main_hair_front","stock assets unchanged");
            component.enabled=false;
            ball.enabled=false;ball.sharedMaterial=null;
            Destroy(panel.gameObject);Destroy(writer);Destroy(host);Destroy(m);
            if(original!=m)Destroy(original);
            yield return null;
        }
        head.Unload(true);front.Unload(true);
    }

    // Read just the installed material and textures, not a prefab or a save.
    // None of these inputs or their screenshots are redistributed.
    IEnumerator Native()
    {
        var dir=Path.Combine(Environment.GetEnvironmentVariable("LTKK_GAME"),"abdata/chara");
        var head=AssetBundle.LoadFromFile(Path.Combine(dir,"bo_head_00.unity3d"));
        var detail=AssetBundle.LoadFromFile(Path.Combine(dir,"mt_face_detail_00.unity3d"));
        Assert(head && detail,"KK native head assets unavailable");
        var source=head.LoadAsset<Material>("cf_m_face_00");
        var face=head.LoadAsset<Texture2D>("cf_face_00_t");
        var bump=detail.LoadAsset<Texture2D>("cf_face_00_n");
        Assert(source && face && bump,"native inputs unavailable");
        Assert(source.shader.name=="Shader Forge/main_skin","KK material");
        var original=new Material(source);
        const string label="cf_m_face_00";
        original.name=label;T(original,"_MainTex",face);T(original,"_NormalMap",bump);
        var actor=new GameObject("KK skin");
        var renderer=actor.AddComponent<SkinnedMeshRenderer>();
        var weights=new BoneWeight[sphere.vertexCount];
        for(int i=0;i<weights.Length;i++)weights[i].weight0=1;
        sphere.boneWeights=weights;
        sphere.bindposes=new[]{Matrix4x4.identity};
        renderer.updateWhenOffscreen=true;
        renderer.rootBone=actor.transform;renderer.bones=new[]{actor.transform};
        renderer.sharedMesh=sphere;renderer.sharedMaterial=original;
        actor.SetActive(false);

        using(var me=new Me(output)){
            me.Prepare();me.Dependencies();me.Bind(library);
            var plugin=Assembly.LoadFrom(Path.Combine(Environment.GetEnvironmentVariable("LTKK_RUNTIME"),"KK_LilToon.dll"))
                .GetType("LilToon.KK.Plugin",true);
            var host=new GameObject("function test");
            var component=StartHost(host,plugin,false,true);
            var runtime=(PageCache)plugin.GetField("cache",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(component);
            for(int i=0;i<3;i++)yield return null;
            Expect(Count(plugin,"Hooks")==0 && !runtime.Ready(original),"polling only, inactive renderer untouched");
            actor.SetActive(true);
            Expect(me.Switch(actor,label,Skin),"switch native face");
            Material m=renderer.sharedMaterial;
            Assert(m.shader==library[Skin].shader,"native material not switched");
            var until=Time.realtimeSinceStartup+6;
            while(!runtime.Ready(m) && Time.realtimeSinceStartup<until)yield return null;
            Expect(runtime.Ready(m),"active skinned mesh discovered");
            foreach(string key in new[]{"_DetailMask","_Texture2","_Texture3","_liquidmask","_overtex2"}){
                var t=source.GetTexture(key);
                Expect(t && m.GetTexture(key)==t,"preserve "+key);
            }
            Expect(m.GetTexture("_NormalMap")==bump && m.GetTexture("_MainTex")==face,"runtime normal and main carried over");
            Expect(m.GetTexture("_LiquidPatternTex") && m.GetTexture("_LiquidNormalMap"),"custom liquid defaults filled");
            var lit=Record(Skin,"switched",empty,true);
            Shadow(m);
            F(m,"_ShadowBorder",.43f);F(m,"_ShadowPostAO",1);
            var shadow=Record(Skin,"shaded",lit,true);
            Expect(me.Scalar(actor,label,"UseDetailMaskForShadowPost",1),"ME native detail mode");
            var maskShot=Record(Skin,"detail",shadow,true);
            F(m,"_UseBumpMap",1);F(m,"_NormalMapScale",1.5f);
            Reflect(m);
            var shiny=Record(Skin,"bumped",maskShot,true);
            C(m,"_LiquidColor",new Color(.10f,.41f,1,.95f));F(m,"_liquidface",2);
            var wet=Record(Skin,"liquid",shiny,true);
            Expect(me.Set(actor,label,"_MatCapTex",face) && me.Scalar(actor,label,"UseMatCap",1),"ME compressed map");
            until=Time.realtimeSinceStartup+3;
            do{yield return null;}while((Route(m,skin,"_MatCapTex")<.5f || !runtime.Ready(m)) && Time.realtimeSinceStartup<until);
            Expect(runtime.Ready(m) && Route(m,skin,"_MatCapTex")>.5f,"DXT cache");
            Record(Skin,"cap",wet,true);
            actor.SetActive(false);
            until=Time.realtimeSinceStartup+6;
            do{yield return null;}while(runtime.Ready(m) && Time.realtimeSinceStartup<until);
            Expect(!runtime.Ready(m) && Route(m,skin,"_MatCapTex")==0,"retire cached pages when hidden");
            actor.SetActive(true);
            until=Time.realtimeSinceStartup+6;
            while(!runtime.Ready(m) && Time.realtimeSinceStartup<until)yield return null;
            Expect(runtime.Ready(m) && Route(m,skin,"_MatCapTex")>.5f && m.GetTexture("_MatCapTex")==face,"restore on reshow");
            component.enabled=false;
            Expect(m.GetTexture("_MainTex")==face && source.shader.name=="Shader Forge/main_skin","no asset changes");
            Destroy(host);Destroy(actor);Destroy(m);
            if(m!=original)Destroy(original);
            yield return null;
        }
        head.Unload(true);detail.Unload(true);
    }
}
#endif
