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

    [Test]
    public void RogueliteBoons_DraftDrawsUniqueChoicesAndMultipliersScale()
    {
        bool origEnabled = RogueliteBoons.Enabled;
        try
        {
            RogueliteBoons.Enabled = true;
            RogueliteBoons.ResetRun();
            Assert.AreEqual(0, RogueliteBoons.TotalActiveStacks);

            RogueliteBoons.BoonId[] choices = new RogueliteBoons.BoonId[3];
            int count = RogueliteBoons.DrawDraftChoices(choices);
            Assert.AreEqual(3, count);
            Assert.AreNotEqual(choices[0], choices[1]);
            Assert.AreNotEqual(choices[1], choices[2]);
            Assert.AreNotEqual(choices[0], choices[2]);

            RogueliteBoons.GrantBoon(RogueliteBoons.BoonId.TitanStrength);
            RogueliteBoons.GrantBoon(RogueliteBoons.BoonId.PoiseCrusher);
            RogueliteBoons.GrantBoon(RogueliteBoons.BoonId.Executioner);
            Assert.AreEqual(3, RogueliteBoons.TotalActiveStacks);

            float normalMul = RogueliteBoons.GetOutgoingDamageMultiplier(false, false, 0, false, false);
            float burstMul = RogueliteBoons.GetOutgoingDamageMultiplier(true, true, 0, false, false);
            Assert.AreEqual(1.22f, normalMul, 0.001f);
            Assert.AreEqual(1.92f, burstMul, 0.001f);
            Assert.AreEqual(1.45f, RogueliteBoons.GetPoiseDamageMultiplier(false), 0.001f);

            RogueliteBoons.SnapshotRunForResult();
            Assert.AreEqual(3, RogueliteBoons.LastRunTotalStacks);
            Assert.IsFalse(string.IsNullOrEmpty(RogueliteBoons.GetLastRunSummary(1)));
            Assert.IsFalse(string.IsNullOrEmpty(RogueliteBoons.GetLastRunSummary(0)));
        }
        finally
        {
            RogueliteBoons.ResetRun();
            RogueliteBoons.Enabled = origEnabled;
        }
    }

    [Test]
    public void SinglePlayerBalance_ReforgeMutatesOnlyAffixAndPromotesGrade1()
    {
        // 初始 1 星长剑种子 10540：grade=1, special=0, spd=5, min=4, max=0
        int reforgedStarter = SinglePlayerBalance.ReforgeWeaponAffixSeed(10540);
        int starterGrade = (reforgedStarter / 10000) % 10;
        int starterAffix = (reforgedStarter / 1000) % 10;
        Assert.AreEqual(2, starterGrade, "1-star weapon should awaken to 2-star on reforge.");
        Assert.AreNotEqual(0, starterAffix, "Random reforge must guarantee a different affix.");
        Assert.AreEqual(540, reforgedStarter % 1000, "Attack and speed digits must remain untouched.");

        // 高阶 4 星 +3 强化武器种子 17342599：weaponIdx=17, upgrade=3, grade=4, special=2, low=599
        int reforgedHigh = SinglePlayerBalance.ReforgeWeaponAffixSeed(17342599, 5);
        Assert.AreEqual(17345599, reforgedHigh);
        Assert.Greater(SinglePlayerBalance.GetReforgeCoinCost(17), SinglePlayerBalance.GetReforgeCoinCost(0));
    }

    [Test]
    public void VirtualGamepad_InputBufferWindowWorksCleanly()
    {
        VirtualGamepad.ResetInputs();
        VirtualGamepad.BufferDodge(10.00f);
        Assert.IsTrue(VirtualGamepad.ConsumeDodge(10.12f), "Should consume within 160ms buffer window.");
        Assert.IsFalse(VirtualGamepad.ConsumeDodge(10.13f), "Consumed buffer must not fire twice.");

        VirtualGamepad.BufferDodge(20.00f);
        Assert.IsFalse(VirtualGamepad.ConsumeDodge(20.25f), "Expired buffer beyond 160ms must not consume.");
        VirtualGamepad.ResetInputs();
    }

    [Test]
    public void CombatEnhancements_RadarTogglePersists()
    {
        bool origRadar = CombatEnhancements.ShowRadar;
        try
        {
            CombatEnhancements.ShowRadar = false;
            Assert.IsFalse(CombatEnhancements.ShowRadar);
            CombatEnhancements.ToggleRadar();
            Assert.IsTrue(CombatEnhancements.ShowRadar);
        }
        finally
        {
            CombatEnhancements.ShowRadar = origRadar;
        }
    }

    [Test]
    public void RemasterArt_BoonIconsNormalMapsAndBlenderWeaponsAreValid()
    {
        for (int i = 0; i < RogueliteBoons.BoonCount; i++)
        {
            Texture2D icon = Resources.Load<Texture2D>("Boons/boon_" + i);
            Assert.IsNotNull(icon, "Missing Soul Boon emblem Resources/Boons/boon_" + i);
            Assert.AreEqual(256, icon.width);
            Assert.AreEqual(256, icon.height);
        }

        // Verify all 20 remastered active skill icons & all 11 Boss portraits load cleanly
        for (int s = 1; s <= 20; s++)
        {
            Texture2D sk = Resources.Load<Texture2D>("sk_" + s);
            Assert.IsNotNull(sk, "Missing skill icon Resources/sk_" + s);
            Assert.AreEqual(128, sk.width);
            Assert.AreEqual(128, sk.height);
        }
        for (int b = 1; b <= 11; b++)
        {
            Texture2D bp = Resources.Load<Texture2D>("portrait_boss" + b);
            Assert.IsNotNull(bp, "Missing Boss portrait Resources/portrait_boss" + b);
            Assert.AreEqual(1024, bp.width);
            Assert.AreEqual(1024, bp.height);
        }

        // Verify all 6 remastered core NPC & Hero story portraits load cleanly
        string[] npcPortraits = new[] { "cc_cha0", "cc_shop", "cc_skill", "cc_pet", "cc_archive", "cc_yun0" };
        foreach (string npc in npcPortraits)
        {
            Texture2D tex = Resources.Load<Texture2D>(npc);
            Assert.IsNotNull(tex, "Missing remastered NPC portrait Resources/" + npc);
            Assert.AreEqual(1024, tex.width);
            Assert.AreEqual(1024, tex.height);
        }

        // Verify all 13 Blender HD weapons (Starter Sword/Dual/Spear + all 10 Legendary Shop weapons) fit exact Unity local grip pivot & axes
        int[] hdWeapons = new[] { 0, 1, 2, 16, 17, 18, 19, 20, 21, 22, 23, 24, 25 };
        foreach (int w in hdWeapons)
        {
            GameObject wp = Resources.Load<GameObject>("wp_" + w);
            Assert.IsNotNull(wp, "Missing weapon prefab wp_" + w);
            MeshFilter mf = wp.GetComponentInChildren<MeshFilter>();
            MeshRenderer mr = wp.GetComponentInChildren<MeshRenderer>();
            Assert.IsNotNull(mf);
            Assert.IsNotNull(mf.sharedMesh);
            Assert.Greater(mf.sharedMesh.vertexCount, 200, "Expected HD Blender mesh on wp_" + w);
            Bounds b = mf.sharedMesh.bounds;
            Assert.Greater(b.max.z, 0.07f, "Blade tip should extend along +Z on wp_" + w);
            Assert.Less(b.min.z, -0.02f, "Pommel/rear blade should extend along -Z behind hand grip on wp_" + w);
            Assert.IsNotNull(mr.sharedMaterial);
            Assert.IsNotNull(mr.sharedMaterial.GetTexture("_BumpMap"), "HD weapon material must bind _BumpMap");
        }

        // Verify 3D arena & boss materials have tangent-space normal maps bound
        Material map01Mat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Materials/map01.mat");
        Assert.IsNotNull(map01Mat);
        Assert.IsNotNull(map01Mat.GetTexture("_BumpMap"), "map01.mat should have map01_n bound to _BumpMap");
        Material boss10Mat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Materials/boss10.mat");
        Assert.IsNotNull(boss10Mat);
        Assert.IsNotNull(boss10Mat.GetTexture("_BumpMap"), "boss10.mat should have boss10_n bound to _BumpMap");
    }

    [Test]
    public void RogueliteBoons_DuoSynergiesUnlockAndScaleCleanly()
    {
        bool origEnabled = RogueliteBoons.Enabled;
        try
        {
            RogueliteBoons.Enabled = true;
            RogueliteBoons.ResetRun();
            Assert.AreEqual(0, RogueliteBoons.ActiveDuoCount);

            // Unlock StormArsenal (ThunderCrit + SwiftBlade)
            RogueliteBoons.GrantBoon(RogueliteBoons.BoonId.ThunderCrit);
            Assert.IsFalse(RogueliteBoons.HasDuo(RogueliteBoons.DuoId.StormArsenal));
            RogueliteBoons.GrantBoon(RogueliteBoons.BoonId.SwiftBlade);
            Assert.IsTrue(RogueliteBoons.HasDuo(RogueliteBoons.DuoId.StormArsenal));
            Assert.AreEqual(1, RogueliteBoons.ActiveDuoCount);

            // Unlock CrimsonRampage (Bloodlust + ComboFury) and verify +20% bonus dmg at 25+ Combo
            RogueliteBoons.GrantBoon(RogueliteBoons.BoonId.Bloodlust);
            RogueliteBoons.GrantBoon(RogueliteBoons.BoonId.ComboFury);
            Assert.IsTrue(RogueliteBoons.HasDuo(RogueliteBoons.DuoId.CrimsonRampage));
            float below25 = RogueliteBoons.GetOutgoingDamageMultiplier(false, false, 20, false, false);
            float at25 = RogueliteBoons.GetOutgoingDamageMultiplier(false, false, 25, false, false);
            Assert.AreEqual(1.28f, below25, 0.001f);
            Assert.AreEqual(1.48f, at25, 0.001f);

            RogueliteBoons.SnapshotRunForResult();
            Assert.IsTrue(RogueliteBoons.GetLastRunSummary(1).Contains("天雷切刃"));
            Assert.IsTrue(RogueliteBoons.GetLastRunSummary(0).Contains("Storm Arsenal"));
        }
        finally
        {
            RogueliteBoons.ResetRun();
            RogueliteBoons.Enabled = origEnabled;
        }
    }
}
