#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// macOS Apple Silicon (Metal) 专属资产压缩与过滤优化工具：
/// 1. 识别全工程 3D 材质贴图，启用 Kaiser Mipmap + Trilinear + Aniso 8 消除斜视角地面与模型闪烁；
/// 2. 为 Standalone 平台全部满足 4 的倍数尺寸贴图配置高质量 BC7 硬件压缩（画质近无损、显存与包体降低 60%+），
///    应用图标与超小/非 4 倍数贴图保留 RGBA32 无损格式；
/// 3. 长 BGM 启用 Streaming + 立体声 Vorbis（大幅降低内存与启动耗时），短音效启用 DecompressOnLoad + Mono Vorbis。
/// 可通过菜单 Tools/Undead Slayer/Optimize macOS Assets 或命令行 `-executeMethod OptimizeMacOSAssets.PerformOptimization` 执行。
/// </summary>
public static class OptimizeMacOSAssets
{
    private const string StandalonePlatform = "Standalone";

    private static readonly HashSet<string> ThreeDShaders = new HashSet<string>(StringComparer.Ordinal)
    {
        "Mobile/Diffuse",
        "Mobile/VertexLit",
        "Mobile/VertexLit (Only Directional Lights)",
        "Mobile/Bumped Specular",
        "Mobile/Legacy/Lightmap/Lightmap Only"
    };

    [MenuItem("Tools/Undead Slayer/Optimize macOS Assets (BC7 + Vorbis)")]
    public static void PerformOptimization()
    {
        HashSet<string> threeDTextures = CollectThreeDTexturePaths();
        int texUpdated = OptimizeTextures(threeDTextures);
        int audioUpdated = OptimizeAudioClips();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log(
            "[OptimizeMacOSAssets] Done! 3D textures identified=" + threeDTextures.Count
            + ", textures updated=" + texUpdated
            + ", audio clips updated=" + audioUpdated
        );
    }

