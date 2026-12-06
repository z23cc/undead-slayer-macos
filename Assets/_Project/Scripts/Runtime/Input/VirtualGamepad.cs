using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// macOS 桌面端键鼠与实体手柄统一输入控制器（默认开启）：
/// - WASD / 方向键 / 手柄左摇杆：360° 走位与马战变道；
/// - Space / LeftShift / 鼠标右键 / 手柄 B/RB：精准翻滚闪避（马战为跳跃）；
/// - J / 手柄 A：长按 EX 蓄力，QTE 窗口期点按触发二/三段追击（底部脉冲提示「[J] 追击!」）；
/// - K / E / L / 手柄 X/Y：擒拿突进处决（SP >= 50）；
/// - 1~5：主角技能（副将上场时 1 为副将绝杀）、Q：切换副将、R/F：召唤战马与飞鹰；
/// - 鼠标左键可直接点击 3D HUD 技能/副将/宠物/暂停图标；H 键切换底部极简键位提示条显隐。
/// </summary>
public static class VirtualGamepad
{
	private const string PrefKey = "macos_kb_pad_enabled";

	private static bool initialized;

	private static bool gamepadModeEnabled = true;

	private static VirtualGamepadRunner runner;

	private static Font cachedUiFont;

	private static Cha_Control activeHero;

	private static Cha_Control_ride_horse activeHorse;

	private static Vector2 moveVector;

	private static bool dodgePending;

	private static bool grabPending;

	private static bool jumpPending;

	private static bool exQteTapPending;

	private static bool chargeHeld;

	private static bool prevChargeHeld;

	private static bool chargeJustReleased;

	public static bool GamepadModeEnabled
	{
		get
		{
			EnsureInitialized();
			return gamepadModeEnabled;
		}
		set
		{
			EnsureInitialized();
			if (gamepadModeEnabled == value)
			{
				return;
			}
			gamepadModeEnabled = value;
			PlayerPrefs.SetInt(PrefKey, gamepadModeEnabled ? 1 : 0);
			PlayerPrefs.Save();
			ResetInputs();
		}
	}

	public static bool IsActiveInGameplay
	{
		get
		{
			if (!GamepadModeEnabled || Time.timeScale <= 0.01f)
			{
				return false;
			}
			if (activeHero != null && activeHero.isActiveAndEnabled && activeHero.IsGamepadControllable)
			{
				return true;
			}
			if (activeHorse != null && activeHorse.isActiveAndEnabled && activeHorse.IsGamepadControllable)
			{
				return true;
			}
			return false;
		}
	}

	public static Vector2 MoveVector
	{
		get { return moveVector; }
	}

	public static bool ChargeHeld
	{
		get { return chargeHeld; }
	}

	public static bool ChargeJustReleased
	{
		get { return chargeJustReleased; }
	}

	public static void Toggle()
	{
		GamepadModeEnabled = !GamepadModeEnabled;
	}

	public static string GetToggleLabel(int language, bool compact = false)
	{
		if (language == 1)
		{
			if (compact)
			{
				return GamepadModeEnabled ? "键鼠：开" : "键鼠：关";
			}
			return GamepadModeEnabled ? "键鼠操控：开" : "键鼠操控：关";
		}
		if (compact)
		{
			return GamepadModeEnabled ? "KB: ON" : "KB: OFF";
		}
		return GamepadModeEnabled ? "KB/Pad: ON" : "KB/Pad: OFF";
	}

	public static void RegisterFont(Font font)
	{
		if (font != null)
		{
			cachedUiFont = font;
		}
	}

	public static void RegisterHero(Cha_Control hero)
	{
		activeHero = hero;
		EnsureRunner();
		ResetInputs();
	}

	public static void UnregisterHero(Cha_Control hero)
	{
		if (activeHero == hero)
		{
			activeHero = null;
			ResetInputs();
		}
	}

	public static void RegisterHorse(Cha_Control_ride_horse horse)
	{
		activeHorse = horse;
		EnsureRunner();
		ResetInputs();
	}

	public static void UnregisterHorse(Cha_Control_ride_horse horse)
	{
		if (activeHorse == horse)
		{
			activeHorse = null;
			ResetInputs();
		}
	}

