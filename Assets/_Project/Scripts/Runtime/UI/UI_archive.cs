using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 功绩与图鉴界面控制器（IMGUI，曹丕界面）：管理宝物图鉴收集与成套兑换、武将图鉴展示以及 76 项成就的进度统计与领奖。
/// </summary>
public class UI_archive : MonoBehaviour
{
	private const int MAXSKILL = 20;

	private const int MAXARCHIVE = 76;

	private const int MAXGENERALPOOL = 30;

	private const int MAXTREASURE = 24;

	public Texture2D icon_warning;

	public Texture2D bg_archive;

	public Texture2D txt_name;

	public Texture2D archive_complete;

	public Texture2D archive_gift;

	public Texture2D bg_archiverate;

	public Texture2D gauge_rate;

	public Texture2D bg_black;

	public Texture2D bg_title;

	public Texture2D pop_blank2;

	public Texture2D icon_jade;

	public Texture2D icon_coin;

	public Texture2D bg_asset;

	public Texture2D bg_scroll;

	public Texture2D titlebase;

	public Texture2D numberbase;

	public Texture2D please_touch;

	public Texture2D bg_general_detail;

	public Texture2D bt_roullete;

	public Texture2D bt_roullete_active;

	public Texture2D[] img_kind = new Texture2D[3];

	public Texture2D[] prt_general = new Texture2D[30];

	public Texture2D[] icon_treasure = new Texture2D[24];

	public Texture2D[] gifticon = new Texture2D[6];

	private bool[] treasure_gift = new bool[6];

	public GUIStyle bt_yesno;

	public GUIStyle bt_back;

	public GUIStyle bt_kind;

	public GUIStyle bt_general;

	public GUIStyle bt_empty;

	public GUISkin basicSkin;

	private Color inactive = new Color(0f, 0f, 0f, 0.5f);

	private GameObject cashshop;

	private GameObject sound_UI;

	private SoundEf_UI script_soundUI;

	private Language_Archive script_archname;

	private Language_Name script_name;

	private DB_Archive script_archive;

	private Vector2 scrollPosition = Vector2.zero;

	private Vector2 prev_scrollPosition = Vector2.zero;

	private float startMousePosY;

	private float curMousePosY;

	private float bg_posX_l;

	private float bg_posX_r;

	private float icon_posY;

	private bool imagemovefinish;

	private bool b_delay;

	private float f_delay;

	private short confirm;

	private int selectgeneral = -1;

	private int coin;

	private int jade;

	private int selectblank = -1;

	private int expand_height;

	private int expand_height2;

	private int language;

	private int step;

	private int count_staff;

	private int count_treasure;

	private int[] temp_treasure = new int[24];

	private int[] temp_staff = new int[30];

	private int[] complete_archive = new int[76];

	private int[] rate_archive = new int[76];

	private bool[] gift_archive = new bool[76];

	private bool warning_newarchive;

	private bool warning_newtreasure;

	private int[] unlock_costume = new int[20];

	private int[] bosskill = new int[12];

	private int[] skill_use = new int[20];

	private int[] pet_skill_use = new int[2];

	private int enemykill;

	private int grappling;

	private int exattack;

	private int death;

	private int resurrection;

	private int cashing;

	private int max_stage_index = -1;

	private int remain_arch;

	private int icon_size;

	private int tutorial;

	private int generalsearch;

	private int[] cur_skill_grade = new int[20];

	private int caveplay;

	private int perfectplay;

	/// <summary>
	/// 激活界面时刷新金币与曲玉余额。
	/// </summary>
	private void OnEnable()
	{
		coin = Crypto.Load_int_key(SaveKeys.Coin);
		jade = Crypto.Load_int_key(SaveKeys.Jade);
	}

