using System;
using UnityEngine;

/// <summary>
/// 桌面端自定义键位映射管理器（支持键盘按键与鼠标侧键 Mouse2~Mouse6）。
/// 自动持久化到 PlayerPrefs，绑定冲突时自动互换避免重复键位，并支持一键恢复默认。
/// </summary>
public static class KeyBindings
{
	public enum GameAction
	{
		MoveUp = 0,
		MoveDown = 1,
		MoveLeft = 2,
		MoveRight = 3,
		Dodge = 4,
		Charge = 5,
		Grab = 6,
		Skill1 = 7,
		Skill2 = 8,
		Skill3 = 9,
		Skill4 = 10,
		Skill5 = 11,
		SwitchAlly = 12,
		PetHorse = 13,
		PetEagle = 14,
		SwapWeapon = 15
	}

	public const int ActionCount = 16;

	private const string PrefPrefix = "desktop_keybind_";

	private static readonly KeyCode[] DefaultKeys = new KeyCode[]
	{
		KeyCode.W,
		KeyCode.S,
		KeyCode.A,
		KeyCode.D,
		KeyCode.Space,
		KeyCode.J,
		KeyCode.K,
		KeyCode.Alpha1,
		KeyCode.Alpha2,
		KeyCode.Alpha3,
		KeyCode.Alpha4,
		KeyCode.Alpha5,
		KeyCode.Q,
		KeyCode.R,
		KeyCode.F,
		KeyCode.Tab
	};

	private static readonly KeyCode[] RebindableCandidates = BuildCandidateList();

	private static KeyCode[] currentKeys;

	private static bool initialized;

	private static int version = 1;

	public static bool IsCapturing { get; private set; }

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void ResetStaticState()
	{
		currentKeys = null;
		initialized = false;
		version = 1;
		IsCapturing = false;
	}

	public static int Version
	{
		get { return version; }
	}

	private static KeyCode[] BuildCandidateList()
	{
		System.Collections.Generic.List<KeyCode> list = new System.Collections.Generic.List<KeyCode>(96);
		for (KeyCode k = KeyCode.A; k <= KeyCode.Z; k++) list.Add(k);
		for (KeyCode k = KeyCode.Alpha0; k <= KeyCode.Alpha9; k++) list.Add(k);
		for (KeyCode k = KeyCode.Keypad0; k <= KeyCode.Keypad9; k++) list.Add(k);
		list.Add(KeyCode.Space);
		list.Add(KeyCode.LeftShift);
		list.Add(KeyCode.RightShift);
		list.Add(KeyCode.LeftControl);
		list.Add(KeyCode.RightControl);
		list.Add(KeyCode.LeftAlt);
		list.Add(KeyCode.RightAlt);
		list.Add(KeyCode.Tab);
		list.Add(KeyCode.BackQuote);
		list.Add(KeyCode.Minus);
		list.Add(KeyCode.Equals);
		list.Add(KeyCode.LeftBracket);
		list.Add(KeyCode.RightBracket);
		list.Add(KeyCode.Semicolon);
		list.Add(KeyCode.Quote);
		list.Add(KeyCode.Comma);
		list.Add(KeyCode.Period);
		list.Add(KeyCode.Slash);
		list.Add(KeyCode.UpArrow);
		list.Add(KeyCode.DownArrow);
		list.Add(KeyCode.LeftArrow);
		list.Add(KeyCode.RightArrow);
		// 支持鼠标中键与侧键（MB3~MB7），不抢占左键菜单点击与右键快捷闪避
		list.Add(KeyCode.Mouse2);
		list.Add(KeyCode.Mouse3);
		list.Add(KeyCode.Mouse4);
		list.Add(KeyCode.Mouse5);
		list.Add(KeyCode.Mouse6);
		return list.ToArray();
	}

