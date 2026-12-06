using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// PC 桌面端（macOS / Windows / Linux）原生分辨率适配、显示模式持久化、全屏快捷键与键位提示条总控。
/// 基于 Unity 6 <see cref="Screen.mainWindowDisplayInfo"/> 正确处理 macOS Retina 物理像素与安全工作区（避开菜单栏/程序坞/刘海），
/// 支持常用桌面分辨率档位（16:9 / 16:10 / 3:2 无黑边 / 21:9 / 显示器原生）切换及窗口拖拽尺寸记忆。
/// </summary>
public static class DesktopPlatform
{
	private const string HintPrefKey = "desktop_show_key_hints";

	private const string DisplayInitPrefKey = "desktop_display_init_v2";

	private const string FullscreenPrefKey = "desktop_fullscreen";

	private const string WindowWidthPrefKey = "desktop_window_w";

	private const string WindowHeightPrefKey = "desktop_window_h";

	private const string MsaaPrefKey = "desktop_msaa";

	private const string FpsCapPrefKey = "desktop_fps_cap";

	private const string PerfHudPrefKey = "desktop_perf_hud";

	private const int MinWindowWidth = 960;

	private const int MinWindowHeight = 640;

	public struct ResolutionPreset
	{
		public int width;

		public int height;

		public string tag;

		public ResolutionPreset(int w, int h, string labelTag)
		{
			width = w;
			height = h;
			tag = labelTag;
		}
	}

	private static bool showKeyHints = true;

	private static int savedWindowWidth = 1440;

	private static int savedWindowHeight = 900;

	private static int msaaLevel = 8;

	private static int fpsCap = 120;

	private static bool showPerfHud;

	public static int MsaaLevel
	{
		get { return msaaLevel; }
	}

	public static int FpsCap
	{
		get { return fpsCap; }
	}

	public static bool ShowPerfHud
	{
		get { return showPerfHud; }
	}

	public static bool IsDesktop
	{
		get
		{
#if UNITY_STANDALONE && !UNITY_ANDROID && !UNITY_IOS
			return true;
#else
			return false;
#endif
		}
	}

	public static bool ShowKeyHints
	{
		get { return showKeyHints; }
	}

	public static bool IsFullscreen
	{
		get { return Screen.fullScreenMode != FullScreenMode.Windowed; }
	}

#if UNITY_STANDALONE && !UNITY_ANDROID && !UNITY_IOS
	private static readonly ResolutionPreset[] StandardPresets = new ResolutionPreset[]
	{
		new ResolutionPreset(1280, 720, "16:9"),
		new ResolutionPreset(1280, 800, "16:10"),
		new ResolutionPreset(1440, 900, "16:10"),
		new ResolutionPreset(1440, 960, "3:2"),
		new ResolutionPreset(1600, 900, "16:9"),
		new ResolutionPreset(1680, 1050, "16:10"),
		new ResolutionPreset(1920, 1080, "16:9"),
		new ResolutionPreset(1920, 1200, "16:10"),
		new ResolutionPreset(1920, 1280, "3:2"),
		new ResolutionPreset(2160, 1440, "3:2"),
		new ResolutionPreset(2560, 1440, "16:9"),
		new ResolutionPreset(2560, 1600, "16:10"),
		new ResolutionPreset(2880, 1800, "16:10"),
		new ResolutionPreset(3440, 1440, "21:9"),
		new ResolutionPreset(3840, 2160, "16:9")
	};

	private static DesktopPlatformRunner runner;

	private static bool quitHookRegistered;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void ResetStaticState()
	{
		if (quitHookRegistered)
		{
			Application.wantsToQuit -= HandleMacOSWantsToQuit;
			quitHookRegistered = false;
		}
		runner = null;
		showKeyHints = true;
		savedWindowWidth = 1440;
		savedWindowHeight = 900;
		msaaLevel = 8;
		fpsCap = 120;
		showPerfHud = false;
	}

