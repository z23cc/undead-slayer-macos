using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 标题/开场主界面控制器：负责帧率与音频/语言初始化、新游戏全量存档重置、
/// 旧版本存档升级迁移，以及主菜单、设置弹窗与重置存档确认弹窗的绘制。
/// </summary>
public class UI_intro : MonoBehaviour
{
	private const int MAXPET = 2;

	private const int MAXSKILL = 20;

	private const int MAXWORK = 2;

	private const int MAXGENERAL = 12;

	private const int MAXGENERALPOOL = 30;

	private const int MAXTREASURE = 24;

	private const int MAXSTAGE = 90;

	private int iscontinue;

	private float vol_bgm;

	private float vol_master;

	private int language;

	private bool guion;

	private bool option;

	private bool slideon;

	private bool slideon2;

	public Texture2D bg_pause;

	public Texture2D bg_option;

	public Texture2D ico_slide;

	public Texture2D bi;

	public Texture2D pop_blank;

	public Texture2D cl_over15;

	public Texture2D cl_vioence;

	public GUISkin basicSkin;

	public GUIStyle bt_start;

	public GUIStyle bt_new;

	public GUIStyle bt_yesno;

	public GUIStyle bar_slide;

	public GUIStyle sel_lang;

	public GUIStyle bt_hangame;

	public GUIStyle bt_menu;

	public GUIStyle bt_comic;

	public GUIStyle bt_cgp;

	private bool warning;

	private bool classmark;

	private Color transalpha;

	private int[] negative = new int[20];

	private int gamenumber;

	private int coin;

	private int jade;

	private string userdata;

	private string backupStatus = string.Empty;

	private bool showSaveSlots;

	private bool showKeybinds;

	private bool showUpdateModal;

	private int rebindListening = -1;

	private SaveBackup.SlotSummary[] slotSummaries = new SaveBackup.SlotSummary[SaveBackup.SlotCount];

	private void RefreshSlotSummaries()
	{
		for (int i = 0; i < SaveBackup.SlotCount; i++)
		{
			slotSummaries[i] = SaveBackup.GetSlotSummary(i);
		}
	}

	private void SyncStateAfterSaveLoad()
	{
		iscontinue = PlayerPrefs.GetInt("IsContinue");
		language = PlayerPrefs.GetInt("language");
		vol_bgm = PlayerPrefs.GetFloat("vol_bgm", 1f);
		vol_master = PlayerPrefs.GetFloat("vol_master", 1f);
		AudioListener.volume = vol_master;
		base.GetComponent<AudioSource>().volume = vol_bgm;
	}

	/// <summary>
	/// 初始化输入与目标帧率，读取或自动检测系统语言及音频设置，并加载版本配置文本。
	/// </summary>
	private void Start()
	{
		Input.multiTouchEnabled = false;
		if (basicSkin != null && basicSkin.font != null)
		{
			VirtualGamepad.RegisterFont(basicSkin.font);
		}
		gamenumber = Crypto.gameNo;
#if UNITY_STANDALONE
		Application.targetFrameRate = 120;
#else
		Application.targetFrameRate = 60;
#endif
		vol_master = PlayerPrefs.GetFloat("vol_master");
		AudioListener.volume = vol_master;
		iscontinue = PlayerPrefs.GetInt("IsContinue");
		if (iscontinue > 0)
		{
			vol_bgm = PlayerPrefs.GetFloat("vol_bgm");
			base.GetComponent<AudioSource>().volume = vol_bgm;
			language = PlayerPrefs.GetInt("language");
		}
		else
		{
			// 首次进入按系统语言自动选择：中文=1，其余语言默认英文=0
			if (Application.systemLanguage == SystemLanguage.Chinese || Application.systemLanguage == SystemLanguage.ChineseSimplified || Application.systemLanguage == SystemLanguage.ChineseTraditional)
			{
				language = 1;
			}
			else
			{
				language = 0;
			}
			PlayerPrefs.SetInt("language", language);
		}
		TextAsset versionAsset = Resources.Load("hsp_version") as TextAsset;
		string hspVersionText = versionAsset != null ? versionAsset.text : "1.0";
		AutoUpdater.InitializeAndCheckIfEnabled();
	}

