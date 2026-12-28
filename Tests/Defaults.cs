using System;
using System.Collections;
using UnityEngine;

public sealed partial class Series
{
    IEnumerator Defaults()
    {
        var mat=new Material(Resources.Load<Shader>("LTKKDefaults"));
        var old=RenderTexture.active;
        try{
            Graphics.Blit(null,target,mat);
            RenderTexture.active=target;
            read.ReadPixels(new Rect(0,0,N,N),0,0,false);
            for(int i=0;i<5;i++){
                var c=read.GetPixel(N*(1+2*i)/10,N/2);
                tests.WriteLine("DATA\t"+i+" "+c.r+" "+c.g+" "+c.b+" "+c.a);
                Expect(!float.IsNaN(c.r+c.g+c.b+c.a),"defaults case "+i);
            }
        }finally{RenderTexture.active=old;Destroy(mat);}
        yield return null;
    }
}