	private static bool HandleMacOSWantsToQuit()
	{
		// macOS Cmd+Q 或窗口关闭前强制落盘 PlayerPrefs，确保存档与偏好零丢失
		PlayerPrefs.Save();
		return true;
	}

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
	private static void InitBeforeScene()
	{
		RemasterGameConfig cfg = RemasterGameConfig.Current;
		savedWindowWidth = cfg.defaultWindowWidth;
		savedWindowHeight = cfg.defaultWindowHeight;
		showKeyHints = PlayerPrefs.GetInt(HintPrefKey, 1) != 0;
		msaaLevel = (PlayerPrefs.GetInt(MsaaPrefKey, cfg.defaultMsaaLevel) >= 8) ? 8 : 4;
		int savedFps = PlayerPrefs.GetInt(FpsCapPrefKey, cfg.defaultTargetFps);
		fpsCap = (savedFps == 60 || savedFps == 120 || savedFps == 0) ? savedFps : 120;
		showPerfHud = PlayerPrefs.GetInt(PerfHudPrefKey, 0) != 0;
		if (!quitHookRegistered)
		{
			Application.wantsToQuit += HandleMacOSWantsToQuit;
			quitHookRegistered = true;
		}
		ApplyGraphicsQualitySettings();
	}

	private static void ApplyGraphicsQualitySettings()
	{
		QualitySettings.antiAliasing = msaaLevel;
		if (fpsCap == 120)
		{
			QualitySettings.vSyncCount = 1;
			Application.targetFrameRate = 120;
		}
		else if (fpsCap == 60)
		{
			QualitySettings.vSyncCount = 0;
			Application.targetFrameRate = 60;
		}
		else
		{
			QualitySettings.vSyncCount = 0;
			Application.targetFrameRate = -1;
		}
	}

	public static void ToggleMsaa()
	{
		msaaLevel = (msaaLevel >= 8) ? 4 : 8;
		PlayerPrefs.SetInt(MsaaPrefKey, msaaLevel);
		PlayerPrefs.Save();
		ApplyGraphicsQualitySettings();
	}

	public static void CycleFpsCap()
	{
		if (fpsCap == 120)
		{
			fpsCap = 60;
		}
		else if (fpsCap == 60)
		{
			fpsCap = 0;
		}
		else
		{
			fpsCap = 120;
		}
		PlayerPrefs.SetInt(FpsCapPrefKey, fpsCap);
		PlayerPrefs.Save();
		ApplyGraphicsQualitySettings();
	}

	public static void TogglePerfHud()
	{
		showPerfHud = !showPerfHud;
		PlayerPrefs.SetInt(PerfHudPrefKey, showPerfHud ? 1 : 0);
		PlayerPrefs.Save();
	}

	public static string GetMsaaLabel(int language)
	{
		return "MSAA " + msaaLevel + "x";
	}

	public static string GetFpsCapLabel(int language)
	{
		if (fpsCap == 0)
		{
			return (language == 1) ? "帧率:不限" : "FPS:Max";
		}
		return fpsCap + " FPS";
	}

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
	private static void InitAfterScene()
	{
		ApplySavedOrDefaultDisplay();
		if (runner != null)
		{
			return;
		}
		GameObject go = new GameObject("__DesktopPlatform");
		Object.DontDestroyOnLoad(go);
		runner = go.AddComponent<DesktopPlatformRunner>();
	}

	/// <summary>
	/// 获取当前主窗口所在显示器的物理像素分辨率与安全工作区（自动避开 macOS 菜单栏与 Dock）。
	/// </summary>
	public static void GetDisplayMetrics(out int nativeW, out int nativeH, out RectInt workArea)
	{
		DisplayInfo info = Screen.mainWindowDisplayInfo;
		nativeW = info.width;
		nativeH = info.height;
		workArea = info.workArea;

		if (nativeW <= 0 || nativeH <= 0)
		{
			Resolution cur = Screen.currentResolution;
			nativeW = Mathf.Max(MinWindowWidth, cur.width);
			nativeH = Mathf.Max(MinWindowHeight, cur.height);
		}
		if (workArea.width <= 0 || workArea.height <= 0)
		{
			workArea = new RectInt(0, 0, nativeW, nativeH);
		}
	}

	/// <summary>
	/// 结合当前显示器工作区（兼容 1× 常规屏与 2× Retina 屏）计算舒适的默认桌面窗口尺寸（约占工作区 80%）。
	/// </summary>
	private static void ComputeRecommendedWindowSize(int nativeW, int nativeH, RectInt workArea, out int targetW, out int targetH)
	{
		int maxW = Mathf.Max(MinWindowWidth, workArea.width - 32);
		int maxH = Mathf.Max(MinWindowHeight, workArea.height - 48);

		// 保留显示器本身主流比例（16:10 MacBook 或 16:9 外接屏），超宽屏窗口默认以 16:9 呈现
		float monitorAspect = (nativeH > 0) ? ((float)nativeW / (float)nativeH) : (16f / 10f);
		float targetAspect = Mathf.Clamp(monitorAspect, 1.5f, 16f / 9f);

		int candidateH = Mathf.RoundToInt(maxH * 0.84f);
		int candidateW = Mathf.RoundToInt(candidateH * targetAspect);
		if (candidateW > maxW)
		{
			candidateW = Mathf.RoundToInt(maxW * 0.90f);
			candidateH = Mathf.RoundToInt(candidateW / targetAspect);
		}

		targetW = MakeEven(Mathf.Clamp(candidateW, MinWindowWidth, maxW));
		targetH = MakeEven(Mathf.Clamp(candidateH, MinWindowHeight, maxH));
	}

