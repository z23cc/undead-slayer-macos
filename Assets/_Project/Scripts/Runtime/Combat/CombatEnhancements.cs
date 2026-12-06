using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 动作重制战斗增强总控（跨场景常驻运行器）：
/// 1. 极限闪避（Perfect Dodge）子弹时间：敌方攻击命中翻滚无敌帧触发 0.46s 慢动作 + 金光反馈 + SP/魂石回复；
/// 2. 打击顿帧（Hitstop）：重击/EX/处决/Boss 破防与斩杀触发 32~48ms 微顿帧（严格防暂停冲突）；
/// 3. 实时连击计数与动作评级（D / C / B / A / S / SS / SSS）浮层；
/// 4. 屏幕顶部 Boss 专属横幅血条（12 名主线名将本地化名称、平滑拖尾扣血条、二阶段觉醒与修罗标识）；
/// 5. 战中双武器快速切换解码器与战斗提示横幅（Toast）+ 名将连战/修罗状态条。
/// </summary>
public static class CombatEnhancements
{
	public struct WeaponBaseTemplate
	{
		public int power;
		public float speed;
		public int mesh;
		public int kind;
		public string nameZh;
		public string nameEn;

		public WeaponBaseTemplate(int p, float s, int m, int k, string zh, string en)
		{
			power = p;
			speed = s;
			mesh = m;
			kind = k;
			nameZh = zh;
			nameEn = en;
		}
	}

	public struct DecodedWeapon
	{
		public int slotIndex;
		public int weaponIndex;
		public int meshKind;
		public int weaponKind;
		public int grade;
		public int upgradeCount;
		public int enhanceBonus;
		public int minAtk;
		public int maxAtk;
		public float atkSpd;
		public int specialKind;
		public string nameZh;
		public string nameEn;
	}

	private static readonly WeaponBaseTemplate[] WeaponCatalog = new WeaponBaseTemplate[26]
	{
		new WeaponBaseTemplate(8, 1.0f, 0, 0, "长剑", "Long Sword"),
		new WeaponBaseTemplate(15, 1.5f, 1, 1, "二狼刀", "Swordstaff"),
		new WeaponBaseTemplate(25, 2.0f, 2, 2, "白牙矛", "Whiteteeth Spear"),
		new WeaponBaseTemplate(35, 2.5f, 3, 0, "锐刀", "Slashing Sword"),
		new WeaponBaseTemplate(45, 3.0f, 4, 1, "柳叶刀", "Falchion"),
		new WeaponBaseTemplate(55, 3.5f, 5, 2, "十字阴矛", "Long Silver Spear"),
		new WeaponBaseTemplate(65, 4.0f, 6, 0, "破天剑", "Royal Blade"),
		new WeaponBaseTemplate(75, 4.5f, 7, 1, "洪儒烨刀", "Gongfu Blade"),
		new WeaponBaseTemplate(85, 5.0f, 8, 2, "蛇矛", "Fedora"),
		new WeaponBaseTemplate(95, 5.5f, 9, 0, "斩马刀", "Naginata"),
		new WeaponBaseTemplate(105, 6.0f, 10, 1, "铁戟", "Iron Halberd"),
		new WeaponBaseTemplate(115, 6.5f, 11, 2, "偃月刀", "Scimitar"),
		new WeaponBaseTemplate(125, 7.0f, 12, 0, "蕨手刀", "Gladius"),
		new WeaponBaseTemplate(135, 7.5f, 13, 1, "半月刀", "Crescent Blade"),
		new WeaponBaseTemplate(145, 8.0f, 14, 2, "画戟", "Halberd"),
		new WeaponBaseTemplate(155, 8.5f, 15, 0, "气天剑", "Gichun Sword"),
		new WeaponBaseTemplate(55, 6.5f, 16, 0, "魔神对剑", "Devilish"),
		new WeaponBaseTemplate(55, 6.5f, 17, 1, "琵琶龙珍剑", "Dragon"),
		new WeaponBaseTemplate(55, 6.5f, 18, 2, "黑作大刀", "Catapult"),
		new WeaponBaseTemplate(135, 7.5f, 19, 0, "七之刀", "Barbs"),
		new WeaponBaseTemplate(135, 7.5f, 20, 1, "极云剑", "Destiny"),
		new WeaponBaseTemplate(135, 7.5f, 21, 2, "越王九天剑", "Runed Sword"),
		new WeaponBaseTemplate(220, 8.5f, 22, 0, "死印剑", "Deliverer"),
		new WeaponBaseTemplate(220, 8.5f, 23, 1, "太祖天剑", "Royal Sword"),
		new WeaponBaseTemplate(220, 8.5f, 24, 2, "前轮魔刀", "Rune Sword"),
		new WeaponBaseTemplate(280, 9.5f, 25, 0, "明王剑", "Guardian Sword")
	};

	private static readonly string[] BossNamesZh = new string[12]
	{
		"魔化刘备 · 觉醒",
		"魏延 · 文长",
		"黄忠 · 汉升",
		"马超 · 孟起",
		"庞统 · 士元",
		"赵云 · 子龙",
		"张飞 · 翼德",
		"关羽 · 云长",
		"诸葛亮 · 孔明",
		"刘备 · 玄德",
		"吕布 · 奉先",
		"董卓 · 仲颖"
	};

	private static readonly string[] BossNamesEn = new string[12]
	{
		"Liu Bei (Awakened)",
		"Wei Yan",
		"Huang Zhong",
		"Ma Chao",
		"Pang Tong",
		"Zhao Yun",
		"Zhang Fei",
		"Guan Yu",
		"Zhuge Liang",
		"Liu Bei",
		"Lu Bu",
		"Dong Zhuo"
	};

	public struct RunStats
	{
		public int maxCombo;
		public int perfectDodges;
		public int bossBreaks;
		public int weaponSwaps;
		public int assistCounters;
		public int totalDamage;
		public int enemiesDefeated;
		public int boonStacks;
		public string boonSummaryZh;
		public string boonSummaryEn;
		public bool hasData;
	}

	private const string RadarPrefKey = "desktop_tactical_radar";

	private const float BulletTimeBlendSec = 0.16f;

	private const float ComboTimeoutSec = 4.2f;

	private static float PerfectDodgeWindowSec { get { return RemasterGameConfig.Current.perfectDodgeWindowSec; } }

	private static float PerfectDodgeCooldownSec { get { return RemasterGameConfig.Current.perfectDodgeCooldownSec; } }

	private static float PerfectDodgeBuffSec { get { return RemasterGameConfig.Current.perfectDodgeBuffSec; } }

	private static float AssistCounterWindowSec { get { return RemasterGameConfig.Current.assistCounterWindowSec; } }

	private static float SwiftSwapBuffSec { get { return RemasterGameConfig.Current.swiftSwapBuffSec; } }

