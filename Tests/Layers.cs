using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;

public sealed partial class Series
{
    Cubemap Cube(Color tint)
    {
        const int size=32;
        var cube=new Cubemap(size,TextureFormat.RGBA32,true);
        var pixels=new Color[size*size];
        for(int face=0;face<6;face++){
            for(int i=0;i<pixels.Length;i++){
                var col=tint*(.62f+.06f*face+.002f*(i%size));
                col.a=1;
                pixels[i]=col;
            }
            cube.SetPixels(pixels,(CubemapFace)face);
        }
        cube.Apply(true,false);
        return cube;
    }
    IEnumerator Layers()
    {
        var m=MaterialFor("lilToon");
        var a=Snap(m,"plain",empty,true);
        F(m,"_UseOutline",1);F(m,"_OutlineWidth",.8f);T(m,"_OutlineWidthMask",mask);
        C(m,"_OutlineColor",new Color(.7f,.13f,.04f));
        Snap(m,"outline",a,true);F(m,"_UseOutline",0);

        F(m,"_MainGradationStrength",.78f);T(m,"_MainGradationTex",gradient);T(m,"_MainColorAdjustMask",mask);
        Snap(m,"gradation",a,true);F(m,"_MainGradationStrength",0);

        F(m,"_UseRimShade",1);F(m,"_RimShadeBorder",.22f);
        T(m,"_RimShadeMask",mask);Snap(m,"rimShade",a,true);F(m,"_UseRimShade",0);
        F(m,"_UseBacklight",1);F(m,"_BacklightDirectivity",.15f);F(m,"_BacklightBorder",.13f);
        T(m,"_BacklightColorTex",accent);Snap(m,"backlight",a,true);F(m,"_UseBacklight",0);

        F(m,"_UseParallax",1);F(m,"_Parallax",.09f);
        var gray=Snap(m,"gray",a,true);
        T(m,"_ParallaxMap",mask);
        var relief=Snap(m,"parallax",gray,true);
        F(m,"_UsePOM",1);Snap(m,"pom",relief,true);
        F(m,"_UseParallax",0);

        F(m,"_UseMain3rdTex",1);T(m,"_Main3rdTex",accent);T(m,"_Main3rdBlendMask",mask);
        C(m,"_Color3rd",new Color(1,.86f,.48f,.9f));
        var third=Snap(m,"third",a,true);
        V(m,"_Main3rdDissolveParams",new Vector4(1,0,.50f,.11f));
        T(m,"_Main3rdDissolveMask",gradient);T(m,"_Main3rdDissolveNoiseMask",noise);
        var dissolve=Snap(m,"thirdDissolve",third,true);
        m.SetTextureScale("_Main3rdTex",new Vector2(3,4));
        m.SetTextureOffset("_Main3rdTex",new Vector2(-.4f,.5f));
        Snap(m,"thirdTile",dissolve,true);Drop(m);
        yield return null;

        m=MaterialFor("lilToon");
        Shadow(m);
        var shade=Snap(m,"shadow",a,true);
        T(m,"_ShadowStrengthMask",Pattern("face",(u,v)=>new Color(v,1-v,0,1)));
        F(m,"_ShadowMaskType",2);F(m,"_ShadowBorder",.19f);
        var sdf=Snap(m,"sdf",shade,true);
        T(m,"_ShadowColorTex",Pattern("LUT",(u,v)=>new Color(1-u,v,Wave(4*v),1)));
        var tint=Snap(m,"sdfTint",sdf,true);
        F(m,"_ShadowColorType",1);
        Snap(m,"sdfLut",tint,true);Drop(m);

        m=MaterialFor("lilToon");
        F(m,"_UseMatCap2nd",1);F(m,"_MatCap2ndBlend",.71f);
        T(m,"_MatCap2ndTex",accent);T(m,"_MatCap2ndBlendMask",mask);
        var cap=Snap(m,"secondCap",a,true);
        F(m,"_MatCap2ndCustomNormal",1);T(m,"_MatCap2ndBumpMap",normal);
        Snap(m,"capNormal",cap,true);F(m,"_UseMatCap2nd",0);
        F(m,"_UseEmission",1);T(m,"_EmissionMap",accent);T(m,"_EmissionBlendMask",mask);
        var emission=Snap(m,"emission",a,true);
        F(m,"_EmissionUseGrad",1);F(m,"_EmissionGradSpeed",0);
        T(m,"_EmissionGradTex",gradient);Snap(m,"emissionGrad",emission,true);
        F(m,"_UseEmission",0);
        F(m,"_UseGlitter",1);
        V(m,"_GlitterParams1",new Vector4(42,32,.32f,2));V(m,"_GlitterParams2",new Vector4(0,0,.2f,.31f));
        T(m,"_GlitterColorTex",accent);
        var spark=Snap(m,"glitter",a,true);
        F(m,"_GlitterApplyShape",1);T(m,"_GlitterShapeTex",gradient);
        Snap(m,"glitterShape",spark,true);Drop(m);
        yield return null;

        m=MaterialFor("lilToon");
        Reflect(m);F(m,"_Smoothness",.48f);
        var shiny=Snap(m,"spec",a,true);
        F(m,"_UseBump2ndMap",1);T(m,"_Bump2ndMap",normal);T(m,"_Bump2ndScaleMask",mask);
        Snap(m,"bumpDetail",shiny,true);F(m,"_UseBump2ndMap",0);
        F(m,"_UseAnisotropy",1);F(m,"_Anisotropy2Reflection",1);F(m,"_AnisotropyScale",.78f);
        F(m,"_AnisotropyTangentWidth",.36f);F(m,"_AnisotropyBitangentWidth",1.64f);
        T(m,"_AnisotropyScaleMask",mask);T(m,"_AnisotropyTangentMap",normal);
        var aniso=Snap(m,"aniso",shiny,true);
        F(m,"_SpecularToon",0);
        var soft=Snap(m,"anisoSmooth",aniso,true);
        T(m,"_AnisotropyScaleMask",null);
        var noMask=Snap(m,"anisoSmoothNoMask",soft,true);
        F(m,"_SpecularToon",1);
        Snap(m,"anisoNoMask",noMask,true);
        T(m,"_AnisotropyScaleMask",mask);
        T(m,"_AnisotropyShiftNoiseMask",noise);F(m,"_AnisotropyShiftNoiseScale",.44f);
        m.SetTextureScale("_AnisotropyShiftNoiseMask",new Vector2(4.8f,3.1f));
        var tiled=Snap(m,"anisoTile",aniso,true);
        F(m,"_SpecularToon",0);
        Snap(m,"anisoTileSmooth",tiled,true);Drop(m);

        m=MaterialFor("lilToonTransparent");
        var orig=Snap(m,"blend",empty,true);
        F(m,"_AlphaMaskMode",1);T(m,"_AlphaMask",mask);
        var replace=Snap(m,"alphaReplace",orig,true);
        F(m,"_AlphaMaskMode",2);
        Snap(m,"alphaMultiply",replace,true);Drop(m);
        m=MaterialFor("lilToonCutout");
        var hard=Snap(m,"hard",empty,true);
        F(m,"_UseDither",1);T(m,"_DitherTex",noise);
        Snap(m,"dither",hard,true);Drop(m);
        yield return null;

        m=MaterialFor("lilToon");
        Cubemap warm=Cube(new Color(1,.16f,.1f)), cold=Cube(new Color(.1f,.38f,1));
        F(m,"_UseReflection",1);F(m,"_ApplySpecular",0);F(m,"_Smoothness",.71f);
        F(m,"_Reflectance",.43f);F(m,"_ApplyReflection",1);
        C(m,"_ReflectionCubeColor",Color.white);T(m,"_ReflectionCubeTex",warm);
        F(m,"_ReflectionCubeOverride",1);
        var custom=Snap(m,"override",a,true);
        F(m,"_ReflectionCubeOverride",0);
        var noProbe=Snap(m,"noProbe",empty,true);
        tests.WriteLine("DATA\tNo probe vs explicit cube "+Distance(custom,noProbe));
        QualitySettings.realtimeReflectionProbes=true;
        RenderSettings.reflectionIntensity=1;
        ball.reflectionProbeUsage=ReflectionProbeUsage.BlendProbes;
        var probe=new GameObject("Environment").AddComponent<ReflectionProbe>();
        probe.mode=ReflectionProbeMode.Custom;probe.customBakedTexture=cold;
        probe.intensity=1;probe.size=10*Vector3.one;probe.importance=100;probe.blendDistance=.3f;
        yield return null;
        yield return null;
        var gi=Snap(m,"probe",noProbe,true);
        probe.boxProjection=true;probe.transform.position=new Vector3(.5f,-.5f,-1);
        var box=Snap(m,"probeBox",gi,false);
        F(m,"_ReflectionCubeOverride",1);
        var force=Snap(m,"overrideProbe",box,true);
        Expect(Distance(force,custom)<.0001f,"manual cube wins over probe");
        Destroy(probe.gameObject);Destroy(warm);Destroy(cold);Drop(m);
        yield return null;
    }
}