	private static int MakeEven(int v)
	{
		return (v & ~1);
	}

	private static void ApplySavedOrDefaultDisplay()
	{
		int nativeW;
		int nativeH;
		RectInt workArea;
		GetDisplayMetrics(out nativeW, out nativeH, out workArea);

		int recW;
		int recH;
		ComputeRecommendedWindowSize(nativeW, nativeH, workArea, out recW, out recH);

		if (PlayerPrefs.GetInt(DisplayInitPrefKey, 0) == 0)
		{
			savedWindowWidth = recW;
			savedWindowHeight = recH;
			PlayerPrefs.SetInt(DisplayInitPrefKey, 1);
			PlayerPrefs.SetInt(FullscreenPrefKey, 0);
			PlayerPrefs.SetInt(WindowWidthPrefKey, savedWindowWidth);
			PlayerPrefs.SetInt(WindowHeightPrefKey, savedWindowHeight);
			PlayerPrefs.Save();
			ApplyWindowedResolution(savedWindowWidth, savedWindowHeight, false);
			return;
		}

		bool wantFullscreen = PlayerPrefs.GetInt(FullscreenPrefKey, 0) != 0;
		savedWindowWidth = PlayerPrefs.GetInt(WindowWidthPrefKey, recW);
		savedWindowHeight = PlayerPrefs.GetInt(WindowHeightPrefKey, recH);
		ClampWindowToWorkArea(ref savedWindowWidth, ref savedWindowHeight, workArea);

		if (wantFullscreen)
		{
			Screen.SetResolution(nativeW, nativeH, FullScreenMode.FullScreenWindow);
		}
		else
		{
			ApplyWindowedResolution(savedWindowWidth, savedWindowHeight, false);
		}
	}

	private static void ClampWindowToWorkArea(ref int w, ref int h, RectInt workArea)
	{
		int maxW = Mathf.Max(MinWindowWidth, workArea.width);
		int maxH = Mathf.Max(MinWindowHeight, workArea.height);
		w = MakeEven(Mathf.Clamp(w, MinWindowWidth, maxW));
		h = MakeEven(Mathf.Clamp(h, MinWindowHeight, maxH));
	}

	/// <summary>
	/// 返回适用于当前显示器的桌面窗口分辨率档位（按面积升序去重，自动剔除超出工作区的尺寸，并补充适配当前屏的 3:2 无黑边档位）。
	/// </summary>
	public static List<ResolutionPreset> GetAvailableWindowPresets()
	{
		int nativeW;
		int nativeH;
		RectInt workArea;
		GetDisplayMetrics(out nativeW, out nativeH, out workArea);

		int maxW = Mathf.Max(MinWindowWidth, workArea.width);
		int maxH = Mathf.Max(MinWindowHeight, workArea.height);

		List<ResolutionPreset> list = new List<ResolutionPreset>(16);
		for (int i = 0; i < StandardPresets.Length; i++)
		{
			ResolutionPreset p = StandardPresets[i];
			if (p.width <= maxW && p.height <= maxH)
			{
				AddUniquePreset(list, p);
			}
		}

		// 补充当前显示器推荐默认窗口尺寸
		int recW;
		int recH;
		ComputeRecommendedWindowSize(nativeW, nativeH, workArea, out recW, out recH);
		AddUniquePreset(list, new ResolutionPreset(recW, recH, FormatAspectTag(recW, recH)));

		// 补充基于当前工作区高度 84% 的高分 3:2 无黑边窗口档位（尤其适合 2x Retina 屏）
		int borderlessH = MakeEven(Mathf.Clamp(Mathf.RoundToInt(maxH * 0.84f), MinWindowHeight, maxH));
		int borderlessW = MakeEven(Mathf.RoundToInt(borderlessH * 1.5f));
		if (borderlessW > maxW)
		{
			borderlessW = MakeEven(maxW);
			borderlessH = MakeEven(Mathf.RoundToInt(borderlessW / 1.5f));
		}
		if (borderlessW >= MinWindowWidth && borderlessH >= MinWindowHeight)
		{
			AddUniquePreset(list, new ResolutionPreset(borderlessW, borderlessH, "3:2"));
		}

		list.Sort((a, b) =>
		{
			long areaA = (long)a.width * (long)a.height;
			long areaB = (long)b.width * (long)b.height;
			int cmp = areaA.CompareTo(areaB);
			return (cmp != 0) ? cmp : a.width.CompareTo(b.width);
		});
		return list;
	}

