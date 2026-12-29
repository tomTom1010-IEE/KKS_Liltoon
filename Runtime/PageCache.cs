using System;
using System.Collections.Generic;
using UnityEngine;
using Clock=System.Diagnostics.Stopwatch;

namespace LilToon.KK
{
    public sealed class Limits
    {
        public static int DefaultMiB {
            get {
                int total=SystemInfo.graphicsMemorySize;
                return total>=8192?768:total>=4096?512:256;
            }
        }
        public long ResidentBytes = (long)DefaultMiB<<20;
        public long BytesPerFrame = 20L<<20;
        public int UploadsPerFrame = 4;
        public int AllocationsPerFrame = 1;
        public int RefreshAllocationsPerFrame = 2;
        public int PlansPerFrame = 4;
        public int SettleFrames;
        public int PreferredDepth = 4;
        public double Milliseconds = 1.25;
        public FilterMode Filter = FilterMode.Bilinear;
        public bool CompactUnknown8;
        public int MaxCachedEdge;
        public bool LowerMipsOnPressure = true;
        public bool FlushRetired = true;
        public Action<string> Warning;
        internal Limits Snapshot()
        {
            if(ResidentBytes<65536 || BytesPerFrame<=0 || UploadsPerFrame<1 ||
               AllocationsPerFrame<1 || RefreshAllocationsPerFrame<1 || PlansPerFrame<1 || SettleFrames<0 || SettleFrames>8 || PreferredDepth<1 || Milliseconds<=0 || MaxCachedEdge<0 ||
               double.IsNaN(Milliseconds) || double.IsInfinity(Milliseconds))throw new ArgumentException("Invalid cache limits");
            return (Limits)MemberwiseClone();
        }
    }

    public struct Counters
    {
        public int Materials, Pages, Waiting, Blocked, Unsupported, Reduced;
        public int Allocated, Uploaded, Shared, Reused, Failed, Released;
        public int LastUploads, LastAllocations, LastPlans, Flushes;
        public double FlushMs;
        public long Resident, Peak, LastUploadBytes;
        public double LastMilliseconds, LastPlanMs, LastAllocateMs, LastWriteMs;
    }

    // All methods must be called on the Unity main thread. Neither originals
    // nor their sampling parameters belong to this cache.
    public sealed class PageCache : IDisposable
    {
        sealed class Binding
        {
            public readonly Material Owner;
            public readonly Shader Shader;
            public readonly Layout Layout;
            public readonly Texture[] Inputs;
            public readonly ulong Gates;
            public ulong Active;
            public readonly Page[] Pages=new Page[Layout.MaxPages];
            public readonly Vector4[] Published;
            public Plan Plan;
            public bool Check, Replan, Publish, Repair, Refresh, Waking;
            public int LastChecked, LastValidation, SettleStart, SettleUntil;
            public int Reduction, LastChoice, Downshift;
            public long ChoiceSize;
            public Plan Upgrade;
            public int UpgradeBank, UpgradeEdge;
            public Page Staging;
            public Binding(Material m, Layout l)
            {
                Owner=m; Shader=m.shader; Layout=l;
                for(int i=0;i<l.Switches.Length;i++)if(m.HasProperty(l.Switches[i]))Gates|=1UL<<i;
                Inputs=new Texture[l.Count];Published=new Vector4[(l.Count+3)/4];
                Check=Replan=Publish=Repair=true;
            }
        }
        sealed class Page
        {
            public readonly List<Binding> Users = new List<Binding>();
            public readonly LinkedListNode<Page> Node;
            public PagePlan Plan;
            public RenderTexture Texture;
            public bool Blocked,Failed;
            public ulong Pending, Valid;
            public int Cursor;
            public Page(PagePlan plan)
            {
                Plan=plan;Node=new LinkedListNode<Page>(this);Pending=Mask;
            }
            public ulong Mask {get {return ulong.MaxValue>>(64-Plan.Slices.Length);}}
        }