	private static float BulletTimeDurationSec { get { return RemasterGameConfig.Current.bulletTimeDurationSec; } }

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void ResetStaticState()
	{
		runner = null;
		radarInitialized = false;
		showRadar = true;
		managingTimeScale = false;
		hitstopRemaining = 0f;
		lastHitstopAt = -10f;
		bulletTimeRemaining = 0f;
		bulletTimeBlendRemaining = 0f;
		dodgeWindowExpiresAt = -10f;
		perfectDodgeCooldownUntil = -10f;
		perfectDodgeBuffUntil = -10f;
		assistCounterUntil = -10f;
		swiftSwapBuffUntil = -10f;
		perfectDodgeFlashAlpha = 0f;
		comboCount = 0;
		maxCombo = 0;
		comboTimer = 0f;
		comboPopScale = 1f;
		runPerfectDodges = 0;
		runBossBreaks = 0;
		runGoldenCounters = 0;
		runWeaponSwaps = 0;
		runAssistCounters = 0;
		runTotalDamage = 0;
		runEnemiesDefeated = 0;
		activeBoss = null;
		trackedHero = null;
		trackedEnemies.Clear();
		enemyAoEScratch.Clear();
		bossTrailRatio = 1f;
		bossBannerAlpha = 0f;
		toastText = string.Empty;
		toastRemaining = 0f;
		isBattleScene = false;
		lastRunStats = default(RunStats);
	}

	private static CombatEnhancementsRunner runner;

	private static bool radarInitialized;

	private static bool showRadar = true;

	private static bool managingTimeScale;

	private static float hitstopRemaining;

	private static float lastHitstopAt = -10f;

	private static float bulletTimeRemaining;

	private static float bulletTimeBlendRemaining;

	private static float dodgeWindowExpiresAt = -10f;

	private static float perfectDodgeCooldownUntil = -10f;

	private static float perfectDodgeBuffUntil = -10f;

	private static float assistCounterUntil = -10f;

	private static float swiftSwapBuffUntil = -10f;

	private static float perfectDodgeFlashAlpha;

	private static int comboCount;

	private static int maxCombo;

	private static float comboTimer;

	private static float comboPopScale = 1f;

	private static int runPerfectDodges;

	private static int runBossBreaks;

	private static int runGoldenCounters;

	private static int runWeaponSwaps;

	private static int runAssistCounters;

	private static int runTotalDamage;

	private static int runEnemiesDefeated;

	private static RunStats lastRunStats;

	private static AI_Boss01 activeBoss;

	private static readonly HashSet<AI_Enemy01> trackedEnemies = new HashSet<AI_Enemy01>();

	private static readonly List<AI_Enemy01> enemyAoEScratch = new List<AI_Enemy01>(32);

	private static Cha_Control trackedHero;

	private static float bossTrailRatio = 1f;

	private static float bossBannerAlpha;

	private static string toastText = string.Empty;

	private static Color toastColor = new Color(1f, 0.9f, 0.45f, 1f);

	private static float toastRemaining;

	private static float toastDuration = 1.6f;

	private static bool isBattleScene;

	public static int ComboCount
	{
		get { return comboCount; }
	}

	public static int MaxCombo
	{
		get { return maxCombo; }
	}

	public static bool HasActiveBoss
	{
		get { return activeBoss != null && activeBoss.IsAlive; }
	}

	public static bool IsPerfectDodgeBuffActive
	{
		get { return Time.unscaledTime <= perfectDodgeBuffUntil; }
	}

	public static bool IsSwiftSwapBuffActive
	{
		get { return Time.unscaledTime <= swiftSwapBuffUntil; }
	}

	public static bool IsInAssistCounterWindow
	{
		get { return Time.unscaledTime <= assistCounterUntil; }
	}

	public static RunStats LastRunStats
	{
		get { return lastRunStats; }
	}

	public static bool ShowRadar
	{
		get
		{
			if (!radarInitialized)
			{
				radarInitialized = true;
				showRadar = PlayerPrefs.GetInt(RadarPrefKey, 1) != 0;
			}
			return showRadar;
		}
		set
		{
			radarInitialized = true;
			if (showRadar == value)
			{
				return;
			}
			showRadar = value;
			PlayerPrefs.SetInt(RadarPrefKey, showRadar ? 1 : 0);
			PlayerPrefs.Save();
		}
	}

	public static void ToggleRadar()
	{
		ShowRadar = !ShowRadar;
	}

	public static void RegisterHero(Cha_Control hero)
	{
		trackedHero = hero;
	}

	public static void UnregisterHero(Cha_Control hero)
	{
		if (trackedHero == hero)
		{
			trackedHero = null;
		}
	}

	public static void RegisterEnemy(AI_Enemy01 enemy)
	{
		if (enemy != null)
		{
			trackedEnemies.Add(enemy);
		}
	}

	public static void UnregisterEnemy(AI_Enemy01 enemy)
	{
		if (enemy != null)
		{
			trackedEnemies.Remove(enemy);
		}
	}

	public static void NotifyWeaponSwapped()
	{
		swiftSwapBuffUntil = Time.unscaledTime + SwiftSwapBuffSec;
		runWeaponSwaps++;
		CombatEvents.RaiseWeaponSwapped();
	}

	public static void NotifyAssistCounterTriggered()
	{
		assistCounterUntil = -10f;
		runAssistCounters++;
		CombatEvents.RaiseAssistCounter();
		if (activeBoss != null && activeBoss.IsAlive)
		{
			activeBoss.ApplyPoiseDamage(28f * RogueliteBoons.GetPoiseDamageMultiplier(IsSwiftSwapBuffActive));
		}
		TriggerHitstop(0.044f);
		int lang = PlayerPrefs.GetInt("language", 1);
		ShowToast(
			(lang == 1) ? "极限援护 · 破阵切将!" : "ASSIST COUNTER!",
			new Color(0.95f, 0.72f, 1.0f, 1f),
			1.5f
		);
	}

	public static void NotifyBossBroken()
	{
		runBossBreaks++;
		CombatEvents.RaiseBossBroken();
		TriggerHitstop(0.055f);
		int lang = PlayerPrefs.GetInt("language", 1);
		ShowToast(
			(lang == 1) ? "破防! BREAK · 5 秒 1.5x 易伤爆发" : "STAGGER BREAK! 1.5x DAMAGE (5s)",
			new Color(1.0f, 0.80f, 0.22f, 1f),
			2.0f
		);
	}

	public static void SnapshotRunStatsForResult()
	{
		RogueliteBoons.SnapshotRunForResult();
		lastRunStats = new RunStats
		{
			maxCombo = maxCombo,
			perfectDodges = runPerfectDodges,
			bossBreaks = runBossBreaks,
			weaponSwaps = runWeaponSwaps,
			assistCounters = runAssistCounters,
			totalDamage = runTotalDamage,
			enemiesDefeated = runEnemiesDefeated,
			boonStacks = RogueliteBoons.LastRunTotalStacks,
			boonSummaryZh = RogueliteBoons.GetLastRunSummary(1),
			boonSummaryEn = RogueliteBoons.GetLastRunSummary(0),
			hasData = (maxCombo > 0 || runTotalDamage > 0 || runPerfectDodges > 0 || runBossBreaks > 0 || runEnemiesDefeated > 0)
		};
	}

	public static void ClearLastRunStats()
	{
		lastRunStats = default(RunStats);
	}

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
	private static void AutoInitialize()
	{
		EnsureRunner();
	}

	private static void EnsureRunner()
	{
		if (runner != null)
		{
			return;
		}
		GameObject go = new GameObject("__CombatEnhancements");
		UnityEngine.Object.DontDestroyOnLoad(go);
		runner = go.AddComponent<CombatEnhancementsRunner>();
	}