	private static void AddUniquePreset(List<ResolutionPreset> list, ResolutionPreset candidate)
	{
		for (int i = 0; i < list.Count; i++)
		{
			if (Mathf.Abs(list[i].width - candidate.width) <= 24 && Mathf.Abs(list[i].height - candidate.height) <= 24)
			{
				return;
			}
		}
		list.Add(candidate);
	}

	private static string FormatAspectTag(int w, int h)
	{
		if (h <= 0)
		{
			return string.Empty;
		}
		float r = (float)w / (float)h;
		if (Mathf.Abs(r - 1.5f) < 0.03f)
		{
			return "3:2";
		}
		if (Mathf.Abs(r - 1.6f) < 0.04f)
		{
			return "16:10";
		}
		if (Mathf.Abs(r - (16f / 9f)) < 0.04f)
		{
			return "16:9";
		}
		if (r > 2.15f)
		{
			return "21:9";
		}
		return string.Empty;
	}

	public static void ToggleFullscreen()
	{
		int nativeW;
		int nativeH;
		RectInt workArea;
		GetDisplayMetrics(out nativeW, out nativeH, out workArea);

		if (IsFullscreen)
		{
			int w = savedWindowWidth;
			int h = savedWindowHeight;
			if (w < MinWindowWidth || h < MinWindowHeight)
			{
				ComputeRecommendedWindowSize(nativeW, nativeH, workArea, out w, out h);
			}
			ClampWindowToWorkArea(ref w, ref h, workArea);
			ApplyWindowedResolution(w, h, true);
		}
		else
		{
			if (Screen.width >= MinWindowWidth && Screen.height >= MinWindowHeight)
			{
				savedWindowWidth = Screen.width;
				savedWindowHeight = Screen.height;
				PlayerPrefs.SetInt(WindowWidthPrefKey, savedWindowWidth);
				PlayerPrefs.SetInt(WindowHeightPrefKey, savedWindowHeight);
			}
			PlayerPrefs.SetInt(DisplayInitPrefKey, 1);
			PlayerPrefs.SetInt(FullscreenPrefKey, 1);
			PlayerPrefs.Save();
			Screen.SetResolution(nativeW, nativeH, FullScreenMode.FullScreenWindow);
		}
	}

	/// <summary>
	/// 切换到下一个（或上一个）桌面窗口分辨率档位；若当前处于全屏模式，将切入对应分辨率的窗口模式。
	/// </summary>
	public static void CycleResolution(int delta = 1)
	{
		List<ResolutionPreset> presets = GetAvailableWindowPresets();
		if (presets.Count == 0)
		{
			return;
		}

		int curW = IsFullscreen ? savedWindowWidth : Screen.width;
		int curH = IsFullscreen ? savedWindowHeight : Screen.height;

		int closestIndex = 0;
		long bestDiff = long.MaxValue;
		for (int i = 0; i < presets.Count; i++)
		{
			long dw = presets[i].width - curW;
			long dh = presets[i].height - curH;
			long diff = dw * dw + dh * dh;
			if (diff < bestDiff)
			{
				bestDiff = diff;
				closestIndex = i;
			}
		}

		int nextIndex = (closestIndex + delta) % presets.Count;
		if (nextIndex < 0)
		{
			nextIndex += presets.Count;
		}
		ResolutionPreset next = presets[nextIndex];
		ApplyWindowedResolution(next.width, next.height, true);
	}

	private static void ApplyWindowedResolution(int w, int h, bool savePrefs)
	{
		int nativeW;
		int nativeH;
		RectInt workArea;
		GetDisplayMetrics(out nativeW, out nativeH, out workArea);
		ClampWindowToWorkArea(ref w, ref h, workArea);

		savedWindowWidth = w;
		savedWindowHeight = h;
		if (savePrefs)
		{
			PlayerPrefs.SetInt(DisplayInitPrefKey, 1);
			PlayerPrefs.SetInt(FullscreenPrefKey, 0);
			PlayerPrefs.SetInt(WindowWidthPrefKey, w);
			PlayerPrefs.SetInt(WindowHeightPrefKey, h);
			PlayerPrefs.Save();
		}
		Screen.SetResolution(w, h, FullScreenMode.Windowed);
	}

