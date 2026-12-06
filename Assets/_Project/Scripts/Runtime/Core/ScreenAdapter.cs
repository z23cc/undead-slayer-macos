using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 桌面宽屏（16:10 / 16:9 / 21:9 / 32:9）与高分 Retina 安全区适配总控。
/// - 3D 战斗、3D 过场与世界大地图（Map）：主相机按真实宽屏宽高比铺满画面（最高支持 21:9 无黑边，32:9 超宽屏自动居中约束防穿帮）；
/// - 3:2 菜单、养成、结算界面及 3D HUD 覆盖相机（Cam_UI）：保持原版 960×640（3:2）等比居中不拉伸，
///   两侧以暗墨渐变 + 暖铜细边桌面画框收边，同时裁剪滑出边界的列表与立绘。
/// </summary>
public static class ScreenAdapter
{
	public const float ReferenceWidth = 960f;

	public const float ReferenceHeight = 640f;

	public const float LogicalWidth = 480f;

	public const float LogicalHeight = 320f;

	public const float ReferenceAspect = 1.5f;

	/// <summary>3D 宽屏视野上限（覆盖 2560×1080 / 3440×1440 / 3840×1600 等标准 21:9 显示器，防止 32:9 带鱼屏露边穿帮）。</summary>
	public const float Max3DAspect = 2.4f;

	private const string WideHudPrefKey = "desktop_wide_hud";

	private static bool wideHudInitialized;

	private static bool widescreenHudEnabled = true;

	private static bool isBattleHudScene;

	private static int cachedW = -1;

	private static int cachedH = -1;

	private static Rect cachedSafeArea;

	private static float scale = 1f;

	private static float viewportX;

	private static float viewportYBottom;

	private static float viewportYTop;

	private static float viewportW = ReferenceWidth;

	private static float viewportH = ReferenceHeight;

	private static Matrix4x4 guiMatrix = Matrix4x4.identity;

	private static Rect normalizedViewport = new Rect(0f, 0f, 1f, 1f);

	private static Rect widescreen3DViewport = new Rect(0f, 0f, 1f, 1f);

	private static float active3DAspect = ReferenceAspect;

	private static ScreenAdapterRunner runner;

	private static Texture2D blackTex;

	private static Texture2D frameGradTex;

	private static Texture2D trimTex;

	private static bool isFullscreen3DScene;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void ResetStaticState()
	{
		wideHudInitialized = false;
		widescreenHudEnabled = true;
		isBattleHudScene = false;
		cachedW = -1;
		cachedH = -1;
		cachedSafeArea = default(Rect);
		scale = 1f;
		viewportX = 0f;
		viewportYBottom = 0f;
		viewportYTop = 0f;
		viewportW = ReferenceWidth;
		viewportH = ReferenceHeight;
		guiMatrix = Matrix4x4.identity;
		normalizedViewport = new Rect(0f, 0f, 1f, 1f);
		widescreen3DViewport = new Rect(0f, 0f, 1f, 1f);
		active3DAspect = ReferenceAspect;
		runner = null;
		blackTex = null;
		frameGradTex = null;
		trimTex = null;
		isFullscreen3DScene = false;
	}

	public static float Scale
	{
		get
		{
			RefreshIfNeeded();
			return scale;
		}
	}

	public static float ViewportX
	{
		get
		{
			RefreshIfNeeded();
			return viewportX;
		}
	}

	public static float ViewportYBottom
	{
		get
		{
			RefreshIfNeeded();
			return viewportYBottom;
		}
	}

	public static float ViewportYTop
	{
		get
		{
			RefreshIfNeeded();
			return viewportYTop;
		}
	}

	public static float ViewportWidth
	{
		get
		{
			RefreshIfNeeded();
			return viewportW;
		}
	}

	public static float ViewportHeight
	{
		get
		{
			RefreshIfNeeded();
			return viewportH;
		}
	}

	public static float ScreenAspect
	{
		get
		{
			return (Screen.height > 0) ? ((float)Screen.width / (float)Screen.height) : ReferenceAspect;
		}
	}

	/// <summary>
	/// 当前 3D / 大地图宽屏主相机的有效宽高比（自动封顶至 <see cref="Max3DAspect"/>，与 <see cref="Widescreen3DViewportRect"/> 严格匹配）。
	/// </summary>
	public static float Active3DAspect
	{
		get
		{
			RefreshIfNeeded();
			return active3DAspect;
		}
	}