	private static void EnsureLoaded()
	{
		if (initialized)
		{
			return;
		}
		initialized = true;
		currentKeys = new KeyCode[ActionCount];
		for (int i = 0; i < ActionCount; i++)
		{
			int saved = PlayerPrefs.GetInt(PrefPrefix + i, (int)DefaultKeys[i]);
			KeyCode kc = (KeyCode)saved;
			currentKeys[i] = (kc == KeyCode.None || kc == KeyCode.Escape) ? DefaultKeys[i] : kc;
		}
	}

	public static KeyCode Get(GameAction action)
	{
		EnsureLoaded();
		int idx = (int)action;
		if (idx < 0 || idx >= ActionCount)
		{
			return KeyCode.None;
		}
		return currentKeys[idx];
	}

	public static KeyCode GetDefault(GameAction action)
	{
		int idx = (int)action;
		return (idx >= 0 && idx < ActionCount) ? DefaultKeys[idx] : KeyCode.None;
	}

	public static void Set(GameAction action, KeyCode newKey)
	{
		EnsureLoaded();
		int idx = (int)action;
		if (idx < 0 || idx >= ActionCount || newKey == KeyCode.None || newKey == KeyCode.Escape)
		{
			return;
		}
		KeyCode prevKey = currentKeys[idx];
		if (prevKey == newKey)
		{
			return;
		}
		// 若其他动作已占用此键，自动互换，保证键位不冲突
		for (int i = 0; i < ActionCount; i++)
		{
			if (i != idx && currentKeys[i] == newKey)
			{
				currentKeys[i] = prevKey;
				PlayerPrefs.SetInt(PrefPrefix + i, (int)prevKey);
				break;
			}
		}
		currentKeys[idx] = newKey;
		PlayerPrefs.SetInt(PrefPrefix + idx, (int)newKey);
		PlayerPrefs.Save();
		version++;
	}

	public static void ResetDefaults()
	{
		EnsureLoaded();
		for (int i = 0; i < ActionCount; i++)
		{
			currentKeys[i] = DefaultKeys[i];
			PlayerPrefs.SetInt(PrefPrefix + i, (int)DefaultKeys[i]);
		}
		PlayerPrefs.Save();
		version++;
	}

	public static bool TryCaptureRebindKey(out KeyCode captured)
	{
		for (int i = 0; i < RebindableCandidates.Length; i++)
		{
			KeyCode k = RebindableCandidates[i];
			if (Input.GetKeyDown(k))
			{
				captured = k;
				return true;
			}
		}
		captured = KeyCode.None;
		return false;
	}

	public static string GetActionLabel(GameAction action, int language)
	{
		bool zh = (language == 1);
		switch (action)
		{
			case GameAction.MoveUp: return zh ? "上移" : "Up";
			case GameAction.MoveDown: return zh ? "下移" : "Down";
			case GameAction.MoveLeft: return zh ? "左移" : "Left";
			case GameAction.MoveRight: return zh ? "右移" : "Right";
			case GameAction.Dodge: return zh ? "闪避/跳马" : "Dodge";
			case GameAction.Charge: return zh ? "蓄力/追击" : "EX/QTE";
			case GameAction.Grab: return zh ? "擒拿突进" : "Grab";
			case GameAction.Skill1: return zh ? "技能 1" : "Skill 1";
			case GameAction.Skill2: return zh ? "技能 2" : "Skill 2";
			case GameAction.Skill3: return zh ? "技能 3" : "Skill 3";
			case GameAction.Skill4: return zh ? "技能 4" : "Skill 4";
			case GameAction.Skill5: return zh ? "技能 5" : "Skill 5";
			case GameAction.SwitchAlly: return zh ? "切换副将" : "Ally";
			case GameAction.PetHorse: return zh ? "战马技" : "Horse";
			case GameAction.PetEagle: return zh ? "飞鹰技" : "Eagle";
			case GameAction.SwapWeapon: return zh ? "切换武器" : "Weapon";
			default: return action.ToString();
		}
	}