        readonly Dictionary<Material,Binding> materials=new Dictionary<Material,Binding>();
        readonly List<Binding> list=new List<Binding>();
        readonly Queue<Binding> priority=new Queue<Binding>();
        readonly List<Page> pages=new List<Page>();
        readonly LinkedList<Page> queue=new LinkedList<Page>();
        readonly LinkedList<Page> visible=new LinkedList<Page>();
        readonly SourceHints hints=new SourceHints();
        readonly Limits limits;
        readonly Upload gpu;
        readonly int[] pageIds=new int[Layout.MaxPages];
        readonly int[] indexIds=new int[Layout.MaxSlots/4];
        Counters stats;
        bool disposed,stalled;
        int poll,epoch,planCursor,lastFlush;
        long retired;
        public Counters Stats {
            get {
                var s=stats;s.Materials=list.Count;s.Pages=pages.Count;s.Waiting=queue.Count+visible.Count;
                return s;
            }
        }
        public PageCache(Limits settings=null, Shader helper=null)
        {
            limits=(settings??new Limits()).Snapshot();
            gpu=new Upload(helper);
            for(int i=0;i<pageIds.Length;i++)pageIds[i]=Shader.PropertyToID(Layout.PagePrefix+i);
            for(int i=0;i<indexIds.Length;i++)indexIds[i]=Shader.PropertyToID(Layout.IndexPrefix+i);
        }
        void Warn(string text){if(limits.Warning!=null)limits.Warning(text);}

        // Optional during a loading screen. Exercise both D3D11 copy and pack
        // paths without touching the registry, stats or any user texture.
        public void Prime(bool srgb=true)
        {
            if(disposed)throw new ObjectDisposedException("PageCache");
            var l=new Layout(56999,"Prime",new Slot("_R",false,false,SlotDefault.White),
                new Slot("_G",true,false,SlotDefault.White));
            var pixels=new Texture2D[2];
            var known=new SourceHints();
            RenderTexture target=null;
            try{
                for(int i=0;i<2;i++){
                    pixels[i]=new Texture2D(4,4,TextureFormat.RGBA32,true,!srgb);
                    pixels[i].Apply(true,true);
                    known.Set(pixels[i],srgb?InputEncoding.SRgb8:InputEncoding.Linear8);
                }
                var p=new Plan(l,pixels,known,4).Pages[0];
                if(p.Cost>limits.ResidentBytes-stats.Resident)return;
                target=Upload.Allocate(p,limits.Filter);
                for(int i=0;i<p.Slices.Length;i++)gpu.Write(p,target,i);
            }finally{
                Upload.Release(target);
                foreach(var t in pixels)if(t)Upload.Drop(t);
            }
        }

