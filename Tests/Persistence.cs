#if !UNITY_2019_1_OR_NEWER
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Xml;
using UnityEngine;
using LilToon.KK;

// The host never constructs controllers or loads the game. Mono resolves
// the types in KKAPI base fields and virtual signatures before nested lists.
public sealed class ChaControl : MonoBehaviour {}
public sealed class ChaFileCoordinate {}
public static class ChaFileDefine { public enum CoordinateType { First } }
namespace Studio { public class ObjectCtrlInfo {} }

public sealed partial class Series
{
    sealed class MeData : IDisposable
    {
        const string texKey="TextureDictionary";
        const BindingFlags instance=BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.Instance;
        readonly bool card;
        readonly Type codec,textureType;
        readonly string owner;
        public readonly Dictionary<string,IList> saved=new Dictionary<string,IList>();
        readonly object handler, pluginData;
        readonly IDictionary data;
        public IDictionary images;
        public MeData(bool card){
            this.card=card;
            var assembly=Assembly.Load("KK_MaterialEditor");
            owner="KK_Plugins.MaterialEditor."+(card?"MaterialEditorCharaController":"SceneController");
            codec=Assembly.Load("Assembly-CSharp-firstpass").GetType("MessagePack.MessagePackSerializer",true);
            textureType=assembly.GetType("KK_Plugins.TextureContainer",true);
            var handlerType=assembly.GetType("KK_Plugins.MaterialEditor.TextureSaveHandler",true);
            var signature=new[]{typeof(string),typeof(string),typeof(string),typeof(string),typeof(string),typeof(string)};
            handler=handlerType.GetConstructor(instance,null,signature,null)
                .Invoke(new object[]{"TestME","local","root","test","test","tmp"});
            pluginData=Activator.CreateInstance(Assembly.Load("ExtensibleSaveFormat").GetType("ExtensibleSaveFormat.PluginData",true));
            data=(IDictionary)pluginData.GetType().GetField("data").GetValue(pluginData);
            images=(IDictionary)Activator.CreateInstance(typeof(Dictionary<,>).MakeGenericType(typeof(int),textureType));
            foreach(var n in new[]{"MaterialShader","MaterialFloatProperty","MaterialColorProperty","MaterialTextureProperty"}){
                Type item=assembly.GetType(owner+"+"+n,true);
                saved[n]=(IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(item));
            }
        }
        public void PutTex(int id,byte[] bytes){
            images[id]=textureType.GetConstructor(new[]{typeof(byte[])}).Invoke(new object[]{bytes});
        }
        public byte[] Png(int i){return (byte[])textureType.GetProperty("Data",instance).GetValue(images[i],null);}
        public Texture Tex(int i){return (Texture)textureType.GetProperty("Texture",instance).GetValue(images[i],null);}
        public void Insert(string name,int id,params object[] args){
            var fields=new List<object>();
            if(card){
                fields.Add(Enum.Parse(textureType.Assembly.GetType(owner+"+ObjectType",true),"Clothing"));
                fields.Add(0);
            }
            fields.Add(id);
            fields.Add("Dummy"+id);
            fields.AddRange(args);
            Type record=saved[name].GetType().GetGenericArguments()[0];
            foreach(var c in record.GetConstructors(instance)){
                if(c.GetParameters().Length==fields.Count){
                    saved[name].Add(c.Invoke(fields.ToArray()));return;
                }
            }
            throw new Exception("No constructor "+record+" "+fields.Count);
        }
        object Pack(Type type,bool read,object value){
            foreach(var m in codec.GetMethods(BindingFlags.Static|BindingFlags.Public)){
                if(m.Name!=(read?"Deserialize":"Serialize") || !m.IsGenericMethodDefinition)continue;
                var p=m.GetParameters();
                if(p.Length!=1 || (read && p[0].ParameterType!=typeof(byte[])))continue;
                return m.MakeGenericMethod(type).Invoke(null,new[]{value});
            }
            throw new Exception("Serializer unavailable");
        }
        public void Save(string path){
            Directory.CreateDirectory(path);
            handler.GetType().GetMethod("SaveBundled",instance).Invoke(handler,new object[]{pluginData,texKey,images,card});
            File.WriteAllBytes(Path.Combine(path,texKey+".mp"),(byte[])data[texKey]);
            foreach(var pair in saved){
                byte[] bytes=(byte[])Pack(pair.Value.GetType(),false,pair.Value);
                Assert(!System.Text.Encoding.ASCII.GetString(bytes).Contains("_LTKK"),"private state");
                File.WriteAllBytes(Path.Combine(path,pair.Key+"List.mp"),bytes);
            }
        }
        public void Load(string path){
            byte[] bytes=File.ReadAllBytes(Path.Combine(path,texKey+".mp"));
            data[texKey]=bytes;
            images=(IDictionary)handler.GetType().GetMethod("LoadBundled",instance).Invoke(handler,new object[]{pluginData,texKey,bytes,card});
            foreach(var name in new List<string>(saved.Keys)){
                var buf=File.ReadAllBytes(Path.Combine(path,name+"List.mp"));
                saved[name]=(IList)Pack(saved[name].GetType(),true,buf);
                Assert(MatchBytes(buf,(byte[])Pack(saved[name].GetType(),false,saved[name])),"roundtrip "+name);
            }
        }
        public void Dispose(){
            foreach(DictionaryEntry x in images)textureType.GetMethod("Dispose",instance).Invoke(x.Value,null);
        }
    }
    static object GetEntry(object obj,string key){return obj.GetType().GetField(key).GetValue(obj);}
    static string Entry(object obj,string key){return (string)GetEntry(obj,key);}
    static bool MatchBytes(byte[] a,byte[] b){
        if(a==null || b==null || a.Length!=b.Length)return false;
        for(int i=0;i<a.Length;i++)if(a[i]!=b[i])return false;
        return true;
    }
    void GenerateData(MeData group, XmlDocument xml){
        int index=0;
        foreach(XmlElement e in xml.SelectNodes("/manifest/MaterialEditor/Shader")){
            string shader=e.GetAttribute("Name");
            int id=++index;
            group.Insert("MaterialShader",id,shader,"lilToonLite",library[shader].renderQueue,2000);
            int pos=0;
            foreach(XmlElement prop in e.SelectNodes("Property[@Type='Texture']")){
                string slot=prop.GetAttribute("Name");
                if(slot=="ReflectionCubeTex")continue;
                int j=pos++;
                if(!group.images.Contains(j))group.PutTex(j,ImageFixture(j+1));
                var scale=slot=="MainTex"?new Vector2(25,30):Scale("_"+slot,j);
                group.Insert("MaterialTextureProperty",id,slot,j,Offset("_"+slot,j),Vector2.zero,scale,Vector2.one,null);
            }
            foreach(string key in new[]{"UseMain2ndTex","UseEmission2nd","UseMatCap2nd","AsUnlit","UseShadow","UseBumpMap","UseRim"}){
                if(e.SelectSingleNode("Property[@Type='Float' and @Name='"+key+"']")!=null)
                    group.Insert("MaterialFloatProperty",id,key,"1","0");
            }
            foreach(string key in new[]{"Color","Col0","Emission2ndColor","Color2nd","RimColor","LiquidColor"}){
                if(e.SelectSingleNode("Property[@Type='Color' and @Name='"+key+"']")!=null)
                    group.Insert("MaterialColorProperty",id,key,new Color(.27f+id*.015f,.51f,.18f,.80f),Color.white);
            }
        }
    }
    IEnumerator Persistence()
    {
        bool reading=mode=="persistRead";
        string dir=Path.Combine(Path.GetDirectoryName(output),"persistWrite");
        using(var me=new Me(output)){
            me.Prepare();me.Dependencies();me.Bind(library);
            var plugin=Assembly.LoadFrom(Path.Combine(Environment.GetEnvironmentVariable("LTKK_RUNTIME"),"KK_LilToon.dll"))
                .GetType("LilToon.KK.Plugin",true);
            var host=new GameObject("Persistence cache");
            DontDestroyOnLoad(host);
            var component=StartHost(host,plugin,false);
            var runtime=(PageCache)plugin.GetField("cache",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(component);
            yield return null;
            foreach(bool card in new[]{true,false}){
                var kind=card?"Character":"Scene";
                var prefix=Path.Combine(dir,kind);
                using(var data=new MeData(card)){
                    if(!reading){GenerateData(data,me.Manifest());data.Save(prefix);}
                    else data.Load(prefix);
                    var xml=me.Manifest();
                    int required=xml.SelectNodes("/manifest/MaterialEditor/Shader/Property[@Type='Texture' and @Name!='ReflectionCubeTex']").Count;
                    int checkedTex=0;
                    Expect(data.saved["MaterialTextureProperty"].Count==required,kind+" exact texture row count "+required);
                    Expect(data.saved["MaterialShader"].Count==30 && data.saved["MaterialColorProperty"].Count==109 &&
                        data.saved["MaterialFloatProperty"].Count==186,kind+" shader, color and float rows");
                    foreach(var e in data.saved)tests.WriteLine("DATA\t"+kind+" "+e.Key+" rows="+e.Value.Count);
                    for(int j=0;j<data.images.Count;j++){
                        Expect(MatchBytes(data.Png(j),ImageFixture(j+1)) && data.Tex(j),kind+" PNG "+j);
                    }
                    var collection=new Dictionary<string,MeshRenderer>();
                    var items=new List<TestSurface>();
                    foreach(var e in data.saved["MaterialShader"]){
                        string shader=Entry(e,"ShaderName"),name=Entry(e,"MaterialName");
                        int id=(int)GetEntry(e,card?"Slot":"ID");
                        if(card)Assert(GetEntry(e,"ObjectType").ToString()=="Clothing" && (int)GetEntry(e,"CoordinateIndex")==0,"coordinate");
                        Assert(id>0 && id<=30 && name=="Dummy"+id && Entry(e,"ShaderNameOriginal")=="lilToonLite","index");
                        var r=Surface(kind+name,sphere);
                        r.transform.position=Vector3.right*7;
                        var source=new Material(library[shader=="lilToonLite"?"lilToon":"lilToonLite"]);
                        source.name=name;
                        r.sharedMaterial=source;
                        collection.Add(name,r);
                        Assert(me.Switch(r.gameObject,name,shader),"apply shader "+shader);
                        var m=r.sharedMaterial;
                        items.Add(new TestSurface{name=shader,source=source,renderer=r,
                            material=m,layout=m.HasProperty(Layout.Marker)?(shader==Skin?skin:standard):null});
                        Expect(m.shader==library[shader].shader && m.renderQueue==(int)GetEntry(e,"RenderQueue"),kind+" shader and queue "+shader);
                    }
                    foreach(var e in data.saved["MaterialFloatProperty"]){
                        string name=Entry(e,"MaterialName"),k=Entry(e,"Property");
                        var r=collection[name];
                        float value=float.Parse(Entry(e,"Value"));
                        Assert(me.Scalar(r.gameObject,name,k,value) && r.sharedMaterial.GetFloat("_"+k)==value,"float "+k);
                    }
                    foreach(var e in data.saved["MaterialColorProperty"]){
                        string name=Entry(e,"MaterialName"),k=Entry(e,"Property");
                        var r=collection[name];
                        var value=(Color)GetEntry(e,"Value");
                        Assert(me.Tint(r.gameObject,name,k,value) && r.sharedMaterial.GetColor("_"+k)==value,"color "+k);
                    }
                    foreach(var e in data.saved["MaterialTextureProperty"]){
                        string name=Entry(e,"MaterialName"),k="_"+Entry(e,"Property");
                        int j=(int)GetEntry(e,"TexID");
                        var go=collection[name].gameObject;
                        Assert(me.Set(go,name,k,data.Tex(j)) &&
                            me.ST(go,name,k,true,(Vector2)GetEntry(e,"Scale")) &&
                            me.ST(go,name,k,false,(Vector2)GetEntry(e,"Offset")),"set "+k);
                    }
                    // Repeat the same visibility controls on both sides; only
                    // public ME shader, color, float, texture and ST data travel.
                    foreach(var item in items){
                        var m=item.material=item.renderer.sharedMaterial;
                        if(item.name==Skin){F(m,"_alpha_a",0);F(m,"_alpha_b",0);}
                        if(item.name==Skin||item.name==Liquid)F(m,"_liquidftop",2);
                        if(item.name.Contains("Fur")){
                            F(m,"_FurVectorScale",0);V(m,"_FurVector",new Vector4(.1f,.1f,1,.15f));
                            F(m,"_FurLayerNum",4);F(m,"_Cutoff",.006f);
                        }
                    }
                    float until=Time.realtimeSinceStartup+22;
                    int ready=0;
                    do{
                        yield return null;ready=0;
                        foreach(var item in items)if(item.layout==null || runtime.Ready(item.material))ready++;
                    }while(ready!=items.Count && Time.realtimeSinceStartup<until);
                    Expect(ready==items.Count,kind+" resident count "+ready);
                    foreach(var e in data.saved["MaterialTextureProperty"]){
                        string name=Entry(e,"MaterialName"),k="_"+Entry(e,"Property");
                        int j=(int)GetEntry(e,"TexID");
                        var m=collection[name].sharedMaterial;
                        Assert(m.GetTexture(k)==data.Tex(j) && m.GetTextureScale(k)==(Vector2)GetEntry(e,"Scale") &&
                            m.GetTextureOffset(k)==(Vector2)GetEntry(e,"Offset"),"lost "+k);
                        checkedTex++;
                    }
                    Expect(required==checkedTex,kind+" all texture/ST "+checkedTex);
                    foreach(var item in items){
                        item.renderer.transform.position=Vector3.zero;
                        var m=item.material;
                        if(m.HasProperty("_Emission2ndMap") && item.layout!=null && m.HasProperty("_UseEmission2nd") && m.GetFloat("_UseEmission2nd")>0)
                            Expect(Route(m,item.layout,"_Emission2ndMap")>0,kind+" emission cache "+item.name);
                        Record(item.name,kind,empty,item.name!=Liquid);
                        if(reading){
                            string f=item.name+"_"+kind+".png";
                            Expect(MatchBytes(File.ReadAllBytes(Path.Combine(dir,f)),File.ReadAllBytes(PathFor(f))),"restart frame "+f);
                        }
                        item.renderer.transform.position=Vector3.right*7;
                    }
                    var stats=Status(plugin);
                    Expect(stats.Failed==0 && stats.Blocked==0 && stats.Unsupported==0 && stats.Reduced==0,kind+" healthy");
                    tests.WriteLine("DATA\t"+kind+" stats uploaded="+stats.Uploaded+" shared="+stats.Shared+" pages="+stats.Pages);
                    foreach(var item in items){
                        item.renderer.sharedMaterial=null;
                        Destroy(item.renderer.gameObject);
                        if(item.material!=item.source)Destroy(item.material);
                        Destroy(item.source);
                    }
                    yield return null;yield return null;
                }
            }
            component.enabled=false;
            Destroy(host);
            yield return null;
        }
    }
}
#endif
