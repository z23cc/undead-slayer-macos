using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// 高水准美术资产自动化装配工具（支持编辑器菜单与无头批处理调用）：
/// 1. 规范导入全部切线空间法线贴图（Assets/_Project/Art/Textures/NormalMaps/*_n.png）为 NormalMap + BC7 + Kaiser Mipmap；
/// 2. 规范导入 12 枚战魂赐福手绘徽章、重绘关键背景、Boss 透明立绘与高清应用图标；
/// 3. 自动为全工程匹配漫反射贴图的 3D 战场/Boss/主角铠甲/敌兵/武器材质绑定 `_BumpMap`；
/// 4. 规范导入 Blender 精雕武器 FBX（wp_0_hd / wp_1_hd / wp_2_hd），构建共享法线金属材质并安全挂载至 wp_0/1/2 预制体（保留原 GUID）。
/// </summary>
public static class ApplyRemasterArtAssets
{
    private const string NormalMapsFolder = "Assets/_Project/Art/Textures/NormalMaps";
    private const string BoonsFolder = "Assets/_Project/Resources/Boons";
    private const string MaterialsFolder = "Assets/_Project/Art/Materials";
    private const string WeaponModelsFolder = "Assets/_Project/Art/Models/Weapons";
    private const string WeaponAtlasTexPath = "Assets/_Project/Art/Textures/wp_remaster_atlas.png";
    private const string WeaponAtlasNormalPath = "Assets/_Project/Art/Textures/NormalMaps/wp_remaster_atlas_n.png";
    private const string WeaponHdMatPath = "Assets/_Project/Art/Materials/wp_remaster_hd.mat";
    private const string ProgressionAtlasTexPath = "Assets/_Project/Art/Textures/wp_progression_atlas.png";
    private const string ProgressionAtlasNormalPath = "Assets/_Project/Art/Textures/NormalMaps/wp_progression_atlas_n.png";
    private const string ProgressionHdMatPath = "Assets/_Project/Art/Materials/wp_progression_hd.mat";
    private const string LegendaryAtlasTexPath = "Assets/_Project/Art/Textures/wp_legendary_atlas.png";
    private const string LegendaryAtlasNormalPath = "Assets/_Project/Art/Textures/NormalMaps/wp_legendary_atlas_n.png";
    private const string LegendaryHdMatPath = "Assets/_Project/Art/Materials/wp_legendary_hd.mat";
    private const string GeneralAtlasTexPath = "Assets/_Project/Art/Textures/wp_general_atlas.png";
    private const string GeneralAtlasNormalPath = "Assets/_Project/Art/Textures/NormalMaps/wp_general_atlas_n.png";
    private const string GeneralHdMatPath = "Assets/_Project/Art/Materials/wp_general_hd.mat";

    [MenuItem("UndeadSlayer/Art/Apply Remaster Art, Normal Maps & Blender Weapons")]
    public static void ApplyAll()
    {
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        int normalCount = ConfigureNormalMaps();
        int boonCount = ConfigureBoonIcons();
        ConfigureKeyArtTextures();
        int boundMatCount = BindNormalMapsToMaterials();
        int weaponCount = ConfigureAndBindBlenderWeapons();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        Debug.Log(
            $"[ApplyRemasterArtAssets] Done! NormalMaps={normalCount}, BoonIcons={boonCount}, " +
            $"MaterialsBound={boundMatCount}, BlenderWeapons={weaponCount}"
        );
    }

    private static int ConfigureNormalMaps()
    {
        if (!AssetDatabase.IsValidFolder(NormalMapsFolder))
        {
            return 0;
        }
        string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { NormalMapsFolder });
        int count = 0;
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
            {
                continue;
            }
            bool dirty = false;
            if (importer.textureType != TextureImporterType.NormalMap)
            {
                importer.textureType = TextureImporterType.NormalMap;
                dirty = true;
            }
            if (importer.sRGBTexture)
            {
                importer.sRGBTexture = false;
                dirty = true;
            }
            if (!importer.mipmapEnabled)
            {
                importer.mipmapEnabled = true;
                dirty = true;
            }
            if (importer.mipmapFilter != TextureImporterMipFilter.KaiserFilter)
            {
                importer.mipmapFilter = TextureImporterMipFilter.KaiserFilter;
                dirty = true;
            }
            if (importer.anisoLevel < 8)
            {
                importer.anisoLevel = 8;
                dirty = true;
            }

