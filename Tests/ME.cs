#if !UNITY_2019_1_OR_NEWER
using System;
using System.IO;
using System.Reflection;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using LilToon.KK;
using Object=UnityEngine.Object;

// The isolated runner owns Assembly-CSharp. No game scripts are redistributed.
public static class NullCheck
{
    public static bool IsNullOrWhiteSpace(string s){return s==null || s.Trim().Length==0;}
    public static bool IsNullOrEmpty(string s){return string.IsNullOrEmpty(s);}
}
// Sideloader instantiates List<MigrationInfo> even for shader-only mods.
// Assert that it stays empty: the runner has no KK item catalog.
public static class ChaListDefine
{
    public enum CategoryNo : int { }
}
public sealed class ChaListData { }

// ME calls CommonLib to obtain the configured shader prefab. Forward this
// one request to the real bundle (Editor forbids renderer.materials on assets).
public static class CommonLib
{
    internal static AssetBundle Source;
    internal static int Loads;
    public static T LoadAsset<T>(string bundle,string key,bool copy,string manifest) where T:UnityEngine.Object
    {
        if(!Source || bundle!="chara/tom/liltoon/shaders/liltoon.unity3d" || typeof(T)!=typeof(GameObject) ||
           !key.StartsWith("a_lilToon",StringComparison.Ordinal))throw new InvalidOperationException("Unexpected asset: "+key);
        var value=Source.LoadAsset<T>(key);
        if(!value)throw new InvalidOperationException("Missing prefab: "+key);
        Loads++;
        return (copy || Application.isEditor) ? UnityEngine.Object.Instantiate<T>(value) : value;
    }
}

