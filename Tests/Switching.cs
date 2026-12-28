#if !UNITY_2019_1_OR_NEWER
using System;
using System.Collections;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Xml;
using UnityEngine;
using LilToon.KK;

public sealed partial class Series
{
    IEnumerator Switching()
    {
        const string label="Switch";
        const string opaque="lilToon",transparent="lilToonTransparent";
        using(var me=new Me(output)){
            me.Prepare();me.Dependencies();me.Bind(library);
            var plugin=Assembly.LoadFrom(Path.Combine(Environment.GetEnvironmentVariable("LTKK_RUNTIME"),"KK_LilToon.dll"))
                .GetType("LilToon.KK.Plugin",true);
            var host=new GameObject("Switch test");
            var component=StartHost(host,plugin,false);
            var go=ball.gameObject;
            var xml=me.Manifest();
            var comma=(CultureInfo)CultureInfo.InvariantCulture.Clone();
            comma.NumberFormat.NumberDecimalSeparator=",";
            comma.NumberFormat.NumberGroupSeparator=".";
            var thread=Thread.CurrentThread;
            var culture=thread.CurrentCulture;
            int count=0;
            foreach(XmlElement e in xml.SelectNodes("/manifest/MaterialEditor/Shader")){
                string name=e.GetAttribute("Name");
                var start=new Material(library[name]);
                start.name=label;
                var fields=e.SelectNodes("Property[@DefaultValue]");
                foreach(XmlElement f in fields){
                    string slot="_"+f.GetAttribute("Name");
                    float original=library[name].GetFloat(slot);
                    start.SetFloat(slot,original==0?1:0);
                }
                // Force transfer from another Shader. In particular Unity retains
                // saved floats even when they weren't on the outgoing Shader.
                start.shader=library[name==opaque?transparent:opaque].shader;
                start.SetTexture("_MainTex",main);
                start.SetTextureScale("_MainTex",new Vector2(3,2));
                ball.sharedMaterial=start;
                try{
                    thread.CurrentCulture=comma;
                    Assert(me.Switch(go,label,name),"ME switch failed "+name);
                }finally{thread.CurrentCulture=culture;}
                var m=ball.sharedMaterial;
                foreach(XmlElement f in fields){
                    string key="_"+f.GetAttribute("Name");
                    Assert(Mathf.Abs(m.GetFloat(key)-library[name].GetFloat(key))<1e-6f,
                        name+" "+key+" preset="+m.GetFloat(key)+" expected="+library[name].GetFloat(key));
                    count++;
                }
                Expect(m.shader==library[name].shader && m.renderQueue==library[name].renderQueue &&
                    m.GetTexture("_MainTex")==main && m.GetTextureScale("_MainTex")==new Vector2(3,2),
                    "ME switch and UV "+name+" fields="+fields.Count);
                ball.sharedMaterial=null;
                Destroy(m);if(m!=start)Destroy(start);
            }
            tests.WriteLine("DATA\tME state preset count "+count);
            Expect(count>300,"ME switch presets, comma locale");
            var material=MaterialFor(opaque);
            material.name=label;
            F(material,"_SrcBlend",1);F(material,"_DstBlend",0);
            F(material,"_UseShadow",0);F(material,"_AsUnlit",1);
            Expect(me.Switch(go,label,transparent),"opaque to transparent");
            var switched=ball.sharedMaterial;
            Expect(switched.GetFloat("_DstBlend")==10 && switched.GetFloat("_ZWrite")==0 &&
                Mathf.Abs(switched.GetFloat("_Cutoff")-.001f)<1e-6f,"transparent state on switch");
            yield return null;
            var correct=Record(transparent,"preset",empty,true);
            Expect(me.Scalar(go,label,"DstBlend",0),"manual blend mode");
            for(int i=0;i<6;i++)yield return null;
            var wrong=Record(transparent,"oldDst",correct,true);
            Expect(switched.GetFloat("_DstBlend")==0 && Distance(correct,wrong)>.01f,"manual blend persists");
            Expect(me.Scalar(go,label,"DstBlend",10),"manual blend restored");
            var restored=Record(transparent,"restored",wrong,true);
            Expect(Distance(correct,restored)<1e-5f,"restored image");
            Expect(me.Switch(go,label,opaque) && ball.sharedMaterial.GetFloat("_DstBlend")==0 &&
                ball.sharedMaterial.GetFloat("_ZWrite")==1,"transparent to opaque");
            component.enabled=false;
            ball.enabled=false;ball.sharedMaterial=null;
            Destroy(switched);if(material!=switched)Destroy(material);
            Destroy(host);
            yield return null;
        }
    }
}
#endif