	public static void ResetBattleState()
	{
		if (managingTimeScale && Time.timeScale > 0.001f)
		{
			Time.timeScale = 1f;
		}
		managingTimeScale = false;
		hitstopRemaining = 0f;
		bulletTimeRemaining = 0f;
		bulletTimeBlendRemaining = 0f;
		dodgeWindowExpiresAt = -10f;
		perfectDodgeCooldownUntil = -10f;
		perfectDodgeBuffUntil = -10f;
		assistCounterUntil = -10f;
		swiftSwapBuffUntil = -10f;
		perfectDodgeFlashAlpha = 0f;
		comboCount = 0;
		maxCombo = 0;
		comboTimer = 0f;
		comboPopScale = 1f;
		runPerfectDodges = 0;
		runBossBreaks = 0;
		runGoldenCounters = 0;
		runWeaponSwaps = 0;
		runAssistCounters = 0;
		runTotalDamage = 0;
		runEnemiesDefeated = 0;
		activeBoss = null;
		trackedEnemies.Clear();
		bossTrailRatio = 1f;
		bossBannerAlpha = 0f;
		toastText = string.Empty;
		toastRemaining = 0f;
	}

	public static string GetBossDisplayName(int enemyKind, int language)
	{
		int idx = Mathf.Clamp(enemyKind, 0, BossNamesZh.Length - 1);
		return (language == 1) ? BossNamesZh[idx] : BossNamesEn[idx];
	}

	public static string GetWeaponKindLabel(int weaponKind, int language)
	{
		if (language == 1)
		{
			switch (weaponKind)
			{
				case 0: return "刀剑";
				case 1: return "双刀";
				case 2: return "长枪";
				case 3: return "弓箭";
				case 4: return "棍拳";
				case 5: return "法杖";
				default: return "兵器";
			}
		}
		switch (weaponKind)
		{
			case 0: return "Sword";
			case 1: return "Dual";
			case 2: return "Spear";
			case 3: return "Bow";
			case 4: return "Staff";
			case 5: return "Magic";
			default: return "Weapon";
		}
	}

	public static string GetComboRank(int combo)
	{
		if (combo >= 80) return "SSS";
		if (combo >= 55) return "SS";
		if (combo >= 35) return "S";
		if (combo >= 20) return "A";
		if (combo >= 10) return "B";
		if (combo >= 5) return "C";
		if (combo >= 1) return "D";
		return string.Empty;
	}

	public static Color GetComboRankColor(string rank)
	{
		switch (rank)
		{
			case "SSS": return new Color(1.00f, 0.34f, 0.24f, 1f);
			case "SS":  return new Color(1.00f, 0.58f, 0.18f, 1f);
			case "S":   return new Color(1.00f, 0.84f, 0.24f, 1f);
			case "A":   return new Color(0.76f, 0.56f, 1.00f, 1f);
			case "B":   return new Color(0.36f, 0.86f, 1.00f, 1f);
			case "C":   return new Color(0.54f, 0.94f, 0.56f, 1f);
			default:    return new Color(0.92f, 0.92f, 0.94f, 1f);
		}
	}

	/// <summary>
	/// 与 WeaponStat.SetStat 完全一致的纯函数武器种子解码器（供战斗中切换武器与单元测试复用）。
	/// </summary>
	public static bool TryDecodeWeaponSeed(int slotIndex, int seed, int enhanceBonus, out DecodedWeapon decoded)
	{
		decoded = default(DecodedWeapon);
		if (seed <= 0)
		{
			return false;
		}
		int[] digits = new int[6];
		int temp = seed;
		for (int i = 0; i < 6; i++)
		{
			digits[i] = temp % 10;
			temp /= 10;
		}
		int weaponIdx = temp;
		if (weaponIdx < 0 || weaponIdx >= WeaponCatalog.Length)
		{
			return false;
		}
		WeaponBaseTemplate tpl = WeaponCatalog[weaponIdx];
		int grade = digits[4];
		int upgradeCount = digits[5];
		int baseMaxAtk;
		if (grade != 4)
		{
			baseMaxAtk = (int)((float)(digits[0] * weaponIdx) * 0.05f + (float)grade * (2f + (float)weaponIdx * 0.05f) + (float)tpl.power);
		}
		else
		{
			baseMaxAtk = digits[0] + grade * 3 + tpl.power;
		}
		int baseMinAtk = (int)((0.7f + (float)digits[1] * 0.03f) * (float)baseMaxAtk);
		float spd = (float)digits[2] * 0.002f + tpl.speed * 0.01f;
		int special = (grade > 1) ? (digits[3] % 7) : 0;

		decoded.slotIndex = slotIndex;
		decoded.weaponIndex = weaponIdx;
		decoded.meshKind = tpl.mesh;
		decoded.weaponKind = tpl.kind;
		decoded.grade = grade;
		decoded.upgradeCount = upgradeCount;
		decoded.enhanceBonus = Mathf.Max(0, enhanceBonus);
		decoded.maxAtk = baseMaxAtk + decoded.enhanceBonus;
		decoded.minAtk = baseMinAtk + decoded.enhanceBonus;
		decoded.atkSpd = spd;
		decoded.specialKind = special;
		decoded.nameZh = tpl.nameZh;
		decoded.nameEn = tpl.nameEn;
		return true;
	}

	/// <summary>
	/// 在玩家已拥有的普通槽位（0~5）与已解锁特殊武器槽位（6~15）中循环查找下一把可切换的武器。
	/// </summary>
	public static bool TryFindNextOwnedWeapon(
		int currentSlot,
		int[] weaponSeeds,
		int[] unlockedSpecials,
		int[] enhanceLevels,
		out DecodedWeapon nextWeapon)
	{
		nextWeapon = default(DecodedWeapon);
		if (weaponSeeds == null || weaponSeeds.Length == 0)
		{
			return false;
		}
		int maxScan = Mathf.Min(16, weaponSeeds.Length);
		int start = (currentSlot >= 0 && currentSlot < maxScan) ? currentSlot : 0;
		for (int offset = 1; offset < maxScan; offset++)
		{
			int candidate = (start + offset) % maxScan;
			if (weaponSeeds[candidate] <= 0)
			{
				continue;
			}
			if (candidate >= 6)
			{
				int specialIdx = candidate - 6;
				if (unlockedSpecials == null || specialIdx >= unlockedSpecials.Length || unlockedSpecials[specialIdx] <= 0)
				{
					continue;
				}
			}
			int bonus = (enhanceLevels != null && candidate < enhanceLevels.Length) ? enhanceLevels[candidate] : 0;
			if (TryDecodeWeaponSeed(candidate, weaponSeeds[candidate], bonus, out nextWeapon))
			{
				return true;
			}
		}
		return false;
	}

	public static void NotifyDodgeStarted()
	{
		EnsureRunner();
		dodgeWindowExpiresAt = Time.unscaledTime + PerfectDodgeWindowSec;
	}