	/// <summary>
	/// 读取语言、存档累计统计与成就配置，遍历 76 项未完成成就计算进度百分比及可领奖状态，检测宝物成套提醒并启动红点闪烁。
	/// </summary>
	private void Start()
	{
		language = PlayerPrefs.GetInt("language");
		script_archive = GetComponent<DB_Archive>();
		bg_posX_l = -380f;
		bg_posX_r = 480f;
		icon_posY = 340f;
		temp_treasure = PlayerPrefsX.GetIntArray("treasure");
		temp_staff = PlayerPrefsX.GetIntArray("staff");
		tutorial = Crypto.Load_int_key("tutorial");
		sound_UI = GameObject.FindWithTag("sound");
		if (sound_UI != null)
		{
			script_soundUI = sound_UI.GetComponent<SoundEf_UI>();
		}
		script_name = GetComponent<Language_Name>();
		script_archname = GetComponent<Language_Archive>();
		complete_archive = PlayerPrefsX.GetIntArray("archive");
		bosskill = PlayerPrefsX.GetIntArray("bosskill");
		skill_use = PlayerPrefsX.GetIntArray("skill_use");
		pet_skill_use = PlayerPrefsX.GetIntArray("pet_skill_use");
		enemykill = Crypto.Load_int_key("enemykill");
		grappling = Crypto.Load_int_key("grappling");
		exattack = Crypto.Load_int_key("exattack");
		death = Crypto.Load_int_key("death");
		resurrection = Crypto.Load_int_key("resurrection");
		max_stage_index = Crypto.Load_int_key(SaveKeys.MaxStageIndex);
		unlock_costume = PlayerPrefsX.GetIntArray(SaveKeys.UnlockedCostumes);
		cashing = Crypto.Load_int_key("cashing");
		generalsearch = Crypto.Load_int_key("generalsearch");
		cur_skill_grade = PlayerPrefsX.GetIntArray(SaveKeys.SkillGrades);
		caveplay = Crypto.Load_int_key("caveplay");
		perfectplay = Crypto.Load_int_key("perfectplay");
		for (int archiveIndex = 0; archiveIndex < 76; archiveIndex++)
		{
			if (complete_archive[archiveIndex] != 0)
			{
				continue;
			}
			remain_arch++;
			switch (script_archive.aci[archiveIndex]._require_kind)
			{
			// 1：累计击杀敌人数
			case 1:
				if (enemykill >= script_archive.aci[archiveIndex]._require_amount)
				{
					gift_archive[archiveIndex] = true;
					warning_newarchive = true;
				}
				else
				{
					rate_archive[archiveIndex] = (int)((float)enemykill / (float)script_archive.aci[archiveIndex]._require_amount * 100f);
				}
				break;
			// 2：累计抓取/投技次数
			case 2:
				if (grappling >= script_archive.aci[archiveIndex]._require_amount)
				{
					gift_archive[archiveIndex] = true;
					warning_newarchive = true;
				}
				else
				{
					rate_archive[archiveIndex] = (int)((float)grappling / (float)script_archive.aci[archiveIndex]._require_amount * 100f);
				}
				break;
			// 3：累计阵亡次数
			case 3:
				if (death >= script_archive.aci[archiveIndex]._require_amount)
				{
					gift_archive[archiveIndex] = true;
					warning_newarchive = true;
				}
				else
				{
					rate_archive[archiveIndex] = (int)((float)death / (float)script_archive.aci[archiveIndex]._require_amount * 100f);
				}
				break;
			// 4：累计复活次数
			case 4:
				if (resurrection >= script_archive.aci[archiveIndex]._require_amount)
				{
					gift_archive[archiveIndex] = true;
					warning_newarchive = true;
				}
				else
				{
					rate_archive[archiveIndex] = (int)((float)resurrection / (float)script_archive.aci[archiveIndex]._require_amount * 100f);
				}
				break;
			// 5：累计 EX 攻击次数
			case 5:
				if (exattack >= script_archive.aci[archiveIndex]._require_amount)
				{
					gift_archive[archiveIndex] = true;
					warning_newarchive = true;
				}
				else
				{
					rate_archive[archiveIndex] = (int)((float)exattack / (float)script_archive.aci[archiveIndex]._require_amount * 100f);
				}
				break;
			// 6：拥有任意一名 5 星副将
			case 6:
			{
				for (int generalIndex = 0; generalIndex < 30; generalIndex++)
				{
					if (temp_staff[generalIndex] == 5)
					{
						gift_archive[archiveIndex] = true;
						warning_newarchive = true;
						break;
					}
				}
				break;
			}
			// 7：最高通关关卡进度
			case 7:
				if (max_stage_index >= script_archive.aci[archiveIndex]._require_amount)
				{
					gift_archive[archiveIndex] = true;
					warning_newarchive = true;
				}
				else
				{
					rate_archive[archiveIndex] = (int)((float)max_stage_index / (float)script_archive.aci[archiveIndex]._require_amount * 100f);
				}
				break;
			// 8：击杀指定 Boss 次数
			case 8:
				if (bosskill[script_archive.aci[archiveIndex]._require_kind_sub] >= script_archive.aci[archiveIndex]._require_amount)
				{
					gift_archive[archiveIndex] = true;
					warning_newarchive = true;
				}
				else
				{
					rate_archive[archiveIndex] = (int)((float)bosskill[script_archive.aci[archiveIndex]._require_kind_sub] / (float)script_archive.aci[archiveIndex]._require_amount * 100f);
				}
				break;
			// 9：使用指定战宠技能次数
			case 9:
				if (pet_skill_use[script_archive.aci[archiveIndex]._require_kind_sub] >= script_archive.aci[archiveIndex]._require_amount)
				{
					gift_archive[archiveIndex] = true;
					warning_newarchive = true;
				}
				else
				{
					rate_archive[archiveIndex] = (int)((float)pet_skill_use[script_archive.aci[archiveIndex]._require_kind_sub] / (float)script_archive.aci[archiveIndex]._require_amount * 100f);
				}
				break;
			// 10：使用指定角色技能次数
			case 10:
				if (skill_use[script_archive.aci[archiveIndex]._require_kind_sub] >= script_archive.aci[archiveIndex]._require_amount)
				{
					gift_archive[archiveIndex] = true;
					warning_newarchive = true;
				}
				else
				{
					rate_archive[archiveIndex] = (int)((float)skill_use[script_archive.aci[archiveIndex]._require_kind_sub] / (float)script_archive.aci[archiveIndex]._require_amount * 100f);
				}
				break;
			// 11：累计武将探索次数
			case 11:
				if (generalsearch >= script_archive.aci[archiveIndex]._require_amount)
				{
					gift_archive[archiveIndex] = true;
					warning_newarchive = true;
				}
				else
				{
					rate_archive[archiveIndex] = (int)((float)generalsearch / (float)script_archive.aci[archiveIndex]._require_amount * 100f);
				}
				break;
			// 12：拥有至少 5 名 4 星及以上副将
			case 12:
			{
				int highRankGeneralCount = 0;
				for (int generalIndex = 0; generalIndex < 30; generalIndex++)
				{
					if (temp_staff[generalIndex] >= 4)
					{
						highRankGeneralCount++;
					}
				}
				if (highRankGeneralCount >= 5)
				{
					gift_archive[archiveIndex] = true;
					warning_newarchive = true;
				}
				else
				{
					rate_archive[archiveIndex] = (int)((float)highRankGeneralCount / (float)script_archive.aci[archiveIndex]._require_amount * 100f);
				}
				break;
			}
			// 13：已解锁技能数量（等级 >= 0）
			case 13:
			{
				int learnedSkillCount = 0;
				for (int skillIndex = 0; skillIndex < 20; skillIndex++)
				{
					if (cur_skill_grade[skillIndex] >= 0)
					{
						learnedSkillCount++;
					}
				}
				if (learnedSkillCount >= script_archive.aci[archiveIndex]._require_amount)
				{
					gift_archive[archiveIndex] = true;
					warning_newarchive = true;
				}
				else
				{
					rate_archive[archiveIndex] = (int)((float)learnedSkillCount / (float)script_archive.aci[archiveIndex]._require_amount * 100f);
				}
				break;
			}
			// 14：已升至 4 级及以上的技能数量
			case 14:
			{
				int maxedSkillCount = 0;
				for (int skillIndex = 0; skillIndex < 20; skillIndex++)
				{
					if (cur_skill_grade[skillIndex] >= 4)
					{
						maxedSkillCount++;
					}
				}
				if (maxedSkillCount >= script_archive.aci[archiveIndex]._require_amount)
				{
					gift_archive[archiveIndex] = true;
					warning_newarchive = true;
				}
				else
				{
					rate_archive[archiveIndex] = (int)((float)maxedSkillCount / (float)script_archive.aci[archiveIndex]._require_amount * 100f);
				}
				break;
			}
			// 15：封印洞穴挑战次数
			case 15:
				if (caveplay >= script_archive.aci[archiveIndex]._require_amount)
				{
					gift_archive[archiveIndex] = true;
					warning_newarchive = true;
				}
				else
				{
					rate_archive[archiveIndex] = (int)((float)caveplay / (float)script_archive.aci[archiveIndex]._require_amount * 100f);
				}
				break;
			// 16：完美通关次数
			case 16:
				if (perfectplay >= script_archive.aci[archiveIndex]._require_amount)
				{
					gift_archive[archiveIndex] = true;
					warning_newarchive = true;
				}
				else
				{
					rate_archive[archiveIndex] = (int)((float)perfectplay / (float)script_archive.aci[archiveIndex]._require_amount * 100f);
				}
				break;
			// 18：累计充值额度
			case 18:
				if (cashing >= script_archive.aci[archiveIndex]._require_amount)
				{
					gift_archive[archiveIndex] = true;
					warning_newarchive = true;
				}
				else
				{
					rate_archive[archiveIndex] = (int)((float)cashing / (float)script_archive.aci[archiveIndex]._require_amount * 100f);
				}
				break;
			// 19：已解锁防具/时装数量
			case 19:
			{
				int unlockedCostumeCount = 0;
				for (int costumeIndex = 0; costumeIndex < 20; costumeIndex++)
				{
					if (unlock_costume[costumeIndex] > 0)
					{
						unlockedCostumeCount++;
					}
				}
				if (unlockedCostumeCount >= script_archive.aci[archiveIndex]._require_amount)
				{
					gift_archive[archiveIndex] = true;
					warning_newarchive = true;
				}
				else
				{
					rate_archive[archiveIndex] = (int)((float)unlockedCostumeCount / (float)script_archive.aci[archiveIndex]._require_amount * 100f);
				}
				break;
			}
			// 20：完成全部成就（剩余未完成数为 0）
			case 20:
				if (remain_arch <= 0)
				{
					gift_archive[archiveIndex] = true;
					warning_newarchive = true;
				}
				else
				{
					rate_archive[archiveIndex] = (int)((float)(76 - remain_arch) / 76f * 100f);
				}
				break;
			}
		}
		FindNewTreasure();
		InvokeRepeating("Warning_iconsize", 0.5f, 0.34f);
	}

