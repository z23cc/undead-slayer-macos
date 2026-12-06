using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 「演武场 / 木人桩」Build 试刀沙盒控制器：
/// - 复用 Stage 场景零新增场景文件，刷新永不死亡的陪练名将木人桩（静止木人 / 进攻陪练实时切换，可换 5 位代表名将）；
/// - 实时统计滚动 5 秒秒伤（DPS）、单次峰值伤害、累计总伤与破招/破防计数；
/// - 右侧 Retina 原生高分悬浮沙盒面板（按 T 键折叠/展开）：支持 12 枚战魂赐福自由一键开关与 4 种双重神力实时联动试打、
///   一键满血满怒补魂石、重置 DPS 统计，以及零存档污染返回大地图或铁匠铺。
/// </summary>
public static class TrainingArena
{
	private struct DamageSample
	{
		public float time;
		public int damage;
	}

	private const float RollingWindowSec = 5.0f;

	private static TrainingArenaRunner runner;
	private static readonly List<DamageSample> recentSamples = new List<DamageSample>(128);
	private static int totalDamage;
	private static int peakHit;
	private static int totalHits;
	private static int goldenCounters;
	private static float firstHitTime = -1f;
	private static float lastHitTime = -1f;
	private static bool panelExpanded = true;

	public static int TotalDamage { get { return totalDamage; } }
	public static int PeakHit { get { return peakHit; } }
	public static int TotalHits { get { return totalHits; } }
	public static int GoldenCounters { get { return goldenCounters; } }
	public static bool PanelExpanded { get { return panelExpanded; } }

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void ResetStaticState()
	{
		runner = null;
		recentSamples.Clear();
		totalDamage = 0;
		peakHit = 0;
		totalHits = 0;
		goldenCounters = 0;
		firstHitTime = -1f;
		lastHitTime = -1f;
		panelExpanded = true;
	}

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
	private static void AutoInitialize()
	{
		EnsureRunner();
	}

	private static void EnsureRunner()
	{
		if (runner != null) return;
		GameObject go = new GameObject("__TrainingArena");
		Object.DontDestroyOnLoad(go);
		runner = go.AddComponent<TrainingArenaRunner>();
	}

	public static void ResetTelemetry()
	{
		recentSamples.Clear();
		totalDamage = 0;
		peakHit = 0;
		totalHits = 0;
		goldenCounters = 0;
		firstHitTime = -1f;
		lastHitTime = -1f;
	}

	public static void RecordHit(int damage, bool isHeavy, bool isBoss, float customNow = -1f)
	{
		if (damage <= 0) return;
		float now = (customNow >= 0f) ? customNow : Time.unscaledTime;
		if (firstHitTime < 0f)
		{
			firstHitTime = now;
		}
		lastHitTime = now;
		totalDamage += damage;
		totalHits++;
		if (damage > peakHit)
		{
			peakHit = damage;
		}
		recentSamples.Add(new DamageSample { time = now, damage = damage });
		PruneOldSamples(now);
	}

	public static void RecordGoldenCounter()
	{
		goldenCounters++;
	}

	/// <summary>计算最近 5 秒滚动秒伤（DPS），支持 EditMode 确定性时间注入测试。</summary>
	public static float ComputeRollingDps(float customNow = -1f)
	{
		if (recentSamples.Count == 0)
		{
			return 0f;
		}
		float now = (customNow >= 0f) ? customNow : Time.unscaledTime;
		PruneOldSamples(now);
		if (recentSamples.Count == 0)
		{
			return 0f;
		}
		int sum = 0;
		float earliest = recentSamples[0].time;
		for (int i = 0; i < recentSamples.Count; i++)
		{
			sum += recentSamples[i].damage;
			if (recentSamples[i].time < earliest)
			{
				earliest = recentSamples[i].time;
			}
		}
		float span = Mathf.Clamp(now - earliest, 1.0f, RollingWindowSec);
		return sum / span;
	}

	public static float ComputeAverageDps()
	{
		if (totalDamage <= 0 || firstHitTime < 0f || lastHitTime < firstHitTime)
		{
			return 0f;
		}
		float span = Mathf.Max(1.0f, lastHitTime - firstHitTime);
		return totalDamage / span;
	}

	private static void PruneOldSamples(float now)
	{
		float cutoff = now - RollingWindowSec;
		int removeCount = 0;
		while (removeCount < recentSamples.Count && recentSamples[removeCount].time < cutoff)
		{
			removeCount++;
		}
		if (removeCount > 0)
		{
			recentSamples.RemoveRange(0, removeCount);
		}
	}

