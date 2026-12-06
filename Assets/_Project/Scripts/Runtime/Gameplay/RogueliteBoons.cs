using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 现代 Roguelite 局内构筑系统「战魂赐福 · 三选一」（《黑帝斯》/《无双深渊》风格）。
/// 在名将连战（每斩 1 名将）、封印之洞（每清 1 波）及主线多波次关卡波间弹出 3 张随机流派强化卡，
/// 支持鼠标点击与键盘 1/2/3 快捷点选，本局叠加生效并在结算战报中展示。
/// </summary>
public static class RogueliteBoons
{
	public enum Rarity
	{
		Common = 0,
		Rare = 1,
		Legendary = 2
	}

	public enum BoonId
	{
		TitanStrength = 0,
		IronWill = 1,
		WindStep = 2,
		SoulHarvest = 3,
		PoiseCrusher = 4,
		Bloodlust = 5,
		PhantomCounter = 6,
		SwiftBlade = 7,
		ComboFury = 8,
		QuickArts = 9,
		ThunderCrit = 10,
		Executioner = 11
	}

	public struct BoonDefinition
	{
		public BoonId id;
		public Rarity rarity;
		public string nameZh;
		public string nameEn;
		public string descZh;
		public string descEn;
		public string shortTagZh;
		public string shortTagEn;

		public BoonDefinition(BoonId boonId, Rarity r, string nZh, string nEn, string dZh, string dEn, string tZh, string tEn)
		{
			id = boonId;
			rarity = r;
			nameZh = nZh;
			nameEn = nEn;
			descZh = dZh;
			descEn = dEn;
			shortTagZh = tZh;
			shortTagEn = tEn;
		}
	}

	public enum DuoId
	{
		StormArsenal = 0,   // 天雷引 + 切刃绝影 -> 换武触发 360° 落雷新星
		PhantomShatter = 1, // 残影追猎 + 崩山破甲 -> 极限闪避直接震碎 Boss 24% 架势
		CrimsonRampage = 2, // 嗜血斩杀 + 无双战意 -> 25+ 连击命中吸血回 SP 且额外 +20% 伤害
		SoulOverdrive = 3   // 聚魂秘法 + 疾风秘术 -> 施放技能返还 +1 魂石并释放魂能冲击波
	}

	public struct DuoDefinition
	{
		public DuoId id;
		public BoonId boonA;
		public BoonId boonB;
		public string nameZh;
		public string nameEn;
		public string descZh;
		public string descEn;

		public DuoDefinition(DuoId duoId, BoonId a, BoonId b, string nZh, string nEn, string dZh, string dEn)
		{
			id = duoId;
			boonA = a;
			boonB = b;
			nameZh = nZh;
			nameEn = nEn;
			descZh = dZh;
			descEn = dEn;
		}
	}

	public const int BoonCount = 12;

	public const int DuoCount = 4;

	private const int MaxStacksPerBoon = 3;

	private const string PrefKey = "remaster_roguelite_boons";

	private static readonly DuoDefinition[] DuoCatalog = new DuoDefinition[DuoCount]
	{
		new DuoDefinition(DuoId.StormArsenal, BoonId.ThunderCrit, BoonId.SwiftBlade,
			"天雷切刃", "Storm Arsenal",
			"切换武器触发 360° 天雷冲击波并大幅削韧。", "Swapping weapons unleashes a 360° lightning nova."),
		new DuoDefinition(DuoId.PhantomShatter, BoonId.PhantomCounter, BoonId.PoiseCrusher,
			"残影崩山", "Phantom Shatter",
			"极限闪避直接震碎 Boss 24% 架势槽。", "Perfect Dodge shatters 24% of Boss Poise instantly."),
		new DuoDefinition(DuoId.CrimsonRampage, BoonId.Bloodlust, BoonId.ComboFury,
			"血怒无双", "Crimson Rampage",
			"25 连击以上增伤 +20%，命中持续吸血并回 SP。", "25+ Combo: +20% dmg & melee hits siphon HP + SP."),
		new DuoDefinition(DuoId.SoulOverdrive, BoonId.SoulHarvest, BoonId.QuickArts,
			"聚魂极意", "Soul Overdrive",
			"释放技能返还 1 魂石并爆裂苍蓝魂波（6s 冷却）。", "Skill cast refunds +1 Soul & releases a soul blast (6s CD).")
	};

