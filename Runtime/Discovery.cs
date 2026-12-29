using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LilToon.KK
{
    // No Resources.FindObjectsOfTypeAll or renderer.materials: neither assets
    // nor hidden package materials are targets, and scanning must not clone them.
    public sealed class Discovery : IDisposable
    {
        readonly PageCache cache;
        readonly Layout[] profiles;
        readonly Dictionary<Material,int> seen=new Dictionary<Material,int>();
        readonly List<Material> retired=new List<Material>();
        readonly List<GameObject> roots=new List<GameObject>();
        readonly List<Renderer> renderers=new List<Renderer>();
        struct Cursor
        {
            public Transform Node;
            public int Next;
            public Cursor(Transform node){Node=node;Next=-1;}
        }
        readonly List<Cursor> stack=new List<Cursor>();
        readonly HashSet<GameObject> signals=new HashSet<GameObject>();
        readonly Queue<GameObject> requests=new Queue<GameObject>();
        // Keep only the renderer while it is hidden, not its material or pages.
        // Unity 5.6 allocates an array for sharedMaterials, so read it on edges,
        // not on every frame. Renderer.enabled can change without OnEnable.
        struct Watch
        {
            public bool Active;
            public Material First;
        }
        readonly Dictionary<Renderer,Watch> watched=new Dictionary<Renderer,Watch>();
        readonly List<Renderer> changes=new List<Renderer>();
        readonly HashSet<Renderer> pending=new HashSet<Renderer>();
        readonly Queue<Renderer> refresh=new Queue<Renderer>();
        readonly Dictionary<Shader,Layout> matches=new Dictionary<Shader,Layout>();
        static readonly int LiquidId=Shader.PropertyToID(Layout.LiquidMarker);
        readonly GameObject persistent;
        int epoch=1, scene,root,passSceneCount;
        float resume,fastUntil;
        bool scanning, firstPass=true;
        public int Passes {get;private set;}
        public int Tracked {get {return seen.Count;}}
        public Discovery(PageCache service, params Layout[] layouts) : this(service,null,layouts) {}
        public Discovery(PageCache service,GameObject host,params Layout[] layouts)
        {
            cache=service;profiles=layouts;persistent=host;
        }
        public void Notify(GameObject owner)
        {
            if(owner && signals.Add(owner))requests.Enqueue(owner);
        }
        public void NotifyRenderer(Renderer renderer)
        {
            if(renderer && pending.Add(renderer))refresh.Enqueue(renderer);
        }
        public void Rescan(){resume=fastUntil=0;firstPass=true;}
        Layout Resolve(Material m)
        {
            Layout layout;
            var shader=m.shader;
            if(!shader)return null;
            if(m.HasProperty(LiquidId))Upload.FillLiquid(m);
            if(!matches.TryGetValue(shader,out layout)){
                if(m.HasProperty(Layout.Marker)){
                    // ME assigns material.shader in place. The serialized ABI float
                    // can be from the last shader; the slot declarations cannot.
                    foreach(var option in profiles)
                        if(option.MatchesProperties(m)){layout=option;break;}
                    if(layout==null)return null;
                }
                matches[shader]=layout;
            }
            if(layout==null)return null;
            float key=m.GetFloat(Layout.Marker);
            if(key!=layout.Key){
                if(!((key==Layout.MainKey && layout.Key==Layout.SkinKey) ||
                     (key==Layout.SkinKey && layout.Key==Layout.MainKey)))return null;
                m.SetFloat(Layout.Marker,layout.Key);
            }
            return layout;
        }
        static bool Visible(Renderer r){return r.enabled && r.gameObject.activeInHierarchy;}
        void Visibility()
        {
            foreach(var pair in watched){
                var r=pair.Key;
                if(!r){changes.Add(r);continue;}
                if(!Visible(r)){if(pair.Value.Active)changes.Add(r);continue;}
                // The primary material can also be replaced outside ME.
                if(!pair.Value.Active || !ReferenceEquals(r.sharedMaterial,pair.Value.First))NotifyRenderer(r);
            }
            foreach(var r in changes){
                if(!r)watched.Remove(r);
                else watched[r]=new Watch();
            }
            changes.Clear();
        }
        void Inspect(Renderer renderer,bool notified)
        {
            if(notified && !renderer.gameObject.scene.IsValid())return;
            bool active=Visible(renderer);
            if(!active && !notified)return;
            Watch previous;
            bool waking=notified && watched.TryGetValue(renderer,out previous) && !previous.Active;
            bool relevant=false;
            var shared=renderer.sharedMaterials;
            for(int i=0;i<shared.Length;i++){
                var m=shared[i];
                if(!m)continue;
                if(!active){
                    // ME may finish applying an outfit before enabling it.
                    if(m.HasProperty(Layout.Marker) || m.HasProperty(LiquidId)){relevant=true;break;}
                    continue;
                }
                var layout=Resolve(m);
                if(layout==null || !cache.Track(m,layout))continue;
                relevant=true;
                seen[m]=epoch;
                if(notified)cache.Refresh(m,waking);
            }
            if(relevant)watched[renderer]=new Watch{Active=active,First=active?shared[0]:null};
            else watched.Remove(renderer);
        }
        void Visit(GameObject obj)
        {
            if(!obj || !obj.activeInHierarchy)return;
            renderers.Clear();obj.GetComponents<Renderer>(renderers);
            foreach(var r in renderers)if(r)Inspect(r,false);
            renderers.Clear();
        }
        void StartPass()
        {
            scene=root=0;passSceneCount=SceneManager.sceneCount;
            epoch++;scanning=true;matches.Clear();
            roots.Clear();stack.Clear();
            // A BepInEx host lives in DontDestroyOnLoad, normally absent
            // from SceneManager.sceneCount. Don't create a probe object.
            if(persistent){
                var extra=persistent.scene;
                if(extra.IsValid() && extra.isLoaded && extra.buildIndex<0){
                    bool listed=false;
                    for(int i=0;i<passSceneCount;i++)if(SceneManager.GetSceneAt(i)==extra){listed=true;break;}
                    if(!listed)extra.GetRootGameObjects(roots);
                }
            }
        }
        void Finish(float now)
        {
            retired.Clear();
            foreach(var pair in seen){
                // One missed sweep is allowed: a renderer might have moved
                // across the scan cursor while an outfit was being rebuilt.
                if(!pair.Key || pair.Value<epoch-1)retired.Add(pair.Key);
            }
            foreach(var m in retired){cache.Forget(m);seen.Remove(m);}
            retired.Clear();
            // Materials and their renderers may appear several frames after
            // sceneLoaded. Sweep more often only during that startup window.
            if(firstPass)fastUntil=now+2f;
            Passes++;scanning=false;resume=now+(now<fastUntil?0.1f:1f);
            roots.Clear();matches.Clear();firstPass=false;
        }
        bool StepTree()
        {
            int last=stack.Count-1;
            if(last<0)return false;
            var at=stack[last];var t=at.Node;
            if(t && t.gameObject.activeInHierarchy){
                if(at.Next<0){
                    Visit(t.gameObject);
                    at.Next=0;
                }
                if(at.Next<t.childCount){
                    var child=t.GetChild(at.Next++);
                    stack[last]=at;
                    stack.Add(new Cursor(child));
                    return true;
                }
            }
            stack.RemoveAt(last);
            return true;
        }
        public void Step(float now,int nodes=128,double milliseconds=0.40)
        {
            long start=System.Diagnostics.Stopwatch.GetTimestamp();
            if(!scanning && (firstPass || now>=resume))StartPass();
            Visibility();
            for(int i=0;i<nodes;i++){
                if(i!=0 && (System.Diagnostics.Stopwatch.GetTimestamp()-start)*1000.0/
                        System.Diagnostics.Stopwatch.Frequency>=milliseconds)break;
                // Leave the regular sweep some progress under sustained ME events.
                if(!scanning || (i&3)!=3){
                    if(refresh.Count>0){
                        var r=refresh.Dequeue();pending.Remove(r);
                        if(r)Inspect(r,true);
                        continue;
                    }
                    if(requests.Count>0){
                        var go=requests.Dequeue();signals.Remove(go);
                        if(go){
                            go.GetComponentsInChildren<Renderer>(true,renderers);
                            foreach(var r in renderers)NotifyRenderer(r);
                            renderers.Clear();
                        }
                        continue;
                    }
                }
                if(!scanning)break;
                if(StepTree())continue;
                if(root<roots.Count){
                    var go=roots[root++];if(go)stack.Add(new Cursor(go.transform));
                    continue;
                }
                if(scene>=passSceneCount || scene>=SceneManager.sceneCount){Finish(now);break;}
                var s=SceneManager.GetSceneAt(scene++);
                roots.Clear();root=0;
                if(s.IsValid() && s.isLoaded)s.GetRootGameObjects(roots);
            }
        }
        public void Dispose()
        {
            foreach(var pair in seen)cache.Forget(pair.Key);
            seen.Clear();signals.Clear();requests.Clear();matches.Clear();
            stack.Clear();roots.Clear();renderers.Clear();
            watched.Clear();changes.Clear();pending.Clear();refresh.Clear();
        }
    }
}