	/// <summary>
	/// 敌方攻击命中正处于翻滚无敌帧内的主角时判定极限闪避：触发子弹时间、金光反馈并回复 SP 与魂石。
	/// </summary>
	public static bool TryTriggerPerfectDodge(Cha_Control hero, UI_Ingame ui)
	{
		EnsureRunner();
		float now = Time.unscaledTime;
		if (now > dodgeWindowExpiresAt || now < perfectDodgeCooldownUntil || Time.timeScale <= 0.01f)
		{
			return false;
		}
		dodgeWindowExpiresAt = -10f;
		perfectDodgeCooldownUntil = now + PerfectDodgeCooldownSec * RogueliteBoons.GetPerfectDodgeCooldownMultiplier();
		perfectDodgeBuffUntil = now + PerfectDodgeBuffSec;
		assistCounterUntil = now + AssistCounterWindowSec;
		runPerfectDodges++;
		bulletTimeRemaining = BulletTimeDurationSec;
		bulletTimeBlendRemaining = BulletTimeBlendSec;
		managingTimeScale = true;
		Time.timeScale = 0.28f;
		perfectDodgeFlashAlpha = 1f;

		if (hero != null)
		{
			hero.Spcharge(18f);
			hero.Invincibility(0.55f);
		}
		if (ui != null)
		{
			ui.GainSoul(0.5f + RogueliteBoons.GetPerfectDodgeBonusSoul());
		}

		comboCount += 2;
		if (comboCount > maxCombo)
		{
			maxCombo = comboCount;
		}
		comboTimer = ComboTimeoutSec;
		comboPopScale = 1.45f;

		int lang = PlayerPrefs.GetInt("language", 1);
		string allyKey = KeyBindings.GetKeyDisplayName(KeyBindings.Get(KeyBindings.GameAction.SwitchAlly));
		ShowToast(
			(lang == 1)
				? ("极限闪避!  +SP +魂石  (可按 " + allyKey + " 援护切将)")
				: ("PERFECT DODGE!  +SP +SOUL  (" + allyKey + " Assist)"),
			new Color(1.0f, 0.88f, 0.34f, 1f),
			1.35f
		);
		CombatEvents.RaisePerfectDodge();
		RogueliteBoons.TriggerPerfectDodgeDuo(hero);
		if (activeBoss != null && activeBoss.IsAlive && activeBoss.ConsumeGoldenCounterByDodge())
		{
			NotifyGoldenCounter(activeBoss.transform.position, true);
		}
		return true;
	}

	public static Cha_Control ActiveHero
	{
		get { return trackedHero; }
	}

	public static AI_Boss01 ActiveBoss
	{
		get { return activeBoss; }
	}

	public static float HeroHpRatio
	{
		get { return (trackedHero != null) ? trackedHero.HpRatio : 1f; }
	}

	public static bool IsBulletTimeActive
	{
		get { return bulletTimeRemaining > 0f; }
	}

	public static int RunGoldenCounters
	{
		get { return runGoldenCounters; }
	}

	/// <summary>破招反制（重击打断或极限闪避反制 Boss 金光重击）全局反馈。</summary>
	public static void NotifyGoldenCounter(Vector3 worldPos, bool fromPerfectDodge)
	{
		EnsureRunner();
		runGoldenCounters++;
		TriggerHitstop(0.052f);
		CombatTelegraphAndFlash.SpawnPulseRing(worldPos, 1.15f, new Color(1.0f, 0.86f, 0.22f, 0.96f), 0.45f);
		int lang = PlayerPrefs.GetInt("language", 1);
		string msg = fromPerfectDodge
			? ((lang == 1) ? "闪避破招！Boss 架势重创！" : "DODGE COUNTER! BOSS POISE SHATTERED!")
			: ((lang == 1) ? "金光破招反制！伤害 1.35× + 破韧！" : "GOLDEN COUNTER! 1.35x DMG + POISE SHATTER!");
		ShowToast(msg, new Color(1.0f, 0.88f, 0.28f, 1f), 1.55f);
		CombatEvents.RaiseGoldenCounterTriggered();
		if (EndgameModes.TrainingModeActive)
		{
			TrainingArena.RecordGoldenCounter();
		}
	}

	/// <summary>
	/// 战魂双重神力范围伤害结算器（安全快照遍历当前战场敌人与 Boss，零 FindObjects 扫描）。
	/// </summary>
	public static int DealDuoAoE(Vector3 center, float radius, int rawDamage, float bossPoiseDamage)
	{
		if (rawDamage <= 0 || radius <= 0f)
		{
			return 0;
		}
		float rSq = radius * radius;
		int hits = 0;
		enemyAoEScratch.Clear();
		foreach (AI_Enemy01 e in trackedEnemies)
		{
			if (e != null && e.IsAlive)
			{
				Vector3 d = e.transform.position - center;
				d.y = 0f;
				if (d.sqrMagnitude <= rSq)
				{
					enemyAoEScratch.Add(e);
				}
			}
		}
		for (int i = 0; i < enemyAoEScratch.Count; i++)
		{
			AI_Enemy01 e = enemyAoEScratch[i];
			if (e != null && e.IsAlive)
			{
				e.ApplyDuoAoEDamage(rawDamage);
				hits++;
			}
		}
		enemyAoEScratch.Clear();

		if (activeBoss != null && activeBoss.IsAlive)
		{
			Vector3 bd = activeBoss.transform.position - center;
			bd.y = 0f;
			if (bd.sqrMagnitude <= rSq * 1.25f)
			{
				activeBoss.ApplyDuoAoEDamage(rawDamage, bossPoiseDamage);
				hits++;
			}
		}
		return hits;
	}

	/// <summary>
	/// 战魂双重神力「残影崩山」直接震碎当前 Boss 指定比例架势条，并释放金色冲击波环。
	/// </summary>
	public static bool ShatterActiveBossPoise(float ratio)
	{
		if (activeBoss == null || !activeBoss.IsAlive || activeBoss.IsBroken)
		{
			return false;
		}
		activeBoss.ApplyPoisePercentDamage(ratio);
		CombatTelegraphAndFlash.SpawnPulseRing(activeBoss.transform.position, 0.68f, new Color(1.0f, 0.84f, 0.25f, 0.92f), 0.42f);
		return true;
	}

	public static void TriggerHitstop(float durationSec)
	{
		EnsureRunner();
		if (Time.timeScale <= 0.01f)
		{
			return;
		}
		float now = Time.unscaledTime;
		if (now - lastHitstopAt < 0.09f && hitstopRemaining <= 0f)
		{
			return;
		}
		lastHitstopAt = now;
		if (durationSec > hitstopRemaining)
		{
			hitstopRemaining = Mathf.Clamp(durationSec, 0.018f, 0.065f);
			managingTimeScale = true;
			Time.timeScale = 0.08f;
		}
	}