	private static readonly BoonDefinition[] Catalog = new BoonDefinition[BoonCount]
	{
		new BoonDefinition(BoonId.TitanStrength, Rarity.Common, "霸王神力", "Titan Might",
			"基础攻击伤害 +22%，暴击率 +12%。", "All damage +22%, Crit Chance +12%.", "神力", "Might"),
		new BoonDefinition(BoonId.IronWill, Rarity.Common, "不动如山", "Iron Will",
			"受到伤害降低 22%，立即提升 18% 最大生命并回血。", "Take 22% less damage, +18% Max HP & heal.", "铁壁", "Iron"),
		new BoonDefinition(BoonId.WindStep, Rarity.Common, "踏风疾行", "Wind Step",
			"移速 +15%，闪避 SP 消耗减半，极限闪避冷却 -35%。", "+15% Move Speed, -50% Dodge SP, -35% Dodge CD.", "疾风", "Wind"),
		new BoonDefinition(BoonId.SoulHarvest, Rarity.Common, "聚魂秘法", "Soul Harvest",
			"击杀魂石吸收 +50%，极限闪避额外回复 0.5 魂石。", "+50% Soul gain on kill, +0.5 Soul on Perfect Dodge.", "聚魂", "Soul"),
		new BoonDefinition(BoonId.PoiseCrusher, Rarity.Common, "崩山破甲", "Poise Crusher",
			"对 Boss 架势削韧 +45%，破防期间追加 +25% 伤害。", "+45% Boss Poise break, +25% dmg vs Broken Boss.", "破甲", "Crush"),
		new BoonDefinition(BoonId.Bloodlust, Rarity.Rare, "嗜血斩杀", "Bloodlust",
			"击杀小怪回复 3% 最大生命，斩杀 Boss 回复 12% 生命。", "Heal 3% Max HP per kill (12% on Boss kill).", "嗜血", "Leech"),
		new BoonDefinition(BoonId.PhantomCounter, Rarity.Rare, "残影追猎", "Phantom Counter",
			"极限闪避后 4 秒内攻击伤害 +55%，暴击率 +45%。", "After Perfect Dodge (4s): +55% dmg, +45% Crit.", "残影", "Phantom"),
		new BoonDefinition(BoonId.SwiftBlade, Rarity.Rare, "切刃绝影", "Swift Arsenal",
			"按 Tab 切换武器后 5 秒内伤害 +35%，削韧 +60%。", "After Weapon Swap (5s): +35% dmg, +60% Poise.", "切刃", "Swift"),
		new BoonDefinition(BoonId.ComboFury, Rarity.Rare, "无双战意", "Combo Fury",
			"20 连击以上增伤 +28%，35 连击以上每 2 秒回血 2%。", "20+ Combo: +28% dmg; 35+ Combo: regen 2% HP/2s.", "战意", "Fury"),
		new BoonDefinition(BoonId.QuickArts, Rarity.Legendary, "疾风秘术", "Quick Arts",
			"全部技能冷却缩短 25%，释放任意技能回复 15 SP。", "-25% all Skill Cooldowns, +15 SP on skill cast.", "秘术", "Haste"),
		new BoonDefinition(BoonId.ThunderCrit, Rarity.Legendary, "天雷引", "Stormcaller",
			"重击或技能命中触发落雷，追加 35% 雷电伤害（0.6s 冷却）。", "Heavy/Skill hits call lightning for +35% bonus dmg.", "天雷", "Storm"),
		new BoonDefinition(BoonId.Executioner, Rarity.Legendary, "绝命处决", "Executioner",
			"对生命低于 40% 的敌人与 Boss 造成 +45% 处决伤害。", "+45% Execution damage vs foes below 40% HP.", "处决", "Exec")
	};

	private static bool initialized;

	private static bool enabled = true;

	private static readonly int[] stacks = new int[BoonCount];

	private static readonly List<BoonId> activeOrder = new List<BoonId>(12);

	private static readonly BoonId[] currentChoices = new BoonId[3];

	private static int currentChoiceCount;

	private static bool isDraftOpen;

	private static float lastThunderAt = -10f;

	private static float lastCrimsonSiphonAt = -10f;

	private static float lastSoulOverdriveAt = -10f;

	private static float lastStormNovaAt = -10f;

	private static float comboRegenTimer;

	private static string lastRunBoonsSummaryZh = string.Empty;

	private static string lastRunBoonsSummaryEn = string.Empty;

	private static int lastRunTotalStacks;

	private static RogueliteBoonsRunner runner;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void ResetStaticState()
	{
		initialized = false;
		enabled = true;
		for (int i = 0; i < BoonCount; i++)
		{
			stacks[i] = 0;
		}
		activeOrder.Clear();
		currentChoiceCount = 0;
		isDraftOpen = false;
		lastThunderAt = -10f;
		lastCrimsonSiphonAt = -10f;
		lastSoulOverdriveAt = -10f;
		lastStormNovaAt = -10f;
		comboRegenTimer = 0f;
		lastRunBoonsSummaryZh = string.Empty;
		lastRunBoonsSummaryEn = string.Empty;
		lastRunTotalStacks = 0;
		runner = null;
	}

	public static bool Enabled
	{
		get
		{
			EnsureInitialized();
			return enabled;
		}
		set
		{
			EnsureInitialized();
			if (enabled == value)
			{
				return;
			}
			enabled = value;
			PlayerPrefs.SetInt(PrefKey, enabled ? 1 : 0);
			PlayerPrefs.Save();
		}
	}

	public static bool IsDraftOpen
	{
		get { return isDraftOpen; }
	}

	public static int TotalActiveStacks
	{
		get
		{
			int sum = 0;
			for (int i = 0; i < BoonCount; i++)
			{
				sum += stacks[i];
			}
			return sum;
		}
	}

	public static int LastRunTotalStacks
	{
		get { return lastRunTotalStacks; }
	}

	public static string GetLastRunSummary(int language)
	{
		return (language == 1) ? lastRunBoonsSummaryZh : lastRunBoonsSummaryEn;
	}

