using System;
using System.IO;
using UnityEditor;
using UnityEngine;

public static class Helper
{
    public static void Build(){
        if(Application.unityVersion!="5.6.2f1" || !File.Exists(".ltkk-helper"))throw new Exception("Wrong workspace");
        KKBuildSettings.Configure();
        string[] images={"Assets/LiquidPatternRG.png","Assets/LiquidNormalPacked.png"};
        foreach(var image in images){
            var ti=(TextureImporter)AssetImporter.GetAtPath(image);
            ti.textureType=TextureImporterType.Default;
            ti.sRGBTexture=true;ti.mipmapEnabled=true;ti.isReadable=false;
            ti.wrapMode=TextureWrapMode.Repeat;
            ti.filterMode=FilterMode.Bilinear;ti.anisoLevel=1;
            ti.alphaIsTransparency=false;
            ti.textureCompression=TextureImporterCompression.Compressed;
            ti.SaveAndReimport();
        }
        var item=new AssetBundleBuild {assetBundleName="ltkkpack.unity3d",
            assetNames=new[]{"Assets/LTKKPack.shader",images[0],images[1]}};
        Directory.CreateDirectory("Bundles");
        if(!BuildPipeline.BuildAssetBundles("Bundles",new[]{item},BuildAssetBundleOptions.ChunkBasedCompression|
            BuildAssetBundleOptions.ForceRebuildAssetBundle|BuildAssetBundleOptions.DeterministicAssetBundle,
            BuildTarget.StandaloneWindows64))throw new Exception("No helper bundle");
        var bundle=AssetBundle.LoadFromFile(Path.GetFullPath("Bundles/"+item.assetBundleName));
        if(!bundle)throw new Exception("Cannot load helper");
        try{
            var shader=bundle.LoadAsset<Shader>("LTKKPack");
            foreach(var image in images)
                if(!bundle.LoadAsset<Texture2D>(image))throw new Exception("Missing "+image);
            if(!shader || !shader.isSupported)throw new Exception("Unsupported LTKKPack");
            var m=new Material(shader);
            if(m.passCount!=2 || !m.SetPass(0) || !m.SetPass(1))throw new Exception("Missing helper passes");
            UnityEngine.Object.DestroyImmediate(m);
        }finally{bundle.Unload(true);}
        Debug.Log("[P2] Helper PASS");
    }
}
