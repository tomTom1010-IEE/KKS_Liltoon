using UnityEngine;

namespace LilToon.KK
{
    // Unity 5.6's D3D11 loader only associates SamplerState with a bound SRV.
    // Three tiny, mip-capable global carriers keep imported ME textures immutable.
    public static class DirectSamplers
    {
        static readonly string[] Names = {"_LTKKRepeat","_LTKKClamp","_LTKKNormal"};
        static readonly Texture2D[] Carriers = new Texture2D[Names.Length];
        static readonly Texture[] Previous = new Texture[Names.Length];
        static int users;
        public static void Acquire()
        {
            if (users++ != 0) return;
            for (int i=0;i<Names.Length;i++) {
                Previous[i]=Shader.GetGlobalTexture(Names[i]);
                var t=new Texture2D(4,4,TextureFormat.RGBA32,true,true);
                Carriers[i]=t;
                t.hideFlags=HideFlags.HideAndDontSave;
                t.name=Names[i];
                t.wrapMode=i==1?TextureWrapMode.Clamp:TextureWrapMode.Repeat;
                t.filterMode=i==2?FilterMode.Trilinear:FilterMode.Bilinear;
                t.anisoLevel=i==2?8:0;
                t.SetPixels(new Color[16]);
                t.Apply(true,true);
                Shader.SetGlobalTexture(Names[i],t);
            }
        }
        public static void Release()
        {
            if(users<=0 || --users!=0)return;
            for(int i=0;i<Names.Length;i++){
                if(Shader.GetGlobalTexture(Names[i])==Carriers[i])
                    Shader.SetGlobalTexture(Names[i],Previous[i]);
                if(Carriers[i])Object.Destroy(Carriers[i]);
                Carriers[i]=null;
                Previous[i]=null;
            }
        }
    }
}