	public static string GetKeyDisplayName(KeyCode key)
	{
		if (key >= KeyCode.Alpha0 && key <= KeyCode.Alpha9)
		{
			return ((int)(key - KeyCode.Alpha0)).ToString();
		}
		if (key >= KeyCode.Keypad0 && key <= KeyCode.Keypad9)
		{
			return "Num" + (int)(key - KeyCode.Keypad0);
		}
		switch (key)
		{
			case KeyCode.LeftShift:
			case KeyCode.RightShift: return "Shift";
			case KeyCode.LeftControl:
			case KeyCode.RightControl: return "Ctrl";
			case KeyCode.LeftAlt:
			case KeyCode.RightAlt: return "Alt";
			case KeyCode.BackQuote: return "`";
			case KeyCode.UpArrow: return "Up";
			case KeyCode.DownArrow: return "Down";
			case KeyCode.LeftArrow: return "Left";
			case KeyCode.RightArrow: return "Right";
			case KeyCode.Mouse2: return "MB3";
			case KeyCode.Mouse3: return "MB4";
			case KeyCode.Mouse4: return "MB5";
			case KeyCode.Mouse5: return "MB6";
			case KeyCode.Mouse6: return "MB7";
			default: return key.ToString();
		}
	}

	/// <summary>
	/// 通用 IMGUI 自定义改键弹窗绘制器（供标题页、大地图与战斗设置页复用）。
	/// 返回 true 表示用户点击了返回/关闭按钮。
	/// </summary>
	public static bool DrawRebindOverlay(int language, Texture2D panelBg, GUIStyle buttonStyle, ref int listeningActionIndex)
	{
		IsCapturing = (listeningActionIndex >= 0);
		if (listeningActionIndex >= 0)
		{
			if (Input.GetKeyDown(KeyCode.Escape))
			{
				listeningActionIndex = -1;
				IsCapturing = false;
			}
			else
			{
				KeyCode captured;
				if (TryCaptureRebindKey(out captured))
				{
					Set((GameAction)listeningActionIndex, captured);
					listeningActionIndex = -1;
					IsCapturing = false;
				}
			}
		}

		GUI.DrawTexture(Crypto.Rect2(60f, 18f, 360f, 284f), panelBg);
		string title = (language == 1)
			? ((listeningActionIndex >= 0) ? "请按下新按键（Esc 取消）..." : "自定义键位（点击按钮改键）")
			: ((listeningActionIndex >= 0) ? "Press new key (Esc cancel)..." : "Key Bindings (Click to Rebind)");
		GUI.Label(Crypto.Rect2(72f, 26f, 336f, 18f), title, "txt12_w");

		const int leftCount = 8;
		for (int i = 0; i < ActionCount; i++)
		{
			bool rightCol = (i >= leftCount);
			int row = rightCol ? (i - leftCount) : i;
			float x = rightCol ? 244f : 76f;
			float y = 48f + row * 26f;

			GameAction act = (GameAction)i;
			GUI.Label(Crypto.Rect2(x, y + 4f, 76f, 18f), GetActionLabel(act, language), "txt12_w");
			string btnLabel = (listeningActionIndex == i)
				? ((language == 1) ? "按键..." : "...")
				: GetKeyDisplayName(Get(act));
			if (GUI.Button(Crypto.Rect2(x + 78f, y, 82f, 22f), btnLabel, buttonStyle))
			{
				listeningActionIndex = i;
			}
		}

		if (GUI.Button(Crypto.Rect2(118f, 264f, 112f, 26f), (language == 1) ? "恢复默认键位" : "Reset Defaults", buttonStyle))
		{
			ResetDefaults();
			listeningActionIndex = -1;
		}
		if (GUI.Button(Crypto.Rect2(250f, 264f, 112f, 26f), (language == 1) ? "返回" : "Back", buttonStyle))
		{
			listeningActionIndex = -1;
			IsCapturing = false;
			return true;
		}
		IsCapturing = (listeningActionIndex >= 0);
		return false;
	}
}
