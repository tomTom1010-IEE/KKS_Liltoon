#if !UNITY_2019_1_OR_NEWER
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Xml;
using UnityEngine;
using LilToon.KK;

public sealed partial class Series
{
    class TestSurface
    {
        public string name;
        public MeshRenderer renderer;
        public Material source,material;
        public Layout layout;
        public List<string> slots=new List<string>();
        public List<Texture> textures=new List<Texture>();
    }

    // Don't clamp the entire visible hemisphere to the last column of the
    // dissolve map. Its value depends on the host's sRGB write state on import.
    static Vector2 Scale(string slot,int i){return slot=="_DissolveMask"?new Vector2(1.4f,.9f):new Vector2(1+i%7,1+i%5);}
    static Vector2 Offset(string slot,int i){return slot=="_DissolveMask"?new Vector2(-.2f,.05f):new Vector2(i*.008f,-.27f);}
    Texture2D matrixRead;
    static void Activate(Material m,Layout layout)
    {
        if(layout==null)return;
        // Enable every map below, but don't let process startup time choose
        // the emission ramp or glitter phase during cross-build comparisons.
        F(m,"_EmissionGradSpeed",0);F(m,"_Emission2ndGradSpeed",0);
        if(m.HasProperty("_GlitterParams2")){
            var g=m.GetVector("_GlitterParams2");g.x=0;
            V(m,"_GlitterParams2",g);
        }
        for(int i=0;i<layout.Count;i++){
            var s=layout[i];
            if(!string.IsNullOrEmpty(s.Gate))F(m,s.Gate,1);
            if(!string.IsNullOrEmpty(s.DetailGate)){
                if(s.DetailKind==GateKind.ModeX)V(m,s.DetailGate,new Vector4(1,0,.13f,.03f));
                else F(m,s.DetailGate,1);
            }
        }
    }
    Color[] PageValues(Texture source,int layer,int level)
    {
        var rt=(RenderTexture)source;
        int d=rt.width>>level;
        var saved=RenderTexture.active;
        var staging=RenderTexture.GetTemporary(d,d,0,rt.format,rt.sRGB?RenderTextureReadWrite.sRGB:RenderTextureReadWrite.Linear);
        try{
            if(!staging.IsCreated() && !staging.Create())throw new Exception("readback RT");
            Graphics.CopyTexture(rt,layer,level,staging,0,0);
            RenderTexture.active=staging;
            matrixRead.ReadPixels(new Rect(0,0,d,d),0,0,false);
            return matrixRead.GetPixels(0,0,d,d);
        }finally{
            RenderTexture.active=saved;
            RenderTexture.ReleaseTemporary(staging);
        }
    }
    float VerifyPage(Material m,Layout l,int i,Texture t,int level,Color[] expected)
    {
        int code=(int)Route(m,l,l[i].Name)-1;
        if(code<0)throw new Exception(m.shader.name+" missing "+l[i].Name);
        int index=code>>8;
        int bank=(index<4?index*2:7-(index-4)*2)^(l[i].Clamp?1:0);
        var actual=PageValues(m.GetTexture(Layout.PagePrefix+bank),(code&255)/4,level);
        float max=0;
        for(int j=0;j<actual.Length;j++){
            if(l[i].Scalar)max=Mathf.Max(max,Mathf.Abs(expected[j].r-actual[j][code&3]));
            else for(int ch=0;ch<4;ch++)max=Mathf.Max(max,Mathf.Abs(expected[j][ch]-actual[j][ch]));
        }
        return max;
    }
    IEnumerator Matrix()
    {
        matrixRead=new Texture2D(64,64,TextureFormat.RGBA32,false,true);
        using(var me=new Me(output))
        using(var csv=new StreamWriter(PathFor("matrix.csv"))){
            me.Prepare();me.Dependencies();me.Bind(library);
            var xml=me.Manifest();
            var plugin=Assembly.LoadFrom(Path.Combine(Environment.GetEnvironmentVariable("LTKK_RUNTIME"),"KK_LilToon.dll"))
                .GetType("LilToon.KK.Plugin",true);
            var host=new GameObject("KK runtime");
            var component=StartHost(host,plugin,false);
            var runtime=(PageCache)plugin.GetField("cache",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(component);
            if(runtime==null)throw new Exception("No plugin");
            var inputs=new List<RenderTexture>();
            var cube=new Cubemap(4,TextureFormat.RGBA32,false);
            for(int f=0;f<6;f++){
                Color[] pixels=new Color[16];
                for(int j=0;j<16;j++)pixels[j]=new Color(.17f,.064f,.22f,1);
                cube.SetPixels(pixels,(CubemapFace)f);
            }
            cube.Apply();
            var items=new List<TestSurface>();
            var known=new Dictionary<Texture,Color[][]>();
            int total=0,arrays=0;
            foreach(XmlElement e in xml.SelectNodes("/manifest/MaterialEditor/Shader")){
                var s=new TestSurface();
                items.Add(s);s.name=e.GetAttribute("Name");
                s.renderer=Surface("Full "+s.name,sphere);
                s.renderer.transform.position=new Vector3(items.Count*5,0,0);
                // Standard is stripped from the empty Windows QA player.
                s.source=new Material(library["lilToonLite"]);s.source.name="Probe";
                s.renderer.sharedMaterial=s.source;
                var go=s.renderer.gameObject;
                Assert(me.Switch(go,"Probe",s.name),"ME switch "+s.name);
                var m=s.renderer.sharedMaterial;
                Expect(m.shader==library[s.name].shader && m.renderQueue==library[s.name].renderQueue,
                    s.name+" ME queue "+m.renderQueue);
                if(m.HasProperty(Layout.Marker))s.layout=s.name==Skin?skin:standard;
                int j=0;
                foreach(XmlElement p in e.SelectNodes("Property[@Type='Texture']")){
                    string k="_"+p.GetAttribute("Name");
                    if(j==inputs.Count){
                        bool write=GL.sRGBWrite;
                        var tex=me.Import(ImageFixture(1+j));
                        inputs.Add(tex);
                        Assert(tex.width==64 && tex.height==64 && tex.useMipMap,"ME fixture "+j);
                        known.Add(tex,new[]{PageValues(tex,0,0),PageValues(tex,0,3)});
                        if(j==0 || j==8 || j==50){
                            var c=known[tex][0][63];
                            var mip=known[tex][1][7];
                            tests.WriteLine("DATA\tME "+j+" write="+write+" sRGB="+tex.sRGB+" edge="+c.r+" "+c.g+" "+c.b+" "+c.a+" mip3="+mip.r);
                        }
                    }
                    bool cubemap=k=="_ReflectionCubeTex";
                    Texture t=cubemap?(Texture)cube:inputs[j];
                    // Fill every slot, but keep visibility/control textures valid.
                    if(k=="_liquidmask")t=region;
                    if(k=="_AlphaMask" && s.name==Skin)t=checker;
                    if(k=="_FurMask" || k=="_FurLengthMask")t=Texture2D.whiteTexture;
                    if(k=="_FurVectorTex")t=normal;
                    Assert(me.Set(go,"Probe",k,t),"ME failed to set "+k);
                    if(!cubemap){
                        Assert(me.ST(go,"Probe",k,true,Scale(k,j)) && me.ST(go,"Probe",k,false,Offset(k,j)),"ME ST "+k);
                    }
                    s.slots.Add(k);s.textures.Add(t);
                    j++;total++;
                }
                s.material=s.renderer.sharedMaterial;
                Activate(s.material,s.layout);
                if(s.name==Skin){F(s.material,"_alpha_a",0);F(s.material,"_alpha_b",0);}
                if(s.name==Liquid || s.name==Skin){
                    F(s.material,"_liquidftop",2);C(s.material,"_LiquidColor",new Color(.86f,.5f,.14f,.95f));
                }
                if(s.name.Contains("Fur")){
                    F(s.material,"_FurVectorScale",0);V(s.material,"_FurVector",new Vector4(.1f,.1f,1,.15f));
                    F(s.material,"_FurLayerNum",4);F(s.material,"_Cutoff",.006f);
                }
                yield return null;
            }
            float until=Time.realtimeSinceStartup+20;
            int ready=0;
            do{
                yield return null;ready=0;
                foreach(var item in items)if(item.layout==null || runtime.Ready(item.material))ready++;
            }while(ready!=items.Count && Time.realtimeSinceStartup<until);
            Expect(ready==items.Count,"all profiles ready "+ready);
            csv.WriteLine("shader,slots,activeCached,level0MaxError,level3MaxError");
            foreach(var item in items){
                var m=item.material;
                int bad=0;
                for(int i=0;i<item.slots.Count;i++){
                    var key=item.slots[i];
                    if(m.GetTexture(key)!=item.textures[i] ||
                       !(item.textures[i] is Cubemap) && (m.GetTextureScale(key)!=Scale(key,i) || m.GetTextureOffset(key)!=Offset(key,i))){
                        if(bad++==0)Log("slot drift "+item.name+" "+key);
                    }
                }
                Expect(bad==0,item.name+" public texture and ST "+item.slots.Count);
                var layout=item.layout;
                float d0=0,d3=0;
                int routes=0;
                if(layout!=null){
                    for(int j=0;j<layout.Count;j++){
                        string key=layout[j].Name;
                        if(!item.slots.Contains(key))continue;
                        var t=m.GetTexture(key);
                        Assert(t && known.ContainsKey(t),item.name+" input "+key);
                        d0=Mathf.Max(d0,VerifyPage(m,layout,j,t,0,known[t][0]));
                        d3=Mathf.Max(d3,VerifyPage(m,layout,j,t,3,known[t][1]));
                        arrays++;routes++;
                    }
                    Expect(d0<.012f && d3<.012f,item.name+" GPU pages LOD0/3 "+d0+" "+d3);
                }
                csv.WriteLine(item.name+","+item.slots.Count+","+routes+","+d0+","+d3);
                item.renderer.transform.position=Vector3.zero;
                var full=Record(item.name,"full",empty,true);
                if(item.name=="lilToonTransparent"){
                    V(m,"_DissolveParams",Vector4.zero);
                    Record(item.name,"noDissolve",full,true);
                }
                item.renderer.transform.position=new Vector3(5,0,0);
                yield return null;
            }
            var stats=Status(plugin);
            Expect(stats.Failed==0 && stats.Blocked==0 && stats.Unsupported==0 && stats.Reduced==0,"all banks");
            Log("Matrix "+items.Count+" shaders "+total+" properties "+arrays+" routes; uploads="+stats.Uploaded+" shared="+stats.Shared+" peak="+stats.Peak);
            component.enabled=false;
            foreach(var item in items){
                item.renderer.sharedMaterial=null;
                Destroy(item.renderer.gameObject);
                if(item.material!=item.source)Destroy(item.material);
                Destroy(item.source);
            }
            Destroy(cube);Destroy(host);Destroy(matrixRead);
            yield return null;
        }
    }
}
#endif
