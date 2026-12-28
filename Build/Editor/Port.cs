using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using LilToon.KK;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;

public static class Port
{
    const string Root="Assets/Port/";
    const string Generated=Root+"Generated/";
    const string Bundle="chara/tom/liltoon/shaders/liltoon.unity3d";
#pragma warning disable 0649
    [Serializable] class Scalar { public string key; public float value; }
    [Serializable] class Tint { public string key; public Color value; public bool vector; }
    [Serializable] class Map { public string key,source; public Vector2 offset,scale; }
    [Serializable] class Entry { public string name; public int queue; public Scalar[] floats;
        public Tint[] colors; public Map[] textures; }
    [Serializable] class Defaults { public Entry[] entries; }
#pragma warning restore 0649

    static void Check(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
    static void Put(string path,string text){
        text=text.Replace("\r\n","\n");
        if(!File.Exists(path) || File.ReadAllText(path)!=text)File.WriteAllText(path,text);
    }
    static string Default(Slot s){
        // Missing Unity "black" slots have zero alpha, including Skin's overlay.
        return s.Default==SlotDefault.Black?"float4(0,0,0,0)":
               // Builtin gray is sRGB 127, not linear 0.5. Alpha stays linear.
               s.Default==SlotDefault.Gray?"float4(0.21223,0.21223,0.21223,0.49804)":"float4(1,1,1,1)";
    }
    static string Route(Layout layout,Dictionary<string,string> wraps,StringBuilder functions,StringBuilder table){
        var props=new StringBuilder();
        int count=layout!=null?layout.Count:0;
        var active=new Dictionary<string,string>();
        if(layout!=null){
            props.AppendLine("[HideInInspector] "+Layout.Marker+" (\"KK ABI\",Float)="+layout.Key);
            for(int j=0;j<Layout.MaxPages;j++)props.AppendLine("[HideInInspector][NoScaleOffset] "+Layout.PagePrefix+j+" (\"Private\",2DArray)=\"\" {}");
            functions.AppendLine("#include \"LTKKSampling.cginc\"");
        }
        for(int i=0;i<count;i++){
            var slot=layout[i];
            var name="LTKK"+slot.Name;
            string id=Layout.IndexPrefix+i/4;
            if(i%4==0){
                props.AppendLine("[HideInInspector] "+id+" (\"Routes\",Vector)=(0,0,0,0)");
                functions.AppendLine("float4 "+id+";");
            }
            string route=id+"."+"xyzw"[i%4];
            string wrap=wraps[slot.Name];
            Check((wrap=="linear_clamp")==slot.Clamp,slot.Name+" wrong address");
            string head="LTKKRead("+route+","+(slot.Clamp?"true":"false")+",uv,";
            string grad=head+"dx,dy,false,0,"+Default(slot)+")";
            string level=head+"0,0,true,lod,"+Default(slot)+")";
            if(slot.Scalar){grad="LTKKMask("+grad+","+route+")";level="LTKKMask("+level+","+route+")";}
            functions.AppendLine("float4 "+name+"_GRAD(float2 uv,float2 dx,float2 dy){return "+grad+";}");
            functions.AppendLine("float4 "+name+"(float2 uv){return "+name+"_GRAD(uv,ddx(uv),ddy(uv));}");
            functions.AppendLine("float4 "+name+"_LOD(float2 uv,float lod){return "+level+";}");
            if(slot.Name.StartsWith("_Shadow") && slot.Name.EndsWith("ColorTex"))
                functions.AppendLine("float4 "+name+"_LUT(float2 uv){return LTKKShadowLut("+route+",uv);}");
            active.Add(slot.Name,name);
            table.AppendLine(layout.Name+","+layout.Key+","+i+","+slot.Name+","+(slot.Scalar?"R":"RGBA")+","+wrap+","+
                slot.Default+","+slot.Gate+","+slot.DetailGate+","+slot.DetailKind);
        }
        foreach(var kv in wraps.OrderBy(pair=>pair.Key,StringComparer.Ordinal)){
            string slot=kv.Key;
            string sampler=kv.Value=="linear_repeat"?"Repeat":kv.Value=="linear_clamp"?"Clamp":"Normal";
            bool cached=active.ContainsKey(slot);
            string name="LTKK"+slot;
            string direct=slot+".Sample(sampler_LTKK"+sampler+",LTKKUV"+sampler+"(uv))";
            string level=slot+".SampleLevel(sampler_LTKK"+sampler+",LTKKUV"+sampler+"(uv), lod)";
            string gradient=slot+".SampleGrad(sampler_LTKK"+sampler+",LTKKUV"+sampler+"(uv), dx, dy)";
            functions.AppendLine("#define LTKK_T"+slot+"(uv) "+(cached?name+"(uv)":direct));
            functions.AppendLine("#define LTKK_L"+slot+"(uv,lod) "+(cached?name+"_LOD(uv,lod)":level));
            functions.AppendLine("#define LTKK_G"+slot+"(uv,dx,dy) "+(cached?name+"_GRAD(uv,dx,dy)":gradient));
            if(slot.StartsWith("_Shadow") && slot.EndsWith("ColorTex"))
                functions.AppendLine("#define LTKK_C"+slot+"(uv,lod) "+(cached?name+"_LUT(uv)":slot+".SampleLevel(sampler_LTKKClamp,LTKKUVClamp(uv),lod)"));
        }
        return props.ToString();
    }
    static void Generate(Entry[] entries){
        var wraps=File.ReadAllLines("Input/address.txt").Select(l=>l.Split(' ')).ToDictionary(v=>v[0],v=>v[1]);
        var props=new Dictionary<string,string>();
        var table=new StringBuilder("profile,key,index,name,channels,sampling,fallback,gate,detail,kind\n");
        var h=new StringBuilder();
        h.AppendLine("#ifndef LTSKKS_SAMPLING_INCLUDED\n#define LTSKKS_SAMPLING_INCLUDED");
        foreach(string label in new[]{"Repeat","Clamp","Normal"}){
            string n="_LTKK"+label;
            h.AppendLine("Texture2D "+n+"; SamplerState sampler"+n+";");
            // Keep an actual SRV paired with each sampler, including in vertex programs.
            h.AppendLine("float2 LTKKUV"+label+"(float2 uv){ uint w,h; "+n+".GetDimensions(w,h); return w>0?uv:saturate(uv); }");
        }
        h.AppendLine("#if defined(LTKK_MAIN)");
        props["Main"]=Route(Catalog.Main(false),wraps,h,table);
        h.AppendLine("#elif defined(LTKK_SKIN)");
        props["Skin"]=Route(Catalog.Main(true),wraps,h,table);
        h.AppendLine("#elif defined(LTKK_DIRECT)");
        props["Direct"]=Route(null,wraps,h,table);
        h.AppendLine("#else\n#error Missing KK layout\n#endif");
        h.AppendLine(@"#define LTSKKS_SAMPLE_TEX(tex,uv) LTKK_T##tex(uv)
#define LTSKKS_SAMPLE_TEX_LOD(tex,uv,lod) LTKK_L##tex(uv,lod)
#define LTSKKS_SAMPLE_TEX_GRAD(tex,uv,dx,dy) LTKK_G##tex(uv,dx,dy)
#define LTSKKS_SAMPLE_TEX_LOD4(tex,coord) LTSKKS_SAMPLE_TEX_LOD(tex,(coord).xy,(coord).w)
#define LTSKKS_SAMPLE_LUT_LOD(tex,uv,lod) LTKK_C##tex(uv,lod)
#define LTSKKS_SAMPLE_MAIN_TEX(uv) LTSKKS_SAMPLE_TEX(_MainTex,uv)
#define LTSKKS_SAMPLE_KKS_SKIN(tex,uv) LTSKKS_SAMPLE_TEX(tex,uv)
#endif");
        Put(Root+"Includes/LTSKKSSampling.cginc",h.ToString());
        Put("Input/slots.csv",table.ToString());
        foreach(var e in entries){
            var code=File.ReadAllText("Input/"+e.name+".shader.in");
            if(e.name=="lilToonKKSSkin" || e.name=="lilToonKKSLiquidOverlay")
                code=code.Replace("// LTKK_PROPERTIES_", "[HideInInspector] "+Layout.LiquidMarker+
                    " (\"KK defaults\",Float)=1\n        // LTKK_PROPERTIES_");
            foreach(var kv in props)code=code.Replace("// LTKK_PROPERTIES_"+kv.Key,kv.Value);
            Check(!code.Contains("LTKK_PROPERTIES_"),e.name);
            Put(Root+e.name+".shader",code);
        }
    }
    static void TextureSettings(string name){
        var ti=(TextureImporter)AssetImporter.GetAtPath(Root+"Texture/"+name+".png");
        Check(ti!=null,name);
        ti.textureType=TextureImporterType.Default;
        ti.sRGBTexture=true;ti.mipmapEnabled=true;ti.isReadable=false;
        ti.wrapMode=TextureWrapMode.Repeat;
        ti.filterMode=FilterMode.Bilinear;ti.anisoLevel=1;
        ti.alphaIsTransparency=false;
        ti.textureCompression=TextureImporterCompression.Compressed;
        ti.SaveAndReimport();
    }
    static void Make(Entry e,List<string> paths){
        string path=Root+e.name+".shader";
        var sh=AssetDatabase.LoadAssetAtPath<Shader>(path);
        Check(sh && sh.name==e.name && sh.isSupported,"Bad shader: "+e.name);
        var m=new Material(sh);
        string matfile=Generated+"m_"+e.name+".mat";
        var old=AssetDatabase.LoadAssetAtPath<Material>(matfile);
        if(!old)AssetDatabase.CreateAsset(m,matfile);
        else{EditorUtility.CopySerialized(m,old);Object.DestroyImmediate(m);m=old;}
        m.name="m_"+e.name;
        m.renderQueue=e.queue;
        foreach(var f in e.floats){Check(m.HasProperty(f.key),e.name+f.key);m.SetFloat(f.key,f.value);}
        foreach(var f in e.colors){
            Check(m.HasProperty(f.key),e.name+f.key);
            if(f.vector)m.SetVector(f.key,(Vector4)f.value);else m.SetColor(f.key,f.value);
        }
        foreach(var f in e.textures){
            Check(m.HasProperty(f.key),e.name+f.key);
            if(!string.IsNullOrEmpty(f.source)){
                var t=AssetDatabase.LoadAssetAtPath<Texture2D>(Root+"Texture/"+f.source+".png");
                Check(t,e.name+f.source);m.SetTexture(f.key,t);
            }
            m.SetTextureScale(f.key,f.scale);m.SetTextureOffset(f.key,f.offset);
        }
        if(m.HasProperty(Layout.Marker)){
            var profile=Catalog.Main(e.name.EndsWith("Skin"));
            Check(m.GetFloat(Layout.Marker)==profile.Key,"ABI mismatch");
            for(int i=0;i<profile.Count;i++)Check(m.HasProperty(profile[i].Name),e.name+profile[i].Name);
        }
        EditorUtility.SetDirty(m);
        var go=new GameObject("a_"+e.name);
        string prefab=Generated+go.name+".prefab";
        try{
            go.AddComponent<MeshRenderer>().sharedMaterial=m;
            var src=AssetDatabase.LoadAssetAtPath<GameObject>(prefab);
            var saved=src?PrefabUtility.ReplacePrefab(go,src,ReplacePrefabOptions.ReplaceNameBased):PrefabUtility.CreatePrefab(prefab,go);
            Check(saved,"No prefab");
        }finally{Object.DestroyImmediate(go);}
        paths.Add(prefab);paths.Add(matfile);paths.Add(path);
    }
    public static void Build(){
        Check(Application.unityVersion=="5.6.2f1" && File.Exists(".ltkk-build"),"Wrong project");
        KKBuildSettings.Configure();
        var entries=JsonUtility.FromJson<Defaults>(File.ReadAllText("Input/defaults.json")).entries;
        Check(entries.Length==30,"Missing package inputs");
        Generate(entries);
        Directory.CreateDirectory(Generated);
        AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);
        TextureSettings("LiquidPatternRG");TextureSettings("LiquidNormalPacked");
        var paths=new List<string>();
        string filter=Environment.GetEnvironmentVariable("LTKK_FILTER");
        foreach(var e in entries)
            if(string.IsNullOrEmpty(filter) || filter.Split(',').Contains(e.name))Make(e,paths);
        Check(paths.Count>0,"Empty selection");
        AssetDatabase.SaveAssets();
        var id=new AssetBundleBuild{assetBundleName=Bundle,assetNames=paths.ToArray()};
        Directory.CreateDirectory("Output");
        Debug.Log("[P2] Building "+paths.Count/3+" actual shaders");
        var result=BuildPipeline.BuildAssetBundles("Output",new[]{id},
            BuildAssetBundleOptions.ChunkBasedCompression|BuildAssetBundleOptions.DeterministicAssetBundle|
            BuildAssetBundleOptions.ForceRebuildAssetBundle,BuildTarget.StandaloneWindows64);
        Check(result,"No content bundle");
        Debug.Log("[P2] Build PASS shaders="+paths.Count/3);
    }
}