	/// <summary>
	/// 主界面开启后将标题 Logo 颜色平滑淡入至不透明。
	/// </summary>
	private void Update()
	{
		if (guion)
		{
			transalpha = Color.Lerp(transalpha, Color.white, Time.deltaTime * 3f);
			if (DesktopPlatform.IsDesktop && !KeyBindings.IsCapturing)
			{
				bool confirmPressed = Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Space);
				bool backPressed = Input.GetKeyDown(KeyCode.Escape);
				if (showUpdateModal)
				{
					if (backPressed && AutoUpdater.GetSnapshot().State != AutoUpdater.UpdateState.Installing)
					{
						showUpdateModal = false;
					}
				}
				else if (option && backPressed)
				{
					if (showKeybinds)
					{
						if (rebindListening >= 0) rebindListening = -1;
						else showKeybinds = false;
					}
					else if (showSaveSlots)
					{
						showSaveSlots = false;
					}
					else
					{
						option = false;
						PlayerPrefs.SetFloat("vol_bgm", vol_bgm);
						PlayerPrefs.SetFloat("vol_master", vol_master);
					}
				}
				else if (warning && backPressed)
				{
					warning = false;
				}
				else if (!warning && !option && !showUpdateModal && transalpha.a > 0.7f && confirmPressed)
				{
					if (iscontinue == 0)
					{
						InitStat();
					}
					else
					{
						ContinueExistingSave();
					}
				}
			}
		}
	}

	private void ContinueExistingSave()
	{
		if (iscontinue < 3)
		{
			iscontinue = 3;
			Crypto.Save_int_key(SaveKeys.SaveSchemaVersion, 3);
			PlayerPrefs.SetInt("IsContinue", 3);
			int migratedHeroLevel = Crypto.Load_int_key(SaveKeys.LegacyHeroLevel);
			if (migratedHeroLevel > 99)
			{
				migratedHeroLevel = 99 + (migratedHeroLevel - 99) / 100;
				migratedHeroLevel = Mathf.Min(migratedHeroLevel, 199);
			}
			Crypto.Save_int_key(SaveKeys.HeroLevel, migratedHeroLevel);
		}
		TimeControl.InitStart();
		SceneManager.LoadScene("Map");
	}

	/// <summary>
	/// 初始化全新游戏存档：重置货币、属性、背包、技能、副将、装备种子与成就计数，并进入序章场景。
	/// </summary>
	public void InitStat()
	{
		// 20 个技能的初始等级均设为 -2（未解锁）
		for (int i = 0; i < 20; i++)
		{
			negative[i] = -2;
		}
		PlayerPrefs.SetString("notice", "If key and value are modified, application data will be crashed or initialized.");
		PlayerPrefs.SetFloat("vol_bgm", 1f);
		Crypto.Save_int_key("camfov", 0);
		Crypto.Save_int_key("cashshopkind", 0);
		PlayerPrefsX.SetVector3("uiCampos", new Vector3(0f, 0.6f, 1f));
		PlayerPrefs.SetInt("IsContinue", 0);
		Crypto.Save_int_key(SaveKeys.HeroLevel, 1);
		Crypto.Save_int_key(SaveKeys.HeroExp, 0);
		Crypto.Save_int_key(SaveKeys.Coin, 1200);
		Crypto.Save_int_key(SaveKeys.Jade, 5);
		Crypto.Save_int_key(SaveKeys.GeneralSlotCount, 4);
		Crypto.Save_int_key(SaveKeys.WeaponSlotCount, 3);
		Crypto.Save_int_key(SaveKeys.ArmorSlotCount, 3);
		Crypto.Save_int_key(SaveKeys.MaxStageIndex, -1);
		Crypto.Save_int_key(SaveKeys.CaveKeyCount, 0);
		Crypto.Save_int_key(SaveKeys.ReviewPromptFlag, 1);
		Crypto.Save_int_key(SaveKeys.ReservedInitialCount, 3);
		Crypto.Save_int_key(SaveKeys.CurrentDifficulty, 0);
		PlayerPrefsX.SetIntArray(SaveKeys.StageClearGrades, default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int));
		PlayerPrefsX.SetIntArray(SaveKeys.UnlockedCostumes, default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int));
		PlayerPrefsX.SetIntArray(SaveKeys.UnlockedWeapons, default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int));
		PlayerPrefsX.SetIntArray(SaveKeys.TrainingLevels, default(int), default(int), default(int), default(int), default(int), default(int));
		PlayerPrefsX.SetIntArray(SaveKeys.SkillGrades, negative);
		PlayerPrefsX.SetIntArray(SaveKeys.PetActiveSkillLevels, default(int), default(int));
		PlayerPrefsX.SetIntArray(SaveKeys.PetPassiveSkillLevels, default(int), default(int));
		PlayerPrefsX.SetIntArray(SaveKeys.PetHunger, default(int), default(int));
		Crypto.Save_int_key(SaveKeys.HitRateLevel, 1);
		Crypto.Save_int_key(SaveKeys.HpBonusLevel, 1);
		Crypto.Save_int_key(SaveKeys.EnduranceLevel, 1);
		Crypto.Save_int_key(SaveKeys.Vitality, 100);
		Crypto.Save_int_key(SaveKeys.EvasionLevel, 1);
		Crypto.Save_int_key(SaveKeys.CriticalLevel, 5);
		Crypto.Save_int_key(SaveKeys.EquippedArmorSlotIndex, 0);
		Crypto.Save_int_key(SaveKeys.EquippedWeaponSlotIndex, 0);
		Crypto.Save_int_key(SaveKeys.EquippedArmorAppearanceIndex, 0);
		PlayerPrefsX.SetIntArray(SaveKeys.GeneralSeeds, 12707979, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0);
		PlayerPrefsX.SetIntArray(SaveKeys.GeneralHps, 100, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0);
		PlayerPrefsX.SetIntArray(SaveKeys.GeneralExps, default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int));
		PlayerPrefsX.SetIntArray(SaveKeys.Accessories, default(int), default(int), default(int), default(int), default(int), default(int));
		Crypto.Save_int_key("cur_general", 0);
		Crypto.Save_int_key(SaveKeys.EquippedWeaponKindAndMesh, 0);
		Crypto.Save_int_key(SaveKeys.EquippedWeaponMaxAtk, 10);
		Crypto.Save_int_key(SaveKeys.EquippedWeaponMinAtk, 8);
		Crypto.Save_int_key(SaveKeys.EquippedWeaponAtkSpeedX100, 2);
		Crypto.Save_int_key(SaveKeys.EquippedWeaponGradeAndSpecial, 0);
		Crypto.Save_int_key("cur_stage_index", 0);
		Crypto.Save_int_key("play_kind", 0);
		Crypto.Save_int_key(SaveKeys.EventStageIndex, -1);
		Crypto.Save_int_key(SaveKeys.SaveSchemaVersion, 3);
		Crypto.Save_int_key("generalsearch", 0);
		Crypto.Save_int_key("caveplay", 0);
		Crypto.Save_int_key("perfectplay", 0);
		PlayerPrefsX.SetIntArray("skill_slot", -1, -1, -1, -1, -1);
		// 武器/防具背包种子：索引 0 为初始新手装备，索引 6~15 为预置商店/模板装备编码
		PlayerPrefsX.SetIntArray(SaveKeys.WeaponSeeds, 10540, 0, 0, 0, 0, 0, 16040599, 17042599, 18041599, 19041599, 20040599, 21043599, 22042599, 23043599, 24040599, 25046599, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0);
		PlayerPrefsX.SetIntArray(SaveKeys.ArmorSeeds, 10000, 0, 0, 0, 0, 0, 151407, 152408, 153409, 301410, 302411, 303412, 501413, 502414, 503415, 704416, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0);
		PlayerPrefsX.SetIntArray(SaveKeys.WeaponEnhanceLevels, default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int));
		PlayerPrefsX.SetIntArray(SaveKeys.GemCounts, 1, 0, 0, 0, 0);
		PlayerPrefsX.SetIntArray("treasure", default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int));
		// 初始解锁 27 号副将图鉴标记（与 GeneralSeeds[0] = 12707979 对应）
		int[] initialStaffFlags = new int[30];
		initialStaffFlags[27] = 1;
		PlayerPrefsX.SetIntArray("staff", initialStaffFlags);
		PlayerPrefsX.SetIntArray("archive", default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int));
		PlayerPrefsX.SetIntArray("bosskill", default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int));
		PlayerPrefsX.SetIntArray("skill_use", default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int), default(int));
		PlayerPrefsX.SetIntArray("pet_skill_use", default(int), default(int));
		Crypto.Save_int_key("enemykill", 0);
		Crypto.Save_int_key("grappling", 0);
		Crypto.Save_int_key("exattack", 0);
		Crypto.Save_int_key("death", 0);
		Crypto.Save_int_key("resurrection", 0);
		Crypto.Save_int_key("dropjade", 0);
		Crypto.Save_int_key("dropcoin", 0);
		Crypto.Save_int_key("changelevel", 0);
		Crypto.Save_int_key("storycutin", 2);
		Crypto.Save_int_key("tutorial", 0);
		Crypto.Save_int_key("cashing", 0);
		TimeControl.EraseAll();
		PurchaseLog.FileCreat();
		warning = false;
		SceneManager.LoadScene("Story");
	}

	/// <summary>
	/// 开启标题界面交互与 Logo 淡入（由开场动画回调）。
	/// </summary>
	public void StartGUI()
	{
		guion = true;
	}

	/// <summary>
	/// 绘制标题 Logo、新游戏/继续游戏按钮（含旧版存档结构 v3 迁移）、音量与语言设置弹窗以及重置确认弹窗。
	/// </summary>
	private void OnGUI()
	{
		GUI.skin = basicSkin;
		GUI.matrix = ScreenAdapter.GuiMatrix;
		if (classmark)
		{
			GUI.DrawTexture(Crypto.Rect2(330f, 0f, 64f, 64f), cl_over15);
			GUI.DrawTexture(Crypto.Rect2(384f, 0f, 64f, 64f), cl_vioence);
		}
		if (!guion)
		{
			return;
		}
		GUI.enabled = true;
		GUI.color = transalpha;
		GUI.DrawTexture(Crypto.Rect2(80f, 20f, 300f, 150f), bi);
		if (transalpha.a < 0.9f)
		{
			return;
		}
		GUI.color = Color.white;
		if (warning || option || showUpdateModal)
		{
			GUI.enabled = false;
		}
		if (iscontinue == 0)
		{
			if (GUI.Button(Crypto.Rect2(160f, 216f, 160f, 40f), Language.intxt[language, 57], bt_start))
			{
				InitStat();
			}
		}
		else
		{
			if (GUI.Button(Crypto.Rect2(6f, 286f, 32f, 32f), string.Empty, bt_new))
			{
				warning = true;
			}
			else if (GUI.Button(Crypto.Rect2(160f, 216f, 160f, 40f), Language.intxt[language, 58], bt_start))
			{
				// 旧版本存档（<3）迁移至架构版本 3：将旧英雄等级超过 99 级的部分按每 100 级折算 1 级并封顶 199 级
				if (iscontinue < 3)
				{
					iscontinue = 3;
					Crypto.Save_int_key(SaveKeys.SaveSchemaVersion, 3);
					PlayerPrefs.SetInt("IsContinue", 3);
					int migratedHeroLevel = Crypto.Load_int_key(SaveKeys.LegacyHeroLevel);
					if (migratedHeroLevel > 99)
					{
						migratedHeroLevel = 99 + (migratedHeroLevel - 99) / 100;
						migratedHeroLevel = Mathf.Min(migratedHeroLevel, 199);
					}
					Crypto.Save_int_key(SaveKeys.HeroLevel, migratedHeroLevel);
				}
				TimeControl.InitStart();
				SceneManager.LoadScene("Map");
			}
			GUI.Label(Crypto.Rect2(14f, 286f, 128f, 32f), Language.intxt[language, 57], "txt12_r");
		}
		if (option)
		{
			GUI.enabled = true;
			GUI.DrawTexture(Crypto.Rect2(0f, 0f, 480f, 320f), bg_pause);
			if (showKeybinds)
			{
				if (KeyBindings.DrawRebindOverlay(language, bg_option, bt_yesno, ref rebindListening))
				{
					showKeybinds = false;
				}
				GUI.enabled = false;
			}
			else if (showSaveSlots)
			{
				if (!string.IsNullOrEmpty(backupStatus))
				{
					GUI.Box(Crypto.Rect2(72f, 8f, 336f, 22f), backupStatus);
				}
				GUI.DrawTexture(Crypto.Rect2(60f, 32f, 360f, 266f), bg_option);
				GUI.Label(Crypto.Rect2(72f, 42f, 336f, 18f), (language == 1) ? "多槽位本地存档管理（3 槽位 + JSON 备份）" : "Multi-Slot Save Manager (3 Slots + JSON)", "txt12_w");
				for (int slotIdx = 0; slotIdx < SaveBackup.SlotCount; slotIdx++)
				{
					float rowY = 66f + slotIdx * 54f;
					SaveBackup.SlotSummary s = slotSummaries[slotIdx];
					string slotInfo;
					if (s.exists)
					{
						slotInfo = (language == 1)
							? ("槽位" + (slotIdx + 1) + "  Lv." + s.heroLevel + "  通关" + s.clearedStages + "  金" + s.coin + " 玉" + s.jade + "  " + s.savedAtDisplay)
							: ("Slot " + (slotIdx + 1) + "  Lv." + s.heroLevel + "  Stg " + s.clearedStages + "  G:" + s.coin + " J:" + s.jade);
					}
					else
					{
						slotInfo = (language == 1) ? ("槽位 " + (slotIdx + 1) + "  —  空存档") : ("Slot " + (slotIdx + 1) + "  —  Empty");
					}
					GUI.Box(Crypto.Rect2(74f, rowY, 332f, 20f), slotInfo);
					if (GUI.Button(Crypto.Rect2(74f, rowY + 22f, 104f, 24f), (language == 1) ? "保存到此槽" : "Save Here", bt_yesno))
					{
						SaveBackup.SaveToSlot(slotIdx, out backupStatus, language);
						RefreshSlotSummaries();
					}
					if (GUI.Button(Crypto.Rect2(186f, rowY + 22f, 104f, 24f), (language == 1) ? "读取此槽" : "Load Slot", bt_yesno))
					{
						if (SaveBackup.LoadFromSlot(slotIdx, out backupStatus, language))
						{
							SyncStateAfterSaveLoad();
						}
					}
					if (GUI.Button(Crypto.Rect2(298f, rowY + 22f, 108f, 24f), (language == 1) ? "清空" : "Clear", bt_yesno))
					{
						SaveBackup.DeleteSlot(slotIdx, out backupStatus, language);
						RefreshSlotSummaries();
					}
				}
				if (GUI.Button(Crypto.Rect2(74f, 236f, 78f, 26f), (language == 1) ? "导出JSON" : "Export", bt_yesno))
				{
					SaveBackup.Export(out backupStatus, language);
				}
				if (GUI.Button(Crypto.Rect2(158f, 236f, 78f, 26f), (language == 1) ? "导入JSON" : "Import", bt_yesno))
				{
					if (SaveBackup.Import(out backupStatus, language))
					{
						SyncStateAfterSaveLoad();
					}
				}
				if (GUI.Button(Crypto.Rect2(242f, 236f, 78f, 26f), (language == 1) ? "打开目录" : "Folder", bt_yesno))
				{
					SaveBackup.OpenBackupFolder(out backupStatus, language);
				}
				if (GUI.Button(Crypto.Rect2(326f, 236f, 80f, 26f), (language == 1) ? "返回" : "Back", bt_yesno))
				{
					showSaveSlots = false;
				}
				GUI.enabled = false;
			}
			else
			{
				// 将屏幕鼠标 X 坐标映射到 480 逻辑宽度的滑条区间 [214, 340]（跨度 126）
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
				GUI.DrawTexture(Crypto.Rect2(112f, 34f, 256f, 276f), bg_option);
				GUI.Label(Crypto.Rect2(128f, 52f, 70f, 16f), Language.intxt[language, 302], "txt12_w");
				GUI.Label(Crypto.Rect2(128f, 82f, 70f, 16f), Language.intxt[language, 244], "txt12_w");
				if (GUI.RepeatButton(Crypto.Rect2(200f, 45f, 152f, 32f), string.Empty, bar_slide))
				{
					slideon2 = true;
				}
				else if (slideon2)
				{
					AudioListener.volume = vol_master;
					slideon2 = false;
				}
				GUI.DrawTexture(Crypto.Rect2(vol_master * 126f + 206f, 53f, 16f, 16f), ico_slide);
				if (GUI.RepeatButton(Crypto.Rect2(200f, 75f, 152f, 32f), string.Empty, bar_slide))
				{
					slideon = true;
				}
				else if (slideon)
				{
					base.GetComponent<AudioSource>().volume = vol_bgm;
					slideon = false;
				}
				GUI.DrawTexture(Crypto.Rect2(vol_bgm * 126f + 206f, 83f, 16f, 16f), ico_slide);
				if (GUI.Button(Crypto.Rect2(124f, 112f, 58f, 26f), Language.intxt[language, 246], bt_yesno))
				{
					language = (language + 1) % 2;
					PlayerPrefs.SetInt("language", language);
				}
				if (GUI.Button(Crypto.Rect2(186f, 112f, 82f, 26f), GraphicsRemaster.GetToggleLabel(language, true), bt_yesno))
				{
					GraphicsRemaster.Toggle();
				}
				if (GUI.Button(Crypto.Rect2(272f, 112f, 82f, 26f), VirtualGamepad.GetToggleLabel(language, true), bt_yesno))
				{
					VirtualGamepad.Toggle();
				}
				if (DesktopPlatform.IsDesktop)
				{
					if (GUI.Button(Crypto.Rect2(124f, 142f, 92f, 26f), DesktopPlatform.GetDisplayModeLabel(language, true), bt_yesno))
					{
						DesktopPlatform.ToggleFullscreen();
					}
					if (GUI.Button(Crypto.Rect2(220f, 142f, 134f, 26f), DesktopPlatform.GetResolutionLabel(language, true), bt_yesno))
					{
						DesktopPlatform.CycleResolution(1);
					}
					if (GUI.Button(Crypto.Rect2(124f, 172f, 74f, 26f), DesktopPlatform.GetMsaaLabel(language), bt_yesno))
					{
						DesktopPlatform.ToggleMsaa();
					}
					if (GUI.Button(Crypto.Rect2(202f, 172f, 74f, 26f), DesktopPlatform.GetFpsCapLabel(language), bt_yesno))
					{
						DesktopPlatform.CycleFpsCap();
					}
					if (GUI.Button(Crypto.Rect2(280f, 172f, 74f, 26f), (language == 1) ? "改键" : "Keys", bt_yesno))
					{
						showKeybinds = true;
						rebindListening = -1;
					}
				}
				if (GUI.Button(Crypto.Rect2(124f, 202f, 74f, 24f), SinglePlayerBalance.GetToggleLabel(language, true), bt_yesno))
				{
					SinglePlayerBalance.Toggle();
				}
				if (GUI.Button(Crypto.Rect2(202f, 202f, 74f, 24f), ScreenAdapter.GetWidescreenHudLabel(language, true), bt_yesno))
				{
					ScreenAdapter.ToggleWidescreenHud();
				}
				if (GUI.Button(Crypto.Rect2(280f, 202f, 74f, 24f), EndgameModes.GetShuraLabel(language, true), bt_yesno))
				{
					EndgameModes.ToggleShura();
				}
				if (!string.IsNullOrEmpty(backupStatus))
				{
					GUI.Box(Crypto.Rect2(112f, 10f, 256f, 22f), backupStatus);
				}
				if (GUI.Button(Crypto.Rect2(124f, 232f, 74f, 26f), (language == 1) ? "多存档位" : "Save Slots", bt_yesno))
				{
					RefreshSlotSummaries();
					showSaveSlots = true;
				}
				if (GUI.Button(Crypto.Rect2(202f, 232f, 74f, 26f), RogueliteBoons.GetToggleLabel(language, true), bt_yesno))
				{
					RogueliteBoons.Toggle();
				}
				if (GUI.Button(Crypto.Rect2(280f, 232f, 74f, 26f), Language.intxt[language, 0], bt_yesno))
				{
					option = false;
					showSaveSlots = false;
					showKeybinds = false;
					rebindListening = -1;
					backupStatus = string.Empty;
					PlayerPrefs.SetFloat("vol_bgm", vol_bgm);
					PlayerPrefs.SetFloat("vol_master", vol_master);
				}
				if (GUI.Button(Crypto.Rect2(124f, 264f, 74f, 24f), AutoUpdater.GetAutoCheckLabel(language), bt_yesno))
				{
					AutoUpdater.ToggleAutoCheck();
				}
				if (GUI.Button(Crypto.Rect2(202f, 264f, 74f, 24f), (language == 1) ? "检查更新" : "Check Upd", bt_yesno))
				{
					option = false;
					showUpdateModal = true;
					AutoUpdater.CheckForUpdates(true);
				}
				if (GUI.Button(Crypto.Rect2(280f, 264f, 74f, 24f), "v" + AutoUpdater.CurrentVersion, bt_yesno))
				{
					AutoUpdater.OpenReleasesPage();
				}
				GUI.enabled = false;
			}
		}
		if (GUI.Button(Crypto.Rect2(442f, 0f, 32f, 32f), string.Empty, bt_menu))
		{
			option = true;
		}
		if (warning)
		{
			GUI.enabled = true;
			GUI.DrawTexture(Crypto.Rect2(112f, 110f, 256f, 128f), pop_blank);
			GUI.Label(Crypto.Rect2(120f, 140f, 240f, 40f), Language.intxt[language, 48], "txt12_0");
			if (GUI.Button(Crypto.Rect2(160f, 192f, 64f, 32f), Language.intxt[language, 0], bt_yesno))
			{
				InitStat();
			}
			else if (GUI.Button(Crypto.Rect2(256f, 192f, 64f, 32f), Language.intxt[language, 3], bt_yesno))
			{
				warning = false;
			}
		}
		if (!showUpdateModal)
		{
			GUI.Box(Crypto.Rect2(20f, 264f, 440f, 20f), Language.intxt[language, 380]);
		}
		if (!option && !warning && !showUpdateModal)
		{
			if (AutoUpdaterUI.DrawTitleBanner(language))
			{
				showUpdateModal = true;
			}
			AutoUpdaterUI.DrawVersionWatermark();
		}
		if (showUpdateModal)
		{
			GUI.enabled = true;
			GUI.DrawTexture(Crypto.Rect2(0f, 0f, 480f, 320f), bg_pause);
			if (AutoUpdaterUI.DrawUpdateModal(language, bg_option, bt_yesno))
			{
				showUpdateModal = false;
			}
		}
	}
}
