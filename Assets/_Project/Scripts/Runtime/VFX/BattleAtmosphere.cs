using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 3D 战场大气氛围与动态屏幕反馈系统：
/// 1. 按关卡地貌主题（烽火城垣 / 秋风古道 / 霜雪北疆 / 幽冥古殿 / 赤壁焦土 / 汉宫内殿）自动生成
///    程序化环境粒子（火星灰烬、秋叶金尘、飞雪、幽魂萤火、御殿金雾）与柔和远景大气雾；
/// 2. 实时响应 F8（GraphicsRemaster.Enabled）一键对比开关；
/// 3. 零分配 Retina 屏幕边缘动态暗角：低血量脉动绯红心跳暗角、破招反制金光爆闪、Boss 二阶段狂暴脉冲。
/// </summary>
public static class BattleAtmosphere
{
	public enum Theme
	{
		EmberCitadel = 0,
		AutumnWinds = 1,
		FrostSteppe = 2,
		SpectralAbyss = 3,
		CrimsonInferno = 4,
		ImperialPalace = 5
	}

	public struct ThemePalette
	{
		public Color colorA;
		public Color colorB;
		public Color fogColor;
		public float riseSpeed;
		public float driftSpeed;
		public float emissionRate;
		public float minSize;
		public float maxSize;
	}

	private static AtmosphereRunner runner;
	private static Texture2D softParticleTex;
	private static Texture2D vignetteTex;
	private static Material particleMat;
	private static bool subscribed;
	private static float goldenFlashAlpha;
	private static float enragePulseAlpha;
	private static Theme activeTheme = Theme.EmberCitadel;

	public static Theme ActiveTheme
	{
		get { return activeTheme; }
	}

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void ResetStaticState()
	{
		UnsubscribeEvents();
		runner = null;
		DestroyObj(ref softParticleTex);
		DestroyObj(ref vignetteTex);
		DestroyObj(ref particleMat);
		goldenFlashAlpha = 0f;
		enragePulseAlpha = 0f;
		activeTheme = Theme.EmberCitadel;
	}

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
	private static void AutoInitialize()
	{
		EnsureSubscriptions();
		EnsureRunner();
	}

	private static void DestroyObj<T>(ref T obj) where T : Object
	{
		if (obj != null)
		{
			Object.DestroyImmediate(obj);
			obj = null;
		}
	}

	private static void EnsureSubscriptions()
	{
		if (subscribed)
		{
			return;
		}
		subscribed = true;
		CombatEvents.GoldenCounterTriggered += HandleGoldenCounter;
		CombatEvents.BossEnraged += HandleBossEnraged;
	}

	private static void UnsubscribeEvents()
	{
		if (!subscribed)
		{
			return;
		}
		subscribed = false;
		CombatEvents.GoldenCounterTriggered -= HandleGoldenCounter;
		CombatEvents.BossEnraged -= HandleBossEnraged;
	}

	private static void HandleGoldenCounter()
	{
		goldenFlashAlpha = 0.65f;
	}

	private static void HandleBossEnraged(int bossKind)
	{
		enragePulseAlpha = 0.72f;
	}

	private static void EnsureRunner()
	{
		if (runner != null)
		{
			return;
		}
		GameObject go = new GameObject("__BattleAtmosphere");
		Object.DontDestroyOnLoad(go);
		runner = go.AddComponent<AtmosphereRunner>();
	}

	public static void NotifyGraphicsRemasterChanged()
	{
		if (runner != null)
		{
			runner.RefreshAtmosphereState();
		}
	}

	/// <summary>
	/// 将关卡类型编号（cur_stage_kind）映射为 6 套差异化 3D 战场氛围主题。
	/// </summary>
	public static Theme ResolveTheme(int stageKind, bool isTrainingArena)
	{
		if (isTrainingArena)
		{
			return Theme.EmberCitadel;
		}
		if (stageKind == 11)
		{
			return Theme.SpectralAbyss;
		}
		switch (stageKind)
		{
			case 1: return Theme.EmberCitadel;
			case 2: return Theme.AutumnWinds;
			case 3: return Theme.FrostSteppe;
			case 4: return Theme.SpectralAbyss;
			case 5: return Theme.CrimsonInferno;
			default: return Theme.ImperialPalace;
		}
	}

