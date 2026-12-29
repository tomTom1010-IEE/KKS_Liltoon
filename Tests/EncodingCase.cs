#if !UNITY_2019_1_OR_NEWER
using System;
using System.Collections;
using UnityEngine;
using LilToon.KK;

public sealed partial class Series
{
    void FreshMips(Layout layout,int skip)
    {
        const string slot="_Emission2ndMap";
        var m=MaterialFor(layout==skin?Skin:"lilToon");
        F(m,"_UseEmission2nd",1);
        int index=0;
        while(index<layout.Count && layout[index].Name!=slot)index++;
        Assert(index<layout.Count,layout.Name+" missing "+slot);
        string label=layout.Name+" fresh ME base "+skip;
        using(var me=new Me(output))
        using(var pages=new PageCache(new Limits{MaxCachedEdge=64>>skip,Milliseconds=100})){
            Assert(pages.Track(m,layout),label);
            for(int n=0;n<2;n++){
                var tex=me.Import(ImageFixture(60+(layout==skin?4:0)+skip+n));
                Assert(RenderTexture.active==tex && tex.useMipMap && tex.autoGenerateMips,label+" import");
                bool write=GL.sRGBWrite;
                T(m,slot,tex);
                pages.Changed(m);
                for(int i=0;i<16;i++){
                    pages.Tick();
                    if(pages.Ready(m))break;
                }
                Expect(pages.Ready(m) && RenderTexture.active==tex && GL.sRGBWrite==write,label+" state "+n);
                // Only now finish the original Blit for the reference readback.
                RenderTexture.active=null;
                for(int level=0;level<=6-skip;level++){
                    var source=PageValues(tex,0,level+skip);
                    float diff=VerifyPage(m,layout,index,tex,level,source);
                    Expect(diff==0,label+" edit "+n+" mip "+level+" error="+diff);
                }
            }
            Expect(pages.Stats.Reused>0 && pages.Stats.Uploaded==2,label+" one upload per edit");
        }
        Drop(m);
    }
    IEnumerator EncodingCase()
    {
        matrixRead=new Texture2D(64,64,TextureFormat.RGBA32,false,true);
        VisibilityCase();
        foreach(var layout in new[]{standard,skin}){
            FreshMips(layout,0);
            FreshMips(layout,2);
        }
        foreach(bool write in new[]{false,true}){
            // The importer's Graphics.Blit runs before discovery. Verify both
            // host states and compare with the very same actual ME input.
            using(var me=new Me(output)){
                bool prev=GL.sRGBWrite;
                RenderTexture tex;
                try{
                    GL.sRGBWrite=write;
                    tex=me.Import(ImageFixture(51));
                }finally{GL.sRGBWrite=prev;}
                yield return null;
                var original=PageValues(tex,0,0);
                var before=original[63].r;
                string id=write?"on":"off";
                var m=MaterialFor("lilToon");
                T(m,"_EmissionMap",tex);T(m,"_Emission2ndMap",tex);
                m.SetTextureScale("_EmissionMap",new Vector2(3,4));
                m.SetTextureScale("_Emission2ndMap",new Vector2(3,4));
                F(m,"_UseEmission",1);F(m,"_UseEmission2nd",0);
                C(m,"_EmissionColor",Color.white);C(m,"_Emission2ndColor",Color.white);
                F(m,"_EmissionBlendMode",0);F(m,"_Emission2ndBlendMode",0);
                var direct=Snap(m,id+"Direct",empty,true);
                F(m,"_UseEmission",0);F(m,"_UseEmission2nd",1);
                var packed=Snap(m,id+"Array",empty,true);
                Expect(Distance(direct,packed)<.0002f,"ME direct vs page "+id+" "+Distance(direct,packed));
                Drop(m);
                m=MaterialFor("lilToonCutout");
                T(m,"_MainTex",Texture2D.whiteTexture);
                T(m,"_AlphaMask",tex);T(m,"_DissolveMask",tex);
                F(m,"_AlphaMaskMode",1);F(m,"_Cutoff",.13f);
                var alpha=Snap(m,id+"Alpha",empty,true);
                F(m,"_AlphaMaskMode",0);
                V(m,"_DissolveParams",new Vector4(1,0,.13f,.0001f));
                F(m,"_DissolveNoiseStrength",0);
                C(m,"_DissolveColor",Color.clear);
                var dissolve=Snap(m,id+"Dissolve",empty,true);
                Expect(Distance(alpha,dissolve)<.0003f,"ME R-only coverage "+id+" "+Distance(alpha,dissolve));
                var current=PageValues(tex,0,0);
                Expect(Delta64(original,current)==0,"source unchanged "+id);
                tests.WriteLine("DATA\tME "+id+" sRGB="+tex.sRGB+" edgeR="+before+" closest="+Mathf.Min(Mathf.Abs(before-.5922f),Mathf.Abs(before-.3095f)));
                Expect(Mathf.Min(Mathf.Abs(before-.5922f),Mathf.Abs(before-.3095f))<.008f,"PNG reference edge "+id);
                Drop(m);yield return null;
            }
        }
        Destroy(matrixRead);
    }
    static float Delta64(Color[] a,Color[] b){
        float d=0;
        for(int i=0;i<a.Length;i++)d=Mathf.Max(d,Diff(a[i],b[i]),Mathf.Abs(a[i].a-b[i].a));
        return d;
    }
}
#endif