	/// <summary>
	/// 扫描 6 组宝物（每组 4 件），标记已集齐可兑换奖励的套装并更新宝物红点提醒。
	/// </summary>
	public void FindNewTreasure()
	{
		bool hasCompleteSet = false;
		for (int setIndex = 0; setIndex < 6; setIndex++)
		{
			int ownedInSetCount = 0;
			if (temp_treasure[4 * setIndex] > 0)
			{
				ownedInSetCount++;
			}
			if (temp_treasure[4 * setIndex + 1] > 0)
			{
				ownedInSetCount++;
			}
			if (temp_treasure[4 * setIndex + 2] > 0)
			{
				ownedInSetCount++;
			}
			if (temp_treasure[4 * setIndex + 3] > 0)
			{
				ownedInSetCount++;
			}
			if (ownedInSetCount == 4)
			{
				treasure_gift[setIndex] = true;
				hasCompleteSet = true;
			}
			else
			{
				treasure_gift[setIndex] = false;
			}
		}
		warning_newtreasure = hasCompleteSet;
	}

	/// <summary>
	/// 由 InvokeRepeating 周期调用，在 0 与 1 之间翻转提醒/引导图标的闪烁尺寸系数。
	/// </summary>
	public void Warning_iconsize()
	{
		icon_size = (icon_size + 1) % 2;
	}