	public static ThemePalette GetPalette(Theme theme)
	{
		switch (theme)
		{
			case Theme.AutumnWinds:
				return new ThemePalette
				{
					colorA = new Color(0.96f, 0.72f, 0.28f, 0.78f),
					colorB = new Color(0.84f, 0.36f, 0.16f, 0.68f),
					fogColor = new Color(0.28f, 0.21f, 0.14f, 1f),
					riseSpeed = -0.22f,
					driftSpeed = 0.55f,
					emissionRate = 24f,
					minSize = 0.032f,
					maxSize = 0.068f
				};
			case Theme.FrostSteppe:
				return new ThemePalette
				{
					colorA = new Color(0.92f, 0.97f, 1.00f, 0.82f),
					colorB = new Color(0.70f, 0.86f, 0.98f, 0.64f),
					fogColor = new Color(0.18f, 0.23f, 0.30f, 1f),
					riseSpeed = -0.35f,
					driftSpeed = 0.32f,
					emissionRate = 40f,
					minSize = 0.022f,
					maxSize = 0.052f
				};
			case Theme.SpectralAbyss:
				return new ThemePalette
				{
					colorA = new Color(0.22f, 0.96f, 0.78f, 0.80f),
					colorB = new Color(0.16f, 0.62f, 0.98f, 0.66f),
					fogColor = new Color(0.06f, 0.14f, 0.16f, 1f),
					riseSpeed = 0.30f,
					driftSpeed = 0.18f,
					emissionRate = 28f,
					minSize = 0.028f,
					maxSize = 0.064f
				};
			case Theme.CrimsonInferno:
				return new ThemePalette
				{
					colorA = new Color(1.00f, 0.44f, 0.14f, 0.88f),
					colorB = new Color(1.00f, 0.84f, 0.32f, 0.76f),
					fogColor = new Color(0.26f, 0.11f, 0.08f, 1f),
					riseSpeed = 0.52f,
					driftSpeed = 0.36f,
					emissionRate = 42f,
					minSize = 0.020f,
					maxSize = 0.050f
				};
			case Theme.ImperialPalace:
				return new ThemePalette
				{
					colorA = new Color(1.00f, 0.88f, 0.50f, 0.72f),
					colorB = new Color(0.84f, 0.58f, 0.20f, 0.58f),
					fogColor = new Color(0.18f, 0.15f, 0.13f, 1f),
					riseSpeed = 0.16f,
					driftSpeed = 0.14f,
					emissionRate = 22f,
					minSize = 0.020f,
					maxSize = 0.044f
				};
			default: // EmberCitadel
				return new ThemePalette
				{
					colorA = new Color(1.00f, 0.62f, 0.22f, 0.85f),
					colorB = new Color(0.96f, 0.28f, 0.12f, 0.72f),
					fogColor = new Color(0.19f, 0.14f, 0.12f, 1f),
					riseSpeed = 0.36f,
					driftSpeed = 0.24f,
					emissionRate = 30f,
					minSize = 0.020f,
					maxSize = 0.048f
				};
		}
	}

	private static void EnsureVisualAssets()
	{
		if (softParticleTex == null)
		{
			const int sz = 64;
			softParticleTex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
			softParticleTex.wrapMode = TextureWrapMode.Clamp;
			Color[] pixels = new Color[sz * sz];
			float half = (sz - 1) * 0.5f;
			for (int y = 0; y < sz; y++)
			{
				for (int x = 0; x < sz; x++)
				{
					float dx = (x - half) / half;
					float dy = (y - half) / half;
					float r2 = dx * dx + dy * dy;
					float a = Mathf.Clamp01(Mathf.Exp(-r2 * 4.2f) * (1f - Mathf.Clamp01(r2)));
					pixels[y * sz + x] = new Color(1f, 1f, 1f, a);
				}
			}
			softParticleTex.SetPixels(pixels);
			softParticleTex.Apply();
		}
		if (particleMat == null)
		{
			Shader sh = Shader.Find("Sprites/Default");
			if (sh == null) sh = Shader.Find("Particles/Standard Unlit");
			particleMat = new Material(sh);
			particleMat.mainTexture = softParticleTex;
		}
		if (vignetteTex == null)
		{
			const int sz = 128;
			vignetteTex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
			vignetteTex.wrapMode = TextureWrapMode.Clamp;
			Color[] pixels = new Color[sz * sz];
			float half = (sz - 1) * 0.5f;
			for (int y = 0; y < sz; y++)
			{
				for (int x = 0; x < sz; x++)
				{
					float nx = (x - half) / half;
					float ny = (y - half) / half;
					float dist = Mathf.Sqrt(nx * nx + ny * ny);
					float edge = Mathf.Clamp01((dist - 0.55f) / 0.80f);
					float a = edge * edge;
					pixels[y * sz + x] = new Color(1f, 1f, 1f, a);
				}
			}
			vignetteTex.SetPixels(pixels);
			vignetteTex.Apply();
		}
	}

