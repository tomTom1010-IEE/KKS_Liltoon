using System;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
#if !UNITY_2019_1_OR_NEWER
using LilToon.KK;
#endif

public sealed partial class Series
{
    Mesh MakeSphere(int nx,int ny)
    {
        var vertices=new Vector3[(nx+1)*(ny+1)];
        var uv=new Vector2[vertices.Length];
        var tan=new Vector4[vertices.Length];
        var cols=new Color[vertices.Length];
        var tris=new int[nx*ny*6];
        int k=0;
        for(int y=0;y<=ny;y++)for(int x=0;x<=nx;x++){
            int i=y*(nx+1)+x;
            uv[i]=new Vector2(x/(float)nx,y/(float)ny);
            float a=(uv[i].x-.5f)*Mathf.PI*2, b=(uv[i].y-.5f)*Mathf.PI;
            vertices[i]=new Vector3(Mathf.Sin(a)*Mathf.Cos(b),Mathf.Sin(b),-Mathf.Cos(a)*Mathf.Cos(b));
            tan[i]=new Vector4(Mathf.Cos(a),0,Mathf.Sin(a),-1);
            cols[i]=Color.white;
            if(y==ny || x==nx)continue;
            tris[k++]=i; tris[k++]=i+nx+1; tris[k++]=i+1;
            tris[k++]=i+1; tris[k++]=i+nx+1; tris[k++]=i+nx+2;
        }
        var mesh=new Mesh();
        mesh.vertices=vertices;mesh.normals=vertices;mesh.tangents=tan;
        mesh.uv=mesh.uv2=mesh.uv3=mesh.uv4=uv;mesh.colors=cols;
        mesh.triangles=tris;mesh.RecalculateBounds();
        return mesh;
    }
    MeshRenderer Surface(string name,Mesh mesh)
    {
        var g=new GameObject(name);
        g.AddComponent<MeshFilter>().sharedMesh=mesh;
        var r=g.AddComponent<MeshRenderer>();
        r.shadowCastingMode=ShadowCastingMode.Off;
        r.receiveShadows=true;
        r.lightProbeUsage=LightProbeUsage.Off;
        r.reflectionProbeUsage=ReflectionProbeUsage.Off;
        return r;
    }
    MeshRenderer Panel(string name,Vector3 pos,float width,float height)
    {
        var g=GameObject.CreatePrimitive(PrimitiveType.Quad);
        g.name=name;g.transform.localScale=new Vector3(width,height,1);
        g.transform.position=pos;
        var r=g.GetComponent<MeshRenderer>();
        r.shadowCastingMode=ShadowCastingMode.Off;
        r.receiveShadows=false;
        return r;
    }
    Texture2D Pattern(string label,Func<float,float,Color> f)
    {
        const int D=128;
        var pixels=new Color32[D*D];
        for(int y=0;y<D;y++)for(int x=0;x<D;x++)pixels[x+y*D]=SampleBytes(f((x+.5f)/D,(y+.5f)/D));
        var t=new Texture2D(D,D,TextureFormat.RGBA32,true,true);
        t.name=label;
        TestPixels(t,pixels,true);
        t.wrapMode=TextureWrapMode.Repeat;t.filterMode=FilterMode.Bilinear;
#if !UNITY_2019_1_OR_NEWER
        if(cache!=null)cache.SetEncoding(t,InputEncoding.Linear8);
#endif
        return t;
    }
    // Do not let the Unity version choose how floats become bytes. Compare
    // the actual CPU mip chain as well as the final GPU output.
    static byte Quantize(float v){return (byte)(Mathf.Clamp01(v)*255f+.5f);}
    static Color32 SampleBytes(Color c)
    {
        return new Color32(Quantize(c.r),Quantize(c.g),Quantize(c.b),Quantize(c.a));
    }
    void TestPixels(Texture2D t,Color32[] data,bool mip)
    {
        t.SetPixels32(data);
        t.Apply(mip,false);
        using(var hash=new System.Security.Cryptography.SHA256Managed()){
            string value=BitConverter.ToString(hash.ComputeHash(t.GetRawTextureData())).Replace("-","");
            tests.WriteLine("DATA\tinput "+t.name+" "+value);
        }
        t.Apply(false,true);
    }
    static float Wave(float x){return .5f+.5f*Mathf.Sin(x*2*Mathf.PI);}
    void Setup()
    {
        QualitySettings.pixelLightCount=4;
        QualitySettings.antiAliasing=0;
        QualitySettings.vSyncCount=0;
        QualitySettings.shadows=ShadowQuality.All;
        QualitySettings.shadowDistance=30;
        QualitySettings.shadowCascades=0;
        QualitySettings.shadowResolution=ShadowResolution.High;
        QualitySettings.anisotropicFiltering=AnisotropicFiltering.Enable;
        RenderSettings.fog=false;
        RenderSettings.skybox=null;
        RenderSettings.ambientMode=AmbientMode.Flat;
        RenderSettings.ambientLight=Color.black;
        RenderSettings.reflectionIntensity=0;
        cam=new GameObject("View").AddComponent<Camera>();
        cam.enabled=false;cam.clearFlags=CameraClearFlags.SolidColor;
        cam.backgroundColor=new Color(.08f,.14f,.25f,1);
        cam.transform.position=new Vector3(0,0,-3);
        cam.nearClipPlane=.1f;cam.farClipPlane=30;cam.fieldOfView=45;
        cam.renderingPath=RenderingPath.Forward;
        cam.allowHDR=true;
        target=new RenderTexture(N,N,24,RenderTextureFormat.ARGBHalf,RenderTextureReadWrite.Linear);
        if(!target.Create())throw new Exception("No HDR depth target");
        cam.targetTexture=target;
        read=new Texture2D(N,N,TextureFormat.RGBAFloat,false,true);
        preview=new Texture2D(N,N,TextureFormat.RGB24,false,true);
        sun=new GameObject("Key").AddComponent<Light>();
        sun.type=LightType.Directional;sun.transform.rotation=Quaternion.Euler(32,-34,0);
        sun.intensity=.82f;sun.color=Color.white;sun.shadows=LightShadows.None;
        sun.renderMode=LightRenderMode.ForcePixel;
        main=Pattern("base",(u,v)=>new Color(.25f+.46f*u,.12f+.32f*v,.08f+.13f*Wave(7*u+v),Mathf.Clamp01(1.65f*v-.14f)));
        accent=Pattern("accent",(u,v)=>new Color(.04f+.12f*v,.35f+.33f*Wave(2*u+v),.91f-.42f*u,.84f));
        mask=Pattern("mask",(u,v)=>new Color(.12f+.88f*Wave(4*u-2*v),v,1-v,.64f));
        normal=Pattern("normal",(u,v)=>new Color(1,.5f+.24f*Mathf.Sin(32*v*Mathf.PI),1,.5f+.3f*Mathf.Cos(32*u*Mathf.PI)));
        region=Pattern("region",(u,v)=>Color.red);
        gradient=Pattern("gradient",(u,v)=>new Color(u,v,1-u,.1f+.8f*v));
        checker=Pattern("wall",(u,v)=>(((int)(u*16)+(int)(v*16))%2==0)?new Color(.11f,.26f,.32f):new Color(.033f,.07f,.14f));
        // Unity 5.6's legacy Mono and the 2019 runtime have different Random implementations.
        uint rng=712;
        noise=Pattern("noise",(u,v)=>{
            rng=unchecked(1664525u*rng+1013904223u);
            return new Color((rng>>24)/255f,.47f,.19f,1);
        });
        sphere=MakeSphere(48,32);
        ball=Surface("test",sphere);ball.enabled=false;
        wall=Panel("backdrop",new Vector3(0,0,1.35f),4,4);
        var back=new Material(library["lilToon"]);
        back.renderQueue=1000;F(back,"_AsUnlit",1);F(back,"_UseOutline",0);
        F(back,"_Cull",0);T(back,"_MainTex",checker);
        wall.sharedMaterial=back;
    }
    Color[] ReadFrame()
    {
        var old=RenderTexture.active;
        try{
            cam.Render();RenderTexture.active=target;
            read.ReadPixels(new Rect(0,0,N,N),0,0,false);
            return read.GetPixels();
        }finally{RenderTexture.active=old;}
    }
    static float Diff(Color a,Color b)
    {
        return (Mathf.Abs(a.r-b.r)+Mathf.Abs(a.g-b.g)+Mathf.Abs(a.b-b.b))/3;
    }
    static float Delta(Color[] frame,Color first)
    {
        double sum=0;
        foreach(var c in frame)sum+=Diff(c,first);
        return (float)(sum/frame.Length);
    }
    static float Delta(Color[] a,Color[] b,int from,int to)
    {
        double sum=0;
        for(int i=0;i<N*N;i++)if(i%N>=from && i%N<to)sum+=Diff(a[i],b[i]);
        return (float)(sum/(N*(to-from)));
    }
    static byte Byte(float x){return (byte)Mathf.RoundToInt(Mathf.Clamp01(Mathf.LinearToGammaSpace(x))*255);}
    Color[] Record(string name,string id,Color[] previous,bool visible)
    {
        var frame=ReadFrame();
        var pixels=new Color32[N*N];
        int magenta=0,bad=0,changed=0;
        double mean=0,delta=0;
        float max=0;
        for(int i=0;i<frame.Length;i++){
            var c=frame[i];
            if(float.IsNaN(c.r+c.g+c.b) || float.IsInfinity(c.r+c.g+c.b))bad++;
            if(c.r>.95f && c.g<.008f && c.b>.95f)magenta++;
            float d=Diff(c,previous[i]);
            if(d>.004f)changed++;
            max=Mathf.Max(max,d);delta+=d;mean+=(c.r+c.g+c.b)/3;
            pixels[i]=new Color32(Byte(c.r),Byte(c.g),Byte(c.b),255);
        }
        results.WriteLine(string.Format("{0},{1},{2},{3},{4},{5:F7},{6:F7},{7:F7}",name,id,changed,magenta,bad,mean/frame.Length,delta/frame.Length,max));
        results.Flush();
        Expect(magenta==0 && bad==0 && (!visible || changed>32),name+" "+id+" changed="+changed+" magenta="+magenta+" invalid="+bad);
        preview.SetPixels32(pixels);preview.Apply(false);
        File.WriteAllBytes(PathFor(name+"_"+id+".png"),preview.EncodeToPNG());
        images++;
        return frame;
    }
}
