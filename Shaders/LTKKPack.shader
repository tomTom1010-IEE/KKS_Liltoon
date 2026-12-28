Shader "Hidden/LilToonKK56/Pack"
{
    Properties
    {
        _R ("R",2D)="black"{}
        _G ("G",2D)="black"{}
        _B ("B",2D)="black"{}
        _A ("A",2D)="black"{}
    }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        CGINCLUDE
        Texture2D _R, _G, _B, _A;
        float4 _Level;
        float4 vert(uint i:SV_VertexID):SV_POSITION
        {
            return float4(i==1?3:-1,i==2?3:-1,0,1);
        }
        float4 channels(float4 p:SV_POSITION):SV_Target
        {
            return float4(_R.Load(int3(p.xy,_Level.x)).r,_G.Load(int3(p.xy,_Level.y)).r,
                          _B.Load(int3(p.xy,_Level.z)).r,_A.Load(int3(p.xy,_Level.w)).r);
        }
        float4 color(float4 p:SV_POSITION):SV_Target
        {
            return _R.Load(int3(p.xy,_Level.x));
        }
        ENDCG
        Pass
        {
            CGPROGRAM
            #pragma only_renderers d3d11
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment channels
            ENDCG
        }
        Pass
        {
            CGPROGRAM
            #pragma only_renderers d3d11
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment color
            ENDCG
        }
    }
    Fallback Off
}