	private static bool IsCombatSceneName(string name)
	{
		return name == "Stage" || name == "Stage_ride" || name == "Story" || name == "Story_2" || name == "Story_3" || name == "Story_4" || name == "Ending";
	}

	private sealed class AtmosphereRunner : MonoBehaviour
	{
		private ParticleSystem ambientPs;
		private GameObject ambientGo;
		private bool inCombatScene;
		private bool lastRemasterEnabled = true;

		private void Awake()
		{
			SceneManager.sceneLoaded += OnSceneLoaded;
			OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
		}

		private void OnDestroy()
		{
			SceneManager.sceneLoaded -= OnSceneLoaded;
			if (ambientGo != null)
			{
				Destroy(ambientGo);
			}
		}

		private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
		{
			inCombatScene = IsCombatSceneName(scene.name);
			goldenFlashAlpha = 0f;
			enragePulseAlpha = 0f;
			if (!inCombatScene)
			{
				if (ambientGo != null)
				{
					ambientGo.SetActive(false);
				}
				RenderSettings.fog = false;
				return;
			}
			int stageKind = 1;
			try
			{
				stageKind = Crypto.Load_int_key("cur_stage_kind");
			}
			catch
			{
				stageKind = 1;
			}
			activeTheme = ResolveTheme(stageKind, EndgameModes.TrainingModeActive);
			EnsureParticleEmitter();
			ConfigureEmitterForTheme(activeTheme);
			RefreshAtmosphereState();
		}

		private void EnsureParticleEmitter()
		{
			EnsureVisualAssets();
			if (ambientGo != null && ambientPs != null)
			{
				return;
			}
			ambientGo = new GameObject("__AmbientAtmosphereParticles");
			DontDestroyOnLoad(ambientGo);
			ambientPs = ambientGo.AddComponent<ParticleSystem>();
			ParticleSystemRenderer pr = ambientGo.GetComponent<ParticleSystemRenderer>();
			pr.sharedMaterial = particleMat;
			pr.renderMode = ParticleSystemRenderMode.Billboard;
			pr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
			pr.receiveShadows = false;

			var main = ambientPs.main;
			main.simulationSpace = ParticleSystemSimulationSpace.World;
			main.maxParticles = 180;
			main.startLifetime = new ParticleSystem.MinMaxCurve(2.8f, 5.2f);
			main.prewarm = true;

			var shape = ambientPs.shape;
			shape.enabled = true;
			shape.shapeType = ParticleSystemShapeType.Box;
			shape.scale = new Vector3(9.5f, 2.2f, 9.5f);

			var colOverLife = ambientPs.colorOverLifetime;
			colOverLife.enabled = true;
			Gradient grad = new Gradient();
			grad.SetKeys(
				new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
				new[]
				{
					new GradientAlphaKey(0f, 0f),
					new GradientAlphaKey(0.88f, 0.22f),
					new GradientAlphaKey(0.75f, 0.78f),
					new GradientAlphaKey(0f, 1f)
				}
			);
			colOverLife.color = grad;

			var noise = ambientPs.noise;
			noise.enabled = true;
			noise.strength = 0.28f;
			noise.frequency = 0.45f;
			noise.scrollSpeed = 0.25f;
		}

		private void ConfigureEmitterForTheme(Theme theme)
		{
			if (ambientPs == null)
			{
				return;
			}
			ThemePalette p = GetPalette(theme);
			var main = ambientPs.main;
			main.startSize = new ParticleSystem.MinMaxCurve(p.minSize, p.maxSize);
			main.startSpeed = new ParticleSystem.MinMaxCurve(0.05f, 0.16f);
			main.startColor = new ParticleSystem.MinMaxGradient(p.colorA, p.colorB);

			var emission = ambientPs.emission;
			emission.rateOverTime = p.emissionRate;

			var vel = ambientPs.velocityOverLifetime;
			vel.enabled = true;
			vel.space = ParticleSystemSimulationSpace.World;
			vel.x = new ParticleSystem.MinMaxCurve(-p.driftSpeed, p.driftSpeed);
			vel.y = new ParticleSystem.MinMaxCurve(p.riseSpeed * 0.75f, p.riseSpeed * 1.25f);
			vel.z = new ParticleSystem.MinMaxCurve(-p.driftSpeed * 0.6f, p.driftSpeed * 0.6f);

			ambientPs.Clear();
			ambientPs.Play();
		}