	public static void RegisterHit(int damage, bool isHeavy, bool isBoss, bool isKill)
	{
		EnsureRunner();
		int prevCombo = comboCount;
		comboCount++;
		if ((prevCombo < 20 && comboCount >= 20) || (prevCombo < 35 && comboCount >= 35) || (prevCombo < 50 && comboCount >= 50))
		{
			CombatEvents.RaiseComboRankCrossed(comboCount);
		}
		if (comboCount > maxCombo)
		{
			maxCombo = comboCount;
		}
		if (damage > 0)
		{
			runTotalDamage += damage;
			if (EndgameModes.TrainingModeActive)
			{
				TrainingArena.RecordHit(damage, isHeavy, isBoss);
			}
		}
		if (isKill)
		{
			runEnemiesDefeated++;
			float healRatio = RogueliteBoons.GetKillHealRatio(isBoss);
			if (healRatio > 0f && trackedHero != null)
			{
				trackedHero.HealPercent(healRatio);
			}
		}
		RogueliteBoons.TryTriggerCrimsonRampageHit(trackedHero, comboCount);
		comboTimer = ComboTimeoutSec;
		comboPopScale = isHeavy ? 1.38f : 1.18f;

		if (isBoss && isKill)
		{
			TriggerHitstop(0.052f);
		}
		else if (isHeavy)
		{
			TriggerHitstop(0.032f);
		}
	}

	public static void OnHeroDamaged()
	{
		comboCount = 0;
		comboTimer = 0f;
	}

	public static void RegisterBoss(AI_Boss01 boss)
	{
		EnsureRunner();
		if (boss == null)
		{
			return;
		}
		activeBoss = boss;
		bossTrailRatio = 1f;
		bossBannerAlpha = 0f;
	}

	public static void UnregisterBoss(AI_Boss01 boss)
	{
		if (activeBoss == boss)
		{
			activeBoss = null;
		}
	}

	public static void ShowToast(string message, Color color, float duration = 1.6f)
	{
		EnsureRunner();
		toastText = message ?? string.Empty;
		toastColor = color;
		toastDuration = Mathf.Max(0.4f, duration);
		toastRemaining = toastDuration;
	}

	private class CombatEnhancementsRunner : MonoBehaviour
	{
		private Texture2D whiteTex;

		private GUIStyle bossNameStyle;

		private GUIStyle bossHpStyle;

		private GUIStyle comboNumStyle;

		private GUIStyle comboRankStyle;

		private GUIStyle badgeStyle;

		private GUIStyle toastStyle;

		private int cachedHeight = -1;

		private Font cachedFont;

		private void Awake()
		{
			SceneManager.sceneLoaded += OnSceneLoaded;
			OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
		}

		private void OnDestroy()
		{
			SceneManager.sceneLoaded -= OnSceneLoaded;
			if (whiteTex != null)
			{
				Destroy(whiteTex);
			}
		}

		private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
		{
			ResetBattleState();
			isBattleScene = (scene.name == "Stage" || scene.name == "Story");
		}

		private void Update()
		{
			if (!isBattleScene)
			{
				return;
			}
			float unscaledDt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);

			// 严格尊重暂停与教学冻结：若外部将 timeScale 置 0，立即放弃控制权
			if (Time.timeScale <= 0.001f)
			{
				if (managingTimeScale)
				{
					managingTimeScale = false;
					hitstopRemaining = 0f;
					bulletTimeRemaining = 0f;
					bulletTimeBlendRemaining = 0f;
				}
				return;
			}

			if (managingTimeScale)
			{
				if (hitstopRemaining > 0f)
				{
					hitstopRemaining -= unscaledDt;
					Time.timeScale = 0.08f;
				}
				else if (bulletTimeRemaining > 0f)
				{
					bulletTimeRemaining -= unscaledDt;
					Time.timeScale = 0.28f;
				}
				else if (bulletTimeBlendRemaining > 0f)
				{
					bulletTimeBlendRemaining -= unscaledDt;
					float t = 1f - Mathf.Clamp01(bulletTimeBlendRemaining / BulletTimeBlendSec);
					Time.timeScale = Mathf.Lerp(0.28f, 1f, t);
				}
				else
				{
					Time.timeScale = 1f;
					managingTimeScale = false;
				}
			}

			if (EndgameModes.BossRushActive && Time.timeScale > 0.01f)
			{
				EndgameModes.TickBossRushTimer(Time.deltaTime);
			}

			if (perfectDodgeFlashAlpha > 0f)
			{
				perfectDodgeFlashAlpha = Mathf.Max(0f, perfectDodgeFlashAlpha - unscaledDt * 1.9f);
			}

			if (comboCount > 0)
			{
				comboTimer -= Time.deltaTime;
				if (comboTimer <= 0f)
				{
					comboCount = 0;
					comboTimer = 0f;
				}
			}
			if (comboPopScale > 1f)
			{
				comboPopScale = Mathf.MoveTowards(comboPopScale, 1f, unscaledDt * 3.8f);
			}

			if (activeBoss != null && activeBoss.IsAlive)
			{
				float targetRatio = (activeBoss.MaxHp > 0)
					? Mathf.Clamp01((float)activeBoss.CurrentHp / (float)activeBoss.MaxHp)
					: 0f;
				if (bossTrailRatio > targetRatio)
				{
					bossTrailRatio = Mathf.MoveTowards(bossTrailRatio, targetRatio, unscaledDt * 0.42f);
				}
				else
				{
					bossTrailRatio = targetRatio;
				}
				bossBannerAlpha = Mathf.MoveTowards(bossBannerAlpha, 1f, unscaledDt * 4f);
			}
			else
			{
				bossBannerAlpha = Mathf.MoveTowards(bossBannerAlpha, 0f, unscaledDt * 3.5f);
			}

			if (toastRemaining > 0f)
			{
				toastRemaining = Mathf.Max(0f, toastRemaining - unscaledDt);
			}
		}

		private void OnGUI()
		{
			if (!isBattleScene || Event.current.type != EventType.Repaint)
			{
				return;
			}
			// 暂停时隐藏实时战斗叠层，避免遮挡暂停/设置窗口
			if (Time.timeScale <= 0.001f)
			{
				return;
			}

			EnsureResources();
			GUI.depth = 15;
			GUI.matrix = Matrix4x4.identity;

			int lang = PlayerPrefs.GetInt("language", 1);
			float w = Screen.width;
			float h = Screen.height;

			// 1. 极限闪避金色边缘闪光反馈
			if (perfectDodgeFlashAlpha > 0.01f)
			{
				float edge = Mathf.Clamp(h * 0.025f, 8f, 26f);
				Color glow = new Color(1.0f, 0.84f, 0.25f, 0.36f * perfectDodgeFlashAlpha);
				GUI.color = glow;
				GUI.DrawTexture(new Rect(0f, 0f, w, edge), whiteTex);
				GUI.DrawTexture(new Rect(0f, h - edge, w, edge), whiteTex);
				GUI.DrawTexture(new Rect(0f, edge, edge, h - edge * 2f), whiteTex);
				GUI.DrawTexture(new Rect(w - edge, edge, edge, h - edge * 2f), whiteTex);
			}

			// 2. 顶部居中 Boss 专属血条横幅
			if (bossBannerAlpha > 0.01f && activeBoss != null)
			{
				DrawBossHealthBar(w, h, lang);
			}

			// 3. 修罗模式 / 名将连战计时徽章（居中靠上或 Boss 血条正下方，不遮挡原生血条与技能栏）
			if (EndgameModes.BossRushActive || EndgameModes.ShuraEnabled)
			{
				DrawModeStatusBadge(w, h, lang);
			}

			// 4. 右上偏中连击计数器与动作评级（避开右侧技能栏与顶部暂停按钮）
			if (comboCount >= 2)
			{
				DrawComboOverlay(w, h, lang);
			}

			// 5. 战斗浮空提示横幅（极限闪避 / 切换武器 / 名将登场 / 无尽里程碑）
			if (toastRemaining > 0.01f && !string.IsNullOrEmpty(toastText))
			{
				DrawToastBanner(w, h);
			}

			// 6. 左下角极简战术战场雷达（M 键可显隐）
			if (ShowRadar && trackedHero != null && trackedHero.isActiveAndEnabled)
			{
				DrawTacticalRadar(w, h, lang);
			}

			// 7. Retina 物理像素实时增益与战魂状态丝带（显示极限反击 / 切刃连携 / 鼠标指向 / 已获战魂与双重神力）
			DrawRetinaBuffAndBoonRibbon(w, h, lang);
			GUI.color = Color.white;
		}

