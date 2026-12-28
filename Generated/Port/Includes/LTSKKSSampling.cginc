#ifndef LTSKKS_SAMPLING_INCLUDED
#define LTSKKS_SAMPLING_INCLUDED
Texture2D _LTKKRepeat; SamplerState sampler_LTKKRepeat;
float2 LTKKUVRepeat(float2 uv){ uint w,h; _LTKKRepeat.GetDimensions(w,h); return w>0?uv:saturate(uv); }
Texture2D _LTKKClamp; SamplerState sampler_LTKKClamp;
float2 LTKKUVClamp(float2 uv){ uint w,h; _LTKKClamp.GetDimensions(w,h); return w>0?uv:saturate(uv); }
Texture2D _LTKKNormal; SamplerState sampler_LTKKNormal;
float2 LTKKUVNormal(float2 uv){ uint w,h; _LTKKNormal.GetDimensions(w,h); return w>0?uv:saturate(uv); }
#if defined(LTKK_MAIN)
#include "LTKKSampling.cginc"
float4 _LTKKIndex0;
float4 LTKK_Emission2ndMap_GRAD(float2 uv,float2 dx,float2 dy){return LTKKRead(_LTKKIndex0.x,false,uv,dx,dy,false,0,float4(1,1,1,1));}
float4 LTKK_Emission2ndMap(float2 uv){return LTKK_Emission2ndMap_GRAD(uv,ddx(uv),ddy(uv));}
float4 LTKK_Emission2ndMap_LOD(float2 uv,float lod){return LTKKRead(_LTKKIndex0.x,false,uv,0,0,true,lod,float4(1,1,1,1));}
float4 LTKK_BacklightColorTex_GRAD(float2 uv,float2 dx,float2 dy){return LTKKRead(_LTKKIndex0.y,false,uv,dx,dy,false,0,float4(1,1,1,1));}
float4 LTKK_BacklightColorTex(float2 uv){return LTKK_BacklightColorTex_GRAD(uv,ddx(uv),ddy(uv));}
float4 LTKK_BacklightColorTex_LOD(float2 uv,float lod){return LTKKRead(_LTKKIndex0.y,false,uv,0,0,true,lod,float4(1,1,1,1));}
float4 LTKK_ReflectionColorTex_GRAD(float2 uv,float2 dx,float2 dy){return LTKKRead(_LTKKIndex0.z,false,uv,dx,dy,false,0,float4(1,1,1,1));}
float4 LTKK_ReflectionColorTex(float2 uv){return LTKK_ReflectionColorTex_GRAD(uv,ddx(uv),ddy(uv));}
float4 LTKK_ReflectionColorTex_LOD(float2 uv,float lod){return LTKKRead(_LTKKIndex0.z,false,uv,0,0,true,lod,float4(1,1,1,1));}
float4 LTKK_RimColorTex_GRAD(float2 uv,float2 dx,float2 dy){return LTKKRead(_LTKKIndex0.w,false,uv,dx,dy,false,0,float4(1,1,1,1));}
float4 LTKK_RimColorTex(float2 uv){return LTKK_RimColorTex_GRAD(uv,ddx(uv),ddy(uv));}
float4 LTKK_RimColorTex_LOD(float2 uv,float lod){return LTKKRead(_LTKKIndex0.w,false,uv,0,0,true,lod,float4(1,1,1,1));}
float4 _LTKKIndex1;
float4 LTKK_GlitterColorTex_GRAD(float2 uv,float2 dx,float2 dy){return LTKKRead(_LTKKIndex1.x,false,uv,dx,dy,false,0,float4(1,1,1,1));}
float4 LTKK_GlitterColorTex(float2 uv){return LTKK_GlitterColorTex_GRAD(uv,ddx(uv),ddy(uv));}
float4 LTKK_GlitterColorTex_LOD(float2 uv,float lod){return LTKKRead(_LTKKIndex1.x,false,uv,0,0,true,lod,float4(1,1,1,1));}
float4 LTKK_ShadowColorTex_GRAD(float2 uv,float2 dx,float2 dy){return LTKKRead(_LTKKIndex1.y,false,uv,dx,dy,false,0,float4(0,0,0,0));}
float4 LTKK_ShadowColorTex(float2 uv){return LTKK_ShadowColorTex_GRAD(uv,ddx(uv),ddy(uv));}
float4 LTKK_ShadowColorTex_LOD(float2 uv,float lod){return LTKKRead(_LTKKIndex1.y,false,uv,0,0,true,lod,float4(0,0,0,0));}
float4 LTKK_ShadowColorTex_LUT(float2 uv){return LTKKShadowLut(_LTKKIndex1.y,uv);}
float4 LTKK_Shadow2ndColorTex_GRAD(float2 uv,float2 dx,float2 dy){return LTKKRead(_LTKKIndex1.z,false,uv,dx,dy,false,0,float4(0,0,0,0));}
float4 LTKK_Shadow2ndColorTex(float2 uv){return LTKK_Shadow2ndColorTex_GRAD(uv,ddx(uv),ddy(uv));}
float4 LTKK_Shadow2ndColorTex_LOD(float2 uv,float lod){return LTKKRead(_LTKKIndex1.z,false,uv,0,0,true,lod,float4(0,0,0,0));}
float4 LTKK_Shadow2ndColorTex_LUT(float2 uv){return LTKKShadowLut(_LTKKIndex1.z,uv);}
float4 LTKK_Shadow3rdColorTex_GRAD(float2 uv,float2 dx,float2 dy){return LTKKRead(_LTKKIndex1.w,false,uv,dx,dy,false,0,float4(0,0,0,0));}
float4 LTKK_Shadow3rdColorTex(float2 uv){return LTKK_Shadow3rdColorTex_GRAD(uv,ddx(uv),ddy(uv));}
float4 LTKK_Shadow3rdColorTex_LOD(float2 uv,float lod){return LTKKRead(_LTKKIndex1.w,false,uv,0,0,true,lod,float4(0,0,0,0));}
float4 LTKK_Shadow3rdColorTex_LUT(float2 uv){return LTKKShadowLut(_LTKKIndex1.w,uv);}
float4 _LTKKIndex2;
float4 LTKK_MainGradationTex_GRAD(float2 uv,float2 dx,float2 dy){return LTKKRead(_LTKKIndex2.x,true,uv,dx,dy,false,0,float4(1,1,1,1));}
float4 LTKK_MainGradationTex(float2 uv){return LTKK_MainGradationTex_GRAD(uv,ddx(uv),ddy(uv));}
float4 LTKK_MainGradationTex_LOD(float2 uv,float lod){return LTKKRead(_LTKKIndex2.x,true,uv,0,0,true,lod,float4(1,1,1,1));}
float4 LTKK_EmissionGradTex_GRAD(float2 uv,float2 dx,float2 dy){return LTKKRead(_LTKKIndex2.y,true,uv,dx,dy,false,0,float4(1,1,1,1));}
float4 LTKK_EmissionGradTex(float2 uv){return LTKK_EmissionGradTex_GRAD(uv,ddx(uv),ddy(uv));}
float4 LTKK_EmissionGradTex_LOD(float2 uv,float lod){return LTKKRead(_LTKKIndex2.y,true,uv,0,0,true,lod,float4(1,1,1,1));}
float4 LTKK_Emission2ndGradTex_GRAD(float2 uv,float2 dx,float2 dy){return LTKKRead(_LTKKIndex2.z,true,uv,dx,dy,false,0,float4(1,1,1,1));}
float4 LTKK_Emission2ndGradTex(float2 uv){return LTKK_Emission2ndGradTex_GRAD(uv,ddx(uv),ddy(uv));}
float4 LTKK_Emission2ndGradTex_LOD(float2 uv,float lod){return LTKKRead(_LTKKIndex2.z,true,uv,0,0,true,lod,float4(1,1,1,1));}
float4 LTKK_ShadowBlurMask_GRAD(float2 uv,float2 dx,float2 dy){return LTKKRead(_LTKKIndex2.w,true,uv,dx,dy,false,0,float4(1,1,1,1));}
float4 LTKK_ShadowBlurMask(float2 uv){return LTKK_ShadowBlurMask_GRAD(uv,ddx(uv),ddy(uv));}
float4 LTKK_ShadowBlurMask_LOD(float2 uv,float lod){return LTKKRead(_LTKKIndex2.w,true,uv,0,0,true,lod,float4(1,1,1,1));}
float4 _LTKKIndex3;
float4 LTKK_MatCap2ndTex_GRAD(float2 uv,float2 dx,float2 dy){return LTKKRead(_LTKKIndex3.x,true,uv,dx,dy,false,0,float4(1,1,1,1));}
float4 LTKK_MatCap2ndTex(float2 uv){return LTKK_MatCap2ndTex_GRAD(uv,ddx(uv),ddy(uv));}
float4 LTKK_MatCap2ndTex_LOD(float2 uv,float lod){return LTKKRead(_LTKKIndex3.x,true,uv,0,0,true,lod,float4(1,1,1,1));}
float4 LTKK_MatCapBlendMask_GRAD(float2 uv,float2 dx,float2 dy){return LTKKRead(_LTKKIndex3.y,true,uv,dx,dy,false,0,float4(1,1,1,1));}
float4 LTKK_MatCapBlendMask(float2 uv){return LTKK_MatCapBlendMask_GRAD(uv,ddx(uv),ddy(uv));}
float4 LTKK_MatCapBlendMask_LOD(float2 uv,float lod){return LTKKRead(_LTKKIndex3.y,true,uv,0,0,true,lod,float4(1,1,1,1));}
float4 LTKK_MatCap2ndBlendMask_GRAD(float2 uv,float2 dx,float2 dy){return LTKKRead(_LTKKIndex3.z,true,uv,dx,dy,false,0,float4(1,1,1,1));}
float4 LTKK_MatCap2ndBlendMask(float2 uv){return LTKK_MatCap2ndBlendMask_GRAD(uv,ddx(uv),ddy(uv));}
float4 LTKK_MatCap2ndBlendMask_LOD(float2 uv,float lod){return LTKKRead(_LTKKIndex3.z,true,uv,0,0,true,lod,float4(1,1,1,1));}
float4 LTKK_GlitterShapeTex_GRAD(float2 uv,float2 dx,float2 dy){return LTKKRead(_LTKKIndex3.w,true,uv,dx,dy,false,0,float4(1,1,1,1));}
float4 LTKK_GlitterShapeTex(float2 uv){return LTKK_GlitterShapeTex_GRAD(uv,ddx(uv),ddy(uv));}
float4 LTKK_GlitterShapeTex_LOD(float2 uv,float lod){return LTKKRead(_LTKKIndex3.w,true,uv,0,0,true,lod,float4(1,1,1,1));}
float4 _LTKKIndex4;
float4 LTKK_EmissionBlendMask_GRAD(float2 uv,float2 dx,float2 dy){return LTKKRead(_LTKKIndex4.x,true,uv,dx,dy,false,0,float4(1,1,1,1));}
float4 LTKK_EmissionBlendMask(float2 uv){return LTKK_EmissionBlendMask_GRAD(uv,ddx(uv),ddy(uv));}
float4 LTKK_EmissionBlendMask_LOD(float2 uv,float lod){return LTKKRead(_LTKKIndex4.x,true,uv,0,0,true,lod,float4(1,1,1,1));}
float4 LTKK_Emission2ndBlendMask_GRAD(float2 uv,float2 dx,float2 dy){return LTKKRead(_LTKKIndex4.y,true,uv,dx,dy,false,0,float4(1,1,1,1));}
float4 LTKK_Emission2ndBlendMask(float2 uv){return LTKK_Emission2ndBlendMask_GRAD(uv,ddx(uv),ddy(uv));}
float4 LTKK_Emission2ndBlendMask_LOD(float2 uv,float lod){return LTKKRead(_LTKKIndex4.y,true,uv,0,0,true,lod,float4(1,1,1,1));}
float4 LTKK_Main2ndBlendMask_GRAD(float2 uv,float2 dx,float2 dy){return LTKKMask(LTKKRead(_LTKKIndex4.z,true,uv,dx,dy,false,0,float4(1,1,1,1)),_LTKKIndex4.z);}
float4 LTKK_Main2ndBlendMask(float2 uv){return LTKK_Main2ndBlendMask_GRAD(uv,ddx(uv),ddy(uv));}
float4 LTKK_Main2ndBlendMask_LOD(float2 uv,float lod){return LTKKMask(LTKKRead(_LTKKIndex4.z,true,uv,0,0,true,lod,float4(1,1,1,1)),_LTKKIndex4.z);}
float4 LTKK_Main3rdBlendMask_GRAD(float2 uv,float2 dx,float2 dy){return LTKKMask(LTKKRead(_LTKKIndex4.w,true,uv,dx,dy,false,0,float4(1,1,1,1)),_LTKKIndex4.w);}
float4 LTKK_Main3rdBlendMask(float2 uv){return LTKK_Main3rdBlendMask_GRAD(uv,ddx(uv),ddy(uv));}
float4 LTKK_Main3rdBlendMask_LOD(float2 uv,float lod){return LTKKMask(LTKKRead(_LTKKIndex4.w,true,uv,0,0,true,lod,float4(1,1,1,1)),_LTKKIndex4.w);}
float4 _LTKKIndex5;
float4 LTKK_Main2ndDissolveMask_GRAD(float2 uv,float2 dx,float2 dy){return LTKKMask(LTKKRead(_LTKKIndex5.x,true,uv,dx,dy,false,0,float4(1,1,1,1)),_LTKKIndex5.x);}
float4 LTKK_Main2ndDissolveMask(float2 uv){return LTKK_Main2ndDissolveMask_GRAD(uv,ddx(uv),ddy(uv));}
float4 LTKK_Main2ndDissolveMask_LOD(float2 uv,float lod){return LTKKMask(LTKKRead(_LTKKIndex5.x,true,uv,0,0,true,lod,float4(1,1,1,1)),_LTKKIndex5.x);}
float4 LTKK_Main3rdDissolveMask_GRAD(float2 uv,float2 dx,float2 dy){return LTKKMask(LTKKRead(_LTKKIndex5.y,true,uv,dx,dy,false,0,float4(1,1,1,1)),_LTKKIndex5.y);}
float4 LTKK_Main3rdDissolveMask(float2 uv){return LTKK_Main3rdDissolveMask_GRAD(uv,ddx(uv),ddy(uv));}
float4 LTKK_Main3rdDissolveMask_LOD(float2 uv,float lod){return LTKKMask(LTKKRead(_LTKKIndex5.y,true,uv,0,0,true,lod,float4(1,1,1,1)),_LTKKIndex5.y);}
float4 LTKK_RimShadeMask_GRAD(float2 uv,float2 dx,float2 dy){return LTKKMask(LTKKRead(_LTKKIndex5.z,true,uv,dx,dy,false,0,float4(1,1,1,1)),_LTKKIndex5.z);}
float4 LTKK_RimShadeMask(float2 uv){return LTKK_RimShadeMask_GRAD(uv,ddx(uv),ddy(uv));}
float4 LTKK_RimShadeMask_LOD(float2 uv,float lod){return LTKKMask(LTKKRead(_LTKKIndex5.z,true,uv,0,0,true,lod,float4(1,1,1,1)),_LTKKIndex5.z);}
float4 LTKK_AnisotropyScaleMask_GRAD(float2 uv,float2 dx,float2 dy){return LTKKMask(LTKKRead(_LTKKIndex5.w,true,uv,dx,dy,false,0,float4(1,1,1,1)),_LTKKIndex5.w);}
float4 LTKK_AnisotropyScaleMask(float2 uv){return LTKK_AnisotropyScaleMask_GRAD(uv,ddx(uv),ddy(uv));}
float4 LTKK_AnisotropyScaleMask_LOD(float2 uv,float lod){return LTKKMask(LTKKRead(_LTKKIndex5.w,true,uv,0,0,true,lod,float4(1,1,1,1)),_LTKKIndex5.w);}
float4 _LTKKIndex6;
float4 LTKK_AnisotropyShiftNoiseMask_GRAD(float2 uv,float2 dx,float2 dy){return LTKKMask(LTKKRead(_LTKKIndex6.x,false,uv,dx,dy,false,0,float4(1,1,1,1)),_LTKKIndex6.x);}
float4 LTKK_AnisotropyShiftNoiseMask(float2 uv){return LTKK_AnisotropyShiftNoiseMask_GRAD(uv,ddx(uv),ddy(uv));}
float4 LTKK_AnisotropyShiftNoiseMask_LOD(float2 uv,float lod){return LTKKMask(LTKKRead(_LTKKIndex6.x,false,uv,0,0,true,lod,float4(1,1,1,1)),_LTKKIndex6.x);}
float4 LTKK_SmoothnessTex_GRAD(float2 uv,float2 dx,float2 dy){return LTKKMask(LTKKRead(_LTKKIndex6.y,false,uv,dx,dy,false,0,float4(1,1,1,1)),_LTKKIndex6.y);}
float4 LTKK_SmoothnessTex(float2 uv){return LTKK_SmoothnessTex_GRAD(uv,ddx(uv),ddy(uv));}
float4 LTKK_SmoothnessTex_LOD(float2 uv,float lod){return LTKKMask(LTKKRead(_LTKKIndex6.y,false,uv,0,0,true,lod,float4(1,1,1,1)),_LTKKIndex6.y);}
float4 LTKK_MetallicGlossMap_GRAD(float2 uv,float2 dx,float2 dy){return LTKKMask(LTKKRead(_LTKKIndex6.z,false,uv,dx,dy,false,0,float4(1,1,1,1)),_LTKKIndex6.z);}
float4 LTKK_MetallicGlossMap(float2 uv){return LTKK_MetallicGlossMap_GRAD(uv,ddx(uv),ddy(uv));}
float4 LTKK_MetallicGlossMap_LOD(float2 uv,float lod){return LTKKMask(LTKKRead(_LTKKIndex6.z,false,uv,0,0,true,lod,float4(1,1,1,1)),_LTKKIndex6.z);}
float4 LTKK_ParallaxMap_GRAD(float2 uv,float2 dx,float2 dy){return LTKKMask(LTKKRead(_LTKKIndex6.w,false,uv,dx,dy,false,0,float4(0.21223,0.21223,0.21223,0.49804)),_LTKKIndex6.w);}
float4 LTKK_ParallaxMap(float2 uv){return LTKK_ParallaxMap_GRAD(uv,ddx(uv),ddy(uv));}
float4 LTKK_ParallaxMap_LOD(float2 uv,float lod){return LTKKMask(LTKKRead(_LTKKIndex6.w,false,uv,0,0,true,lod,float4(0.21223,0.21223,0.21223,0.49804)),_LTKKIndex6.w);}
float4 _LTKKIndex7;
float4 LTKK_Main2ndDissolveNoiseMask_GRAD(float2 uv,float2 dx,float2 dy){return LTKKMask(LTKKRead(_LTKKIndex7.x,false,uv,dx,dy,false,0,float4(0.21223,0.21223,0.21223,0.49804)),_LTKKIndex7.x);}
float4 LTKK_Main2ndDissolveNoiseMask(float2 uv){return LTKK_Main2ndDissolveNoiseMask_GRAD(uv,ddx(uv),ddy(uv));}
float4 LTKK_Main2ndDissolveNoiseMask_LOD(float2 uv,float lod){return LTKKMask(LTKKRead(_LTKKIndex7.x,false,uv,0,0,true,lod,float4(0.21223,0.21223,0.21223,0.49804)),_LTKKIndex7.x);}
float4 LTKK_Main3rdDissolveNoiseMask_GRAD(float2 uv,float2 dx,float2 dy){return LTKKMask(LTKKRead(_LTKKIndex7.y,false,uv,dx,dy,false,0,float4(0.21223,0.21223,0.21223,0.49804)),_LTKKIndex7.y);}
float4 LTKK_Main3rdDissolveNoiseMask(float2 uv){return LTKK_Main3rdDissolveNoiseMask_GRAD(uv,ddx(uv),ddy(uv));}
float4 LTKK_Main3rdDissolveNoiseMask_LOD(float2 uv,float lod){return LTKKMask(LTKKRead(_LTKKIndex7.y,false,uv,0,0,true,lod,float4(0.21223,0.21223,0.21223,0.49804)),_LTKKIndex7.y);}
float4 LTKK_DissolveMask_GRAD(float2 uv,float2 dx,float2 dy){return LTKKMask(LTKKRead(_LTKKIndex7.z,true,uv,dx,dy,false,0,float4(1,1,1,1)),_LTKKIndex7.z);}
float4 LTKK_DissolveMask(float2 uv){return LTKK_DissolveMask_GRAD(uv,ddx(uv),ddy(uv));}
float4 LTKK_DissolveMask_LOD(float2 uv,float lod){return LTKKMask(LTKKRead(_LTKKIndex7.z,true,uv,0,0,true,lod,float4(1,1,1,1)),_LTKKIndex7.z);}
float4 LTKK_DissolveNoiseMask_GRAD(float2 uv,float2 dx,float2 dy){return LTKKMask(LTKKRead(_LTKKIndex7.w,false,uv,dx,dy,false,0,float4(0.21223,0.21223,0.21223,0.49804)),_LTKKIndex7.w);}
float4 LTKK_DissolveNoiseMask(float2 uv){return LTKK_DissolveNoiseMask_GRAD(uv,ddx(uv),ddy(uv));}
float4 LTKK_DissolveNoiseMask_LOD(float2 uv,float lod){return LTKKMask(LTKKRead(_LTKKIndex7.w,false,uv,0,0,true,lod,float4(0.21223,0.21223,0.21223,0.49804)),_LTKKIndex7.w);}
float4 _LTKKIndex8;
float4 LTKK_Bump2ndScaleMask_GRAD(float2 uv,float2 dx,float2 dy){return LTKKMask(LTKKRead(_LTKKIndex8.x,true,uv,dx,dy,false,0,float4(1,1,1,1)),_LTKKIndex8.x);}
float4 LTKK_Bump2ndScaleMask(float2 uv){return LTKK_Bump2ndScaleMask_GRAD(uv,ddx(uv),ddy(uv));}
float4 LTKK_Bump2ndScaleMask_LOD(float2 uv,float lod){return LTKKMask(LTKKRead(_LTKKIndex8.x,true,uv,0,0,true,lod,float4(1,1,1,1)),_LTKKIndex8.x);}
#define LTKK_T_AlphaMask(uv) _AlphaMask.Sample(sampler_LTKKClamp,LTKKUVClamp(uv))
#define LTKK_L_AlphaMask(uv,lod) _AlphaMask.SampleLevel(sampler_LTKKClamp,LTKKUVClamp(uv), lod)
#define LTKK_G_AlphaMask(uv,dx,dy) _AlphaMask.SampleGrad(sampler_LTKKClamp,LTKKUVClamp(uv), dx, dy)
#define LTKK_T_AnisotropyScaleMask(uv) LTKK_AnisotropyScaleMask(uv)
#define LTKK_L_AnisotropyScaleMask(uv,lod) LTKK_AnisotropyScaleMask_LOD(uv,lod)
#define LTKK_G_AnisotropyScaleMask(uv,dx,dy) LTKK_AnisotropyScaleMask_GRAD(uv,dx,dy)
#define LTKK_T_AnisotropyShiftNoiseMask(uv) LTKK_AnisotropyShiftNoiseMask(uv)
#define LTKK_L_AnisotropyShiftNoiseMask(uv,lod) LTKK_AnisotropyShiftNoiseMask_LOD(uv,lod)
#define LTKK_G_AnisotropyShiftNoiseMask(uv,dx,dy) LTKK_AnisotropyShiftNoiseMask_GRAD(uv,dx,dy)
#define LTKK_T_AnisotropyTangentMap(uv) _AnisotropyTangentMap.Sample(sampler_LTKKRepeat,LTKKUVRepeat(uv))
#define LTKK_L_AnisotropyTangentMap(uv,lod) _AnisotropyTangentMap.SampleLevel(sampler_LTKKRepeat,LTKKUVRepeat(uv), lod)
#define LTKK_G_AnisotropyTangentMap(uv,dx,dy) _AnisotropyTangentMap.SampleGrad(sampler_LTKKRepeat,LTKKUVRepeat(uv), dx, dy)
#define LTKK_T_BacklightColorTex(uv) LTKK_BacklightColorTex(uv)
#define LTKK_L_BacklightColorTex(uv,lod) LTKK_BacklightColorTex_LOD(uv,lod)
#define LTKK_G_BacklightColorTex(uv,dx,dy) LTKK_BacklightColorTex_GRAD(uv,dx,dy)
#define LTKK_T_BaseNormalMap(uv) _BaseNormalMap.Sample(sampler_LTKKNormal,LTKKUVNormal(uv))
#define LTKK_L_BaseNormalMap(uv,lod) _BaseNormalMap.SampleLevel(sampler_LTKKNormal,LTKKUVNormal(uv), lod)
#define LTKK_G_BaseNormalMap(uv,dx,dy) _BaseNormalMap.SampleGrad(sampler_LTKKNormal,LTKKUVNormal(uv), dx, dy)
#define LTKK_T_Bump2ndMap(uv) _Bump2ndMap.Sample(sampler_LTKKNormal,LTKKUVNormal(uv))
#define LTKK_L_Bump2ndMap(uv,lod) _Bump2ndMap.SampleLevel(sampler_LTKKNormal,LTKKUVNormal(uv), lod)
#define LTKK_G_Bump2ndMap(uv,dx,dy) _Bump2ndMap.SampleGrad(sampler_LTKKNormal,LTKKUVNormal(uv), dx, dy)
#define LTKK_T_Bump2ndScaleMask(uv) LTKK_Bump2ndScaleMask(uv)
#define LTKK_L_Bump2ndScaleMask(uv,lod) LTKK_Bump2ndScaleMask_LOD(uv,lod)
#define LTKK_G_Bump2ndScaleMask(uv,dx,dy) LTKK_Bump2ndScaleMask_GRAD(uv,dx,dy)
#define LTKK_T_BumpMap(uv) _BumpMap.Sample(sampler_LTKKNormal,LTKKUVNormal(uv))
#define LTKK_L_BumpMap(uv,lod) _BumpMap.SampleLevel(sampler_LTKKNormal,LTKKUVNormal(uv), lod)
#define LTKK_G_BumpMap(uv,dx,dy) _BumpMap.SampleGrad(sampler_LTKKNormal,LTKKUVNormal(uv), dx, dy)
#define LTKK_T_ColMask(uv) _ColMask.Sample(sampler_LTKKClamp,LTKKUVClamp(uv))
#define LTKK_L_ColMask(uv,lod) _ColMask.SampleLevel(sampler_LTKKClamp,LTKKUVClamp(uv), lod)
#define LTKK_G_ColMask(uv,dx,dy) _ColMask.SampleGrad(sampler_LTKKClamp,LTKKUVClamp(uv), dx, dy)
#define LTKK_T_DetailMask(uv) _DetailMask.Sample(sampler_LTKKClamp,LTKKUVClamp(uv))
#define LTKK_L_DetailMask(uv,lod) _DetailMask.SampleLevel(sampler_LTKKClamp,LTKKUVClamp(uv), lod)
#define LTKK_G_DetailMask(uv,dx,dy) _DetailMask.SampleGrad(sampler_LTKKClamp,LTKKUVClamp(uv), dx, dy)
#define LTKK_T_DissolveMask(uv) LTKK_DissolveMask(uv)
#define LTKK_L_DissolveMask(uv,lod) LTKK_DissolveMask_LOD(uv,lod)
#define LTKK_G_DissolveMask(uv,dx,dy) LTKK_DissolveMask_GRAD(uv,dx,dy)
#define LTKK_T_DissolveNoiseMask(uv) LTKK_DissolveNoiseMask(uv)
#define LTKK_L_DissolveNoiseMask(uv,lod) LTKK_DissolveNoiseMask_LOD(uv,lod)
#define LTKK_G_DissolveNoiseMask(uv,dx,dy) LTKK_DissolveNoiseMask_GRAD(uv,dx,dy)
#define LTKK_T_DitherTex(uv) _DitherTex.Sample(sampler_LTKKRepeat,LTKKUVRepeat(uv))
#define LTKK_L_DitherTex(uv,lod) _DitherTex.SampleLevel(sampler_LTKKRepeat,LTKKUVRepeat(uv), lod)
#define LTKK_G_DitherTex(uv,dx,dy) _DitherTex.SampleGrad(sampler_LTKKRepeat,LTKKUVRepeat(uv), dx, dy)
#define LTKK_T_Emission2ndBlendMask(uv) LTKK_Emission2ndBlendMask(uv)
#define LTKK_L_Emission2ndBlendMask(uv,lod) LTKK_Emission2ndBlendMask_LOD(uv,lod)
#define LTKK_G_Emission2ndBlendMask(uv,dx,dy) LTKK_Emission2ndBlendMask_GRAD(uv,dx,dy)
#define LTKK_T_Emission2ndGradTex(uv) LTKK_Emission2ndGradTex(uv)
#define LTKK_L_Emission2ndGradTex(uv,lod) LTKK_Emission2ndGradTex_LOD(uv,lod)
#define LTKK_G_Emission2ndGradTex(uv,dx,dy) LTKK_Emission2ndGradTex_GRAD(uv,dx,dy)
#define LTKK_T_Emission2ndMap(uv) LTKK_Emission2ndMap(uv)
#define LTKK_L_Emission2ndMap(uv,lod) LTKK_Emission2ndMap_LOD(uv,lod)
#define LTKK_G_Emission2ndMap(uv,dx,dy) LTKK_Emission2ndMap_GRAD(uv,dx,dy)
#define LTKK_T_EmissionBlendMask(uv) LTKK_EmissionBlendMask(uv)
#define LTKK_L_EmissionBlendMask(uv,lod) LTKK_EmissionBlendMask_LOD(uv,lod)
#define LTKK_G_EmissionBlendMask(uv,dx,dy) LTKK_EmissionBlendMask_GRAD(uv,dx,dy)
#define LTKK_T_EmissionGradTex(uv) LTKK_EmissionGradTex(uv)
#define LTKK_L_EmissionGradTex(uv,lod) LTKK_EmissionGradTex_LOD(uv,lod)
#define LTKK_G_EmissionGradTex(uv,dx,dy) LTKK_EmissionGradTex_GRAD(uv,dx,dy)
#define LTKK_T_EmissionMap(uv) _EmissionMap.Sample(sampler_LTKKRepeat,LTKKUVRepeat(uv))
#define LTKK_L_EmissionMap(uv,lod) _EmissionMap.SampleLevel(sampler_LTKKRepeat,LTKKUVRepeat(uv), lod)
#define LTKK_G_EmissionMap(uv,dx,dy) _EmissionMap.SampleGrad(sampler_LTKKRepeat,LTKKUVRepeat(uv), dx, dy)
#define LTKK_T_EmissionMask(uv) _EmissionMask.Sample(sampler_LTKKClamp,LTKKUVClamp(uv))
#define LTKK_L_EmissionMask(uv,lod) _EmissionMask.SampleLevel(sampler_LTKKClamp,LTKKUVClamp(uv), lod)
#define LTKK_G_EmissionMask(uv,dx,dy) _EmissionMask.SampleGrad(sampler_LTKKClamp,LTKKUVClamp(uv), dx, dy)
#define LTKK_T_FurLengthMask(uv) _FurLengthMask.Sample(sampler_LTKKClamp,LTKKUVClamp(uv))
#define LTKK_L_FurLengthMask(uv,lod) _FurLengthMask.SampleLevel(sampler_LTKKClamp,LTKKUVClamp(uv), lod)
#define LTKK_G_FurLengthMask(uv,dx,dy) _FurLengthMask.SampleGrad(sampler_LTKKClamp,LTKKUVClamp(uv), dx, dy)
#define LTKK_T_FurMask(uv) _FurMask.Sample(sampler_LTKKClamp,LTKKUVClamp(uv))
#define LTKK_L_FurMask(uv,lod) _FurMask.SampleLevel(sampler_LTKKClamp,LTKKUVClamp(uv), lod)
#define LTKK_G_FurMask(uv,dx,dy) _FurMask.SampleGrad(sampler_LTKKClamp,LTKKUVClamp(uv), dx, dy)
#define LTKK_T_FurNoiseMask(uv) _FurNoiseMask.Sample(sampler_LTKKRepeat,LTKKUVRepeat(uv))
#define LTKK_L_FurNoiseMask(uv,lod) _FurNoiseMask.SampleLevel(sampler_LTKKRepeat,LTKKUVRepeat(uv), lod)
#define LTKK_G_FurNoiseMask(uv,dx,dy) _FurNoiseMask.SampleGrad(sampler_LTKKRepeat,LTKKUVRepeat(uv), dx, dy)
#define LTKK_T_FurVectorTex(uv) _FurVectorTex.Sample(sampler_LTKKRepeat,LTKKUVRepeat(uv))
#define LTKK_L_FurVectorTex(uv,lod) _FurVectorTex.SampleLevel(sampler_LTKKRepeat,LTKKUVRepeat(uv), lod)
#define LTKK_G_FurVectorTex(uv,dx,dy) _FurVectorTex.SampleGrad(sampler_LTKKRepeat,LTKKUVRepeat(uv), dx, dy)
#define LTKK_T_GlitterColorTex(uv) LTKK_GlitterColorTex(uv)
#define LTKK_L_GlitterColorTex(uv,lod) LTKK_GlitterColorTex_LOD(uv,lod)
#define LTKK_G_GlitterColorTex(uv,dx,dy) LTKK_GlitterColorTex_GRAD(uv,dx,dy)
#define LTKK_T_GlitterShapeTex(uv) LTKK_GlitterShapeTex(uv)
#define LTKK_L_GlitterShapeTex(uv,lod) LTKK_GlitterShapeTex_LOD(uv,lod)
#define LTKK_G_GlitterShapeTex(uv,dx,dy) LTKK_GlitterShapeTex_GRAD(uv,dx,dy)
#define LTKK_T_KKSFaceGradeMap(uv) _KKSFaceGradeMap.Sample(sampler_LTKKClamp,LTKKUVClamp(uv))
#define LTKK_L_KKSFaceGradeMap(uv,lod) _KKSFaceGradeMap.SampleLevel(sampler_LTKKClamp,LTKKUVClamp(uv), lod)
#define LTKK_G_KKSFaceGradeMap(uv,dx,dy) _KKSFaceGradeMap.SampleGrad(sampler_LTKKClamp,LTKKUVClamp(uv), dx, dy)
#define LTKK_T_LiquidNormalMap(uv) _LiquidNormalMap.Sample(sampler_LTKKNormal,LTKKUVNormal(uv))
#define LTKK_L_LiquidNormalMap(uv,lod) _LiquidNormalMap.SampleLevel(sampler_LTKKNormal,LTKKUVNormal(uv), lod)
#define LTKK_G_LiquidNormalMap(uv,dx,dy) _LiquidNormalMap.SampleGrad(sampler_LTKKNormal,LTKKUVNormal(uv), dx, dy)
#define LTKK_T_LiquidPatternTex(uv) _LiquidPatternTex.Sample(sampler_LTKKRepeat,LTKKUVRepeat(uv))
#define LTKK_L_LiquidPatternTex(uv,lod) _LiquidPatternTex.SampleLevel(sampler_LTKKRepeat,LTKKUVRepeat(uv), lod)
#define LTKK_G_LiquidPatternTex(uv,dx,dy) _LiquidPatternTex.SampleGrad(sampler_LTKKRepeat,LTKKUVRepeat(uv), dx, dy)
#define LTKK_T_Main2ndBlendMask(uv) LTKK_Main2ndBlendMask(uv)
#define LTKK_L_Main2ndBlendMask(uv,lod) LTKK_Main2ndBlendMask_LOD(uv,lod)
#define LTKK_G_Main2ndBlendMask(uv,dx,dy) LTKK_Main2ndBlendMask_GRAD(uv,dx,dy)
#define LTKK_T_Main2ndDissolveMask(uv) LTKK_Main2ndDissolveMask(uv)
#define LTKK_L_Main2ndDissolveMask(uv,lod) LTKK_Main2ndDissolveMask_LOD(uv,lod)
#define LTKK_G_Main2ndDissolveMask(uv,dx,dy) LTKK_Main2ndDissolveMask_GRAD(uv,dx,dy)
#define LTKK_T_Main2ndDissolveNoiseMask(uv) LTKK_Main2ndDissolveNoiseMask(uv)
#define LTKK_L_Main2ndDissolveNoiseMask(uv,lod) LTKK_Main2ndDissolveNoiseMask_LOD(uv,lod)
#define LTKK_G_Main2ndDissolveNoiseMask(uv,dx,dy) LTKK_Main2ndDissolveNoiseMask_GRAD(uv,dx,dy)
#define LTKK_T_Main2ndTex(uv) _Main2ndTex.Sample(sampler_LTKKRepeat,LTKKUVRepeat(uv))
#define LTKK_L_Main2ndTex(uv,lod) _Main2ndTex.SampleLevel(sampler_LTKKRepeat,LTKKUVRepeat(uv), lod)
#define LTKK_G_Main2ndTex(uv,dx,dy) _Main2ndTex.SampleGrad(sampler_LTKKRepeat,LTKKUVRepeat(uv), dx, dy)
#define LTKK_T_Main3rdBlendMask(uv) LTKK_Main3rdBlendMask(uv)
#define LTKK_L_Main3rdBlendMask(uv,lod) LTKK_Main3rdBlendMask_LOD(uv,lod)
#define LTKK_G_Main3rdBlendMask(uv,dx,dy) LTKK_Main3rdBlendMask_GRAD(uv,dx,dy)
#define LTKK_T_Main3rdDissolveMask(uv) LTKK_Main3rdDissolveMask(uv)
#define LTKK_L_Main3rdDissolveMask(uv,lod) LTKK_Main3rdDissolveMask_LOD(uv,lod)
#define LTKK_G_Main3rdDissolveMask(uv,dx,dy) LTKK_Main3rdDissolveMask_GRAD(uv,dx,dy)
#define LTKK_T_Main3rdDissolveNoiseMask(uv) LTKK_Main3rdDissolveNoiseMask(uv)
#define LTKK_L_Main3rdDissolveNoiseMask(uv,lod) LTKK_Main3rdDissolveNoiseMask_LOD(uv,lod)
#define LTKK_G_Main3rdDissolveNoiseMask(uv,dx,dy) LTKK_Main3rdDissolveNoiseMask_GRAD(uv,dx,dy)
#define LTKK_T_Main3rdTex(uv) _Main3rdTex.Sample(sampler_LTKKRepeat,LTKKUVRepeat(uv))
#define LTKK_L_Main3rdTex(uv,lod) _Main3rdTex.SampleLevel(sampler_LTKKRepeat,LTKKUVRepeat(uv), lod)
#define LTKK_G_Main3rdTex(uv,dx,dy) _Main3rdTex.SampleGrad(sampler_LTKKRepeat,LTKKUVRepeat(uv), dx, dy)
#define LTKK_T_MainColorAdjustMask(uv) _MainColorAdjustMask.Sample(sampler_LTKKClamp,LTKKUVClamp(uv))
#define LTKK_L_MainColorAdjustMask(uv,lod) _MainColorAdjustMask.SampleLevel(sampler_LTKKClamp,LTKKUVClamp(uv), lod)
#define LTKK_G_MainColorAdjustMask(uv,dx,dy) _MainColorAdjustMask.SampleGrad(sampler_LTKKClamp,LTKKUVClamp(uv), dx, dy)
#define LTKK_T_MainGradationTex(uv) LTKK_MainGradationTex(uv)
#define LTKK_L_MainGradationTex(uv,lod) LTKK_MainGradationTex_LOD(uv,lod)
#define LTKK_G_MainGradationTex(uv,dx,dy) LTKK_MainGradationTex_GRAD(uv,dx,dy)
#define LTKK_T_MainTex(uv) _MainTex.Sample(sampler_LTKKRepeat,LTKKUVRepeat(uv))
#define LTKK_L_MainTex(uv,lod) _MainTex.SampleLevel(sampler_LTKKRepeat,LTKKUVRepeat(uv), lod)
#define LTKK_G_MainTex(uv,dx,dy) _MainTex.SampleGrad(sampler_LTKKRepeat,LTKKUVRepeat(uv), dx, dy)
#define LTKK_T_MatCap2ndBlendMask(uv) LTKK_MatCap2ndBlendMask(uv)
#define LTKK_L_MatCap2ndBlendMask(uv,lod) LTKK_MatCap2ndBlendMask_LOD(uv,lod)
#define LTKK_G_MatCap2ndBlendMask(uv,dx,dy) LTKK_MatCap2ndBlendMask_GRAD(uv,dx,dy)
#define LTKK_T_MatCap2ndBumpMap(uv) _MatCap2ndBumpMap.Sample(sampler_LTKKNormal,LTKKUVNormal(uv))
#define LTKK_L_MatCap2ndBumpMap(uv,lod) _MatCap2ndBumpMap.SampleLevel(sampler_LTKKNormal,LTKKUVNormal(uv), lod)
#define LTKK_G_MatCap2ndBumpMap(uv,dx,dy) _MatCap2ndBumpMap.SampleGrad(sampler_LTKKNormal,LTKKUVNormal(uv), dx, dy)
#define LTKK_T_MatCap2ndTex(uv) LTKK_MatCap2ndTex(uv)
#define LTKK_L_MatCap2ndTex(uv,lod) LTKK_MatCap2ndTex_LOD(uv,lod)
#define LTKK_G_MatCap2ndTex(uv,dx,dy) LTKK_MatCap2ndTex_GRAD(uv,dx,dy)
#define LTKK_T_MatCapBlendMask(uv) LTKK_MatCapBlendMask(uv)
#define LTKK_L_MatCapBlendMask(uv,lod) LTKK_MatCapBlendMask_LOD(uv,lod)
#define LTKK_G_MatCapBlendMask(uv,dx,dy) LTKK_MatCapBlendMask_GRAD(uv,dx,dy)
#define LTKK_T_MatCapBumpMap(uv) _MatCapBumpMap.Sample(sampler_LTKKNormal,LTKKUVNormal(uv))
#define LTKK_L_MatCapBumpMap(uv,lod) _MatCapBumpMap.SampleLevel(sampler_LTKKNormal,LTKKUVNormal(uv), lod)
#define LTKK_G_MatCapBumpMap(uv,dx,dy) _MatCapBumpMap.SampleGrad(sampler_LTKKNormal,LTKKUVNormal(uv), dx, dy)
#define LTKK_T_MatCapTex(uv) _MatCapTex.Sample(sampler_LTKKClamp,LTKKUVClamp(uv))
#define LTKK_L_MatCapTex(uv,lod) _MatCapTex.SampleLevel(sampler_LTKKClamp,LTKKUVClamp(uv), lod)
#define LTKK_G_MatCapTex(uv,dx,dy) _MatCapTex.SampleGrad(sampler_LTKKClamp,LTKKUVClamp(uv), dx, dy)
#define LTKK_T_MetallicGlossMap(uv) LTKK_MetallicGlossMap(uv)
#define LTKK_L_MetallicGlossMap(uv,lod) LTKK_MetallicGlossMap_LOD(uv,lod)
#define LTKK_G_MetallicGlossMap(uv,dx,dy) LTKK_MetallicGlossMap_GRAD(uv,dx,dy)
#define LTKK_T_NormalMap(uv) _NormalMap.Sample(sampler_LTKKNormal,LTKKUVNormal(uv))
#define LTKK_L_NormalMap(uv,lod) _NormalMap.SampleLevel(sampler_LTKKNormal,LTKKUVNormal(uv), lod)
#define LTKK_G_NormalMap(uv,dx,dy) _NormalMap.SampleGrad(sampler_LTKKNormal,LTKKUVNormal(uv), dx, dy)
#define LTKK_T_NormalMapDetail(uv) _NormalMapDetail.Sample(sampler_LTKKNormal,LTKKUVNormal(uv))
#define LTKK_L_NormalMapDetail(uv,lod) _NormalMapDetail.SampleLevel(sampler_LTKKNormal,LTKKUVNormal(uv), lod)
#define LTKK_G_NormalMapDetail(uv,dx,dy) _NormalMapDetail.SampleGrad(sampler_LTKKNormal,LTKKUVNormal(uv), dx, dy)
#define LTKK_T_OutlineTex(uv) _OutlineTex.Sample(sampler_LTKKRepeat,LTKKUVRepeat(uv))
#define LTKK_L_OutlineTex(uv,lod) _OutlineTex.SampleLevel(sampler_LTKKRepeat,LTKKUVRepeat(uv), lod)
#define LTKK_G_OutlineTex(uv,dx,dy) _OutlineTex.SampleGrad(sampler_LTKKRepeat,LTKKUVRepeat(uv), dx, dy)
#define LTKK_T_OutlineVectorTex(uv) _OutlineVectorTex.Sample(sampler_LTKKRepeat,LTKKUVRepeat(uv))
#define LTKK_L_OutlineVectorTex(uv,lod) _OutlineVectorTex.SampleLevel(sampler_LTKKRepeat,LTKKUVRepeat(uv), lod)
#define LTKK_G_OutlineVectorTex(uv,dx,dy) _OutlineVectorTex.SampleGrad(sampler_LTKKRepeat,LTKKUVRepeat(uv), dx, dy)
#define LTKK_T_OutlineWidthMask(uv) _OutlineWidthMask.Sample(sampler_LTKKClamp,LTKKUVClamp(uv))
#define LTKK_L_OutlineWidthMask(uv,lod) _OutlineWidthMask.SampleLevel(sampler_LTKKClamp,LTKKUVClamp(uv), lod)
#define LTKK_G_OutlineWidthMask(uv,dx,dy) _OutlineWidthMask.SampleGrad(sampler_LTKKClamp,LTKKUVClamp(uv), dx, dy)
#define LTKK_T_ParallaxMap(uv) LTKK_ParallaxMap(uv)
#define LTKK_L_ParallaxMap(uv,lod) LTKK_ParallaxMap_LOD(uv,lod)
#define LTKK_G_ParallaxMap(uv,dx,dy) LTKK_ParallaxMap_GRAD(uv,dx,dy)
#define LTKK_T_ReflectionColorTex(uv) LTKK_ReflectionColorTex(uv)
#define LTKK_L_ReflectionColorTex(uv,lod) LTKK_ReflectionColorTex_LOD(uv,lod)
#define LTKK_G_ReflectionColorTex(uv,dx,dy) LTKK_ReflectionColorTex_GRAD(uv,dx,dy)
#define LTKK_T_RimColorTex(uv) LTKK_RimColorTex(uv)
#define LTKK_L_RimColorTex(uv,lod) LTKK_RimColorTex_LOD(uv,lod)
#define LTKK_G_RimColorTex(uv,dx,dy) LTKK_RimColorTex_GRAD(uv,dx,dy)
#define LTKK_T_RimShadeMask(uv) LTKK_RimShadeMask(uv)
#define LTKK_L_RimShadeMask(uv,lod) LTKK_RimShadeMask_LOD(uv,lod)
#define LTKK_G_RimShadeMask(uv,dx,dy) LTKK_RimShadeMask_GRAD(uv,dx,dy)
#define LTKK_T_Shadow2ndColorTex(uv) LTKK_Shadow2ndColorTex(uv)
#define LTKK_L_Shadow2ndColorTex(uv,lod) LTKK_Shadow2ndColorTex_LOD(uv,lod)
#define LTKK_G_Shadow2ndColorTex(uv,dx,dy) LTKK_Shadow2ndColorTex_GRAD(uv,dx,dy)
#define LTKK_C_Shadow2ndColorTex(uv,lod) LTKK_Shadow2ndColorTex_LUT(uv)
#define LTKK_T_Shadow3rdColorTex(uv) LTKK_Shadow3rdColorTex(uv)
#define LTKK_L_Shadow3rdColorTex(uv,lod) LTKK_Shadow3rdColorTex_LOD(uv,lod)
#define LTKK_G_Shadow3rdColorTex(uv,dx,dy) LTKK_Shadow3rdColorTex_GRAD(uv,dx,dy)
#define LTKK_C_Shadow3rdColorTex(uv,lod) LTKK_Shadow3rdColorTex_LUT(uv)
#define LTKK_T_ShadowBlurMask(uv) LTKK_ShadowBlurMask(uv)
#define LTKK_L_ShadowBlurMask(uv,lod) LTKK_ShadowBlurMask_LOD(uv,lod)
#define LTKK_G_ShadowBlurMask(uv,dx,dy) LTKK_ShadowBlurMask_GRAD(uv,dx,dy)
#define LTKK_T_ShadowBorderMask(uv) _ShadowBorderMask.Sample(sampler_LTKKClamp,LTKKUVClamp(uv))
#define LTKK_L_ShadowBorderMask(uv,lod) _ShadowBorderMask.SampleLevel(sampler_LTKKClamp,LTKKUVClamp(uv), lod)
#define LTKK_G_ShadowBorderMask(uv,dx,dy) _ShadowBorderMask.SampleGrad(sampler_LTKKClamp,LTKKUVClamp(uv), dx, dy)
#define LTKK_T_ShadowColorTex(uv) LTKK_ShadowColorTex(uv)
#define LTKK_L_ShadowColorTex(uv,lod) LTKK_ShadowColorTex_LOD(uv,lod)
#define LTKK_G_ShadowColorTex(uv,dx,dy) LTKK_ShadowColorTex_GRAD(uv,dx,dy)
#define LTKK_C_ShadowColorTex(uv,lod) LTKK_ShadowColorTex_LUT(uv)
#define LTKK_T_ShadowStrengthMask(uv) _ShadowStrengthMask.Sample(sampler_LTKKClamp,LTKKUVClamp(uv))
#define LTKK_L_ShadowStrengthMask(uv,lod) _ShadowStrengthMask.SampleLevel(sampler_LTKKClamp,LTKKUVClamp(uv), lod)
#define LTKK_G_ShadowStrengthMask(uv,dx,dy) _ShadowStrengthMask.SampleGrad(sampler_LTKKClamp,LTKKUVClamp(uv), dx, dy)
#define LTKK_T_SmoothnessTex(uv) LTKK_SmoothnessTex(uv)
#define LTKK_L_SmoothnessTex(uv,lod) LTKK_SmoothnessTex_LOD(uv,lod)
#define LTKK_G_SmoothnessTex(uv,dx,dy) LTKK_SmoothnessTex_GRAD(uv,dx,dy)
#define LTKK_T_Texture2(uv) _Texture2.Sample(sampler_LTKKRepeat,LTKKUVRepeat(uv))
#define LTKK_L_Texture2(uv,lod) _Texture2.SampleLevel(sampler_LTKKRepeat,LTKKUVRepeat(uv), lod)
#define LTKK_G_Texture2(uv,dx,dy) _Texture2.SampleGrad(sampler_LTKKRepeat,LTKKUVRepeat(uv), dx, dy)
#define LTKK_T_Texture3(uv) _Texture3.Sample(sampler_LTKKNormal,LTKKUVNormal(uv))
#define LTKK_L_Texture3(uv,lod) _Texture3.SampleLevel(sampler_LTKKNormal,LTKKUVNormal(uv), lod)
#define LTKK_G_Texture3(uv,dx,dy) _Texture3.SampleGrad(sampler_LTKKNormal,LTKKUVNormal(uv), dx, dy)
#define LTKK_T_TriMask(uv) _TriMask.Sample(sampler_LTKKClamp,LTKKUVClamp(uv))
#define LTKK_L_TriMask(uv,lod) _TriMask.SampleLevel(sampler_LTKKClamp,LTKKUVClamp(uv), lod)
#define LTKK_G_TriMask(uv,dx,dy) _TriMask.SampleGrad(sampler_LTKKClamp,LTKKUVClamp(uv), dx, dy)
#define LTKK_T_liquidmask(uv) _liquidmask.Sample(sampler_LTKKClamp,LTKKUVClamp(uv))
#define LTKK_L_liquidmask(uv,lod) _liquidmask.SampleLevel(sampler_LTKKClamp,LTKKUVClamp(uv), lod)
#define LTKK_G_liquidmask(uv,dx,dy) _liquidmask.SampleGrad(sampler_LTKKClamp,LTKKUVClamp(uv), dx, dy)
#define LTKK_T_overtex1(uv) _overtex1.Sample(sampler_LTKKClamp,LTKKUVClamp(uv))
#define LTKK_L_overtex1(uv,lod) _overtex1.SampleLevel(sampler_LTKKClamp,LTKKUVClamp(uv), lod)
#define LTKK_G_overtex1(uv,dx,dy) _overtex1.SampleGrad(sampler_LTKKClamp,LTKKUVClamp(uv), dx, dy)
#define LTKK_T_overtex2(uv) _overtex2.Sample(sampler_LTKKClamp,LTKKUVClamp(uv))
#define LTKK_L_overtex2(uv,lod) _overtex2.SampleLevel(sampler_LTKKClamp,LTKKUVClamp(uv), lod)
#define LTKK_G_overtex2(uv,dx,dy) _overtex2.SampleGrad(sampler_LTKKClamp,LTKKUVClamp(uv), dx, dy)
#define LTKK_T_overtex3(uv) _overtex3.Sample(sampler_LTKKClamp,LTKKUVClamp(uv))
#define LTKK_L_overtex3(uv,lod) _overtex3.SampleLevel(sampler_LTKKClamp,LTKKUVClamp(uv), lod)
#define LTKK_G_overtex3(uv,dx,dy) _overtex3.SampleGrad(sampler_LTKKClamp,LTKKUVClamp(uv), dx, dy)
#elif defined(LTKK_SKIN)
#include "LTKKSampling.cginc"
float4 _LTKKIndex0;
float4 LTKK_Main2ndTex_GRAD(float2 uv,float2 dx,float2 dy){return LTKKRead(_LTKKIndex0.x,false,uv,dx,dy,false,0,float4(1,1,1,1));}
float4 LTKK_Main2ndTex(float2 uv){return LTKK_Main2ndTex_GRAD(uv,ddx(uv),ddy(uv));}
float4 LTKK_Main2ndTex_LOD(float2 uv,float lod){return LTKKRead(_LTKKIndex0.x,false,uv,0,0,true,lod,float4(1,1,1,1));}
float4 LTKK_Main3rdTex_GRAD(float2 uv,float2 dx,float2 dy){return LTKKRead(_LTKKIndex0.y,false,uv,dx,dy,false,0,float4(1,1,1,1));}
float4 LTKK_Main3rdTex(float2 uv){return LTKK_Main3rdTex_GRAD(uv,ddx(uv),ddy(uv));}
float4 LTKK_Main3rdTex_LOD(float2 uv,float lod){return LTKKRead(_LTKKIndex0.y,false,uv,0,0,true,lod,float4(1,1,1,1));}
float4 LTKK_Emission2ndMap_GRAD(float2 uv,float2 dx,float2 dy){return LTKKRead(_LTKKIndex0.z,false,uv,dx,dy,false,0,float4(1,1,1,1));}
float4 LTKK_Emission2ndMap(float2 uv){return LTKK_Emission2ndMap_GRAD(uv,ddx(uv),ddy(uv));}
float4 LTKK_Emission2ndMap_LOD(float2 uv,float lod){return LTKKRead(_LTKKIndex0.z,false,uv,0,0,true,lod,float4(1,1,1,1));}
float4 LTKK_BacklightColorTex_GRAD(float2 uv,float2 dx,float2 dy){return LTKKRead(_LTKKIndex0.w,false,uv,dx,dy,false,0,float4(1,1,1,1));}
float4 LTKK_BacklightColorTex(float2 uv){return LTKK_BacklightColorTex_GRAD(uv,ddx(uv),ddy(uv));}
float4 LTKK_BacklightColorTex_LOD(float2 uv,float lod){return LTKKRead(_LTKKIndex0.w,false,uv,0,0,true,lod,float4(1,1,1,1));}
float4 _LTKKIndex1;
float4 LTKK_ReflectionColorTex_GRAD(float2 uv,float2 dx,float2 dy){return LTKKRead(_LTKKIndex1.x,false,uv,dx,dy,false,0,float4(1,1,1,1));}
float4 LTKK_ReflectionColorTex(float2 uv){return LTKK_ReflectionColorTex_GRAD(uv,ddx(uv),ddy(uv));}
float4 LTKK_ReflectionColorTex_LOD(float2 uv,float lod){return LTKKRead(_LTKKIndex1.x,false,uv,0,0,true,lod,float4(1,1,1,1));}
float4 LTKK_RimColorTex_GRAD(float2 uv,float2 dx,float2 dy){return LTKKRead(_LTKKIndex1.y,false,uv,dx,dy,false,0,float4(1,1,1,1));}
float4 LTKK_RimColorTex(float2 uv){return LTKK_RimColorTex_GRAD(uv,ddx(uv),ddy(uv));}
float4 LTKK_RimColorTex_LOD(float2 uv,float lod){return LTKKRead(_LTKKIndex1.y,false,uv,0,0,true,lod,float4(1,1,1,1));}
float4 LTKK_GlitterColorTex_GRAD(float2 uv,float2 dx,float2 dy){return LTKKRead(_LTKKIndex1.z,false,uv,dx,dy,false,0,float4(1,1,1,1));}
float4 LTKK_GlitterColorTex(float2 uv){return LTKK_GlitterColorTex_GRAD(uv,ddx(uv),ddy(uv));}
float4 LTKK_GlitterColorTex_LOD(float2 uv,float lod){return LTKKRead(_LTKKIndex1.z,false,uv,0,0,true,lod,float4(1,1,1,1));}
float4 LTKK_ShadowColorTex_GRAD(float2 uv,float2 dx,float2 dy){return LTKKRead(_LTKKIndex1.w,false,uv,dx,dy,false,0,float4(0,0,0,0));}
float4 LTKK_ShadowColorTex(float2 uv){return LTKK_ShadowColorTex_GRAD(uv,ddx(uv),ddy(uv));}
float4 LTKK_ShadowColorTex_LOD(float2 uv,float lod){return LTKKRead(_LTKKIndex1.w,false,uv,0,0,true,lod,float4(0,0,0,0));}
float4 LTKK_ShadowColorTex_LUT(float2 uv){return LTKKShadowLut(_LTKKIndex1.w,uv);}
float4 _LTKKIndex2;
float4 LTKK_Shadow2ndColorTex_GRAD(float2 uv,float2 dx,float2 dy){return LTKKRead(_LTKKIndex2.x,false,uv,dx,dy,false,0,float4(0,0,0,0));}
float4 LTKK_Shadow2ndColorTex(float2 uv){return LTKK_Shadow2ndColorTex_GRAD(uv,ddx(uv),ddy(uv));}
float4 LTKK_Shadow2ndColorTex_LOD(float2 uv,float lod){return LTKKRead(_LTKKIndex2.x,false,uv,0,0,true,lod,float4(0,0,0,0));}
float4 LTKK_Shadow2ndColorTex_LUT(float2 uv){return LTKKShadowLut(_LTKKIndex2.x,uv);}
float4 LTKK_Shadow3rdColorTex_GRAD(float2 uv,float2 dx,float2 dy){return LTKKRead(_LTKKIndex2.y,false,uv,dx,dy,false,0,float4(0,0,0,0));}
float4 LTKK_Shadow3rdColorTex(float2 uv){return LTKK_Shadow3rdColorTex_GRAD(uv,ddx(uv),ddy(uv));}
float4 LTKK_Shadow3rdColorTex_LOD(float2 uv,float lod){return LTKKRead(_LTKKIndex2.y,false,uv,0,0,true,lod,float4(0,0,0,0));}
float4 LTKK_Shadow3rdColorTex_LUT(float2 uv){return LTKKShadowLut(_LTKKIndex2.y,uv);}
float4 LTKK_MainGradationTex_GRAD(float2 uv,float2 dx,float2 dy){return LTKKRead(_LTKKIndex2.z,true,uv,dx,dy,false,0,float4(1,1,1,1));}
float4 LTKK_MainGradationTex(float2 uv){return LTKK_MainGradationTex_GRAD(uv,ddx(uv),ddy(uv));}
float4 LTKK_MainGradationTex_LOD(float2 uv,float lod){return LTKKRead(_LTKKIndex2.z,true,uv,0,0,true,lod,float4(1,1,1,1));}
float4 LTKK_EmissionGradTex_GRAD(float2 uv,float2 dx,float2 dy){return LTKKRead(_LTKKIndex2.w,true,uv,dx,dy,false,0,float4(1,1,1,1));}
float4 LTKK_EmissionGradTex(float2 uv){return LTKK_EmissionGradTex_GRAD(uv,ddx(uv),ddy(uv));}
float4 LTKK_EmissionGradTex_LOD(float2 uv,float lod){return LTKKRead(_LTKKIndex2.w,true,uv,0,0,true,lod,float4(1,1,1,1));}
float4 _LTKKIndex3;
float4 LTKK_Emission2ndGradTex_GRAD(float2 uv,float2 dx,float2 dy){return LTKKRead(_LTKKIndex3.x,true,uv,dx,dy,false,0,float4(1,1,1,1));}
float4 LTKK_Emission2ndGradTex(float2 uv){return LTKK_Emission2ndGradTex_GRAD(uv,ddx(uv),ddy(uv));}
float4 LTKK_Emission2ndGradTex_LOD(float2 uv,float lod){return LTKKRead(_LTKKIndex3.x,true,uv,0,0,true,lod,float4(1,1,1,1));}
float4 LTKK_ShadowStrengthMask_GRAD(float2 uv,float2 dx,float2 dy){return LTKKRead(_LTKKIndex3.y,true,uv,dx,dy,false,0,float4(1,1,1,1));}
float4 LTKK_ShadowStrengthMask(float2 uv){return LTKK_ShadowStrengthMask_GRAD(uv,ddx(uv),ddy(uv));}
float4 LTKK_ShadowStrengthMask_LOD(float2 uv,float lod){return LTKKRead(_LTKKIndex3.y,true,uv,0,0,true,lod,float4(1,1,1,1));}
float4 LTKK_ShadowBorderMask_GRAD(float2 uv,float2 dx,float2 dy){return LTKKRead(_LTKKIndex3.z,true,uv,dx,dy,false,0,float4(1,1,1,1));}
float4 LTKK_ShadowBorderMask(float2 uv){return LTKK_ShadowBorderMask_GRAD(uv,ddx(uv),ddy(uv));}
float4 LTKK_ShadowBorderMask_LOD(float2 uv,float lod){return LTKKRead(_LTKKIndex3.z,true,uv,0,0,true,lod,float4(1,1,1,1));}
float4 LTKK_ShadowBlurMask_GRAD(float2 uv,float2 dx,float2 dy){return LTKKRead(_LTKKIndex3.w,true,uv,dx,dy,false,0,float4(1,1,1,1));}
float4 LTKK_ShadowBlurMask(float2 uv){return LTKK_ShadowBlurMask_GRAD(uv,ddx(uv),ddy(uv));}
float4 LTKK_ShadowBlurMask_LOD(float2 uv,float lod){return LTKKRead(_LTKKIndex3.w,true,uv,0,0,true,lod,float4(1,1,1,1));}
float4 _LTKKIndex4;
float4 LTKK_MatCapTex_GRAD(float2 uv,float2 dx,float2 dy){return LTKKRead(_LTKKIndex4.x,true,uv,dx,dy,false,0,float4(1,1,1,1));}
float4 LTKK_MatCapTex(float2 uv){return LTKK_MatCapTex_GRAD(uv,ddx(uv),ddy(uv));}
float4 LTKK_MatCapTex_LOD(float2 uv,float lod){return LTKKRead(_LTKKIndex4.x,true,uv,0,0,true,lod,float4(1,1,1,1));}
float4 LTKK_MatCap2ndTex_GRAD(float2 uv,float2 dx,float2 dy){return LTKKRead(_LTKKIndex4.y,true,uv,dx,dy,false,0,float4(1,1,1,1));}
float4 LTKK_MatCap2ndTex(float2 uv){return LTKK_MatCap2ndTex_GRAD(uv,ddx(uv),ddy(uv));}
float4 LTKK_MatCap2ndTex_LOD(float2 uv,float lod){return LTKKRead(_LTKKIndex4.y,true,uv,0,0,true,lod,float4(1,1,1,1));}
float4 LTKK_MatCapBlendMask_GRAD(float2 uv,float2 dx,float2 dy){return LTKKRead(_LTKKIndex4.z,true,uv,dx,dy,false,0,float4(1,1,1,1));}
float4 LTKK_MatCapBlendMask(float2 uv){return LTKK_MatCapBlendMask_GRAD(uv,ddx(uv),ddy(uv));}
float4 LTKK_MatCapBlendMask_LOD(float2 uv,float lod){return LTKKRead(_LTKKIndex4.z,true,uv,0,0,true,lod,float4(1,1,1,1));}
float4 LTKK_MatCap2ndBlendMask_GRAD(float2 uv,float2 dx,float2 dy){return LTKKRead(_LTKKIndex4.w,true,uv,dx,dy,false,0,float4(1,1,1,1));}
float4 LTKK_MatCap2ndBlendMask(float2 uv){return LTKK_MatCap2ndBlendMask_GRAD(uv,ddx(uv),ddy(uv));}
float4 LTKK_MatCap2ndBlendMask_LOD(float2 uv,float lod){return LTKKRead(_LTKKIndex4.w,true,uv,0,0,true,lod,float4(1,1,1,1));}
float4 _LTKKIndex5;
float4 LTKK_GlitterShapeTex_GRAD(float2 uv,float2 dx,float2 dy){return LTKKRead(_LTKKIndex5.x,true,uv,dx,dy,false,0,float4(1,1,1,1));}
float4 LTKK_GlitterShapeTex(float2 uv){return LTKK_GlitterShapeTex_GRAD(uv,ddx(uv),ddy(uv));}
float4 LTKK_GlitterShapeTex_LOD(float2 uv,float lod){return LTKKRead(_LTKKIndex5.x,true,uv,0,0,true,lod,float4(1,1,1,1));}
float4 LTKK_EmissionBlendMask_GRAD(float2 uv,float2 dx,float2 dy){return LTKKRead(_LTKKIndex5.y,true,uv,dx,dy,false,0,float4(1,1,1,1));}
float4 LTKK_EmissionBlendMask(float2 uv){return LTKK_EmissionBlendMask_GRAD(uv,ddx(uv),ddy(uv));}
float4 LTKK_EmissionBlendMask_LOD(float2 uv,float lod){return LTKKRead(_LTKKIndex5.y,true,uv,0,0,true,lod,float4(1,1,1,1));}
float4 LTKK_Emission2ndBlendMask_GRAD(float2 uv,float2 dx,float2 dy){return LTKKRead(_LTKKIndex5.z,true,uv,dx,dy,false,0,float4(1,1,1,1));}
float4 LTKK_Emission2ndBlendMask(float2 uv){return LTKK_Emission2ndBlendMask_GRAD(uv,ddx(uv),ddy(uv));}
float4 LTKK_Emission2ndBlendMask_LOD(float2 uv,float lod){return LTKKRead(_LTKKIndex5.z,true,uv,0,0,true,lod,float4(1,1,1,1));}
float4 LTKK_MainColorAdjustMask_GRAD(float2 uv,float2 dx,float2 dy){return LTKKMask(LTKKRead(_LTKKIndex5.w,true,uv,dx,dy,false,0,float4(1,1,1,1)),_LTKKIndex5.w);}
float4 LTKK_MainColorAdjustMask(float2 uv){return LTKK_MainColorAdjustMask_GRAD(uv,ddx(uv),ddy(uv));}
float4 LTKK_MainColorAdjustMask_LOD(float2 uv,float lod){return LTKKMask(LTKKRead(_LTKKIndex5.w,true,uv,0,0,true,lod,float4(1,1,1,1)),_LTKKIndex5.w);}
float4 _LTKKIndex6;
float4 LTKK_Main2ndBlendMask_GRAD(float2 uv,float2 dx,float2 dy){return LTKKMask(LTKKRead(_LTKKIndex6.x,true,uv,dx,dy,false,0,float4(1,1,1,1)),_LTKKIndex6.x);}
float4 LTKK_Main2ndBlendMask(float2 uv){return LTKK_Main2ndBlendMask_GRAD(uv,ddx(uv),ddy(uv));}
float4 LTKK_Main2ndBlendMask_LOD(float2 uv,float lod){return LTKKMask(LTKKRead(_LTKKIndex6.x,true,uv,0,0,true,lod,float4(1,1,1,1)),_LTKKIndex6.x);}
float4 LTKK_Main3rdBlendMask_GRAD(float2 uv,float2 dx,float2 dy){return LTKKMask(LTKKRead(_LTKKIndex6.y,true,uv,dx,dy,false,0,float4(1,1,1,1)),_LTKKIndex6.y);}
float4 LTKK_Main3rdBlendMask(float2 uv){return LTKK_Main3rdBlendMask_GRAD(uv,ddx(uv),ddy(uv));}
float4 LTKK_Main3rdBlendMask_LOD(float2 uv,float lod){return LTKKMask(LTKKRead(_LTKKIndex6.y,true,uv,0,0,true,lod,float4(1,1,1,1)),_LTKKIndex6.y);}
float4 LTKK_Main2ndDissolveMask_GRAD(float2 uv,float2 dx,float2 dy){return LTKKMask(LTKKRead(_LTKKIndex6.z,true,uv,dx,dy,false,0,float4(1,1,1,1)),_LTKKIndex6.z);}
float4 LTKK_Main2ndDissolveMask(float2 uv){return LTKK_Main2ndDissolveMask_GRAD(uv,ddx(uv),ddy(uv));}
float4 LTKK_Main2ndDissolveMask_LOD(float2 uv,float lod){return LTKKMask(LTKKRead(_LTKKIndex6.z,true,uv,0,0,true,lod,float4(1,1,1,1)),_LTKKIndex6.z);}
float4 LTKK_Main3rdDissolveMask_GRAD(float2 uv,float2 dx,float2 dy){return LTKKMask(LTKKRead(_LTKKIndex6.w,true,uv,dx,dy,false,0,float4(1,1,1,1)),_LTKKIndex6.w);}
float4 LTKK_Main3rdDissolveMask(float2 uv){return LTKK_Main3rdDissolveMask_GRAD(uv,ddx(uv),ddy(uv));}
float4 LTKK_Main3rdDissolveMask_LOD(float2 uv,float lod){return LTKKMask(LTKKRead(_LTKKIndex6.w,true,uv,0,0,true,lod,float4(1,1,1,1)),_LTKKIndex6.w);}
float4 _LTKKIndex7;
float4 LTKK_RimShadeMask_GRAD(float2 uv,float2 dx,float2 dy){return LTKKMask(LTKKRead(_LTKKIndex7.x,true,uv,dx,dy,false,0,float4(1,1,1,1)),_LTKKIndex7.x);}
float4 LTKK_RimShadeMask(float2 uv){return LTKK_RimShadeMask_GRAD(uv,ddx(uv),ddy(uv));}
float4 LTKK_RimShadeMask_LOD(float2 uv,float lod){return LTKKMask(LTKKRead(_LTKKIndex7.x,true,uv,0,0,true,lod,float4(1,1,1,1)),_LTKKIndex7.x);}
float4 LTKK_AnisotropyScaleMask_GRAD(float2 uv,float2 dx,float2 dy){return LTKKMask(LTKKRead(_LTKKIndex7.y,true,uv,dx,dy,false,0,float4(1,1,1,1)),_LTKKIndex7.y);}
float4 LTKK_AnisotropyScaleMask(float2 uv){return LTKK_AnisotropyScaleMask_GRAD(uv,ddx(uv),ddy(uv));}
float4 LTKK_AnisotropyScaleMask_LOD(float2 uv,float lod){return LTKKMask(LTKKRead(_LTKKIndex7.y,true,uv,0,0,true,lod,float4(1,1,1,1)),_LTKKIndex7.y);}
float4 LTKK_AnisotropyShiftNoiseMask_GRAD(float2 uv,float2 dx,float2 dy){return LTKKMask(LTKKRead(_LTKKIndex7.z,false,uv,dx,dy,false,0,float4(1,1,1,1)),_LTKKIndex7.z);}
float4 LTKK_AnisotropyShiftNoiseMask(float2 uv){return LTKK_AnisotropyShiftNoiseMask_GRAD(uv,ddx(uv),ddy(uv));}
float4 LTKK_AnisotropyShiftNoiseMask_LOD(float2 uv,float lod){return LTKKMask(LTKKRead(_LTKKIndex7.z,false,uv,0,0,true,lod,float4(1,1,1,1)),_LTKKIndex7.z);}
float4 LTKK_SmoothnessTex_GRAD(float2 uv,float2 dx,float2 dy){return LTKKMask(LTKKRead(_LTKKIndex7.w,false,uv,dx,dy,false,0,float4(1,1,1,1)),_LTKKIndex7.w);}
float4 LTKK_SmoothnessTex(float2 uv){return LTKK_SmoothnessTex_GRAD(uv,ddx(uv),ddy(uv));}
float4 LTKK_SmoothnessTex_LOD(float2 uv,float lod){return LTKKMask(LTKKRead(_LTKKIndex7.w,false,uv,0,0,true,lod,float4(1,1,1,1)),_LTKKIndex7.w);}
float4 _LTKKIndex8;
float4 LTKK_MetallicGlossMap_GRAD(float2 uv,float2 dx,float2 dy){return LTKKMask(LTKKRead(_LTKKIndex8.x,false,uv,dx,dy,false,0,float4(1,1,1,1)),_LTKKIndex8.x);}
float4 LTKK_MetallicGlossMap(float2 uv){return LTKK_MetallicGlossMap_GRAD(uv,ddx(uv),ddy(uv));}
float4 LTKK_MetallicGlossMap_LOD(float2 uv,float lod){return LTKKMask(LTKKRead(_LTKKIndex8.x,false,uv,0,0,true,lod,float4(1,1,1,1)),_LTKKIndex8.x);}
float4 LTKK_ParallaxMap_GRAD(float2 uv,float2 dx,float2 dy){return LTKKMask(LTKKRead(_LTKKIndex8.y,false,uv,dx,dy,false,0,float4(0.21223,0.21223,0.21223,0.49804)),_LTKKIndex8.y);}
float4 LTKK_ParallaxMap(float2 uv){return LTKK_ParallaxMap_GRAD(uv,ddx(uv),ddy(uv));}
float4 LTKK_ParallaxMap_LOD(float2 uv,float lod){return LTKKMask(LTKKRead(_LTKKIndex8.y,false,uv,0,0,true,lod,float4(0.21223,0.21223,0.21223,0.49804)),_LTKKIndex8.y);}
float4 LTKK_Main2ndDissolveNoiseMask_GRAD(float2 uv,float2 dx,float2 dy){return LTKKMask(LTKKRead(_LTKKIndex8.z,false,uv,dx,dy,false,0,float4(0.21223,0.21223,0.21223,0.49804)),_LTKKIndex8.z);}
float4 LTKK_Main2ndDissolveNoiseMask(float2 uv){return LTKK_Main2ndDissolveNoiseMask_GRAD(uv,ddx(uv),ddy(uv));}
float4 LTKK_Main2ndDissolveNoiseMask_LOD(float2 uv,float lod){return LTKKMask(LTKKRead(_LTKKIndex8.z,false,uv,0,0,true,lod,float4(0.21223,0.21223,0.21223,0.49804)),_LTKKIndex8.z);}
float4 LTKK_Main3rdDissolveNoiseMask_GRAD(float2 uv,float2 dx,float2 dy){return LTKKMask(LTKKRead(_LTKKIndex8.w,false,uv,dx,dy,false,0,float4(0.21223,0.21223,0.21223,0.49804)),_LTKKIndex8.w);}
float4 LTKK_Main3rdDissolveNoiseMask(float2 uv){return LTKK_Main3rdDissolveNoiseMask_GRAD(uv,ddx(uv),ddy(uv));}
float4 LTKK_Main3rdDissolveNoiseMask_LOD(float2 uv,float lod){return LTKKMask(LTKKRead(_LTKKIndex8.w,false,uv,0,0,true,lod,float4(0.21223,0.21223,0.21223,0.49804)),_LTKKIndex8.w);}
float4 _LTKKIndex9;
float4 LTKK_DissolveMask_GRAD(float2 uv,float2 dx,float2 dy){return LTKKMask(LTKKRead(_LTKKIndex9.x,true,uv,dx,dy,false,0,float4(1,1,1,1)),_LTKKIndex9.x);}
float4 LTKK_DissolveMask(float2 uv){return LTKK_DissolveMask_GRAD(uv,ddx(uv),ddy(uv));}
float4 LTKK_DissolveMask_LOD(float2 uv,float lod){return LTKKMask(LTKKRead(_LTKKIndex9.x,true,uv,0,0,true,lod,float4(1,1,1,1)),_LTKKIndex9.x);}
float4 LTKK_DissolveNoiseMask_GRAD(float2 uv,float2 dx,float2 dy){return LTKKMask(LTKKRead(_LTKKIndex9.y,false,uv,dx,dy,false,0,float4(0.21223,0.21223,0.21223,0.49804)),_LTKKIndex9.y);}
float4 LTKK_DissolveNoiseMask(float2 uv){return LTKK_DissolveNoiseMask_GRAD(uv,ddx(uv),ddy(uv));}
float4 LTKK_DissolveNoiseMask_LOD(float2 uv,float lod){return LTKKMask(LTKKRead(_LTKKIndex9.y,false,uv,0,0,true,lod,float4(0.21223,0.21223,0.21223,0.49804)),_LTKKIndex9.y);}
float4 LTKK_KKSFaceGradeMap_GRAD(float2 uv,float2 dx,float2 dy){return LTKKMask(LTKKRead(_LTKKIndex9.z,true,uv,dx,dy,false,0,float4(0.21223,0.21223,0.21223,0.49804)),_LTKKIndex9.z);}
float4 LTKK_KKSFaceGradeMap(float2 uv){return LTKK_KKSFaceGradeMap_GRAD(uv,ddx(uv),ddy(uv));}
float4 LTKK_KKSFaceGradeMap_LOD(float2 uv,float lod){return LTKKMask(LTKKRead(_LTKKIndex9.z,true,uv,0,0,true,lod,float4(0.21223,0.21223,0.21223,0.49804)),_LTKKIndex9.z);}
float4 LTKK_EmissionMask_GRAD(float2 uv,float2 dx,float2 dy){return LTKKRead(_LTKKIndex9.w,true,uv,dx,dy,false,0,float4(0,0,0,0));}
float4 LTKK_EmissionMask(float2 uv){return LTKK_EmissionMask_GRAD(uv,ddx(uv),ddy(uv));}
float4 LTKK_EmissionMask_LOD(float2 uv,float lod){return LTKKRead(_LTKKIndex9.w,true,uv,0,0,true,lod,float4(0,0,0,0));}
float4 _LTKKIndex10;
float4 LTKK_LiquidPatternTex_GRAD(float2 uv,float2 dx,float2 dy){return LTKKRead(_LTKKIndex10.x,false,uv,dx,dy,false,0,float4(0,0,0,0));}
float4 LTKK_LiquidPatternTex(float2 uv){return LTKK_LiquidPatternTex_GRAD(uv,ddx(uv),ddy(uv));}
float4 LTKK_LiquidPatternTex_LOD(float2 uv,float lod){return LTKKRead(_LTKKIndex10.x,false,uv,0,0,true,lod,float4(0,0,0,0));}
#define LTKK_T_AlphaMask(uv) _AlphaMask.Sample(sampler_LTKKClamp,LTKKUVClamp(uv))
#define LTKK_L_AlphaMask(uv,lod) _AlphaMask.SampleLevel(sampler_LTKKClamp,LTKKUVClamp(uv), lod)
#define LTKK_G_AlphaMask(uv,dx,dy) _AlphaMask.SampleGrad(sampler_LTKKClamp,LTKKUVClamp(uv), dx, dy)
#define LTKK_T_AnisotropyScaleMask(uv) LTKK_AnisotropyScaleMask(uv)
#define LTKK_L_AnisotropyScaleMask(uv,lod) LTKK_AnisotropyScaleMask_LOD(uv,lod)
#define LTKK_G_AnisotropyScaleMask(uv,dx,dy) LTKK_AnisotropyScaleMask_GRAD(uv,dx,dy)
#define LTKK_T_AnisotropyShiftNoiseMask(uv) LTKK_AnisotropyShiftNoiseMask(uv)
#define LTKK_L_AnisotropyShiftNoiseMask(uv,lod) LTKK_AnisotropyShiftNoiseMask_LOD(uv,lod)
#define LTKK_G_AnisotropyShiftNoiseMask(uv,dx,dy) LTKK_AnisotropyShiftNoiseMask_GRAD(uv,dx,dy)
#define LTKK_T_AnisotropyTangentMap(uv) _AnisotropyTangentMap.Sample(sampler_LTKKRepeat,LTKKUVRepeat(uv))
#define LTKK_L_AnisotropyTangentMap(uv,lod) _AnisotropyTangentMap.SampleLevel(sampler_LTKKRepeat,LTKKUVRepeat(uv), lod)
#define LTKK_G_AnisotropyTangentMap(uv,dx,dy) _AnisotropyTangentMap.SampleGrad(sampler_LTKKRepeat,LTKKUVRepeat(uv), dx, dy)
#define LTKK_T_BacklightColorTex(uv) LTKK_BacklightColorTex(uv)
#define LTKK_L_BacklightColorTex(uv,lod) LTKK_BacklightColorTex_LOD(uv,lod)
#define LTKK_G_BacklightColorTex(uv,dx,dy) LTKK_BacklightColorTex_GRAD(uv,dx,dy)
#define LTKK_T_BaseNormalMap(uv) _BaseNormalMap.Sample(sampler_LTKKNormal,LTKKUVNormal(uv))
#define LTKK_L_BaseNormalMap(uv,lod) _BaseNormalMap.SampleLevel(sampler_LTKKNormal,LTKKUVNormal(uv), lod)
#define LTKK_G_BaseNormalMap(uv,dx,dy) _BaseNormalMap.SampleGrad(sampler_LTKKNormal,LTKKUVNormal(uv), dx, dy)
#define LTKK_T_Bump2ndMap(uv) _Bump2ndMap.Sample(sampler_LTKKNormal,LTKKUVNormal(uv))
#define LTKK_L_Bump2ndMap(uv,lod) _Bump2ndMap.SampleLevel(sampler_LTKKNormal,LTKKUVNormal(uv), lod)
#define LTKK_G_Bump2ndMap(uv,dx,dy) _Bump2ndMap.SampleGrad(sampler_LTKKNormal,LTKKUVNormal(uv), dx, dy)
#define LTKK_T_Bump2ndScaleMask(uv) _Bump2ndScaleMask.Sample(sampler_LTKKClamp,LTKKUVClamp(uv))
#define LTKK_L_Bump2ndScaleMask(uv,lod) _Bump2ndScaleMask.SampleLevel(sampler_LTKKClamp,LTKKUVClamp(uv), lod)
#define LTKK_G_Bump2ndScaleMask(uv,dx,dy) _Bump2ndScaleMask.SampleGrad(sampler_LTKKClamp,LTKKUVClamp(uv), dx, dy)
#define LTKK_T_BumpMap(uv) _BumpMap.Sample(sampler_LTKKNormal,LTKKUVNormal(uv))
#define LTKK_L_BumpMap(uv,lod) _BumpMap.SampleLevel(sampler_LTKKNormal,LTKKUVNormal(uv), lod)
#define LTKK_G_BumpMap(uv,dx,dy) _BumpMap.SampleGrad(sampler_LTKKNormal,LTKKUVNormal(uv), dx, dy)
#define LTKK_T_ColMask(uv) _ColMask.Sample(sampler_LTKKClamp,LTKKUVClamp(uv))
#define LTKK_L_ColMask(uv,lod) _ColMask.SampleLevel(sampler_LTKKClamp,LTKKUVClamp(uv), lod)
#define LTKK_G_ColMask(uv,dx,dy) _ColMask.SampleGrad(sampler_LTKKClamp,LTKKUVClamp(uv), dx, dy)
#define LTKK_T_DetailMask(uv) _DetailMask.Sample(sampler_LTKKClamp,LTKKUVClamp(uv))
#define LTKK_L_DetailMask(uv,lod) _DetailMask.SampleLevel(sampler_LTKKClamp,LTKKUVClamp(uv), lod)
#define LTKK_G_DetailMask(uv,dx,dy) _DetailMask.SampleGrad(sampler_LTKKClamp,LTKKUVClamp(uv), dx, dy)
#define LTKK_T_DissolveMask(uv) LTKK_DissolveMask(uv)
#define LTKK_L_DissolveMask(uv,lod) LTKK_DissolveMask_LOD(uv,lod)
#define LTKK_G_DissolveMask(uv,dx,dy) LTKK_DissolveMask_GRAD(uv,dx,dy)
#define LTKK_T_DissolveNoiseMask(uv) LTKK_DissolveNoiseMask(uv)
#define LTKK_L_DissolveNoiseMask(uv,lod) LTKK_DissolveNoiseMask_LOD(uv,lod)
#define LTKK_G_DissolveNoiseMask(uv,dx,dy) LTKK_DissolveNoiseMask_GRAD(uv,dx,dy)
#define LTKK_T_DitherTex(uv) _DitherTex.Sample(sampler_LTKKRepeat,LTKKUVRepeat(uv))
#define LTKK_L_DitherTex(uv,lod) _DitherTex.SampleLevel(sampler_LTKKRepeat,LTKKUVRepeat(uv), lod)
#define LTKK_G_DitherTex(uv,dx,dy) _DitherTex.SampleGrad(sampler_LTKKRepeat,LTKKUVRepeat(uv), dx, dy)
#define LTKK_T_Emission2ndBlendMask(uv) LTKK_Emission2ndBlendMask(uv)
#define LTKK_L_Emission2ndBlendMask(uv,lod) LTKK_Emission2ndBlendMask_LOD(uv,lod)
#define LTKK_G_Emission2ndBlendMask(uv,dx,dy) LTKK_Emission2ndBlendMask_GRAD(uv,dx,dy)
#define LTKK_T_Emission2ndGradTex(uv) LTKK_Emission2ndGradTex(uv)
#define LTKK_L_Emission2ndGradTex(uv,lod) LTKK_Emission2ndGradTex_LOD(uv,lod)
#define LTKK_G_Emission2ndGradTex(uv,dx,dy) LTKK_Emission2ndGradTex_GRAD(uv,dx,dy)
#define LTKK_T_Emission2ndMap(uv) LTKK_Emission2ndMap(uv)
#define LTKK_L_Emission2ndMap(uv,lod) LTKK_Emission2ndMap_LOD(uv,lod)
#define LTKK_G_Emission2ndMap(uv,dx,dy) LTKK_Emission2ndMap_GRAD(uv,dx,dy)
#define LTKK_T_EmissionBlendMask(uv) LTKK_EmissionBlendMask(uv)
#define LTKK_L_EmissionBlendMask(uv,lod) LTKK_EmissionBlendMask_LOD(uv,lod)
#define LTKK_G_EmissionBlendMask(uv,dx,dy) LTKK_EmissionBlendMask_GRAD(uv,dx,dy)
#define LTKK_T_EmissionGradTex(uv) LTKK_EmissionGradTex(uv)
#define LTKK_L_EmissionGradTex(uv,lod) LTKK_EmissionGradTex_LOD(uv,lod)
#define LTKK_G_EmissionGradTex(uv,dx,dy) LTKK_EmissionGradTex_GRAD(uv,dx,dy)
#define LTKK_T_EmissionMap(uv) _EmissionMap.Sample(sampler_LTKKRepeat,LTKKUVRepeat(uv))
#define LTKK_L_EmissionMap(uv,lod) _EmissionMap.SampleLevel(sampler_LTKKRepeat,LTKKUVRepeat(uv), lod)
#define LTKK_G_EmissionMap(uv,dx,dy) _EmissionMap.SampleGrad(sampler_LTKKRepeat,LTKKUVRepeat(uv), dx, dy)
#define LTKK_T_EmissionMask(uv) LTKK_EmissionMask(uv)
#define LTKK_L_EmissionMask(uv,lod) LTKK_EmissionMask_LOD(uv,lod)
#define LTKK_G_EmissionMask(uv,dx,dy) LTKK_EmissionMask_GRAD(uv,dx,dy)
#define LTKK_T_FurLengthMask(uv) _FurLengthMask.Sample(sampler_LTKKClamp,LTKKUVClamp(uv))
#define LTKK_L_FurLengthMask(uv,lod) _FurLengthMask.SampleLevel(sampler_LTKKClamp,LTKKUVClamp(uv), lod)
#define LTKK_G_FurLengthMask(uv,dx,dy) _FurLengthMask.SampleGrad(sampler_LTKKClamp,LTKKUVClamp(uv), dx, dy)
#define LTKK_T_FurMask(uv) _FurMask.Sample(sampler_LTKKClamp,LTKKUVClamp(uv))
#define LTKK_L_FurMask(uv,lod) _FurMask.SampleLevel(sampler_LTKKClamp,LTKKUVClamp(uv), lod)
#define LTKK_G_FurMask(uv,dx,dy) _FurMask.SampleGrad(sampler_LTKKClamp,LTKKUVClamp(uv), dx, dy)
#define LTKK_T_FurNoiseMask(uv) _FurNoiseMask.Sample(sampler_LTKKRepeat,LTKKUVRepeat(uv))
#define LTKK_L_FurNoiseMask(uv,lod) _FurNoiseMask.SampleLevel(sampler_LTKKRepeat,LTKKUVRepeat(uv), lod)
#define LTKK_G_FurNoiseMask(uv,dx,dy) _FurNoiseMask.SampleGrad(sampler_LTKKRepeat,LTKKUVRepeat(uv), dx, dy)
#define LTKK_T_FurVectorTex(uv) _FurVectorTex.Sample(sampler_LTKKRepeat,LTKKUVRepeat(uv))
#define LTKK_L_FurVectorTex(uv,lod) _FurVectorTex.SampleLevel(sampler_LTKKRepeat,LTKKUVRepeat(uv), lod)
#define LTKK_G_FurVectorTex(uv,dx,dy) _FurVectorTex.SampleGrad(sampler_LTKKRepeat,LTKKUVRepeat(uv), dx, dy)
#define LTKK_T_GlitterColorTex(uv) LTKK_GlitterColorTex(uv)
#define LTKK_L_GlitterColorTex(uv,lod) LTKK_GlitterColorTex_LOD(uv,lod)
#define LTKK_G_GlitterColorTex(uv,dx,dy) LTKK_GlitterColorTex_GRAD(uv,dx,dy)
#define LTKK_T_GlitterShapeTex(uv) LTKK_GlitterShapeTex(uv)
#define LTKK_L_GlitterShapeTex(uv,lod) LTKK_GlitterShapeTex_LOD(uv,lod)
#define LTKK_G_GlitterShapeTex(uv,dx,dy) LTKK_GlitterShapeTex_GRAD(uv,dx,dy)
#define LTKK_T_KKSFaceGradeMap(uv) LTKK_KKSFaceGradeMap(uv)
#define LTKK_L_KKSFaceGradeMap(uv,lod) LTKK_KKSFaceGradeMap_LOD(uv,lod)
#define LTKK_G_KKSFaceGradeMap(uv,dx,dy) LTKK_KKSFaceGradeMap_GRAD(uv,dx,dy)
#define LTKK_T_LiquidNormalMap(uv) _LiquidNormalMap.Sample(sampler_LTKKNormal,LTKKUVNormal(uv))
#define LTKK_L_LiquidNormalMap(uv,lod) _LiquidNormalMap.SampleLevel(sampler_LTKKNormal,LTKKUVNormal(uv), lod)
#define LTKK_G_LiquidNormalMap(uv,dx,dy) _LiquidNormalMap.SampleGrad(sampler_LTKKNormal,LTKKUVNormal(uv), dx, dy)
#define LTKK_T_LiquidPatternTex(uv) LTKK_LiquidPatternTex(uv)
#define LTKK_L_LiquidPatternTex(uv,lod) LTKK_LiquidPatternTex_LOD(uv,lod)
#define LTKK_G_LiquidPatternTex(uv,dx,dy) LTKK_LiquidPatternTex_GRAD(uv,dx,dy)
#define LTKK_T_Main2ndBlendMask(uv) LTKK_Main2ndBlendMask(uv)
#define LTKK_L_Main2ndBlendMask(uv,lod) LTKK_Main2ndBlendMask_LOD(uv,lod)
#define LTKK_G_Main2ndBlendMask(uv,dx,dy) LTKK_Main2ndBlendMask_GRAD(uv,dx,dy)
#define LTKK_T_Main2ndDissolveMask(uv) LTKK_Main2ndDissolveMask(uv)
#define LTKK_L_Main2ndDissolveMask(uv,lod) LTKK_Main2ndDissolveMask_LOD(uv,lod)
#define LTKK_G_Main2ndDissolveMask(uv,dx,dy) LTKK_Main2ndDissolveMask_GRAD(uv,dx,dy)
#define LTKK_T_Main2ndDissolveNoiseMask(uv) LTKK_Main2ndDissolveNoiseMask(uv)
#define LTKK_L_Main2ndDissolveNoiseMask(uv,lod) LTKK_Main2ndDissolveNoiseMask_LOD(uv,lod)
#define LTKK_G_Main2ndDissolveNoiseMask(uv,dx,dy) LTKK_Main2ndDissolveNoiseMask_GRAD(uv,dx,dy)
#define LTKK_T_Main2ndTex(uv) LTKK_Main2ndTex(uv)
#define LTKK_L_Main2ndTex(uv,lod) LTKK_Main2ndTex_LOD(uv,lod)
#define LTKK_G_Main2ndTex(uv,dx,dy) LTKK_Main2ndTex_GRAD(uv,dx,dy)
#define LTKK_T_Main3rdBlendMask(uv) LTKK_Main3rdBlendMask(uv)
#define LTKK_L_Main3rdBlendMask(uv,lod) LTKK_Main3rdBlendMask_LOD(uv,lod)
#define LTKK_G_Main3rdBlendMask(uv,dx,dy) LTKK_Main3rdBlendMask_GRAD(uv,dx,dy)
#define LTKK_T_Main3rdDissolveMask(uv) LTKK_Main3rdDissolveMask(uv)
#define LTKK_L_Main3rdDissolveMask(uv,lod) LTKK_Main3rdDissolveMask_LOD(uv,lod)
#define LTKK_G_Main3rdDissolveMask(uv,dx,dy) LTKK_Main3rdDissolveMask_GRAD(uv,dx,dy)
#define LTKK_T_Main3rdDissolveNoiseMask(uv) LTKK_Main3rdDissolveNoiseMask(uv)
#define LTKK_L_Main3rdDissolveNoiseMask(uv,lod) LTKK_Main3rdDissolveNoiseMask_LOD(uv,lod)
#define LTKK_G_Main3rdDissolveNoiseMask(uv,dx,dy) LTKK_Main3rdDissolveNoiseMask_GRAD(uv,dx,dy)
#define LTKK_T_Main3rdTex(uv) LTKK_Main3rdTex(uv)
#define LTKK_L_Main3rdTex(uv,lod) LTKK_Main3rdTex_LOD(uv,lod)
#define LTKK_G_Main3rdTex(uv,dx,dy) LTKK_Main3rdTex_GRAD(uv,dx,dy)
#define LTKK_T_MainColorAdjustMask(uv) LTKK_MainColorAdjustMask(uv)
#define LTKK_L_MainColorAdjustMask(uv,lod) LTKK_MainColorAdjustMask_LOD(uv,lod)
#define LTKK_G_MainColorAdjustMask(uv,dx,dy) LTKK_MainColorAdjustMask_GRAD(uv,dx,dy)
#define LTKK_T_MainGradationTex(uv) LTKK_MainGradationTex(uv)
#define LTKK_L_MainGradationTex(uv,lod) LTKK_MainGradationTex_LOD(uv,lod)
#define LTKK_G_MainGradationTex(uv,dx,dy) LTKK_MainGradationTex_GRAD(uv,dx,dy)
#define LTKK_T_MainTex(uv) _MainTex.Sample(sampler_LTKKRepeat,LTKKUVRepeat(uv))
#define LTKK_L_MainTex(uv,lod) _MainTex.SampleLevel(sampler_LTKKRepeat,LTKKUVRepeat(uv), lod)
#define LTKK_G_MainTex(uv,dx,dy) _MainTex.SampleGrad(sampler_LTKKRepeat,LTKKUVRepeat(uv), dx, dy)
#define LTKK_T_MatCap2ndBlendMask(uv) LTKK_MatCap2ndBlendMask(uv)
#define LTKK_L_MatCap2ndBlendMask(uv,lod) LTKK_MatCap2ndBlendMask_LOD(uv,lod)
#define LTKK_G_MatCap2ndBlendMask(uv,dx,dy) LTKK_MatCap2ndBlendMask_GRAD(uv,dx,dy)
#define LTKK_T_MatCap2ndBumpMap(uv) _MatCap2ndBumpMap.Sample(sampler_LTKKNormal,LTKKUVNormal(uv))
#define LTKK_L_MatCap2ndBumpMap(uv,lod) _MatCap2ndBumpMap.SampleLevel(sampler_LTKKNormal,LTKKUVNormal(uv), lod)
#define LTKK_G_MatCap2ndBumpMap(uv,dx,dy) _MatCap2ndBumpMap.SampleGrad(sampler_LTKKNormal,LTKKUVNormal(uv), dx, dy)
#define LTKK_T_MatCap2ndTex(uv) LTKK_MatCap2ndTex(uv)
#define LTKK_L_MatCap2ndTex(uv,lod) LTKK_MatCap2ndTex_LOD(uv,lod)
#define LTKK_G_MatCap2ndTex(uv,dx,dy) LTKK_MatCap2ndTex_GRAD(uv,dx,dy)
#define LTKK_T_MatCapBlendMask(uv) LTKK_MatCapBlendMask(uv)
#define LTKK_L_MatCapBlendMask(uv,lod) LTKK_MatCapBlendMask_LOD(uv,lod)
#define LTKK_G_MatCapBlendMask(uv,dx,dy) LTKK_MatCapBlendMask_GRAD(uv,dx,dy)
#define LTKK_T_MatCapBumpMap(uv) _MatCapBumpMap.Sample(sampler_LTKKNormal,LTKKUVNormal(uv))
#define LTKK_L_MatCapBumpMap(uv,lod) _MatCapBumpMap.SampleLevel(sampler_LTKKNormal,LTKKUVNormal(uv), lod)
#define LTKK_G_MatCapBumpMap(uv,dx,dy) _MatCapBumpMap.SampleGrad(sampler_LTKKNormal,LTKKUVNormal(uv), dx, dy)
#define LTKK_T_MatCapTex(uv) LTKK_MatCapTex(uv)
#define LTKK_L_MatCapTex(uv,lod) LTKK_MatCapTex_LOD(uv,lod)
#define LTKK_G_MatCapTex(uv,dx,dy) LTKK_MatCapTex_GRAD(uv,dx,dy)
#define LTKK_T_MetallicGlossMap(uv) LTKK_MetallicGlossMap(uv)
#define LTKK_L_MetallicGlossMap(uv,lod) LTKK_MetallicGlossMap_LOD(uv,lod)
#define LTKK_G_MetallicGlossMap(uv,dx,dy) LTKK_MetallicGlossMap_GRAD(uv,dx,dy)
#define LTKK_T_NormalMap(uv) _NormalMap.Sample(sampler_LTKKNormal,LTKKUVNormal(uv))
#define LTKK_L_NormalMap(uv,lod) _NormalMap.SampleLevel(sampler_LTKKNormal,LTKKUVNormal(uv), lod)
#define LTKK_G_NormalMap(uv,dx,dy) _NormalMap.SampleGrad(sampler_LTKKNormal,LTKKUVNormal(uv), dx, dy)
#define LTKK_T_NormalMapDetail(uv) _NormalMapDetail.Sample(sampler_LTKKNormal,LTKKUVNormal(uv))
#define LTKK_L_NormalMapDetail(uv,lod) _NormalMapDetail.SampleLevel(sampler_LTKKNormal,LTKKUVNormal(uv), lod)
#define LTKK_G_NormalMapDetail(uv,dx,dy) _NormalMapDetail.SampleGrad(sampler_LTKKNormal,LTKKUVNormal(uv), dx, dy)
#define LTKK_T_OutlineTex(uv) _OutlineTex.Sample(sampler_LTKKRepeat,LTKKUVRepeat(uv))
#define LTKK_L_OutlineTex(uv,lod) _OutlineTex.SampleLevel(sampler_LTKKRepeat,LTKKUVRepeat(uv), lod)
#define LTKK_G_OutlineTex(uv,dx,dy) _OutlineTex.SampleGrad(sampler_LTKKRepeat,LTKKUVRepeat(uv), dx, dy)
#define LTKK_T_OutlineVectorTex(uv) _OutlineVectorTex.Sample(sampler_LTKKRepeat,LTKKUVRepeat(uv))
#define LTKK_L_OutlineVectorTex(uv,lod) _OutlineVectorTex.SampleLevel(sampler_LTKKRepeat,LTKKUVRepeat(uv), lod)
#define LTKK_G_OutlineVectorTex(uv,dx,dy) _OutlineVectorTex.SampleGrad(sampler_LTKKRepeat,LTKKUVRepeat(uv), dx, dy)
#define LTKK_T_OutlineWidthMask(uv) _OutlineWidthMask.Sample(sampler_LTKKClamp,LTKKUVClamp(uv))
#define LTKK_L_OutlineWidthMask(uv,lod) _OutlineWidthMask.SampleLevel(sampler_LTKKClamp,LTKKUVClamp(uv), lod)
#define LTKK_G_OutlineWidthMask(uv,dx,dy) _OutlineWidthMask.SampleGrad(sampler_LTKKClamp,LTKKUVClamp(uv), dx, dy)
#define LTKK_T_ParallaxMap(uv) LTKK_ParallaxMap(uv)
#define LTKK_L_ParallaxMap(uv,lod) LTKK_ParallaxMap_LOD(uv,lod)
#define LTKK_G_ParallaxMap(uv,dx,dy) LTKK_ParallaxMap_GRAD(uv,dx,dy)
#define LTKK_T_ReflectionColorTex(uv) LTKK_ReflectionColorTex(uv)
#define LTKK_L_ReflectionColorTex(uv,lod) LTKK_ReflectionColorTex_LOD(uv,lod)
#define LTKK_G_ReflectionColorTex(uv,dx,dy) LTKK_ReflectionColorTex_GRAD(uv,dx,dy)
#define LTKK_T_RimColorTex(uv) LTKK_RimColorTex(uv)
#define LTKK_L_RimColorTex(uv,lod) LTKK_RimColorTex_LOD(uv,lod)
#define LTKK_G_RimColorTex(uv,dx,dy) LTKK_RimColorTex_GRAD(uv,dx,dy)
#define LTKK_T_RimShadeMask(uv) LTKK_RimShadeMask(uv)
#define LTKK_L_RimShadeMask(uv,lod) LTKK_RimShadeMask_LOD(uv,lod)
#define LTKK_G_RimShadeMask(uv,dx,dy) LTKK_RimShadeMask_GRAD(uv,dx,dy)
#define LTKK_T_Shadow2ndColorTex(uv) LTKK_Shadow2ndColorTex(uv)
#define LTKK_L_Shadow2ndColorTex(uv,lod) LTKK_Shadow2ndColorTex_LOD(uv,lod)
#define LTKK_G_Shadow2ndColorTex(uv,dx,dy) LTKK_Shadow2ndColorTex_GRAD(uv,dx,dy)
#define LTKK_C_Shadow2ndColorTex(uv,lod) LTKK_Shadow2ndColorTex_LUT(uv)
#define LTKK_T_Shadow3rdColorTex(uv) LTKK_Shadow3rdColorTex(uv)
#define LTKK_L_Shadow3rdColorTex(uv,lod) LTKK_Shadow3rdColorTex_LOD(uv,lod)
#define LTKK_G_Shadow3rdColorTex(uv,dx,dy) LTKK_Shadow3rdColorTex_GRAD(uv,dx,dy)
#define LTKK_C_Shadow3rdColorTex(uv,lod) LTKK_Shadow3rdColorTex_LUT(uv)
#define LTKK_T_ShadowBlurMask(uv) LTKK_ShadowBlurMask(uv)
#define LTKK_L_ShadowBlurMask(uv,lod) LTKK_ShadowBlurMask_LOD(uv,lod)
#define LTKK_G_ShadowBlurMask(uv,dx,dy) LTKK_ShadowBlurMask_GRAD(uv,dx,dy)
#define LTKK_T_ShadowBorderMask(uv) LTKK_ShadowBorderMask(uv)
#define LTKK_L_ShadowBorderMask(uv,lod) LTKK_ShadowBorderMask_LOD(uv,lod)
#define LTKK_G_ShadowBorderMask(uv,dx,dy) LTKK_ShadowBorderMask_GRAD(uv,dx,dy)
#define LTKK_T_ShadowColorTex(uv) LTKK_ShadowColorTex(uv)
#define LTKK_L_ShadowColorTex(uv,lod) LTKK_ShadowColorTex_LOD(uv,lod)
#define LTKK_G_ShadowColorTex(uv,dx,dy) LTKK_ShadowColorTex_GRAD(uv,dx,dy)
#define LTKK_C_ShadowColorTex(uv,lod) LTKK_ShadowColorTex_LUT(uv)
#define LTKK_T_ShadowStrengthMask(uv) LTKK_ShadowStrengthMask(uv)
#define LTKK_L_ShadowStrengthMask(uv,lod) LTKK_ShadowStrengthMask_LOD(uv,lod)
#define LTKK_G_ShadowStrengthMask(uv,dx,dy) LTKK_ShadowStrengthMask_GRAD(uv,dx,dy)
#define LTKK_T_SmoothnessTex(uv) LTKK_SmoothnessTex(uv)
#define LTKK_L_SmoothnessTex(uv,lod) LTKK_SmoothnessTex_LOD(uv,lod)
#define LTKK_G_SmoothnessTex(uv,dx,dy) LTKK_SmoothnessTex_GRAD(uv,dx,dy)
#define LTKK_T_Texture2(uv) _Texture2.Sample(sampler_LTKKRepeat,LTKKUVRepeat(uv))
#define LTKK_L_Texture2(uv,lod) _Texture2.SampleLevel(sampler_LTKKRepeat,LTKKUVRepeat(uv), lod)
#define LTKK_G_Texture2(uv,dx,dy) _Texture2.SampleGrad(sampler_LTKKRepeat,LTKKUVRepeat(uv), dx, dy)
#define LTKK_T_Texture3(uv) _Texture3.Sample(sampler_LTKKNormal,LTKKUVNormal(uv))
#define LTKK_L_Texture3(uv,lod) _Texture3.SampleLevel(sampler_LTKKNormal,LTKKUVNormal(uv), lod)
#define LTKK_G_Texture3(uv,dx,dy) _Texture3.SampleGrad(sampler_LTKKNormal,LTKKUVNormal(uv), dx, dy)
#define LTKK_T_TriMask(uv) _TriMask.Sample(sampler_LTKKClamp,LTKKUVClamp(uv))
#define LTKK_L_TriMask(uv,lod) _TriMask.SampleLevel(sampler_LTKKClamp,LTKKUVClamp(uv), lod)
#define LTKK_G_TriMask(uv,dx,dy) _TriMask.SampleGrad(sampler_LTKKClamp,LTKKUVClamp(uv), dx, dy)
#define LTKK_T_liquidmask(uv) _liquidmask.Sample(sampler_LTKKClamp,LTKKUVClamp(uv))
#define LTKK_L_liquidmask(uv,lod) _liquidmask.SampleLevel(sampler_LTKKClamp,LTKKUVClamp(uv), lod)
#define LTKK_G_liquidmask(uv,dx,dy) _liquidmask.SampleGrad(sampler_LTKKClamp,LTKKUVClamp(uv), dx, dy)
#define LTKK_T_overtex1(uv) _overtex1.Sample(sampler_LTKKClamp,LTKKUVClamp(uv))
#define LTKK_L_overtex1(uv,lod) _overtex1.SampleLevel(sampler_LTKKClamp,LTKKUVClamp(uv), lod)
#define LTKK_G_overtex1(uv,dx,dy) _overtex1.SampleGrad(sampler_LTKKClamp,LTKKUVClamp(uv), dx, dy)
#define LTKK_T_overtex2(uv) _overtex2.Sample(sampler_LTKKClamp,LTKKUVClamp(uv))
#define LTKK_L_overtex2(uv,lod) _overtex2.SampleLevel(sampler_LTKKClamp,LTKKUVClamp(uv), lod)
#define LTKK_G_overtex2(uv,dx,dy) _overtex2.SampleGrad(sampler_LTKKClamp,LTKKUVClamp(uv), dx, dy)
#define LTKK_T_overtex3(uv) _overtex3.Sample(sampler_LTKKClamp,LTKKUVClamp(uv))
#define LTKK_L_overtex3(uv,lod) _overtex3.SampleLevel(sampler_LTKKClamp,LTKKUVClamp(uv), lod)
#define LTKK_G_overtex3(uv,dx,dy) _overtex3.SampleGrad(sampler_LTKKClamp,LTKKUVClamp(uv), dx, dy)
#elif defined(LTKK_DIRECT)
#define LTKK_T_AlphaMask(uv) _AlphaMask.Sample(sampler_LTKKClamp,LTKKUVClamp(uv))
#define LTKK_L_AlphaMask(uv,lod) _AlphaMask.SampleLevel(sampler_LTKKClamp,LTKKUVClamp(uv), lod)
#define LTKK_G_AlphaMask(uv,dx,dy) _AlphaMask.SampleGrad(sampler_LTKKClamp,LTKKUVClamp(uv), dx, dy)
#define LTKK_T_AnisotropyScaleMask(uv) _AnisotropyScaleMask.Sample(sampler_LTKKClamp,LTKKUVClamp(uv))
#define LTKK_L_AnisotropyScaleMask(uv,lod) _AnisotropyScaleMask.SampleLevel(sampler_LTKKClamp,LTKKUVClamp(uv), lod)
#define LTKK_G_AnisotropyScaleMask(uv,dx,dy) _AnisotropyScaleMask.SampleGrad(sampler_LTKKClamp,LTKKUVClamp(uv), dx, dy)
#define LTKK_T_AnisotropyShiftNoiseMask(uv) _AnisotropyShiftNoiseMask.Sample(sampler_LTKKRepeat,LTKKUVRepeat(uv))
#define LTKK_L_AnisotropyShiftNoiseMask(uv,lod) _AnisotropyShiftNoiseMask.SampleLevel(sampler_LTKKRepeat,LTKKUVRepeat(uv), lod)
#define LTKK_G_AnisotropyShiftNoiseMask(uv,dx,dy) _AnisotropyShiftNoiseMask.SampleGrad(sampler_LTKKRepeat,LTKKUVRepeat(uv), dx, dy)
#define LTKK_T_AnisotropyTangentMap(uv) _AnisotropyTangentMap.Sample(sampler_LTKKRepeat,LTKKUVRepeat(uv))
#define LTKK_L_AnisotropyTangentMap(uv,lod) _AnisotropyTangentMap.SampleLevel(sampler_LTKKRepeat,LTKKUVRepeat(uv), lod)
#define LTKK_G_AnisotropyTangentMap(uv,dx,dy) _AnisotropyTangentMap.SampleGrad(sampler_LTKKRepeat,LTKKUVRepeat(uv), dx, dy)
#define LTKK_T_BacklightColorTex(uv) _BacklightColorTex.Sample(sampler_LTKKRepeat,LTKKUVRepeat(uv))
#define LTKK_L_BacklightColorTex(uv,lod) _BacklightColorTex.SampleLevel(sampler_LTKKRepeat,LTKKUVRepeat(uv), lod)
#define LTKK_G_BacklightColorTex(uv,dx,dy) _BacklightColorTex.SampleGrad(sampler_LTKKRepeat,LTKKUVRepeat(uv), dx, dy)
#define LTKK_T_BaseNormalMap(uv) _BaseNormalMap.Sample(sampler_LTKKNormal,LTKKUVNormal(uv))
#define LTKK_L_BaseNormalMap(uv,lod) _BaseNormalMap.SampleLevel(sampler_LTKKNormal,LTKKUVNormal(uv), lod)
#define LTKK_G_BaseNormalMap(uv,dx,dy) _BaseNormalMap.SampleGrad(sampler_LTKKNormal,LTKKUVNormal(uv), dx, dy)
#define LTKK_T_Bump2ndMap(uv) _Bump2ndMap.Sample(sampler_LTKKNormal,LTKKUVNormal(uv))
#define LTKK_L_Bump2ndMap(uv,lod) _Bump2ndMap.SampleLevel(sampler_LTKKNormal,LTKKUVNormal(uv), lod)
#define LTKK_G_Bump2ndMap(uv,dx,dy) _Bump2ndMap.SampleGrad(sampler_LTKKNormal,LTKKUVNormal(uv), dx, dy)
#define LTKK_T_Bump2ndScaleMask(uv) _Bump2ndScaleMask.Sample(sampler_LTKKClamp,LTKKUVClamp(uv))
#define LTKK_L_Bump2ndScaleMask(uv,lod) _Bump2ndScaleMask.SampleLevel(sampler_LTKKClamp,LTKKUVClamp(uv), lod)
#define LTKK_G_Bump2ndScaleMask(uv,dx,dy) _Bump2ndScaleMask.SampleGrad(sampler_LTKKClamp,LTKKUVClamp(uv), dx, dy)
#define LTKK_T_BumpMap(uv) _BumpMap.Sample(sampler_LTKKNormal,LTKKUVNormal(uv))
#define LTKK_L_BumpMap(uv,lod) _BumpMap.SampleLevel(sampler_LTKKNormal,LTKKUVNormal(uv), lod)
#define LTKK_G_BumpMap(uv,dx,dy) _BumpMap.SampleGrad(sampler_LTKKNormal,LTKKUVNormal(uv), dx, dy)
#define LTKK_T_ColMask(uv) _ColMask.Sample(sampler_LTKKClamp,LTKKUVClamp(uv))
#define LTKK_L_ColMask(uv,lod) _ColMask.SampleLevel(sampler_LTKKClamp,LTKKUVClamp(uv), lod)
#define LTKK_G_ColMask(uv,dx,dy) _ColMask.SampleGrad(sampler_LTKKClamp,LTKKUVClamp(uv), dx, dy)
#define LTKK_T_DetailMask(uv) _DetailMask.Sample(sampler_LTKKClamp,LTKKUVClamp(uv))
#define LTKK_L_DetailMask(uv,lod) _DetailMask.SampleLevel(sampler_LTKKClamp,LTKKUVClamp(uv), lod)
#define LTKK_G_DetailMask(uv,dx,dy) _DetailMask.SampleGrad(sampler_LTKKClamp,LTKKUVClamp(uv), dx, dy)
#define LTKK_T_DissolveMask(uv) _DissolveMask.Sample(sampler_LTKKClamp,LTKKUVClamp(uv))
#define LTKK_L_DissolveMask(uv,lod) _DissolveMask.SampleLevel(sampler_LTKKClamp,LTKKUVClamp(uv), lod)
#define LTKK_G_DissolveMask(uv,dx,dy) _DissolveMask.SampleGrad(sampler_LTKKClamp,LTKKUVClamp(uv), dx, dy)
#define LTKK_T_DissolveNoiseMask(uv) _DissolveNoiseMask.Sample(sampler_LTKKRepeat,LTKKUVRepeat(uv))
#define LTKK_L_DissolveNoiseMask(uv,lod) _DissolveNoiseMask.SampleLevel(sampler_LTKKRepeat,LTKKUVRepeat(uv), lod)
#define LTKK_G_DissolveNoiseMask(uv,dx,dy) _DissolveNoiseMask.SampleGrad(sampler_LTKKRepeat,LTKKUVRepeat(uv), dx, dy)
#define LTKK_T_DitherTex(uv) _DitherTex.Sample(sampler_LTKKRepeat,LTKKUVRepeat(uv))
#define LTKK_L_DitherTex(uv,lod) _DitherTex.SampleLevel(sampler_LTKKRepeat,LTKKUVRepeat(uv), lod)
#define LTKK_G_DitherTex(uv,dx,dy) _DitherTex.SampleGrad(sampler_LTKKRepeat,LTKKUVRepeat(uv), dx, dy)
#define LTKK_T_Emission2ndBlendMask(uv) _Emission2ndBlendMask.Sample(sampler_LTKKClamp,LTKKUVClamp(uv))
#define LTKK_L_Emission2ndBlendMask(uv,lod) _Emission2ndBlendMask.SampleLevel(sampler_LTKKClamp,LTKKUVClamp(uv), lod)
#define LTKK_G_Emission2ndBlendMask(uv,dx,dy) _Emission2ndBlendMask.SampleGrad(sampler_LTKKClamp,LTKKUVClamp(uv), dx, dy)
#define LTKK_T_Emission2ndGradTex(uv) _Emission2ndGradTex.Sample(sampler_LTKKClamp,LTKKUVClamp(uv))
#define LTKK_L_Emission2ndGradTex(uv,lod) _Emission2ndGradTex.SampleLevel(sampler_LTKKClamp,LTKKUVClamp(uv), lod)
#define LTKK_G_Emission2ndGradTex(uv,dx,dy) _Emission2ndGradTex.SampleGrad(sampler_LTKKClamp,LTKKUVClamp(uv), dx, dy)
#define LTKK_T_Emission2ndMap(uv) _Emission2ndMap.Sample(sampler_LTKKRepeat,LTKKUVRepeat(uv))
#define LTKK_L_Emission2ndMap(uv,lod) _Emission2ndMap.SampleLevel(sampler_LTKKRepeat,LTKKUVRepeat(uv), lod)
#define LTKK_G_Emission2ndMap(uv,dx,dy) _Emission2ndMap.SampleGrad(sampler_LTKKRepeat,LTKKUVRepeat(uv), dx, dy)
#define LTKK_T_EmissionBlendMask(uv) _EmissionBlendMask.Sample(sampler_LTKKClamp,LTKKUVClamp(uv))
#define LTKK_L_EmissionBlendMask(uv,lod) _EmissionBlendMask.SampleLevel(sampler_LTKKClamp,LTKKUVClamp(uv), lod)
#define LTKK_G_EmissionBlendMask(uv,dx,dy) _EmissionBlendMask.SampleGrad(sampler_LTKKClamp,LTKKUVClamp(uv), dx, dy)
#define LTKK_T_EmissionGradTex(uv) _EmissionGradTex.Sample(sampler_LTKKClamp,LTKKUVClamp(uv))
#define LTKK_L_EmissionGradTex(uv,lod) _EmissionGradTex.SampleLevel(sampler_LTKKClamp,LTKKUVClamp(uv), lod)
#define LTKK_G_EmissionGradTex(uv,dx,dy) _EmissionGradTex.SampleGrad(sampler_LTKKClamp,LTKKUVClamp(uv), dx, dy)
#define LTKK_T_EmissionMap(uv) _EmissionMap.Sample(sampler_LTKKRepeat,LTKKUVRepeat(uv))
#define LTKK_L_EmissionMap(uv,lod) _EmissionMap.SampleLevel(sampler_LTKKRepeat,LTKKUVRepeat(uv), lod)
#define LTKK_G_EmissionMap(uv,dx,dy) _EmissionMap.SampleGrad(sampler_LTKKRepeat,LTKKUVRepeat(uv), dx, dy)
#define LTKK_T_EmissionMask(uv) _EmissionMask.Sample(sampler_LTKKClamp,LTKKUVClamp(uv))
#define LTKK_L_EmissionMask(uv,lod) _EmissionMask.SampleLevel(sampler_LTKKClamp,LTKKUVClamp(uv), lod)
#define LTKK_G_EmissionMask(uv,dx,dy) _EmissionMask.SampleGrad(sampler_LTKKClamp,LTKKUVClamp(uv), dx, dy)
#define LTKK_T_FurLengthMask(uv) _FurLengthMask.Sample(sampler_LTKKClamp,LTKKUVClamp(uv))
#define LTKK_L_FurLengthMask(uv,lod) _FurLengthMask.SampleLevel(sampler_LTKKClamp,LTKKUVClamp(uv), lod)
#define LTKK_G_FurLengthMask(uv,dx,dy) _FurLengthMask.SampleGrad(sampler_LTKKClamp,LTKKUVClamp(uv), dx, dy)
#define LTKK_T_FurMask(uv) _FurMask.Sample(sampler_LTKKClamp,LTKKUVClamp(uv))
#define LTKK_L_FurMask(uv,lod) _FurMask.SampleLevel(sampler_LTKKClamp,LTKKUVClamp(uv), lod)
#define LTKK_G_FurMask(uv,dx,dy) _FurMask.SampleGrad(sampler_LTKKClamp,LTKKUVClamp(uv), dx, dy)
#define LTKK_T_FurNoiseMask(uv) _FurNoiseMask.Sample(sampler_LTKKRepeat,LTKKUVRepeat(uv))
#define LTKK_L_FurNoiseMask(uv,lod) _FurNoiseMask.SampleLevel(sampler_LTKKRepeat,LTKKUVRepeat(uv), lod)
#define LTKK_G_FurNoiseMask(uv,dx,dy) _FurNoiseMask.SampleGrad(sampler_LTKKRepeat,LTKKUVRepeat(uv), dx, dy)
#define LTKK_T_FurVectorTex(uv) _FurVectorTex.Sample(sampler_LTKKRepeat,LTKKUVRepeat(uv))
#define LTKK_L_FurVectorTex(uv,lod) _FurVectorTex.SampleLevel(sampler_LTKKRepeat,LTKKUVRepeat(uv), lod)
#define LTKK_G_FurVectorTex(uv,dx,dy) _FurVectorTex.SampleGrad(sampler_LTKKRepeat,LTKKUVRepeat(uv), dx, dy)
#define LTKK_T_GlitterColorTex(uv) _GlitterColorTex.Sample(sampler_LTKKRepeat,LTKKUVRepeat(uv))
#define LTKK_L_GlitterColorTex(uv,lod) _GlitterColorTex.SampleLevel(sampler_LTKKRepeat,LTKKUVRepeat(uv), lod)
#define LTKK_G_GlitterColorTex(uv,dx,dy) _GlitterColorTex.SampleGrad(sampler_LTKKRepeat,LTKKUVRepeat(uv), dx, dy)
#define LTKK_T_GlitterShapeTex(uv) _GlitterShapeTex.Sample(sampler_LTKKClamp,LTKKUVClamp(uv))
#define LTKK_L_GlitterShapeTex(uv,lod) _GlitterShapeTex.SampleLevel(sampler_LTKKClamp,LTKKUVClamp(uv), lod)
#define LTKK_G_GlitterShapeTex(uv,dx,dy) _GlitterShapeTex.SampleGrad(sampler_LTKKClamp,LTKKUVClamp(uv), dx, dy)
#define LTKK_T_KKSFaceGradeMap(uv) _KKSFaceGradeMap.Sample(sampler_LTKKClamp,LTKKUVClamp(uv))
#define LTKK_L_KKSFaceGradeMap(uv,lod) _KKSFaceGradeMap.SampleLevel(sampler_LTKKClamp,LTKKUVClamp(uv), lod)
#define LTKK_G_KKSFaceGradeMap(uv,dx,dy) _KKSFaceGradeMap.SampleGrad(sampler_LTKKClamp,LTKKUVClamp(uv), dx, dy)
#define LTKK_T_LiquidNormalMap(uv) _LiquidNormalMap.Sample(sampler_LTKKNormal,LTKKUVNormal(uv))
#define LTKK_L_LiquidNormalMap(uv,lod) _LiquidNormalMap.SampleLevel(sampler_LTKKNormal,LTKKUVNormal(uv), lod)
#define LTKK_G_LiquidNormalMap(uv,dx,dy) _LiquidNormalMap.SampleGrad(sampler_LTKKNormal,LTKKUVNormal(uv), dx, dy)
#define LTKK_T_LiquidPatternTex(uv) _LiquidPatternTex.Sample(sampler_LTKKRepeat,LTKKUVRepeat(uv))
#define LTKK_L_LiquidPatternTex(uv,lod) _LiquidPatternTex.SampleLevel(sampler_LTKKRepeat,LTKKUVRepeat(uv), lod)
#define LTKK_G_LiquidPatternTex(uv,dx,dy) _LiquidPatternTex.SampleGrad(sampler_LTKKRepeat,LTKKUVRepeat(uv), dx, dy)
#define LTKK_T_Main2ndBlendMask(uv) _Main2ndBlendMask.Sample(sampler_LTKKClamp,LTKKUVClamp(uv))
#define LTKK_L_Main2ndBlendMask(uv,lod) _Main2ndBlendMask.SampleLevel(sampler_LTKKClamp,LTKKUVClamp(uv), lod)
#define LTKK_G_Main2ndBlendMask(uv,dx,dy) _Main2ndBlendMask.SampleGrad(sampler_LTKKClamp,LTKKUVClamp(uv), dx, dy)
#define LTKK_T_Main2ndDissolveMask(uv) _Main2ndDissolveMask.Sample(sampler_LTKKClamp,LTKKUVClamp(uv))
#define LTKK_L_Main2ndDissolveMask(uv,lod) _Main2ndDissolveMask.SampleLevel(sampler_LTKKClamp,LTKKUVClamp(uv), lod)
#define LTKK_G_Main2ndDissolveMask(uv,dx,dy) _Main2ndDissolveMask.SampleGrad(sampler_LTKKClamp,LTKKUVClamp(uv), dx, dy)
#define LTKK_T_Main2ndDissolveNoiseMask(uv) _Main2ndDissolveNoiseMask.Sample(sampler_LTKKRepeat,LTKKUVRepeat(uv))
#define LTKK_L_Main2ndDissolveNoiseMask(uv,lod) _Main2ndDissolveNoiseMask.SampleLevel(sampler_LTKKRepeat,LTKKUVRepeat(uv), lod)
#define LTKK_G_Main2ndDissolveNoiseMask(uv,dx,dy) _Main2ndDissolveNoiseMask.SampleGrad(sampler_LTKKRepeat,LTKKUVRepeat(uv), dx, dy)
#define LTKK_T_Main2ndTex(uv) _Main2ndTex.Sample(sampler_LTKKRepeat,LTKKUVRepeat(uv))
#define LTKK_L_Main2ndTex(uv,lod) _Main2ndTex.SampleLevel(sampler_LTKKRepeat,LTKKUVRepeat(uv), lod)
#define LTKK_G_Main2ndTex(uv,dx,dy) _Main2ndTex.SampleGrad(sampler_LTKKRepeat,LTKKUVRepeat(uv), dx, dy)
#define LTKK_T_Main3rdBlendMask(uv) _Main3rdBlendMask.Sample(sampler_LTKKClamp,LTKKUVClamp(uv))
#define LTKK_L_Main3rdBlendMask(uv,lod) _Main3rdBlendMask.SampleLevel(sampler_LTKKClamp,LTKKUVClamp(uv), lod)
#define LTKK_G_Main3rdBlendMask(uv,dx,dy) _Main3rdBlendMask.SampleGrad(sampler_LTKKClamp,LTKKUVClamp(uv), dx, dy)
#define LTKK_T_Main3rdDissolveMask(uv) _Main3rdDissolveMask.Sample(sampler_LTKKClamp,LTKKUVClamp(uv))
#define LTKK_L_Main3rdDissolveMask(uv,lod) _Main3rdDissolveMask.SampleLevel(sampler_LTKKClamp,LTKKUVClamp(uv), lod)
#define LTKK_G_Main3rdDissolveMask(uv,dx,dy) _Main3rdDissolveMask.SampleGrad(sampler_LTKKClamp,LTKKUVClamp(uv), dx, dy)
#define LTKK_T_Main3rdDissolveNoiseMask(uv) _Main3rdDissolveNoiseMask.Sample(sampler_LTKKRepeat,LTKKUVRepeat(uv))
#define LTKK_L_Main3rdDissolveNoiseMask(uv,lod) _Main3rdDissolveNoiseMask.SampleLevel(sampler_LTKKRepeat,LTKKUVRepeat(uv), lod)
#define LTKK_G_Main3rdDissolveNoiseMask(uv,dx,dy) _Main3rdDissolveNoiseMask.SampleGrad(sampler_LTKKRepeat,LTKKUVRepeat(uv), dx, dy)
#define LTKK_T_Main3rdTex(uv) _Main3rdTex.Sample(sampler_LTKKRepeat,LTKKUVRepeat(uv))
#define LTKK_L_Main3rdTex(uv,lod) _Main3rdTex.SampleLevel(sampler_LTKKRepeat,LTKKUVRepeat(uv), lod)
#define LTKK_G_Main3rdTex(uv,dx,dy) _Main3rdTex.SampleGrad(sampler_LTKKRepeat,LTKKUVRepeat(uv), dx, dy)
#define LTKK_T_MainColorAdjustMask(uv) _MainColorAdjustMask.Sample(sampler_LTKKClamp,LTKKUVClamp(uv))
#define LTKK_L_MainColorAdjustMask(uv,lod) _MainColorAdjustMask.SampleLevel(sampler_LTKKClamp,LTKKUVClamp(uv), lod)
#define LTKK_G_MainColorAdjustMask(uv,dx,dy) _MainColorAdjustMask.SampleGrad(sampler_LTKKClamp,LTKKUVClamp(uv), dx, dy)
#define LTKK_T_MainGradationTex(uv) _MainGradationTex.Sample(sampler_LTKKClamp,LTKKUVClamp(uv))
#define LTKK_L_MainGradationTex(uv,lod) _MainGradationTex.SampleLevel(sampler_LTKKClamp,LTKKUVClamp(uv), lod)
#define LTKK_G_MainGradationTex(uv,dx,dy) _MainGradationTex.SampleGrad(sampler_LTKKClamp,LTKKUVClamp(uv), dx, dy)
#define LTKK_T_MainTex(uv) _MainTex.Sample(sampler_LTKKRepeat,LTKKUVRepeat(uv))
#define LTKK_L_MainTex(uv,lod) _MainTex.SampleLevel(sampler_LTKKRepeat,LTKKUVRepeat(uv), lod)
#define LTKK_G_MainTex(uv,dx,dy) _MainTex.SampleGrad(sampler_LTKKRepeat,LTKKUVRepeat(uv), dx, dy)
#define LTKK_T_MatCap2ndBlendMask(uv) _MatCap2ndBlendMask.Sample(sampler_LTKKClamp,LTKKUVClamp(uv))
#define LTKK_L_MatCap2ndBlendMask(uv,lod) _MatCap2ndBlendMask.SampleLevel(sampler_LTKKClamp,LTKKUVClamp(uv), lod)
#define LTKK_G_MatCap2ndBlendMask(uv,dx,dy) _MatCap2ndBlendMask.SampleGrad(sampler_LTKKClamp,LTKKUVClamp(uv), dx, dy)
#define LTKK_T_MatCap2ndBumpMap(uv) _MatCap2ndBumpMap.Sample(sampler_LTKKNormal,LTKKUVNormal(uv))
#define LTKK_L_MatCap2ndBumpMap(uv,lod) _MatCap2ndBumpMap.SampleLevel(sampler_LTKKNormal,LTKKUVNormal(uv), lod)
#define LTKK_G_MatCap2ndBumpMap(uv,dx,dy) _MatCap2ndBumpMap.SampleGrad(sampler_LTKKNormal,LTKKUVNormal(uv), dx, dy)
#define LTKK_T_MatCap2ndTex(uv) _MatCap2ndTex.Sample(sampler_LTKKClamp,LTKKUVClamp(uv))
#define LTKK_L_MatCap2ndTex(uv,lod) _MatCap2ndTex.SampleLevel(sampler_LTKKClamp,LTKKUVClamp(uv), lod)
#define LTKK_G_MatCap2ndTex(uv,dx,dy) _MatCap2ndTex.SampleGrad(sampler_LTKKClamp,LTKKUVClamp(uv), dx, dy)
#define LTKK_T_MatCapBlendMask(uv) _MatCapBlendMask.Sample(sampler_LTKKClamp,LTKKUVClamp(uv))
#define LTKK_L_MatCapBlendMask(uv,lod) _MatCapBlendMask.SampleLevel(sampler_LTKKClamp,LTKKUVClamp(uv), lod)
#define LTKK_G_MatCapBlendMask(uv,dx,dy) _MatCapBlendMask.SampleGrad(sampler_LTKKClamp,LTKKUVClamp(uv), dx, dy)
#define LTKK_T_MatCapBumpMap(uv) _MatCapBumpMap.Sample(sampler_LTKKNormal,LTKKUVNormal(uv))
#define LTKK_L_MatCapBumpMap(uv,lod) _MatCapBumpMap.SampleLevel(sampler_LTKKNormal,LTKKUVNormal(uv), lod)
#define LTKK_G_MatCapBumpMap(uv,dx,dy) _MatCapBumpMap.SampleGrad(sampler_LTKKNormal,LTKKUVNormal(uv), dx, dy)
#define LTKK_T_MatCapTex(uv) _MatCapTex.Sample(sampler_LTKKClamp,LTKKUVClamp(uv))
#define LTKK_L_MatCapTex(uv,lod) _MatCapTex.SampleLevel(sampler_LTKKClamp,LTKKUVClamp(uv), lod)
#define LTKK_G_MatCapTex(uv,dx,dy) _MatCapTex.SampleGrad(sampler_LTKKClamp,LTKKUVClamp(uv), dx, dy)
#define LTKK_T_MetallicGlossMap(uv) _MetallicGlossMap.Sample(sampler_LTKKRepeat,LTKKUVRepeat(uv))
#define LTKK_L_MetallicGlossMap(uv,lod) _MetallicGlossMap.SampleLevel(sampler_LTKKRepeat,LTKKUVRepeat(uv), lod)
#define LTKK_G_MetallicGlossMap(uv,dx,dy) _MetallicGlossMap.SampleGrad(sampler_LTKKRepeat,LTKKUVRepeat(uv), dx, dy)
#define LTKK_T_NormalMap(uv) _NormalMap.Sample(sampler_LTKKNormal,LTKKUVNormal(uv))
#define LTKK_L_NormalMap(uv,lod) _NormalMap.SampleLevel(sampler_LTKKNormal,LTKKUVNormal(uv), lod)
#define LTKK_G_NormalMap(uv,dx,dy) _NormalMap.SampleGrad(sampler_LTKKNormal,LTKKUVNormal(uv), dx, dy)
#define LTKK_T_NormalMapDetail(uv) _NormalMapDetail.Sample(sampler_LTKKNormal,LTKKUVNormal(uv))
#define LTKK_L_NormalMapDetail(uv,lod) _NormalMapDetail.SampleLevel(sampler_LTKKNormal,LTKKUVNormal(uv), lod)
#define LTKK_G_NormalMapDetail(uv,dx,dy) _NormalMapDetail.SampleGrad(sampler_LTKKNormal,LTKKUVNormal(uv), dx, dy)
#define LTKK_T_OutlineTex(uv) _OutlineTex.Sample(sampler_LTKKRepeat,LTKKUVRepeat(uv))
#define LTKK_L_OutlineTex(uv,lod) _OutlineTex.SampleLevel(sampler_LTKKRepeat,LTKKUVRepeat(uv), lod)
#define LTKK_G_OutlineTex(uv,dx,dy) _OutlineTex.SampleGrad(sampler_LTKKRepeat,LTKKUVRepeat(uv), dx, dy)
#define LTKK_T_OutlineVectorTex(uv) _OutlineVectorTex.Sample(sampler_LTKKRepeat,LTKKUVRepeat(uv))
#define LTKK_L_OutlineVectorTex(uv,lod) _OutlineVectorTex.SampleLevel(sampler_LTKKRepeat,LTKKUVRepeat(uv), lod)
#define LTKK_G_OutlineVectorTex(uv,dx,dy) _OutlineVectorTex.SampleGrad(sampler_LTKKRepeat,LTKKUVRepeat(uv), dx, dy)
#define LTKK_T_OutlineWidthMask(uv) _OutlineWidthMask.Sample(sampler_LTKKClamp,LTKKUVClamp(uv))
#define LTKK_L_OutlineWidthMask(uv,lod) _OutlineWidthMask.SampleLevel(sampler_LTKKClamp,LTKKUVClamp(uv), lod)
#define LTKK_G_OutlineWidthMask(uv,dx,dy) _OutlineWidthMask.SampleGrad(sampler_LTKKClamp,LTKKUVClamp(uv), dx, dy)
#define LTKK_T_ParallaxMap(uv) _ParallaxMap.Sample(sampler_LTKKRepeat,LTKKUVRepeat(uv))
#define LTKK_L_ParallaxMap(uv,lod) _ParallaxMap.SampleLevel(sampler_LTKKRepeat,LTKKUVRepeat(uv), lod)
#define LTKK_G_ParallaxMap(uv,dx,dy) _ParallaxMap.SampleGrad(sampler_LTKKRepeat,LTKKUVRepeat(uv), dx, dy)
#define LTKK_T_ReflectionColorTex(uv) _ReflectionColorTex.Sample(sampler_LTKKRepeat,LTKKUVRepeat(uv))
#define LTKK_L_ReflectionColorTex(uv,lod) _ReflectionColorTex.SampleLevel(sampler_LTKKRepeat,LTKKUVRepeat(uv), lod)
#define LTKK_G_ReflectionColorTex(uv,dx,dy) _ReflectionColorTex.SampleGrad(sampler_LTKKRepeat,LTKKUVRepeat(uv), dx, dy)
#define LTKK_T_RimColorTex(uv) _RimColorTex.Sample(sampler_LTKKRepeat,LTKKUVRepeat(uv))
#define LTKK_L_RimColorTex(uv,lod) _RimColorTex.SampleLevel(sampler_LTKKRepeat,LTKKUVRepeat(uv), lod)
#define LTKK_G_RimColorTex(uv,dx,dy) _RimColorTex.SampleGrad(sampler_LTKKRepeat,LTKKUVRepeat(uv), dx, dy)
#define LTKK_T_RimShadeMask(uv) _RimShadeMask.Sample(sampler_LTKKClamp,LTKKUVClamp(uv))
#define LTKK_L_RimShadeMask(uv,lod) _RimShadeMask.SampleLevel(sampler_LTKKClamp,LTKKUVClamp(uv), lod)
#define LTKK_G_RimShadeMask(uv,dx,dy) _RimShadeMask.SampleGrad(sampler_LTKKClamp,LTKKUVClamp(uv), dx, dy)
#define LTKK_T_Shadow2ndColorTex(uv) _Shadow2ndColorTex.Sample(sampler_LTKKRepeat,LTKKUVRepeat(uv))
#define LTKK_L_Shadow2ndColorTex(uv,lod) _Shadow2ndColorTex.SampleLevel(sampler_LTKKRepeat,LTKKUVRepeat(uv), lod)
#define LTKK_G_Shadow2ndColorTex(uv,dx,dy) _Shadow2ndColorTex.SampleGrad(sampler_LTKKRepeat,LTKKUVRepeat(uv), dx, dy)
#define LTKK_C_Shadow2ndColorTex(uv,lod) _Shadow2ndColorTex.SampleLevel(sampler_LTKKClamp,LTKKUVClamp(uv),lod)
#define LTKK_T_Shadow3rdColorTex(uv) _Shadow3rdColorTex.Sample(sampler_LTKKRepeat,LTKKUVRepeat(uv))
#define LTKK_L_Shadow3rdColorTex(uv,lod) _Shadow3rdColorTex.SampleLevel(sampler_LTKKRepeat,LTKKUVRepeat(uv), lod)
#define LTKK_G_Shadow3rdColorTex(uv,dx,dy) _Shadow3rdColorTex.SampleGrad(sampler_LTKKRepeat,LTKKUVRepeat(uv), dx, dy)
#define LTKK_C_Shadow3rdColorTex(uv,lod) _Shadow3rdColorTex.SampleLevel(sampler_LTKKClamp,LTKKUVClamp(uv),lod)
#define LTKK_T_ShadowBlurMask(uv) _ShadowBlurMask.Sample(sampler_LTKKClamp,LTKKUVClamp(uv))
#define LTKK_L_ShadowBlurMask(uv,lod) _ShadowBlurMask.SampleLevel(sampler_LTKKClamp,LTKKUVClamp(uv), lod)
#define LTKK_G_ShadowBlurMask(uv,dx,dy) _ShadowBlurMask.SampleGrad(sampler_LTKKClamp,LTKKUVClamp(uv), dx, dy)
#define LTKK_T_ShadowBorderMask(uv) _ShadowBorderMask.Sample(sampler_LTKKClamp,LTKKUVClamp(uv))
#define LTKK_L_ShadowBorderMask(uv,lod) _ShadowBorderMask.SampleLevel(sampler_LTKKClamp,LTKKUVClamp(uv), lod)
#define LTKK_G_ShadowBorderMask(uv,dx,dy) _ShadowBorderMask.SampleGrad(sampler_LTKKClamp,LTKKUVClamp(uv), dx, dy)
#define LTKK_T_ShadowColorTex(uv) _ShadowColorTex.Sample(sampler_LTKKRepeat,LTKKUVRepeat(uv))
#define LTKK_L_ShadowColorTex(uv,lod) _ShadowColorTex.SampleLevel(sampler_LTKKRepeat,LTKKUVRepeat(uv), lod)
#define LTKK_G_ShadowColorTex(uv,dx,dy) _ShadowColorTex.SampleGrad(sampler_LTKKRepeat,LTKKUVRepeat(uv), dx, dy)
#define LTKK_C_ShadowColorTex(uv,lod) _ShadowColorTex.SampleLevel(sampler_LTKKClamp,LTKKUVClamp(uv),lod)
#define LTKK_T_ShadowStrengthMask(uv) _ShadowStrengthMask.Sample(sampler_LTKKClamp,LTKKUVClamp(uv))
#define LTKK_L_ShadowStrengthMask(uv,lod) _ShadowStrengthMask.SampleLevel(sampler_LTKKClamp,LTKKUVClamp(uv), lod)
#define LTKK_G_ShadowStrengthMask(uv,dx,dy) _ShadowStrengthMask.SampleGrad(sampler_LTKKClamp,LTKKUVClamp(uv), dx, dy)
#define LTKK_T_SmoothnessTex(uv) _SmoothnessTex.Sample(sampler_LTKKRepeat,LTKKUVRepeat(uv))
#define LTKK_L_SmoothnessTex(uv,lod) _SmoothnessTex.SampleLevel(sampler_LTKKRepeat,LTKKUVRepeat(uv), lod)
#define LTKK_G_SmoothnessTex(uv,dx,dy) _SmoothnessTex.SampleGrad(sampler_LTKKRepeat,LTKKUVRepeat(uv), dx, dy)
#define LTKK_T_Texture2(uv) _Texture2.Sample(sampler_LTKKRepeat,LTKKUVRepeat(uv))
#define LTKK_L_Texture2(uv,lod) _Texture2.SampleLevel(sampler_LTKKRepeat,LTKKUVRepeat(uv), lod)
#define LTKK_G_Texture2(uv,dx,dy) _Texture2.SampleGrad(sampler_LTKKRepeat,LTKKUVRepeat(uv), dx, dy)
#define LTKK_T_Texture3(uv) _Texture3.Sample(sampler_LTKKNormal,LTKKUVNormal(uv))
#define LTKK_L_Texture3(uv,lod) _Texture3.SampleLevel(sampler_LTKKNormal,LTKKUVNormal(uv), lod)
#define LTKK_G_Texture3(uv,dx,dy) _Texture3.SampleGrad(sampler_LTKKNormal,LTKKUVNormal(uv), dx, dy)
#define LTKK_T_TriMask(uv) _TriMask.Sample(sampler_LTKKClamp,LTKKUVClamp(uv))
#define LTKK_L_TriMask(uv,lod) _TriMask.SampleLevel(sampler_LTKKClamp,LTKKUVClamp(uv), lod)
#define LTKK_G_TriMask(uv,dx,dy) _TriMask.SampleGrad(sampler_LTKKClamp,LTKKUVClamp(uv), dx, dy)
#define LTKK_T_liquidmask(uv) _liquidmask.Sample(sampler_LTKKClamp,LTKKUVClamp(uv))
#define LTKK_L_liquidmask(uv,lod) _liquidmask.SampleLevel(sampler_LTKKClamp,LTKKUVClamp(uv), lod)
#define LTKK_G_liquidmask(uv,dx,dy) _liquidmask.SampleGrad(sampler_LTKKClamp,LTKKUVClamp(uv), dx, dy)
#define LTKK_T_overtex1(uv) _overtex1.Sample(sampler_LTKKClamp,LTKKUVClamp(uv))
#define LTKK_L_overtex1(uv,lod) _overtex1.SampleLevel(sampler_LTKKClamp,LTKKUVClamp(uv), lod)
#define LTKK_G_overtex1(uv,dx,dy) _overtex1.SampleGrad(sampler_LTKKClamp,LTKKUVClamp(uv), dx, dy)
#define LTKK_T_overtex2(uv) _overtex2.Sample(sampler_LTKKClamp,LTKKUVClamp(uv))
#define LTKK_L_overtex2(uv,lod) _overtex2.SampleLevel(sampler_LTKKClamp,LTKKUVClamp(uv), lod)
#define LTKK_G_overtex2(uv,dx,dy) _overtex2.SampleGrad(sampler_LTKKClamp,LTKKUVClamp(uv), dx, dy)
#define LTKK_T_overtex3(uv) _overtex3.Sample(sampler_LTKKClamp,LTKKUVClamp(uv))
#define LTKK_L_overtex3(uv,lod) _overtex3.SampleLevel(sampler_LTKKClamp,LTKKUVClamp(uv), lod)
#define LTKK_G_overtex3(uv,dx,dy) _overtex3.SampleGrad(sampler_LTKKClamp,LTKKUVClamp(uv), dx, dy)
#else
#error Missing KK layout
#endif
#define LTSKKS_SAMPLE_TEX(tex,uv) LTKK_T##tex(uv)
#define LTSKKS_SAMPLE_TEX_LOD(tex,uv,lod) LTKK_L##tex(uv,lod)
#define LTSKKS_SAMPLE_TEX_GRAD(tex,uv,dx,dy) LTKK_G##tex(uv,dx,dy)
#define LTSKKS_SAMPLE_TEX_LOD4(tex,coord) LTSKKS_SAMPLE_TEX_LOD(tex,(coord).xy,(coord).w)
#define LTSKKS_SAMPLE_LUT_LOD(tex,uv,lod) LTKK_C##tex(uv,lod)
#define LTSKKS_SAMPLE_MAIN_TEX(uv) LTSKKS_SAMPLE_TEX(_MainTex,uv)
#define LTSKKS_SAMPLE_KKS_SKIN(tex,uv) LTSKKS_SAMPLE_TEX(tex,uv)
#endif
