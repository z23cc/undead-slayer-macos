#if UNITY_EDITOR
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// macOS 原生 Apple Silicon (ARM64 / Metal) 无头构建脚本（兼容 Unity 6+），
/// 供命令行 `-executeMethod BuildMacOS.PerformBuild` 调用，输出 Builds/UndeadSlayer.app。
/// </summary>
public static class BuildMacOS
{
    public static void PerformBuild()
    {
        string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
        string buildsDir = Path.Combine(projectRoot, "Builds");
        Directory.CreateDirectory(buildsDir);
        string appPath = Path.Combine(buildsDir, "UndeadSlayer.app");

        if (Directory.Exists(appPath))
        {
            Directory.Delete(appPath, true);
        }

        PlayerSettings.companyName = "hidea";
        PlayerSettings.productName = "亡灵杀手";
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone, "com.nhncorp.skundeadgr.macos");
        PlayerSettings.bundleVersion = "3.1.7-macos";

        // 原生 Apple Silicon ARM64 (1 = ARM64, 2 = Universal) + Metal 渲染
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
        PlayerSettings.SetArchitecture(NamedBuildTarget.Standalone, 1);
        PlayerSettings.SetApiCompatibilityLevel(NamedBuildTarget.Standalone, ApiCompatibilityLevel.NET_Unity_4_8);

        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneOSX, false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneOSX, new GraphicsDeviceType[] { GraphicsDeviceType.Metal });

        // 桌面窗口与 Retina 高分屏体验
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        PlayerSettings.defaultScreenWidth = 1440;
        PlayerSettings.defaultScreenHeight = 900;
        PlayerSettings.resizableWindow = true;
        PlayerSettings.macRetinaSupport = true;
        PlayerSettings.runInBackground = false;
        PlayerSettings.SplashScreen.backgroundColor = Color.black;
        PlayerSettings.SplashScreen.overlayOpacity = 0f;

        Texture2D icon512 = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Settings/Icons/app_icon_512.png");
        if (icon512 != null)
        {
            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new Texture2D[] { icon512 }, IconKind.Any);
            int[] standaloneSizes = PlayerSettings.GetIconSizes(NamedBuildTarget.Standalone, IconKind.Application);
            if (standaloneSizes != null && standaloneSizes.Length > 0)
            {
                Texture2D[] standaloneIcons = Enumerable.Repeat(icon512, standaloneSizes.Length).ToArray();
                PlayerSettings.SetIcons(NamedBuildTarget.Standalone, standaloneIcons, IconKind.Application);
            }
        }

        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.StandaloneOSX)
        {
            EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Standalone, BuildTarget.StandaloneOSX);
        }

        string[] scenes = EditorBuildSettings.scenes
            .Where(s => s.enabled && File.Exists(Path.Combine(projectRoot, s.path)))
            .Select(s => s.path)
            .ToArray();

        if (scenes.Length == 0)
        {
            Debug.LogError("[BuildMacOS] No enabled scenes found in EditorBuildSettings!");
            EditorApplication.Exit(1);
            return;
        }

        Debug.Log("[BuildMacOS] Building " + scenes.Length + " scenes (Unity " + Application.unityVersion + ") to " + appPath);
        BuildPlayerOptions opts = new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = appPath,
            target = BuildTarget.StandaloneOSX,
            options = BuildOptions.None
        };

        BuildReport report = BuildPipeline.BuildPlayer(opts);
        BuildSummary summary = report.summary;
        if (summary.result == BuildResult.Succeeded)
        {
            Debug.Log("[BuildMacOS] SUCCESS: " + appPath + " (" + summary.totalSize + " bytes)");
        }
        else
        {
            Debug.LogError("[BuildMacOS] FAILED: " + summary.result + " errors=" + summary.totalErrors);
            EditorApplication.Exit(1);
        }
    }
}
#endif