	private static void EnsureInitialized()
	{
		if (initialized)
		{
			return;
		}
		initialized = true;
		enabled = PlayerPrefs.GetInt(PrefKey, 1) != 0;
	}

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
	private static void AutoInitialize()
	{
		EnsureInitialized();
		EnsureRunner();
	}

	private static void EnsureRunner()
	{
		if (runner != null)
		{
			return;
		}
		GameObject go = new GameObject("__RogueliteBoons");
		Object.DontDestroyOnLoad(go);
		runner = go.AddComponent<RogueliteBoonsRunner>();
	}

	public static void Toggle()
	{
		Enabled = !Enabled;
	}

	public static string GetToggleLabel(int language, bool compact = false)
	{
		if (language == 1)
		{
			if (compact)
			{
				return Enabled ? "赐福:开" : "赐福:关";
			}
			return Enabled ? "战魂赐福：开" : "战魂赐福：关";
		}
		if (compact)
		{
			return Enabled ? "Boon:ON" : "Boon:OFF";
		}
		return Enabled ? "Soul Boons: ON" : "Soul Boons: OFF";
	}

	public static BoonDefinition GetDefinition(BoonId id)
	{
		return Catalog[(int)id];
	}

	public static DuoDefinition GetDuoDefinition(DuoId id)
	{
		return DuoCatalog[(int)id];
	}

	public static bool HasDuo(DuoId id)
	{
		DuoDefinition d = DuoCatalog[(int)id];
		return stacks[(int)d.boonA] > 0 && stacks[(int)d.boonB] > 0;
	}

	public static int ActiveDuoCount
	{
		get
		{
			int c = 0;
			for (int i = 0; i < DuoCount; i++)
			{
				if (HasDuo((DuoId)i))
				{
					c++;
				}
			}
			return c;
		}
	}

	public static int GetStacks(BoonId id)
	{
		int idx = (int)id;
		return (idx >= 0 && idx < BoonCount) ? stacks[idx] : 0;
	}

	/// <summary>演武场自由构筑专用：一键开关任意单项战魂赐福（0 ↔ 1 层），即时激活/关闭对应的双重神力联动。</summary>
	public static void ToggleBoonForSandbox(BoonId id)
	{
		int idx = (int)id;
		if (idx < 0 || idx >= BoonCount)
		{
			return;
		}
		if (stacks[idx] > 0)
		{
			stacks[idx] = 0;
			activeOrder.Remove(id);
		}
		else
		{
			GrantBoon(id);
		}
	}

	public static void ResetRun()
	{
		for (int i = 0; i < BoonCount; i++)
		{
			stacks[i] = 0;
		}
		activeOrder.Clear();
		currentChoiceCount = 0;
		isDraftOpen = false;
		lastThunderAt = -10f;
		lastCrimsonSiphonAt = -10f;
		lastSoulOverdriveAt = -10f;
		lastStormNovaAt = -10f;
		comboRegenTimer = 0f;
	}

	public static void SnapshotRunForResult()
	{
		lastRunTotalStacks = TotalActiveStacks;
		if (activeOrder.Count == 0)
		{
			lastRunBoonsSummaryZh = string.Empty;
			lastRunBoonsSummaryEn = string.Empty;
			return;
		}
		System.Text.StringBuilder sbZh = new System.Text.StringBuilder();
		System.Text.StringBuilder sbEn = new System.Text.StringBuilder();
		for (int i = 0; i < activeOrder.Count; i++)
		{
			BoonId id = activeOrder[i];
			BoonDefinition def = Catalog[(int)id];
			int st = stacks[(int)id];
			if (i > 0)
			{
				sbZh.Append(" · ");
				sbEn.Append(" · ");
			}
			sbZh.Append(def.shortTagZh);
			sbEn.Append(def.shortTagEn);
			if (st > 1)
			{
				sbZh.Append("x").Append(st);
				sbEn.Append("x").Append(st);
			}
		}
		for (int d = 0; d < DuoCount; d++)
		{
			if (HasDuo((DuoId)d))
			{
				DuoDefinition duo = DuoCatalog[d];
				sbZh.Append(" [双重:").Append(duo.nameZh).Append("]");
				sbEn.Append(" [Duo:").Append(duo.nameEn).Append("]");
			}
		}
		lastRunBoonsSummaryZh = sbZh.ToString();
		lastRunBoonsSummaryEn = sbEn.ToString();
	}

	/// <summary>
	/// 抽取不重复的 3 张候选战魂赐福（纯逻辑，便于 EditMode 单元测试）。
	/// </summary>
	public static int DrawDraftChoices(BoonId[] buffer)
	{
		if (buffer == null || buffer.Length == 0)
		{
			return 0;
		}
		List<BoonId> pool = new List<BoonId>(BoonCount);
		for (int i = 0; i < BoonCount; i++)
		{
			if (stacks[i] < MaxStacksPerBoon)
			{
				pool.Add((BoonId)i);
			}
		}
		int drawCount = Mathf.Min(buffer.Length, pool.Count);
		for (int i = 0; i < drawCount; i++)
		{
			int pickIdx = Random.Range(0, pool.Count);
			buffer[i] = pool[pickIdx];
			pool.RemoveAt(pickIdx);
		}
		return drawCount;
	}

