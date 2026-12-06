using UnityEngine;

/// <summary>
/// 终局拓展模式管理器：无双修罗难度（NG+）与名将连战（Boss Rush）模式状态、倍率与本地速通纪录。
/// </summary>
public static class EndgameModes
{
	private const string ShuraPrefKey = "remaster_shura_mode";

	private const string BossRushBestMsKey = "remaster_bossrush_best_ms";

	private const string BossRushShuraBestMsKey = "remaster_bossrush_shura_best_ms";

	private const string BossRushClearsKey = "remaster_bossrush_clears";

	/// <summary>
	/// 名将连战 11 位主线名将出场顺序（9 号刘备阵亡后将自动变身进入 0 号二阶段真形态，再衔接吕布与董卓）。
	/// </summary>
	public static readonly short[] BossRushSequence = new short[11]
	{
		1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11
	};

	/// <summary>演武场可一键切换的代表性陪练名将：魏延、关羽、吕布、董卓、魔化刘备。</summary>
	public static readonly short[] TrainingBossPresets = new short[5]
	{
		1, 7, 10, 11, 0
	};

	private static bool initialized;

	private static bool shuraEnabled;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void ResetStaticState()
	{
		initialized = false;
		shuraEnabled = false;
		BossRushActive = false;
		BossRushCurrentIndex = 0;
		BossRushElapsedSeconds = 0f;
		BossRushVictoryPending = false;
		BossRushNewRecordPending = false;
		BossRushLastClearSeconds = 0f;
		BossRushLastRewardCoin = 0;
		BossRushLastRewardJade = 0;
		BossRushLastRewardGems = 0;
		BossRushWasShura = false;
		TrainingModeActive = false;
		TrainingSparringEnabled = false;
		TrainingBossPresetIndex = 2;
		TrainingReturnScene = "Map";
	}

	public static bool BossRushActive { get; private set; }

	public static bool TrainingModeActive { get; private set; }

	public static bool TrainingSparringEnabled { get; set; }

	public static int TrainingBossPresetIndex { get; private set; } = 2;

	public static string TrainingReturnScene { get; private set; } = "Map";

	public static short CurrentTrainingBossKind
	{
		get { return TrainingBossPresets[Mathf.Clamp(TrainingBossPresetIndex, 0, TrainingBossPresets.Length - 1)]; }
	}

	public static int BossRushCurrentIndex { get; private set; }

	public static float BossRushElapsedSeconds { get; private set; }

	public static bool BossRushVictoryPending { get; private set; }

	public static bool BossRushNewRecordPending { get; private set; }

	public static float BossRushLastClearSeconds { get; private set; }

	public static int BossRushLastRewardCoin { get; private set; }

	public static int BossRushLastRewardJade { get; private set; }

	public static int BossRushLastRewardGems { get; private set; }

	public static bool BossRushWasShura { get; private set; }

	public static int BossRushTotalCount
	{
		get { return BossRushSequence.Length; }
	}

	public static bool ShuraEnabled
	{
		get
		{
			EnsureInitialized();
			return shuraEnabled;
		}
		set
		{
			EnsureInitialized();
			if (shuraEnabled == value)
			{
				return;
			}
			shuraEnabled = value;
			PlayerPrefs.SetInt(ShuraPrefKey, shuraEnabled ? 1 : 0);
			PlayerPrefs.Save();
		}
	}

	public static float EnemyHpMultiplier
	{
		get { return ShuraEnabled ? 1.55f : 1f; }
	}

	public static float EnemyAtkMultiplier
	{
		get { return ShuraEnabled ? 1.35f : 1f; }
	}

	public static float EnemySpeedMultiplier
	{
		get { return ShuraEnabled ? 1.15f : 1f; }
	}

	public static float BossHpMultiplier
	{
		get { return ShuraEnabled ? 1.65f : 1f; }
	}

	public static float BossAtkMultiplier
	{
		get { return ShuraEnabled ? 1.35f : 1f; }
	}

	public static float BossSpeedMultiplier
	{
		get { return ShuraEnabled ? 1.15f : 1f; }
	}

	public static float RewardCoinMultiplier
	{
		get { return ShuraEnabled ? 1.5f : 1f; }
	}

	private static void EnsureInitialized()
	{
		if (initialized)
		{
			return;
		}
		initialized = true;
		shuraEnabled = PlayerPrefs.GetInt(ShuraPrefKey, 0) != 0;
	}

	public static void ToggleShura()
	{
		ShuraEnabled = !ShuraEnabled;
	}

	public static string GetShuraLabel(int language, bool compact = false)
	{
		if (language == 1)
		{
			if (compact)
			{
				return ShuraEnabled ? "修罗:开" : "修罗:关";
			}
			return ShuraEnabled ? "修罗难度：开启" : "修罗难度：关闭";
		}
		if (compact)
		{
			return ShuraEnabled ? "Shura:ON" : "Shura:OFF";
		}
		return ShuraEnabled ? "Shura Mode: ON" : "Shura Mode: OFF";
	}

