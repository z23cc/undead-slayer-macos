#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Xml;
using System.Xml.Linq;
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

        ReadProjectVersion(projectRoot, out string appVersion, out int buildNumber);

        PlayerSettings.companyName = "hidea";
        PlayerSettings.productName = "亡灵杀手";
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone, "com.nhncorp.skundeadgr.macos");
        PlayerSettings.bundleVersion = appVersion;

        // 原生 Apple Silicon ARM64 (1 = ARM64) + Metal 渲染 + Unity 6 .NET Standard 2.1 + 增量 GC
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
        PlayerSettings.SetArchitecture(NamedBuildTarget.Standalone, 1);
        PlayerSettings.SetApiCompatibilityLevel(NamedBuildTarget.Standalone, ApiCompatibilityLevel.NET_Standard);
        PlayerSettings.gcIncremental = true;
        PlayerSettings.bakeCollisionMeshes = true;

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
            options = BuildOptions.StrictMode | BuildOptions.CompressWithLz4HC
        };

        BuildReport report = BuildPipeline.BuildPlayer(opts);
        BuildSummary summary = report.summary;
        if (summary.result == BuildResult.Succeeded)
        {
            SanitizeInfoPlist(appPath, appVersion, buildNumber);
            Debug.Log("[BuildMacOS] SUCCESS: " + appPath + " v" + appVersion + " (build " + buildNumber + ", " + summary.totalSize + " bytes)");
        }
        else
        {
            Debug.LogError("[BuildMacOS] FAILED: " + summary.result + " errors=" + summary.totalErrors);
            EditorApplication.Exit(1);
        }
    }

    /// <summary>
    /// 从环境变量（APP_VERSION / APP_BUILD_NUMBER）或仓库根目录 VERSION 文件解析单一版本号源，
    /// 生成严格单调递增的 CFBundleVersion（major * 1_000_000 + minor * 1_000 + patch）。
    /// </summary>
    public static void ReadProjectVersion(string projectRoot, out string version, out int buildNumber)
    {
        string raw = Environment.GetEnvironmentVariable("APP_VERSION");
        if (string.IsNullOrWhiteSpace(raw))
        {
            string versionFile = Path.Combine(projectRoot, "VERSION");
            if (File.Exists(versionFile))
            {
                raw = File.ReadAllText(versionFile, Encoding.UTF8).Trim();
            }
        }
        if (string.IsNullOrWhiteSpace(raw))
        {
            raw = "3.1.7";
        }
        if (AutoUpdater.TryParseSemVer(raw, out AutoUpdater.SemVer parsed))
        {
            version = parsed.ToString();
            buildNumber = AutoUpdater.ComputeBuildNumber(parsed);
        }
        else
        {
            version = raw.Trim();
            buildNumber = 3001007;
        }

        string envBuild = Environment.GetEnvironmentVariable("APP_BUILD_NUMBER");
        if (!string.IsNullOrWhiteSpace(envBuild) && int.TryParse(envBuild.Trim(), out int parsedBuild) && parsedBuild > 0)
        {
            buildNumber = parsedBuild;
        }
    }

    /// <summary>
    /// 规范化 macOS Info.plist：写入中文本地化声明、统一版本号与构建号、Retina 高分标记，
    /// 并移除纯单机离线应用不需要的 NSAllowsArbitraryLoads 明文网络放行项（保持纯 HTTPS ATS）与手柄声明。
    /// </summary>
    private static void SanitizeInfoPlist(string appPath, string appVersion, int buildNumber)
    {
        string plistPath = Path.Combine(appPath, "Contents", "Info.plist");
        if (!File.Exists(plistPath))
        {
            return;
        }
        XDocument doc = XDocument.Load(plistPath);
        XElement dict = doc.Root != null ? doc.Root.Element("dict") : null;
        if (dict == null)
        {
            return;
        }

        SetPlistValue(dict, "CFBundleDevelopmentRegion", new XElement("string", "zh_CN"));
        SetPlistValue(dict, "CFBundleShortVersionString", new XElement("string", appVersion));
        SetPlistValue(dict, "CFBundleVersion", new XElement("string", buildNumber.ToString()));
        SetPlistValue(dict, "LSApplicationCategoryType", new XElement("string", "public.app-category.action-games"));
        SetPlistValue(dict, "LSMinimumSystemVersion", new XElement("string", "13.0"));
        SetPlistValue(dict, "NSHighResolutionCapable", new XElement("true"));
        SetPlistValue(dict, "NSSupportsAutomaticGraphicsSwitching", new XElement("true"));
        RemovePlistKey(dict, "GCSupportsControllerUserInteraction");
        SetPlistValue(
            dict,
            "CFBundleLocalizations",
            new XElement("array", new XElement("string", "zh_CN"), new XElement("string", "en"))
        );
        RemovePlistKey(dict, "NSAppTransportSecurity");

        XmlWriterSettings settings = new XmlWriterSettings
        {
            Encoding = new UTF8Encoding(false),
            Indent = true,
            IndentChars = "  ",
            NewLineChars = "\n"
        };
        string xmlText;
        using (MemoryStream ms = new MemoryStream())
        {
            using (XmlWriter writer = XmlWriter.Create(ms, settings))
            {
                doc.Save(writer);
            }
            xmlText = Encoding.UTF8.GetString(ms.ToArray());
        }
        // .NET XDocument 对无内部子集的 DTD 会输出多余的 "[]"，Apple plutil 不允许该语法
        xmlText = xmlText.Replace("PropertyList-1.0.dtd\"[]>", "PropertyList-1.0.dtd\">");
        File.WriteAllText(plistPath, xmlText + "\n", new UTF8Encoding(false));
        Debug.Log("[BuildMacOS] Sanitized Info.plist: " + plistPath);
    }

    private static void SetPlistValue(XElement dict, string keyName, XElement valueElement)
    {
        XElement existingKey = dict.Elements("key").FirstOrDefault(e => e.Value == keyName);
        if (existingKey != null)
        {
            XNode next = existingKey.NextNode;
            while (next != null && !(next is XElement))
            {
                next = next.NextNode;
            }
            if (next is XElement existingVal)
            {
                existingVal.ReplaceWith(valueElement);
                return;
            }
            existingKey.AddAfterSelf(valueElement);
            return;
        }
        dict.Add(new XElement("key", keyName), valueElement);
    }

    private static void RemovePlistKey(XElement dict, string keyName)
    {
        XElement existingKey = dict.Elements("key").FirstOrDefault(e => e.Value == keyName);
        if (existingKey == null)
        {
            return;
        }
        XNode next = existingKey.NextNode;
        while (next != null && !(next is XElement))
        {
            next = next.NextNode;
        }
        if (next is XElement existingVal)
        {
            existingVal.Remove();
        }
        existingKey.Remove();
    }
}
#endif
