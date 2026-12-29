#if !UNITY_2019_1_OR_NEWER
using System;
using UnityEngine;
using LilToon.KK;

public sealed partial class Series
{
    void VisibilityCase()
    {
        const string map="_Emission2ndMap", maskSlot="_Emission2ndBlendMask";
        // Advance discovery time independently of the actual Player framerate.
        // Exercise the slow sweep without waiting seconds for each toggle.
        var root=new GameObject("Actor");
        var child=new GameObject("Skin");
        child.transform.SetParent(root.transform,false);
        var renderer=child.AddComponent<SkinnedMeshRenderer>();
        var original=new Material(library[Skin]);
        renderer.sharedMaterial=original;
        bool backdrop=wall.enabled;
        wall.enabled=false;
        using(var me=new Me(output))
        using(var pages=new PageCache(new Limits{SettleFrames=1,Milliseconds=100}))
        using(var d=new Discovery(pages,standard,skin)){
            var a=me.Import(ImageFixture(86));
            var b=me.Import(ImageFixture(87));
            RenderTexture.active=null;
            T(original,map,a);T(original,maskSlot,b);F(original,"_UseEmission2nd",1);
            int frame=0;
            Action step=delegate{d.Step(++frame/60f,256,100);pages.Tick();};
            for(int i=0;i<240;i++)step();
            Assert(pages.Ready(original) && pages.Stats.Pages==2,"warm Skin page pair");
            int slot=0;
            while(slot<skin.Count && skin[slot].Name!=map)slot++;
            var before=pages.Stats;
            for(int i=0;i<4;i++){
                if((i&1)==0)root.SetActive(false);else renderer.enabled=false;
                for(int n=0;n<180;n++)step();
                Expect(pages.Stats.Resident==0 && Route(original,skin,map)==0 && original.GetTexture(maskSlot)==b,"hidden retirement "+i);
                root.SetActive(true);renderer.enabled=true;
                step();
                Expect(pages.Ready(original) && Route(original,skin,maskSlot)>0 && pages.Stats.LastUploads==2 &&
                    VerifyPage(original,skin,slot,a,3,PageValues(a,0,3))==0,"first visible tick, map + mask "+i);
                step();
                Expect(pages.Stats.LastUploads==0 && pages.Stats.Peak==before.Peak,"stable residency "+i);
            }
            var clone=new Material(original);
            T(clone,map,b);renderer.sharedMaterial=clone;
            step();
            Expect(pages.Ready(clone) && VerifyPage(clone,skin,slot,b,0,PageValues(b,0,0))==0 &&
                VerifyPage(original,skin,slot,a,0,PageValues(a,0,0))==0,"primary slot replacement without ME");
            root.SetActive(false);
            for(int n=0;n<180;n++)step();
            Expect(pages.Stats.Allocated==pages.Stats.Released && pages.Stats.Waiting==0 && d.Tracked==0,"release after reshow");
            renderer.sharedMaterial=original;
            T(original,map,b);T(original,maskSlot,a);
            d.Notify(root);step();
            Expect(pages.Stats.Resident==0 && pages.Stats.Materials==0,"no uploads for hidden ME edits");
            root.SetActive(true);step();
            Expect(pages.Ready(original) && VerifyPage(original,skin,slot,b,0,PageValues(b,0,0))==0,"edit hidden, wake with current input");
            T(original,maskSlot,null);d.NotifyRenderer(renderer);step();
            Expect(Route(original,skin,maskSlot)==0,"removed mask is immediate");
            T(original,maskSlot,b);d.NotifyRenderer(renderer);step();
            Expect(pages.Stats.LastUploads==0 && !pages.Ready(original),"coalesce ordinary addition");
            step();
            Expect(pages.Ready(original) && pages.Stats.LastUploads==1,"publish after quiet tick");
            Destroy(clone);
        }
        PreviewCase(renderer,original);
        wall.enabled=backdrop;
        Destroy(original);Destroy(root);
    }
    void PreviewCase(Renderer renderer,Material m)
    {
        const string map="_Emission2ndMap", mask="_Emission2ndBlendMask";
        // Same budget split as two 2K inputs, at smaller test resolution.
        var limits=new Limits{BytesPerFrame=1L<<20,SettleFrames=1,Milliseconds=100};
        using(var me=new Me(output))
        using(var pc=new PageCache(limits))
        using(var d=new Discovery(pc,standard,skin)){
            var sources=new RenderTexture[2];
            for(int i=0;i<2;i++){
                var t=sources[i]=new RenderTexture(512,512,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Linear);
                t.useMipMap=true;t.autoGenerateMips=true;t.Create();
                Graphics.Blit(me.Import(ImageFixture(91+i)),t);
                RenderTexture.active=null;
                T(m,i==0?map:mask,t);
            }
            int slot=0,control=0;
            while(skin[slot].Name!=map)slot++;
            while(skin[control].Name!=mask)control++;
            var a=PageValues(sources[0],0,3);
            var b=PageValues(sources[1],0,3);
            Assert(Delta64(a,b)>.01f,"distinct preview fixtures");
            d.NotifyRenderer(renderer);d.Step(0,256,100);pc.Tick();
            Expect(!pc.Ready(m) && pc.Stats.LastUploads==2 && pc.Stats.LastUploadBytes<=limits.BytesPerFrame &&
                m.GetTexture(Layout.PagePrefix+0).width==256 && m.GetTexture(Layout.PagePrefix+1).width==256 &&
                VerifyPage(m,skin,slot,sources[0],2,a)==0 && VerifyPage(m,skin,control,sources[1],2,b)==0,
                "existing source mips before full uploads");
            for(int i=0;i<10 && !pc.Ready(m);i++){
                pc.Tick();
                Expect(Route(m,skin,map)>0 && Route(m,skin,mask)>0,"no missing slot during upgrade "+i);
            }
            Expect(pc.Ready(m) && pc.Stats.Reduced==0 && pc.Stats.Pages==2 && pc.Stats.Uploaded==4 &&
                m.GetTexture(Layout.PagePrefix+0).width==512 && m.GetTexture(Layout.PagePrefix+1).width==512 &&
                VerifyPage(m,skin,slot,sources[0],3,a)==0 && VerifyPage(m,skin,control,sources[1],3,b)==0,
                "full resolution restored");
            long full=pc.Stats.Resident;
            var clone=new Material(m);
            renderer.sharedMaterial=clone;
            d.Step(.05f,256,100);pc.Tick();
            Expect(pc.Ready(clone) && pc.Stats.LastUploads==0 && pc.Stats.Resident==full,"share existing full pages without preview");
            renderer.sharedMaterial=m;
            pc.Forget(clone);Destroy(clone);
            pc.Forget(m);
            d.NotifyRenderer(renderer);d.Step(.1f,256,100);pc.Tick();
            T(m,map,sources[1]);d.NotifyRenderer(renderer);d.Step(.2f,256,100);
            for(int i=0;i<10 && !pc.Ready(m);i++)pc.Tick();
            Expect(pc.Ready(m) && VerifyPage(m,skin,slot,sources[1],3,b)==0 &&
                pc.Stats.Resident==full && pc.Stats.Waiting==0,"replace during preview cancels stale staging");
            pc.Forget(m);
            Expect(pc.Stats.Resident==0 && pc.Stats.Allocated==pc.Stats.Released,"all preview pages released");
            limits.ResidentBytes=full;
            using(var tight=new PageCache(limits))
            using(var scan=new Discovery(tight,standard,skin)){
                scan.NotifyRenderer(renderer);scan.Step(0,256,100);tight.Tick();
                for(int i=0;i<10 && !tight.Ready(m);i++)tight.Tick();
                Expect(tight.Ready(m) && tight.Stats.Uploaded==2 && tight.Stats.Peak==full,"skip preview without spare memory");
            }
            var flat=new RenderTexture(512,512,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Linear);
            flat.useMipMap=false;flat.Create();
            Graphics.Blit(sources[0],flat);RenderTexture.active=null;
            T(m,map,flat);T(m,mask,flat);
            d.NotifyRenderer(renderer);d.Step(.3f,256,100);
            for(int i=0;i<10 && !pc.Ready(m);i++)pc.Tick();
            Expect(pc.Ready(m) && pc.Stats.Pages==2 && m.GetTexture(Layout.PagePrefix+0).width==512 &&
                !((RenderTexture)m.GetTexture(Layout.PagePrefix+1)).useMipMap,"preserve non-mipped sources");
            pc.Forget(m);
            flat.Release();Destroy(flat);
            foreach(var t in sources){t.Release();Destroy(t);}
        }
    }
}
#endif
