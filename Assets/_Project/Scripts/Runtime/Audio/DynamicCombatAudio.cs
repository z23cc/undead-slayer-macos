using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 现代动作动态战斗混音控制器：
/// 1. 极限闪避子弹时间：自动为战斗场景 AudioListener 挂载并平滑压低 AudioLowPassFilter 截止频率至 ~680Hz，
///    同时略微降调 BGM（0.78×），营造电影级慢动作低通闷音沉浸感；
/// 2. 濒死低血量（< 28% HP）：叠加柔和低通心跳压迫滤波（2400~3800Hz）；
/// 3. Boss 二阶段狂暴觉醒：平滑提速 BGM 音高至 1.07× 强化高潮张力。
/// </summary>
public static class DynamicCombatAudio
{
	public const float NormalCutoffHz = 22000f;
	public const float BulletTimeCutoffHz = 680f;
	public const float EnragedBgmPitch = 1.07f;
	public const float BulletTimeBgmPitch = 0.78f;

	private static DynamicAudioRunner runner;
	private static bool subscribed;
	private static bool bossEnragedActive;

	public static bool BossEnragedActive
	{
		get { return bossEnragedActive; }
	}

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void ResetStaticState()
	{
		UnsubscribeEvents();
		runner = null;
		bossEnragedActive = false;
	}

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
	private static void AutoInitialize()
	{
		EnsureSubscriptions();
		EnsureRunner();
	}

	private static void EnsureSubscriptions()
	{
		if (subscribed) return;
		subscribed = true;
		CombatEvents.BossEnraged += HandleBossEnraged;
	}

	private static void UnsubscribeEvents()
	{
		if (!subscribed) return;
		subscribed = false;
		CombatEvents.BossEnraged -= HandleBossEnraged;
	}

	private static void HandleBossEnraged(int bossKind)
	{
		bossEnragedActive = true;
	}

	private static void EnsureRunner()
	{
		if (runner != null) return;
		GameObject go = new GameObject("__DynamicCombatAudio");
		Object.DontDestroyOnLoad(go);
		runner = go.AddComponent<DynamicAudioRunner>();
	}

	/// <summary>纯函数低通滤波目标截止频率计算（供 EditMode 单元测试直接验证）。</summary>
	public static float EvaluateTargetCutoffHz(bool bulletTimeActive, float heroHpRatio, bool isTrainingMode, bool isPaused, float pulseWave01)
	{
		if (isPaused)
		{
			return NormalCutoffHz;
		}
		if (bulletTimeActive)
		{
			return BulletTimeCutoffHz;
		}
		if (!isTrainingMode && heroHpRatio > 0f && heroHpRatio < 0.28f)
		{
			float urgency = Mathf.Clamp01((0.28f - heroHpRatio) / 0.22f);
			float baseLow = Mathf.Lerp(5800f, 2400f, urgency);
			float mod = Mathf.Lerp(0.85f, 1.15f, Mathf.Clamp01(pulseWave01));
			return Mathf.Clamp(baseLow * mod, 1800f, NormalCutoffHz);
		}
		return NormalCutoffHz;
	}

	/// <summary>纯函数战场 BGM 动态音高计算（供 EditMode 单元测试直接验证）。</summary>
	public static float EvaluateStageBgmPitch(bool bulletTimeActive, bool bossEnraged)
	{
		if (bulletTimeActive)
		{
			return BulletTimeBgmPitch;
		}
		return bossEnraged ? EnragedBgmPitch : 1.0f;
	}

	private sealed class DynamicAudioRunner : MonoBehaviour
	{
		private bool inCombatScene;
		private AudioLowPassFilter listenerFilter;
		private AudioSource stageBgmSource;
		private float currentCutoff = NormalCutoffHz;
		private float currentPitch = 1f;
		private float rescanTimer;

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
			inCombatScene = (scene.name == "Stage" || scene.name == "Stage_ride");
			bossEnragedActive = false;
			listenerFilter = null;
			stageBgmSource = null;
			currentCutoff = NormalCutoffHz;
			currentPitch = 1f;
			rescanTimer = 0f;
		}

		private void BindSceneAudioTargets()
		{
			if (listenerFilter == null)
			{
				AudioListener listener = Object.FindAnyObjectByType<AudioListener>();
				if (listener != null)
				{
					listenerFilter = listener.GetComponent<AudioLowPassFilter>();
					if (listenerFilter == null)
					{
						listenerFilter = listener.gameObject.AddComponent<AudioLowPassFilter>();
					}
					listenerFilter.lowpassResonanceQ = 1.1f;
					listenerFilter.cutoffFrequency = NormalCutoffHz;
				}
			}
			if (stageBgmSource == null)
			{
				GameObject stageObj = GameObject.Find("stage");
				if (stageObj != null)
				{
					stageBgmSource = stageObj.GetComponent<AudioSource>();
				}
			}
		}

		private void Update()
		{
			if (!inCombatScene)
			{
				return;
			}
			rescanTimer -= Time.unscaledDeltaTime;
			if (rescanTimer <= 0f)
			{
				rescanTimer = 0.5f;
				BindSceneAudioTargets();
			}

			bool paused = Time.timeScale <= 0.001f;
			bool bulletTime = CombatEnhancements.IsBulletTimeActive;
			float hpRatio = CombatEnhancements.HeroHpRatio;
			float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 6.4f);

			float targetCutoff = EvaluateTargetCutoffHz(bulletTime, hpRatio, EndgameModes.TrainingModeActive, paused, pulse);
			float blendSpeed = (targetCutoff < currentCutoff) ? 14f : 7f;
			currentCutoff = Mathf.Lerp(currentCutoff, targetCutoff, Mathf.Clamp01(Time.unscaledDeltaTime * blendSpeed));
			if (listenerFilter != null)
			{
				listenerFilter.cutoffFrequency = currentCutoff;
			}

			// 若当前没有存活 Boss 或 Boss 已换新，自动复位狂暴状态
			AI_Boss01 boss = CombatEnhancements.ActiveBoss;
			bool enragedNow = bossEnragedActive && boss != null && boss.IsAlive && (boss.IsEnraged || boss.IsPhaseTwo);
			float targetPitch = EvaluateStageBgmPitch(bulletTime, enragedNow);
			currentPitch = Mathf.Lerp(currentPitch, targetPitch, Mathf.Clamp01(Time.unscaledDeltaTime * 6f));
			if (stageBgmSource != null)
			{
				stageBgmSource.pitch = currentPitch;
			}
		}
	}
}
