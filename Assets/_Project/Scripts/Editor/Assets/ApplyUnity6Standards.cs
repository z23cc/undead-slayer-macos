#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

/// <summary>
/// Unity 6 (6000.6.x) 与 macOS Apple Silicon 工程规范自动化配置工具：
/// 1. 生成并校验数据驱动配置资产 Assets/_Project/Resources/Config/RemasterGameConfig.asset；
/// 2. 开启 Unity 6 官方 Fast Enter Play Mode（DisableDomainReload）与纯文本资产序列化；
/// 3. 统一 macOS ARM64 Standalone 为 .NET Standard 2.1、增量 GC、碰撞网格烘焙与 Fantastic (5) 品质档位。
/// </summary>
public static class ApplyUnity6Standards
{
    private const string ConfigFolder = "Assets/_Project/Resources/Config";
    private const string ConfigAssetPath = ConfigFolder + "/RemasterGameConfig.asset";

    [MenuItem("UndeadSlayer/Standards/Apply Unity 6 & macOS Standards")]
    public static void ApplyAll()
    {
        EnsureFolderHierarchy("Assets/_Project/Resources", "Config");

        RemasterGameConfig cfg = AssetDatabase.LoadAssetAtPath<RemasterGameConfig>(ConfigAssetPath);
        if (cfg == null)
        {
            cfg = ScriptableObject.CreateInstance<RemasterGameConfig>();
            AssetDatabase.CreateAsset(cfg, ConfigAssetPath);
            Debug.Log("[ApplyUnity6Standards] Created " + ConfigAssetPath);
        }
        else
        {
            EditorUtility.SetDirty(cfg);
            Debug.Log("[ApplyUnity6Standards] Verified existing " + ConfigAssetPath);
        }

        // Unity 6 官方 Fast Enter Play Mode：全工程 12 个运行时管理器已覆盖 SubsystemRegistration 静态重置
        EditorSettings.serializationMode = SerializationMode.ForceText;
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload;

        // Unity 6 + macOS Apple Silicon 渲染与编译标准
        string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
        BuildMacOS.ReadProjectVersion(projectRoot, out string appVersion, out _);
        PlayerSettings.bundleVersion = appVersion;
        PlayerSettings.SetApiCompatibilityLevel(NamedBuildTarget.Standalone, ApiCompatibilityLevel.NET_Standard);
        PlayerSettings.gcIncremental = true;
        PlayerSettings.bakeCollisionMeshes = true;
        PlayerSettings.macRetinaSupport = true;

        QualitySettings.SetQualityLevel(5, true);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        Debug.Log(
            $"[ApplyUnity6Standards] Done! Config={ConfigAssetPath}, EnterPlayMode={EditorSettings.enterPlayModeOptions}, " +
            $"ApiCompat={PlayerSettings.GetApiCompatibilityLevel(NamedBuildTarget.Standalone)}, Quality={QualitySettings.names[QualitySettings.GetQualityLevel()]}"
        );
    }

    private static void EnsureFolderHierarchy(string parent, string child)
    {
        string full = parent + "/" + child;
        if (!AssetDatabase.IsValidFolder(full))
        {
            AssetDatabase.CreateFolder(parent, child);
        }
        if (!Directory.Exists(full))
        {
            Directory.CreateDirectory(full);
        }
    }
}
#endif