        // For raw Texture2D only. ME render textures carry their own sRGB flag.
        public void SetEncoding(Texture2D texture,InputEncoding encoding)
        {
            if(!texture)throw new ArgumentNullException("texture");
            if(hints.Set(texture,encoding))Invalidate(texture);
        }
        public void SetLive(Texture t,bool enabled)
        {
            if(!t)throw new ArgumentNullException("texture");
            hints.SetLive(t,enabled);
            if(!enabled)Invalidate(t);
        }
        public void Invalidate(Texture texture)
        {
            if(ReferenceEquals(texture,null))return;
            foreach(var b in list)
                for(int i=0;i<b.Inputs.Length;i++)if(ReferenceEquals(b.Inputs[i],texture)){
                    b.Check=b.Replan=true;break;
                }
            Dirty(texture);
        }
        void Dirty(Texture t)
        {
            foreach(var page in pages) {
                for(int i=0;i<page.Plan.Slices.Length;i++)if(page.Plan.Slices[i].Uses(t))
                    page.Pending|=1UL<<i;
                if(page.Pending!=0)Enqueue(page);
            }
        }
        // Signals changes to inputs, not ST. The shader reads ST from the public slot.
        public void Changed(Material m)
        {
            Binding b;
            if(m && materials.TryGetValue(m,out b))b.Check=true;
        }
        // Coalesce ME reads in one frame. Only a new or newly visible material
        // may skip settling; normal slot additions still use SettleFrames.
        internal void Refresh(Material m,bool waking)
        {
            Binding b;
            if(!materials.TryGetValue(m,out b))return;
            b.Waking|=waking;
            if(!b.Refresh){
                b.Refresh=b.Check=true;
                priority.Enqueue(b);
            }
        }
        public bool Track(Material m,Layout layout)
        {
            if(disposed)throw new ObjectDisposedException("PageCache");
            if(!m || layout==null)return false;
            Binding b;
            if(materials.TryGetValue(m,out b)){
                if(b.Layout==layout && b.Shader==m.shader)return true;
                Forget(m);
            }
            if(!layout.Accepts(m))return false;
            b=new Binding(m,layout);
            // A material clone may inherit another instance's hidden page refs.
            // Do not allow it to sample unowned slices while it waits for planning.
            Clear(b);
            materials.Add(m,b);list.Add(b);
            return true;
        }
        public bool Ready(Material m)
        {
            Binding b;
            if(!m || !materials.TryGetValue(m,out b) || b.Owner.shader!=b.Shader || b.Owner.GetFloat(Layout.Marker)!=b.Layout.Key || b.Upgrade!=null ||
                b.Check || b.Plan==null || b.Plan.Unsupported!=0)return false;
            foreach(var p in b.Pages)if(p!=null && (!p.Texture || !p.Texture.IsCreated() || p.Pending!=0 || p.Blocked || p.Failed))return false;
            return true;
        }
        void Clear(Binding b)
        {
            var m=b.Owner;
            if(!m || !m.HasProperty(Layout.Marker))return;
            for(int i=0;i<pageIds.Length;i++)if(m.HasProperty(pageIds[i]))m.SetTexture(pageIds[i],null);
            for(int i=0;i<b.Published.Length;i++)if(m.HasProperty(indexIds[i]))m.SetVector(indexIds[i],Vector4.zero);
        }
        public void Forget(Material m)
        {
            Binding b;
            if(ReferenceEquals(m,null)||!materials.TryGetValue(m,out b))return;
            b.Refresh=false;
            Clear(b);
            CancelUpgrade(b);
            if(b.Plan!=null)stats.Unsupported-=b.Plan.Unsupported;
            if(b.Reduction!=0)stats.Reduced--;
            foreach(var p in b.Pages)if(p!=null)Drop(p,b);
            materials.Remove(m);list.Remove(b);
        }
        void Drop(Page p,Binding owner)
        {
            p.Users.Remove(owner);
            if(p.Users.Count!=0)return;
            if(p.Node.List!=null)p.Node.List.Remove(p.Node);
            if(p.Blocked)stats.Blocked--;
            pages.Remove(p);
            Release(p);
        }
        void Release(Page page)
        {
            if(!ReferenceEquals(page.Texture,null)){
                Upload.Release(page.Texture);page.Texture=null;
                stats.Resident-=page.Plan.Cost;stats.Released++;
                retired+=page.Plan.Cost;
            }
        }
        // Some Unity 5.6 D3D11 devices defer destroying released textures
        // until the next command submission. Batch this, never read back.
        void SubmitRetired(bool force)
        {
            if(!limits.FlushRetired || retired==0)return;
            if(!force && retired<(32L<<20) && stats.Resident!=0 && epoch-lastFlush<60)return;
            long start=Clock.GetTimestamp();
            GL.Flush();
            stats.FlushMs+=Elapsed(start);stats.Flushes++;
            retired=0;lastFlush=epoch;
        }
        void Enqueue(Page p)
        {
            if(p.Node.List==null && !p.Failed)queue.AddLast(p.Node);
        }
        void Flag(Page p)
        {
            foreach(var user in p.Users)user.Publish=true;
        }
        Page Acquire(Binding b,Page previous,PagePlan target)
        {
            if(previous!=null && target!=null && !previous.Failed && previous.Plan.Matches(target))return previous;
            if(target!=null)foreach(var p in pages){
                if(p.Failed || !p.Plan.Matches(target))continue;
                if(previous!=null)Drop(previous,b);
                p.Users.Add(b);stats.Shared++;
                return p;
            }
            // Only the exclusive owner may overwrite in place. A shared page
            // always detaches first, even when the replacement has the same size.
            if(previous!=null && target!=null && !previous.Failed && previous.Users.Count==1 &&
               previous.Plan.Fits(target)){
                for(int i=0;i<target.Slices.Length;i++)
                    if(!previous.Plan.Slices[i].Matches(target.Slices[i])){
                        previous.Pending|=1UL<<i;
                        previous.Valid&=~(1UL<<i);
                    }
                previous.Plan=target;
                Enqueue(previous);stats.Reused++;
                return previous;
            }
            if(previous!=null)Drop(previous,b);
            if(target==null)return null;
            var created=new Page(target);
            created.Users.Add(b);pages.Add(created);Enqueue(created);
            return created;
        }
        // A RenderTexture may be released or resized without changing its
        // managed reference. Never submit a stale CopyTexture operation.
        bool ValidSource(PagePlan page,Slice slice)
        {
            for(int j=0;j<4;j++){
                var t=slice.Input[j];
                if(ReferenceEquals(t,null))continue;
                var hint=hints.Encoding(t);
                Format f;int skip;
                int edge=Math.Max(page.Format.Width,page.Format.Height);
                if(!Format.Describe(t,page.Format.Clamp,hint,limits.CompactUnknown8,edge,out f,out skip) ||
                   skip!=slice.BaseLevel[j] || !page.Format.Equals(f))return false;
            }
            return true;
        }
        bool ValidSources(Binding b)
        {
            foreach(var p in b.Pages)if(p!=null)
                foreach(var slice in p.Plan.Slices)if(!ValidSource(p.Plan,slice))return false;
            return true;
        }
        // Account for in-flight reservations as well as resident pages. An
        // exact share costs nothing; the last user may retire its old page.
        long Projected(Binding b,Plan next)
        {
            long bytes=0;
            foreach(var p in pages)
                if(!p.Failed && !p.Blocked && !(p.Users.Count==1 && p.Users[0]==b))bytes+=p.Plan.Cost;
            foreach(var target in next.Pages){
                if(target==null)continue;
                bool shared=false;
                foreach(var p in pages){
                    if(p.Failed || p.Blocked || (p.Users.Count==1 && p.Users[0]==b))continue;
                    if(p.Plan.Matches(target)){shared=true;break;}
                }
                if(!shared)bytes+=target.Cost;
            }
            return bytes;
        }
        Plan Choose(Binding b,out int reduced)
        {
            int edge=b.Downshift!=0?b.Downshift:limits.MaxCachedEdge;
            reduced=b.Downshift;b.Downshift=0;
            var next=new Plan(b.Layout,b.Inputs,hints,limits.PreferredDepth,b.Active,limits.CompactUnknown8,edge);
            long size=limits.LowerMipsOnPressure?Projected(b,next):0;
            // A ninth group may also be recoverable: e.g. a 4K slot with a
            // complete mip chain can join a 2K array. Keep the original plan
            // unless we actually recover slots or reduce an overcommit.
            int largest=next.LargestMipEdge;
            bool balancing=reduced!=0;
            while(limits.LowerMipsOnPressure && largest>256 &&
                  (next.Overflow || (!balancing && size>limits.ResidentBytes))){
                edge=Math.Max(256,largest/2);
                var low=new Plan(b.Layout,b.Inputs,hints,limits.PreferredDepth,b.Active,limits.CompactUnknown8,edge);
                largest=low.LargestMipEdge;
                long newSize=Projected(b,low);
                if(low.Unsupported>next.Unsupported || (low.Unsupported==next.Unsupported &&
                   (size<=limits.ResidentBytes || newSize>=size)))continue;
                next=low;size=newSize;reduced=edge;
            }
            b.LastChoice=epoch;b.ChoiceSize=size;
            return next;
        }
        // A late arrival can run out of space even at its minimum mip. Lower
        // one large shared allocation, including *all* clones, and re-evaluate
        // after the normal per-tick planner catches up. Never evict a source.
        void Rebalance()
        {
            long reserved=0,largest=0;
            Page victim=null;
            foreach(var b in list)if(b.Downshift!=0 || b.Upgrade!=null)return;
            foreach(var p in pages){
                if(p.Failed)continue;
                var f=p.Plan.Format;
                int edge=Math.Max(f.Width,f.Height);
                bool scalable=f.Levels>1 && edge>256;
                if(!scalable && p.Plan.Cost>limits.ResidentBytes)continue;
                reserved+=p.Plan.Cost;
                if(scalable && p.Plan.Cost>largest){victim=p;largest=p.Plan.Cost;}
            }
            if(victim==null || reserved<=limits.ResidentBytes)return;
            var fmt=victim.Plan.Format;
            int cap=Math.Max(256,Math.Max(fmt.Width,fmt.Height)/2);
            foreach(var user in victim.Users){
                user.Downshift=cap;
                user.Check=user.Replan=true;
            }
        }
        void SetReduction(Binding b,int reduced)
        {
            if(reduced!=b.Reduction){
                if(reduced!=0)Warn(b.Layout.Name+": page or memory pressure, using existing mips up to "+reduced+"px. Original textures retained.");
                stats.Reduced+=(reduced!=0?1:0)-(b.Reduction!=0?1:0);
                b.Reduction=reduced;
            }
        }
        // A full color + mask pair may span multiple ticks even with a single
        // actor. Stage existing mips only if the *whole* small set fits. Leave
        // shared full pages, resident pressure and non-mipped inputs alone.
        Plan Preview(Binding b,Plan full)
        {
            if(!limits.LowerMipsOnPressure || b.Plan!=null || !b.Refresh ||
               full.Unsupported!=0 || full.LargestMipEdge<=256 || b.ChoiceSize>limits.ResidentBytes)return full;
            int banks=0,slices=0;
            long bytes=0;
            foreach(var p in full.Pages)if(p!=null){
                banks++;slices+=p.Slices.Length;
                bytes+=p.Slices.Length*p.Format.Bytes;
            }
            if(slices<2 || slices>limits.UploadsPerFrame || banks>limits.RefreshAllocationsPerFrame ||
               bytes<=limits.BytesPerFrame)return full;
            foreach(var p in full.Pages)if(p!=null)
                foreach(var current in pages)if(!current.Failed && current.Plan.Matches(p))return full;
            var low=new Plan(b.Layout,b.Inputs,hints,limits.PreferredDepth,b.Active,limits.CompactUnknown8,256);
            if(!SameRoutes(full,low))return full;
            long extra=0;
            bytes=0;
            foreach(var p in low.Pages)if(p!=null){
                bytes+=p.Slices.Length*p.Format.Bytes;
                extra+=p.Cost;
            }
            if(bytes>limits.BytesPerFrame || b.ChoiceSize+extra>limits.ResidentBytes)return full;
            b.Upgrade=full;b.UpgradeBank=0;b.UpgradeEdge=0;
            return low;
        }
        static bool SameRoutes(Plan a,Plan b)
        {
            for(int i=0;i<a.Routes.Length;i++)if(a.Routes[i]!=b.Routes[i])return false;
            return true;
        }
        // Quality recovery is not a normal material edit: never replace a
        // usable low mip with a default. Keep one old page until its replacement
        // is complete. If groups would move, retain the old layout until an edit.
        bool BeginUpgrade(Binding b,Plan next,int reduced)
        {
            if(reduced==b.Reduction || (reduced!=0 && reduced<b.Reduction) ||
               next.Unsupported!=0 || b.ChoiceSize>limits.ResidentBytes)return false;
            if(!SameRoutes(b.Plan,next))return false;
            for(int i=0;i<b.Pages.Length;i++){
                var old=b.Pages[i];
                if(old!=null && (old.Valid!=old.Mask || next.Pages[i]==null))return false;
            }
            b.Upgrade=next;b.UpgradeBank=0;b.UpgradeEdge=reduced;
            return true;
        }
        void CancelUpgrade(Binding b)
        {
            if(b.Staging!=null)Drop(b.Staging,b);
            b.Staging=null;b.Upgrade=null;
        }
        void Upgrade(Binding b)
        {
            while(b.UpgradeBank<b.Pages.Length){
                int i=b.UpgradeBank;
                var old=b.Pages[i];var target=b.Upgrade.Pages[i];
                if(old==null || old.Plan.Matches(target)){b.UpgradeBank++;continue;}
                if(b.Staging==null)b.Staging=Acquire(b,null,target);
                var p=b.Staging;
                if(p.Failed || p.Blocked || (!ReferenceEquals(p.Texture,null) && (!p.Texture || !p.Texture.IsCreated()))){
                    // Unlike pressure recovery, a preview is not a permanent
                    // reduction. Replan once without preview if staging fails.
                    if(b.Reduction==0)b.Check=b.Replan=true;
                    CancelUpgrade(b);b.LastChoice=epoch;b.ChoiceSize=stats.Resident;
                    return;
                }
                if(p.Valid!=p.Mask)return;
                b.Pages[i]=p;b.Staging=null;b.Publish=true;
                Drop(old,b);b.UpgradeBank++;
            }
            b.Plan=b.Upgrade;b.Upgrade=null;
            SetReduction(b,b.UpgradeEdge);
        }
        void Rescan(Binding b)
        {
            if(b.LastChecked==epoch)return;
            b.LastChecked=epoch;
            bool promote=b.Reduction!=0 && b.Upgrade==null && epoch-b.LastChoice>=120 &&
                         stats.Resident<b.ChoiceSize && Ready(b.Owner);
            bool dirty=b.Replan,added=false,urgent=b.Waking || (b.Plan==null?b.Refresh:b.Replan && b.SettleStart==0);
            ulong enabled=b.Layout.All;
            for(int i=0;i<b.Layout.Switches.Length;i++){
                if((b.Gates&(1UL<<i))==0)continue;
                var kind=b.Layout.Kinds[i];
                int id=b.Layout.Switches[i];
                float value=kind==GateKind.ModeX?b.Owner.GetVector(id).x:b.Owner.GetFloat(id);
                if(kind==GateKind.Positive?value<=0:value<.5f)enabled&=~b.Layout.SwitchMask[i];
            }
            if(enabled!=b.Active){dirty=true;urgent|=b.Plan!=null;b.Active=enabled;}
            for(int i=0;i<b.Inputs.Length;i++){
                var t=b.Owner.GetTexture(b.Layout[i].Id);
                if(!t)t=null;
                if(!ReferenceEquals(b.Inputs[i],t)){
                    if(!ReferenceEquals(b.Inputs[i],null))urgent=true;
                    else if((enabled&(1UL<<i))!=0)added=true;
                    dirty=true;b.Inputs[i]=t;
                }
            }
            // ME can assign the slots of a new material over consecutive frames.
            // Allow one quiet tick instead of growing and replacing an array on
            // every assignment. Never hold a removal or a populated-slot edit.
            if(limits.SettleFrames!=0 && !urgent){
                if(added){
                    if(b.SettleStart==0)b.SettleStart=epoch;
                    b.SettleUntil=epoch+limits.SettleFrames;
                }
                if(epoch<b.SettleUntil && epoch-b.SettleStart<48){
                    b.Check=b.Replan=true;return;
                }
            }
            b.SettleStart=b.SettleUntil=0;
            if(!dirty && (b.Check || epoch-b.LastValidation>=60)){
                b.LastValidation=epoch;
                dirty=b.Plan.Unsupported!=0 || !ValidSources(b);
            }
            if(!dirty && !promote){b.Check=false;return;}
            if(dirty)CancelUpgrade(b);
            if(!dirty && stats.LastPlans>=limits.PlansPerFrame)return;
            if(stats.LastPlans>=limits.PlansPerFrame){b.Check=b.Replan=true;return;}
            stats.LastPlans++;b.LastValidation=epoch;
            int reduced;
            var next=Choose(b,out reduced);
            if(!dirty){
                if(!BeginUpgrade(b,next,reduced))b.ChoiceSize=stats.Resident;
                b.Check=false;return;
            }
            SetReduction(b,reduced);
            if(reduced==0)next=Preview(b,next);
            int oldUnsupported=b.Plan==null?0:b.Plan.Unsupported;
            stats.Unsupported+=next.Unsupported-oldUnsupported;
            if(next.Unsupported>oldUnsupported)Warn(b.Layout.Name+": unsupported inputs or too many format groups; affected slots use defaults.");
            for(int i=0;i<b.Pages.Length;i++)b.Pages[i]=Acquire(b,b.Pages[i],next.Pages[i]);
            b.Plan=next;b.Check=b.Replan=false;b.Publish=true;
        }