	public static bool ConsumeDodge()
	{
		if (dodgePending)
		{
			dodgePending = false;
			return true;
		}
		return false;
	}

	public static bool ConsumeGrab()
	{
		if (grabPending)
		{
			grabPending = false;
			return true;
		}
		return false;
	}

	public static bool ConsumeJump()
	{
		if (jumpPending)
		{
			jumpPending = false;
			return true;
		}
		return false;
	}

	public static bool ConsumeExQteTap()
	{
		if (exQteTapPending)
		{
			exQteTapPending = false;
			return true;
		}
		return false;
	}

	public static void ResetInputs()
	{
		moveVector = Vector2.zero;
		dodgePending = false;
		grabPending = false;
		jumpPending = false;
		exQteTapPending = false;
		chargeHeld = false;
		prevChargeHeld = false;
		chargeJustReleased = false;
	}

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
	private static void AutoInitialize()
	{
		EnsureInitialized();
		EnsureRunner();
	}

	private static void EnsureInitialized()
	{
		if (initialized)
		{
			return;
		}
		initialized = true;
		gamepadModeEnabled = PlayerPrefs.GetInt(PrefKey, 1) != 0;
	}

	private static void EnsureRunner()
	{
		if (runner != null)
		{
			return;
		}
		GameObject go = new GameObject("__DesktopInputController");
		Object.DontDestroyOnLoad(go);
		runner = go.AddComponent<VirtualGamepadRunner>();
	}

	[DefaultExecutionOrder(-50)]
	private class VirtualGamepadRunner : MonoBehaviour
	{
		private Texture2D hintBgTex;

		private GUIStyle hintStyle;

		private GUIStyle qteStyle;

		private int cachedHeight = -1;

		private bool wasActiveLastFrame;

		private void Awake()
		{
			SceneManager.sceneLoaded += OnSceneLoaded;
			EnsureTextures();
		}

		private void OnDestroy()
		{
			SceneManager.sceneLoaded -= OnSceneLoaded;
			if (hintBgTex != null)
			{
				Destroy(hintBgTex);
			}
		}

		private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
		{
			ResetInputs();
		}

