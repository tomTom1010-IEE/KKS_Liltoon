#ifndef LTKK_SAMPLING_INCLUDED
#define LTKK_SAMPLING_INCLUDED

// Generated per-slot wrappers pass a uniform routing number. The real array
// supplies filtering/addressing on Unity 5.6, not an unsupported inline sampler.
#define LTKK_DECLARE(n) Texture2DArray _LTKKPage##n
LTKK_DECLARE(0); LTKK_DECLARE(1); LTKK_DECLARE(2); LTKK_DECLARE(3);
LTKK_DECLARE(4); LTKK_DECLARE(5); LTKK_DECLARE(6); LTKK_DECLARE(7);
SamplerState sampler_LTKKPage0, sampler_LTKKPage1;

#define LTKK_READ(n,s) _LTKKPage##n.SampleGrad(sampler_LTKKPage##s,coord,dx,dy)
#define LTKK_LEVEL(n,s) _LTKKPage##n.SampleLevel(sampler_LTKKPage##s,coord,lod)
#define LTKK_PICK(op,a,b,c,d,e,f,g) \
    [branch] if(code < 512) { \
        [branch] if(code < 256) result=op(a,a); else result=op(b,a); \
    } else [branch] if(code < 1024) { \
        [branch] if(code < 768) result=op(c,a); else result=op(d,a); \
    } else { \
        [branch] if(code < 1280) result=op(e,a); \
        else [branch] if(code < 1536) result=op(f,a); else result=op(g,a); \
    }

float4 LTKKRead(float route, bool clampUV, float2 uv, float2 dx, float2 dy,
                bool useLevel, float lod, float4 fallback)
{
    float4 result = fallback;
    [branch] if(route >= 0.5)
    {
        uint code = uint(route - 1);
        float3 coord = float3(uv, (code & 255) >> 2);
        if (useLevel)
        {
            if (clampUV) { LTKK_PICK(LTKK_LEVEL,1,3,5,7,6,4,2) }
            else { LTKK_PICK(LTKK_LEVEL,0,2,4,6,7,5,3) }
        }
        else
        {
            if (clampUV) { LTKK_PICK(LTKK_READ,1,3,5,7,6,4,2) }
            else { LTKK_PICK(LTKK_READ,0,2,4,6,7,5,3) }
        }
    }
    return result;
}

float4 LTKKMask(float4 texel,float route)
{
    // All fallback values use the red component, including an empty scalar slot.
    return texel[uint(max(0.0,route-1.0)) & 3].xxxx;
}
// Shadow colors double as LUTs. Clamp to texel centers at level zero;
// the material might not have any clamp page for a shared sampler.
#define LTKK_LUT(n,s) LTKKLut##n(coord)
#define LTKK_LUT_FN(n) \
float4 LTKKLut##n(float3 coord) { \
    uint w,h,layers; _LTKKPage##n.GetDimensions(w,h,layers); \
    float2 edge=0.5/float2(w,h); \
    coord.xy=clamp(coord.xy,edge,1-edge); \
    return _LTKKPage##n.SampleLevel(sampler_LTKKPage0,coord,0); \
}
LTKK_LUT_FN(0) LTKK_LUT_FN(2) LTKK_LUT_FN(4) LTKK_LUT_FN(6)
LTKK_LUT_FN(7) LTKK_LUT_FN(5) LTKK_LUT_FN(3)
float4 LTKKShadowLut(float route,float2 uv)
{
    float4 result=float4(0,0,0,0);
    [branch] if(route>=0.5)
    {
        uint code=uint(route-1);
        float3 coord=float3(uv,(code & 255)>>2);
        LTKK_PICK(LTKK_LUT,0,2,4,6,7,5,3)
    }
    return result;
}
#undef LTKK_LUT_FN
#undef LTKK_LUT
#undef LTKK_PICK
#undef LTKK_READ
#undef LTKK_LEVEL
#undef LTKK_DECLARE
#endif