        // Banks 0 and 1 also supply the two shared sampler states. If their
        // own pages are blocked, bind another resident bank of that mode
        // here as well, without allocating anything or exposing a route.
        static RenderTexture Bound(Binding b,int bank)
        {
            var own=b.Pages[bank];
            if(own!=null && !own.Failed && own.Texture)return own.Texture;
            if(bank<2)for(int i=2;i<b.Pages.Length;i++){
                var p=b.Pages[i];
                if(p!=null && p.Plan.Format.Clamp==(bank==1) && !p.Failed && p.Texture)return p.Texture;
            }
            return null;
        }
        // Publish only completed slices. Default route 0 never addresses a page.
        void Publish(Binding b)
        {
            for(int i=0;i<b.Pages.Length;i++){
                var t=Bound(b,i);
                if(b.Repair || b.Owner.GetTexture(pageIds[i])!=t)b.Owner.SetTexture(pageIds[i],t);
            }
            for(int i=0;i<b.Published.Length;i++){
                var v=Vector4.zero;
                for(int c=0;c<4;c++){
                    int s=4*i+c;
                    if(s>=b.Inputs.Length)break;
                    int r=b.Plan.Routes[s];
                    if(r==0)continue;
                    int bank=Plan.Physical((r-1)>>8,b.Layout[s].Clamp);
                    var page=b.Pages[bank];
                    int layer=((r-1)&255)/4;
                    if(page.Texture && !page.Failed && (page.Valid&(1UL<<layer))!=0)v[c]=r;
                }
                if(b.Repair || b.Published[i]!=v || b.Owner.GetVector(indexIds[i])!=v)b.Owner.SetVector(indexIds[i],v);
                b.Published[i]=v;
            }
            b.Repair=b.Publish=false;
        }
        static double Elapsed(long start){return (Clock.GetTimestamp()-start)*1000.0/Clock.Frequency;}