	/// <summary>
	/// 弹出三选一战魂赐福界面并暂停战斗时间。
	/// </summary>
	public static bool TryOpenDraft()
	{
		EnsureInitialized();
		if (!enabled || isDraftOpen)
		{
			return false;
		}
		EnsureRunner();
		currentChoiceCount = DrawDraftChoices(currentChoices);
		if (currentChoiceCount <= 0)
		{
			return false;
		}
		isDraftOpen = true;
		Time.timeScale = 0f;
		CombatEvents.RaiseBoonDraftOpened();
		return true;
	}

	public static void GrantBoon(BoonId id)
	{
		int idx = (int)id;
		if (idx < 0 || idx >= BoonCount)
		{
			return;
		}
		if (stacks[idx] == 0)
		{
			activeOrder.Add(id);
		}
		stacks[idx] = Mathf.Min(MaxStacksPerBoon, stacks[idx] + 1);
	}

	public static void SelectChoice(int choiceIndex)
	{
		if (!isDraftOpen || choiceIndex < 0 || choiceIndex >= currentChoiceCount)
		{
			return;
		}
		BoonId chosen = currentChoices[choiceIndex];
		bool[] hadDuoBefore = new bool[DuoCount];
		for (int d = 0; d < DuoCount; d++)
		{
			hadDuoBefore[d] = HasDuo((DuoId)d);
		}
		GrantBoon(chosen);
		isDraftOpen = false;
		Time.timeScale = 1f;

		// 立即生效型赐福同步通知主角
		GameObject playerObj = GameObject.FindWithTag("Player");
		if (playerObj != null)
		{
			Cha_Control hero = playerObj.GetComponent<Cha_Control>();
			if (hero != null)
			{
				hero.ApplyBoonImmediateEffect(chosen);
			}
		}

		int lang = PlayerPrefs.GetInt("language", 1);
		int unlockedDuo = -1;
		for (int d = 0; d < DuoCount; d++)
		{
			if (!hadDuoBefore[d] && HasDuo((DuoId)d))
			{
				unlockedDuo = d;
				break;
			}
		}

		if (unlockedDuo >= 0)
		{
			DuoDefinition duo = DuoCatalog[unlockedDuo];
			CombatEvents.RaiseDuoUnlocked((DuoId)unlockedDuo);
			CombatEnhancements.ShowToast(
				((lang == 1) ? "双重神力觉醒：" : "DUO SYNERGY UNLOCKED: ") + ((lang == 1) ? (duo.nameZh + "！") : (duo.nameEn + "!")),
				new Color(1.0f, 0.84f, 0.28f, 1f),
				2.6f
			);
		}
		else
		{
			BoonDefinition def = Catalog[(int)chosen];
			CombatEvents.RaiseBoonSelected(def.rarity);
			CombatEnhancements.ShowToast(
				((lang == 1) ? "获得战魂赐福：" : "Boon Acquired: ") + ((lang == 1) ? def.nameZh : def.nameEn),
				GetRarityColor(def.rarity),
				1.8f
			);
		}
	}

	public static void DismissDraft()
	{
		if (!isDraftOpen)
		{
			return;
		}
		isDraftOpen = false;
		Time.timeScale = 1f;
	}

	// ---- 数值倍率查询（全战斗系统统一调用） ----

	public static float GetOutgoingDamageMultiplier(bool targetBelow40Pct, bool targetIsBrokenBoss, int comboCount, bool perfectDodgeBuff, bool swiftSwapBuff)
	{
		float mul = 1f;
		int titan = stacks[(int)BoonId.TitanStrength];
		if (titan > 0) mul += 0.22f * titan;

		int phantom = stacks[(int)BoonId.PhantomCounter];
		if (phantom > 0 && perfectDodgeBuff) mul += 0.55f * phantom;

		int swift = stacks[(int)BoonId.SwiftBlade];
		if (swift > 0 && swiftSwapBuff) mul += 0.35f * swift;

		int fury = stacks[(int)BoonId.ComboFury];
		if (fury > 0 && comboCount >= 20) mul += 0.28f * fury;

		int crush = stacks[(int)BoonId.PoiseCrusher];
		if (crush > 0 && targetIsBrokenBoss) mul += 0.25f * crush;

		int exec = stacks[(int)BoonId.Executioner];
		if (exec > 0 && targetBelow40Pct) mul += 0.45f * exec;

		if (comboCount >= 25 && HasDuo(DuoId.CrimsonRampage))
		{
			mul += 0.20f;
		}

		return mul;
	}

	public static int GetBonusCritChance(bool perfectDodgeBuff)
	{
		int crit = stacks[(int)BoonId.TitanStrength] * 12;
		if (perfectDodgeBuff)
		{
			crit += stacks[(int)BoonId.PhantomCounter] * 45;
		}
		return crit;
	}

	public static float GetPoiseDamageMultiplier(bool swiftSwapBuff)
	{
		float mul = 1f + stacks[(int)BoonId.PoiseCrusher] * 0.45f;
		if (swiftSwapBuff)
		{
			mul += stacks[(int)BoonId.SwiftBlade] * 0.60f;
		}
		return mul;
	}

