using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

/// <summary>
/// 方案 A 实时引擎级高清画质总控：
/// 1. 驱动全局 Shader 参数 _RemasterStrength（0=经典原版，1=高清重制），支持游戏内实时一键 A/B 切换；
/// 2. 场景加载时自动为 3D 主相机挂载轻量后处理管线（Bloom 辉光 + CAS 锐化 + ACES 色调映射 + 柔和暗角），
///    严格跳过 3D UI 覆盖相机（Cam_UI）与纯 2D 菜单场景，确保文字与 UI 图标绝对锐利；
/// 3. 在 3D 战斗关卡中按当前关卡主方向光色温自动启用柔和远景氛围雾，拉出战场纵深感。
/// </summary>
public static class GraphicsRemaster
{
	private const string PrefKey = "hd_graphics_enabled";

	private static readonly int RemasterStrengthId = Shader.PropertyToID("_RemasterStrength");

	private static bool initialized;

	private static bool enabled = true;

	private static GraphicsRemasterRunner runner;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void ResetStaticState()
	{
		initialized = false;
		enabled = true;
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
				ApplyGlobalState();
				return;
			}
			enabled = value;
			PlayerPrefs.SetInt(PrefKey, enabled ? 1 : 0);
			PlayerPrefs.Save();
			ApplyGlobalState();
		}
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
				return Enabled ? "高清：开" : "高清：关";
			}
			return Enabled ? "高清画质：开" : "高清画质：关";
		}
		if (compact)
		{
			return Enabled ? "HD: ON" : "HD: OFF";
		}
		return Enabled ? "HD Mode: ON" : "HD Mode: OFF";
	}

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
	private static void InitBeforeFirstScene()
	{
		EnsureInitialized();
		Shader.SetGlobalFloat(RemasterStrengthId, enabled ? 1f : 0f);
		if (DesktopPlatform.IsDesktop)
		{
			// Apple Silicon Metal 高清软阴影基础配置（紧贴战场范围以获得高密度锐利投影）
			QualitySettings.shadows = ShadowQuality.All;
			QualitySettings.shadowResolution = ShadowResolution.VeryHigh;
			QualitySettings.shadowCascades = 2;
			QualitySettings.shadowDistance = RemasterGameConfig.Current.combatShadowDistance;
			QualitySettings.shadowProjection = ShadowProjection.StableFit;
		}
	}

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
	private static void InitAfterFirstScene()
	{
		EnsureInitialized();
		EnsureRunner();
		ApplyGlobalState();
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

	private static void EnsureRunner()
	{
		if (runner != null)
		{
			return;
		}
		GameObject go = new GameObject("__GraphicsRemaster");
		Object.DontDestroyOnLoad(go);
		runner = go.AddComponent<GraphicsRemasterRunner>();
	}

	private static void ApplyGlobalState()
	{
		Shader.SetGlobalFloat(RemasterStrengthId, enabled ? 1f : 0f);
		if (runner != null)
		{
			runner.RefreshActiveScene();
		}
		BattleAtmosphere.NotifyGraphicsRemasterChanged();
	}

	private enum SceneVisualProfile
	{
		None,
		CombatFull3D,
		Intro3D,
		Showcase3D
	}

	private static SceneVisualProfile GetSceneProfile(string sceneName)
	{
		switch (sceneName)
		{
			case "Stage":
			case "Stage_ride":
			case "Story":
			case "Story_2":
			case "Story_3":
			case "Story_4":
			case "Ending":
				return SceneVisualProfile.CombatFull3D;
			case "Intro":
				return SceneVisualProfile.Intro3D;
			case "Result":
			case "Result_ride":
			case "Loading2":
			case "Forge":
			case "Pet":
				return SceneVisualProfile.Showcase3D;
			default:
				return SceneVisualProfile.None;
		}
	}

	private static bool ShouldAttachPostFx(Camera cam, SceneVisualProfile profile)
	{
		if (cam == null || profile == SceneVisualProfile.None)
		{
			return false;
		}
		if (cam.cullingMask == 0 || cam.depth <= -50f)
		{
			return false;
		}
		// 跳过 3D UI 覆盖层相机，保证血条、技能图标与字体绝对锐利
		if (cam.GetComponent<Cam_UI>() != null)
		{
			return false;
		}
		string nameLower = cam.name.ToLowerInvariant();
		if (nameLower.Contains("camera_ui") || nameLower.Contains("cam_gui") || nameLower.Contains("camera_bg") || nameLower.Contains("camera_2dbg"))
		{
			return false;
		}
		if (profile == SceneVisualProfile.CombatFull3D)
		{
			return !cam.orthographic;
		}
		if (profile == SceneVisualProfile.Intro3D)
		{
			return true;
		}
		if (profile == SceneVisualProfile.Showcase3D)
		{
			// Result/Result_ride/Loading2 仅对 3D 透视相机挂载；Forge/Pet 仅对主 3D 展示相机（depth < 0）挂载，不碰 depth >= 0 的 UI 相机
			if (!cam.orthographic)
			{
				return true;
			}
			return cam.depth < 0f;
		}
		return false;
	}

	private class GraphicsRemasterRunner : MonoBehaviour
	{
		private string activeSceneName = string.Empty;

		private float combatSyncTimer;

		private void Awake()
		{
			SceneManager.sceneLoaded += OnSceneLoaded;
			activeSceneName = SceneManager.GetActiveScene().name;
			RefreshActiveScene();
		}

		private void OnDestroy()
		{
			SceneManager.sceneLoaded -= OnSceneLoaded;
		}

		private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
		{
			activeSceneName = scene.name;
			combatSyncTimer = 0f;
			RefreshActiveScene();
		}

		private void Update()
		{
			if (!DesktopPlatform.IsDesktop)
			{
				return;
			}
			SceneVisualProfile profile = GetSceneProfile(activeSceneName);
			if (profile != SceneVisualProfile.CombatFull3D)
			{
				return;
			}
			combatSyncTimer -= Time.unscaledDeltaTime;
			if (combatSyncTimer <= 0f)
			{
				combatSyncTimer = 0.6f;
				SyncCombatShadowsAndInterpolation();
			}
		}

		public void RefreshActiveScene()
		{
			if (string.IsNullOrEmpty(activeSceneName))
			{
				activeSceneName = SceneManager.GetActiveScene().name;
			}

			SceneVisualProfile profile = GetSceneProfile(activeSceneName);
			Camera[] allCameras = Camera.allCameras;
			for (int i = 0; i < allCameras.Length; i++)
			{
				Camera cam = allCameras[i];
				if (cam == null)
				{
					continue;
				}
				RemasterPostFX fx = cam.GetComponent<RemasterPostFX>();
				if (ShouldAttachPostFx(cam, profile))
				{
					if (fx == null)
					{
						fx = cam.gameObject.AddComponent<RemasterPostFX>();
					}
					ConfigurePostFx(fx, profile);
					fx.enabled = GraphicsRemaster.enabled;
				}
				else if (fx != null)
				{
					fx.enabled = false;
				}
			}

			if (DesktopPlatform.IsDesktop && profile == SceneVisualProfile.CombatFull3D)
			{
				SyncCombatShadowsAndInterpolation();
				combatSyncTimer = 0.25f;
			}

			if (profile != SceneVisualProfile.CombatFull3D || !GraphicsRemaster.enabled)
			{
				RenderSettings.fog = false;
			}
			else
			{
				BattleAtmosphere.NotifyGraphicsRemasterChanged();
			}
		}

		/// <summary>
		/// 在 3D 战斗场景中动态启用 Apple Silicon Metal 实时软阴影（随高清画质开关实时 A/B 切换），
		/// 并为动态刚体启用 120Hz ProMotion 物理平滑插值（不改变物理帧率与击退手感）。
		/// </summary>
		private static void SyncCombatShadowsAndInterpolation()
		{
			bool hdOn = GraphicsRemaster.enabled;

			Light[] lights = Object.FindObjectsByType<Light>();
			for (int i = 0; i < lights.Length; i++)
			{
				Light l = lights[i];
				if (l == null || l.type != LightType.Directional)
				{
					continue;
				}
				l.shadows = hdOn ? LightShadows.Soft : LightShadows.None;
				l.shadowStrength = 0.60f;
				l.shadowBias = 0.025f;
				l.shadowNormalBias = 0.24f;
				l.shadowResolution = LightShadowResolution.VeryHigh;
			}

			ShadowCastingMode castMode = hdOn ? ShadowCastingMode.On : ShadowCastingMode.Off;
			SkinnedMeshRenderer[] skinned = Object.FindObjectsByType<SkinnedMeshRenderer>();
			for (int i = 0; i < skinned.Length; i++)
			{
				SkinnedMeshRenderer smr = skinned[i];
				if (smr != null && smr.gameObject.layer != 9)
				{
					smr.shadowCastingMode = castMode;
				}
			}

			MeshRenderer[] meshes = Object.FindObjectsByType<MeshRenderer>();
			for (int i = 0; i < meshes.Length; i++)
			{
				MeshRenderer mr = meshes[i];
				if (mr == null || mr.sharedMaterial == null || mr.sharedMaterial.shader == null)
				{
					continue;
				}
				if (mr.sharedMaterial.shader.name == "Mobile/Legacy/Lightmap/Lightmap Only")
				{
					mr.receiveShadows = hdOn;
				}
			}

			Rigidbody[] bodies = Object.FindObjectsByType<Rigidbody>();
			for (int i = 0; i < bodies.Length; i++)
			{
				Rigidbody rb = bodies[i];
				if (rb != null && !rb.isKinematic && rb.interpolation == RigidbodyInterpolation.None)
				{
					rb.interpolation = RigidbodyInterpolation.Interpolate;
				}
			}
		}

		private static void ConfigurePostFx(RemasterPostFX fx, SceneVisualProfile profile)
		{
			switch (profile)
			{
				case SceneVisualProfile.CombatFull3D:
					// 明亮通透版：高锐度 + 炫目技能辉光 + 保亮柔和高光肩部(0.82) + 零暗角
					fx.Configure(0.78f, 0.24f, 0.42f, 0.58f, 0.14f, 0.82f, 0.0f);
					break;
				case SceneVisualProfile.Intro3D:
					fx.Configure(0.80f, 0.22f, 0.34f, 0.45f, 0.10f, 0.84f, 0.0f);
					break;
				case SceneVisualProfile.Showcase3D:
					fx.Configure(0.84f, 0.20f, 0.26f, 0.42f, 0.10f, 0.84f, 0.0f);
					break;
			}
		}
	}
}