	/// <summary>
	/// 返回当前是否仍有可领取奖励的已达成成就。
	/// </summary>
	public bool IsWarning()
	{
		for (int archiveIndex = 0; archiveIndex < 76; archiveIndex++)
		{
			if (gift_archive[archiveIndex])
			{
				return true;
			}
		}
		return false;
	}

	/// <summary>
	/// 启动持续 t 秒的提示弹窗自动关闭倒计时。
	/// </summary>
	public void Delay(float t)
	{
		b_delay = true;
		f_delay = t;
	}

	/// <summary>
	/// 驱动弹窗延迟计时器及界面的背景、右侧面板与图标依次滑入动画。
	/// </summary>
	private void Update()
	{
		if (b_delay)
		{
			f_delay -= Time.deltaTime;
			if (f_delay <= 0f)
			{
				b_delay = false;
				f_delay = 0f;
			}
		}
		if (imagemovefinish)
		{
			return;
		}
		if (bg_posX_l < -64f)
		{
			bg_posX_l += Mathf.Min(0f - bg_posX_l, Time.deltaTime * 600f);
			return;
		}
		bg_posX_l = -64f;
		bg_posX_r -= Mathf.Min(bg_posX_r, Time.deltaTime * 1500f);
		if (bg_posX_r <= 0f)
		{
			bg_posX_r = 0f;
			icon_posY -= Mathf.Min(icon_posY, Time.deltaTime * 500f);
			if (icon_posY <= 230f)
			{
				icon_posY = 230f;
				imagemovefinish = true;
			}
		}
	}

