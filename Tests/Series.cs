using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
#if !UNITY_2019_1_OR_NEWER
using LilToon.KK;
#endif

// Both engines run this file against a previously built bundle, never loose shaders.
public sealed partial class Series : MonoBehaviour
{
    string output,mode;
    AssetBundle content;
    readonly SortedDictionary<string,Material> library = new SortedDictionary<string,Material>(StringComparer.Ordinal);
    Camera cam;
    Light sun;
    MeshRenderer ball,wall;
    Mesh sphere;
    RenderTexture target;
    Texture2D read,preview;
    Texture2D main,mask,accent,normal,region,checker,gradient,noise;
    Color[] empty;
    const int N=256;
    StreamWriter results,tests;
    int errors,assertions,images;
    const string Skin="lilToonKKSSkin",Liquid="lilToonKKSLiquidOverlay",Front="lilToonKKSHairFront";
#if !UNITY_2019_1_OR_NEWER
    PageCache cache;
    Layout standard,skin;
    bool samplers;
#endif

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Boot()
    {
        if(string.IsNullOrEmpty(Environment.GetEnvironmentVariable("LTKK_OUTPUT")))return;
        var go=new GameObject("P2 QA");
        DontDestroyOnLoad(go);
        go.AddComponent<Series>();
    }
    string PathFor(string file){return Path.Combine(output,file);}
    void Receive(string message,string trace,LogType type)
    {
        if(type==LogType.Error || type==LogType.Exception || type==LogType.Assert)errors++;
    }
    void Expect(bool ok,string message)
    {
        assertions++;
        if(!ok) { errors++; Debug.LogWarning("[P2] Failed "+message); }
        tests.WriteLine((ok?"PASS":"FAIL")+"\t"+message);
    }
    IEnumerator Start()
    {
        output=Environment.GetEnvironmentVariable("LTKK_OUTPUT");
        mode=Environment.GetEnvironmentVariable("LTKK_CASE");
        Application.logMessageReceived+=Receive;
        Application.runInBackground=true;
        System.Threading.Thread.CurrentThread.CurrentCulture=CultureInfo.InvariantCulture;
        yield return null;
        var it=Run();
        while(true){
            try { if(!it.MoveNext())break; } catch(Exception ex) { Debug.LogException(ex);errors++;break; }
            yield return it.Current;
        }
        try {
            if(results!=null)results.Dispose();
            if(tests!=null)tests.Dispose();
#if !UNITY_2019_1_OR_NEWER
            if(cache!=null)cache.Dispose();
            if(samplers)DirectSamplers.Release();
#endif
            if(cam)cam.targetTexture=null;
            if(target)target.Release();
            if(content)content.Unload(false);
        }catch(Exception ex){Debug.LogException(ex);errors++;}
        yield return null;
        Application.logMessageReceived-=Receive;
        string verdict=errors==0 && assertions>0 ? "PASS":"FAIL";
        Debug.Log("[P2] Run "+verdict+" "+mode+" assertions="+assertions+" errors="+errors+" frames="+images);
        File.WriteAllText(PathFor("complete.txt"),verdict);
#if !UNITY_EDITOR
        Application.Quit();
#endif
    }