/// <summary>
/// 轻量 Built-in 3D 电影感后处理组件：
/// 1/4 + 1/8 分辨率 Dual-Filter Kawase Bloom 辉光 + CAS 对比度自适应锐化 + ACES Filmic 色调映射 + 柔和暗角。
/// 仅挂载在 3D 主相机上，单帧开销极低且零 GC 分配。
/// </summary>
[DisallowMultipleComponent]
public class RemasterPostFX : MonoBehaviour
{
	private static readonly int BloomTexId = Shader.PropertyToID("_BloomTex");

	private static readonly int BloomParamsId = Shader.PropertyToID("_BloomParams");

	private static readonly int GradeParamsId = Shader.PropertyToID("_GradeParams");

	private static readonly int BlurOffsetId = Shader.PropertyToID("_BlurOffset");

	private static Shader cachedShader;

	private Material postMat;

	private float bloomThreshold = 0.76f;

	private float bloomKnee = 0.26f;

	private float bloomIntensity = 0.44f;

	private float sharpenStrength = 0.45f;

	private float vibrance = 0.12f;

	private float filmicMix = 0.50f;

	private float vignetteStrength = 0.16f;

	public void Configure(
		float threshold,
		float knee,
		float intensity,
		float sharpen,
		float vibranceAmount,
		float filmic,
		float vignette)
	{
		bloomThreshold = threshold;
		bloomKnee = knee;
		bloomIntensity = intensity;
		sharpenStrength = sharpen;
		vibrance = vibranceAmount;
		filmicMix = filmic;
		vignetteStrength = vignette;
	}

