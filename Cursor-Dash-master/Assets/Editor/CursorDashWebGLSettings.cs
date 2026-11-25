using UnityEditor;
using UnityEngine;

public static class CursorDashWebGLSettings
{
    internal static void RegisterScenes()
    {
        EditorBuildSettings.scenes = new[] {
            new EditorBuildSettingsScene("Assets/Scenes/Login.unity", true),
            new EditorBuildSettingsScene("Assets/Scenes/Cyberpunk.unity", true),
            new EditorBuildSettingsScene("Assets/Scenes/01.StageSelectScene.unity", true)
        };
    }
    [MenuItem("Tools/CursorDash Remake/Finalize WebGL Settings")]
    public static void Apply()
    {
        if (EditorApplication.isPlaying) throw new System.InvalidOperationException("Exit Play Mode first.");
        RegisterScenes();
        PlayerSettings.defaultScreenWidth = 540;
        PlayerSettings.defaultScreenHeight = 960;
        PlayerSettings.defaultWebScreenWidth = 540;
        PlayerSettings.defaultWebScreenHeight = 960;
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
        PlayerSettings.WebGL.template = "PROJECT:CursorDash";
        AssetDatabase.SaveAssets();
        Debug.Log("CURSORDASH_WEBGL_SETTINGS: Login → Cyberpunk, 540x960, portrait template.");
    }
}
