#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>DLL 模组转换器独立安卓应用构建入口。</summary>
public static class ConverterBuilder
{
    private const string PackageName = "com.funcore.wcemodconverter";
    private const string EntryScene = "Assets/Scenes/main.unity";
    private const string OutputDir = "Build";
    private const string ApkName = "DllModConverter.apk";

    [MenuItem("转换器/构建 Android APK", false, 1)]
    public static void BuildApk()
    {
        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);

        PlayerSettings.productName = "DLL Mod Converter";
        PlayerSettings.companyName = "Funcore Games";
        PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, PackageName);
        PlayerSettings.bundleVersion = "1.3.0";
        PlayerSettings.Android.bundleVersionCode = 130;

        PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
        PlayerSettings.allowedAutorotateToPortrait = true;
        PlayerSettings.allowedAutorotateToLandscapeLeft = true;
        PlayerSettings.allowedAutorotateToLandscapeRight = true;
        PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.SetManagedStrippingLevel(BuildTargetGroup.Android, ManagedStrippingLevel.Disabled);
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
        PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevel29;
        PlayerSettings.Android.forceInternetPermission = false;
        PlayerSettings.Android.forceSDCardPermission = true;
        PlayerSettings.Android.blitType = AndroidBlitType.Always;

        try
        {
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { UnityEngine.Rendering.GraphicsDeviceType.OpenGLES3 });
        }
        catch (Exception e) { Debug.LogWarning("[Converter] Graphics API 设置失败: " + e.Message); }

        AssetDatabase.SaveAssets();

        // 用 Unity 自己生成场景，避免手写 YAML 版本差异
        string sceneDir = Path.GetDirectoryName(EntryScene);
        if (!Directory.Exists(sceneDir)) Directory.CreateDirectory(sceneDir);
        var scene = UnityEditor.SceneManagement.EditorSceneManager.NewScene(
            UnityEditor.SceneManagement.NewSceneSetup.EmptyScene,
            UnityEditor.SceneManagement.NewSceneMode.Single);
        var appGo = new GameObject("ConverterApp");
        appGo.AddComponent<ConverterApp>();
        UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene, EntryScene);
        AssetDatabase.Refresh();

        if (!Directory.Exists(OutputDir)) Directory.CreateDirectory(OutputDir);
        string path = Path.Combine(OutputDir, ApkName);
        var options = new BuildPlayerOptions
        {
            scenes = new[] { EntryScene },
            locationPathName = path,
            target = BuildTarget.Android,
            options = BuildOptions.None
        };

        Debug.Log("[Converter] 开始构建 " + path + " arch=" + PlayerSettings.Android.targetArchitectures);
        BuildReport report = BuildPipeline.BuildPlayer(options);
        if (report.summary.result == BuildResult.Succeeded)
        {
            Debug.Log("[Converter] 构建成功: " + path + " (" + (report.summary.totalSize / 1048576f).ToString("F1") + " MB)");
            return;
        }
        Debug.LogError("[Converter] 构建失败: " + report.summary.result + "，错误数 " + report.summary.totalErrors);
        if (Application.isBatchMode) EditorApplication.Exit(1);
    }
}
#endif