	public static string GetDisplayModeLabel(int language, bool compact = false)
	{
		if (IsFullscreen)
		{
			if (compact)
			{
				return (language == 1) ? "全屏模式" : "Fullscreen";
			}
			return (language == 1) ? "显示: 全屏" : "Mode: Full";
		}
		if (compact)
		{
			return (language == 1) ? "窗口模式" : "Windowed";
		}
		return (language == 1) ? "显示: 窗口" : "Mode: Win";
	}

	public static string GetResolutionLabel(int language, bool compact = false)
	{
		int w = Screen.width;
		int h = Screen.height;
		string aspectTag = FormatAspectTag(w, h);
		if (IsFullscreen)
		{
			if (compact)
			{
				return ((language == 1) ? "原生 " : "Native ") + w + "x" + h;
			}
			return ((language == 1) ? "原生 " : "Native ") + w + "x" + h;
		}
		if (!string.IsNullOrEmpty(aspectTag) && !compact)
		{
			return w + "x" + h + " (" + aspectTag + ")";
		}
		return w + "x" + h + (string.IsNullOrEmpty(aspectTag) ? string.Empty : (" " + aspectTag));
	}

	public static void ToggleKeyHints()
	{
		showKeyHints = !showKeyHints;
		PlayerPrefs.SetInt(HintPrefKey, showKeyHints ? 1 : 0);
		PlayerPrefs.Save();
	}

	private class DesktopPlatformRunner : MonoBehaviour
	{
		private int lastObservedW = -1;

		private int lastObservedH = -1;

		private float pendingSaveTimer = -1f;

		private float fpsAccumTime;

		private int fpsAccumFrames;

		private float displayedFps = 120f;

		private float displayedMs = 8.3f;

		private string cachedHudText = string.Empty;

		private Texture2D hudBgTex;

		private GUIStyle hudStyle;

		private int hudCachedHeight = -1;

		private void OnDestroy()
		{
			if (hudBgTex != null)
			{
				Destroy(hudBgTex);
			}
		}

		private void OnApplicationFocus(bool hasFocus)
		{
			// 切换至其他桌面应用时自动静音，且在实时战斗中自动呼出暂停菜单，防止后台挨打
			AudioListener.pause = !hasFocus;
			if (!hasFocus && Time.timeScale > 0f)
			{
				string sceneName = SceneManager.GetActiveScene().name;
				if (sceneName == "Stage" || sceneName == "Stage_ride")
				{
					GameObject uiObj = GameObject.FindWithTag("ui");
					if (uiObj != null)
					{
						UI_Ingame ingame = uiObj.GetComponent<UI_Ingame>();
						if (ingame != null)
						{
							ingame.PauseOn();
						}
					}
				}
			}
		}

		private void Update()
		{
			AutoUpdater.PollMainThread();

			// Cmd+F (macOS) / Alt+Enter / F11 随时切换无边框全屏与可缩放窗口
			bool cmdHeld = Input.GetKey(KeyCode.LeftCommand) || Input.GetKey(KeyCode.RightCommand);
			bool altHeld = Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt);
			if ((cmdHeld && Input.GetKeyDown(KeyCode.F))
				|| (altHeld && Input.GetKeyDown(KeyCode.Return))
				|| Input.GetKeyDown(KeyCode.F11))
			{
				ToggleFullscreen();
				lastObservedW = Screen.width;
				lastObservedH = Screen.height;
				pendingSaveTimer = -1f;
				return;
			}

			// H 键切换底部极简键位提示条显示/隐藏
			if (Input.GetKeyDown(KeyCode.H))
			{
				ToggleKeyHints();
			}

			// F3 键切换左上角极简性能监视条（FPS / 帧时间 / 分辨率 / MSAA）
			if (Input.GetKeyDown(KeyCode.F3))
			{
				TogglePerfHud();
			}

