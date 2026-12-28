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
        readonly List<Cursor> urgent=new List<Cursor>();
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
        void Visit(GameObject obj,bool notified)
        {
            if(!obj || !obj.activeInHierarchy)return;
            renderers.Clear();obj.GetComponents<Renderer>(renderers);
            foreach(var renderer in renderers){
                if(!renderer || !renderer.enabled)continue;
                var shared=renderer.sharedMaterials;
                for(int i=0;i<shared.Length;i++){
                    var m=shared[i];
                    if(!m)continue;
                    var layout=Resolve(m);
                    if(layout==null)continue;
                    if(!cache.Track(m,layout))continue;
                    seen[m]=epoch;
                    if(notified)cache.Changed(m);
                }
            }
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
        bool StepTree(List<Cursor> path,bool notify)
        {
            int last=path.Count-1;
            if(last<0)return false;
            var at=path[last];var t=at.Node;
            if(t && t.gameObject.activeInHierarchy){
                if(at.Next<0){
                    Visit(t.gameObject,notify);
                    at.Next=0;
                }
                if(at.Next<t.childCount){
                    var child=t.GetChild(at.Next++);
                    path[last]=at;
                    path.Add(new Cursor(child));
                    return true;
                }
            }
            path.RemoveAt(last);
            return true;
        }
        public void Step(float now,int nodes=128,double milliseconds=0.40)
        {
            long start=System.Diagnostics.Stopwatch.GetTimestamp();
            if(!scanning && (firstPass || now>=resume))StartPass();
            for(int i=0;i<nodes;i++){
                if(i!=0 && (System.Diagnostics.Stopwatch.GetTimestamp()-start)*1000.0/
                        System.Diagnostics.Stopwatch.Frequency>=milliseconds)break;
                // Leave the regular sweep some progress under sustained ME events.
                if(!scanning || (i&3)!=3){
                    if(StepTree(urgent,true))continue;
                    if(requests.Count>0){
                        var go=requests.Dequeue();signals.Remove(go);
                        if(go)urgent.Add(new Cursor(go.transform));
                        continue;
                    }
                }
                if(!scanning)break;
                if(StepTree(stack,false))continue;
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
            stack.Clear();roots.Clear();renderers.Clear();urgent.Clear();
        }
    }
}