	public static float GetCooldownSpeedMultiplier()
	{
		int q = stacks[(int)BoonId.QuickArts];
		return (q > 0) ? (1f + 0.333f * q) : 1f;
	}

	public static float GetSkillCastSpRefund()
	{
		return stacks[(int)BoonId.QuickArts] * 15f;
	}

	public static float GetDamageTakenMultiplier()
	{
		int iron = stacks[(int)BoonId.IronWill];
		if (iron <= 0) return 1f;
		return Mathf.Max(0.45f, 1f - 0.22f * iron);
	}

	public static float GetDodgeSpMultiplier()
	{
		return (stacks[(int)BoonId.WindStep] > 0) ? 0.5f : 1f;
	}

	public static float GetPerfectDodgeCooldownMultiplier()
	{
		int w = stacks[(int)BoonId.WindStep];
		return (w > 0) ? Mathf.Max(0.4f, 1f - 0.35f * w) : 1f;
	}

	public static float GetSoulGainMultiplier()
	{
		return 1f + stacks[(int)BoonId.SoulHarvest] * 0.5f;
	}

	public static float GetPerfectDodgeBonusSoul()
	{
		return stacks[(int)BoonId.SoulHarvest] * 0.5f;
	}

	public static float GetKillHealRatio(bool isBoss)
	{
		int b = stacks[(int)BoonId.Bloodlust];
		if (b <= 0) return 0f;
		return (isBoss ? 0.12f : 0.03f) * b;
	}

	/// <summary>
	/// 检测天雷引赐福：重击/技能命中时触发 0.6s 冷却的追加雷击伤害。
	/// </summary>
	public static int TryTriggerThunderBonusDamage(int baseDamage, bool isHeavyOrSkill)
	{
		int t = stacks[(int)BoonId.ThunderCrit];
		if (t <= 0 || !isHeavyOrSkill || baseDamage <= 0)
		{
			return 0;
		}
		float now = Time.unscaledTime;
		if (now - lastThunderAt < 0.6f)
		{
			return 0;
		}
		lastThunderAt = now;
		return Mathf.Max(2, Mathf.RoundToInt(baseDamage * 0.35f * t));
	}

	/// <summary>双重神力「天雷切刃」：按 Tab 换武触发 360° 落雷冲击波并大幅削韧。</summary>
	public static void TriggerWeaponSwapDuo(Cha_Control hero, int baseAtk)
	{
		if (hero == null || !HasDuo(DuoId.StormArsenal))
		{
			return;
		}
		float now = Time.unscaledTime;
		if (now - lastStormNovaAt < 2.2f)
		{
			return;
		}
		lastStormNovaAt = now;
		Vector3 center = hero.transform.position;
		CombatEvents.RaiseDuoTriggered(DuoId.StormArsenal);
		CombatTelegraphAndFlash.SpawnPulseRing(center, 0.88f, new Color(0.76f, 0.56f, 1.0f, 0.95f), 0.38f);
		int dmg = Mathf.Max(18, Mathf.RoundToInt(baseAtk * 2.2f));
		int hits = CombatEnhancements.DealDuoAoE(center, 0.88f, dmg, 24f);
		if (hits > 0)
		{
			CombatEnhancements.TriggerHitstop(0.042f);
		}
		int lang = PlayerPrefs.GetInt("language", 1);
		CombatEnhancements.ShowToast(
			(lang == 1) ? "双重神力 · 天雷切刃！" : "DUO SYNERGY · STORM ARSENAL!",
			new Color(0.84f, 0.68f, 1.0f, 1f),
			1.5f
		);
	}

	/// <summary>双重神力「残影崩山」：触发极限闪避时直接震碎 Boss 24% 架势槽。</summary>
	public static void TriggerPerfectDodgeDuo(Cha_Control hero)
	{
		if (!HasDuo(DuoId.PhantomShatter))
		{
			return;
		}
		if (CombatEnhancements.ShatterActiveBossPoise(0.24f))
		{
			CombatEvents.RaiseDuoTriggered(DuoId.PhantomShatter);
			int lang = PlayerPrefs.GetInt("language", 1);
			CombatEnhancements.ShowToast(
				(lang == 1) ? "双重神力 · 残影崩山！" : "DUO SYNERGY · PHANTOM SHATTER!",
				new Color(1.0f, 0.86f, 0.28f, 1f),
				1.6f
			);
		}
	}

	/// <summary>双重神力「血怒无双」：25 连击以上攻击命中持续回复生命与 SP（0.5s 冷却）。</summary>
	public static void TryTriggerCrimsonRampageHit(Cha_Control hero, int comboCount)
	{
		if (hero == null || comboCount < 25 || !HasDuo(DuoId.CrimsonRampage))
		{
			return;
		}
		float now = Time.unscaledTime;
		if (now - lastCrimsonSiphonAt < 0.5f)
		{
			return;
		}
		lastCrimsonSiphonAt = now;
		CombatEvents.RaiseDuoTriggered(DuoId.CrimsonRampage);
		hero.HealPercent(0.018f);
		hero.Spcharge(7f);
	}