    IEnumerator Run()
    {
        results=new StreamWriter(PathFor("renders.csv"));
        results.WriteLine("shader,case,changed,magenta,invalid,pixelMean,delta,maxDelta");
        tests=new StreamWriter(PathFor("assertions.tsv"));
        tests.AutoFlush=true;
        string info=Application.unityVersion+" "+Application.platform+" "+SystemInfo.graphicsDeviceName+
            " "+SystemInfo.graphicsDeviceType+" Linear="+(QualitySettings.activeColorSpace==ColorSpace.Linear)+
            " MT="+SystemInfo.graphicsMultiThreaded+" SM="+SystemInfo.graphicsShaderLevel;
        Debug.Log("[P2] "+info);
        File.WriteAllText(PathFor("engine.txt"),info);
        Expect(QualitySettings.activeColorSpace==ColorSpace.Linear && SystemInfo.graphicsDeviceType==GraphicsDeviceType.Direct3D11,"Linear D3D11");
        if(mode=="empty"){yield return null;yield break;}
#if !UNITY_2019_1_OR_NEWER
        var archives=Directory.GetFiles(Environment.GetEnvironmentVariable("LTKK_RUNTIME"),"*.zipmod");
        if(archives.Length>0){
            Assert(archives.Length==1,"Expected one packaged zipmod");
            using(var env=new Me(output))content=env.OpenArchive(archives[0]);
        }else
#endif
        content=AssetBundle.LoadFromFile(Environment.GetEnvironmentVariable("LTKK_BUNDLE"));
        if(!content)throw new Exception("Bundle not loaded");
#if !UNITY_2019_1_OR_NEWER
        CommonLib.Source=content;
#endif
        content.LoadAllAssets<Shader>();
        using(var report=new StreamWriter(PathFor("passes.tsv"))){
            foreach(var go in content.LoadAllAssets<GameObject>()){
                Renderer r=go.GetComponentInChildren<Renderer>(true);
                if(!r || !r.sharedMaterial){Expect(false,"template "+go.name);continue;}
                var m=r.sharedMaterial;
                var name=m.shader.name;
                Expect(m.shader.isSupported && m.passCount>0 && go.name=="a_"+name,"prefab "+go.name+" shader "+name);
                library.Add(name,m);
                report.Write(name+"\t"+m.renderQueue+"\t"+m.passCount);
                for(int i=0;i<m.passCount;i++)report.Write("\t"+m.GetPassName(i));
                report.WriteLine();
            }
        }
        Expect(library.Count==30,"templates "+library.Count);
#if !UNITY_2019_1_OR_NEWER
        standard=Catalog.Main(false);
        skin=Catalog.Main(true);
        if(mode!="plugin" && mode!="events" && mode!="matrix" && mode!="native" && mode!="nativehair" &&
            mode!="switching" && mode!="persistWrite" && mode!="persistRead"){
            DirectSamplers.Acquire();samplers=true;
            cache=new PageCache(new Limits{Warning=s=>Debug.LogWarning("[P2] "+s)});
        }
#endif
        Setup();
        yield return null;
        empty=ReadFrame();
        Expect(empty[0].r>0.001f && Delta(empty,empty[0])>0.015f,"reference backdrop");
        if(mode=="series"){
            foreach(var pair in library){
                string name=pair.Key;
                var m=MaterialFor(name);
                Publish(m);
                Record(name,"default",empty,name!=Liquid);
                Features(m);
                Publish(m);
                Record(name,"features",empty,true);
                Drop(m);
                yield return null;
            }
            Expect(images==60,"two captures per shader");
        }else{
            IEnumerator extra=Extra();
            while(extra.MoveNext())yield return extra.Current;
        }
#if !UNITY_2019_1_OR_NEWER
        if(cache!=null){
            var c=cache.Stats;
            Expect(c.Waiting==0 && c.Blocked==0 && c.Unsupported==0 && c.Failed==0,"cache healthy");
            Debug.Log("[P2] pages="+c.Allocated+" uploads="+c.Uploaded+" reused="+c.Reused+" peak="+c.Peak);
        }
#endif
    }
    IEnumerator Extra()
    {
        if(mode=="probes")return ProbeMatrix();
        if(mode=="effects")return Effects();
        if(mode=="passes")return Passes();
        if(mode=="layers")return Layers();
        if(mode=="mixed")return Mixed();
        if(mode=="queues")return Queues();
        if(mode=="light")return LightCases();
        if(mode=="normals")return Normals();
        if(mode=="defaults")return Defaults();
#if !UNITY_2019_1_OR_NEWER
        if(mode=="persistWrite" || mode=="persistRead")return Persistence();
        if(mode=="plugin" || mode=="events")return PluginCase();
        if(mode=="matrix")return Matrix();
        if(mode=="native")return Native();
        if(mode=="nativehair")return NativeHair();
        if(mode=="switching")return Switching();
        if(mode=="encoding")return EncodingCase();
#endif
        throw new Exception("unknown case "+mode);
    }