		private void DrawRetinaBuffAndBoonRibbon(float w, float h, int lang)
		{
			bool zh = (lang == 1);
			float s = RetinaThemeUI.Scale;
			float x = 14f * s;
			float y = Mathf.Clamp(h * 0.205f, 118f, 240f);
			float pillH = 26f * s;
			float gap = 6f * s;
			float now = Time.unscaledTime;

			if (now < perfectDodgeBuffUntil)
			{
				float rem = perfectDodgeBuffUntil - now;
				string t = zh ? ("极限反击 " + rem.ToString("F1") + "s") : ("Counter Buff " + rem.ToString("F1") + "s");
				DrawMiniRetinaPill(x, ref y, pillH, gap, t, new Color(1.0f, 0.82f, 0.24f, 0.96f));
			}
			if (now < swiftSwapBuffUntil)
			{
				float rem = swiftSwapBuffUntil - now;
				string t = zh ? ("切刃连携 " + rem.ToString("F1") + "s") : ("Swift Swap " + rem.ToString("F1") + "s");
				DrawMiniRetinaPill(x, ref y, pillH, gap, t, new Color(0.32f, 0.82f, 1.0f, 0.96f));
			}
			if (VirtualGamepad.MouseAimEnabled)
			{
				string t = zh ? "鼠标指向 [V]" : "Mouse Aim [V]";
				DrawMiniRetinaPill(x, ref y, pillH, gap, t, new Color(0.96f, 0.78f, 0.36f, 0.88f));
			}
			int stacks = RogueliteBoons.TotalActiveStacks;
			int duos = RogueliteBoons.ActiveDuoCount;
			if (stacks > 0)
			{
				string t = zh
					? ("战魂 ×" + stacks + (duos > 0 ? ("  ·  双重神力 ×" + duos) : string.Empty))
					: ("Boons ×" + stacks + (duos > 0 ? ("  ·  Duos ×" + duos) : string.Empty));
				Color c = (duos > 0) ? new Color(1.0f, 0.56f, 0.24f, 0.96f) : new Color(0.76f, 0.62f, 1.0f, 0.94f);
				DrawMiniRetinaPill(x, ref y, pillH, gap, t, c);
			}
		}

		private void DrawMiniRetinaPill(float x, ref float y, float h, float gap, string text, Color accent)
		{
			Vector2 sz = badgeStyle.CalcSize(new GUIContent(text));
			float padX = 12f * RetinaThemeUI.Scale;
			Rect r = new Rect(x, y, sz.x + padX * 2f, h);
			GUI.color = new Color(0.05f, 0.06f, 0.09f, 0.80f);
			GUI.DrawTexture(r, whiteTex);
			GUI.color = accent;
			GUI.DrawTexture(new Rect(r.x, r.y, 3.5f, r.height), whiteTex);
			DrawShadowedText(r, text, badgeStyle, accent);
			y += h + gap;
		}

		private void DrawTacticalRadar(float w, float h, int lang)
		{
			float size = Mathf.Clamp(h * 0.145f, 92f, 190f);
			float marginX = Mathf.Clamp(w * 0.014f, 12f, 28f);
			float bottomOffset = Mathf.Clamp(h * 0.068f, 44f, 104f);
			Rect box = new Rect(marginX, h - bottomOffset - size, size, size);

			GUI.color = new Color(0.04f, 0.06f, 0.10f, 0.66f);
			GUI.DrawTexture(box, whiteTex);
			GUI.color = new Color(0.68f, 0.56f, 0.30f, 0.65f);
			GUI.DrawTexture(new Rect(box.x, box.y, box.width, 1.5f), whiteTex);
			GUI.DrawTexture(new Rect(box.x, box.yMax - 1.5f, box.width, 1.5f), whiteTex);
			GUI.DrawTexture(new Rect(box.x, box.y, 1.5f, box.height), whiteTex);
			GUI.DrawTexture(new Rect(box.xMax - 1.5f, box.y, 1.5f, box.height), whiteTex);

			// 十字辅助准线
			GUI.color = new Color(1f, 1f, 1f, 0.10f);
			GUI.DrawTexture(new Rect(box.x + size * 0.5f, box.y + 4f, 1f, size - 8f), whiteTex);
			GUI.DrawTexture(new Rect(box.x + 4f, box.y + size * 0.5f, size - 8f, 1f), whiteTex);

			float minX = -trackedHero.limit_x;
			float maxX = trackedHero.limit_x;
			float minZ = trackedHero.limit_y_b;
			float maxZ = trackedHero.limit_y_f;
			float spanX = Mathf.Max(0.5f, maxX - minX);
			float spanZ = Mathf.Max(0.5f, maxZ - minZ);
			float pad = 8f;
			float inner = size - pad * 2f;

			// 绘制杂兵红点
			float enemyDot = Mathf.Clamp(size * 0.036f, 3.5f, 7f);
			GUI.color = new Color(0.96f, 0.28f, 0.24f, 0.90f);
			foreach (AI_Enemy01 e in trackedEnemies)
			{
				if (e == null || !e.isActiveAndEnabled)
				{
					continue;
				}
				Vector3 p = e.transform.position;
				float nx = Mathf.Clamp01((p.x - minX) / spanX);
				float nz = Mathf.Clamp01((p.z - minZ) / spanZ);
				float dx = box.x + pad + nx * inner - enemyDot * 0.5f;
				float dy = box.y + pad + (1f - nz) * inner - enemyDot * 0.5f;
				GUI.DrawTexture(new Rect(dx, dy, enemyDot, enemyDot), whiteTex);
			}

			// 绘制 Boss 脉动金色高亮方块
			if (activeBoss != null && activeBoss.IsAlive)
			{
				Vector3 bp = activeBoss.transform.position;
				float nx = Mathf.Clamp01((bp.x - minX) / spanX);
				float nz = Mathf.Clamp01((bp.z - minZ) / spanZ);
				float pulse = 1.0f + 0.22f * Mathf.Sin(Time.unscaledTime * 8f);
				float bossDot = Mathf.Clamp(size * 0.075f, 7f, 14f) * pulse;
				float dx = box.x + pad + nx * inner - bossDot * 0.5f;
				float dy = box.y + pad + (1f - nz) * inner - bossDot * 0.5f;
				GUI.color = activeBoss.IsBroken ? new Color(0.84f, 0.44f, 1.0f, 1f) : new Color(1.0f, 0.82f, 0.20f, 1f);
				GUI.DrawTexture(new Rect(dx, dy, bossDot, bossDot), whiteTex);
			}

			// 绘制主角亮绿中心点
			Vector3 hp = trackedHero.transform.position;
			float hnx = Mathf.Clamp01((hp.x - minX) / spanX);
			float hnz = Mathf.Clamp01((hp.z - minZ) / spanZ);
			float heroDot = Mathf.Clamp(size * 0.062f, 6f, 11f);
			GUI.color = new Color(0.28f, 1.0f, 0.54f, 1f);
			GUI.DrawTexture(new Rect(box.x + pad + hnx * inner - heroDot * 0.5f, box.y + pad + (1f - hnz) * inner - heroDot * 0.5f, heroDot, heroDot), whiteTex);

			// 顶角极简标签
			string lbl = (lang == 1) ? "雷达 [M]" : "MAP [M]";
			GUI.color = new Color(0.86f, 0.84f, 0.78f, 0.75f);
			GUI.Label(new Rect(box.x + 4f, box.y + 1f, size - 8f, 18f), lbl, bossHpStyle);
		}