		public void RefreshAtmosphereState()
		{
			bool hdOn = GraphicsRemaster.Enabled;
			lastRemasterEnabled = hdOn;
			if (!inCombatScene)
			{
				RenderSettings.fog = false;
				if (ambientGo != null) ambientGo.SetActive(false);
				return;
			}

			if (ambientGo != null)
			{
				ambientGo.SetActive(hdOn);
			}
			if (hdOn)
			{
				ThemePalette p = GetPalette(activeTheme);
				RenderSettings.fog = true;
				RenderSettings.fogMode = FogMode.Linear;
				RenderSettings.fogColor = p.fogColor;
				RenderSettings.fogStartDistance = 11.5f;
				RenderSettings.fogEndDistance = 32.0f;
			}
			else
			{
				RenderSettings.fog = false;
			}
		}

		private void Update()
		{
			if (lastRemasterEnabled != GraphicsRemaster.Enabled)
			{
				RefreshAtmosphereState();
			}
			if (!inCombatScene)
			{
				return;
			}

			// 粒子云跟随当前战斗主角位置，始终包裹镜头周围视野
			if (ambientGo != null && ambientGo.activeSelf)
			{
				Cha_Control hero = CombatEnhancements.ActiveHero;
				if (hero != null)
				{
					Vector3 pos = hero.transform.position;
					ambientGo.transform.position = new Vector3(pos.x, pos.y + 1.1f, pos.z);
				}
			}

			float dt = Time.unscaledDeltaTime;
			if (goldenFlashAlpha > 0f)
			{
				goldenFlashAlpha = Mathf.Max(0f, goldenFlashAlpha - dt * 1.9f);
			}
			if (enragePulseAlpha > 0f)
			{
				enragePulseAlpha = Mathf.Max(0f, enragePulseAlpha - dt * 1.15f);
			}
		}

		private void OnGUI()
		{
			if (!inCombatScene || Event.current.type != EventType.Repaint || !GraphicsRemaster.Enabled)
			{
				return;
			}
			EnsureVisualAssets();

			float lowHpAlpha = 0f;
			if (Time.timeScale > 0.01f && !EndgameModes.TrainingModeActive)
			{
				float hpRatio = CombatEnhancements.HeroHpRatio;
				if (hpRatio > 0f && hpRatio < 0.30f)
				{
					float urgency = Mathf.Clamp01((0.30f - hpRatio) / 0.25f);
					float heartbeat = 0.62f + 0.38f * Mathf.Sin(Time.unscaledTime * 6.4f);
					lowHpAlpha = urgency * heartbeat * 0.48f;
				}
			}

			if (lowHpAlpha <= 0.01f && goldenFlashAlpha <= 0.01f && enragePulseAlpha <= 0.01f)
			{
				return;
			}

			Matrix4x4 prevMatrix = GUI.matrix;
			Color prevColor = GUI.color;
			int prevDepth = GUI.depth;
			GUI.depth = -25;
			GUI.matrix = Matrix4x4.identity;
			Rect full = new Rect(0f, 0f, Screen.width, Screen.height);

			if (lowHpAlpha > 0.01f)
			{
				GUI.color = new Color(0.76f, 0.06f, 0.06f, lowHpAlpha);
				GUI.DrawTexture(full, vignetteTex);
			}
			if (enragePulseAlpha > 0.01f)
			{
				GUI.color = new Color(0.68f, 0.12f, 0.42f, enragePulseAlpha);
				GUI.DrawTexture(full, vignetteTex);
			}
			if (goldenFlashAlpha > 0.01f)
			{
				GUI.color = new Color(1.00f, 0.80f, 0.24f, goldenFlashAlpha);
				GUI.DrawTexture(full, vignetteTex);
			}

			GUI.depth = prevDepth;
			GUI.color = prevColor;
			GUI.matrix = prevMatrix;
		}
	}
}
