using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 现代宽屏与刘海/挖孔安全区适配工具。
/// 将原版 960x640（3:2）IMGUI 与 3D UI 相机保持原始比例居中映射在 Screen.safeArea 内，
/// 消除 16:9 / 20:9 全面屏上的横向拉伸变形，同时保留 3D 战斗与过场主相机的真实宽高比全屏视野。
/// </summary>
public static class ScreenAdapter
{
	public const float ReferenceWidth = 960f;

	public const float ReferenceHeight = 640f;

	public const float LogicalWidth = 480f;

	public const float LogicalHeight = 320f;

	public const float ReferenceAspect = 1.5f;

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

	private static ScreenAdapterRunner runner;

	private static Texture2D blackTex;

	private static bool isFullscreen3DScene;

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

	public static Rect NormalizedViewportRect
	{
		get
		{
			RefreshIfNeeded();
			return normalizedViewport;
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

	/// <summary>
	/// 将 3:2 UI 相机视口对齐到居中的安全区 3:2 视口。
	/// </summary>
	public static void ApplyUiCamera(Camera cam)
	{
		if (cam == null)
		{
			return;
		}
		RefreshIfNeeded();
		EnsureRunner();
		cam.rect = normalizedViewport;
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
	/// 判断指定场景是否为全屏 3D 战斗或 3D 过场场景（允许画面铺满宽屏两侧）。
	/// </summary>
	public static bool IsFullscreen3DSceneName(string sceneName)
	{
		return sceneName == "Stage"
			|| sceneName == "Story"
			|| sceneName == "Stage_ride"
			|| sceneName == "Loading"
			|| sceneName == "Story_2"
			|| sceneName == "Story_3"
			|| sceneName == "Story_4";
	}

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
	private static void AutoInitialize()
	{
		// 防止游玩与过场期间自动熄屏，并启用 4x MSAA 抗锯齿与强制各向异性过滤
		Screen.sleepTimeout = SleepTimeout.NeverSleep;
		QualitySettings.antiAliasing = 4;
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
		// 在满足 SafeArea 安全区的前提下尽量几何居中，确保全面屏左右黑边对称且不侵入挖孔/刘海区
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

	/// <summary>
	/// 跨场景常驻的视口清屏与黑边遮罩组件：
	/// 1. 挂载 depth=-100 的清屏相机，保证 3:2 视口外的宽屏边距始终清为纯黑、无帧缓冲残影；
	/// 2. 场景加载或屏幕尺寸变化时同步各相机视口；
	/// 3. 在 3:2 菜单/大地图/结算场景的 IMGUI 顶层绘制黑边遮罩，裁剪超出 0~960 边界的滑入立绘与滚动列表项。
	/// </summary>
	private class ScreenAdapterRunner : MonoBehaviour
	{
		private Camera backdropCam;

		private int lastAppliedW = -1;

		private int lastAppliedH = -1;

		private Rect lastAppliedSafe;

		private void Awake()
		{
			backdropCam = gameObject.AddComponent<Camera>();
			backdropCam.clearFlags = CameraClearFlags.SolidColor;
			backdropCam.backgroundColor = Color.black;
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
			if (cachedW != lastAppliedW || cachedH != lastAppliedH || cachedSafeArea != lastAppliedSafe)
			{
				ApplyCamerasForCurrentMode();
			}
		}

		private void ApplyForActiveScene(string sceneName)
		{
			RefreshIfNeeded();
			isFullscreen3DScene = IsFullscreen3DSceneName(sceneName);
			ApplyCamerasForCurrentMode();
		}

		private void ApplyCamerasForCurrentMode()
		{
			lastAppliedW = cachedW;
			lastAppliedH = cachedH;
			lastAppliedSafe = cachedSafeArea;

			Camera[] allCameras = Camera.allCameras;
			for (int i = 0; i < allCameras.Length; i++)
			{
				Camera c = allCameras[i];
				if (c == null || c == backdropCam)
				{
					continue;
				}
				if (isFullscreen3DScene)
				{
					// 全屏 3D 场景中仅将 3D UI 覆盖相机（Cam_UI）约束到安全区 3:2 视口，主战斗/过场相机保持全屏宽屏
					if (c.GetComponent<Cam_UI>() != null)
					{
						c.rect = normalizedViewport;
					}
					else
					{
						c.rect = new Rect(0f, 0f, 1f, 1f);
					}
				}
				else
				{
					// 3:2 菜单、世界地图、养成与结算场景中所有相机统一对齐居中 3:2 安全视口
					c.rect = normalizedViewport;
				}
			}
		}

		private void OnGUI()
		{
			// 必须在 Layout 与 Repaint 阶段均声明 GUI.depth，确保排序始终高于 CashShop(-10) 等浮层
			GUI.depth = -100;
			if (isFullscreen3DScene || Event.current.type != EventType.Repaint)
			{
				return;
			}
			RefreshIfNeeded();
			bool hasHorizontalBars = viewportX > 0.5f || (Screen.width - (viewportX + viewportW)) > 0.5f;
			bool hasVerticalBars = viewportYTop > 0.5f || (Screen.height - (viewportYTop + viewportH)) > 0.5f;
			if (!hasHorizontalBars && !hasVerticalBars)
			{
				return;
			}
			// 使用最高前景优先级（最小 GUI.depth）绘制纯黑遮幅，裁剪超出 3:2 边界的滑入立绘与横向列表项
			GUI.depth = -100;
			GUI.matrix = Matrix4x4.identity;
			GUI.color = Color.white;
			Texture2D tex = GetBlackTexture();
			if (viewportX > 0.5f)
			{
				GUI.DrawTexture(new Rect(0f, 0f, viewportX, Screen.height), tex);
			}
			float rightX = viewportX + viewportW;
			float rightW = Screen.width - rightX;
			if (rightW > 0.5f)
			{
				GUI.DrawTexture(new Rect(rightX, 0f, rightW, Screen.height), tex);
			}
			if (viewportYTop > 0.5f)
			{
				GUI.DrawTexture(new Rect(0f, 0f, Screen.width, viewportYTop), tex);
			}
			float bottomY = viewportYTop + viewportH;
			float bottomH = Screen.height - bottomY;
			if (bottomH > 0.5f)
			{
				GUI.DrawTexture(new Rect(0f, bottomY, Screen.width, bottomH), tex);
			}
		}
	}
}