	private bool EnsureMaterial()
	{
		if (postMat != null)
		{
			return true;
		}
		if (cachedShader == null)
		{
			cachedShader = Resources.Load<Shader>("Shaders/RemasterPostFX");
			if (cachedShader == null)
			{
				cachedShader = Shader.Find("Hidden/UndeadRemasterPostFX");
			}
		}
		if (cachedShader == null || !cachedShader.isSupported)
		{
			return false;
		}
		postMat = new Material(cachedShader);
		postMat.hideFlags = HideFlags.HideAndDontSave;
		return true;
	}

	private void OnDestroy()
	{
		if (postMat != null)
		{
			Destroy(postMat);
			postMat = null;
		}
	}

	private void OnRenderImage(RenderTexture source, RenderTexture destination)
	{
		if (!GraphicsRemaster.Enabled || source == null || !EnsureMaterial())
		{
			Graphics.Blit(source, destination);
			return;
		}

		int quarterW = Mathf.Max(16, source.width >> 2);
		int quarterH = Mathf.Max(16, source.height >> 2);
		int eighthW = Mathf.Max(8, source.width >> 3);
		int eighthH = Mathf.Max(8, source.height >> 3);

		RenderTextureFormat rtFormat = RenderTextureFormat.Default;
		RenderTexture rtQuarterA = null;
		RenderTexture rtEighth = null;
		RenderTexture rtQuarterB = null;

		try
		{
			rtQuarterA = RenderTexture.GetTemporary(quarterW, quarterH, 0, rtFormat);
			rtEighth = RenderTexture.GetTemporary(eighthW, eighthH, 0, rtFormat);
			rtQuarterB = RenderTexture.GetTemporary(quarterW, quarterH, 0, rtFormat);

			rtQuarterA.filterMode = FilterMode.Bilinear;
			rtEighth.filterMode = FilterMode.Bilinear;
			rtQuarterB.filterMode = FilterMode.Bilinear;

			postMat.SetVector(BloomParamsId, new Vector4(bloomThreshold, bloomKnee, bloomIntensity, 3.0f));
			postMat.SetVector(GradeParamsId, new Vector4(sharpenStrength, vibrance, filmicMix, vignetteStrength));

			// Pass 0: Prefilter bright slashes, fire, lightning, and specular highlights to 1/4 res
			Graphics.Blit(source, rtQuarterA, postMat, 0);

			// Pass 1: Dual-Filter Kawase downsample 1/4 -> 1/8 res
			postMat.SetFloat(BlurOffsetId, 1.35f);
			Graphics.Blit(rtQuarterA, rtEighth, postMat, 1);

			// Pass 2: Dual-Filter Kawase upsample 1/8 -> 1/4 res
			postMat.SetFloat(BlurOffsetId, 1.25f);
			Graphics.Blit(rtEighth, rtQuarterB, postMat, 2);

			// Pass 3: Single-pass full-res CAS sharpen + Bloom + Filmic ACES + Vignette
			postMat.SetTexture(BloomTexId, rtQuarterB);
			Graphics.Blit(source, destination, postMat, 3);
		}
		finally
		{
			if (rtQuarterA != null)
			{
				RenderTexture.ReleaseTemporary(rtQuarterA);
			}
			if (rtEighth != null)
			{
				RenderTexture.ReleaseTemporary(rtEighth);
			}
			if (rtQuarterB != null)
			{
				RenderTexture.ReleaseTemporary(rtQuarterB);
			}
		}
	}
}
