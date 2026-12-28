using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

// A scratch project has no shipping scenes. Automatic fog stripping would
// infer "no fog" and remove all three variants used by KK scene controls.
public static class KKBuildSettings
{
    public static void Configure()
    {
        if (!Environment.GetCommandLineArgs().Contains("-batchmode")) throw new InvalidOperationException("Batch workspace required");
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64,false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneWindows64,new[]{UnityEngine.Rendering.GraphicsDeviceType.Direct3D11});
        if(PlayerSettings.colorSpace!=ColorSpace.Linear)PlayerSettings.colorSpace=ColorSpace.Linear;
        var settings = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset")[0]);
        settings.FindProperty("m_FogStripping").intValue=1;
        settings.FindProperty("m_FogKeepLinear").boolValue=true;
        settings.FindProperty("m_FogKeepExp").boolValue=true;
        settings.FindProperty("m_FogKeepExp2").boolValue=true;
        settings.ApplyModifiedPropertiesWithoutUndo();
        AssetDatabase.SaveAssets();
        Debug.Log("[KK56] linear D3D11, fog: off, linear, exp, exp2");
    }
}
