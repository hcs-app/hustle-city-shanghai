using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// 建材质和场景、打包成 Mac 应用。菜单「Hustle City Shanghai / 打包」，命令行 -executeMethod Setup.Build
public static class Setup
{
    [MenuItem("Hustle City Shanghai/打包")]
    public static void Build()
    {
        if (!File.Exists("Assets/Resources/People/Male_Adult_10.prefab") || System.Environment.GetCommandLineArgs().Length > 0 && System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-people") >= 0) Import.People();
        if (!Directory.Exists("Assets/Resources/Street") || System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-street") >= 0) { AssetDatabase.DeleteAsset("Assets/Resources/Street"); Import.Street(); }
        const string scene = "Assets/Main.unity";
        if (!File.Exists(scene)) EditorSceneManager.SaveScene(EditorSceneManager.NewScene(NewSceneSetup.EmptyScene), scene);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(scene, true) };
        PlayerSettings.companyName = "Anagoge";
        PlayerSettings.productName = "Hustle City Shanghai";
        PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Standalone, "si.anagoge.hupiao");
        PlayerSettings.colorSpace = ColorSpace.Linear;
        PlayerSettings.runInBackground = true; PlayerSettings.macRetinaSupport = false; PlayerSettings.enableFrameTimingStats = true; PlayerSettings.gcIncremental = true; Debug.Log("TEST 分步回收 " + PlayerSettings.gcIncremental);
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        PlayerSettings.defaultScreenWidth = 1440;
        PlayerSettings.defaultScreenHeight = 900;
        PlayerSettings.resizableWindow = true;
        AssetDatabase.SaveAssets();
        var r = BuildPipeline.BuildPlayer(new[] { scene }, System.Linq.Enumerable.Contains(System.Environment.GetCommandLineArgs(), "-next") ? "BuildNext/HustleCityShanghai.app" : "Build/HustleCityShanghai.app", BuildTarget.StandaloneOSX, BuildOptions.None);
        Debug.Log($"BUILD {r.summary.result} 错误 {r.summary.totalErrors}");
        if (Application.isBatchMode) EditorApplication.Exit(r.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded ? 0 : 1);
    }
}