		private void Update()
		{
			bool active = IsActiveInGameplay;
			if (!active)
			{
				if (wasActiveLastFrame)
				{
					ResetInputs();
					wasActiveLastFrame = false;
				}
				return;
			}
			wasActiveLastFrame = true;

			bool isRideMode = (activeHorse != null && activeHorse.isActiveAndEnabled && activeHorse.IsGamepadControllable)
				&& (activeHero == null || !activeHero.isActiveAndEnabled || !activeHero.IsGamepadControllable);

			prevChargeHeld = chargeHeld;
			dodgePending = false;
			grabPending = false;
			jumpPending = false;
			exQteTapPending = false;

			// 鼠标右键快捷闪避/跳马，左键点击 3D HUD 图标（技能/副将/宠物/暂停）或触发 EX QTE
			if (Input.GetMouseButtonDown(1))
			{
				if (isRideMode)
				{
					jumpPending = true;
				}
				else
				{
					dodgePending = true;
				}
			}
			if (Input.GetMouseButtonDown(0) && !isRideMode && activeHero != null)
			{
				if (!activeHero.TryTriggerHudIconAt(Input.mousePosition) && activeHero.IsExQteActive)
				{
					exQteTapPending = true;
				}
			}

			// 键盘 WASD / 方向键与实体手柄输入
			float hx = Input.GetAxisRaw("Horizontal");
			float hy = Input.GetAxisRaw("Vertical");
			Vector2 axis = new Vector2(hx, hy);
			if (axis.sqrMagnitude > 1f)
			{
				axis.Normalize();
			}
			if (axis.magnitude < 0.16f)
			{
				axis = Vector2.zero;
			}
			moveVector = axis;

			bool hwChargeHeld = false;
			if (isRideMode)
			{
				if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.LeftShift) || Input.GetKeyDown(KeyCode.JoystickButton0))
				{
					jumpPending = true;
				}
			}
			else
			{
				bool lbHeld = Input.GetKey(KeyCode.JoystickButton4);
				if (lbHeld && activeHero != null)
				{
					// 实体手柄技能组合键：按住 LB + A/B/X/Y/RB 施放技能 1~5，LB + Back/L3/R3 召唤飞鹰宠物技
					if (Input.GetKeyDown(KeyCode.JoystickButton0)) activeHero.TriggerDesktopSkill(0);
					else if (Input.GetKeyDown(KeyCode.JoystickButton1)) activeHero.TriggerDesktopSkill(1);
					else if (Input.GetKeyDown(KeyCode.JoystickButton2)) activeHero.TriggerDesktopSkill(2);
					else if (Input.GetKeyDown(KeyCode.JoystickButton3)) activeHero.TriggerDesktopSkill(3);
					else if (Input.GetKeyDown(KeyCode.JoystickButton5)) activeHero.TriggerDesktopSkill(4);
					else if (Input.GetKeyDown(KeyCode.JoystickButton6) || Input.GetKeyDown(KeyCode.JoystickButton8) || Input.GetKeyDown(KeyCode.JoystickButton9))
					{
						activeHero.TriggerDesktopPet(1);
					}
				}

				if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.LeftShift)
					|| (!lbHeld && (Input.GetKeyDown(KeyCode.JoystickButton1) || Input.GetKeyDown(KeyCode.JoystickButton5))))
				{
					dodgePending = true;
				}
				if (Input.GetKey(KeyCode.J) || (!lbHeld && Input.GetKey(KeyCode.JoystickButton0)))
				{
					hwChargeHeld = true;
				}
				if (Input.GetKeyDown(KeyCode.J) || (!lbHeld && Input.GetKeyDown(KeyCode.JoystickButton0)))
				{
					if (activeHero != null && activeHero.IsExQteActive)
					{
						exQteTapPending = true;
					}
				}
				if (Input.GetKeyDown(KeyCode.K) || Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.L)
					|| (!lbHeld && (Input.GetKeyDown(KeyCode.JoystickButton2) || Input.GetKeyDown(KeyCode.JoystickButton3))))
				{
					grabPending = true;
				}
				if (activeHero != null)
				{
					if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1)) activeHero.TriggerDesktopSkill(0);
					else if (Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2)) activeHero.TriggerDesktopSkill(1);
					else if (Input.GetKeyDown(KeyCode.Alpha3) || Input.GetKeyDown(KeyCode.Keypad3)) activeHero.TriggerDesktopSkill(2);
					else if (Input.GetKeyDown(KeyCode.Alpha4) || Input.GetKeyDown(KeyCode.Keypad4)) activeHero.TriggerDesktopSkill(3);
					else if (Input.GetKeyDown(KeyCode.Alpha5) || Input.GetKeyDown(KeyCode.Keypad5)) activeHero.TriggerDesktopSkill(4);
					else if (Input.GetKeyDown(KeyCode.Q) || (!lbHeld && (Input.GetKeyDown(KeyCode.JoystickButton6) || Input.GetKeyDown(KeyCode.JoystickButton8))))
					{
						activeHero.TriggerDesktopGeneralSwitch();
					}
					else if (Input.GetKeyDown(KeyCode.R) || (!lbHeld && Input.GetKeyDown(KeyCode.JoystickButton9)))
					{
						activeHero.TriggerDesktopPet(0);
					}
					else if (Input.GetKeyDown(KeyCode.F))
					{
						activeHero.TriggerDesktopPet(1);
					}
				}
			}

			chargeHeld = hwChargeHeld;
			chargeJustReleased = prevChargeHeld && !chargeHeld;
		}

		private void OnGUI()
		{
			if (Event.current.type != EventType.Repaint || !IsActiveInGameplay)
			{
				return;
			}
			EnsureTextures();
			EnsureStyles();

			GUI.depth = 10;
			GUI.matrix = Matrix4x4.identity;

			int lang = PlayerPrefs.GetInt("language", 1);
			bool isRideMode = (activeHorse != null && activeHorse.isActiveAndEnabled && activeHorse.IsGamepadControllable)
				&& (activeHero == null || !activeHero.isActiveAndEnabled || !activeHero.IsGamepadControllable);

			float w = Screen.width;
			float h = Screen.height;

			// EX QTE 窗口期在底部中央弹出金色脉动「[J] 追击!」提示（高分 Retina 屏自适应缩放）
			if (!isRideMode && activeHero != null && activeHero.IsExQteActive)
			{
				float pulse = 0.65f + 0.35f * Mathf.Sin(Time.unscaledTime * 20f);
				float qteW = Mathf.Clamp(ScreenAdapter.ViewportWidth * 0.34f, 220f, 680f);
				float qteH = Mathf.Clamp(h * 0.065f, 44f, 128f);
				Rect qteRect = new Rect((w - qteW) * 0.5f, h - qteH - Mathf.Max(52f, h * 0.082f), qteW, qteH);
				GUI.color = new Color(0.18f, 0.11f, 0.02f, 0.78f * pulse);
				GUI.DrawTexture(qteRect, hintBgTex);
				string qteText = (lang == 1) ? "[J] 追击!" : "[J] EX COMBO!";
				DrawShadowedLabel(qteRect, qteText, qteStyle, new Color(1.0f, 0.90f, 0.42f, 1.0f));
			}

			if (!DesktopPlatform.ShowKeyHints)
			{
				GUI.color = Color.white;
				return;
			}

			string hintText;
			if (isRideMode)
			{
				hintText = (lang == 1)
					? "WASD 控马  |  Space/右键 跳跃  |  Esc 暂停  |  Cmd+F 全屏  |  H 隐藏提示"
					: "WASD Steer  |  Space/RMB Jump  |  Esc Pause  |  Cmd+F Fullscreen  |  H Hide";
			}
			else
			{
				hintText = (lang == 1)
					? "WASD 移动  |  Space/右键 闪避  |  J 长按蓄力/追击  |  K 擒拿  |  1-5 技能  |  Q 副将  |  R/F 战宠  |  Cmd+F 全屏  |  H 隐藏"
					: "WASD Move  |  Space/RMB Roll  |  J Charge/EX  |  K Grab  |  1-5 Skills  |  Q Ally  |  R/F Pet  |  Cmd+F Full  |  H Hide";
			}

			float barH = Mathf.Clamp(h * 0.036f, 28f, 76f);
			float barW = Mathf.Min(w * 0.94f, Mathf.Max(ScreenAdapter.ViewportWidth * 0.96f, w * 0.76f));
			float bottomMargin = Mathf.Clamp(h * 0.008f, 6f, 18f);
			Rect barRect = new Rect((w - barW) * 0.5f, h - barH - bottomMargin, barW, barH);
			GUI.color = new Color(0.04f, 0.06f, 0.10f, 0.62f);
			GUI.DrawTexture(barRect, hintBgTex);
			DrawShadowedLabel(barRect, hintText, hintStyle, new Color(0.94f, 0.92f, 0.86f, 0.92f));
			GUI.color = Color.white;
		}

		private static void DrawShadowedLabel(Rect rect, string text, GUIStyle style, Color color)
		{
			GUI.color = new Color(0f, 0f, 0f, color.a * 0.85f);
			GUI.Label(new Rect(rect.x + 2f, rect.y + 2f, rect.width, rect.height), text, style);
			GUI.color = color;
			GUI.Label(rect, text, style);
		}

		private void EnsureStyles()
		{
			if (hintStyle != null && cachedHeight == Screen.height && (cachedUiFont == null || hintStyle.font == cachedUiFont))
			{
				return;
			}
			cachedHeight = Screen.height;
			hintStyle = new GUIStyle(GUI.skin.label);
			hintStyle.alignment = TextAnchor.MiddleCenter;
			hintStyle.fontSize = Mathf.Clamp(Mathf.RoundToInt(Screen.height * 0.0175f), 13, 44);
			hintStyle.normal.textColor = Color.white;
			if (cachedUiFont != null)
			{
				hintStyle.font = cachedUiFont;
			}

			qteStyle = new GUIStyle(hintStyle);
			qteStyle.fontStyle = FontStyle.Bold;
			qteStyle.fontSize = Mathf.Clamp(Mathf.RoundToInt(Screen.height * 0.034f), 22, 80);
		}

		private void EnsureTextures()
		{
			if (hintBgTex == null)
			{
				hintBgTex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
				hintBgTex.SetPixel(0, 0, Color.white);
				hintBgTex.Apply();
			}
		}
	}
}
