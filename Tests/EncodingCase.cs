#if !UNITY_2019_1_OR_NEWER
using System;
using System.Collections;
using UnityEngine;
using LilToon.KK;

public sealed partial class Series
{
    IEnumerator EncodingCase()
    {
        matrixRead=new Texture2D(64,64,TextureFormat.RGBA32,false,true);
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