        bool Next(Page page,bool refresh)
        {
            if(!page.Texture){
                if(stats.Resident+page.Plan.Cost>limits.ResidentBytes){
                    if(!page.Blocked){
                        page.Blocked=true;stats.Blocked++;
                        Warn("Array budget exhausted; pending slots use defaults until capacity is free.");
                    }
                    return false;
                }
                // A small color page and its clamp mask can recover together.
                // Never reserve the second page if its first slice cannot fit.
                if(stats.LastAllocations>=limits.AllocationsPerFrame &&
                   (!refresh || stats.LastAllocations>=limits.RefreshAllocationsPerFrame ||
                    stats.LastUploadBytes+page.Plan.Format.Bytes>limits.BytesPerFrame))return false;
                if(page.Blocked){page.Blocked=false;stats.Blocked--;}
                long start=Clock.GetTimestamp();
                page.Texture=Upload.Allocate(page.Plan,limits.Filter);
                stats.LastAllocateMs+=Elapsed(start);
                stats.LastAllocations++;stats.Allocated++;
                stats.Resident+=page.Plan.Cost;stats.Peak=Math.Max(stats.Peak,stats.Resident);
                Flag(page);
                return true;
            }
            long size=page.Plan.Format.Bytes;
            if(stats.LastUploads>=limits.UploadsPerFrame ||
               (stats.LastUploads>0 && stats.LastUploadBytes+size>limits.BytesPerFrame))return false;
            if(page.Pending==0)return false;
            // A low-numbered live slice may become dirty again every frame.
            // Rotate the cursor so it cannot starve later layers.
            int layer=page.Cursor;
            while((page.Pending&(1UL<<layer))==0)layer=(layer+1)%page.Plan.Slices.Length;
            if(!ValidSource(page.Plan,page.Plan.Slices[layer])){
                foreach(var owner in page.Users)owner.Check=owner.Replan=true;
                page.Valid&=~(1UL<<layer);Flag(page);
                return false;
            }
            long before=Clock.GetTimestamp();
            gpu.Write(page.Plan,page.Texture,layer);
            stats.LastWriteMs+=Elapsed(before);
            page.Cursor=(layer+1)%page.Plan.Slices.Length;
            page.Pending&=~(1UL<<layer);
            page.Valid|=1UL<<layer;
            stats.LastUploads++;stats.Uploaded++;stats.LastUploadBytes+=size;
            Flag(page);
            return true;
        }
        void RunQueue(long start,LinkedList<Page> work)
        {
            int skipped=0;
            while(work.Count>0 && skipped<work.Count){
                if(stats.LastUploads>=limits.UploadsPerFrame)break;
                if(((!stalled && stats.LastPlans!=0) || stats.LastUploads!=0 || stats.LastAllocations!=0) &&
                   Elapsed(start)>=limits.Milliseconds)break;
                var page=work.First.Value;
                work.RemoveFirst();
                try {
                    bool allocating=!page.Texture;
                    bool progress=Next(page,work==visible);
                    skipped=progress?0:skipped+1;
                    // Publish at least one slice of each new page before
                    // spending a later frame on another empty allocation.
                    if(allocating && page.Texture)work.AddFirst(page.Node);
                    else if(page.Pending!=0){
                        if(page.Blocked)Enqueue(page);
                        else work.AddLast(page.Node);
                    }
                }catch(Exception error){
                    Release(page);page.Failed=true;stats.Failed++;Flag(page);
                    Warn("Pack failed; affected slots use defaults. "+error.Message);
                }
            }
        }
        void Verify(Binding b)
        {
            // CopyPropertiesFromMaterial may also overwrite private uniforms.
            for(int j=0;j<b.Pages.Length;j++){
                var page=b.Pages[j];
                if(page!=null && !ReferenceEquals(page.Texture,null) &&
                   (!page.Texture || !page.Texture.IsCreated())){
                    Release(page);page.Valid=0;page.Pending=page.Mask;Enqueue(page);Flag(page);
                }
                if(!b.Publish && b.Owner.GetTexture(pageIds[j])!=Bound(b,j))b.Repair=b.Publish=true;
            }
            if(!b.Publish)for(int j=0;j<b.Published.Length;j++)
                if(b.Owner.GetVector(indexIds[j])!=b.Published[j]){b.Repair=b.Publish=true;break;}
        }
        // pollCount bounds unsolicited changes. ME notifications and initial
        // registration bypass this delay; Inspector-only transforms need no work.
        public void Tick(int pollCount=4)
        {
            if(disposed)throw new ObjectDisposedException("PageCache");
            long start=Clock.GetTimestamp();
            stats.LastAllocations=stats.LastUploads=stats.LastPlans=0;stats.LastUploadBytes=0;
            stats.LastAllocateMs=stats.LastWriteMs=0;
            ++epoch;
            for(int i=list.Count-1;i>=0;i--){
                var b=list[i];
                if(!b.Owner || b.Owner.shader!=b.Shader || b.Owner.GetFloat(Layout.Marker)!=b.Layout.Key)Forget(b.Owner);
            }
            // Reserve a regular turn during sustained edits, but only if
            // there is a regular binding that actually needs the planner.
            bool background=false;
            if(epoch%4==0 && priority.Count!=0)foreach(var b in list)
                if(b.Check && !b.Refresh){background=true;break;}
            int fastPlans=limits.PlansPerFrame-(background?1:0);
            while(priority.Count!=0 && stats.LastPlans<fastPlans){
                var b=priority.Dequeue();
                if(!b.Refresh)continue;
                Rescan(b);
                b.Refresh=b.Waking=false;
                Verify(b);
                // Promote once in FIFO order, even if ME touches the same page
                // every frame while older materials are still waiting.
                for(int j=0;j<b.Pages.Length;j++){
                    var p=b.Pages[j];
                    if(p!=null && p.Node.List==queue && !p.Blocked){
                        queue.Remove(p.Node);visible.AddLast(p.Node);
                    }
                }
                if(Elapsed(start)>=limits.Milliseconds)break;
            }
            for(int i=0;i<list.Count && stats.LastPlans<limits.PlansPerFrame;i++){
                if(planCursor>=list.Count)planCursor=0;
                var b=list[planCursor++];
                if(!b.Check || b.Refresh)continue;
                Rescan(b);
                if(Elapsed(start)>=limits.Milliseconds)break;
            }
            int count=Math.Min(list.Count,pollCount);
            for(int i=0;i<count;i++){
                if(poll>=list.Count)poll=0;
                var b=list[poll++];
                if(b.Refresh)continue;
                Rescan(b);
                Verify(b);
            }
            if(limits.LowerMipsOnPressure && (stats.LastPlans>0 || (stats.Blocked>0 && epoch%60==0)))Rebalance();
            if(epoch%128==0)hints.Prune();
            for(int i=0;i<hints.Count;i++){
                var t=hints.Live(i);
                if(t)Dirty(t);
            }
            stats.LastPlanMs=Elapsed(start);
            int flushed=stats.Flushes;
            SubmitRetired(false);
            if(flushed==stats.Flushes || stalled){
                if(epoch%4==0)RunQueue(start,queue);
                RunQueue(start,visible);
                if(epoch%4!=0)RunQueue(start,queue);
            }
            // Continuous edits must not consume every frame's entire budget.
            stalled=(queue.Count+visible.Count)!=0 && stats.LastUploads==0 && stats.LastAllocations==0;
            foreach(var b in list){
                if(b.Upgrade!=null)Upgrade(b);
                if(b.Publish && b.Plan!=null)Publish(b);
            }
            stats.LastMilliseconds=Elapsed(start);
        }
        public void Dispose()
        {
            if(disposed)return;
            while(list.Count>0)Forget(list[list.Count-1].Owner);
            SubmitRetired(true);
            hints.Clear();priority.Clear();queue.Clear();visible.Clear();gpu.Dispose();disposed=true;
        }
    }
}
