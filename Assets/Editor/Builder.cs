using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

/// Command-line build entry points:
///   Unity -batchmode -quit -projectPath . -executeMethod Builder.BuildWebGL
///   Unity -batchmode -quit -projectPath . -executeMethod Builder.BuildWindows
public static class Builder
{
    const string ScenePath = "Assets/Scenes/Main.unity";

    [MenuItem("Tools/Setup Scene")]
    public static void Setup()
    {
        Directory.CreateDirectory("Assets/Materials");
        Directory.CreateDirectory("Assets/Scenes");

        var mat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Lit.mat");
        if (mat == null)
        {
            mat = new Material(Shader.Find("Standard"));
            mat.SetFloat("_Glossiness", 0.25f);
            AssetDatabase.CreateAsset(mat, "Assets/Materials/Lit.mat");
        }

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        var cam = camGo.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = 9.6f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.16f, 0.12f, 0.1f);
        camGo.transform.position = new Vector3(0, 0, -10);

        var hostGo = new GameObject("GameHost");
        var host = hostGo.AddComponent<GameHost>();
        host.cam = cam;
        host.lit = mat;

        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };

        PlayerSettings.companyName = "Pocket Arcade";
        PlayerSettings.productName = "Pocket Arcade";
        PlayerSettings.SplashScreen.show = false;
        PlayerSettings.SplashScreen.showUnityLogo = false;
        PlayerSettings.defaultWebScreenWidth = 540;
        PlayerSettings.defaultWebScreenHeight = 960;
        PlayerSettings.WebGL.template = "PROJECT:Arcade";
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
        PlayerSettings.WebGL.decompressionFallback = true;
        PlayerSettings.WebGL.dataCaching = true;
        PlayerSettings.defaultScreenWidth = 540;
        PlayerSettings.defaultScreenHeight = 960;
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        PlayerSettings.resizableWindow = true;
        AssetDatabase.SaveAssets();
    }

    public static void BuildWebGL()
    {
        Build(BuildTarget.WebGL, "Builds/WebGL");
    }

    public static void BuildWindows()
    {
        Build(BuildTarget.StandaloneWindows64, "Builds/Win/PocketArcade.exe");
    }

    static void Build(BuildTarget target, string path)
    {
        ArtImporter.ReimportAll();
        Setup();
        var opts = new BuildPlayerOptions
        {
            scenes = new[] { ScenePath },
            locationPathName = path,
            target = target,
            options = BuildOptions.None
        };
        var report = BuildPipeline.BuildPlayer(opts);
        Debug.Log("BUILD RESULT: " + report.summary.result + " size=" + report.summary.totalSize + " errors=" + report.summary.totalErrors);
        if (report.summary.result != BuildResult.Succeeded) EditorApplication.Exit(1);
    }
}