	public static void StartBossRush()
	{
		TrainingModeActive = false;
		BossRushActive = true;
		BossRushCurrentIndex = 0;
		BossRushElapsedSeconds = 0f;
		BossRushVictoryPending = false;
		BossRushNewRecordPending = false;
		BossRushLastClearSeconds = 0f;
		BossRushLastRewardCoin = 0;
		BossRushLastRewardJade = 0;
		BossRushLastRewardGems = 0;
		BossRushWasShura = ShuraEnabled;
	}

	public static void AdvanceBossRushIndex(int nextIndex)
	{
		BossRushCurrentIndex = Mathf.Clamp(nextIndex, 0, BossRushSequence.Length);
	}

	public static void TickBossRushTimer(float deltaTime)
	{
		if (BossRushActive && deltaTime > 0f)
		{
			BossRushElapsedSeconds += deltaTime;
		}
	}

	/// <summary>
	/// 依据玩家进度与当前 Boss 顺位动态计算名将连战 Boss 等级（0-based 关卡索引，范围 8~88）。
	/// </summary>
	public static short ComputeBossRushBossLevel(int bossStepIndex, int maxStageIndex, int heroLevel)
	{
		int baseProgress = Mathf.Max(Mathf.Max(0, maxStageIndex) / 2, Mathf.Max(1, heroLevel));
		int rawLevel = baseProgress + bossStepIndex * 4;
		return (short)Mathf.Clamp(rawLevel, 8, 88);
	}

	public static int GetBestTimeMs(bool shura)
	{
		return PlayerPrefs.GetInt(shura ? BossRushShuraBestMsKey : BossRushBestMsKey, 0);
	}

	public static int GetTotalClears()
	{
		return PlayerPrefs.GetInt(BossRushClearsKey, 0);
	}

	/// <summary>
	/// 结算名将连战通关：刷新本地最快纪录并返回金币/曲玉/强化石奖励。
	/// </summary>
	public static void CompleteBossRush(out bool isNewRecord, out int rewardCoin, out int rewardJade, out int rewardGems)
	{
		float clearTime = Mathf.Max(0.1f, BossRushElapsedSeconds);
		bool isShura = BossRushWasShura || ShuraEnabled;
		RecordBossRushClear(clearTime, isShura, out isNewRecord, out rewardCoin, out rewardJade, out rewardGems);
		BossRushVictoryPending = true;
		BossRushNewRecordPending = isNewRecord;
		BossRushLastClearSeconds = clearTime;
		BossRushLastRewardCoin = rewardCoin;
		BossRushLastRewardJade = rewardJade;
		BossRushLastRewardGems = rewardGems;
		BossRushActive = false;
	}

	public static void RecordBossRushClear(
		float elapsedSeconds,
		bool isShura,
		out bool isNewRecord,
		out int rewardCoin,
		out int rewardJade,
		out int rewardGems)
	{
		int elapsedMs = Mathf.Max(100, Mathf.RoundToInt(elapsedSeconds * 1000f));
		string prefKey = isShura ? BossRushShuraBestMsKey : BossRushBestMsKey;
		int prevBestMs = PlayerPrefs.GetInt(prefKey, 0);
		isNewRecord = (prevBestMs <= 0 || elapsedMs < prevBestMs);
		if (isNewRecord)
		{
			PlayerPrefs.SetInt(prefKey, elapsedMs);
		}
		PlayerPrefs.SetInt(BossRushClearsKey, PlayerPrefs.GetInt(BossRushClearsKey, 0) + 1);
		PlayerPrefs.Save();

		rewardCoin = isShura ? 3500 : 2000;
		rewardJade = isShura ? 25 : 15;
		rewardGems = isShura ? 3 : 2;
	}

	public static void CancelBossRush()
	{
		BossRushActive = false;
		BossRushVictoryPending = false;
		BossRushNewRecordPending = false;
	}

	public static void ConsumeBossRushResult()
	{
		BossRushActive = false;
		BossRushVictoryPending = false;
		BossRushNewRecordPending = false;
	}

	public static void StartTraining(string returnScene = "Map")
	{
		BossRushActive = false;
		TrainingModeActive = true;
		TrainingSparringEnabled = false;
		TrainingReturnScene = string.IsNullOrEmpty(returnScene) ? "Map" : returnScene;
		TrainingArena.ResetTelemetry();
	}

	public static void StopTraining()
	{
		TrainingModeActive = false;
		TrainingSparringEnabled = false;
	}

	public static void CycleTrainingBoss()
	{
		TrainingBossPresetIndex = (TrainingBossPresetIndex + 1) % TrainingBossPresets.Length;
	}

	public static string FormatTime(float seconds)
	{
		if (seconds < 0f)
		{
			seconds = 0f;
		}
		int totalTenths = Mathf.FloorToInt(seconds * 10f);
		int tenths = totalTenths % 10;
		int totalSec = totalTenths / 10;
		int mins = totalSec / 60;
		int secs = totalSec % 60;
		return mins.ToString("D2") + ":" + secs.ToString("D2") + "." + tenths;
	}
}