	private sealed class TrainingArenaRunner : MonoBehaviour
	{
		private bool inStageScene;

		private void Awake()
		{
			SceneManager.sceneLoaded += OnSceneLoaded;
			OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
		}

		private void OnDestroy()
		{
			SceneManager.sceneLoaded -= OnSceneLoaded;
		}

		private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
		{
			inStageScene = (scene.name == "Stage");
			if (!inStageScene && scene.name != "Loading" && scene.name != "Loading2")
			{
				// 返回菜单/地图/铁匠铺时自动退出演武模式，绝不污染常规主线关卡
				EndgameModes.StopTraining();
			}
			else if (inStageScene && EndgameModes.TrainingModeActive)
			{
				ResetTelemetry();
				panelExpanded = true;
			}
		}

		private void Update()
		{
			if (!inStageScene || !EndgameModes.TrainingModeActive || Time.timeScale <= 0.001f)
			{
				return;
			}
			if (Input.GetKeyDown(KeyCode.T))
			{
				panelExpanded = !panelExpanded;
			}
		}

		private void OnGUI()
		{
			if (!inStageScene || !EndgameModes.TrainingModeActive || Time.timeScale <= 0.001f)
			{
				return;
			}
			Matrix4x4 prevMatrix = GUI.matrix;
			int prevDepth = GUI.depth;
			GUI.depth = 12;
			GUI.matrix = Matrix4x4.identity;
			try
			{
				int lang = PlayerPrefs.GetInt("language", 1);
				bool zh = (lang == 1);
				float s = RetinaThemeUI.Scale;

				if (!panelExpanded)
				{
					Rect tab = new Rect(Screen.width - 156f * s, 90f * s, 142f * s, 34f * s);
					if (RetinaThemeUI.DrawButton(tab, zh ? "演武面板 [T]" : "Training [T]", true))
					{
						panelExpanded = true;
					}
					return;
				}

				float panelW = Mathf.Min(Screen.width * 0.30f, 336f * s);
				float panelH = Mathf.Min(Screen.height * 0.72f, 540f * s);
				float x = Screen.width - panelW - 14f * s;
				float y = Mathf.Clamp(Screen.height * 0.14f, 84f, 150f);
				Rect panel = new Rect(x, y, panelW, panelH);
				RetinaThemeUI.DrawGildedPanel(panel);

				float pad = 14f * s;
				float innerW = panelW - pad * 2f;
				float curY = panel.y + 12f * s;

				// 标题 + 折叠按钮
				GUI.Label(new Rect(panel.x + pad, curY, innerW - 64f * s, 26f * s), zh ? "演武场 · Build 试刀" : "TRAINING SANDBOX", RetinaThemeUI.SubtitleStyle);
				if (RetinaThemeUI.DrawButton(new Rect(panel.xMax - pad - 58f * s, curY, 58f * s, 24f * s), "[T]", false))
				{
					panelExpanded = false;
					return;
				}
				curY += 30f * s;

				// DPS 实时数据卡
				Rect statsRect = new Rect(panel.x + pad, curY, innerW, 74f * s);
				RetinaThemeUI.DrawInsetBox(statsRect);
				float dps5 = ComputeRollingDps();
				float avgDps = ComputeAverageDps();
				string statsTxt = zh
					? ("5秒秒伤：" + Mathf.RoundToInt(dps5) + " DPS   |   均伤：" + Mathf.RoundToInt(avgDps)
						+ "\n峰值单伤：" + peakHit + "   |   累计总伤：" + totalDamage
						+ "\n连击：" + CombatEnhancements.ComboCount + "   |   破招：" + goldenCounters + "   |   命中：" + totalHits)
					: ("5s DPS: " + Mathf.RoundToInt(dps5) + "   |   Avg: " + Mathf.RoundToInt(avgDps)
						+ "\nPeak Hit: " + peakHit + "   |   Total: " + totalDamage
						+ "\nCombo: " + CombatEnhancements.ComboCount + "  |  Counters: " + goldenCounters);
				GUI.Label(new Rect(statsRect.x + 8f * s, statsRect.y + 4f * s, statsRect.width - 16f * s, statsRect.height - 8f * s), statsTxt, RetinaThemeUI.CenteredLabelStyle);
				curY = statsRect.yMax + 10f * s;

				// 木人模式 / 切换陪练名将
				float halfW = (innerW - 8f * s) * 0.5f;
				float btnH = 30f * s;
				string aiLabel = EndgameModes.TrainingSparringEnabled
					? (zh ? "木人：陪练出招" : "AI: Sparring")
					: (zh ? "木人：静止打桩" : "AI: Passive");
				if (RetinaThemeUI.DrawButton(new Rect(panel.x + pad, curY, halfW, btnH), aiLabel, EndgameModes.TrainingSparringEnabled))
				{
					EndgameModes.TrainingSparringEnabled = !EndgameModes.TrainingSparringEnabled;
				}
				string bossName = CombatEnhancements.GetBossDisplayName(EndgameModes.CurrentTrainingBossKind, lang);
				if (RetinaThemeUI.DrawButton(new Rect(panel.x + pad + halfW + 8f * s, curY, halfW, btnH), zh ? ("换将：" + bossName.Split(' ')[0]) : bossName, false))
				{
					EndgameModes.CycleTrainingBoss();
					RespawnDummyInScene();
				}
				curY += btnH + 8f * s;

				// 满血满怒 / 重置统计
				if (RetinaThemeUI.DrawButton(new Rect(panel.x + pad, curY, halfW, btnH), zh ? "满血满怒补魂" : "Refill All", false))
				{
					Cha_Control hero = CombatEnhancements.ActiveHero;
					if (hero != null) hero.HealForBossRush(1f, 200f, 5f);
					AI_Boss01 boss = CombatEnhancements.ActiveBoss;
					if (boss != null) boss.ResetTrainingDummyVitals();
				}
				if (RetinaThemeUI.DrawButton(new Rect(panel.x + pad + halfW + 8f * s, curY, halfW, btnH), zh ? "重置秒伤统计" : "Reset DPS", false))
				{
					ResetTelemetry();
				}
				curY += btnH + 10f * s;

				// 自由配装：12 战魂赐福一键开关网格（3列 × 4行）
				string boonHeader = zh
					? ("自由配装 · 战魂赐福（已选 " + RogueliteBoons.TotalActiveStacks + " · 双重神力 " + RogueliteBoons.ActiveDuoCount + "）")
					: ("Soul Boon Sandbox (" + RogueliteBoons.TotalActiveStacks + " · Duos " + RogueliteBoons.ActiveDuoCount + ")");
				GUI.Label(new Rect(panel.x + pad, curY, innerW, 22f * s), boonHeader, RetinaThemeUI.CenteredLabelStyle);
				curY += 24f * s;

				float colGap = 6f * s;
				float cellW = (innerW - colGap * 2f) / 3f;
				float cellH = 26f * s;
				for (int i = 0; i < RogueliteBoons.BoonCount; i++)
				{
					RogueliteBoons.BoonId bid = (RogueliteBoons.BoonId)i;
					RogueliteBoons.BoonDefinition def = RogueliteBoons.GetDefinition(bid);
					bool active = RogueliteBoons.GetStacks(bid) > 0;
					int col = i % 3;
					int row = i / 3;
					Rect cell = new Rect(panel.x + pad + col * (cellW + colGap), curY + row * (cellH + 5f * s), cellW, cellH);
					string tag = zh ? def.shortTagZh : def.shortTagEn;
					if (active) tag = "★ " + tag;
					if (RetinaThemeUI.DrawButton(cell, tag, active, active ? RetinaThemeUI.GoldOuter : RetinaThemeUI.GoldInner))
					{
						RogueliteBoons.ToggleBoonForSandbox(bid);
					}
				}
				curY += 4 * (cellH + 5f * s) + 6f * s;

				// 底部清空赐福 & 退出返回按钮
				float footerH = 34f * s;
				float footerY = panel.yMax - pad - footerH;
				if (RetinaThemeUI.DrawButton(new Rect(panel.x + pad, footerY, halfW, footerH), zh ? "清空全部赐福" : "Clear Boons", false))
				{
					RogueliteBoons.ResetRun();
				}
				string exitLabel = (EndgameModes.TrainingReturnScene == "Forge")
					? (zh ? "返回铁匠铺" : "Back to Forge")
					: (zh ? "返回大地图" : "Exit to Map");
				if (RetinaThemeUI.DrawButton(new Rect(panel.x + pad + halfW + 8f * s, footerY, halfW, footerH), exitLabel, true, RetinaThemeUI.AccentCrimson))
				{
					string targetScene = EndgameModes.TrainingReturnScene;
					RogueliteBoons.ResetRun();
					EndgameModes.StopTraining();
					Time.timeScale = 1f;
					SceneManager.LoadScene(targetScene);
				}
			}
			finally
			{
				GUI.depth = prevDepth;
				GUI.matrix = prevMatrix;
			}
		}

		private static void RespawnDummyInScene()
		{
			Spawn spawner = Object.FindAnyObjectByType<Spawn>();
			if (spawner != null)
			{
				spawner.RespawnTrainingDummy();
			}
		}
	}
}