public sealed partial class Series
{
    // Load only the installed managed image/ME API, not a BepInEx chainloader.
    // Redirect BepInEx's path within this isolated process to a scratch location.
    sealed partial class Me : IDisposable
    {
        readonly string[] paths;
        readonly Type api,manager;
        static string packagedXml;
        readonly List<object> tokens=new List<object>();
        const BindingFlags Static=BindingFlags.Static|BindingFlags.NonPublic|BindingFlags.Public;
        Assembly Resolve(object sender,ResolveEventArgs e){
            string name=new AssemblyName(e.Name).Name;
            if(Path.GetFileName(name)!=name || name=="Assembly-CSharp" || name=="UnityEngine")return null;
            foreach(var path in paths){
                string file=Path.Combine(path,name+".dll");
                if(File.Exists(file))return Assembly.LoadFrom(file);
            }
            return null;
        }
        internal Me(string output){
            string game=Environment.GetEnvironmentVariable("LTKK_GAME");
            string plugins=Path.Combine(game,"BepInEx/plugins");
            paths=new[]{Path.Combine(game,"BepInEx/core"),Path.Combine(plugins,"KK_Plugins"),plugins,
                Path.Combine(plugins,"KK_BepisPlugins"),Path.Combine(plugins,"XUnity.ResourceRedirector"),
                Path.Combine(game,"CharaStudio_Data/Managed")};
            AppDomain.CurrentDomain.AssemblyResolve+=Resolve;
            var be=Assembly.LoadFrom(Path.Combine(paths[0],"BepInEx.dll"));
            var root=be.GetType("BepInEx.Paths",true).GetProperty("GameRootPath",Static);
            root.GetSetMethod(true).Invoke(null,new object[]{output});
            root.DeclaringType.GetProperty("CachePath",Static).GetSetMethod(true).Invoke(null,new object[]{output});
            root.DeclaringType.GetProperty("ConfigPath",Static).GetSetMethod(true).Invoke(null,new object[]{output});
            root.DeclaringType.GetProperty("BepInExConfigPath",Static).GetSetMethod(true)
                .Invoke(null,new object[]{Path.Combine(output,"BepInEx.cfg")});
            // Normally Chainloader caches this before calling AddComponent.
            // In the editor a first Application.isEditor call in a ctor fails.
            var isEditor=be.GetType("BepInEx.Bootstrap.Chainloader",true).GetProperty("IsEditor",Static);
            Assert((bool)isEditor.GetValue(null,null)==Application.isEditor,"Unexpected player");
            var me=Assembly.LoadFrom(Path.Combine(paths[1],"KK_MaterialEditor.dll"));
            manager=me.GetType("KK_Plugins.TextureContainerManager",true);
            api=me.GetType("MaterialEditorAPI.MaterialAPI",true);
            Log("managed calls "+me.GetName()+" BepInEx "+be.GetName().Version);
        }
        internal void Dependencies(){
            // Editor loads Unity's own Cecil 0.9; HarmonyX references 0.10.
            foreach(var name in new[]{"Mono.Cecil","MonoMod.Utils","MonoMod.RuntimeDetour","0Harmony"}){
                var dep=Assembly.Load(File.ReadAllBytes(Path.Combine(paths[0],name+".dll")));
                Log("host dep "+dep.FullName);
            }
        }
        internal AssetBundle OpenArchive(string path){
            // Match Sideloader's stored-entry path: parse its actual Manifest,
            // resolve the SharpZipLib data offset and stream the AB in place.
            var zip=Assembly.LoadFrom(Path.Combine(paths[3],"ICSharpCode.SharpZipLib.dll"))
                .GetType("ICSharpCode.SharpZipLib.Zip.ZipFile",true);
            var loader=Assembly.LoadFrom(Path.Combine(paths[3],"Sideloader.dll"));
            var manifest=loader.GetType("Sideloader.Manifest",true);
            using(var z=(IDisposable)Activator.CreateInstance(zip,new object[]{path})){
                var info=manifest.GetMethod("LoadFromZip",Static).Invoke(null,new object[]{z});
                Assert(((IList)manifest.GetProperty("MigrationList").GetValue(info,null)).Count==0,"unexpected migrations");
                Func<string,string> field=k=>(string)manifest.GetProperty(k).GetValue(info,null);
                Assert(field("GUID")=="tom.lilToon.KK" && field("Version")=="0.2.0","Archive identity");
                var targets=(IList)manifest.GetProperty("Games").GetValue(info,null);
                Assert(targets.Count==1 && string.Equals((string)targets[0],"Koikatu",StringComparison.OrdinalIgnoreCase),"KK only");
                packagedXml=field("ManifestString");
                var xml=new System.Xml.XmlDocument();
                xml.LoadXml(packagedXml);
                var entries=xml.SelectNodes("/manifest/MaterialEditor/Shader");
                Assert(entries.Count==30,"ME registry");
                string bundle=entries[0].Attributes["AssetBundle"].Value;
                foreach(System.Xml.XmlElement e in entries)Assert(e.GetAttribute("AssetBundle")==bundle,"external bundle");
                var entry=zip.GetMethod("GetEntry").Invoke(z,new object[]{"abdata/"+bundle});
                Assert(entry!=null && Convert.ToInt32(entry.GetType().GetProperty("CompressionMethod").GetValue(entry,null))==0,"non-streamable archive");
                long offset=(long)zip.GetMethod("LocateEntry",BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public)
                    .Invoke(z,new[]{entry});
                Assert(offset>0,"no stream offset");
                var ab=AssetBundle.LoadFromFile(path,0,(ulong)offset);
                Assert(ab,"archive UnityFS load");
                Log("Sideloader manifest "+field("GUID")+" "+field("Version")+" KK streamed offset="+offset+" count="+entries.Count);
                return ab;
            }
        }
        internal void Prepare(){
            var baseType=api.Assembly.GetType("MaterialEditorAPI.MaterialEditorPluginBase",true);
            var field=baseType.GetField("XMLShaderProperties",Static);
            var dict=(IDictionary)field.GetValue(null);
            if(!dict.Contains("default"))dict.Add("default",Activator.CreateInstance(field.FieldType.GetGenericArguments()[1]));
        }
        internal RenderTexture Import(byte[] raw){
            var token=manager.GetMethod("Acquire",Static,null,new[]{typeof(byte[])},null).Invoke(null,new object[]{raw});
            tokens.Add(token);
            var t=token.GetType().GetProperty("Texture",BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public)
                .GetValue(token,null) as RenderTexture;
            Assert(t && t.IsCreated(),"ME Acquire did not yield a live RT");
            return t;
        }
        internal bool Set(GameObject go,string m,string key,Texture t){
            return (bool)api.GetMethod("SetTexture",Static).Invoke(null,new object[]{go,m,key.Substring(1),t});
        }
        internal bool ST(GameObject go,string m,string key,bool scale,Vector2 st){
            return (bool)api.GetMethod(scale?"SetTextureScale":"SetTextureOffset",Static)
                .Invoke(null,new object[]{go,m,key.Substring(1),st});
        }
        internal string Copy(GameObject go,string name){
            return (string)api.GetMethod("CopyMaterial",Static).Invoke(null,new object[]{go,name,"P2copy"});
        }
        internal System.Xml.XmlDocument Manifest(){
            var xml=new System.Xml.XmlDocument();
            if(packagedXml!=null)xml.LoadXml(packagedXml);
            else xml.Load(Path.Combine(Environment.GetEnvironmentVariable("LTKK_RUNTIME"),"manifest.xml"));
            return xml;
        }
        internal void Bind(SortedDictionary<string,Material> shaders){
            var me=api.Assembly.GetType("MaterialEditorAPI.MaterialEditorPluginBase",true);
            var parser=api.Assembly.GetType("KK_Plugins.MaterialEditor.MaterialEditorPlugin",true);
            var table=(IDictionary)me.GetField("LoadedShaders",Static).GetValue(null);
            var props=(IDictionary)me.GetField("XMLShaderProperties",Static).GetValue(null);
            var xml=Manifest();
            var node=(System.Xml.XmlElement)xml.SelectSingleNode("/manifest/MaterialEditor");
            var load=parser.GetMethod("LoadXML",Static,null,new[]{typeof(System.Xml.XmlElement),typeof(string)},null);
            CommonLib.Loads=0;
            load.Invoke(null,new object[]{node,"tom.lilToon.KK"});
            Assert(CommonLib.Loads==30 && table.Count==shaders.Count,"ME LoadXML count "+CommonLib.Loads+" / "+table.Count);
            int count=0;
            foreach(System.Xml.XmlElement entry in node.SelectNodes("Shader")){
                string name=entry.GetAttribute("Name");
                var data=table[name];
                var shader=data.GetType().GetField("Shader",BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic).GetValue(data);
                Assert((Shader)shader==shaders[name].shader,"ME did not resolve "+name);
                var fields=(IDictionary)props[name];
                Assert(fields.Count==entry.SelectNodes("Property").Count,"ME property count "+name);
                foreach(System.Xml.XmlElement field in entry.SelectNodes("Property"))Assert(fields.Contains(field.GetAttribute("Name")),"ME missing field");
                count+=fields.Count;
            }
            Assert(count==10533,"ME registry "+count);
            Log("ME LoadXML registered "+shaders.Count+" shaders, properties "+count);
        }
        internal bool Switch(GameObject go,string name,string shader){
            return (bool)api.GetMethod("SetShader",Static).Invoke(null,new object[]{go,name,shader,false});
        }
        internal bool Tint(GameObject go,string name,string key,Color tint){
            return (bool)api.GetMethod("SetColor",Static,null,new[]{typeof(GameObject),typeof(string),typeof(string),typeof(Color)},null)
                .Invoke(null,new object[]{go,name,key,tint});
        }
        internal bool Scalar(GameObject go,string name,string key,float value){
            return (bool)api.GetMethod("SetFloat",Static).Invoke(null,new object[]{go,name,key,value});
        }
        public void Dispose(){
            var release=manager.GetMethod("Release",Static);
            foreach(var token in tokens)release.Invoke(null,new[]{token});
            tokens.Clear();AppDomain.CurrentDomain.AssemblyResolve-=Resolve;
        }
    }
    static void Log(string s){Debug.Log("[P2] "+s);}
    static void Assert(bool b,string s){if(!b)throw new Exception(s);}
    static Counters Status(Type plugin){return (Counters)plugin.GetProperty("Stats").GetValue(null,null);}
    static int Count(Type plugin,string key){return (int)plugin.GetProperty(key).GetValue(null,null);}
    Behaviour StartHost(GameObject host,Type plugin,bool events,bool pollOnly=false){
        // BepInEx uses "." for ConfigPath in the editor. Keep a separate
        // ConfigFile per test and change the live entry before LateUpdate.
        string old=Environment.CurrentDirectory;
        try{
            var gate=plugin.GetMethod("TargetVersion",BindingFlags.NonPublic|BindingFlags.Static);
            Assert((bool)gate.Invoke(null,new object[]{"5.6.2f1"}) &&
                !(bool)gate.Invoke(null,new object[]{"2019.4.9f1"}) &&
                !(bool)gate.Invoke(null,new object[]{"5.6.20f1"}),"Unexpected Unity version gate");
            Environment.CurrentDirectory=output;
            var component=(Behaviour)host.AddComponent(plugin);
            var config=plugin.GetField("events",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(component);
            var setting=config.GetType().GetProperty("Value");
            var fast=plugin.GetField("fast",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(component);
            Assert(!(bool)setting.GetValue(config,null) && (bool)setting.GetValue(fast,null),"Unexpected ME integration defaults");
            if(events)setting.SetValue(config,true,null);
            if(pollOnly)setting.SetValue(fast,false,null);
            return component;
        }finally{Environment.CurrentDirectory=old;}
    }

}
#endif