            TextureImporterPlatformSettings mac = importer.GetPlatformTextureSettings("Standalone");
            if (!mac.overridden || mac.format != TextureImporterFormat.BC5 || mac.maxTextureSize != 1024)
            {
                mac.name = "Standalone";
                mac.overridden = true;
                mac.maxTextureSize = 1024;
                mac.format = TextureImporterFormat.BC5;
                mac.compressionQuality = 100;
                importer.SetPlatformTextureSettings(mac);
                dirty = true;
            }

            if (dirty)
            {
                importer.SaveAndReimport();
            }
            count++;
        }
        return count;
    }

    private static int ConfigureBoonIcons()
    {
        if (!AssetDatabase.IsValidFolder(BoonsFolder))
        {
            return 0;
        }
        string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { BoonsFolder });
        int count = 0;
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
            {
                continue;
            }
            importer.textureType = TextureImporterType.Default;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Bilinear;
            importer.sRGBTexture = true;

            TextureImporterPlatformSettings mac = importer.GetPlatformTextureSettings("Standalone");
            mac.name = "Standalone";
            mac.overridden = true;
            mac.maxTextureSize = 256;
            mac.format = TextureImporterFormat.BC7;
            mac.compressionQuality = 100;
            importer.SetPlatformTextureSettings(mac);
            importer.SaveAndReimport();
            count++;
        }
        return count;
    }

    private static void ConfigureKeyArtTextures()
    {
        ConfigureStandaloneTexture("Assets/_Project/Art/Textures/bg_intro.png", 2048, false, false, TextureImporterFormat.BC7);
        ConfigureStandaloneTexture("Assets/_Project/Art/Textures/bg_castle_inner.png", 1024, false, false, TextureImporterFormat.BC7);
        for (int b = 1; b <= 11; b++)
        {
            ConfigureStandaloneTexture($"Assets/_Project/Resources/portrait_boss{b}.png", 1024, true, false, TextureImporterFormat.BC7);
        }
        ConfigureStandaloneTexture("Assets/_Project/Resources/prt_cha.png", 256, true, false, TextureImporterFormat.BC7);
        string[] npcPortraits = new[]
        {
            "cc_cha0", "cc_cha1", "cc_cha2", "cc_cha3", "cc_cha4", "cc_cha5", "cc_cha6",
            "cc_shop", "cc_skill", "cc_pet", "cc_archive", "cc_yun0",
            "cc_bro0", "cc_bro2", "cc_bro3", "cc_dongtak", "cc_yupo", "cc_shop2"
        };
        foreach (string npc in npcPortraits)
        {
            ConfigureStandaloneTexture($"Assets/_Project/Resources/{npc}.png", 1024, true, false, TextureImporterFormat.BC7);
        }
        for (int s = 1; s <= 20; s++)
        {
            ConfigureStandaloneTexture($"Assets/_Project/Resources/sk_{s}.png", 128, false, false, TextureImporterFormat.BC7);
        }
        // Remastered high-res combat VFX & elemental flipbook textures
        ConfigureStandaloneTexture("Assets/_Project/Art/Textures/ef_swordslash.png", 512, true, false, TextureImporterFormat.BC7);
        ConfigureStandaloneTexture("Assets/_Project/Art/Textures/ef_swtrail.png", 512, true, false, TextureImporterFormat.BC7);
        ConfigureStandaloneTexture("Assets/_Project/Art/Textures/ef_swtrail2.png", 512, true, false, TextureImporterFormat.BC7);
        ConfigureStandaloneTexture("Assets/_Project/Art/Textures/weapon_trail.png", 512, true, false, TextureImporterFormat.BC7);
        ConfigureStandaloneTexture("Assets/_Project/Art/Textures/hit_c.png", 1024, true, false, TextureImporterFormat.BC7);
        ConfigureStandaloneTexture("Assets/_Project/Art/Textures/hit_f.png", 1024, true, false, TextureImporterFormat.BC7);
        ConfigureStandaloneTexture("Assets/_Project/Art/Textures/hit_t.png", 1024, true, false, TextureImporterFormat.BC7);
        ConfigureStandaloneTexture("Assets/_Project/Art/Textures/att_elec.png", 512, true, false, TextureImporterFormat.BC7);
        ConfigureStandaloneTexture("Assets/_Project/Art/Textures/ef_lightning.png", 1024, true, false, TextureImporterFormat.BC7);
        ConfigureStandaloneTexture("Assets/_Project/Art/Textures/ef_firepillar1.png", 1024, true, false, TextureImporterFormat.BC7);
        ConfigureStandaloneTexture("Assets/_Project/Art/Textures/ef_icespear.png", 512, false, true, TextureImporterFormat.BC7);
        ConfigureStandaloneTexture("Assets/_Project/Art/Textures/ef_crack.png", 512, true, false, TextureImporterFormat.BC7);
        ConfigureStandaloneTexture("Assets/_Project/Art/Textures/ef_circle1.png", 512, true, false, TextureImporterFormat.BC7);
        ConfigureStandaloneTexture("Assets/_Project/Art/Textures/blood_split.png", 512, true, false, TextureImporterFormat.BC7);
        ConfigureStandaloneTexture("Assets/_Project/Art/Textures/pt_slash.png", 256, true, false, TextureImporterFormat.BC7);
        ConfigureStandaloneTexture("Assets/_Project/Art/Textures/pt_ring.png", 256, true, false, TextureImporterFormat.BC7);

        ConfigureStandaloneTexture("Assets/_Project/Settings/Icons/app_icon_512.png", 512, true, false, TextureImporterFormat.RGBA32);
        ConfigureStandaloneTexture(WeaponAtlasTexPath, 512, false, true, TextureImporterFormat.BC7);
        ConfigureStandaloneTexture(ProgressionAtlasTexPath, 512, false, true, TextureImporterFormat.BC7);
        ConfigureStandaloneTexture(LegendaryAtlasTexPath, 512, false, true, TextureImporterFormat.BC7);
        ConfigureStandaloneTexture(GeneralAtlasTexPath, 512, false, true, TextureImporterFormat.BC7);
    }

    private static void ConfigureStandaloneTexture(string assetPath, int maxSize, bool alphaIsTrans, bool mipmaps, TextureImporterFormat fmt)
    {
        TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (importer == null)
        {
            return;
        }
        importer.textureType = TextureImporterType.Default;
        importer.alphaIsTransparency = alphaIsTrans;
        importer.mipmapEnabled = mipmaps;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.sRGBTexture = true;
        if (mipmaps)
        {
            importer.mipmapFilter = TextureImporterMipFilter.KaiserFilter;
            importer.anisoLevel = 8;
        }
        TextureImporterPlatformSettings mac = importer.GetPlatformTextureSettings("Standalone");
        mac.name = "Standalone";
        mac.overridden = true;
        mac.maxTextureSize = maxSize;
        mac.format = fmt;
        mac.compressionQuality = 100;
        importer.SetPlatformTextureSettings(mac);
        importer.SaveAndReimport();
    }

    private static int BindNormalMapsToMaterials()
    {
        string[] matGuids = AssetDatabase.FindAssets("t:Material", new[] { MaterialsFolder });
        int bound = 0;
        foreach (string guid in matGuids)
        {
            string matPath = AssetDatabase.GUIDToAssetPath(guid);
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null || mat.shader == null)
            {
                continue;
            }
            if (!mat.HasProperty("_BumpMap") || !mat.HasProperty("_MainTex"))
            {
                continue;
            }
            Texture mainTex = mat.GetTexture("_MainTex");
            if (mainTex == null)
            {
                continue;
            }
            string mainPath = AssetDatabase.GetAssetPath(mainTex);
            if (string.IsNullOrEmpty(mainPath))
            {
                continue;
            }
            string stem = Path.GetFileNameWithoutExtension(mainPath);
            string normalPath = $"{NormalMapsFolder}/{stem}_n.png";
            Texture2D normalTex = AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath);
            if (normalTex == null)
            {
                continue;
            }
            mat.SetTexture("_BumpMap", normalTex);
            if (mat.HasProperty("_BumpScale"))
            {
                float scale = stem.StartsWith("map0") ? 1.0f : 0.85f;
                mat.SetFloat("_BumpScale", scale);
            }
            EditorUtility.SetDirty(mat);
            bound++;
        }
        return bound;
    }

    private static int ConfigureAndBindBlenderWeapons()
    {
        Shader shader = Shader.Find("Mobile/Diffuse");
        if (shader == null)
        {
            Debug.LogError("[ApplyRemasterArtAssets] Could not find Mobile/Diffuse shader.");
            return 0;
        }
        Texture2D atlasAlb = AssetDatabase.LoadAssetAtPath<Texture2D>(WeaponAtlasTexPath);
        Texture2D atlasNorm = AssetDatabase.LoadAssetAtPath<Texture2D>(WeaponAtlasNormalPath);
        if (atlasAlb == null || atlasNorm == null)
        {
            Debug.LogError("[ApplyRemasterArtAssets] Missing weapon atlas textures.");
            return 0;
        }

        Material weaponMat = AssetDatabase.LoadAssetAtPath<Material>(WeaponHdMatPath);
        if (weaponMat == null)
        {
            weaponMat = new Material(shader);
            AssetDatabase.CreateAsset(weaponMat, WeaponHdMatPath);
        }
        weaponMat.shader = shader;
        weaponMat.SetTexture("_MainTex", atlasAlb);
        weaponMat.SetTexture("_BumpMap", atlasNorm);
        if (weaponMat.HasProperty("_BumpScale"))
        {
            weaponMat.SetFloat("_BumpScale", 1.0f);
        }
        EditorUtility.SetDirty(weaponMat);

        int updated = 0;
        updated += BindWeaponGroup(new[] { 0, 1, 2 }, weaponMat);

        Texture2D progAlb = AssetDatabase.LoadAssetAtPath<Texture2D>(ProgressionAtlasTexPath);
        Texture2D progNorm = AssetDatabase.LoadAssetAtPath<Texture2D>(ProgressionAtlasNormalPath);
        if (progAlb != null && progNorm != null)
        {
            Material progMat = AssetDatabase.LoadAssetAtPath<Material>(ProgressionHdMatPath);
            if (progMat == null)
            {
                progMat = new Material(shader);
                AssetDatabase.CreateAsset(progMat, ProgressionHdMatPath);
            }
            progMat.shader = shader;
            progMat.SetTexture("_MainTex", progAlb);
            progMat.SetTexture("_BumpMap", progNorm);
            if (progMat.HasProperty("_BumpScale"))
            {
                progMat.SetFloat("_BumpScale", 1.0f);
            }
            EditorUtility.SetDirty(progMat);
            updated += BindWeaponGroup(new[] { 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15 }, progMat);
        }

        Texture2D legAlb = AssetDatabase.LoadAssetAtPath<Texture2D>(LegendaryAtlasTexPath);
        Texture2D legNorm = AssetDatabase.LoadAssetAtPath<Texture2D>(LegendaryAtlasNormalPath);
        if (legAlb != null && legNorm != null)
        {
            Material legMat = AssetDatabase.LoadAssetAtPath<Material>(LegendaryHdMatPath);
            if (legMat == null)
            {
                legMat = new Material(shader);
                AssetDatabase.CreateAsset(legMat, LegendaryHdMatPath);
            }
            legMat.shader = shader;
            legMat.SetTexture("_MainTex", legAlb);
            legMat.SetTexture("_BumpMap", legNorm);
            if (legMat.HasProperty("_BumpScale"))
            {
                legMat.SetFloat("_BumpScale", 1.0f);
            }
            EditorUtility.SetDirty(legMat);
            updated += BindWeaponGroup(new[] { 16, 17, 18, 19, 20, 21, 22, 23, 24, 25 }, legMat);
        }

        Texture2D genAlb = AssetDatabase.LoadAssetAtPath<Texture2D>(GeneralAtlasTexPath);
        Texture2D genNorm = AssetDatabase.LoadAssetAtPath<Texture2D>(GeneralAtlasNormalPath);
        if (genAlb != null && genNorm != null)
        {
            Material genMat = AssetDatabase.LoadAssetAtPath<Material>(GeneralHdMatPath);
            if (genMat == null)
            {
                genMat = new Material(shader);
                AssetDatabase.CreateAsset(genMat, GeneralHdMatPath);
            }
            genMat.shader = shader;
            genMat.SetTexture("_MainTex", genAlb);
            genMat.SetTexture("_BumpMap", genNorm);
            if (genMat.HasProperty("_BumpScale"))
            {
                genMat.SetFloat("_BumpScale", 1.0f);
            }
            EditorUtility.SetDirty(genMat);
            string[] generalNames = new[]
            {
                "wp_general1", "wp_general2", "wp_general3", "wp_general4",
                "wp_general6", "wp_general7", "wp_general8", "wp_general_staff"
            };
            updated += BindNamedWeapons(generalNames, genMat);
        }
        return updated;
    }

    private static int BindWeaponGroup(int[] weaponIndices, Material targetMat)
    {
        string[] names = new string[weaponIndices.Length];
        for (int idx = 0; idx < weaponIndices.Length; idx++)
        {
            names[idx] = "wp_" + weaponIndices[idx];
        }
        return BindNamedWeapons(names, targetMat);
    }

    private static int BindNamedWeapons(string[] weaponNames, Material targetMat)
    {
        int updated = 0;
        foreach (string baseName in weaponNames)
        {
            string fbxPath = $"{WeaponModelsFolder}/{baseName}_hd.fbx";
            ModelImporter mi = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
            if (mi == null)
            {
                Debug.LogWarning($"[ApplyRemasterArtAssets] Missing FBX: {fbxPath}");
                continue;
            }
            mi.globalScale = 1f;
            mi.useFileScale = true;
            mi.importBlendShapes = false;
            mi.importCameras = false;
            mi.importLights = false;
            mi.materialImportMode = ModelImporterMaterialImportMode.None;
            mi.meshCompression = ModelImporterMeshCompression.Off;
            mi.importTangents = ModelImporterTangents.CalculateMikk;
            mi.SaveAndReimport();

            Mesh hdMesh = AssetDatabase.LoadAssetAtPath<Mesh>(fbxPath);
            if (hdMesh == null)
            {
                Object[] subAssets = AssetDatabase.LoadAllAssetsAtPath(fbxPath);
                foreach (Object obj in subAssets)
                {
                    if (obj is Mesh m)
                    {
                        hdMesh = m;
                        break;
                    }
                }
            }
            if (hdMesh == null)
            {
                Debug.LogError($"[ApplyRemasterArtAssets] No Mesh found in {fbxPath}");
                continue;
            }

            Bounds b = hdMesh.bounds;
            Debug.Log(
                $"[ApplyRemasterArtAssets] {baseName}_hd imported Mesh: verts={hdMesh.vertexCount}, tris={hdMesh.triangles.Length / 3}, " +
                $"UnityBounds X=[{b.min.x:F3},{b.max.x:F3}] Y=[{b.min.y:F3},{b.max.y:F3}] Z=[{b.min.z:F3},{b.max.z:F3}]"
            );

            string prefabPath = $"Assets/_Project/Resources/{baseName}.prefab";
            GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
            if (root != null)
            {
                MeshFilter mf = root.GetComponentInChildren<MeshFilter>();
                MeshRenderer mr = root.GetComponentInChildren<MeshRenderer>();
                if (mf != null)
                {
                    mf.sharedMesh = hdMesh;
                }
                if (mr != null)
                {
                    mr.sharedMaterial = targetMat;
                    mr.shadowCastingMode = ShadowCastingMode.On;
                }
                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                PrefabUtility.UnloadPrefabContents(root);
                updated++;
            }
        }
        return updated;
    }
}