	/// <summary>双重神力「聚魂极意」：释放技能返还 +1 魂石并爆发苍蓝魂能波（6s 冷却）。</summary>
	public static void TriggerSkillCastDuo(Cha_Control hero, UI_Ingame ui, int baseAtk)
	{
		if (hero == null || !HasDuo(DuoId.SoulOverdrive))
		{
			return;
		}
		float now = Time.unscaledTime;
		if (now - lastSoulOverdriveAt < 6.0f)
		{
			return;
		}
		lastSoulOverdriveAt = now;
		if (ui != null)
		{
			ui.GainSoul(1.0f);
		}
		Vector3 center = hero.transform.position;
		CombatEvents.RaiseDuoTriggered(DuoId.SoulOverdrive);
		CombatTelegraphAndFlash.SpawnPulseRing(center, 0.76f, new Color(0.32f, 0.88f, 1.0f, 0.92f), 0.36f);
		CombatEnhancements.DealDuoAoE(center, 0.76f, Mathf.Max(12, Mathf.RoundToInt(baseAtk * 1.35f)), 12f);
		int lang = PlayerPrefs.GetInt("language", 1);
		CombatEnhancements.ShowToast(
			(lang == 1) ? "双重神力 · 聚魂极意 (+1魂石)" : "DUO SYNERGY · SOUL OVERDRIVE (+1 Soul)",
			new Color(0.42f, 0.92f, 1.0f, 1f),
			1.5f
		);
	}

	public static Color GetRarityColor(Rarity rarity)
	{
		switch (rarity)
		{
			case Rarity.Legendary: return new Color(1.00f, 0.78f, 0.24f, 1f);
			case Rarity.Rare:      return new Color(0.74f, 0.48f, 1.00f, 1f);
			default:               return new Color(0.38f, 0.86f, 0.96f, 1f);
		}
	}

	private static string GetRarityLabel(Rarity rarity, int language)
	{
		if (language == 1)
		{
			switch (rarity)
			{
				case Rarity.Legendary: return "传说战魂";
				case Rarity.Rare:      return "稀有战魂";
				default:               return "精锐战魂";
			}
		}
		switch (rarity)
		{
			case Rarity.Legendary: return "LEGENDARY";
			case Rarity.Rare:      return "RARE";
			default:               return "COMMON";
		}
	}

	private class RogueliteBoonsRunner : MonoBehaviour
	{
		private Texture2D whiteTex;

		private Texture2D[] boonIcons;

		private GUIStyle titleStyle;

		private GUIStyle cardNameStyle;

		private GUIStyle cardRarityStyle;

		private GUIStyle cardDescStyle;

		private GUIStyle pillStyle;

		private int cachedH = -1;

		private Font cachedFont;

		private bool inStageScene;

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
			if (scene.name == "Stage")
			{
				inStageScene = true;
				ResetRun();
			}
			else
			{
				inStageScene = false;
				if (isDraftOpen)
				{
					isDraftOpen = false;
					Time.timeScale = 1f;
				}
			}
		}

