using UnityEngine;

/// <summary>
/// 单机重制平衡系统总控（默认开启，可在设置中随时切换回“原版经典数值”）。
/// 1. 移除手游版现实等待冷却（副将战后自动满状态回复，无需等待数小时现实时间）；
/// 2. 通过三星通关、首次击杀 Boss 关卡、无尽封印之洞每 5 波与成就结算自然产出曲玉和强化石，无需依赖离线商城白嫖；
/// 3. 柔化铁匠铺强化随机下限（杜绝高阶强化石砸出 +0 白板）并降低强化重置与背包扩容的曲玉门槛。
/// </summary>
public static class SinglePlayerBalance
{
	private const string PrefKey = "remaster_sp_balance";

	private static bool initialized;

	private static bool enabled = true;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void ResetStaticState()
	{
		initialized = false;
		enabled = true;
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

	private static void EnsureInitialized()
	{
		if (initialized)
		{
			return;
		}
		initialized = true;
		enabled = PlayerPrefs.GetInt(PrefKey, 1) != 0;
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
				return Enabled ? "平衡:重制" : "平衡:原版";
			}
			return Enabled ? "单机平衡：重制" : "单机平衡：原版";
		}
		if (compact)
		{
			return Enabled ? "Bal:New" : "Bal:Old";
		}
		return Enabled ? "Balance: Remaster" : "Balance: Classic";
	}

	/// <summary>
	/// 按关卡索引计算对应阶数的强化石（0~4 阶，覆盖 1~90 关成长曲线）。
	/// </summary>
	public static int GetScaledGemTier(int stageIndex)
	{
		if (stageIndex < 15) return 0;
		if (stageIndex < 35) return 1;
		if (stageIndex < 55) return 2;
		if (stageIndex < 75) return 3;
		return 4;
	}

	/// <summary>
	/// 计算常规关卡胜利后的单机里程碑曲玉与强化石奖励（纯计算，便于 EditMode 单元测试）。
	/// </summary>
	public static void ComputeStageClearMilestones(
		int stageIndex,
		int playKind,
		int previousGradeCode,
		int mergedGradeCode,
		int newlyEarnedStars,
		bool shuraActive,
		out int bonusJade,
		out int bonusGemTier,
		out int bonusGemCount)
	{
		bonusJade = 0;
		bonusGemTier = GetScaledGemTier(stageIndex);
		bonusGemCount = 0;

		if (shuraActive)
		{
			bonusJade += 3;
			if (Enabled)
			{
				bonusGemCount += 1;
			}
		}

		if (!Enabled)
		{
			return;
		}

		// 每首次点亮一颗关卡评价星奖励 2 曲玉
		if (newlyEarnedStars > 0)
		{
			bonusJade += newlyEarnedStars * 2;
		}

		// 首次达成三星完美通关（111）额外赠送 5 曲玉 + 1 颗对应阶强化石
		if (mergedGradeCode == 111 && previousGradeCode != 111)
		{
			bonusJade += 5;
			bonusGemCount += 1;
		}

		// 敌将讨伐关（playKind == 5）胜利固定产出曲玉，首通翻倍
		if (playKind == 5)
		{
			bonusJade += (previousGradeCode == 0) ? 6 : 3;
		}
	}

	/// <summary>
	/// 向存档发放强化石库存奖励。
	/// </summary>
	public static void GrantUpgradeGems(int gemTier, int count)
	{
		if (count <= 0)
		{
			return;
		}
		int tier = Mathf.Clamp(gemTier, 0, 4);
		int[] gems = PlayerPrefsX.GetIntArray(SaveKeys.GemCounts);
		if (gems == null || gems.Length < 5)
		{
			gems = new int[5];
		}
		gems[tier] += count;
		PlayerPrefsX.SetIntArray(SaveKeys.GemCounts, gems);
	}

	/// <summary>
	/// 无尽模式（封印之洞）每清除 5 波发放一次曲玉与强化石阶段奖励。
	/// </summary>
	public static bool TryGrantCaveWaveMilestone(int clearedWave, out int grantedJade, out int grantedGemTier)
	{
		grantedJade = 0;
		grantedGemTier = 0;
		if (!Enabled || clearedWave <= 0 || clearedWave % 5 != 0)
		{
			return false;
		}
		grantedJade = 3 + Mathf.Min(clearedWave / 10, 5);
		grantedGemTier = Mathf.Clamp(clearedWave / 10, 0, 4);
		Crypto.Property_change(grantedJade, true);
		GrantUpgradeGems(grantedGemTier, 1);
		return true;
	}

	/// <summary>
	/// 计算成就领奖在单机重制模式下的金币与曲玉加成。
	/// </summary>
	public static void ComputeAchievementRewards(int rewardKind, int baseAmount, out int finalCoin, out int finalJade)
	{
		finalCoin = 0;
		finalJade = 0;
		if (rewardKind == 1)
		{
			if (Enabled)
			{
				finalCoin = Mathf.RoundToInt(baseAmount * 1.5f);
				finalJade = 1;
			}
			else
			{
				finalCoin = baseAmount;
			}
		}
		else if (rewardKind == 2)
		{
			finalJade = Enabled ? Mathf.Max(baseAmount * 2, baseAmount + 2) : baseAmount;
		}
	}

	/// <summary>
	/// 铁匠铺单次敲锤蓄力随机推进区间：单机重制模式抬高保底避免白板，原版模式维持 6~32。
	/// </summary>
	public static int RollForgeHammerProgress()
	{
		if (Enabled)
		{
			return Random.Range(16, 38);
		}
		return Random.Range(6, 32);
	}

	/// <summary>
	/// 铁匠铺单次强化最终攻击增幅保底：单机重制模式至少 +1，不浪费强化次数与宝石。
	/// </summary>
	public static int ClampForgePlusFactor(int rawPlusFactor)
	{
		return Enabled ? Mathf.Max(1, rawPlusFactor) : rawPlusFactor;
	}

	/// <summary>
	/// 武器强化初始化所需曲玉（单机重制：2 曲玉；原版：10 + margin）。
	/// </summary>
	public static int GetForgeResetJadeCost(int margin)
	{
		return Enabled ? 2 : (10 + margin);
	}

	/// <summary>
	/// 背包槽位扩展所需曲玉（单机重制：2 曲玉；原版：3 曲玉）。
	/// </summary>
	public static int GetSlotExpandJadeCost()
	{
		return Enabled ? 2 : 3;
	}

	/// <summary>
	/// 铁匠铺武器词条重铸金币开销（按武器编号平滑递增）。
	/// </summary>
	public static int GetReforgeCoinCost(int weaponIndex)
	{
		return 250 + Mathf.Max(0, weaponIndex) * 45;
	}

	/// <summary>
	/// 重铸武器十进制种子第 4 位（千位特殊词条 0~6：火/冰/雷/暗/破防/吸SP/技伤）；
	/// 若原武器为 1 星白板则同步唤醒至 2 星以启用词条，其余攻速/攻击/强化位保持完全不变。
	/// </summary>
	public static int ReforgeWeaponAffixSeed(int seed, int forcedAffix = -1)
	{
		if (seed <= 0)
		{
			return seed;
		}
		int oldSpecialDigit = (seed / 1000) % 10;
		int oldAffix = oldSpecialDigit % 7;
		int oldGrade = (seed / 10000) % 10;

		int newAffix;
		if (forcedAffix >= 0 && forcedAffix < 7)
		{
			newAffix = forcedAffix;
		}
		else
		{
			int step = Random.Range(1, 7);
			newAffix = (oldAffix + step) % 7;
		}

		int updated = seed - oldSpecialDigit * 1000 + newAffix * 1000;
		if (oldGrade < 2)
		{
			updated += (2 - oldGrade) * 10000;
		}
		return updated;
	}
}
