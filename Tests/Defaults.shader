Shader "Hidden/LTKK/TestDefaults" {
    Properties {
        [Normal] _BumpMap ("Normal", 2D) = "bump" {}
        _Texture3 ("Packed", 2D) = "bump" {}
        _Gray ("Gray", 2D) = "gray" {}
        _Black ("Black", 2D) = "black" {}
    }
    SubShader {
        Pass {
            Cull Off ZTest Always ZWrite Off
            CGPROGRAM
            #pragma target 5.0
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"
            Texture2D _BumpMap, _Texture3, _Gray, _Black;
            SamplerState sampler_BumpMap;
            float4 frag(v2f_img input) : SV_Target {
                uint w,h,levels;
                _BumpMap.GetDimensions(0,w,h,levels);
                if (input.uv.x<.2) return float4(w,h,levels,1);
                if (input.uv.x<.4) return _BumpMap.SampleLevel(sampler_BumpMap,input.uv,0);
                if (input.uv.x<.6) return _Texture3.SampleLevel(sampler_BumpMap,input.uv,0);
                if (input.uv.x<.8) return _Gray.SampleLevel(sampler_BumpMap,input.uv,0);
                return _Black.SampleLevel(sampler_BumpMap,input.uv,0);
            }
            ENDCG
        }
    }
}
