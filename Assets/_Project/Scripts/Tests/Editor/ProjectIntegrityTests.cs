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
            Assert.AreEqual(KeyCode.Tab, KeyBindings.Get(KeyBindings.GameAction.SwapWeapon));
            Assert.AreEqual(16, KeyBindings.ActionCount);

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

        bool origWideHud = ScreenAdapter.WidescreenHudEnabled;
        try
        {
            ScreenAdapter.WidescreenHudEnabled = true;
            Assert.IsTrue(ScreenAdapter.WidescreenHudEnabled);
            ScreenAdapter.WidescreenHudEnabled = false;
            Assert.IsFalse(ScreenAdapter.WidescreenHudEnabled);
            Assert.AreEqual(0f, ScreenAdapter.BattleHudEdgeShift, 0.0001f);
        }
        finally
        {
            ScreenAdapter.WidescreenHudEnabled = origWideHud;
        }
    }

    [Test]
    public void SinglePlayerBalance_MilestonesAndForgeSofteningWorkProperly()
    {
        bool origEnabled = SinglePlayerBalance.Enabled;
        try
        {
            SinglePlayerBalance.Enabled = true;
            int bonusJade;
            int bonusGemTier;
            int bonusGemCount;
            // 首通第 10 关 Boss 关且三星（111）：3新星(6) + 首三星(5) + 首通Boss(6) = 17 曲玉 + 1 强化石
            SinglePlayerBalance.ComputeStageClearMilestones(9, 5, 0, 111, 3, false, out bonusJade, out bonusGemTier, out bonusGemCount);
            Assert.AreEqual(17, bonusJade);
            Assert.AreEqual(0, bonusGemTier);
            Assert.AreEqual(1, bonusGemCount);
            Assert.AreEqual(1, SinglePlayerBalance.ClampForgePlusFactor(0));
            Assert.AreEqual(2, SinglePlayerBalance.GetForgeResetJadeCost(5));
            Assert.AreEqual(10000, TimeControl.SubtractDelay(1));

            // 切回原版经典数值后不额外发奖且允许 +0
            SinglePlayerBalance.Enabled = false;
            SinglePlayerBalance.ComputeStageClearMilestones(9, 5, 0, 111, 3, false, out bonusJade, out bonusGemTier, out bonusGemCount);
            Assert.AreEqual(0, bonusJade);
            Assert.AreEqual(0, bonusGemCount);
            Assert.AreEqual(0, SinglePlayerBalance.ClampForgePlusFactor(0));
            Assert.AreEqual(15, SinglePlayerBalance.GetForgeResetJadeCost(5));
        }
        finally
        {
            SinglePlayerBalance.Enabled = origEnabled;
        }
    }

    [Test]
    public void CombatEnhancements_ComboRanksBossNamesAndWeaponDecodeAreValid()
    {
        Assert.AreEqual(string.Empty, CombatEnhancements.GetComboRank(0));
        Assert.AreEqual("D", CombatEnhancements.GetComboRank(2));
        Assert.AreEqual("C", CombatEnhancements.GetComboRank(7));
        Assert.AreEqual("B", CombatEnhancements.GetComboRank(15));
        Assert.AreEqual("A", CombatEnhancements.GetComboRank(25));
        Assert.AreEqual("S", CombatEnhancements.GetComboRank(40));
        Assert.AreEqual("SS", CombatEnhancements.GetComboRank(60));
        Assert.AreEqual("SSS", CombatEnhancements.GetComboRank(90));

        for (int bossIdx = 0; bossIdx < 12; bossIdx++)
        {
            Assert.IsFalse(string.IsNullOrEmpty(CombatEnhancements.GetBossDisplayName(bossIdx, 1)));
            Assert.IsFalse(string.IsNullOrEmpty(CombatEnhancements.GetBossDisplayName(bossIdx, 0)));
        }

        // 测试武器种子解码与拥有武器循环切换
        int[] seeds = new int[16];
        int[] unlocks = new int[10];
        int[] enh = new int[16];
        seeds[0] = 10540;     // 初始长剑（槽位 0）
        seeds[2] = 2034567;   // 白牙矛（槽位 2，weaponIdx=2, kind=2）
        seeds[6] = 16040599;  // 特殊武器槽位 6（未解锁，应被跳过）
        seeds[7] = 17042599;  // 特殊武器槽位 7（已解锁，weaponIdx=17, kind=1）
        unlocks[1] = 1;
        enh[2] = 5;

        CombatEnhancements.DecodedWeapon next;
        Assert.IsTrue(CombatEnhancements.TryFindNextOwnedWeapon(0, seeds, unlocks, enh, out next));
        Assert.AreEqual(2, next.slotIndex);
        Assert.AreEqual(2, next.weaponKind);
        Assert.IsTrue(CombatEnhancements.TryFindNextOwnedWeapon(2, seeds, unlocks, enh, out next));
        Assert.AreEqual(7, next.slotIndex);
        Assert.AreEqual(1, next.weaponKind);
    }

    [Test]
    public void EndgameModes_ShuraMultipliersAndBossRushSequenceAreValid()
    {
        bool origShura = EndgameModes.ShuraEnabled;
        try
        {
            EndgameModes.ShuraEnabled = false;
            Assert.AreEqual(1f, EndgameModes.EnemyHpMultiplier, 0.0001f);
            Assert.AreEqual(1f, EndgameModes.BossHpMultiplier, 0.0001f);
            Assert.AreEqual(1f, EndgameModes.RewardCoinMultiplier, 0.0001f);

            EndgameModes.ShuraEnabled = true;
            Assert.Greater(EndgameModes.EnemyHpMultiplier, 1.4f);
            Assert.Greater(EndgameModes.BossHpMultiplier, 1.5f);
            Assert.Greater(EndgameModes.RewardCoinMultiplier, 1.4f);

            Assert.AreEqual(11, EndgameModes.BossRushTotalCount);
            Assert.AreEqual(1, EndgameModes.BossRushSequence[0]);
            Assert.AreEqual(11, EndgameModes.BossRushSequence[10]);
            Assert.AreEqual("02:05.3", EndgameModes.FormatTime(125.34f));

            short lvFirst = EndgameModes.ComputeBossRushBossLevel(0, 20, 10);
            short lvLast = EndgameModes.ComputeBossRushBossLevel(10, 20, 10);
            Assert.Greater(lvLast, lvFirst);
        }
        finally
        {
            EndgameModes.ShuraEnabled = origShura;
            EndgameModes.CancelBossRush();
        }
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