		private void Update()
		{
			if (!inStageScene)
			{
				return;
			}
			if (isDraftOpen)
			{
				// 快捷键 1/2/3 点选三张战魂赐福卡
				if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1))
				{
					SelectChoice(0);
				}
				else if (currentChoiceCount >= 2 && (Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2)))
				{
					SelectChoice(1);
				}
				else if (currentChoiceCount >= 3 && (Input.GetKeyDown(KeyCode.Alpha3) || Input.GetKeyDown(KeyCode.Keypad3)))
				{
					SelectChoice(2);
				}
				return;
			}

			// 无双战意（ComboFury）：35 连击以上每 2 秒自动回血
			int fury = stacks[(int)BoonId.ComboFury];
			if (fury > 0 && Time.timeScale > 0.01f && CombatEnhancements.ComboCount >= 35)
			{
				comboRegenTimer += Time.deltaTime;
				if (comboRegenTimer >= 2.0f)
				{
					comboRegenTimer = 0f;
					GameObject playerObj = GameObject.FindWithTag("Player");
					if (playerObj != null)
					{
						Cha_Control hero = playerObj.GetComponent<Cha_Control>();
						if (hero != null)
						{
							hero.HealPercent(0.02f * fury);
						}
					}
				}
			}
		}

		private void OnGUI()
		{
			if (!inStageScene)
			{
				return;
			}
			EnsureResources();
			int lang = PlayerPrefs.GetInt("language", 1);

			if (isDraftOpen)
			{
				DrawDraftOverlay(lang);
				return;
			}

			if (Event.current.type == EventType.Repaint && activeOrder.Count > 0 && Time.timeScale > 0.001f)
			{
				DrawActiveBoonPills(lang);
			}
		}

		private void DrawDraftOverlay(int lang)
		{
			GUI.depth = -25;
			GUI.matrix = Matrix4x4.identity;
			float w = Screen.width;
			float h = Screen.height;

			GUI.color = new Color(0.02f, 0.03f, 0.06f, 0.82f);
			GUI.DrawTexture(new Rect(0f, 0f, w, h), whiteTex);

			string header = (lang == 1) ? "战魂赐福 · 选择一项本局强化（点击卡片或按 1 / 2 / 3）" : "SOUL BOONS · Choose 1 Upgrade (Click or Press 1 / 2 / 3)";
			GUI.color = new Color(1.0f, 0.90f, 0.52f, 1f);
			GUI.Label(new Rect(0f, h * 0.08f, w, h * 0.08f), header, titleStyle);

			float cardW = Mathf.Clamp(w * 0.245f, 210f, 440f);
			float cardH = Mathf.Clamp(h * 0.62f, 290f, 580f);
			float gap = Mathf.Clamp(w * 0.028f, 18f, 48f);
			float totalW = cardW * currentChoiceCount + gap * (currentChoiceCount - 1);
			float startX = (w - totalW) * 0.5f;
			float cardY = h * 0.19f;

			for (int i = 0; i < currentChoiceCount; i++)
			{
				BoonId id = currentChoices[i];
				BoonDefinition def = Catalog[(int)id];
				Color rarityCol = GetRarityColor(def.rarity);
				Rect cardRect = new Rect(startX + i * (cardW + gap), cardY, cardW, cardH);

				bool hovered = cardRect.Contains(Event.current.mousePosition);
				GUI.color = hovered ? new Color(0.14f, 0.15f, 0.22f, 0.97f) : new Color(0.07f, 0.08f, 0.13f, 0.95f);
				GUI.DrawTexture(cardRect, whiteTex);

				// 顶部柔和稀有度光晕底带
				GUI.color = new Color(rarityCol.r, rarityCol.g, rarityCol.b, hovered ? 0.16f : 0.09f);
				GUI.DrawTexture(new Rect(cardRect.x + 2f, cardRect.y + 2f, cardRect.width - 4f, cardRect.height * 0.44f), whiteTex);

				// 双层鎏金稀有度边框
				float border = hovered ? 3f : 2f;
				GUI.color = rarityCol;
				GUI.DrawTexture(new Rect(cardRect.x, cardRect.y, cardRect.width, border), whiteTex);
				GUI.DrawTexture(new Rect(cardRect.x, cardRect.yMax - border, cardRect.width, border), whiteTex);
				GUI.DrawTexture(new Rect(cardRect.x, cardRect.y, border, cardRect.height), whiteTex);
				GUI.DrawTexture(new Rect(cardRect.xMax - border, cardRect.y, border, cardRect.height), whiteTex);

				string rarityText = "[" + (i + 1) + "] " + GetRarityLabel(def.rarity, lang);
				int curStack = stacks[(int)id];
				if (curStack > 0)
				{
					rarityText += "  Lv." + (curStack + 1);
				}
				GUI.color = rarityCol;
				GUI.Label(new Rect(cardRect.x + 12f, cardRect.y + cardRect.height * 0.03f, cardRect.width - 24f, cardRect.height * 0.09f), rarityText, cardRarityStyle);

				// 居中展示专属手绘战魂鎏金徽章
				Texture2D emblem = GetBoonIcon(id);
				if (emblem != null)
				{
					float iconSize = Mathf.Min(cardRect.width * 0.48f, cardRect.height * 0.34f);
					float iconX = cardRect.x + (cardRect.width - iconSize) * 0.5f;
					float iconY = cardRect.y + cardRect.height * 0.13f;
					GUI.color = Color.white;
					GUI.DrawTexture(new Rect(iconX, iconY, iconSize, iconSize), emblem, ScaleMode.ScaleToFit, true);
				}

				GUI.color = Color.white;
				GUI.Label(new Rect(cardRect.x + 14f, cardRect.y + cardRect.height * 0.49f, cardRect.width - 28f, cardRect.height * 0.13f),
					(lang == 1) ? def.nameZh : def.nameEn, cardNameStyle);

				// 细分隔金线
				GUI.color = new Color(rarityCol.r, rarityCol.g, rarityCol.b, 0.45f);
				GUI.DrawTexture(new Rect(cardRect.x + cardRect.width * 0.16f, cardRect.y + cardRect.height * 0.625f, cardRect.width * 0.68f, 1.5f), whiteTex);

				GUI.color = new Color(0.91f, 0.93f, 0.97f, 0.96f);
				GUI.Label(new Rect(cardRect.x + 18f, cardRect.y + cardRect.height * 0.65f, cardRect.width - 36f, cardRect.height * 0.30f),
					(lang == 1) ? def.descZh : def.descEn, cardDescStyle);

				GUI.color = new Color(1f, 1f, 1f, 0f);
				if (GUI.Button(cardRect, string.Empty))
				{
					SelectChoice(i);
					break;
				}
			}
			GUI.color = Color.white;
		}

		private Texture2D GetBoonIcon(BoonId id)
		{
			if (boonIcons == null)
			{
				boonIcons = new Texture2D[BoonCount];
			}
			int idx = (int)id;
			if (idx < 0 || idx >= BoonCount)
			{
				return null;
			}
			if (boonIcons[idx] == null)
			{
				boonIcons[idx] = Resources.Load<Texture2D>("Boons/boon_" + idx);
			}
			return boonIcons[idx];
		}

		private void DrawActiveBoonPills(int lang)
		{
			GUI.depth = 16;
			GUI.matrix = Matrix4x4.identity;
			float h = Screen.height;
			float padX = Mathf.Max(7f, h * 0.009f);
			float pillH = Mathf.Clamp(h * 0.032f, 24f, 44f);
			float iconSz = pillH - 4f;
			float x = Mathf.Clamp(Screen.width * 0.012f, 12f, 28f);
			float y = Mathf.Clamp(h * 0.175f, 110f, 240f);
			int maxShow = Mathf.Min(activeOrder.Count, 8);
			for (int i = 0; i < maxShow; i++)
			{
				BoonId id = activeOrder[i];
				BoonDefinition def = Catalog[(int)id];
				int st = stacks[(int)id];
				Texture2D icon = GetBoonIcon(id);
				string txt = ((lang == 1) ? def.shortTagZh : def.shortTagEn) + ((st > 1) ? ("x" + st) : string.Empty);
				Vector2 sz = pillStyle.CalcSize(new GUIContent(txt));
				float iconGap = (icon != null) ? (iconSz + 4f) : 0f;
				Rect r = new Rect(x, y, iconGap + sz.x + padX * 1.8f, pillH);
				Color col = GetRarityColor(def.rarity);
				GUI.color = new Color(0.05f, 0.06f, 0.10f, 0.78f);
				GUI.DrawTexture(r, whiteTex);
				GUI.color = col;
				GUI.DrawTexture(new Rect(r.x, r.y, 3f, r.height), whiteTex);
				if (icon != null)
				{
					GUI.color = Color.white;
					GUI.DrawTexture(new Rect(r.x + 5f, r.y + 2f, iconSz, iconSz), icon, ScaleMode.ScaleToFit, true);
				}
				GUI.color = col;
				GUI.Label(new Rect(r.x + 5f + iconGap + 2f, r.y, sz.x, r.height), txt, pillStyle);
				x += r.width + 6f;
				if (x > Screen.width * 0.36f)
				{
					x = Mathf.Clamp(Screen.width * 0.012f, 12f, 28f);
					y += pillH + 5f;
				}
			}

			// 展示已觉醒的双重神力（金色光边标签）
			if (ActiveDuoCount > 0)
			{
				x = Mathf.Clamp(Screen.width * 0.012f, 12f, 28f);
				y += pillH + 5f;
				Color duoGold = new Color(1.0f, 0.84f, 0.28f, 1f);
				for (int d = 0; d < DuoCount; d++)
				{
					if (!HasDuo((DuoId)d))
					{
						continue;
					}
					DuoDefinition duo = DuoCatalog[d];
					string dTxt = ((lang == 1) ? "双重·" : "DUO ") + ((lang == 1) ? duo.nameZh : duo.nameEn);
					Vector2 dsz = pillStyle.CalcSize(new GUIContent(dTxt));
					Rect dr = new Rect(x, y, dsz.x + padX * 2f, pillH * 0.86f);
					GUI.color = new Color(0.14f, 0.08f, 0.22f, 0.86f);
					GUI.DrawTexture(dr, whiteTex);
					GUI.color = duoGold;
					GUI.DrawTexture(new Rect(dr.x, dr.y, dr.width, 1.5f), whiteTex);
					GUI.DrawTexture(new Rect(dr.x, dr.yMax - 1.5f, dr.width, 1.5f), whiteTex);
					GUI.DrawTexture(new Rect(dr.x, dr.y, 3f, dr.height), whiteTex);
					GUI.Label(new Rect(dr.x + padX, dr.y, dsz.x, dr.height), dTxt, pillStyle);
					x += dr.width + 6f;
				}
			}
			GUI.color = Color.white;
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
			if (titleStyle != null && cachedH == Screen.height && cachedFont == uiFont)
			{
				return;
			}
			cachedH = Screen.height;
			cachedFont = uiFont;

			titleStyle = new GUIStyle(GUI.skin.label);
			titleStyle.alignment = TextAnchor.MiddleCenter;
			titleStyle.fontStyle = FontStyle.Bold;
			titleStyle.fontSize = Mathf.Clamp(Mathf.RoundToInt(Screen.height * 0.028f), 18, 44);
			titleStyle.normal.textColor = Color.white;
			if (uiFont != null) titleStyle.font = uiFont;

			cardNameStyle = new GUIStyle(titleStyle);
			cardNameStyle.fontSize = Mathf.Clamp(Mathf.RoundToInt(Screen.height * 0.026f), 17, 42);

			cardRarityStyle = new GUIStyle(titleStyle);
			cardRarityStyle.fontSize = Mathf.Clamp(Mathf.RoundToInt(Screen.height * 0.017f), 13, 28);

			cardDescStyle = new GUIStyle(titleStyle);
			cardDescStyle.fontStyle = FontStyle.Normal;
			cardDescStyle.wordWrap = true;
			cardDescStyle.alignment = TextAnchor.UpperCenter;
			cardDescStyle.fontSize = Mathf.Clamp(Mathf.RoundToInt(Screen.height * 0.019f), 14, 30);

			pillStyle = new GUIStyle(titleStyle);
			pillStyle.alignment = TextAnchor.MiddleLeft;
			pillStyle.fontSize = Mathf.Clamp(Mathf.RoundToInt(Screen.height * 0.015f), 11, 24);
		}
	}
}
