using System.Collections;
using UnityEngine;
#if !UNITY_2019_1_OR_NEWER
using LilToon.KK;
#endif

public sealed partial class Series
{
    Texture2D Sized(int w,int h,int seed,bool gamma,bool mip)
    {
        var t=new Texture2D(w,h,TextureFormat.RGBA32,mip,!gamma);
        t.name="mixed "+seed;
        var colors=new Color32[w*h];
        for(int i=0;i<colors.Length;i++){
            float u=(i%w+.5f)/w,v=(i/w+.5f)/h;
            colors[i]=SampleBytes(new Color(.14f+.83f*Wave(seed*u+v),.03f+.75f*Wave(seed*v+.35f),
                .70f-.61f*u,.19f+.76f*v));
        }
        TestPixels(t,colors,mip);
        // Source sampler state deliberately disagrees with the shader.
        t.wrapMode=seed%2==0?TextureWrapMode.Repeat:TextureWrapMode.Clamp;
        t.filterMode=FilterMode.Point;
#if !UNITY_2019_1_OR_NEWER
        cache.SetEncoding(t,gamma?InputEncoding.SRgb8:InputEncoding.Linear8);
#endif
        return t;
    }

    IEnumerator Mixed()
    {
        var tex=new[]{
            Sized(1024,512,3,true,true),Sized(256,256,5,false,true),
            Sized(512,512,7,true,true),Sized(193,97,9,false,false),
            Sized(128,128,4,false,false),Sized(256,64,6,false,true),
            Sized(32,512,8,true,true),Sized(240,120,10,false,false)
        };
        foreach(var name in new[]{"lilToon",Skin}){
            var m=MaterialFor(name);
            F(m,"_UseEmission",0);F(m,"_UseBumpMap",0);F(m,"_UseBump2ndMap",0);
            var baseColor=Snap(m,"base",empty,true);
            for(int part=0;part<2;part++){
                F(m,"_UseEmission2nd",1);T(m,"_Emission2ndMap",tex[0]);
                F(m,"_Emission2ndBlend",.42f);T(m,"_Emission2ndBlendMask",tex[4]);
                m.SetTextureScale("_Emission2ndMap",new Vector2(3.2f,2.8f));
                m.SetTextureScale("_Emission2ndBlendMask",new Vector2(3,3));
                m.SetTextureOffset("_Emission2ndBlendMask",new Vector2(-.9f,-1.2f));
                if(part==0)Snap(m,"address",baseColor,true);
                Shadow(m);T(m,"_ShadowColorTex",tex[1]);
                T(m,"_ShadowBlurMask",tex[5]);F(m,"_ShadowBlurMaskLOD",.17f);
                F(m,"_UseRim",1);T(m,"_RimColorTex",tex[2]);F(m,"_RimBorder",.13f);
                F(m,"_UseRimShade",1);T(m,"_RimShadeMask",tex[6]);
                F(m,"_UseMatCap2nd",1);T(m,"_MatCap2ndTex",tex[7]);F(m,"_MatCap2ndBlend",.37f);
                Reflect(m);T(m,"_SmoothnessTex",tex[3]);
                if(part==1)T(m,"_Emission2ndMap",tex[1]);
                Snap(m,part==0?"fourFour":"swap",baseColor,true);
#if !UNITY_2019_1_OR_NEWER
                var layout=name==Skin?skin:standard;
                var banks=new System.Collections.Generic.HashSet<int>();
                for(int i=0;i<layout.Count;i++)
                    if(Route(m,layout,layout[i].Name)>0){
                        int index=((int)Route(m,layout,layout[i].Name)-1)/256;
                        int bank=(index<4?2*index:7-2*(index-4))^(layout[i].Clamp?1:0);
                        banks.Add(bank);
                        var src=m.GetTexture(layout[i].Name);
                        var page=m.GetTexture(Layout.PagePrefix+bank);
                        Expect(page && page.width==src.width && page.height==src.height &&
                            page.wrapMode==(layout[i].Clamp?TextureWrapMode.Clamp:TextureWrapMode.Repeat),name+" mixed "+layout[i].Name);
                    }
                Expect(banks.Count==(part==0?8:7),name+" mixed physical banks "+banks.Count);
#endif
            }
            T(m,"_Emission2ndMap",null);T(m,"_RimColorTex",null);
            Snap(m,"clear",baseColor,true);
            Drop(m);yield return null;
        }
        // Seven repeat groups borrow three unused clamp banks.
        var s=MaterialFor("lilToon");
        Shadow(s);Reflect(s);
        F(s,"_UseEmission2nd",1);F(s,"_UseBacklight",1);F(s,"_UseRim",1);
        F(s,"_BacklightDirectivity",.1f);F(s,"_RimBorder",.19f);
        var names=new[]{"_Emission2ndMap","_BacklightColorTex","_ReflectionColorTex",
            "_RimColorTex","_ShadowColorTex","_SmoothnessTex","_MetallicGlossMap","_ShadowBlurMask"};
        for(int i=0;i<names.Length;i++)T(s,names[i],tex[i]);
        F(s,"_Metallic",.47f);
        var seven=Snap(s,"sevenRepeat",empty,true);
        T(s,"_MetallicGlossMap",tex[0]);
        Snap(s,"fewer",seven,true);Drop(s);
        yield return null;
        foreach(var t in tex)Destroy(t);
    }
}