	public static Rect NormalizedViewportRect
	{
		get
		{
			RefreshIfNeeded();
			return normalizedViewport;
		}
	}

	public static Rect Widescreen3DViewportRect
	{
		get
		{
			RefreshIfNeeded();
			return widescreen3DViewport;
		}
	}

	public static Matrix4x4 GuiMatrix
	{
		get
		{
			RefreshIfNeeded();
			EnsureRunner();
			return guiMatrix;
		}
	}

	/// <summary>
	/// 将屏幕 X 像素坐标转换为 480 宽逻辑坐标系下的 X 坐标（用于音量滑条等精确拖拽）。
	/// </summary>
	public static float ScreenToLogicalX(float screenX)
	{
		RefreshIfNeeded();
		if (viewportW <= 0.001f)
		{
			return 0f;
		}
		return (screenX - viewportX) * (LogicalWidth / viewportW);
	}

	/// <summary>
	/// 计算底部横向滚动条的触发高度阈值（屏幕底部坐标系，已包含安全区底部偏移）。
	/// </summary>
	public static float GetBottomDragMaxY(float normalizedHeightRatio)
	{
		RefreshIfNeeded();
		return viewportYBottom + viewportH * normalizedHeightRatio;
	}

	public static bool WidescreenHudEnabled
	{
		get
		{
			EnsureWideHudInitialized();
			return widescreenHudEnabled;
		}
		set
		{
			EnsureWideHudInitialized();
			if (widescreenHudEnabled == value)
			{
				return;
			}
			widescreenHudEnabled = value;
			PlayerPrefs.SetInt(WideHudPrefKey, widescreenHudEnabled ? 1 : 0);
			PlayerPrefs.Save();
			if (runner != null)
			{
				runner.ForceReapplyCameras();
			}
		}
	}

	public static bool IsBattleHudWideActive
	{
		get
		{
			RefreshIfNeeded();
			return WidescreenHudEnabled && isBattleHudScene && active3DAspect > ReferenceAspect + 0.01f;
		}
	}

	/// <summary>
	/// 宽屏战斗 HUD 开启时，左右边缘 3D 控件相对原生 3:2 边界向外吸附的世界坐标偏移量（上限 0.55，兼顾 21:9 舒适视角）。
	/// </summary>
	public static float BattleHudEdgeShift
	{
		get
		{
			if (!IsBattleHudWideActive)
			{
				return 0f;
			}
			return Mathf.Clamp(active3DAspect - ReferenceAspect, 0f, 0.55f);
		}
	}

	private static void EnsureWideHudInitialized()
	{
		if (wideHudInitialized)
		{
			return;
		}
		wideHudInitialized = true;
		widescreenHudEnabled = PlayerPrefs.GetInt(WideHudPrefKey, DesktopPlatform.IsDesktop ? 1 : 0) != 0;
	}

	public static void ToggleWidescreenHud()
	{
		WidescreenHudEnabled = !WidescreenHudEnabled;
	}

	public static string GetWidescreenHudLabel(int language, bool compact = false)
	{
		if (language == 1)
		{
			if (compact)
			{
				return WidescreenHudEnabled ? "宽屏HUD:开" : "宽屏HUD:关";
			}
			return WidescreenHudEnabled ? "宽屏贴边 HUD：开" : "宽屏贴边 HUD：关";
		}
		if (compact)
		{
			return WidescreenHudEnabled ? "WideHUD:ON" : "WideHUD:OFF";
		}
		return WidescreenHudEnabled ? "Wide HUD: ON" : "Wide HUD: OFF";
	}

	/// <summary>
	/// 将 3:2 UI 相机视口对齐到居中的安全区 3:2 视口（战斗场景开启宽屏贴边 HUD 时对齐宽屏视口）。
	/// </summary>
	public static void ApplyUiCamera(Camera cam)
	{
		if (cam == null)
		{
			return;
		}
		RefreshIfNeeded();
		EnsureRunner();
		cam.rect = (IsBattleHudWideActive && cam.GetComponent<Cam_UI>() != null) ? widescreen3DViewport : normalizedViewport;
	}