		private void DrawBossHealthBar(float w, float h, int lang)
		{
			float barW = Mathf.Clamp(ScreenAdapter.ViewportWidth * 0.44f, 260f, 760f);
			float barH = Mathf.Clamp(h * 0.018f, 12f, 26f);
			float x = (w - barW) * 0.5f;
			float y = Mathf.Clamp(h * 0.024f, 14f, 36f);
			float alpha = bossBannerAlpha;

			string bossName = GetBossDisplayName(activeBoss.EnemyKind, lang);
			if (EndgameModes.BossRushActive)
			{
				int stepNum = Mathf.Min(EndgameModes.BossRushCurrentIndex + 1, EndgameModes.BossRushTotalCount);
				bossName = "[" + stepNum + "/" + EndgameModes.BossRushTotalCount + "] " + bossName;
			}
			if (activeBoss.IsPhaseTwo)
			{
				bossName += (lang == 1) ? "  · 二阶段" : "  · PHASE II";
			}
			if (EndgameModes.ShuraEnabled)
			{
				bossName += (lang == 1) ? "  [修罗]" : "  [SHURA]";
			}

			float nameH = Mathf.Clamp(h * 0.028f, 18f, 36f);
			float poiseH = Mathf.Clamp(h * 0.009f, 6f, 12f);
			Rect panelRect = new Rect(x - 10f, y - 4f, barW + 20f, nameH + barH + poiseH + 20f);
			GUI.color = new Color(0.05f, 0.04f, 0.07f, 0.74f * alpha);
			GUI.DrawTexture(panelRect, whiteTex);

			// 暖金细框（破防时高亮紫金脉冲）
			GUI.color = activeBoss.IsBroken
				? new Color(0.90f, 0.50f, 1.00f, 0.90f * alpha)
				: new Color(0.86f, 0.68f, 0.30f, 0.75f * alpha);
			GUI.DrawTexture(new Rect(panelRect.x, panelRect.y, panelRect.width, 2f), whiteTex);
			GUI.DrawTexture(new Rect(panelRect.x, panelRect.yMax - 2f, panelRect.width, 2f), whiteTex);

			DrawShadowedText(new Rect(x, y, barW * 0.74f, nameH), bossName, bossNameStyle, new Color(1f, 0.94f, 0.80f, alpha));

			int curHp = Mathf.Max(0, activeBoss.CurrentHp);
			int maxHp = Mathf.Max(1, activeBoss.MaxHp);
			string hpStr = activeBoss.IsBroken
				? (((lang == 1) ? "破防易伤 1.5x  " : "BROKEN 1.5x  ") + activeBoss.BreakTimeRemaining.ToString("F1") + "s")
				: (curHp + " / " + maxHp);
			Color hpTextCol = activeBoss.IsBroken
				? new Color(1.0f, 0.82f, 0.32f, alpha)
				: new Color(0.95f, 0.86f, 0.74f, alpha);
			DrawShadowedText(new Rect(x + barW * 0.56f, y, barW * 0.44f, nameH), hpStr, bossHpStyle, hpTextCol);

			float fillY = y + nameH + 2f;
			Rect bgBar = new Rect(x, fillY, barW, barH);
			GUI.color = new Color(0.14f, 0.06f, 0.07f, 0.90f * alpha);
			GUI.DrawTexture(bgBar, whiteTex);

			float hpRatio = Mathf.Clamp01((float)curHp / (float)maxHp);
			if (bossTrailRatio > hpRatio)
			{
				GUI.color = new Color(0.98f, 0.76f, 0.34f, 0.85f * alpha);
				GUI.DrawTexture(new Rect(x, fillY, barW * bossTrailRatio, barH), whiteTex);
			}

			Color fillColor = activeBoss.IsPhaseTwo
				? new Color(0.74f, 0.16f, 0.88f, 0.96f * alpha)
				: new Color(0.86f, 0.16f, 0.18f, 0.96f * alpha);
			GUI.color = fillColor;
			GUI.DrawTexture(new Rect(x, fillY, barW * hpRatio, barH), whiteTex);

			// 顶部高光条
			GUI.color = new Color(1f, 1f, 1f, 0.22f * alpha);
			GUI.DrawTexture(new Rect(x, fillY, barW * hpRatio, Mathf.Max(2f, barH * 0.28f)), whiteTex);

			// Boss 金色架势 / 破防条（位于血条正下方）
			float poiseY = fillY + barH + 4f;
			GUI.color = new Color(0.10f, 0.09f, 0.14f, 0.92f * alpha);
			GUI.DrawTexture(new Rect(x, poiseY, barW, poiseH), whiteTex);
			if (activeBoss.IsBroken)
			{
				float breakRatio = Mathf.Clamp01(activeBoss.BreakTimeRemaining / 5.0f);
				float pulse = 0.72f + 0.28f * Mathf.Sin(Time.unscaledTime * 16f);
				GUI.color = new Color(0.82f, 0.42f, 1.0f, pulse * alpha);
				GUI.DrawTexture(new Rect(x, poiseY, barW * breakRatio, poiseH), whiteTex);
			}
			else
			{
				float poiseRatio = Mathf.Clamp01(activeBoss.PoiseRatio);
				GUI.color = new Color(0.96f, 0.76f, 0.24f, 0.94f * alpha);
				GUI.DrawTexture(new Rect(x, poiseY, barW * poiseRatio, poiseH), whiteTex);
			}
		}

