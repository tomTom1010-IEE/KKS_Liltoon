using System;
using System.Reflection;
using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LilToon.KK
{
    [BepInPlugin(Id,"lilToon KK texture cache","0.2.0")]
    [BepInProcess("Koikatu.exe"),BepInProcess("KoikatuVR.exe"),BepInProcess("CharaStudio.exe")]
    public sealed class Plugin : BaseUnityPlugin
    {
        const string Id="tomtom.liltoon.kk.texturecache";
        static Plugin current;
        PageCache cache;
        Discovery discovery;
        Harmony hooks;
        ConfigEntry<bool> events,fast;
        int resident,upload,count,edge,settle;
        float frame;
        bool started,probed,compact,lower;
        public static int Notifications {get;private set;}
        public static int Hooks {get;private set;}
        public static string LastError {get;private set;}

        static bool TargetVersion(string version)
        {
            // Both games ship CharaStudio.exe. A process filter on its own
            // must not activate this Unity 5.6 plugin inside Sunshine.
            return version!=null && version.StartsWith("5.6.2",StringComparison.Ordinal) &&
                   version.Length>5 && !char.IsDigit(version[5]);
        }
        void Awake()
        {
            if(!TargetVersion(Application.unityVersion)){enabled=false;return;}
            resident=Config.Bind("Budget","ResidentMiB",Limits.DefaultMiB,"Target capacity of derived GPU pages only. Restart to apply.").Value;
            upload=Config.Bind("Budget","UploadMiB",20,"Bytes submitted per frame, except for one indivisible slice.").Value;
            count=Config.Bind("Budget","Slices",4,"Maximum slices submitted per frame.").Value;
            settle=Config.Bind("Budget","SettleFrames",1,"Coalesce new slot assignments for 0-8 quiet frames (48 tick hard limit). Existing texture edits are immediate.").Value;
            frame=Config.Bind("Budget","Milliseconds",1.25f,"Soft CPU submission budget. A single driver call cannot be interrupted.").Value;
            compact=Config.Bind("Budget","CompactUnknown8",false,"Decode unidentified LDR Texture2D inputs into linear RGBA8 rather than half. Reduces memory but quantizes dark values. ME RTs are unaffected.").Value;
            edge=Config.Bind("Budget","MaxCachedEdge",0,"Optional cache resolution limit in pixels. 0 preserves all levels. Uses existing lower mips only; no effect on no-mip sources or direct slots.").Value;
            lower=Config.Bind("Budget","LowerMipsOnPressure",true,"Try existing lower mips on page or memory pressure. Other large cached materials can also step down. Retry compatible upgrades when space is freed. Never resize a source.").Value;
            events=Config.Bind("Integration","MaterialEditorEvents",false,"Use the legacy four ME hooks instead of renderer notifications. Restart to apply.");
            fast=Config.Bind("Integration","FastMaterialRefresh",true,"Watch ME renderer assignments and instances. Turn off both integration options for polling only. Restart to apply.");
            started=true;
            if(isActiveAndEnabled)StartCache();
        }
        void OnEnable(){if(started)StartCache();}
        void StartCache()
        {
            if(cache!=null)return;
            try{
                cache=new PageCache(new Limits {
                    ResidentBytes=(long)Math.Max(1,resident)<<20,
                    BytesPerFrame=(long)Math.Max(1,upload)<<20,
                    UploadsPerFrame=Math.Max(1,count),Milliseconds=Math.Max(0.1f,frame),SettleFrames=Math.Min(8,Math.Max(0,settle)),
                    CompactUnknown8=compact,MaxCachedEdge=Math.Max(0,edge),LowerMipsOnPressure=lower,Warning=s=>Logger.LogWarning(s)
                });
                discovery=new Discovery(cache,gameObject,Catalog.Main(false),Catalog.Main(true));
                DirectSamplers.Acquire();
                current=this;
                Notifications=Hooks=0;
                LastError=null;
                SceneManager.sceneLoaded+=Loaded;
                SceneManager.sceneUnloaded+=Unloaded;
                probed=false;
            }catch(Exception e){LastError=e.ToString();StopCache();Logger.LogError(e);}
        }
        void Loaded(Scene s,LoadSceneMode mode){discovery.Rescan();}
        void Unloaded(Scene s){discovery.Rescan();}
        static void MaterialEvent(GameObject __0)
        {
            if(current && current.discovery!=null){current.discovery.Notify(__0);Notifications++;}
        }
        static void RendererEvent(Renderer __1)
        {
            // GetMaterials can instance a clone. Wait until ME has finished
            // editing the renderer before inspecting its final sharedMaterials.
            if(current && current.discovery!=null){current.discovery.NotifyRenderer(__1);Notifications++;}
        }
        void Events()
        {
            probed=true;
            // ME is optional. Do not patch Unity texture APIs globally. The
            // incremental hierarchy pass also finds materials loaded without ME.
            Type api=null;
            foreach(var assembly in AppDomain.CurrentDomain.GetAssemblies())
                if(assembly.GetName().Name=="KK_MaterialEditor")
                    api=assembly.GetType("MaterialEditorAPI.MaterialAPI",false);
            if(api==null){LastError="ME API unavailable";return;}
            hooks=new Harmony(Id);
            bool legacy=events.Value;
            var method=typeof(Plugin).GetMethod(legacy?"MaterialEvent":"RendererEvent",BindingFlags.Static|BindingFlags.NonPublic);
            var names=legacy?new[]{"SetTexture","SetShader","SetMaterials","CopyMaterial"}:new[]{"GetMaterials","SetMaterials"};
            foreach(string name in names){
                try{
                    var m=api.GetMethod(name,BindingFlags.Public|BindingFlags.Static);
                    var args=m==null?null:m.GetParameters();
                    if(args!=null && args.Length>0 && args[0].ParameterType==typeof(GameObject) &&
                       (legacy || (args.Length>1 && args[1].ParameterType==typeof(Renderer)))){
                        hooks.Patch(m,postfix:new HarmonyMethod(method));Hooks++;
                    }
                }catch(Exception e){LastError=e.ToString();Logger.LogWarning(name+" event unavailable; polling remains active: "+e.Message);}
            }
            Logger.LogInfo("Hotfix 2: ME "+(legacy?"legacy":"renderer")+" hooks "+Hooks+"/"+names.Length+"; visibility tracking active.");
        }
        public static void Invalidate(Texture t){if(current && current.cache!=null)current.cache.Invalidate(t);}
        public static void SetEncoding(Texture2D t,InputEncoding encoding){if(current && current.cache!=null)current.cache.SetEncoding(t,encoding);}
        public static void SetLive(Texture t,bool enabled){if(current && current.cache!=null)current.cache.SetLive(t,enabled);}
        public static void Notify(GameObject owner){MaterialEvent(owner);}
        public static Counters Stats {get {return current && current.cache!=null?current.cache.Stats:new Counters();}}
        void LateUpdate()
        {
            if(cache==null)return;
            if(!probed && (fast.Value || events.Value))try{Events();}catch(Exception e){LastError=e.ToString();Logger.LogWarning("No ME events; polling remains active: "+e.Message);}
            discovery.Step(Time.unscaledTime);
            cache.Tick();
        }
        void StopCache()
        {
            if(current==this)current=null;
            SceneManager.sceneLoaded-=Loaded;
            SceneManager.sceneUnloaded-=Unloaded;
            if(hooks!=null){
                try{hooks.UnpatchSelf();}catch(Exception e){Logger.LogWarning(e.Message);}
                hooks=null;
            }
            Hooks=0;
            if(discovery!=null){discovery.Dispose();discovery=null;}
            if(cache!=null){cache.Dispose();cache=null;DirectSamplers.Release();}
        }
        void OnDisable(){StopCache();}
        void OnDestroy(){StopCache();}
    }
}