	/// <summary>
	/// 以铺满整个物理屏幕的方式绘制黑幕遮罩（用于转场淡入淡出）。
	/// </summary>
	public static void DrawFullScreenTexture(Texture2D tex)
	{
		if (tex == null)
		{
			return;
		}
		Matrix4x4 prev = GUI.matrix;
		GUI.matrix = Matrix4x4.identity;
		GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), tex);
		GUI.matrix = prev;
	}

	/// <summary>
	/// 在宽屏场景弹出暂停/设置/商城窗口时，铺满物理屏幕绘制半透明暗化幕布，避免宽屏两侧保持高亮。
	/// </summary>
	public static void DrawFullScreenDim(float alpha)
	{
		if (alpha <= 0.001f)
		{
			return;
		}
		Matrix4x4 prevMat = GUI.matrix;
		Color prevColor = GUI.color;
		GUI.matrix = Matrix4x4.identity;
		GUI.color = new Color(0f, 0f, 0f, Mathf.Clamp01(alpha));
		GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), GetBlackTexture());
		GUI.color = prevColor;
		GUI.matrix = prevMat;
	}

	/// <summary>
	/// 以铺满整个物理屏幕宽度的电影上下黑边方式绘制遮幅（高度与 3:2 视口内的逻辑高度对齐）。
	/// </summary>
	public static void DrawFullScreenCinemaBars(Texture2D tex, float topLogicalHeight, float bottomLogicalHeight)
	{
		if (tex == null)
		{
			return;
		}
		RefreshIfNeeded();
		Matrix4x4 prev = GUI.matrix;
		GUI.matrix = Matrix4x4.identity;
		float topPx = viewportYTop + topLogicalHeight * 2f * scale;
		float bottomStartPx = viewportYTop + (LogicalHeight - bottomLogicalHeight) * 2f * scale;
		if (topPx > 0f)
		{
			GUI.DrawTexture(new Rect(0f, 0f, Screen.width, topPx), tex);
		}
		float bottomH = Screen.height - bottomStartPx;
		if (bottomH > 0f)
		{
			GUI.DrawTexture(new Rect(0f, bottomStartPx, Screen.width, bottomH), tex);
		}
		GUI.matrix = prev;
	}

	/// <summary>
	/// 判断指定场景是否启用真宽屏主相机视野（含 3D 战斗、3D 过场及世界大地图 Map）。
	/// </summary>
	public static bool IsFullscreen3DSceneName(string sceneName)
	{
		return sceneName == "Stage"
			|| sceneName == "Story"
			|| sceneName == "Stage_ride"
			|| sceneName == "Loading"
			|| sceneName == "Story_2"
			|| sceneName == "Story_3"
			|| sceneName == "Story_4"
			|| sceneName == "Map";
	}

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
	private static void AutoInitialize()
	{
		// 防止游玩与过场期间自动熄屏，桌面端沿用 DesktopPlatform 所选 4x/8x MSAA，移动端默认 4x MSAA
		Screen.sleepTimeout = SleepTimeout.NeverSleep;
		QualitySettings.antiAliasing = DesktopPlatform.IsDesktop ? DesktopPlatform.MsaaLevel : 4;
		QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable;
		EnsureRunner();
	}

	private static void EnsureRunner()
	{
		if (runner != null)
		{
			return;
		}
		GameObject go = new GameObject("__ScreenAdapterBackdrop");
		Object.DontDestroyOnLoad(go);
		runner = go.AddComponent<ScreenAdapterRunner>();
	}

	private static void RefreshIfNeeded()
	{
		int w = Screen.width;
		int h = Screen.height;
		if (w <= 0 || h <= 0)
		{
			return;
		}
		Rect safe = Screen.safeArea;
		if (safe.width <= 0f || safe.height <= 0f)
		{
			safe = new Rect(0f, 0f, w, h);
		}
		if (w == cachedW && h == cachedH && safe == cachedSafeArea)
		{
			return;
		}
		cachedW = w;
		cachedH = h;
		cachedSafeArea = safe;

		scale = Mathf.Min(safe.width / ReferenceWidth, safe.height / ReferenceHeight);
		viewportW = ReferenceWidth * scale;
		viewportH = ReferenceHeight * scale;
		// 在满足 SafeArea 安全区的前提下尽量几何居中，确保左右画框对称且不侵入刘海区
		viewportX = Mathf.Clamp(((float)w - viewportW) * 0.5f, safe.x, safe.xMax - viewportW);
		viewportYBottom = Mathf.Clamp(((float)h - viewportH) * 0.5f, safe.y, safe.yMax - viewportH);
		viewportYTop = h - (viewportYBottom + viewportH);

		guiMatrix = Matrix4x4.TRS(
			new Vector3(viewportX, viewportYTop, 0f),
			Quaternion.identity,
			new Vector3(scale, scale, 1f)
		);
		normalizedViewport = new Rect(
			viewportX / (float)w,
			viewportYBottom / (float)h,
			viewportW / (float)w,
			viewportH / (float)h
		);

		float rawAspect = (float)w / (float)h;
		if (rawAspect > Max3DAspect)
		{
			float wideW = (float)h * Max3DAspect;
			float wideX = ((float)w - wideW) * 0.5f;
			widescreen3DViewport = new Rect(wideX / (float)w, 0f, wideW / (float)w, 1f);
			active3DAspect = Max3DAspect;
		}
		else
		{
			widescreen3DViewport = new Rect(0f, 0f, 1f, 1f);
			active3DAspect = rawAspect;
		}
	}

	private static Texture2D GetBlackTexture()
	{
		if (blackTex == null)
		{
			blackTex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
			blackTex.SetPixel(0, 0, Color.black);
			blackTex.Apply();
		}
		return blackTex;
	}

	private static Texture2D GetFrameGradientTexture()
	{
		if (frameGradTex == null)
		{
			const int h = 64;
			frameGradTex = new Texture2D(1, h, TextureFormat.RGBA32, false);
			frameGradTex.wrapMode = TextureWrapMode.Clamp;
			frameGradTex.filterMode = FilterMode.Bilinear;
			Color edgeColor = new Color(0.035f, 0.042f, 0.062f, 1f);
			Color midColor = new Color(0.068f, 0.062f, 0.075f, 1f);
			for (int y = 0; y < h; y++)
			{
				float t = (float)y / (float)(h - 1);
				float bell = Mathf.Sin(t * Mathf.PI);
				frameGradTex.SetPixel(0, y, Color.Lerp(edgeColor, midColor, bell * 0.85f));
			}
			frameGradTex.Apply();
		}
		return frameGradTex;
	}

	private static Texture2D GetTrimTexture()
	{
		if (trimTex == null)
		{
			trimTex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
			trimTex.SetPixel(0, 0, new Color(0.62f, 0.48f, 0.25f, 0.42f));
			trimTex.Apply();
		}
		return trimTex;
	}

	/// <summary>
	/// 跨场景常驻的视口清屏与桌面画框遮幅组件：
	/// 1. 挂载 depth=-100 的清屏相机，保证有效视口外始终清屏、无帧缓冲残影；
	/// 2. 场景加载、屏幕分辨率变化或新相机动态实例化（如 CashShop）时自动同步各相机视口；
	/// 3. 在 3:2 菜单/养成/结算场景（以及 32:9 超宽屏的 21:9 3D 两侧）绘制暗墨渐变桌面画框与暖铜细边，
	///    同时裁剪超出 3:2 边界的滑入立绘与横向列表项。
	/// </summary>
	private class ScreenAdapterRunner : MonoBehaviour
	{
		private Camera backdropCam;

		private int lastAppliedW = -1;

		private int lastAppliedH = -1;

		private Rect lastAppliedSafe;

		private int lastCameraCount = -1;

		private void Awake()
		{
			backdropCam = gameObject.AddComponent<Camera>();
			backdropCam.clearFlags = CameraClearFlags.SolidColor;
			backdropCam.backgroundColor = new Color(0.035f, 0.042f, 0.062f, 1f);
			backdropCam.cullingMask = 0;
			backdropCam.depth = -100f;
			backdropCam.rect = new Rect(0f, 0f, 1f, 1f);
			backdropCam.useOcclusionCulling = false;
			backdropCam.allowHDR = false;
			backdropCam.allowMSAA = false;

			SceneManager.sceneLoaded += OnSceneLoaded;
			ApplyForActiveScene(SceneManager.GetActiveScene().name);
		}

		private void OnDestroy()
		{
			SceneManager.sceneLoaded -= OnSceneLoaded;
		}

		private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
		{
			ApplyForActiveScene(scene.name);
		}

		private void Update()
		{
			RefreshIfNeeded();
			if (cachedW != lastAppliedW
				|| cachedH != lastAppliedH
				|| cachedSafeArea != lastAppliedSafe
				|| Camera.allCamerasCount != lastCameraCount)
			{
				ApplyCamerasForCurrentMode();
			}
		}

		private void ApplyForActiveScene(string sceneName)
		{
			RefreshIfNeeded();
			isFullscreen3DScene = IsFullscreen3DSceneName(sceneName);
			isBattleHudScene = (sceneName == "Stage" || sceneName == "Story");
			ApplyCamerasForCurrentMode();
		}

		public void ForceReapplyCameras()
		{
			RefreshIfNeeded();
			ApplyCamerasForCurrentMode();
		}

		private void ApplyCamerasForCurrentMode()
		{
			lastAppliedW = cachedW;
			lastAppliedH = cachedH;
			lastAppliedSafe = cachedSafeArea;

			Camera[] allCameras = Camera.allCameras;
			lastCameraCount = allCameras.Length;
			for (int i = 0; i < allCameras.Length; i++)
			{
				Camera c = allCameras[i];
				if (c == null || c == backdropCam)
				{
					continue;
				}
				if (isFullscreen3DScene)
				{
					// 宽屏 3D/大地图场景：战斗内 3D HUD 相机可按设置扩展为宽屏贴边投影，其余场景保持居中 3:2
					Cam_UI camUi = c.GetComponent<Cam_UI>();
					if (camUi != null)
					{
						c.rect = IsBattleHudWideActive ? widescreen3DViewport : normalizedViewport;
						camUi.SyncProjection();
					}
					else
					{
						c.rect = widescreen3DViewport;
					}
				}
				else
				{
					// 3:2 菜单、养成与结算场景中所有相机统一对齐居中 3:2 安全视口
					c.rect = normalizedViewport;
					Cam_UI camUi = c.GetComponent<Cam_UI>();
					if (camUi != null)
					{
						camUi.SyncProjection();
					}
				}
			}
		}

		private void OnGUI()
		{
			// 必须在 Layout 与 Repaint 阶段均声明 GUI.depth，确保排序始终高于 CashShop(-10) 等浮层
			GUI.depth = -100;
			if (Event.current.type != EventType.Repaint)
			{
				return;
			}
			RefreshIfNeeded();

			float leftX;
			float rightX;
			float topY;
			float bottomY;
			if (isFullscreen3DScene)
			{
				if (widescreen3DViewport.x <= 0.001f && widescreen3DViewport.y <= 0.001f)
				{
					return;
				}
				leftX = widescreen3DViewport.x * Screen.width;
				rightX = widescreen3DViewport.xMax * Screen.width;
				topY = (1f - widescreen3DViewport.yMax) * Screen.height;
				bottomY = (1f - widescreen3DViewport.y) * Screen.height;
			}
			else
			{
				leftX = viewportX;
				rightX = viewportX + viewportW;
				topY = viewportYTop;
				bottomY = viewportYTop + viewportH;
			}

			bool hasLeft = leftX > 0.5f;
			bool hasRight = (Screen.width - rightX) > 0.5f;
			bool hasTop = topY > 0.5f;
			bool hasBottom = (Screen.height - bottomY) > 0.5f;
			if (!hasLeft && !hasRight && !hasTop && !hasBottom)
			{
				return;
			}

			GUI.depth = -100;
			GUI.matrix = Matrix4x4.identity;
			GUI.color = Color.white;
			Texture2D frameTex = GetFrameGradientTexture();
			Texture2D trim = GetTrimTexture();
			float trimWidth = Mathf.Max(1f, Mathf.Round(Screen.height / 720f));

			if (hasLeft)
			{
				GUI.DrawTexture(new Rect(0f, 0f, leftX, Screen.height), frameTex);
				GUI.DrawTexture(new Rect(leftX - trimWidth, topY, trimWidth, bottomY - topY), trim);
			}
			if (hasRight)
			{
				GUI.DrawTexture(new Rect(rightX, 0f, Screen.width - rightX, Screen.height), frameTex);
				GUI.DrawTexture(new Rect(rightX, topY, trimWidth, bottomY - topY), trim);
			}
			if (hasTop)
			{
				GUI.DrawTexture(new Rect(0f, 0f, Screen.width, topY), frameTex);
				GUI.DrawTexture(new Rect(leftX, topY - trimWidth, rightX - leftX, trimWidth), trim);
			}
			if (hasBottom)
			{
				GUI.DrawTexture(new Rect(0f, bottomY, Screen.width, Screen.height - bottomY), frameTex);
				GUI.DrawTexture(new Rect(leftX, bottomY, rightX - leftX, trimWidth), trim);
			}
		}
	}
}
