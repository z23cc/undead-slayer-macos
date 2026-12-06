using System;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 战斗内 OnGUI 覆盖层控制器。
/// 负责暂停菜单、游戏设置（总音量/BGM 音量、视角缩放、语言切换）、战败消耗玉复活倒计时以及多页新手战斗教学弹窗。
/// </summary>
public class UI_Ingame_GUI : MonoBehaviour
{
	private const int MAXSKILL = 20;

	public GUIStyle pausemenu;

	public Texture2D bg_pause;

	public Texture2D bg_option;

	public Texture2D ico_slide;

	public Texture2D icon_jade;

	public Texture2D pop_blank;

	public Texture2D touchthis;

	private Texture2D guide_img;

	private bool guidestart;

	private int guide_index;

	private int guide_maxindex;

	private int guide_curent_subindex;

	private short guide_txt;

	private bool guide_point;

	private Vector2 guide_point_pos = Vector2.zero;

	private Rect guide_img_rect;

	public GUIStyle zoom;

	public GUIStyle sel_lang;

	public GUIStyle bar_slide;

	public GUIStyle bt_yesno;

	private bool infinitymode;

	private float vol_bgm;

	private float vol_master;

	private float color_alpha;

	private bool slideon;

	private bool slideon2;

	private Cha_Control script_cha;

	private Spawn script_spawn;

	private GameObject cashshop;

	private bool cashshopOn;

	private int count = 10;

	private int require_jade = 1;

	private int jade;

	private bool pause;

	private bool option;

	private bool chance;

	private int language;

	private UI_Ingame script_UI;

	public GUISkin basicSkin;

	private int tempcamfov;

	private bool showKeybinds;

	private int rebindListening = -1;

	/// <summary>
	/// 激活覆盖层时刷新当前持有的玉余额。
	/// </summary>
	private void OnEnable()
	{
		jade = Crypto.Load_int_key(SaveKeys.Jade);
	}

	/// <summary>
	/// 禁用多点触控、读取音量与视角缩放配置、应用初始相机 FOV 后隐藏自身等待触发。
	/// </summary>
	private void Start()
	{
		Input.multiTouchEnabled = VirtualGamepad.GamepadModeEnabled;
		if (basicSkin != null && basicSkin.font != null)
		{
			VirtualGamepad.RegisterFont(basicSkin.font);
		}
		language = PlayerPrefs.GetInt("language");
		script_UI = GameObject.FindWithTag("ui").GetComponent<UI_Ingame>();
		base.useGUILayout = false;
		script_cha = GameObject.FindWithTag("Player").GetComponent<Cha_Control>();
		script_spawn = GameObject.FindWithTag("Respawn").GetComponent<Spawn>();
		vol_bgm = PlayerPrefs.GetFloat("vol_bgm");
		vol_master = PlayerPrefs.GetFloat("vol_master");
		AudioListener.volume = vol_master;
		infinitymode = script_spawn.infinitymode;
		tempcamfov = Crypto.Load_int_key("camfov");
		// 缩放档位 0~5 映射相机 FOV 30°~20°（档位越高拉近越明显）
		Camera.main.GetComponent<Cam_Move>().FovTest(tempcamfov * -2 + 30);
		base.gameObject.SetActive(false);
	}

	/// <summary>
	/// 复活倒计时回调，归零后恢复时间流速并判定本关失败。
	/// </summary>
	public void CountDown()
	{
		count--;
		if (count <= 0)
		{
			chance = false;
			Time.timeScale = 1f;
			script_UI.WaveSet(-1);
		}
	}

	/// <summary>
	/// 开启主角战败后的慢动作（0.5x）复活询问与 10 秒倒计时。
	/// </summary>
	public void ChanceOn()
	{
		Time.timeScale = 0.5f;
		chance = true;
		InvokeRepeating("CountDown", 0.5f, 0.5f);
	}

	/// <summary>
	/// 打开暂停菜单并冻结游戏时间与主角操控（若正处于内购商城中则先关闭覆盖层）。
	/// </summary>
	public void PauseOn()
	{
		if (cashshopOn)
		{
			base.gameObject.SetActive(false);
			return;
		}
		base.gameObject.SetActive(true);
		Time.timeScale = 0f;
		script_cha.StopControl();
		pause = true;
	}

