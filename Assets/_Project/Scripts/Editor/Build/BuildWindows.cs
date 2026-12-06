#if UNITY_EDITOR
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Windows 64 位（x64 / Direct3D11 + Vulkan）无头构建脚本（兼容 Unity 6+），
/// 供命令行 `-executeMethod BuildWindows.PerformBuild` 调用，输出 Builds/Windows/UndeadSlayer.exe。
/// 需在 Unity Hub 中安装 Windows Build Support (Mono) 模块。
/// </summary>
public static class BuildWindows
{
    public static void PerformBuild()
    {
        if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64))
        {
            Debug.LogError("[BuildWindows] Windows Build Support module is not installed in this Unity Editor.");
            EditorApplication.Exit(1);
            return;
        }

        string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
        string outDir = Path.Combine(projectRoot, "Builds", "Windows");
        if (Directory.Exists(outDir))
        {
            Directory.Delete(outDir, true);
        }
        Directory.CreateDirectory(outDir);
        string exePath = Path.Combine(outDir, "UndeadSlayer.exe");

        PlayerSettings.companyName = "hidea";
        PlayerSettings.productName = "亡灵杀手";
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone, "com.nhncorp.skundeadgr.win64");
        PlayerSettings.bundleVersion = "3.1.7-desktop";

        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
        PlayerSettings.SetApiCompatibilityLevel(NamedBuildTarget.Standalone, ApiCompatibilityLevel.NET_Unity_4_8);

        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64, false);
        PlayerSettings.SetGraphicsAPIs(
            BuildTarget.StandaloneWindows64,
            new GraphicsDeviceType[] { GraphicsDeviceType.Direct3D11, GraphicsDeviceType.Vulkan }
        );

        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        PlayerSettings.defaultScreenWidth = 1440;
        PlayerSettings.defaultScreenHeight = 900;
        PlayerSettings.resizableWindow = true;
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

        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.StandaloneWindows64)
        {
            EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64);
        }

        string[] scenes = EditorBuildSettings.scenes
            .Where(s => s.enabled && File.Exists(Path.Combine(projectRoot, s.path)))
            .Select(s => s.path)
            .ToArray();

        if (scenes.Length == 0)
        {
            Debug.LogError("[BuildWindows] No enabled scenes found in EditorBuildSettings!");
            EditorApplication.Exit(1);
            return;
        }

        Debug.Log("[BuildWindows] Building " + scenes.Length + " scenes (Unity " + Application.unityVersion + ") to " + exePath);
        BuildPlayerOptions opts = new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = exePath,
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None
        };

        BuildReport report = BuildPipeline.BuildPlayer(opts);
        BuildSummary summary = report.summary;
        if (summary.result == BuildResult.Succeeded)
        {
            Debug.Log("[BuildWindows] SUCCESS: " + exePath + " (" + summary.totalSize + " bytes)");
        }
        else
        {
            Debug.LogError("[BuildWindows] FAILED: " + summary.result + " errors=" + summary.totalErrors);
            EditorApplication.Exit(1);
        }
    }
}
#endif
