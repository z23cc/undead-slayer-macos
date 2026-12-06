using System.IO;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Unity 6 EditMode 工程完整性与核心系统回归测试套件：
/// 覆盖构建场景、关键 Resources 动态加载、应用图标、加密存档、自定义键位、屏幕适配与离线计费桩。
/// </summary>
public class ProjectIntegrityTests
{
    [Test]
    public void BuildSettings_ContainsAll20EnabledScenesAndFilesExist()
    {
        EditorBuildSettingsScene[] scenes = EditorBuildSettings.scenes;
        Assert.AreEqual(20, scenes.Length, "Expected exactly 20 scenes in EditorBuildSettings.");
        string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
        for (int i = 0; i < scenes.Length; i++)
        {
            Assert.IsTrue(scenes[i].enabled, "Scene disabled at index " + i + ": " + scenes[i].path);
            Assert.IsTrue(
                scenes[i].path.StartsWith("Assets/_Project/Scenes/"),
                "Scene not under standard Assets/_Project/Scenes/: " + scenes[i].path
            );
            string fullPath = Path.Combine(projectRoot, scenes[i].path);
            Assert.IsTrue(File.Exists(fullPath), "Missing scene file: " + scenes[i].path);
        }
        Assert.IsTrue(scenes[0].path.EndsWith("/Ready.unity"), "Scene index 0 must remain Ready.unity.");
    }

    [Test]
    public void Resources_CriticalRuntimeAssetsLoadSuccessfully()
    {
        Assert.IsNotNull(Resources.Load<GameObject>("CashShop"), "Missing Resources/CashShop.prefab");
        Assert.IsNotNull(Resources.Load<GameObject>("Quit"), "Missing Resources/Quit.prefab");
        Assert.IsNotNull(Resources.Load<GameObject>("Ranking"), "Missing Resources/Ranking.prefab");
        Assert.IsNotNull(Resources.Load<GameObject>("wp_0"), "Missing Resources/wp_0.prefab");
        Assert.IsNotNull(Resources.Load<GameObject>("stagenum_cave"), "Missing Resources/stagenum_cave.prefab");
        Assert.IsNotNull(Resources.Load<GameObject>("getcoin_num"), "Missing Resources/getcoin_num.prefab");
        Assert.IsNotNull(Resources.Load<GameObject>("ingame_txt"), "Missing Resources/ingame_txt.prefab");
        Assert.IsNotNull(Resources.Load<Shader>("Shaders/RemasterPostFX"), "Missing Resources/Shaders/RemasterPostFX.shader");
        Assert.IsNotNull(Resources.Load<AudioClip>("bgm_boss"), "Missing Resources/bgm_boss.mp3");
        Assert.IsNotNull(Resources.Load<Texture2D>("prt_cha"), "Missing Resources/prt_cha.png");
        Assert.IsNotNull(Resources.Load<TextAsset>("hsp_version"), "Missing Resources/hsp_version.txt");
    }

    [Test]
    public void AppIcon_ExistsAtStandardSettingsPathWith512Resolution()
    {
        Texture2D icon = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Settings/Icons/app_icon_512.png");
        Assert.IsNotNull(icon, "Missing standard app icon at Assets/_Project/Settings/Icons/app_icon_512.png");
        Assert.AreEqual(512, icon.width);
        Assert.AreEqual(512, icon.height);
    }

    [Test]
    public void Crypto_EncryptDecryptRoundTripPreservesPlaintext()
    {
        const string testKey = "__unit_test_crypto_roundtrip";
        const string sample = "undead_slayer_64bit_test_12345";
        try
        {
            Crypto.Init();
            Crypto.Save_string_key(testKey, sample);
            string rawStored = PlayerPrefs.GetString(testKey);
            Assert.IsFalse(string.IsNullOrEmpty(rawStored));
            Assert.AreNotEqual(sample, rawStored);
            Assert.AreEqual(sample, Crypto.Load_string_key(testKey));

            Crypto.Save_int_key(testKey, 987654);
            Assert.AreEqual(987654, Crypto.Load_int_key(testKey));
        }
        finally
        {
            PlayerPrefs.DeleteKey(testKey);
        }
    }

    [Test]
    public void KeyBindings_ConflictSwapAndResetWorkCleanly()
    {
        KeyCode origCharge = KeyBindings.Get(KeyBindings.GameAction.Charge);
        KeyCode origGrab = KeyBindings.Get(KeyBindings.GameAction.Grab);
        try
        {
            KeyBindings.ResetDefaults();
            Assert.AreEqual(KeyCode.J, KeyBindings.Get(KeyBindings.GameAction.Charge));
            Assert.AreEqual(KeyCode.K, KeyBindings.Get(KeyBindings.GameAction.Grab));

            // 绑定已占用按键应自动互换而非产生重复键位
            KeyBindings.Set(KeyBindings.GameAction.Charge, KeyCode.K);
            Assert.AreEqual(KeyCode.K, KeyBindings.Get(KeyBindings.GameAction.Charge));
            Assert.AreEqual(KeyCode.J, KeyBindings.Get(KeyBindings.GameAction.Grab));

            KeyBindings.ResetDefaults();
            Assert.AreEqual(KeyCode.J, KeyBindings.Get(KeyBindings.GameAction.Charge));
            Assert.AreEqual(KeyCode.K, KeyBindings.Get(KeyBindings.GameAction.Grab));
        }
        finally
        {
            KeyBindings.Set(KeyBindings.GameAction.Charge, origCharge);
            KeyBindings.Set(KeyBindings.GameAction.Grab, origGrab);
        }
    }

    [Test]
    public void ScreenAdapter_SceneClassificationAndAspectLimitsAreValid()
    {
        Assert.IsTrue(ScreenAdapter.IsFullscreen3DSceneName("Stage"));
        Assert.IsTrue(ScreenAdapter.IsFullscreen3DSceneName("Stage_ride"));
        Assert.IsTrue(ScreenAdapter.IsFullscreen3DSceneName("Story"));
        Assert.IsTrue(ScreenAdapter.IsFullscreen3DSceneName("Map"));
        Assert.IsFalse(ScreenAdapter.IsFullscreen3DSceneName("Intro"));
        Assert.IsFalse(ScreenAdapter.IsFullscreen3DSceneName("Forge"));
        Assert.AreEqual(1.5f, ScreenAdapter.ReferenceAspect, 0.0001f);
        Assert.GreaterOrEqual(ScreenAdapter.Max3DAspect, 2.35f);
    }

    [Test]
    public void SaveBackup_ThreeDistinctSlotPathsExist()
    {
        string s0 = SaveBackup.GetSlotFilePath(0);
        string s1 = SaveBackup.GetSlotFilePath(1);
        string s2 = SaveBackup.GetSlotFilePath(2);
        Assert.AreNotEqual(s0, s1);
        Assert.AreNotEqual(s1, s2);
        Assert.IsTrue(s0.EndsWith("slot_1.json"));
        Assert.IsTrue(s2.EndsWith("slot_3.json"));
    }

    [Test]
    public void OfflineBilling_StubProvidesSafeOfflineDefaults()
    {
        Assert.IsNotNull(CmBillingAndroid.Instance);
        Assert.IsTrue(CmBillingAndroid.Instance.IsMusicEnabled());
        Assert.IsFalse(CmBillingAndroid.Instance.GetActivateFlag("000"));
    }
}
