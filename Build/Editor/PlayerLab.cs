using System;
using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;

[InitializeOnLoad]
public static class PlayerLab
{
    const string Key="LilP2.Start";
    static readonly string Output=Environment.GetEnvironmentVariable("LTKK_OUTPUT");
    static PlayerLab(){if(!string.IsNullOrEmpty(Output))EditorApplication.update+=Poll;}
    static void Poll(){
        long start;
        if(!long.TryParse(SessionState.GetString(Key,""),out start))return;
        var file=Path.Combine(Output,"complete.txt");
        if(EditorApplication.isPaused)EditorApplication.isPaused=false;
        if(!File.Exists(file) && DateTime.UtcNow.Ticks-start<TimeSpan.FromMinutes(10).Ticks)return;
        if(EditorApplication.isPlaying){EditorApplication.isPlaying=false;return;}
        bool ok=File.Exists(file) && File.ReadAllText(file)=="PASS";
        SessionState.EraseString(Key);
        EditorApplication.update-=Poll;
        Debug.Log("[P2] Play "+(ok?"PASS":"FAIL"));
        EditorApplication.Exit(ok?0:1);
    }
    public static void Play(){
        if(string.IsNullOrEmpty(Output) || File.Exists(Path.Combine(Output,"complete.txt")))throw new Exception("Unsafe target");
#if UNITY_2019_1_OR_NEWER
        if(!File.Exists(".ltkk-ref"))throw new Exception("Reference workspace required");
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64,false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneWindows64,new[]{GraphicsDeviceType.Direct3D11});
        if(PlayerSettings.colorSpace!=ColorSpace.Linear)PlayerSettings.colorSpace=ColorSpace.Linear;
#else
        if(!File.Exists(".ltkk-test"))throw new Exception("KK workspace required");
        KKBuildSettings.Configure();
#endif
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        SessionState.SetString(Key,DateTime.UtcNow.Ticks.ToString());
        EditorApplication.isPlaying=true;
    }

#if !UNITY_2019_1_OR_NEWER
    public static void Player(){
        if(!File.Exists(".ltkk-test"))throw new Exception("KK workspace required");
        KKBuildSettings.Configure();
        PlayerSettings.companyName="Local Rendering QA";
        PlayerSettings.productName="LilToonKK-P2";
        PlayerSettings.runInBackground=true;
        PlayerSettings.displayResolutionDialog=ResolutionDialogSetting.Disabled;
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        if(!EditorSceneManager.SaveScene(scene,"Assets/Boot.unity"))throw new Exception("Cannot save test scene");
        Directory.CreateDirectory("Player");
        var error=BuildPipeline.BuildPlayer(new[]{"Assets/Boot.unity"},"Player/Series.exe",
            BuildTarget.StandaloneWindows64,BuildOptions.None);
        if(!string.IsNullOrEmpty(error))throw new Exception(error);
        Debug.Log("[P2] Player PASS");
    }
#endif
}