	/// <summary>
	/// 绘制功绩主界面、子分类页面（step：0=分类入口，1=宝物图鉴与兑换，2=武将图鉴，3=成就列表与领奖）及弹窗（confirm：1=武将详情，2=新手成就提示）。
	/// </summary>
	private void OnGUI()
	{
		GUI.skin = basicSkin;
		GUI.matrix = ScreenAdapter.GuiMatrix;
		if (confirm > 0)
		{
			GUI.enabled = false;
		}
		GUI.DrawTexture(Crypto.Rect2(bg_posX_l, 0f, 320f, 320f), bg_archive);
		GUI.DrawTexture(Crypto.Rect2(120f, 30f, 100f, 50f), txt_name);
		GUI.Box(Crypto.Rect2(216f, 52f, 80f, 24f), Language.intxt[language, 195]);
		GUI.DrawTexture(Crypto.Rect2(112f, 0f, 256f, 32f), bg_asset);
		GUI.Label(Crypto.Rect2(146f, 6f, 80f, 14f), string.Empty + coin, "txt12_w");
		GUI.Label(Crypto.Rect2(280f, 6f, 64f, 14f), string.Empty + jade, "txt12_w");
		if (GUI.Button(Crypto.Rect2(114f, 0f, 252f, 28f), string.Empty, bt_empty))
		{
			if (sound_UI != null)
			{
				script_soundUI.SoundOn(0);
			}
			Crypto.Save_int_key("cashshopkind", 1);
			if (cashshop == null)
			{
				cashshop = Resources.Load("CashShop") as GameObject;
			}
			Object.Instantiate(cashshop.transform, Vector3.zero, Quaternion.identity);
		}
		// step == 0：功绩分类主菜单（0=宝物，1=武将，2=成就）
		if (step == 0)
		{
			GUI.DrawTexture(Crypto.Rect2(200f, 70f, 256f, 128f), pop_blank2);
			GUI.Label(Crypto.Rect2(200f, 164f, 256f, 32f), Language.intxt[language, 174], "txt12_0");
			for (int tabIndex = 0; tabIndex < 3; tabIndex++)
			{
				if (GUI.Button(Crypto.Rect2(216 + 80 * tabIndex, 90f, 64f, 64f), string.Empty, bt_kind))
				{
					scrollPosition = Vector2.zero;
					if (sound_UI != null)
					{
						script_soundUI.SoundOn(0);
					}
					step = tabIndex + 1;
					switch (step)
					{
					case 1:
					{
						count_treasure = 0;
						for (int treasureIndex = 0; treasureIndex < 24; treasureIndex++)
						{
							if (temp_treasure[treasureIndex] > 0)
							{
								count_treasure++;
							}
						}
						break;
					}
					case 2:
					{
						count_staff = 0;
						for (int generalIndex = 0; generalIndex < 30; generalIndex++)
						{
							if (temp_staff[generalIndex] > 0)
							{
								count_staff++;
							}
						}
						break;
					}
					}
				}
				GUI.DrawTexture(Crypto.Rect2(216 + 80 * tabIndex, 90f, 64f, 64f), img_kind[tabIndex]);
				GUI.Label(Crypto.Rect2(216 + 80 * tabIndex, 92f, 64f, 14f), string.Empty + Language.intxt[language, 171 + tabIndex], "txt12_w");
			}
			if (warning_newarchive)
			{
				GUI.DrawTexture(Crypto.Rect2(416f, 82f, icon_size * 32, 32f), icon_warning);
			}
			if (warning_newtreasure)
			{
				GUI.DrawTexture(Crypto.Rect2(256f, 82f, icon_size * 32, 32f), icon_warning);
			}
			if (tutorial == 1)
			{
				GUI.DrawTexture(Crypto.Rect2(380f, 94f, icon_size * 64, icon_size * 64), please_touch);
			}
			if (GUI.Button(Crypto.Rect2(416f, 0f, 64f, 64f), string.Empty, bt_back))
			{
				if (sound_UI != null)
				{
					script_soundUI.SoundOn(1);
				}
				SceneManager.LoadScene("Map");
			}
		}
		else if (step > 0)
		{
			GUI.DrawTexture(Crypto.Rect2(200f, 34f, 256f, 64f), bg_title);
			if (GUI.Button(Crypto.Rect2(384f, 36f, 64f, 32f), Language.intxt[language, 3], bt_yesno))
			{
				if (sound_UI != null)
				{
					script_soundUI.SoundOn(1);
				}
				if (step == 3)
				{
					warning_newarchive = IsWarning();
				}
				step = 0;
			}
			GUI.DrawTexture(Crypto.Rect2(200f, 70f, 256f, 256f), bg_scroll);
			if (Input.GetMouseButtonDown(0))
			{
				startMousePosY = Input.mousePosition.y;
				prev_scrollPosition = scrollPosition;
			}
			if (Input.GetMouseButton(0) && Crypto.Rect2(200f, 80f, 256f, 224f).Contains(Event.current.mousePosition))
			{
				curMousePosY = Input.mousePosition.y;
				scrollPosition = prev_scrollPosition + Vector2.up * (curMousePosY - startMousePosY) * (640f / ScreenAdapter.ViewportHeight);
			}
			if (Event.current.type == EventType.ScrollWheel && Crypto.Rect2(200f, 80f, 272f, 224f).Contains(Event.current.mousePosition))
			{
				scrollPosition.y = Mathf.Max(0f, scrollPosition.y + Event.current.delta.y * 28f);
				Event.current.Use();
			}
			// step == 1：宝物图鉴（24 件宝物分为 6 组，集齐每组 4 件可消耗各 1 件兑换固定奖励）
			if (step == 1)
			{
				GUI.Label(Crypto.Rect2(220f, 44f, 64f, 16f), count_treasure + " / " + 24, "txt12_w");
				scrollPosition = GUI.BeginScrollView(Crypto.Rect2(200f, 80f, 272f, 224f), scrollPosition, Crypto.Rect2(200f, -4f, 256f, 366f));
				for (int treasureIndex = 0; treasureIndex < 24; treasureIndex++)
				{
					GUI.DrawTexture(Crypto.Rect2(220 + treasureIndex % 4 * 44, treasureIndex / 4 * 60 + 30, 32f, 16f), numberbase);
					GUI.Label(Crypto.Rect2(219 + treasureIndex % 4 * 44, treasureIndex / 4 * 60 + 29, 32f, 16f), string.Empty + temp_treasure[treasureIndex], "txt12_w");
					if (temp_treasure[treasureIndex] == 0)
					{
						GUI.color = inactive;
					}
					GUI.DrawTexture(Crypto.Rect2(220 + treasureIndex % 4 * 44, treasureIndex / 4 * 60, 32f, 32f), icon_treasure[treasureIndex]);
					GUI.color = Color.white;
				}
				for (int setIndex = 0; setIndex < 6; setIndex++)
				{
					GUI.DrawTexture(Crypto.Rect2(208f, setIndex * 60 + 50, 240f, 1f), bg_black);
					if (treasure_gift[setIndex])
					{
						GUI.Box(Crypto.Rect2(208f, setIndex * 60 - 8, icon_size * 240, icon_size * 56), string.Empty, "glow_box");
						GUI.DrawTexture(Crypto.Rect2(394f, setIndex * 60 - 4, 48f, 48f), bt_roullete_active);
						if (GUI.Button(Crypto.Rect2(394f, setIndex * 60 - 4, 48f, 48f), string.Empty, bt_empty))
						{
							if (sound_UI != null)
							{
								script_soundUI.SoundOn(0);
							}
							int[] gemCounts = PlayerPrefsX.GetIntArray(SaveKeys.GemCounts);
							// 各套装兑换奖励：0=10把洞穴钥匙，1=1000金币，2=3曲玉，3=5颗3阶石，4=4颗4阶石，5=3颗5阶石
							switch (setIndex)
							{
							case 0:
							{
								int caveKeyCount = Crypto.Load_int_key(SaveKeys.CaveKeyCount);
								caveKeyCount += 10;
								Crypto.Save_int_key(SaveKeys.CaveKeyCount, caveKeyCount);
								break;
							}
							case 1:
								coin += 1000;
								Crypto.Property_change(1000, false);
								break;
							case 2:
								jade += 3;
								Crypto.Property_change(3, true);
								break;
							case 3:
								gemCounts[2] += 5;
								PlayerPrefsX.SetIntArray(SaveKeys.GemCounts, gemCounts);
								break;
							case 4:
								gemCounts[3] += 4;
								PlayerPrefsX.SetIntArray(SaveKeys.GemCounts, gemCounts);
								break;
							case 5:
								gemCounts[4] += 3;
								PlayerPrefsX.SetIntArray(SaveKeys.GemCounts, gemCounts);
								break;
							}
							temp_treasure[4 * setIndex]--;
							temp_treasure[4 * setIndex + 1]--;
							temp_treasure[4 * setIndex + 2]--;
							temp_treasure[4 * setIndex + 3]--;
							PlayerPrefsX.SetIntArray("treasure", temp_treasure);
							FindNewTreasure();
						}
					}
					else
					{
						GUI.DrawTexture(Crypto.Rect2(394f, setIndex * 60 - 4, 48f, 48f), bt_roullete);
					}
					GUI.DrawTexture(Crypto.Rect2(390f, setIndex * 60 - 8, 56f, 56f), gifticon[setIndex]);
				}
				GUI.EndScrollView();
			}
			// step == 2：武将图鉴（30 名武将按 3 列排布，未收集显示暗色与 "???"）
			else if (step == 2)
			{
				GUI.Label(Crypto.Rect2(220f, 44f, 64f, 16f), count_staff + " / " + 30, "txt12_w");
				scrollPosition = GUI.BeginScrollView(Crypto.Rect2(200f, 80f, 272f, 224f), scrollPosition, Crypto.Rect2(200f, 0f, 256f, 920f));
				for (int generalIndex = 0; generalIndex < 30; generalIndex++)
				{
					if (temp_staff[generalIndex] == 0)
					{
						GUI.color = inactive;
						GUI.DrawTexture(Crypto.Rect2(218 + generalIndex % 3 * 76, generalIndex / 3 * 90 + 64, 68f, 16f), titlebase);
						GUI.Label(Crypto.Rect2(220 + generalIndex % 3 * 76, generalIndex / 3 * 90 + 64, 64f, 16f), "???", "txt12_w");
					}
					else
					{
						GUI.DrawTexture(Crypto.Rect2(218 + generalIndex % 3 * 76, generalIndex / 3 * 90 + 64, 68f, 16f), titlebase);
						GUI.Label(Crypto.Rect2(220 + generalIndex % 3 * 76, generalIndex / 3 * 90 + 64, 64f, 16f), script_name.txt_name[language, 21 + generalIndex], "txt12_w");
					}
					GUI.DrawTexture(Crypto.Rect2(220 + generalIndex % 3 * 76, generalIndex / 3 * 90, 64f, 64f), prt_general[generalIndex]);
					GUI.color = Color.white;
				}
				GUI.EndScrollView();
			}
			// step == 3：76 项成就进度列表（支持展开说明与点击领奖）
			else if (step == 3)
			{
				GUI.Label(Crypto.Rect2(220f, 44f, 64f, 16f), 76 - remain_arch + " / " + 76, "txt12_w");
				scrollPosition = GUI.BeginScrollView(Crypto.Rect2(200f, 80f, 272f, 224f), scrollPosition, Crypto.Rect2(200f, 0f, 256f, 2474f));
				for (int archiveIndex = 0; archiveIndex < 76; archiveIndex++)
				{
					if (selectblank == archiveIndex)
					{
						expand_height = 40;
					}
					else
					{
						expand_height = 0;
					}
					if (selectblank != -1 && archiveIndex > selectblank)
					{
						expand_height2 = 40;
					}
					else
					{
						expand_height2 = 0;
					}
					if (GUI.Button(Crypto.Rect2(212f, 32 * archiveIndex + expand_height2, 232f, 32 + expand_height), string.Empty))
					{
						if (sound_UI != null)
						{
							script_soundUI.SoundOn(1);
						}
						if (Mathf.Abs(curMousePosY - startMousePosY) < 10f * (640f / ScreenAdapter.ViewportHeight))
						{
							if (gift_archive[archiveIndex])
							{
								int grantCoin;
								int grantJade;
								SinglePlayerBalance.ComputeAchievementRewards(
									script_archive.aci[archiveIndex]._reward_kind,
									script_archive.aci[archiveIndex]._reward_amount,
									out grantCoin,
									out grantJade
								);
								if (grantCoin > 0)
								{
									coin += grantCoin;
									Crypto.Property_change(grantCoin, false);
								}
								if (grantJade > 0)
								{
									jade += grantJade;
									Crypto.Property_change(grantJade, true);
								}
								complete_archive[archiveIndex] = 1;
								PlayerPrefsX.SetIntArray("archive", complete_archive);
								gift_archive[archiveIndex] = false;
								remain_arch--;
								// 新手教程阶段领取第 0 项成就后推进教程状态至 -4 并弹出完成提示
								if (tutorial == 1 && archiveIndex == 0)
								{
									tutorial = -4;
									Crypto.Save_int_key("tutorial", -4);
									Delay(1f);
									confirm = 2;
								}
							}
							else if (selectblank != archiveIndex)
							{
								selectblank = archiveIndex;
							}
							else
							{
								selectblank = -1;
							}
						}
					}
					// 垂直滚动视口裁剪：跳过可视范围之外的成就条目绘制
					if (!((float)(64 * archiveIndex + expand_height2) - scrollPosition.y < 426f) || !((float)(64 * archiveIndex + expand_height2) - scrollPosition.y > -48f))
					{
						continue;
					}
					if (complete_archive[archiveIndex] != 0)
					{
						GUI.DrawTexture(Crypto.Rect2(216f, 32 * archiveIndex + expand_height2, 32f, 32f), archive_complete);
					}
					else if (gift_archive[archiveIndex])
					{
						GUI.DrawTexture(Crypto.Rect2(216f, 32 * archiveIndex + expand_height2, 32f, 32f), archive_gift);
						if (script_archive.aci[archiveIndex]._reward_kind == 1)
						{
							GUI.DrawTexture(Crypto.Rect2(424f, 32 * archiveIndex + expand_height2 + 2, 16f, 16f), icon_coin);
						}
						else
						{
							GUI.DrawTexture(Crypto.Rect2(424f, 32 * archiveIndex + expand_height2 + 2, 16f, 16f), icon_jade);
						}
						GUI.Label(Crypto.Rect2(406f, 32 * archiveIndex + expand_height2 + 16, 40f, 16f), string.Empty + script_archive.aci[archiveIndex]._reward_amount, "txt12_0");
					}
					else
					{
						if (script_archive.aci[archiveIndex]._reward_kind == 1)
						{
							GUI.DrawTexture(Crypto.Rect2(424f, 32 * archiveIndex + expand_height2 + 2, 16f, 16f), icon_coin);
						}
						else
						{
							GUI.DrawTexture(Crypto.Rect2(424f, 32 * archiveIndex + expand_height2 + 2, 16f, 16f), icon_jade);
						}
						GUI.Label(Crypto.Rect2(406f, 32 * archiveIndex + expand_height2 + 16, 40f, 16f), string.Empty + script_archive.aci[archiveIndex]._reward_amount, "txt12_0");
						GUI.DrawTexture(Crypto.Rect2(216f, 32 * archiveIndex + expand_height2, 32f, 32f), bg_archiverate);
						GUI.DrawTexture(Crypto.Rect2(219f, 32 * archiveIndex + expand_height2 + 20, (float)rate_archive[archiveIndex] * 0.25f, 5f), gauge_rate);
						GUI.Label(Crypto.Rect2(212f, 32 * archiveIndex + expand_height2 + 5, 32f, 16f), string.Empty + rate_archive[archiveIndex], "txt12_w");
					}
					GUI.Label(Crypto.Rect2(208f, 32 * archiveIndex + expand_height2 + 8, 240f, 16f), script_archname.txt_arch[language, script_archive.aci[archiveIndex]._name], "txt12_0");
				}
				if (selectblank != -1)
				{
					GUI.Label(Crypto.Rect2(208f, 32 * selectblank + 33, 240f, 32f), script_archname.txt_arch[language, script_archive.aci[selectblank]._info], "txt12_0");
				}
				if (tutorial == 1)
				{
					GUI.DrawTexture(Crypto.Rect2(206f, -14f, icon_size * 64, icon_size * 64), please_touch);
				}
				GUI.EndScrollView();
			}
		}
		if (confirm <= 0)
		{
			return;
		}
		GUI.enabled = true;
		// confirm == 1：武将立绘详情弹窗
		if (confirm == 1)
		{
			GUI.enabled = true;
			GUI.DrawTexture(Crypto.Rect2(112f, 90f, 256f, 128f), bg_general_detail);
			GUI.DrawTexture(Crypto.Rect2(128f, 123f, 64f, 64f), prt_general[selectgeneral]);
			if (GUI.Button(Crypto.Rect2(284f, 180f, 64f, 32f), Language.intxt[language, 0], bt_yesno))
			{
				if (sound_UI != null)
				{
					script_soundUI.SoundOn(0);
				}
				selectgeneral = -1;
				confirm = 0;
			}
		}
		// confirm == 2：新手成就领奖完成提示弹窗（倒计时结束自动关闭）
		else if (confirm == 2)
		{
			GUI.Box(Crypto.Rect2(112f, 140f, 256f, 32f), Language.intxt[language, 257]);
			if (f_delay == 0f)
			{
				confirm = 0;
			}
		}
	}
}