    private static HashSet<string> CollectThreeDTexturePaths()
    {
        HashSet<string> result = new HashSet<string>(StringComparer.Ordinal);
        string[] matGuids = AssetDatabase.FindAssets("t:Material", new string[] { "Assets/_Project" });
        for (int i = 0; i < matGuids.Length; i++)
        {
            string matPath = AssetDatabase.GUIDToAssetPath(matGuids[i]);
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null || mat.shader == null || !ThreeDShaders.Contains(mat.shader.name))
            {
                continue;
            }
            Shader shader = mat.shader;
            int propCount = shader.GetPropertyCount();
            for (int p = 0; p < propCount; p++)
            {
                if (shader.GetPropertyType(p) != UnityEngine.Rendering.ShaderPropertyType.Texture)
                {
                    continue;
                }
                string propName = shader.GetPropertyName(p);
                Texture tex = mat.GetTexture(propName);
                if (tex != null)
                {
                    string texPath = AssetDatabase.GetAssetPath(tex);
                    if (!string.IsNullOrEmpty(texPath))
                    {
                        result.Add(texPath);
                    }
                }
            }
        }
        return result;
    }

    private static int OptimizeTextures(HashSet<string> threeDTextures)
    {
        string[] texGuids = AssetDatabase.FindAssets("t:Texture2D", new string[] { "Assets/_Project" });
        int updated = 0;

        AssetDatabase.StartAssetEditing();
        try
        {
            for (int i = 0; i < texGuids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(texGuids[i]);
                if (string.IsNullOrEmpty(path) || !path.EndsWith(".png", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }
                TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null)
                {
                    continue;
                }

                bool isAppIcon = path.EndsWith("app_icon_512.png", StringComparison.OrdinalIgnoreCase);
                bool is3D = !isAppIcon && threeDTextures.Contains(path);

                int srcW;
                int srcH;
                importer.GetSourceTextureWidthAndHeight(out srcW, out srcH);
                bool canUseBc7 = !isAppIcon && srcW >= 16 && srcH >= 16 && (srcW % 4 == 0) && (srcH % 4 == 0);

                bool changed = false;

                if (isAppIcon)
                {
                    if (importer.mipmapEnabled)
                    {
                        importer.mipmapEnabled = false;
                        changed = true;
                    }
                    if (importer.npotScale != TextureImporterNPOTScale.None)
                    {
                        importer.npotScale = TextureImporterNPOTScale.None;
                        changed = true;
                    }
                }
                else if (is3D)
                {
                    if (!importer.mipmapEnabled)
                    {
                        importer.mipmapEnabled = true;
                        changed = true;
                    }
                    if (importer.mipmapFilter != TextureImporterMipFilter.KaiserFilter)
                    {
                        importer.mipmapFilter = TextureImporterMipFilter.KaiserFilter;
                        changed = true;
                    }
                    if (importer.filterMode != FilterMode.Trilinear)
                    {
                        importer.filterMode = FilterMode.Trilinear;
                        changed = true;
                    }
                    if (importer.anisoLevel != 8)
                    {
                        importer.anisoLevel = 8;
                        changed = true;
                    }
                }
                else
                {
                    if (importer.mipmapEnabled)
                    {
                        importer.mipmapEnabled = false;
                        changed = true;
                    }
                    if (importer.npotScale != TextureImporterNPOTScale.None)
                    {
                        importer.npotScale = TextureImporterNPOTScale.None;
                        changed = true;
                    }
                }

                TextureImporterPlatformSettings ps = importer.GetPlatformTextureSettings(StandalonePlatform);
                TextureImporterFormat desiredFormat = canUseBc7 ? TextureImporterFormat.BC7 : TextureImporterFormat.RGBA32;
                int desiredMaxSize = 2048;
                int desiredQuality = 100;

                if (!ps.overridden
                    || ps.format != desiredFormat
                    || ps.maxTextureSize != desiredMaxSize
                    || ps.compressionQuality != desiredQuality
                    || ps.crunchedCompression)
                {
                    ps.name = StandalonePlatform;
                    ps.overridden = true;
                    ps.format = desiredFormat;
                    ps.maxTextureSize = desiredMaxSize;
                    ps.compressionQuality = desiredQuality;
                    ps.crunchedCompression = false;
                    importer.SetPlatformTextureSettings(ps);
                    changed = true;
                }

                if (changed)
                {
                    importer.SaveAndReimport();
                    updated++;
                }
            }
        }
        finally
        {
            AssetDatabase.StopAssetEditing();
        }
        return updated;
    }

    private static int OptimizeAudioClips()
    {
        string[] audioGuids = AssetDatabase.FindAssets("t:AudioClip", new string[] { "Assets/_Project" });
        int updated = 0;

        AssetDatabase.StartAssetEditing();
        try
        {
            for (int i = 0; i < audioGuids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(audioGuids[i]);
                AudioImporter importer = AssetImporter.GetAtPath(path) as AudioImporter;
                if (importer == null)
                {
                    continue;
                }
                AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                string fileName = Path.GetFileName(path);
                bool isBgm = path.IndexOf("/Audio/Music/", StringComparison.OrdinalIgnoreCase) >= 0
                    || fileName.StartsWith("bgm_", StringComparison.OrdinalIgnoreCase)
                    || (clip != null && clip.length >= 10f);

                bool desiredMono = !isBgm;
                AudioImporterSampleSettings desired = new AudioImporterSampleSettings
                {
                    loadType = isBgm ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad,
                    compressionFormat = AudioCompressionFormat.Vorbis,
                    quality = isBgm ? 0.78f : 0.70f,
                    sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate
                };

                bool changed = false;
                if (importer.forceToMono != desiredMono)
                {
                    importer.forceToMono = desiredMono;
                    changed = true;
                }

                AudioImporterSampleSettings current = importer.GetOverrideSampleSettings(StandalonePlatform);
                bool hasOverride = importer.ContainsSampleSettingsOverride(StandalonePlatform);
                if (!hasOverride
                    || current.loadType != desired.loadType
                    || current.compressionFormat != desired.compressionFormat
                    || Mathf.Abs(current.quality - desired.quality) > 0.01f
                    || current.sampleRateSetting != desired.sampleRateSetting)
                {
                    importer.SetOverrideSampleSettings(StandalonePlatform, desired);
                    changed = true;
                }

                if (changed)
                {
                    importer.SaveAndReimport();
                    updated++;
                }
            }
        }
        finally
        {
            AssetDatabase.StopAssetEditing();
        }
        return updated;
    }
}
#endif