			if (showPerfHud)
			{
				fpsAccumTime += Time.unscaledDeltaTime;
				fpsAccumFrames++;
				if (fpsAccumTime >= 0.25f)
				{
					displayedFps = fpsAccumFrames / fpsAccumTime;
					displayedMs = (displayedFps > 0.01f) ? (1000f / displayedFps) : 0f;
					fpsAccumTime = 0f;
					fpsAccumFrames = 0;
					cachedHudText = Mathf.RoundToInt(displayedFps) + " FPS  |  "
						+ displayedMs.ToString("F1") + " ms  |  "
						+ Screen.width + "x" + Screen.height
						+ "  |  MSAA " + msaaLevel + "x"
						+ (GraphicsRemaster.Enabled ? "  |  HD" : "  |  Classic");
				}
			}

			// 窗口模式下自动记忆用户鼠标拖拽后的窗口尺寸（0.6 秒防抖持久化）
			if (!IsFullscreen && Screen.width >= MinWindowWidth && Screen.height >= MinWindowHeight)
			{
				if (lastObservedW < 0)
				{
					lastObservedW = Screen.width;
					lastObservedH = Screen.height;
				}
				else if (Screen.width != lastObservedW || Screen.height != lastObservedH)
				{
					lastObservedW = Screen.width;
					lastObservedH = Screen.height;
					savedWindowWidth = lastObservedW;
					savedWindowHeight = lastObservedH;
					pendingSaveTimer = 0.6f;
				}
				else if (pendingSaveTimer > 0f)
				{
					pendingSaveTimer -= Time.unscaledDeltaTime;
					if (pendingSaveTimer <= 0f)
					{
						pendingSaveTimer = -1f;
						PlayerPrefs.SetInt(DisplayInitPrefKey, 1);
						PlayerPrefs.SetInt(FullscreenPrefKey, 0);
						PlayerPrefs.SetInt(WindowWidthPrefKey, savedWindowWidth);
						PlayerPrefs.SetInt(WindowHeightPrefKey, savedWindowHeight);
						PlayerPrefs.Save();
					}
				}
			}
			else
			{
				pendingSaveTimer = -1f;
			}
		}

		private void OnGUI()
		{
			if (!showPerfHud || Event.current.type != EventType.Repaint)
			{
				return;
			}
			if (string.IsNullOrEmpty(cachedHudText))
			{
				cachedHudText = Screen.width + "x" + Screen.height + "  |  MSAA " + msaaLevel + "x";
			}
			if (hudBgTex == null)
			{
				hudBgTex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
				hudBgTex.SetPixel(0, 0, Color.white);
				hudBgTex.Apply();
			}
			if (hudStyle == null || hudCachedHeight != Screen.height)
			{
				hudCachedHeight = Screen.height;
				hudStyle = new GUIStyle(GUI.skin.label);
				hudStyle.alignment = TextAnchor.MiddleLeft;
				hudStyle.fontSize = Mathf.Clamp(Mathf.RoundToInt(Screen.height * 0.016f), 13, 34);
				hudStyle.normal.textColor = new Color(0.88f, 0.96f, 0.82f, 0.96f);
			}
			GUI.depth = -150;
			GUI.matrix = Matrix4x4.identity;
			Vector2 contentSize = hudStyle.CalcSize(new GUIContent(cachedHudText));
			float padX = Mathf.Max(10f, Screen.height * 0.012f);
			float padY = Mathf.Max(5f, Screen.height * 0.006f);
			float margin = Mathf.Max(10f, Screen.height * 0.012f);
			Rect bgRect = new Rect(margin, margin, contentSize.x + padX * 2f, contentSize.y + padY * 2f);
			GUI.color = new Color(0.03f, 0.04f, 0.07f, 0.72f);
			GUI.DrawTexture(bgRect, hudBgTex);
			GUI.color = Color.white;
			GUI.Label(new Rect(bgRect.x + padX, bgRect.y + padY, contentSize.x, contentSize.y), cachedHudText, hudStyle);
		}
	}
#else
	public static void ToggleMsaa()
	{
	}

	public static void CycleFpsCap()
	{
	}

	public static void TogglePerfHud()
	{
	}

	public static string GetMsaaLabel(int language)
	{
		return string.Empty;
	}

	public static string GetFpsCapLabel(int language)
	{
		return string.Empty;
	}
	public static void ToggleFullscreen()
	{
	}

	public static void CycleResolution(int delta = 1)
	{
	}

	public static string GetDisplayModeLabel(int language, bool compact = false)
	{
		return string.Empty;
	}

	public static string GetResolutionLabel(int language, bool compact = false)
	{
		return string.Empty;
	}

	public static void ToggleKeyHints()
	{
	}
#endif
}