    Material MaterialFor(string name)
    {
        var m=new Material(library[name]);
        T(m,"_MainTex",main);
        ball.sharedMaterial=m;
        ball.enabled=true;
        return m;
    }
    void Publish(Material m)
    {
#if !UNITY_2019_1_OR_NEWER
        if(!m.HasProperty(Layout.Marker))return;
        var layout=m.shader.name==Skin?skin:standard;
        if(!cache.Track(m,layout))throw new Exception("Layout mismatch "+m.shader.name);
        cache.Changed(m);
        for(int i=0;i<100;i++){
            cache.Tick(64);
            if(cache.Ready(m))return;
        }
        throw new Exception("Not ready "+m.shader.name);
#endif
    }
    void Drop(Material m)
    {
        ball.enabled=false;ball.sharedMaterial=null;
#if !UNITY_2019_1_OR_NEWER
        if(cache!=null)cache.Forget(m);
#endif
        Destroy(m);
    }
    static void F(Material m,string k,float v){if(m.HasProperty(k))m.SetFloat(k,v);}
    static void C(Material m,string k,Color v){if(m.HasProperty(k))m.SetColor(k,v);}
    static void V(Material m,string k,Vector4 v){if(m.HasProperty(k))m.SetVector(k,v);}
    static void T(Material m,string k,Texture v){if(m.HasProperty(k))m.SetTexture(k,v);}
    void Features(Material m)
    {
        F(m,"_UseShadow",1);F(m,"_ShadowStrength",.85f);F(m,"_ShadowBorder",.73f);
        C(m,"_ShadowColor",new Color(.46f,.35f,.59f,1));
        T(m,"_ShadowBlurMask",mask);T(m,"_ShadowStrengthMask",mask);
        F(m,"_UseRim",1);C(m,"_RimColor",new Color(.19f,.86f,.94f,.62f));
        T(m,"_RimColorTex",accent);F(m,"_RimBorder",.22f);
        F(m,"_UseMatCap",1);T(m,"_MatCapTex",accent);T(m,"_MatCapBlendMask",mask);
        F(m,"_MatCapBlend",.31f);F(m,"_MatCapBlendMode",1);
        F(m,"_UseBumpMap",1);T(m,"_BumpMap",normal);F(m,"_BumpScale",.53f);
        if(m.shader.name==Skin){T(m,"_NormalMap",normal);F(m,"_NormalMapScale",.53f);}
        F(m,"_UseReflection",1);F(m,"_ApplySpecular",1);F(m,"_Smoothness",.57f);T(m,"_SmoothnessTex",mask);
        F(m,"_UseOutline",1);F(m,"_OutlineWidth",.24f);C(m,"_OutlineColor",new Color(.07f,.022f,.18f,1));
        F(m,"_UseMain2ndTex",1);T(m,"_Main2ndTex",accent);T(m,"_Main2ndBlendMask",mask);
        C(m,"_Color2nd",new Color(.64f,1,.88f,.42f));T(m,"_TriMask",mask);
        if(m.HasProperty("_Main2ndTex")){
            m.SetTextureScale("_Main2ndTex",new Vector2(2.25f,3.5f));
            m.SetTextureOffset("_Main2ndTex",new Vector2(-.2f,.16f));
        }
        F(m,"_UseEmission2nd",1);T(m,"_Emission2ndMap",accent);T(m,"_Emission2ndBlendMask",mask);
        C(m,"_Emission2ndColor",new Color(.11f,.22f,.38f,1));
        if(m.shader.name==Skin || m.shader.name==Liquid){
            T(m,"_liquidmask",region);F(m,"_liquidftop",1.9f);
            C(m,"_LiquidColor",new Color(.16f,.81f,1,.92f));
            T(m,"_overtex3",accent);C(m,"_overcolor3",new Color(1,.3f,.17f,.31f));
            T(m,"_ColMask",mask);C(m,"_Col1",new Color(1,.64f,.27f,1));
        }
        if(m.shader.name.Contains("Fur")){
            V(m,"_FurVector",new Vector4(.26f,0,1,.15f));T(m,"_FurNoiseMask",noise);
            F(m,"_FurLayerNum",4);F(m,"_FurRootOffset",.3f);
        }
        if(m.shader.name.Contains("Refraction"))F(m,"_RefractionStrength",.14f);
    }
}
