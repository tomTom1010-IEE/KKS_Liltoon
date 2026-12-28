using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;

public sealed partial class Series
{
    Texture2D clear;
    void NeutralSkin(Material m)
    {
        for(int j=1;j<=3;j++)T(m,"_overtex"+j,clear);
    }
    void Shadow(Material m)
    {
        F(m,"_UseShadow",1);F(m,"_ShadowStrength",1);
        F(m,"_ShadowBorder",.62f);F(m,"_ShadowBlur",.18f);
        C(m,"_ShadowColor",new Color(.48f,.30f,.53f,1));
    }
    void Normal(Material m,float scale)
    {
        string slot=m.shader.name==Skin?"_NormalMap":"_BumpMap";
        F(m,"_UseBumpMap",1);T(m,slot,normal);F(m,slot=="_NormalMap"?"_NormalMapScale":"_BumpScale",.67f);
        m.SetTextureScale(slot,new Vector2(scale,scale*1.2f));
    }
    void Reflect(Material m)
    {
        F(m,"_UseReflection",1);F(m,"_ApplySpecular",1);
        F(m,"_Smoothness",.56f);F(m,"_Reflectance",.15f);
    }
    Color[] Snap(Material m,string id,Color[] before,bool visible)
    {
        Publish(m);
        return Record(m.shader.name,id,before,visible);
    }
    float Distance(Color[] a,Color[] b){return Delta(a,b,0,N);}
    IEnumerator Normals()
    {
        var rg=Pattern("RGB",(u,v)=>new Color(.5f+.3f*Mathf.Cos(32*u*Mathf.PI),.5f+.24f*Mathf.Sin(32*v*Mathf.PI),1,1));
        var ag=Pattern("blank",(u,v)=>new Color(1,128/255f,1,128/255f));
        foreach(string name in new[]{"lilToon",Skin,"lilToonFur","lilToonTessellation"}){
            bool k=name==Skin;
            var m=MaterialFor(name);
            string slot=k?"_NormalMap":"_BumpMap";
            F(m,"_UseEmission",0);F(m,"_UseBump2ndMap",0);
            F(m,"_UseBumpMap",0);Reflect(m);Shadow(m);
            var disabled=Snap(m,"disabled",empty,true);
            F(m,"_UseBumpMap",1);F(m,k?"_NormalMapScale":"_BumpScale",.67f);
            var missing=Snap(m,"missing",empty,true);
            T(m,slot,ag);var neutral=Snap(m,"neutral",empty,true);
            T(m,slot,normal);var first=Snap(m,"ag",disabled,true);
            T(m,slot,rg);var second=Snap(m,"rg",disabled,true);
            tests.WriteLine("DATA\t"+name+" off/null="+Distance(disabled,missing)+" null/neutral="+Distance(missing,neutral)+" ag/rg="+Distance(first,second));
            Expect(Distance(first,second)<.001f,name+" RG/AG match");
            Expect(Distance(disabled,missing)<.004f,name+" neutral missing normal");
            Drop(m);yield return null;
        }
        var fur=MaterialFor("lilToonFur");
        V(fur,"_FurVector",new Vector4(.26f,0,1,.15f));
        F(fur,"_FurLayerNum",4);F(fur,"_FurRootOffset",.3f);
        var naked=Snap(fur,"plain",empty,true);
        T(fur,"_FurNoiseMask",noise);
        Snap(fur,"noise",naked,true);
        T(fur,"_FurVectorTex",ag);
        Snap(fur,"noiseNeutral",empty,true);
        Drop(fur);
        var overlay=MaterialFor(Liquid);
        T(overlay,"_liquidmask",region);T(overlay,"_Texture2",mask);F(overlay,"_liquidftop",1.8f);
        C(overlay,"_LiquidColor",new Color(.32f,.94f,.73f,.94f));
        var lit=Snap(overlay,"original",empty,true);
        F(overlay,"_LiquidNormalScale",0);
        Snap(overlay,"noNormal",empty,true);
        F(overlay,"_UseReflection",0);F(overlay,"_UseShadow",0);
        Snap(overlay,"raw",lit,true);
        Drop(overlay);
    }
    IEnumerator Effects()
    {
        clear=Pattern("transparent",(u,v)=>Color.clear);
        foreach(string name in new[]{"lilToon",Skin,"lilToonGem","lilToonLite",Front}){
            var m=MaterialFor(name);
            var blank=Snap(m,"base",empty,true);
            if(name==Skin){
                F(m,"_UseEmission",0);
                var disabled=Snap(m,"emissionOff",empty,true);
                F(m,"_UseEmission",1);T(m,"_EmissionMask",clear);
                var noEmission=Snap(m,"emissionTransparent",empty,true);
                tests.WriteLine("DATA\tskin emission default/off/clear "+Distance(blank,disabled)+" "+Distance(disabled,noEmission));
                Expect(Distance(disabled,noEmission)<.0001f,"transparent emission mask");
                Expect(Distance(blank,noEmission)<.0001f,"fallback emission mask is transparent black");
                blank=noEmission;
                NeutralSkin(m);
                var clean=Snap(m,"emptyLayers",empty,true);
                tests.WriteLine("DATA\tskin null to transparent "+Distance(clean,blank));
                blank=clean;
                for(int j=1;j<=3;j++){
                    T(m,"_overtex"+j,accent);
                    Snap(m,"overlay"+j,clean,true);
                    T(m,"_overtex"+j,clear);
                }
            }
            Shadow(m);
            if(name=="lilToonLite")T(m,"_ShadowColorTex",region);
            var lit=Snap(m,"shade",blank,name!="lilToonGem");
            T(m,"_ShadowColorTex",clear);
            var nullColor=Snap(m,"emptyShadow",empty,true);
            tests.WriteLine("DATA\t"+name+" shadow null to transparent "+Distance(nullColor,lit));
            if(name!="lilToonLite")Expect(Distance(nullColor,lit)<.0001f,"shadow fallback "+name);
            if(name!="lilToonLite"){
                T(m,"_ShadowColorTex",accent);
                Snap(m,"tintShadow",empty,true);
                T(m,"_ShadowColorTex",null);
                Normal(m,1);
                Snap(m,"normal",empty,true);
                Normal(m,25);
                Snap(m,"tile",empty,true);
                F(m,"_UseBumpMap",0);
            }
            F(m,"_UseShadow",0);
            if(name=="lilToon"){
                F(m,"_AsUnlit",1);C(m,"_Color",new Color(.5f,.25f,.75f,1));
                T(m,"_MainTex",Texture2D.whiteTexture);
                var hdr=Snap(m,"color",blank,true);
                tests.WriteLine("DATA\tMain color "+hdr[N*N/2+N/2].ToString("F5"));
                C(m,"_Color",Color.white);
                F(m,"_UseEmission2nd",1);T(m,"_Emission2ndMap",Texture2D.whiteTexture);
                T(m,"_MainTex",Texture2D.blackTexture);C(m,"_Emission2ndColor",new Color(.5f,.25f,.75f,1));
                var rgb=Snap(m,"hdr",blank,true);
                tests.WriteLine("DATA\tHDR color "+rgb[N*N/2+N/2].ToString("F5"));
                Expect(Mathf.Abs(hdr[N*N/2+N/2].r-.5f)<.001f && Mathf.Abs(rgb[N*N/2+N/2].r-.5f)<.001f,"HDR colors keep linear values");
                C(m,"_Emission2ndColor",Color.white);
                T(m,"_MainTex",main);F(m,"_UseEmission2nd",0);F(m,"_AsUnlit",0);
            }
            if(name!="lilToonLite"){
                Reflect(m);
                Snap(m,"reflection",empty,true);
                Normal(m,1);
                Snap(m,"specular",empty,true);
                Normal(m,25);
                Snap(m,"specularTile",empty,true);
                F(m,"_UseReflection",0);F(m,"_UseBumpMap",0);
                F(m,"_UseMain2ndTex",1);T(m,"_Main2ndTex",accent);T(m,"_Main2ndBlendMask",mask);
                C(m,"_Color2nd",new Color(.74f,1,.8f,.74f));
                Snap(m,"layer",empty,true);
                F(m,"_UseMain2ndTex",0);
                F(m,"_UseEmission2nd",1);T(m,"_Emission2ndMap",accent);T(m,"_Emission2ndBlendMask",mask);
                C(m,"_Emission2ndColor",new Color(.19f,.36f,.44f,1));
                Snap(m,"light2",empty,true);
                F(m,"_UseEmission2nd",0);
            }
            F(m,"_UseMatCap",1);T(m,"_MatCapTex",accent);T(m,"_MatCapBlendMask",mask);F(m,"_MatCapBlend",.55f);
            Snap(m,"matcap",empty,true);
            F(m,"_UseMatCap",0);
            F(m,"_UseRim",1);C(m,"_RimColor",new Color(.19f,.86f,.94f,.62f));T(m,"_RimColorTex",accent);F(m,"_RimBorder",.22f);
            Snap(m,"rim",empty,true);
            Drop(m);yield return null;
        }
        var sk=MaterialFor(Skin);
        NeutralSkin(sk);Shadow(sk);T(sk,"_EmissionMask",clear);
        F(sk,"_ShadowPostAO",1);F(sk,"_ShadowBorder",.35f);
        var original=Snap(sk,"beforeAO",empty,true);
        T(sk,"_DetailMask",gradient);F(sk,"_UseDetailMaskForShadowPost",1);
        var ao=Snap(sk,"detail",original,true);
        F(sk,"_UseDetailMaskForShadowPost",0);
        T(sk,"_ShadowBorderMask",Pattern("inverseGreen",(u,v)=>Color.white*(1-v)));
        var inverse=Snap(sk,"inverseGreen",original,true);
        Expect(Distance(ao,inverse)<.0015f,"detail G vs 1-G "+Distance(ao,inverse));
        T(sk,"_ShadowBorderMask",null);F(sk,"_ShadowPostAO",0);
        F(sk,"_KKSFaceGradeMode",1);F(sk,"_KKSFaceGradeStrength",1);
        F(sk,"_KKSFaceGradeOffset",.23f);T(sk,"_KKSFaceGradeMap",gradient);
        Snap(sk,"face",original,true);
        F(sk,"_KKSFaceGradeMode",0);F(sk,"_UseShadow",0);
        var dry=Snap(sk,"dry",empty,true);
        T(sk,"_liquidmask",region);F(sk,"_liquidftop",1.8f);
        C(sk,"_LiquidColor",new Color(.32f,.94f,.73f,.94f));
        var stock=Snap(sk,"stock",dry,true);
        F(sk,"_UseLiquidCustomTextures",1);T(sk,"_LiquidPatternTex",mask);
        Snap(sk,"custom",stock,true);
        Drop(sk);
        var liquid=MaterialFor(Liquid);
        T(liquid,"_liquidmask",region);F(liquid,"_liquidftop",1.8f);
        C(liquid,"_LiquidColor",new Color(.32f,.94f,.73f,.94f));
        var basic=Snap(liquid,"stock",empty,true);
        T(liquid,"_Texture2",mask);
        Snap(liquid,"custom",basic,true);
        Drop(liquid);
        yield return null;
    }
}
