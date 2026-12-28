using System;
using System.Collections;
using System.IO;
using System.Reflection;
using UnityEngine;
using UnityEngine.Rendering;

// This separate Windows player has no build-time reference to the shipped
// runtime or BepInEx. Only the temporary installation is visible at startup.
public sealed class ChainCheck : MonoBehaviour
{
    const BindingFlags AnyStatic=BindingFlags.Static|BindingFlags.NonPublic|BindingFlags.Public;
    const string Id="tomtom.liltoon.kk.texturecache";
    string folder;
    int errors;
    int passed;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Init()
    {
        if(string.IsNullOrEmpty(Environment.GetEnvironmentVariable("LTKK_CHAIN")))return;
        var go=new GameObject("Loader QA");
        DontDestroyOnLoad(go);
        go.AddComponent<ChainCheck>();
    }
    void Log(string text,string trace,LogType kind)
    {
        if(kind==LogType.Error || kind==LogType.Exception || kind==LogType.Assert)errors++;
    }
    void Check(bool ok,string what)
    {
        if(!ok)throw new Exception(what);
        passed++;
        Debug.Log("[Chain] OK "+what);
    }
    IEnumerator Start()
    {
        folder=Environment.GetEnvironmentVariable("LTKK_CHAIN");
        Application.runInBackground=true;
        Application.logMessageReceived+=Log;
        yield return null;
        var it=CheckHost();
        while(true){
            try {if(!it.MoveNext())break;}catch(Exception e){Debug.LogException(e);errors++;break;}
            yield return it.Current;
        }
        yield return null;
        // Short standalone runs can finish before BepInEx's disk log timer.
        // Flush the actual listener; the release check still reads its file.
        try{
            var logger=Find("BepInEx").GetType("BepInEx.Logging.Logger",true);
            var listeners=(IEnumerable)logger.GetProperty("Listeners",AnyStatic).GetValue(null,null);
            bool flushed=false;
            foreach(object listener in listeners){
                var type=listener.GetType();
                if(type.FullName!="BepInEx.Logging.DiskLogListener")continue;
                var property=type.GetProperty("LogWriter",BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic);
                var writer=(TextWriter)property.GetValue(listener,null);
                writer.Flush();
                flushed=true;
            }
            if(!flushed)throw new IOException("No disk log listener in the isolated host");
        }catch(Exception e){Debug.LogException(e);errors++;}
        Application.logMessageReceived-=Log;
        string result=errors==0 && passed>0?"PASS":"FAIL";
        Debug.Log("[Chain] "+result+" checks="+passed+" errors="+errors);
        File.WriteAllText(Path.Combine(folder,"complete.txt"),result);
        Application.Quit();
    }
    static Assembly Find(string name)
    {
        foreach(var assembly in AppDomain.CurrentDomain.GetAssemblies())
            if(assembly.GetName().Name==name)return assembly;
        return null;
    }
    static Color Center(Camera camera,RenderTexture rt,Texture2D read)
    {
        var saved=RenderTexture.active;
        try{
            camera.Render();
            RenderTexture.active=rt;
            read.ReadPixels(new Rect(32,32,1,1),0,0,false);
            return read.GetPixel(0,0);
        }finally{RenderTexture.active=saved;}
    }
    IEnumerator CheckHost()
    {
        var name=Path.GetFileName(folder);
        var be=Path.Combine(folder,"BepInEx");
        var core=Path.Combine(be,"core");
        var plugins=Path.Combine(Path.Combine(be,"plugins"),"LilToonKK");
        Check(!Application.isEditor && Application.unityVersion=="5.6.2f1" &&
            SystemInfo.graphicsDeviceType==GraphicsDeviceType.Direct3D11 && QualitySettings.activeColorSpace==ColorSpace.Linear,"linear player");
        Check(Find("KK_LilToon")==null && Find("LilToon.KK.Runtime")==null && Find("BepInEx")==null,"clean player");
        var b=Assembly.LoadFrom(Path.Combine(core,"BepInEx.dll"));
        var paths=b.GetType("BepInEx.Paths",true);
        var managed=Path.Combine(Application.dataPath,"Managed");
        paths.GetMethod("SetExecutablePath",AnyStatic).Invoke(null,new object[]{
            Path.Combine(folder,name+".exe"),be,managed,null});
        Check((string)paths.GetProperty("ProcessName",AnyStatic).GetValue(null,null)==name,"process "+name);
        Check((string)paths.GetProperty("GameRootPath",AnyStatic).GetValue(null,null)==folder,"isolated config");
        var pre=Assembly.LoadFrom(Path.Combine(core,"BepInEx.Preloader.dll"));
        var target=pre.GetType("BepInEx.Preloader.PreloaderRunner",true).GetMethod("LocalResolve",AnyStatic);
        var resolver=(ResolveEventHandler)Delegate.CreateDelegate(typeof(ResolveEventHandler),target);
        AppDomain.CurrentDomain.AssemblyResolve+=resolver;
        var chain=b.GetType("BepInEx.Bootstrap.Chainloader",true);
        chain.GetMethod("Initialize",AnyStatic).Invoke(null,new object[]{null,false,null});
        chain.GetMethod("Start",AnyStatic).Invoke(null,null);
        yield return null;
        var infos=(IDictionary)chain.GetProperty("PluginInfos",AnyStatic).GetValue(null,null);
        var failures=(IList)chain.GetProperty("DependencyErrors",AnyStatic).GetValue(null,null);
        Check(failures.Count==0,"dependency check");
        if(name=="OtherPlayer"){
            Check(infos.Count==0 && !Shader.GetGlobalTexture("_LTKKRepeat"),"rejected unrelated process");
            yield break;
        }
        Check(infos.Count==1 && infos.Contains(Id),"chainloader discovery");
        var info=infos[Id];
        var instance=info.GetType().GetProperty("Instance").GetValue(info,null) as Behaviour;
        Check(instance && instance.isActiveAndEnabled,"enabled plugin");
        Check(File.Exists(Path.Combine(Path.Combine(be,"config"),Id+".cfg")),"config generated");
        var lib=Find("LilToon.KK.Runtime");
        Check(lib!=null && string.Equals(Path.GetFullPath(lib.Location),
            Path.Combine(plugins,"LilToon.KK.Runtime.dll"),StringComparison.OrdinalIgnoreCase),"sibling runtime resolved");
        Check(Shader.GetGlobalTexture("_LTKKRepeat") && Shader.GetGlobalTexture("_LTKKClamp") &&
            Shader.GetGlobalTexture("_LTKKNormal"),"samplers bound");
        var bundle=AssetBundle.LoadFromFile(Environment.GetEnvironmentVariable("LTKK_BUNDLE"));
        Check(bundle,"bundle");
        var prefab=bundle.LoadAsset<GameObject>("a_lilToon");
        var m=new Material(prefab.GetComponent<MeshRenderer>().sharedMaterial);
        var go=GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.GetComponent<Renderer>().sharedMaterial=m;
        m.SetFloat("_AsUnlit",1);m.SetFloat("_UseOutline",0);m.SetFloat("_UseEmission2nd",1);
        m.SetColor("_Emission2ndColor",Color.white);m.SetFloat("_Emission2ndBlend",1);
        m.SetTexture("_MainTex",Texture2D.blackTexture);
        var cam=new GameObject("Camera").AddComponent<Camera>();
        cam.enabled=false;
        cam.transform.position=new Vector3(0,0,-2);
        cam.clearFlags=CameraClearFlags.SolidColor;
        cam.backgroundColor=Color.black;
        cam.renderingPath=RenderingPath.Forward;
        var rt=new RenderTexture(64,64,24,RenderTextureFormat.ARGBHalf,RenderTextureReadWrite.Linear);
        var read=new Texture2D(1,1,TextureFormat.RGBAFloat,false,true);
        cam.targetTexture=rt;
        var pixels=new Color32[64*64];
        for(int j=0;j<2;j++){
            var t=new Texture2D(64,64,TextureFormat.RGBA32,true,true);
            for(int i=0;i<pixels.Length;i++)pixels[i]=j==0?new Color32(255,0,0,255):new Color32(0,255,0,255);
            t.SetPixels32(pixels);t.Apply(true,true);
            m.SetTexture("_Emission2ndMap",t);
            float until=Time.realtimeSinceStartup+10;
            bool ok=false;
            Color c=Color.black;
            do{
                yield return null;
                if(m.GetVector("_LTKKIndex0").x<.5f)continue;
                c=Center(cam,rt,read);
                ok=c[j]>.4f && c[1-j]<.02f && c.b<.02f;
            }while(!ok && Time.realtimeSinceStartup<until);
            Check(ok,"auto upload "+j+" "+c);
        }
        instance.enabled=false;
        yield return null;
        Check(!Shader.GetGlobalTexture("_LTKKNormal") && m.GetVector("_LTKKIndex0").x==0,"disabled cleanup");
        cam.targetTexture=null;rt.Release();
        bundle.Unload(false);
    }
}