		private void DrawModeStatusBadge(float w, float h, int lang)
		{
			string badge = string.Empty;
			if (EndgameModes.BossRushActive)
			{
				int step = Mathf.Min(EndgameModes.BossRushCurrentIndex + 1, EndgameModes.BossRushTotalCount);
				badge = ((lang == 1) ? "名将连战 " : "BOSS RUSH ")
					+ step + "/" + EndgameModes.BossRushTotalCount
					+ "  " + EndgameModes.FormatTime(EndgameModes.BossRushElapsedSeconds);
				if (EndgameModes.ShuraEnabled)
				{
					badge += (lang == 1) ? "  [修罗]" : "  [SHURA]";
				}
			}
			else if (EndgameModes.ShuraEnabled)
			{
				badge = (lang == 1) ? "无双修罗模式  敌强/高奖" : "SHURA MODE  HARD/HIGH REWARD";
			}

			Vector2 sz = badgeStyle.CalcSize(new GUIContent(badge));
			float padX = Mathf.Max(10f, h * 0.012f);
			float padY = Mathf.Max(4f, h * 0.005f);
			float topOffset = (bossBannerAlpha > 0.05f && activeBoss != null)
				? Mathf.Clamp(h * 0.095f, 64f, 128f)
				: Mathf.Clamp(h * 0.024f, 14f, 36f);
			Rect rect = new Rect((w - (sz.x + padX * 2f)) * 0.5f, topOffset, sz.x + padX * 2f, sz.y + padY * 2f);
			GUI.color = EndgameModes.ShuraEnabled
				? new Color(0.32f, 0.05f, 0.08f, 0.78f)
				: new Color(0.06f, 0.09f, 0.16f, 0.76f);
			GUI.DrawTexture(rect, whiteTex);
			Color txtColor = EndgameModes.ShuraEnabled
				? new Color(1.0f, 0.72f, 0.42f, 0.98f)
				: new Color(0.92f, 0.94f, 1.0f, 0.96f);
			DrawShadowedText(rect, badge, badgeStyle, txtColor);
		}

		private void DrawComboOverlay(float w, float h, int lang)
		{
			string rank = GetComboRank(comboCount);
			Color rankColor = GetComboRankColor(rank);
			float boxW = Mathf.Clamp(h * 0.17f, 118f, 260f);
			float boxH = Mathf.Clamp(h * 0.105f, 68f, 150f);
			// 放在右上角技能栏左侧（约 16% 屏宽内缩），与技能栏和 Boss 血条均不重叠
			float rightInset = Mathf.Clamp(w * 0.115f, 96f, 250f);
			float x = w - rightInset - boxW;
			float y = Mathf.Clamp(h * 0.16f, 96f, 220f);

			float fadeAlpha = Mathf.Clamp01(comboTimer / 0.85f);
			GUI.color = new Color(0.04f, 0.05f, 0.09f, 0.62f * fadeAlpha);
			GUI.DrawTexture(new Rect(x, y, boxW, boxH), whiteTex);

			// 左侧彩色评级竖条
			GUI.color = new Color(rankColor.r, rankColor.g, rankColor.b, 0.92f * fadeAlpha);
			GUI.DrawTexture(new Rect(x, y, 4f, boxH), whiteTex);

			string hitLabel = comboCount + ((lang == 1) ? " 连击" : " HIT");
			DrawShadowedText(new Rect(x + 10f, y + 4f, boxW - 16f, boxH * 0.46f), rank, comboRankStyle, new Color(rankColor.r, rankColor.g, rankColor.b, fadeAlpha));
			DrawShadowedText(new Rect(x + 10f, y + boxH * 0.46f, boxW - 16f, boxH * 0.36f), hitLabel, comboNumStyle, new Color(1f, 0.97f, 0.90f, fadeAlpha));

			// 底部衰减倒计时细条
			float ratio = Mathf.Clamp01(comboTimer / ComboTimeoutSec);
			GUI.color = new Color(rankColor.r, rankColor.g, rankColor.b, 0.85f * fadeAlpha);
			GUI.DrawTexture(new Rect(x + 8f, y + boxH - 6f, (boxW - 16f) * ratio, 3f), whiteTex);
		}

		private void DrawToastBanner(float w, float h)
		{
			float alpha = Mathf.Clamp01(toastRemaining / Mathf.Min(0.35f, toastDuration));
			Vector2 sz = toastStyle.CalcSize(new GUIContent(toastText));
			float padX = Mathf.Max(16f, h * 0.02f);
			float padY = Mathf.Max(6f, h * 0.008f);
			float rectW = sz.x + padX * 2f;
			float rectH = sz.y + padY * 2f;
			float y = h - rectH - Mathf.Clamp(h * 0.14f, 84f, 200f);
			Rect rect = new Rect((w - rectW) * 0.5f, y, rectW, rectH);
			GUI.color = new Color(0.05f, 0.06f, 0.10f, 0.78f * alpha);
			GUI.DrawTexture(rect, whiteTex);
			GUI.color = new Color(toastColor.r, toastColor.g, toastColor.b, 0.75f * alpha);
			GUI.DrawTexture(new Rect(rect.x, rect.y, rect.width, 2f), whiteTex);
			DrawShadowedText(rect, toastText, toastStyle, new Color(toastColor.r, toastColor.g, toastColor.b, alpha));
		}

		private static void DrawShadowedText(Rect rect, string text, GUIStyle style, Color color)
		{
			GUI.color = new Color(0f, 0f, 0f, color.a * 0.85f);
			GUI.Label(new Rect(rect.x + 1.5f, rect.y + 1.5f, rect.width, rect.height), text, style);
			GUI.color = color;
			GUI.Label(rect, text, style);
		}

		private void EnsureResources()
		{
			if (whiteTex == null)
			{
				whiteTex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
				whiteTex.SetPixel(0, 0, Color.white);
				whiteTex.Apply();
			}
			Font uiFont = VirtualGamepad.CachedFont;
			if (bossNameStyle != null && cachedHeight == Screen.height && cachedFont == uiFont)
			{
				return;
			}
			cachedHeight = Screen.height;
			cachedFont = uiFont;

			bossNameStyle = new GUIStyle(GUI.skin.label);
			bossNameStyle.alignment = TextAnchor.MiddleLeft;
			bossNameStyle.fontStyle = FontStyle.Bold;
			bossNameStyle.fontSize = Mathf.Clamp(Mathf.RoundToInt(Screen.height * 0.020f), 14, 34);
			bossNameStyle.normal.textColor = Color.white;
			if (uiFont != null) bossNameStyle.font = uiFont;

			bossHpStyle = new GUIStyle(bossNameStyle);
			bossHpStyle.alignment = TextAnchor.MiddleRight;
			bossHpStyle.fontStyle = FontStyle.Normal;
			bossHpStyle.fontSize = Mathf.Clamp(Mathf.RoundToInt(Screen.height * 0.016f), 12, 26);

			comboRankStyle = new GUIStyle(bossNameStyle);
			comboRankStyle.alignment = TextAnchor.MiddleLeft;
			comboRankStyle.fontSize = Mathf.Clamp(Mathf.RoundToInt(Screen.height * 0.036f), 22, 60);

			comboNumStyle = new GUIStyle(bossNameStyle);
			comboNumStyle.alignment = TextAnchor.MiddleLeft;
			comboNumStyle.fontSize = Mathf.Clamp(Mathf.RoundToInt(Screen.height * 0.020f), 14, 34);

			badgeStyle = new GUIStyle(bossNameStyle);
			badgeStyle.alignment = TextAnchor.MiddleCenter;
			badgeStyle.fontSize = Mathf.Clamp(Mathf.RoundToInt(Screen.height * 0.016f), 12, 28);

			toastStyle = new GUIStyle(bossNameStyle);
			toastStyle.alignment = TextAnchor.MiddleCenter;
			toastStyle.fontSize = Mathf.Clamp(Mathf.RoundToInt(Screen.height * 0.022f), 15, 38);
		}
	}
}