	/// <summary>
	/// 响应暂停/设置界面内的 Esc / 返回键：从设置退回暂停，或直接恢复战斗。
	/// </summary>
	public void HandleEscapeKey()
	{
		if (chance || guidestart)
		{
			return;
		}
		if (option)
		{
			if (showKeybinds)
			{
				if (rebindListening >= 0)
				{
					rebindListening = -1;
				}
				else
				{
					showKeybinds = false;
				}
				return;
			}
			option = false;
			PlayerPrefs.SetFloat("vol_bgm", vol_bgm);
			PlayerPrefs.SetFloat("vol_master", vol_master);
			return;
		}
		if (pause)
		{
			Time.timeScale = 1f;
			pause = false;
			script_cha.StartControl();
			base.gameObject.SetActive(false);
		}
	}

	private void Update()
	{
		if (!DesktopPlatform.IsDesktop || chance || guidestart || KeyBindings.IsCapturing)
		{
			return;
		}
		if (pause && !option && (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Space)))
		{
			HandleEscapeKey();
		}
	}

	/// <summary>
	/// 暂停战斗并加载指定教学主题与分页的配图、文本及引导指示位置。
	/// </summary>
	public void SetTutorial(int _index, int _subindex)
	{
		Time.timeScale = 0f;
		script_cha.StopControl();
		guidestart = true;
		guide_txt = 0;
		guide_curent_subindex = _subindex;
		guide_index = _index;
		// 教学页码编码 = 主题编号 * 10 + 分页索引（10~12 技能，20~21 掉落，30~31 蓄力/滑屏，40~41 切将连击，50~52 EX 攻击，60~61 副将职业）
		int guidePageId = guide_index * 10 + guide_curent_subindex;
		guide_img = Resources.Load("guide" + guidePageId) as Texture2D;
		switch (guidePageId)
		{
		case 10:
			guide_txt = 338;
			guide_maxindex = 3;
			guide_point = false;
			guide_img_rect = Crypto.Rect2(170f, 134f, 128f, 64f);
			break;
		case 11:
			guide_txt = 339;
			guide_point = false;
			guide_img_rect = Crypto.Rect2(170f, 134f, 128f, 64f);
			break;
		case 12:
			guide_txt = 340;
			guide_point = false;
			guide_img_rect = Crypto.Rect2(170f, 134f, 128f, 64f);
			break;
		case 20:
			guide_txt = 341;
			guide_maxindex = 2;
			guide_point = false;
			guide_img_rect = Crypto.Rect2(170f, 134f, 128f, 64f);
			break;
		case 21:
			guide_txt = 342;
			guide_point = false;
			guide_img_rect = Crypto.Rect2(150f, 110f, 40f, 80f);
			break;
		case 30:
			guide_txt = 36;
			guide_maxindex = 2;
			guide_point = false;
			guide_img_rect = Crypto.Rect2(170f, 134f, 128f, 64f);
			break;
		case 31:
			guide_txt = 359;
			guide_point = false;
			guide_img_rect = Crypto.Rect2(170f, 134f, 128f, 64f);
			break;
		case 40:
			guide_txt = 346;
			guide_maxindex = 2;
			guide_point = true;
			guide_point_pos = new Vector2(10f, 40f);
			guide_img_rect = Crypto.Rect2(170f, 134f, 128f, 64f);
			break;
		case 41:
			guide_txt = 347;
			guide_point = false;
			guide_img_rect = Crypto.Rect2(170f, 134f, 128f, 64f);
			break;
		case 50:
			guide_txt = 343;
			guide_maxindex = 3;
			guide_point = false;
			guide_point_pos = new Vector2(10f, 40f);
			guide_img_rect = Crypto.Rect2(170f, 134f, 128f, 64f);
			break;
		case 51:
			guide_txt = 344;
			guide_point = false;
			guide_img_rect = Crypto.Rect2(170f, 134f, 128f, 64f);
			break;
		case 52:
			guide_txt = 345;
			guide_point = false;
			guide_img_rect = Crypto.Rect2(170f, 134f, 128f, 64f);
			break;
		case 60:
			guide_txt = 348;
			guide_maxindex = 2;
			guide_point = false;
			guide_img_rect = Crypto.Rect2(170f, 134f, 128f, 64f);
			break;
		case 61:
			guide_txt = 349;
			guide_point = false;
			guide_img_rect = Crypto.Rect2(170f, 134f, 128f, 64f);
			break;
		}
	}

	/// <summary>
	/// 按优先级绘制复活倒计时、游戏设置、暂停菜单以及战斗新手教学弹窗。
	/// </summary>
	private void OnGUI()
	{
		GUI.matrix = ScreenAdapter.GuiMatrix;
		GUI.skin = basicSkin;
		GUI.depth = 0;
		if (chance)
		{
			// 无尽模式（封印之洞）不允许消耗玉复活，直接结算失败
			if (infinitymode)
			{
				chance = false;
				Time.timeScale = 1f;
				script_UI.WaveSet(-1);
				return;
			}
			color_alpha += Time.deltaTime;
			color_alpha = Mathf.Clamp(color_alpha, 0f, 1f);
			ScreenAdapter.DrawFullScreenDim(0.72f * color_alpha);
			if (count <= 9)
			{
				GUI.color = Color.white;
				GUI.Label(Crypto.Rect2(0f, 130f, 480f, 16f), Language.intxt[language, 203] + "...  " + count, "txt14_w");
				GUI.Label(Crypto.Rect2(246f, 150f, 32f, 16f), string.Empty + require_jade, "txt14_w");
				GUI.DrawTexture(Crypto.Rect2(230f, 150f, 16f, 16f), icon_jade);
				if (jade >= require_jade)
				{
					GUI.Label(Crypto.Rect2(112f, 170f, 256f, 16f), "(" + Language.intxt[language, 204] + "    " + jade + ")", "txt12_w");
					if (GUI.Button(Crypto.Rect2(170f, 190f, 64f, 32f), Language.intxt[language, 1], bt_yesno))
					{
						if (Crypto.Property_change(-require_jade, true))
						{
							chance = false;
							color_alpha = 0f;
							count = 10;
							Time.timeScale = 1f;
							script_cha.Resurection();
							script_UI.Resurrection();
							base.gameObject.SetActive(false);
							cashshopOn = false;
							CancelInvoke();
							int droppedJade = Crypto.Load_int_key("dropjade");
							droppedJade = Mathf.Max(0, droppedJade - require_jade);
							Crypto.Save_int_key("dropjade", droppedJade);
							PurchaseLog.LogOn(Language.intxt[language, 234] + " (" + require_jade + ")\t" + Language.intxt[language, 239]);
							jade -= require_jade;
							// 同局每次复活所需玉数翻倍（1 -> 2 -> 4 ...）
							require_jade *= 2;
						}
					}
				}
				else
				{
					GUI.Label(Crypto.Rect2(112f, 170f, 256f, 16f), "(" + Language.intxt[language, 204] + "    " + jade + ")", "txt12_r");
					if (GUI.Button(Crypto.Rect2(170f, 190f, 64f, 32f), Language.intxt[language, 207], bt_yesno))
					{
						Crypto.Save_int_key("cashshopkind", 1);
						if (cashshop == null)
						{
							cashshop = Resources.Load("CashShop") as GameObject;
						}
						UnityEngine.Object.Instantiate(cashshop.transform, Vector3.zero, Quaternion.identity);
						cashshopOn = true;
					}
				}
				if (GUI.Button(Crypto.Rect2(246f, 190f, 64f, 32f), Language.intxt[language, 2], bt_yesno))
				{
					chance = false;
					Time.timeScale = 1f;
					script_UI.WaveSet(-1);
				}
			}
		}
		else if (option)
		{
			ScreenAdapter.DrawFullScreenDim(0.58f);
			if (showKeybinds)
			{
				if (KeyBindings.DrawRebindOverlay(language, bg_option, bt_yesno, ref rebindListening))
				{
					showKeybinds = false;
				}
			}
			else
			{
				if (slideon)
				{
					vol_bgm = (ScreenAdapter.ScreenToLogicalX(Input.mousePosition.x) - 214f) / 126f;
					vol_bgm = Mathf.Clamp(vol_bgm, 0f, 1f);
				}
				else if (slideon2)
				{
					vol_master = (ScreenAdapter.ScreenToLogicalX(Input.mousePosition.x) - 214f) / 126f;
					vol_master = Mathf.Clamp(vol_master, 0f, 1f);
				}
				GUI.DrawTexture(Crypto.Rect2(112f, 22f, 256f, 286f), bg_option);
				GUI.Label(Crypto.Rect2(128f, 40f, 70f, 16f), Language.intxt[language, 302], "txt12_w");
				GUI.Label(Crypto.Rect2(128f, 70f, 70f, 16f), Language.intxt[language, 244], "txt12_w");
				GUI.Label(Crypto.Rect2(128f, 102f, 70f, 16f), Language.intxt[language, 90], "txt12_w");
				if (GUI.RepeatButton(Crypto.Rect2(200f, 33f, 152f, 32f), string.Empty, bar_slide))
				{
					slideon2 = true;
				}
				else if (slideon2)
				{
					AudioListener.volume = vol_master;
					slideon2 = false;
				}
				GUI.DrawTexture(Crypto.Rect2(vol_master * 126f + 206f, 41f, 16f, 16f), ico_slide);
				if (GUI.RepeatButton(Crypto.Rect2(200f, 63f, 152f, 32f), string.Empty, bar_slide))
				{
					slideon = true;
				}
				else if (slideon)
				{
					script_spawn.SetBGM(vol_bgm);
					slideon = false;
				}
				GUI.DrawTexture(Crypto.Rect2(vol_bgm * 126f + 206f, 71f, 16f, 16f), ico_slide);
				if (GUI.Button(Crypto.Rect2(214f, 94f, 32f, 32f), "-", zoom))
				{
					if (tempcamfov > 0)
					{
						tempcamfov--;
						Camera.main.GetComponent<Cam_Move>().FovTest(tempcamfov * -2 + 30);
						Crypto.Save_int_key("camfov", tempcamfov);
					}
				}
				else if (GUI.Button(Crypto.Rect2(308f, 94f, 32f, 32f), "+", zoom) && tempcamfov < 5)
				{
					tempcamfov++;
					Camera.main.GetComponent<Cam_Move>().FovTest(tempcamfov * -2 + 30);
					Crypto.Save_int_key("camfov", tempcamfov);
				}
				GUI.Label(Crypto.Rect2(260f, 94f, 32f, 32f), "x " + tempcamfov, "txt12_w");
				if (GUI.Button(Crypto.Rect2(124f, 130f, 58f, 24f), Language.intxt[language, 246], bt_yesno))
				{
					language = (language + 1) % 2;
					PlayerPrefs.SetInt("language", language);
				}
				if (GUI.Button(Crypto.Rect2(186f, 130f, 82f, 24f), GraphicsRemaster.GetToggleLabel(language, true), bt_yesno))
				{
					GraphicsRemaster.Toggle();
				}
				if (GUI.Button(Crypto.Rect2(272f, 130f, 82f, 24f), VirtualGamepad.GetToggleLabel(language, true), bt_yesno))
				{
					VirtualGamepad.Toggle();
				}
				if (DesktopPlatform.IsDesktop)
				{
					if (GUI.Button(Crypto.Rect2(124f, 158f, 92f, 24f), DesktopPlatform.GetDisplayModeLabel(language, true), bt_yesno))
					{
						DesktopPlatform.ToggleFullscreen();
					}
					if (GUI.Button(Crypto.Rect2(220f, 158f, 134f, 24f), DesktopPlatform.GetResolutionLabel(language, true), bt_yesno))
					{
						DesktopPlatform.CycleResolution(1);
					}
					if (GUI.Button(Crypto.Rect2(124f, 186f, 74f, 24f), DesktopPlatform.GetMsaaLabel(language), bt_yesno))
					{
						DesktopPlatform.ToggleMsaa();
					}
					if (GUI.Button(Crypto.Rect2(202f, 186f, 74f, 24f), DesktopPlatform.GetFpsCapLabel(language), bt_yesno))
					{
						DesktopPlatform.CycleFpsCap();
					}
					if (GUI.Button(Crypto.Rect2(280f, 186f, 74f, 24f), (language == 1) ? "改键" : "Keys", bt_yesno))
					{
						showKeybinds = true;
						rebindListening = -1;
					}
				}
				if (GUI.Button(Crypto.Rect2(124f, 214f, 74f, 24f), SinglePlayerBalance.GetToggleLabel(language, true), bt_yesno))
				{
					SinglePlayerBalance.Toggle();
				}
				if (GUI.Button(Crypto.Rect2(202f, 214f, 74f, 24f), ScreenAdapter.GetWidescreenHudLabel(language, true), bt_yesno))
				{
					ScreenAdapter.ToggleWidescreenHud();
				}
				if (GUI.Button(Crypto.Rect2(280f, 214f, 74f, 24f), RogueliteBoons.GetToggleLabel(language, true), bt_yesno))
				{
					RogueliteBoons.Toggle();
				}
				string radarLabel = (language == 1)
					? (CombatEnhancements.ShowRadar ? "雷达:开" : "雷达:关")
					: (CombatEnhancements.ShowRadar ? "Radar:ON" : "Radar:OFF");
				if (GUI.Button(Crypto.Rect2(124f, 244f, 74f, 26f), radarLabel, bt_yesno))
				{
					CombatEnhancements.ToggleRadar();
				}
				if (GUI.Button(Crypto.Rect2(202f, 244f, 74f, 26f), VirtualGamepad.GetMouseAimLabel(language, true), bt_yesno))
				{
					VirtualGamepad.ToggleMouseAim();
				}
				if (GUI.Button(Crypto.Rect2(280f, 244f, 74f, 26f), Language.intxt[language, 0], bt_yesno))
				{
					option = false;
					showKeybinds = false;
					rebindListening = -1;
					PlayerPrefs.SetFloat("vol_bgm", vol_bgm);
					PlayerPrefs.SetFloat("vol_master", vol_master);
				}
			}
		}
		else if (pause)
		{
			ScreenAdapter.DrawFullScreenDim(0.58f);
			if (GUI.Button(Crypto.Rect2(112f, 80f, 256f, 64f), Language.intxt[language, 30], pausemenu))
			{
				Time.timeScale = 1f;
				pause = false;
				script_cha.StartControl();
				base.gameObject.SetActive(false);
			}
			else if (GUI.Button(Crypto.Rect2(112f, 130f, 256f, 64f), Language.intxt[language, 31], pausemenu))
			{
				option = true;
			}
			else if (GUI.Button(Crypto.Rect2(112f, 180f, 256f, 64f), Language.intxt[language, 59], pausemenu))
			{
				Time.timeScale = 1f;
				pause = false;
				if (EndgameModes.TrainingModeActive)
				{
					string ret = EndgameModes.TrainingReturnScene;
					RogueliteBoons.ResetRun();
					EndgameModes.StopTraining();
					SceneManager.LoadScene(ret);
				}
				else
				{
					script_UI.WaveSet(-1);
				}
			}
			if (GUI.Button(Crypto.Rect2(114f, 248f, 122f, 30f), GraphicsRemaster.GetToggleLabel(language), bt_yesno))
			{
				GraphicsRemaster.Toggle();
			}
			if (GUI.Button(Crypto.Rect2(244f, 248f, 122f, 30f), VirtualGamepad.GetToggleLabel(language), bt_yesno))
			{
				VirtualGamepad.Toggle();
			}
		}
		if (!guidestart)
		{
			return;
		}
		GUI.DrawTexture(Crypto.Rect2(112f, 96f, 256f, 128f), pop_blank);
		GUI.Label(Crypto.Rect2(120f, 102f, 240f, 36f), string.Empty + Language.intxt[language, guide_txt], "txt12_0");
		GUI.Label(Crypto.Rect2(118f, 200f, 244f, 14f), string.Empty + (guide_curent_subindex + 1) + " / " + guide_maxindex, "txt12_0");
		GUI.DrawTexture(guide_img_rect, guide_img);
		if (guide_point)
		{
			GUI.DrawTexture(Crypto.Rect2(guide_point_pos.x, guide_point_pos.y, 64f, 64f), touchthis);
		}
		if (guide_maxindex - 1 <= guide_curent_subindex)
		{
			if (GUI.Button(Crypto.Rect2(290f, 184f, 64f, 32f), Language.intxt[language, 4], bt_yesno))
			{
				guidestart = false;
				Time.timeScale = 1f;
				base.gameObject.SetActive(false);
				script_cha.StartControl();
			}
		}
		else if (GUI.Button(Crypto.Rect2(290f, 184f, 64f, 32f), Language.intxt[language, 47], bt_yesno))
		{
			guide_curent_subindex++;
			SetTutorial(guide_index, guide_curent_subindex);
		}
	}
}
