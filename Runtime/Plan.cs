using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace LilToon.KK
{
    public enum InputEncoding { Auto, Linear8, SRgb8 }
    // Metadata may arrive before a material is visible. Holding the texture
    // here either leaks the original or forces us to forget it too early.
    internal sealed class SourceHints
    {
        sealed class Entry
        {
            public WeakReference Owner;
            public InputEncoding Encoding;
            public bool Live;
        }
        readonly Dictionary<int,Entry> table=new Dictionary<int,Entry>();
        readonly List<int> dead=new List<int>();
        readonly List<Entry> live=new List<Entry>();
        Entry Get(Texture t,bool create)
        {
            Entry entry;
            if(!t)return null;
            int id=t.GetInstanceID();
            if(table.TryGetValue(id,out entry)){
                if(ReferenceEquals(entry.Owner.Target,t))return entry;
                if(entry.Live)live.Remove(entry);
                table.Remove(id);
            }
            if(!create)return null;
            entry=new Entry {Owner=new WeakReference(t)};
            table.Add(id,entry);
            return entry;
        }
        public InputEncoding Encoding(Texture t)
        {
            var e=table.Count==0?null:Get(t,false);
            return e!=null?e.Encoding:InputEncoding.Auto;
        }
        public bool Set(Texture t,InputEncoding encoding)
        {
            var e=Get(t,encoding!=InputEncoding.Auto);
            if(e==null || e.Encoding==encoding)return false;
            e.Encoding=encoding;
            if(!e.Live && encoding==InputEncoding.Auto)table.Remove(t.GetInstanceID());
            return true;
        }
        public void SetLive(Texture t,bool enabled)
        {
            var e=Get(t,enabled);
            if(e==null || e.Live==enabled)return;
            e.Live=enabled;
            if(enabled)live.Add(e);
            else{
                live.Remove(e);
                if(e.Encoding==InputEncoding.Auto)table.Remove(t.GetInstanceID());
            }
        }
        public int Count {get {return live.Count;}}
        public Texture Live(int i){return live[i].Owner.Target as Texture;}
        public void Prune()
        {
            foreach(var pair in table)if(!(pair.Value.Owner.Target as Texture))dead.Add(pair.Key);
            foreach(int key in dead){
                var e=table[key];if(e.Live)live.Remove(e);
                table.Remove(key);
            }
            dead.Clear();
        }
        public void Clear(){live.Clear();table.Clear();dead.Clear();}
    }

    internal struct Format : IEquatable<Format>
    {
        internal int Width, Height, Levels;
        internal bool Gamma, Clamp;
        internal RenderTextureFormat Storage;
        internal int ScalarWidth { get { return Gamma ? 3 : 4; } }
        internal long Bytes {
            get {
                long pixels = 0;
                for(int l=0;l<Levels;l++) pixels+=(long)Math.Max(1,Width>>l)*Math.Max(1,Height>>l);
                return pixels*(Storage==RenderTextureFormat.ARGBFloat ? 16 : Storage==RenderTextureFormat.ARGBHalf ? 8 : 4);
            }
        }
        public bool Equals(Format other)
        {
            return Width==other.Width && Height==other.Height && Levels==other.Levels &&
                Gamma==other.Gamma && Clamp==other.Clamp && Storage==other.Storage;
        }

        public static int Mips(int w,int h)
        {
            int n=1;
            for(int i=Math.Max(w,h);i>1;i>>=1)n++;
            return n;
        }
        internal static bool Describe(Texture input,bool clamp,InputEncoding encoding,bool compact,int maxEdge,
                                      out Format f,out int skip)
        {
            skip=0;
            if(!DescribeBase(input,clamp,encoding,compact,out f))return false;
            while(maxEdge>0 && f.Levels>1 && Math.Max(f.Width,f.Height)>maxEdge){
                f.Width=Math.Max(1,f.Width>>1);f.Height=Math.Max(1,f.Height>>1);
                skip++;f.Levels--;
            }
            return true;
        }
        static bool DescribeBase(Texture input,bool clamp,InputEncoding encoding,bool compact,out Format f)
        {
            f=new Format();
            if(!input || input.dimension!=TextureDimension.Tex2D) return false;
            f.Width=input.width; f.Height=input.height; f.Clamp=clamp;
            if(f.Width<=0 || f.Height<=0)return false;
            int levels=Mips(f.Width,f.Height);
            var rt=input as RenderTexture;
            if(rt) {
                if(!rt.IsCreated() || rt.antiAliasing!=1)return false;
                f.Levels=rt.useMipMap ? levels : 1;
                f.Storage=rt.format;
                if(f.Storage==RenderTextureFormat.ARGB32)f.Gamma=rt.sRGB;
                else if(f.Storage!=RenderTextureFormat.ARGBHalf && f.Storage!=RenderTextureFormat.ARGBFloat)
                    return false;
                return true;
            }
            var image=input as Texture2D;
            if(!image || (image.mipmapCount!=1 && image.mipmapCount!=levels))return false;
            f.Levels=image.mipmapCount;
            // Unity 5.6 does not expose the sRGB flag for Texture2D at runtime.
            // With no provenance, preserve shader-visible values via Load into half,
            // rather than copying unknown raw bits into a linear 8-bit resource.
            if(encoding!=InputEncoding.Auto && image.format==TextureFormat.RGBA32) {
                f.Gamma=encoding==InputEncoding.SRgb8;
                f.Storage=RenderTextureFormat.ARGB32;
            } else if(compact && Compactable(image.format)) {
                f.Storage=RenderTextureFormat.ARGB32;
            } else {
                f.Storage=image.format==TextureFormat.RGBAFloat || image.format==TextureFormat.RFloat ||
                    image.format==TextureFormat.RGFloat ? RenderTextureFormat.ARGBFloat : RenderTextureFormat.ARGBHalf;
            }
            return true;
        }
        static bool Compactable(TextureFormat f)
        {
            switch(f){
                case TextureFormat.RGBA32:case TextureFormat.RGB24:case TextureFormat.ARGB32:
                case TextureFormat.BGRA32:case TextureFormat.DXT1:case TextureFormat.DXT5:
                case TextureFormat.DXT1Crunched:case TextureFormat.DXT5Crunched:
                case TextureFormat.BC7:case TextureFormat.Alpha8:case TextureFormat.R8:return true;
                default:return false;
            }
        }
    }

    internal sealed class Slice
    {
        internal readonly Texture[] Input=new Texture[4];
        internal readonly int[] BaseLevel=new int[4];
        internal bool Packed, Convert;
        internal bool Matches(Slice other)
        {
            if(Packed!=other.Packed || Convert!=other.Convert)return false;
            for(int j=0;j<4;j++)if(!ReferenceEquals(Input[j],other.Input[j]) || BaseLevel[j]!=other.BaseLevel[j])return false;
            return true;
        }
        internal bool Uses(Texture t)
        {
            for(int j=0;j<4;j++)if(ReferenceEquals(Input[j],t))return true;
            return false;
        }
    }

    internal sealed class PagePlan
    {
        internal readonly Format Format;
        internal readonly Slice[] Slices;
        internal long Cost {get { return (Format.Bytes*Slices.Length+65535L)&~65535L; }}
        internal PagePlan(Format format,Slice[] slices)
        {
            Format=format;Slices=slices;
        }
        internal bool Fits(PagePlan other)
        {
            return Format.Equals(other.Format) && Slices.Length==other.Slices.Length;
        }
        internal bool Matches(PagePlan other)
        {
            if(!Fits(other))return false;
            for(int i=0;i<Slices.Length;i++)if(!Slices[i].Matches(other.Slices[i]))return false;
            return true;
        }
    }

    internal sealed class Plan
    {
        // Banks 0/1 own the samplers. Use 0,2,4,6 / 1,3,5,7 normally.
        // Borrow unused banks from the opposite end for asymmetric layouts.
        // A route is zero (use the ShaderLab default) or 1 + bank*256 + slice*4 + channel.
        internal readonly PagePlan[] Pages=new PagePlan[Layout.MaxPages];
        internal readonly int[] Routes;
        internal int Unsupported, LargestMipEdge;
        internal readonly bool Overflow;
        internal static int Physical(int bank,bool clamp)
        {
            return (bank<4 ? bank*2 : 7-(bank-4)*2) ^ (clamp?1:0);
        }
        static int Borrow(int demand,int peer)
        {
            // The peer's sampler bank is never available for loan.
            return Math.Min(Math.Max(0,demand-4),Math.Max(0,4-Math.Max(1,peer)));
        }
        sealed class Group
        {
            public Format Format;
            public readonly List<Slice> Slices=new List<Slice>();
            public int Pages=1;
            public int Capacity {get {return (Slices.Count+Pages-1)/Pages;}}
        }

        internal Plan(Layout layout,Texture[] inputs,SourceHints hints,int preferredDepth,
                      ulong activeSlots=ulong.MaxValue,bool compact=false,int maxEdge=0)
        {
            Routes=new int[layout.Count];
            var groups=new List<Group>();
            var target=new Slice[layout.Count];
            var component=new int[layout.Count];
            // Do color first: a control referencing a color input can reuse its R.
            for(int pass=0;pass<2;pass++)for(int i=0;i<inputs.Length;i++){
                var slot=layout[i];
                var t=inputs[i];
                if(!t || (activeSlots&(1UL<<i))==0 || slot.Scalar!=(pass==1))continue;
                var hint=hints.Encoding(t);
                Format f;int skip;
                if(!Format.Describe(t,slot.Clamp,hint,compact,maxEdge,out f,out skip))continue;
                if(f.Levels>1)LargestMipEdge=Math.Max(LargestMipEdge,Math.Max(f.Width,f.Height));
                Group group=null;
                for(int j=0;j<groups.Count;j++)if(groups[j].Format.Equals(f)){group=groups[j];break;}
                if(group==null){group=new Group {Format=f};groups.Add(group);}
                Slice spare=null;
                int free=0;
                foreach(var candidate in group.Slices){
                    int n=candidate.Packed?f.ScalarWidth:1;
                    for(int c=0;c<n;c++){
                        if(ReferenceEquals(t,candidate.Input[c])){target[i]=candidate;component[i]=c;break;}
                        if(slot.Scalar && candidate.Packed && candidate.Input[c]==null && spare==null){
                            spare=candidate;free=c;
                        }
                    }
                    if(target[i]!=null)break;
                }
                if(target[i]!=null)continue;
                if(spare==null){spare=new Slice {Packed=slot.Scalar};group.Slices.Add(spare);}
                spare.Input[free]=t;spare.BaseLevel[free]=skip;target[i]=spare;component[i]=free;
                // Never copy raw sRGB bits to a linear page. The optional
                // compact path always decodes with the original SRV first.
                if(!slot.Scalar && t is Texture2D && hint==InputEncoding.Auto &&
                    f.Storage==RenderTextureFormat.ARGB32)spare.Convert=true;
            }
            int clamps=0;
            foreach(var group in groups)if(group.Format.Clamp)clamps++;
            int repeats=groups.Count-clamps;
            Overflow=groups.Count>Layout.MaxPages || repeats>=Layout.MaxPages || clamps>=Layout.MaxPages;
            int splitPoint=4+Borrow(repeats,clamps)-Borrow(clamps,repeats);
            for(int mode=0;mode<2;mode++){
                var active=groups.FindAll(g=>g.Format.Clamp==(mode==1));
                int max=mode==0?splitPoint:Layout.MaxPages-splitPoint;
                // Give spare banks to the largest allocations, never stretch a small
                // map to the size of another source just to fit it into an array.
                for(int used=active.Count;used<max;used++){
                    Group split=null;
                    foreach(var g in active)
                        if(g.Capacity>preferredDepth && (split==null ||
                           g.Capacity*g.Format.Bytes>split.Capacity*split.Format.Bytes))split=g;
                    if(split==null)break;
                    split.Pages++;
                }
                int bank=0;
                foreach(var group in active){
                    int step=group.Capacity;
                    for(int start=0;start<group.Slices.Count;start+=step){
                        int depth=Math.Min(step,group.Slices.Count-start);
                        if(bank>=max)break;
                        var slices=group.Slices.GetRange(start,depth).ToArray();
                        Pages[Physical(bank,mode==1)]=new PagePlan(group.Format,slices);
                        for(int l=0;l<depth;l++)for(int i=0;i<layout.Count;i++)
                            if(ReferenceEquals(target[i],slices[l]))Routes[i]=1+bank*256+l*4+component[i];
                        bank++;
                    }
                }
            }
            // Count public slots, not slices: several masks can share a layer.
            for(int i=0;i<Routes.Length;i++)
                if(Routes[i]==0 && inputs[i] && (activeSlots&(1UL<<i))!=0)Unsupported++;
        }
    }
}
