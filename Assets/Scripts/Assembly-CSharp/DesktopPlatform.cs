using UnityEngine;

/// <summary>
/// PC 桌面端（macOS / Windows / Linux）原生窗口、全屏快捷键与键位提示条总控。
/// 仅在 Standalone 桌面平台生效，完全不影响 Android 移动端构建。
/// </summary>
public static class DesktopPlatform
{
	private const string HintPrefKey = "desktop_show_key_hints";

	private static bool showKeyHints = true;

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

#if UNITY_STANDALONE && !UNITY_ANDROID && !UNITY_IOS
	private static DesktopPlatformRunner runner;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
	private static void InitBeforeScene()
	{
		showKeyHints = PlayerPrefs.GetInt(HintPrefKey, 1) != 0;
		QualitySettings.vSyncCount = 1;
		Application.targetFrameRate = 120;
	}

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
	private static void InitAfterScene()
	{
		if (runner != null)
		{
			return;
		}
		GameObject go = new GameObject("__DesktopPlatform");
		Object.DontDestroyOnLoad(go);
		runner = go.AddComponent<DesktopPlatformRunner>();
	}

	public static void ToggleFullscreen()
	{
		if (Screen.fullScreen)
		{
			Resolution native = Screen.currentResolution;
			int targetH = Mathf.Clamp(Mathf.RoundToInt(native.height * 0.78f), 720, 1080);
			int targetW = Mathf.Clamp(Mathf.RoundToInt(targetH * (16f / 9f)), 1280, Mathf.Max(1280, native.width - 80));
			Screen.SetResolution(targetW, targetH, FullScreenMode.Windowed);
		}
		else
		{
			Resolution native = Screen.currentResolution;
			Screen.SetResolution(native.width, native.height, FullScreenMode.FullScreenWindow);
		}
	}

	public static void ToggleKeyHints()
	{
		showKeyHints = !showKeyHints;
		PlayerPrefs.SetInt(HintPrefKey, showKeyHints ? 1 : 0);
		PlayerPrefs.Save();
	}

	private class DesktopPlatformRunner : MonoBehaviour
	{
		private void Update()
		{
			// Cmd+F (macOS) / Alt+Enter / F11 随时切换无边框全屏与可缩放窗口
			bool cmdHeld = Input.GetKey(KeyCode.LeftCommand) || Input.GetKey(KeyCode.RightCommand);
			bool altHeld = Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt);
			if ((cmdHeld && Input.GetKeyDown(KeyCode.F))
				|| (altHeld && Input.GetKeyDown(KeyCode.Return))
				|| Input.GetKeyDown(KeyCode.F11))
			{
				ToggleFullscreen();
			}

			// H 键切换底部极简键位提示条显示/隐藏
			if (Input.GetKeyDown(KeyCode.H))
			{
				ToggleKeyHints();
			}
		}
	}
#endif
}
