using System;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

namespace LilToon.KK
{
    internal sealed class Upload : IDisposable
    {
        readonly Material pack;
        static readonly int[] Inputs={
            Shader.PropertyToID("_R"),Shader.PropertyToID("_G"),
            Shader.PropertyToID("_B"),Shader.PropertyToID("_A")
        };
        static readonly int Level=Shader.PropertyToID("_Level");
        static Shader helper;
        static Texture2D pattern,packedNormal;
        static readonly int Texture2=Shader.PropertyToID("_Texture2"),Texture3=Shader.PropertyToID("_Texture3"),
            CustomPattern=Shader.PropertyToID("_LiquidPatternTex"),CustomNormal=Shader.PropertyToID("_LiquidNormalMap");
        static Shader Load(bool liquid=false)
        {
            if(helper && (!liquid || pattern && packedNormal))return helper;
            using(var stream=typeof(Upload).Assembly.GetManifestResourceStream("LilToon.KK.Pack")){
                if(stream==null)throw new InvalidOperationException("Missing embedded KK56 pack helper");
                using(var reader=new BinaryReader(stream)){
                    var bundle=AssetBundle.LoadFromMemory(reader.ReadBytes(checked((int)stream.Length)));
                    if(!bundle)throw new InvalidOperationException("Invalid KK56 pack helper");
                    try{
                        if(!helper)helper=bundle.LoadAsset<Shader>("LTKKPack");
                        if(liquid){
                            if(!pattern)pattern=bundle.LoadAsset<Texture2D>("LiquidPatternRG");
                            if(!packedNormal)packedNormal=bundle.LoadAsset<Texture2D>("LiquidNormalPacked");
                            if(!pattern || !packedNormal)throw new InvalidOperationException("Incomplete liquid defaults");
                        }
                    }
                    finally{bundle.Unload(false);}
                }
            }
            return helper;
        }
        // SetShader does not copy the source prefab's saved textures. Only fill
        // an absent value on our two marked shaders; game/ME assignments win.
        internal static void FillLiquid(Material m)
        {
            bool p=!m.GetTexture(Texture2), n=!m.GetTexture(Texture3);
            bool cp=m.HasProperty(CustomPattern) && !m.GetTexture(CustomPattern);
            bool cn=m.HasProperty(CustomNormal) && !m.GetTexture(CustomNormal);
            if(!p && !n && !cp && !cn)return;
            Load(true);
            if(p)m.SetTexture(Texture2,pattern);
            if(n)m.SetTexture(Texture3,packedNormal);
            if(cp)m.SetTexture(CustomPattern,pattern);
            if(cn)m.SetTexture(CustomNormal,packedNormal);
        }
        internal Upload(Shader shader)
        {
            if(!shader)shader=Load();
            if(!shader || !shader.isSupported || !SystemInfo.supports2DArrayTextures ||
               SystemInfo.graphicsDeviceType!=GraphicsDeviceType.Direct3D11)
                throw new NotSupportedException("KK56 packing requires D3D11 texture arrays");
            pack=new Material(shader){hideFlags=HideFlags.HideAndDontSave};
        }
        internal static RenderTexture Allocate(PagePlan plan,FilterMode filter)
        {
            var f=plan.Format;
            if(!SystemInfo.SupportsRenderTextureFormat(f.Storage))throw new NotSupportedException(f.Storage.ToString());
            var t=new RenderTexture(f.Width,f.Height,0,f.Storage,
                f.Gamma?RenderTextureReadWrite.sRGB:RenderTextureReadWrite.Linear);
            try{
                t.name="LTKK private page";
                t.hideFlags=HideFlags.HideAndDontSave;
                t.dimension=TextureDimension.Tex2DArray;
                t.volumeDepth=plan.Slices.Length;
                t.useMipMap=f.Levels>1;
                t.autoGenerateMips=false;
                t.filterMode=filter;t.anisoLevel=0;
                t.wrapMode=f.Clamp?TextureWrapMode.Clamp:TextureWrapMode.Repeat;
                if(!t.Create() || t.sRGB!=f.Gamma || t.format!=f.Storage)
                    throw new InvalidOperationException("Cannot allocate requested array format");
                return t;
            }catch{Release(t);throw;}
        }
        static bool CanCopy(Texture source,Format f)
        {
            if(source is RenderTexture)return true;
            var t=source as Texture2D;
            return t && (SystemInfo.copyTextureSupport&CopyTextureSupport.TextureToRT)!=0 &&
                ((t.format==TextureFormat.RGBA32 && f.Storage==RenderTextureFormat.ARGB32) ||
                 (t.format==TextureFormat.RGBAHalf && f.Storage==RenderTextureFormat.ARGBHalf) ||
                 (t.format==TextureFormat.RGBAFloat && f.Storage==RenderTextureFormat.ARGBFloat));
        }

        internal void Write(PagePlan plan,RenderTexture target,int layer)
        {
            var src=plan.Slices[layer];
            if(!src.Packed && !src.Convert && CanCopy(src.Input[0],plan.Format)){
                // ME's import Blit can leave the source bound. Unity 5.6 finishes
                // automatic mips on a target change, not on CopyTexture.
                var rt=src.Input[0] as RenderTexture;
                bool unbind=rt && rt.useMipMap && rt.autoGenerateMips && RenderTexture.active==rt;
                try{
                    if(unbind)RenderTexture.active=null;
                    if(src.BaseLevel[0]==0)Graphics.CopyTexture(src.Input[0],0,target,layer);
                    else for(int mip=0;mip<plan.Format.Levels;mip++)
                        Graphics.CopyTexture(src.Input[0],0,mip+src.BaseLevel[0],target,layer,mip);
                }finally{
                    if(unbind)RenderTexture.active=rt;
                }
                return;
            }
            // Sample the original levels, never rebuild imported mip chains.
            var prev=RenderTexture.active;
            bool srgb=GL.sRGBWrite;
            try{
                GL.sRGBWrite=plan.Format.Gamma;
                Vector4 levels=Vector4.zero;
                for(int j=0;j<4;j++){
                    int index=src.Input[j]?j:0;
                    pack.SetTexture(Inputs[j],src.Input[index]);
                    levels[j]=src.BaseLevel[index];
                }
                for(int mip=0;mip<plan.Format.Levels;mip++){
                    Graphics.SetRenderTarget(target,mip,CubemapFace.Unknown,layer);
                    pack.SetVector(Level,levels+Vector4.one*mip);
                    if(!pack.SetPass(src.Packed?0:1))throw new InvalidOperationException("Pack pass unavailable");
                    Graphics.DrawProcedural(MeshTopology.Triangles,3,1);
                }
            }finally{
                for(int j=0;j<4;j++)pack.SetTexture(Inputs[j],null);
                GL.sRGBWrite=srgb;
                RenderTexture.active=prev;
            }
        }
        internal static void Release(RenderTexture t)
        {
            if(!t)return;
            if(RenderTexture.active==t)RenderTexture.active=null;
            t.Release();
            Drop(t);
        }
        internal static void Drop(Object obj)
        {
            if(Application.isPlaying)Object.Destroy(obj);
            else Object.DestroyImmediate(obj);
        }
        public void Dispose(){if(pack)Drop(pack);}
    }
}
