using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 铁匠铺（铁铺）主界面控制器，负责武器与防具/时装的浏览、穿戴、出售、曲玉购买解锁、
/// 背包槽位扩展、强化石锻造强化（含敲锤蓄力动画与强化重置）以及新手引导流程。
/// </summary>
public class UI_forge : MonoBehaviour
{
	public Texture2D bg_status;

	public Texture2D txt_name;

	public Texture2D bg_black;

	public Texture2D icon_lock;

	public Texture2D icon_unlock;

	public Texture2D titlebase;

	public Texture2D titlebase_w;

	public Texture2D pop_blank;

	public Texture2D pop_blank2;

	public Texture2D star_grade;

	public Texture2D slot_circle;

	public Texture2D bg_upgrade;

	public Texture2D upgrade_emptyslot;

	public Texture2D upgrade_slot;

	public Texture2D c_equip;

	public Texture2D bg_asset;

	public Texture2D icon_jade;

	public Texture2D icon_coin;

	public Texture2D stat_arrow;

	public Texture2D bg_hitgauge;

	public Texture2D gauge;

	public Texture2D[] weapon_kindicon = new Texture2D[3];

	public Texture2D[] gem_tex = new Texture2D[5];

	public Texture2D arrow_upgrade;

	public Texture2D emptyslot;

	public Texture2D[] gem_color = new Texture2D[4];

	public Texture2D bg_hammerhit;

	public Texture2D please_touch;

	public Texture2D tab_1;

	public Texture2D tab_2;

	public Texture2D tab_over;

	public Texture2D fillbox_unique;

	public Texture2D fillbox_normal;

	public Texture2D[] equipicon = new Texture2D[17];

	public Texture2D[] weaponicon = new Texture2D[35];

	private int[] bottom_weaponicon = new int[6];

	private int[] bottom_equipicon = new int[6];

	private short[] weapon_grade = new short[6];

	public Texture2D[] invenkind = new Texture2D[2];

	public GUIStyle bt_equip;

	public GUIStyle bt_yesno;

	public GUIStyle bt_back;

	public GUIStyle erase;

	public GUIStyle bt_plus;

	public GUIStyle sub_menu;

	public GUIStyle bt_upgrade;

	public GUIStyle bt_empty;

	public GUIStyle bt_init;

	private Transform cha1;

	public Transform bg_cha1;

	public Transform weapon_dummy;

	public Transform ef_hammer;

	public Transform ef_result;

	public Transform pt_plus;

	public GUISkin basicSkin;

	private Color empty = new Color(0f, 0f, 0f, 0.5f);

	private Cha_Costume script_costume;

	private Cha_Weapon script_weapon;

	private Ef_forge_hammer script_hammer;

	private GameObject cashshop;

	private Transform sound_UI;

	public Transform sound_dummy;

	private SoundEf_UI script_soundUI;

	private Language_Costume script_name;

	private int bg_posX_l;

	private int bg_posX_r;

	private int icon_posY;

	private short pop_upgrade;

	private bool maxupgrade;

	private int selectequip;

	private int cur_equip;

	private int selectweapon;

	private int cur_weapon;

	private int menu_kind;

	private int subkind;

	private int coin;

	private int jade;

	private int confirm;

	private bool dragOn;

	private bool scrollOn;

	private float dragposX;

	private float prevposX;

	private float currentX;

	private bool imagemovefinish;

	private Vector2 cur_iconpos;

	private Vector2 cur_iconpos2;

	private Vector2 targetpos = new Vector2(294f, 82f);

	private Vector2 targetpos2 = new Vector2(310f, 96f);

	private int language;

	private int plusfactor;

	private int oldplusfactor;

	private int slot_weapon;

	private int slot_costume;

	private bool b_delay;

	private float f_delay;

	private float dragrange;

	private int selweapon_index;

	private int selweapon_cost;

	private int selweapon_meshkind;

	private int selweapon_kind;

	private int selweapon_grade;

	private int selweapon_name;

	private int selweapon_maxatk;

	private int selweapon_minatk;

	private float selweapon_spd;

	private int selweapon_special;

	private int selweapon_special_txt;

	private int selweapon_upgrade;

	private int upgradelimit;

	private int selequip_cost;

	private int selequip_index;

	private int selequip_special;

	private int selequip_hp;

	private int oldweapon_meshkind;

	private int oldweapon_kind;

	private int[] unlock_costume = new int[20];

	private int[] unlock_weapon = new int[20];

	private int[] cost_armor = new int[16]
	{
		1, 1, 1, 1, 1, 1, 80, 80, 80, 150,
		150, 150, 290, 290, 290, 360
	};

	private int[] weapon_seed = new int[26];

	private int[] costume_seed = new int[26];

	private int[] weapon_plusup = new int[26];

	private int[] gem_inven = new int[5];

	private int upgradecost;

	private WeaponStat script_weaponstat;

	private int select_gem;

	private int hitcount;

	private float hitgaugeX;

	private float targetgaugeX;

	private int tutorial;

	private int icon_size;

	private short margin;

	private int equipped_maxatk;

	private float equipped_spd;

	private int equipped_armor_def;

	private string reforgeNotice = string.Empty;

	private float reforgeNoticeUntil;

	/// <summary>
	/// 缓存当前穿戴武器与防具的数值，用于铁匠铺浏览其他装备时显示绿/红属性差值对比。
	/// </summary>
	private void RefreshEquippedComparisonCache()
	{
		if (cur_weapon >= 0 && cur_weapon < weapon_seed.Length && weapon_seed[cur_weapon] > 0)
		{
			CombatEnhancements.DecodedWeapon eq;
			if (CombatEnhancements.TryDecodeWeaponSeed(cur_weapon, weapon_seed[cur_weapon], weapon_plusup[cur_weapon], out eq))
			{
				equipped_maxatk = eq.maxAtk;
				equipped_spd = eq.atkSpd;
			}
		}
		if (cur_equip >= 0 && cur_equip < costume_seed.Length && costume_seed[cur_equip] > 0)
		{
			equipped_armor_def = costume_seed[cur_equip] / 10000;
		}
	}

	private static void DrawStatDeltaBadge(Rect rect, int delta)
	{
		if (delta == 0)
		{
			return;
		}
		Color prev = GUI.color;
		GUI.color = (delta > 0) ? new Color(0.35f, 1.0f, 0.45f, 1f) : new Color(1.0f, 0.40f, 0.36f, 1f);
		string txt = (delta > 0) ? ("+" + delta) : delta.ToString();
		GUI.Label(rect, txt, "txt12_w");
		GUI.color = prev;
	}

	private static void DrawFloatDeltaBadge(Rect rect, float delta)
	{
		if (Mathf.Abs(delta) < 0.05f)
		{
			return;
		}
		Color prev = GUI.color;
		GUI.color = (delta > 0f) ? new Color(0.35f, 1.0f, 0.45f, 1f) : new Color(1.0f, 0.40f, 0.36f, 1f);
		string txt = (delta > 0f) ? ("+" + delta.ToString("F1")) : delta.ToString("F1");
		GUI.Label(rect, txt, "txt12_w");
		GUI.color = prev;
	}

	/// <summary>
	/// 初始化主角模型、武器/防具背包存档、已开启槽位数及各子脚本引用。
	/// </summary>
	private void Awake()
	{
		cha1 = GameObject.FindWithTag("Player").transform;
		weapon_seed = PlayerPrefsX.GetIntArray(SaveKeys.WeaponSeeds);
		costume_seed = PlayerPrefsX.GetIntArray(SaveKeys.ArmorSeeds);
		script_hammer = ef_hammer.GetComponent<Ef_forge_hammer>();
		script_weaponstat = GetComponent<WeaponStat>();
		script_name = GetComponent<Language_Costume>();
		script_costume = cha1.GetComponent<Cha_Costume>();
		script_weapon = weapon_dummy.GetComponent<Cha_Weapon>();
		slot_weapon = Crypto.Load_int_key(SaveKeys.WeaponSlotCount);
		slot_costume = Crypto.Load_int_key(SaveKeys.ArmorSlotCount);
		language = PlayerPrefs.GetInt("language");
		weapon_plusup = PlayerPrefsX.GetIntArray(SaveKeys.WeaponEnhanceLevels);
		// 特定渠道号（10148）对武器强化初始化额外加收 5 曲玉
		int gameNo = Crypto.gameNo;
		if (gameNo == 10148)
		{
			margin = 5;
		}
	}

	/// <summary>
	/// 刷新货币、强化石库存与特殊装备解锁表（如关闭充值商店返回后同步资产状态）。
	/// </summary>
	private void OnEnable()
	{
		coin = Crypto.Load_int_key(SaveKeys.Coin);
		jade = Crypto.Load_int_key(SaveKeys.Jade);
		gem_inven = PlayerPrefsX.GetIntArray(SaveKeys.GemCounts);
		unlock_costume = PlayerPrefsX.GetIntArray(SaveKeys.UnlockedCostumes);
		unlock_weapon = PlayerPrefsX.GetIntArray(SaveKeys.UnlockedWeapons);
	}

	/// <summary>
	/// 加载当前穿戴装备展示、底部槽位图标/星级缓存、入场滑入动画初始位置及教程提示。
	/// </summary>
	private void Start()
	{
		tutorial = Crypto.Load_int_key("tutorial");
		if (tutorial == 3)
		{
			InvokeRepeating("Warning_iconsize", 0.1f, 0.34f);
		}
		selectequip = (cur_equip = Crypto.Load_int_key(SaveKeys.EquippedArmorSlotIndex));
		selectweapon = (cur_weapon = Crypto.Load_int_key(SaveKeys.EquippedWeaponSlotIndex));
		SetUpWeapon(weapon_seed[selectweapon]);
		SetUpArmor(costume_seed[cur_equip]);
		RefreshEquippedComparisonCache();
		oldweapon_meshkind = selweapon_meshkind;
		oldweapon_kind = selweapon_kind;
		script_weapon.SetWeapon(selweapon_meshkind, selweapon_kind);
		dragrange = ScreenAdapter.GetBottomDragMaxY(0.375f);
		bg_posX_l = -380;
		bg_posX_r = 480;
		icon_posY = 320;
		cha1.GetComponent<Animation>().Play("costume");
		if (GameObject.FindWithTag("sound") == null)
		{
			sound_UI = (Transform)Object.Instantiate(sound_dummy, Vector3.zero, Quaternion.identity);
		}
		else
		{
			sound_UI = GameObject.FindWithTag("sound").transform;
		}
		if (sound_UI != null)
		{
			script_soundUI = sound_UI.GetComponent<SoundEf_UI>();
		}
		for (int i = 0; i < slot_weapon; i++)
		{
			bottom_weaponicon[i] = script_weaponstat.IconImage_Only(weapon_seed[i]);
			// 提取武器种子万位上的星级品级（1~4）
			weapon_grade[i] = (short)(weapon_seed[i] % 100000 / 10000);
		}
		for (int j = 0; j < slot_costume; j++)
		{
			bottom_equipicon[j] = costume_seed[j] % 100;
		}
		bg_cha1.localScale = Vector3.zero;
	}

	/// <summary>
	/// 交替切换新手引导触摸提示图标的显示比例（由 InvokeRepeating 定时调用）。
	/// </summary>
	public void Warning_iconsize()
	{
		icon_size = (icon_size + 1) % 2;
	}

	/// <summary>
	/// 按武器表索引与强化石阶数计算单次强化所需金币（强化教程阶段免费）。
	/// </summary>
	public void Cost_upgrade()
	{
		if (tutorial != 3)
		{
			upgradecost = (int)((float)(selweapon_index * 12 + 7) * 0.5f * (0.4f * (float)(select_gem + 1) + 0.6f) * 13f);
		}
		else
		{
			upgradecost = 0;
		}
	}

	/// <summary>
	/// 启动提示弹窗自动关闭的倒计时。
	/// </summary>
	public void Delay(float t)
	{
		b_delay = true;
		f_delay = t;
	}

	/// <summary>
	/// 解析武器编码种子，叠加选中槽位的强化攻击力并计算最大强化次数上限。
	/// </summary>
	public void SetUpWeapon(int _index)
	{
		script_weaponstat.SetStat(_index);
		selweapon_index = script_weaponstat.weapon_index;
		selweapon_cost = script_weaponstat.weapon_cost;
		selweapon_meshkind = script_weaponstat.weapon_meshkind;
		selweapon_kind = script_weaponstat.weapon_kind;
		selweapon_grade = script_weaponstat.weapon_grade;
		selweapon_name = script_weaponstat.weapon_name;
		selweapon_maxatk = script_weaponstat.weapon_maxatk + weapon_plusup[selectweapon];
		selweapon_minatk = script_weaponstat.weapon_minatk + weapon_plusup[selectweapon];
		selweapon_spd = script_weaponstat.weapon_spd;
		selweapon_special = script_weaponstat.weapon_special;
		selweapon_special_txt = script_weaponstat.weapon_special_txt;
		selweapon_upgrade = script_weaponstat.weapon_upgrade;
		// 武器最大可强化次数为（星级 + 2），封顶 6 次
		upgradelimit = Mathf.Min(selweapon_grade + 2, 6);
	}

	/// <summary>
	/// 解析防具编码种子（外观编号、特殊词条与防御加成）并获取对应售价/购买价。
	/// </summary>
	public void SetUpArmor(int _index)
	{
		// 防具种子十进制位编码：[万位+: 防御加成][千位: 特殊词条][百位: 占位标志][十/个位: 外观索引]
		selequip_index = _index % 100;
		selequip_cost = cost_armor[selectequip];
		_index /= 100;
		int[] seedDigits = new int[2];
		for (int i = 0; i < 2; i++)
		{
			seedDigits[i] = _index % 10;
			_index /= 10;
		}
		selequip_special = seedDigits[1];
		selequip_hp = _index;
	}

	/// <summary>
	/// 驱动面板入场滑入、底部列表横向拖拽滚动、强化敲锤动画流程及角色朝向插值。
	/// </summary>
	private void Update()
	{
		if (!imagemovefinish)
		{
			if (bg_posX_l < -64)
			{
				bg_posX_l = (int)((float)bg_posX_l + Mathf.Min(-bg_posX_l, Time.deltaTime * 600f));
			}
			else
			{
				bg_posX_l = -64;
				bg_posX_r = (int)((float)bg_posX_r - Mathf.Min(bg_posX_r, Time.deltaTime * 1500f));
				if (bg_posX_r <= 0)
				{
					bg_posX_r = 0;
					icon_posY = (int)((float)icon_posY - Mathf.Min(icon_posY, Time.deltaTime * 500f));
					if (icon_posY <= 240)
					{
						icon_posY = 240;
						imagemovefinish = true;
					}
				}
			}
		}
		if (Input.GetMouseButtonDown(0))
		{
			if (Input.mousePosition.y < dragrange)
			{
				dragOn = true;
				prevposX = Input.mousePosition.x;
				currentX = dragposX;
			}
		}
		else if (Input.GetMouseButtonUp(0))
		{
			dragOn = false;
			scrollOn = false;
		}
		if (dragOn)
		{
			if (Mathf.Abs(Input.mousePosition.x - prevposX) > 8f)
			{
				scrollOn = true;
			}
			dragposX = (Input.mousePosition.x - prevposX) * (480f / ScreenAdapter.ViewportWidth) + currentX;
			dragposX = Mathf.Min(dragposX, 0f);
			dragposX = Mathf.Max(dragposX, -300f);
		}
		// PC 鼠标滚轮 / 触控板双指横向滚动装备栏
		float wheelDelta = Input.mouseScrollDelta.y - Input.mouseScrollDelta.x;
		if (Mathf.Abs(wheelDelta) > 0.01f)
		{
			dragposX = Mathf.Clamp(dragposX + wheelDelta * 26f, -300f, 0f);
		}
		if (b_delay)
		{
			f_delay -= Time.deltaTime;
			if (f_delay <= 0f)
			{
				b_delay = false;
				f_delay = 0f;
			}
		}
		// 强化流程状态机：1=选石飞入，2=强化石飞入确认，3=铁锤锻打蓄力，4+=结算特效展开
		if (pop_upgrade == 1)
		{
			cur_iconpos = Vector2.MoveTowards(cur_iconpos, targetpos, Time.deltaTime * 1000f);
		}
		else if (pop_upgrade == 2)
		{
			cur_iconpos2 = Vector2.MoveTowards(cur_iconpos2, targetpos2, Time.deltaTime * 600f);
		}
		else if (pop_upgrade == 3)
		{
			if (f_delay < 0f)
			{
				// 总锻打次数 = 强化石阶数(0~4) + 4，高阶强化石提供更多锤击次数以冲刺更高蓄力档位
				if (hitcount < select_gem + 4)
				{
					script_hammer.HammerHit();
					hitcount++;
					f_delay = 1.2f;
				}
				else
				{
					ef_result.gameObject.SetActive(true);
					ef_result.localScale = Vector3.zero;
					pop_upgrade = 4;
					hitcount = 0;
					f_delay = 0f;
					Delay(1f);
					plusfactor = SinglePlayerBalance.ClampForgePlusFactor(plusfactor);
					weapon_plusup[selectweapon] += plusfactor;
					// 武器种子十万位表示已强化次数，本次强化完成加 1（+100000）
					weapon_seed[selectweapon] += 100000;
					SetUpWeapon(weapon_seed[selectweapon]);
					PlayerPrefsX.SetIntArray(SaveKeys.WeaponEnhanceLevels, weapon_plusup);
					PlayerPrefsX.SetIntArray(SaveKeys.WeaponSeeds, weapon_seed);
					if (selectweapon == cur_weapon)
					{
						Crypto.Save_int_key(SaveKeys.EquippedWeaponMaxAtk, selweapon_maxatk);
						Crypto.Save_int_key(SaveKeys.EquippedWeaponMinAtk, selweapon_minatk);
						RefreshEquippedComparisonCache();
					}
				}
			}
			else
			{
				f_delay -= Time.deltaTime;
			}
			hitgaugeX = Mathf.Lerp(hitgaugeX, targetgaugeX, Time.deltaTime * 6f);
		}
		else if (pop_upgrade >= 4)
		{
			ef_result.localScale = Vector3.MoveTowards(ef_result.localScale, Vector3.one * 2.1f, Time.deltaTime * 15f);
		}
		if (menu_kind == 1)
		{
			cha1.rotation = Quaternion.Lerp(cha1.rotation, Quaternion.LookRotation(-Vector3.forward), Time.deltaTime * 4f);
		}
		else
		{
			cha1.rotation = Quaternion.Lerp(cha1.rotation, Quaternion.LookRotation(Vector3.forward), Time.deltaTime * 4f);
		}
	}

	/// <summary>
	/// 锻造铁锤动画命中帧回调：播放敲击音效并随机推进强化蓄力条（上限 208）。
	/// </summary>
	public void Impact()
	{
		base.GetComponent<AudioSource>().Play();
		targetgaugeX = (float)SinglePlayerBalance.RollForgeHammerProgress() + hitgaugeX;
		targetgaugeX = Mathf.Min(targetgaugeX, 208f);
	}

	/// <summary>
	/// 控制主角预览模型及背景板的显示或隐藏。
	/// </summary>
	public void HideCha(bool _hide)
	{
		if (_hide)
		{
			cha1.position = new Vector3(-0.03f, -0.28f, 2f);
			bg_cha1.localScale = Vector3.zero;
		}
		else
		{
			cha1.position = new Vector3(-0.03f, -0.28f, -1f);
			bg_cha1.localScale = new Vector3(1.7f, 2.4f, 1f);
		}
	}

	/// <summary>
	/// 绘制铁匠铺主界面、武器/防具管理与强化界面以及全部确认弹窗（以 960x640 为基准分辨率）。
	/// </summary>
	private void OnGUI()
	{
		GUI.matrix = ScreenAdapter.GuiMatrix;
		GUI.skin = basicSkin;
		GUI.DrawTexture(Crypto.Rect2(bg_posX_l, 0f, 320f, 320f), bg_status);
		GUI.DrawTexture(Crypto.Rect2(120f, 30f, 100f, 50f), txt_name);
		GUI.Box(Crypto.Rect2(212f, 35f, 80f, 24f), Language.intxt[language, 73]);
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
		if (confirm > 0)
		{
			GUI.enabled = false;
		}
		else
		{
			GUI.enabled = true;
		}
		if (menu_kind == 0)
		{
			GUI.Label(Crypto.Rect2(204f, 66f, 240f, 32f), Language.intxt[language, 19], "txt12_0");
			for (int i = 0; i < 2; i++)
			{
				GUI.DrawTexture(Crypto.Rect2(243 + i * 100, 100f, 64f, 64f), invenkind[i]);
				if (GUI.Button(Crypto.Rect2(243 + i * 100, 100f, 64f, 64f), string.Empty, sub_menu))
				{
					HideCha(false);
					if (sound_UI != null)
					{
						script_soundUI.SoundOn(0);
					}
					menu_kind = i + 1;
					if (menu_kind == 1)
					{
						selectweapon = cur_weapon;
						SetUpWeapon(weapon_seed[selectweapon]);
						script_weapon.SetWeapon(selweapon_meshkind, selweapon_kind);
					}
					bg_posX_r = 480;
					icon_posY = 320;
					imagemovefinish = false;
				}
			}
			for (int j = 0; j < 5; j++)
			{
				if (gem_inven[j] > 0)
				{
					GUI.color = Color.white;
				}
				else
				{
					GUI.color = empty;
				}
				GUI.DrawTexture(Crypto.Rect2(216 + j * 46, 177f, 32f, 32f), gem_tex[j]);
				GUI.color = Color.white;
				GUI.Box(Crypto.Rect2(216 + j * 46, 208f, 32f, 16f), string.Empty + gem_inven[j]);
			}
			if (GUI.Button(Crypto.Rect2(330f, 18f, 82f, 28f), (language == 1) ? "演武试刀" : "Test Build", bt_yesno))
			{
				if (sound_UI != null)
				{
					script_soundUI.SoundOn(0);
				}
				EndgameModes.StartTraining("Forge");
				Crypto.Save_int_key("cur_stage_kind", 1);
				Crypto.Save_int_key(SaveKeys.CurrentDifficulty, 0);
				Crypto.Save_int_key("play_kind", 5);
				SceneManager.LoadScene("Loading");
				return;
			}
			if (GUI.Button(Crypto.Rect2(416f, 0f, 64f, 64f), string.Empty, bt_back))
			{
				if (sound_UI != null)
				{
					script_soundUI.SoundOn(1);
				}
				SceneManager.LoadScene("Map");
			}
			if (tutorial == 3)
			{
				GUI.DrawTexture(Crypto.Rect2(247f, 102f, icon_size * 64, icon_size * 64), please_touch);
			}
		}
		else
		{
			if (pop_upgrade <= 0)
			{
				GUI.DrawTexture(Crypto.Rect2(90f, icon_posY - 30, 64f, 32f), tab_1);
				GUI.DrawTexture(Crypto.Rect2(20f, icon_posY - 30, 64f, 32f), tab_2);
				GUI.DrawTexture(Crypto.Rect2(bg_posX_r, 242f, 480f, 100f), bg_black);
				if (subkind == 0)
				{
					GUI.DrawTexture(Crypto.Rect2(bg_posX_r, 242f, 480f, 4f), fillbox_normal);
				}
				else
				{
					GUI.DrawTexture(Crypto.Rect2(bg_posX_r, 242f, 480f, 4f), fillbox_unique);
				}
				if (GUI.Button(Crypto.Rect2(20f, icon_posY - 30, 64f, 32f), string.Empty, bt_empty))
				{
					if (sound_UI != null)
					{
						script_soundUI.SoundOn(0);
					}
					subkind = 0;
				}
				else if (GUI.Button(Crypto.Rect2(90f, icon_posY - 30, 64f, 32f), string.Empty, bt_empty))
				{
					if (sound_UI != null)
					{
						script_soundUI.SoundOn(0);
					}
					subkind = 1;
				}
			}
			if (menu_kind == 1)
			{
				if (pop_upgrade == 1)
				{
					GUI.DrawTexture(Crypto.Rect2(294f, 82f, 64f, 64f), bg_upgrade);
					GUI.DrawTexture(Crypto.Rect2(230f, 78f, 192f, 72f), bg_black);
					GUI.DrawTexture(Crypto.Rect2(294f, 82f, 64f, 64f), emptyslot);
					if (selweapon_upgrade > 0)
					{
						GUI.Label(Crypto.Rect2(363f, 80f, 64f, 32f), selweapon_upgrade + " / " + upgradelimit + "\r\n" + Language.intxt[language, 384], "txt12_w");
						if (GUI.Button(Crypto.Rect2(378f, 110f, 32f, 32f), string.Empty, bt_init))
						{
							if (sound_UI != null)
							{
								script_soundUI.SoundOn(0);
							}
							confirm = 11;
						}
					}
					if (!maxupgrade)
					{
						GUI.Label(Crypto.Rect2(197f, 164f, 256f, 14f), Language.intxt[language, 29], "txt12_0");
						GUI.DrawTexture(Crypto.Rect2(197f, 232f, 256f, 64f), pop_blank);
						for (int k = 0; k < 5; k++)
						{
							if (gem_inven[k] > 0)
							{
								GUI.color = Color.white;
								if (GUI.Button(Crypto.Rect2(216 + k * 46, 240f, 32f, 32f), string.Empty, sub_menu))
								{
									if (sound_UI != null)
									{
										script_soundUI.SoundOn(0);
									}
									if (tutorial == 3 && k != 0)
									{
										Delay(1f);
										confirm = 8;
										return;
									}
									cur_iconpos2 = new Vector2(216 + k * 46, 230f);
									select_gem = k;
									Cost_upgrade();
									pop_upgrade = 2;
								}
							}
							else
							{
								GUI.color = empty;
							}
							GUI.DrawTexture(Crypto.Rect2(216 + k * 46, 240f, 32f, 32f), gem_tex[k]);
							GUI.color = Color.white;
							GUI.Box(Crypto.Rect2(216 + k * 46, 270f, 32f, 16f), string.Empty + gem_inven[k]);
						}
					}
					else
					{
						GUI.Label(Crypto.Rect2(197f, 164f, 256f, 14f), Language.intxt[language, 377], "txt12_0");
					}
					if (GUI.Button(Crypto.Rect2(378f, 198f, 64f, 32f), Language.intxt[language, 3], bt_yesno))
					{
						if (sound_UI != null)
						{
							script_soundUI.SoundOn(1);
						}
						HideCha(false);
						pop_upgrade = 0;
					}
					GUI.DrawTexture(Crypto.Rect2(cur_iconpos.x, cur_iconpos.y, 64f, 64f), weaponicon[selweapon_meshkind]);
				}
				else if (pop_upgrade == 2)
				{
					GUI.DrawTexture(Crypto.Rect2(294f, 82f, 64f, 64f), bg_upgrade);
					GUI.DrawTexture(Crypto.Rect2(294f, 82f, 64f, 64f), weaponicon[selweapon_meshkind]);
					GUI.DrawTexture(Crypto.Rect2(294f, 82f, 64f, 64f), emptyslot);
					GUI.DrawTexture(Crypto.Rect2(340f, 158f, 16f, 16f), icon_coin);
					GUI.DrawTexture(Crypto.Rect2(212f, 130f, 50f, 50f), bg_hammerhit);
					GUI.Label(Crypto.Rect2(232f, 150f, 16f, 16f), string.Empty + (select_gem + 4 - hitcount), "txt12_0");
					GUI.Label(Crypto.Rect2(270f, 158f, 64f, 14f), Language.intxt[language, 63], "txt12_0");
					GUI.Label(Crypto.Rect2(340f, 158f, 64f, 14f), string.Empty + upgradecost, "txt12_0");
					if (GUI.Button(Crypto.Rect2(308f, 198f, 64f, 32f), Language.intxt[language, 205], bt_yesno))
					{
						if (sound_UI != null)
						{
							script_soundUI.SoundOn(0);
						}
						if (coin >= upgradecost)
						{
							if (tutorial == 3)
							{
								Crypto.Save_int_key("tutorial", -1);
							}
							if (Crypto.Property_change(-upgradecost, false))
							{
								coin -= upgradecost;
								gem_inven[select_gem]--;
								PlayerPrefsX.SetIntArray(SaveKeys.GemCounts, gem_inven);
								f_delay = 1f;
								plusfactor = 0;
								pop_upgrade = 3;
								ef_hammer.gameObject.SetActive(true);
							}
						}
						else
						{
							confirm = 3;
							Delay(1f);
						}
					}
					else if (GUI.Button(Crypto.Rect2(378f, 198f, 64f, 32f), Language.intxt[language, 3], bt_yesno))
					{
						if (sound_UI != null)
						{
							script_soundUI.SoundOn(1);
						}
						pop_upgrade = 1;
					}
					GUI.DrawTexture(Crypto.Rect2(cur_iconpos2.x, cur_iconpos2.y, 32f, 32f), gem_tex[select_gem]);
				}
				else if (pop_upgrade == 3)
				{
					// 蓄力条每满 50 像素强化增幅 +1（最高 208 -> +4）
					plusfactor = (int)(hitgaugeX / 50f);
					if (plusfactor != oldplusfactor)
					{
						Object.Instantiate(pt_plus, new Vector3(-0.3f * (float)plusfactor + 0.1f, -0.22f, -0.4f), Quaternion.identity);
						oldplusfactor = plusfactor;
					}
					GUI.DrawTexture(Crypto.Rect2(200f, 168f, 256f, 64f), bg_hitgauge);
					GUI.DrawTexture(Crypto.Rect2(218f, 196f, hitgaugeX, 13f), gauge);
					GUI.DrawTexture(Crypto.Rect2(212f, 130f, 50f, 50f), bg_hammerhit);
					GUI.Label(Crypto.Rect2(232f, 150f, 16f, 16f), string.Empty + (select_gem + 4 - hitcount), "txt12_0");
					for (int tierIndex = 0; tierIndex < 4; tierIndex++)
					{
						if (hitgaugeX >= (float)(50 * tierIndex + 50))
						{
							GUI.Label(Crypto.Rect2(50 * tierIndex + 250, 163f, 40f, 40f), "+ " + (weapon_plusup[selectweapon] + 1 + tierIndex), "txt12_w");
						}
						else
						{
							GUI.Label(Crypto.Rect2(50 * tierIndex + 250, 163f, 40f, 40f), "+ " + (weapon_plusup[selectweapon] + 1 + tierIndex), "txt12_0");
						}
					}
				}
				else if (pop_upgrade == 4)
				{
					GUI.DrawTexture(Crypto.Rect2(294f, 82f, 64f, 64f), weaponicon[selweapon_meshkind]);
					GUI.DrawTexture(Crypto.Rect2(200f, 168f, 256f, 64f), bg_hitgauge);
					GUI.DrawTexture(Crypto.Rect2(218f, 196f, hitgaugeX, 13f), gauge);
					if (f_delay == 0f)
					{
						pop_upgrade = 5;
					}
					for (int m = 0; m < 4; m++)
					{
						if (hitgaugeX >= (float)(50 * m + 50))
						{
							GUI.Label(Crypto.Rect2(50 * m + 250, 163f, 40f, 40f), "+ " + (weapon_plusup[selectweapon] + 1 - plusfactor + m), "txt12_w");
						}
						else
						{
							GUI.Label(Crypto.Rect2(50 * m + 250, 163f, 40f, 40f), "+ " + (weapon_plusup[selectweapon] + 1 - plusfactor + m), "txt12_0");
						}
					}
				}
				else if (pop_upgrade == 5)
				{
					GUI.DrawTexture(Crypto.Rect2(294f, 82f, 64f, 64f), weaponicon[selweapon_meshkind]);
					GUI.DrawTexture(Crypto.Rect2(222f, 187f, 200f, 16f), titlebase);
					GUI.DrawTexture(Crypto.Rect2(340f, 187f, 16f, 16f), stat_arrow);
					GUI.DrawTexture(Crypto.Rect2(276f, 150f, 98f, 20f), bg_black);
					if (weapon_plusup[selectweapon] > 0)
					{
						GUI.Label(Crypto.Rect2(276f, 150f, 98f, 20f), script_name.txt_cos[language, selweapon_name] + " + " + weapon_plusup[selectweapon], "txt12_w");
					}
					else
					{
						GUI.Label(Crypto.Rect2(276f, 150f, 98f, 20f), script_name.txt_cos[language, selweapon_name], "txt12_w");
					}
					GUI.Label(Crypto.Rect2(224f, 188f, 64f, 14f), Language.intxt[language, 141], "txt12_w");
					GUI.Label(Crypto.Rect2(244f, 188f, 128f, 14f), selweapon_minatk - plusfactor + " - " + (selweapon_maxatk - plusfactor), "txt12_w");
					GUI.Label(Crypto.Rect2(324f, 188f, 128f, 14f), selweapon_minatk + " - " + selweapon_maxatk, "txt12_w");
					if (GUI.Button(Crypto.Rect2(378f, 144f, 64f, 32f), Language.intxt[language, 0], bt_yesno))
					{
						if (sound_UI != null)
						{
							script_soundUI.SoundOn(0);
						}
						HideCha(false);
						pop_upgrade = 0;
						ef_result.gameObject.SetActive(false);
						ef_hammer.gameObject.SetActive(false);
						if (tutorial == 3)
						{
							tutorial = -1;
							Delay(1f);
							confirm = 9;
						}
					}
				}
				else
				{
					GUI.DrawTexture(Crypto.Rect2(256f, 69f, 146f, 16f), titlebase);
					if (weapon_plusup[selectweapon] > 0)
					{
						GUI.Label(Crypto.Rect2(266f, 70f, 128f, 14f), script_name.txt_cos[language, selweapon_name] + " + " + weapon_plusup[selectweapon], "txt12_w");
					}
					else
					{
						GUI.Label(Crypto.Rect2(266f, 70f, 128f, 14f), script_name.txt_cos[language, selweapon_name], "txt12_w");
					}
					GUI.DrawTexture(Crypto.Rect2(410f, 64f, 26f, 26f), weapon_kindicon[selweapon_kind]);
					if (GUI.Button(Crypto.Rect2(378f, 198f, 64f, 32f), Language.intxt[language, 3], bt_yesno))
					{
						if (sound_UI != null)
						{
							script_soundUI.SoundOn(1);
						}
						selectweapon = -1;
						script_weapon.SetWeapon(oldweapon_meshkind, oldweapon_kind);
						selectweapon = cur_weapon;
						menu_kind = 0;
						subkind = 0;
						HideCha(true);
					}
					if (selweapon_upgrade < upgradelimit)
					{
						if (GUI.Button(Crypto.Rect2(306f, 88f, 128f, 32f), Language.intxt[language, 205], bt_upgrade))
						{
							if (sound_UI != null)
							{
								script_soundUI.SoundOn(0);
							}
							maxupgrade = false;
							if (tutorial == 3)
							{
								if (cur_weapon != 0)
								{
									confirm = 8;
									Delay(1f);
								}
								else
								{
									cur_iconpos = Vector2.right * (selectweapon * 76 + 18) + Vector2.up * (icon_posY + 8);
									hitgaugeX = 0f;
									targetgaugeX = 0f;
									pop_upgrade = 1;
									HideCha(true);
								}
							}
							else
							{
								// 特殊武器（槽位 6~15）在列表中的显示位置相对首格需减去 6 并叠加横向拖拽偏移
								int displaySlotIndex = selectweapon;
								if (displaySlotIndex >= 6)
								{
									displaySlotIndex -= 6;
								}
								cur_iconpos = Vector2.right * ((float)(displaySlotIndex * 76 + 18) + dragposX) + Vector2.up * (icon_posY + 8);
								hitgaugeX = 0f;
								targetgaugeX = 0f;
								pop_upgrade = 1;
								HideCha(true);
							}
						}
					}
					else if (GUI.Button(Crypto.Rect2(306f, 88f, 128f, 32f), "MAX", bt_upgrade))
					{
						if (sound_UI != null)
						{
							script_soundUI.SoundOn(1);
						}
						maxupgrade = true;
						cur_iconpos = Vector2.right * (selectweapon * 76 + 18) + Vector2.up * (icon_posY + 8);
						hitgaugeX = 0f;
						targetgaugeX = 0f;
						pop_upgrade = 1;
						HideCha(true);
					}
					for (int upgradeSlotIndex = 0; upgradeSlotIndex < upgradelimit; upgradeSlotIndex++)
					{
						if (upgradeSlotIndex < selweapon_upgrade)
						{
							GUI.DrawTexture(Crypto.Rect2(412 - upgradelimit * 3 + upgradeSlotIndex * 6, 98f, 3f, 12f), upgrade_slot);
						}
						else
						{
							GUI.DrawTexture(Crypto.Rect2(412 - upgradelimit * 3 + upgradeSlotIndex * 6, 98f, 3f, 12f), upgrade_emptyslot);
						}
					}
					// 槽位 6~15 为商店/特殊武器，槽位 0~5 为普通掉落背包武器
					if (selectweapon >= 6)
					{
						for (int uniqueStatRow = 0; uniqueStatRow < 4; uniqueStatRow++)
						{
							GUI.DrawTexture(Crypto.Rect2(302f, 120 + uniqueStatRow * 20, 140f, 16f), titlebase_w);
						}
						GUI.Label(Crypto.Rect2(300f, 120f, 128f, 16f), Language.intxt[language, 141] + "   " + selweapon_minatk + " - " + selweapon_maxatk, "txt12_0");
						GUI.Label(Crypto.Rect2(306f, 140f, 128f, 16f), Language.intxt[language, 153] + "   " + (selweapon_spd * 100f).ToString("F1"), "txt12_0");
						if (selectweapon != cur_weapon)
						{
							DrawStatDeltaBadge(Crypto.Rect2(430f, 120f, 48f, 16f), selweapon_maxatk - equipped_maxatk);
							DrawFloatDeltaBadge(Crypto.Rect2(430f, 140f, 48f, 16f), (selweapon_spd - equipped_spd) * 100f);
						}
						GUI.Label(Crypto.Rect2(306f, 160f, 128f, 16f), script_name.txt_cos[language, 120], "txt12_b");
						GUI.Label(Crypto.Rect2(306f, 180f, 128f, 16f), script_name.txt_cos[language, selweapon_special_txt], "txt12_b");
						if (unlock_weapon[selectweapon - 6] == 0)
						{
							GUI.Box(Crypto.Rect2(214f, 190f, 64f, 20f), "    " + selweapon_cost);
							GUI.DrawTexture(Crypto.Rect2(218f, 192f, 16f, 16f), icon_jade);
							if (GUI.Button(Crypto.Rect2(308f, 198f, 64f, 32f), Language.intxt[language, 6], bt_yesno))
							{
								if (sound_UI != null)
								{
									script_soundUI.SoundOn(0);
								}
								// 价格 < 1000 按曲玉结算，否则按金币结算
								if (selweapon_cost < 1000)
								{
									if (jade >= selweapon_cost)
									{
										confirm = 10;
									}
									else
									{
										confirm = 2;
										Delay(1f);
									}
								}
								else if (coin >= selweapon_cost)
								{
									confirm = 10;
								}
								else
								{
									confirm = 3;
									Delay(1f);
								}
							}
						}
						else if (cur_weapon != selectweapon && GUI.Button(Crypto.Rect2(308f, 198f, 64f, 32f), Language.intxt[language, 10], bt_yesno))
						{
							if (sound_UI != null)
							{
								script_soundUI.SoundOn(0);
							}
							Crypto.Save_int_key(SaveKeys.EquippedWeaponSlotIndex, selectweapon);
							Crypto.Save_int_key(SaveKeys.EquippedWeaponKindAndMesh, selweapon_meshkind + selweapon_kind * 100);
							Crypto.Save_int_key(SaveKeys.EquippedWeaponMaxAtk, selweapon_maxatk);
							Crypto.Save_int_key(SaveKeys.EquippedWeaponMinAtk, selweapon_minatk);
							Crypto.Save_int_key(SaveKeys.EquippedWeaponAtkSpeedX100, (int)(selweapon_spd * 100f));
							Crypto.Save_int_key(SaveKeys.EquippedWeaponGradeAndSpecial, selweapon_grade * 10 + selweapon_special);
							cur_weapon = selectweapon;
							oldweapon_meshkind = selweapon_meshkind;
							oldweapon_kind = selweapon_kind;
							RefreshEquippedComparisonCache();
						}
					}
					else
					{
						for (int normalStatRow = 0; normalStatRow < 3; normalStatRow++)
						{
							GUI.DrawTexture(Crypto.Rect2(302f, 124 + normalStatRow * 20, 140f, 16f), titlebase_w);
						}
						GUI.Label(Crypto.Rect2(300f, 124f, 128f, 16f), Language.intxt[language, 141] + "   " + selweapon_minatk + " - " + selweapon_maxatk, "txt12_0");
						GUI.Label(Crypto.Rect2(306f, 144f, 128f, 16f), Language.intxt[language, 153] + "   " + (selweapon_spd * 100f).ToString("F1"), "txt12_0");
						if (selectweapon != cur_weapon)
						{
							DrawStatDeltaBadge(Crypto.Rect2(430f, 124f, 48f, 16f), selweapon_maxatk - equipped_maxatk);
							DrawFloatDeltaBadge(Crypto.Rect2(430f, 144f, 48f, 16f), (selweapon_spd - equipped_spd) * 100f);
						}
						if (selweapon_grade > 1)
						{
							GUI.Label(Crypto.Rect2(306f, 164f, 128f, 16f), script_name.txt_cos[language, selweapon_special_txt], "txt12_b");
						}
						else
						{
							GUI.Label(Crypto.Rect2(306f, 164f, 128f, 16f), script_name.txt_cos[language, selweapon_special_txt], "txt12_0");
						}
						for (int starIndex = 0; starIndex < selweapon_grade; starIndex++)
						{
							GUI.DrawTexture(Crypto.Rect2(234 - selweapon_grade * 7 + starIndex * 14, 70f, 16f, 16f), star_grade);
						}
						if (cur_weapon != selectweapon && GUI.Button(Crypto.Rect2(308f, 198f, 64f, 32f), Language.intxt[language, 10], bt_yesno))
						{
							if (sound_UI != null)
							{
								script_soundUI.SoundOn(0);
							}
							Crypto.Save_int_key(SaveKeys.EquippedWeaponSlotIndex, selectweapon);
							Crypto.Save_int_key(SaveKeys.EquippedWeaponKindAndMesh, selweapon_meshkind + selweapon_kind * 100);
							Crypto.Save_int_key(SaveKeys.EquippedWeaponMaxAtk, selweapon_maxatk);
							Crypto.Save_int_key(SaveKeys.EquippedWeaponMinAtk, selweapon_minatk);
							Crypto.Save_int_key(SaveKeys.EquippedWeaponAtkSpeedX100, (int)(selweapon_spd * 100f));
							// 普通武器写入战斗品级时上限截断为 3（十位品级 + 个位特效编号）
							int cappedGrade = Mathf.Min(selweapon_grade, 3);
							Crypto.Save_int_key(SaveKeys.EquippedWeaponGradeAndSpecial, cappedGrade * 10 + selweapon_special);
							cur_weapon = selectweapon;
							oldweapon_meshkind = selweapon_meshkind;
							oldweapon_kind = selweapon_kind;
							RefreshEquippedComparisonCache();
						}
						if (GUI.Button(Crypto.Rect2(260f, 198f, 32f, 32f), string.Empty, erase))
						{
							if (sound_UI != null)
							{
								script_soundUI.SoundOn(0);
							}
							if (tutorial == 3)
							{
								confirm = 8;
								Delay(1f);
							}
							else if (selectweapon != cur_weapon)
							{
								confirm = 4;
							}
							else
							{
								confirm = 6;
								Delay(1f);
							}
						}
					}
					bool canReforgeWeapon = (selectweapon >= 0 && selectweapon < 6 && weapon_seed[selectweapon] > 0)
						|| (selectweapon >= 6 && selectweapon - 6 < unlock_weapon.Length && unlock_weapon[selectweapon - 6] > 0);
					if (canReforgeWeapon)
					{
						if (GUI.Button(Crypto.Rect2(190f, 198f, 64f, 32f), (language == 1) ? "重铸" : "Reforge", bt_yesno))
						{
							if (sound_UI != null)
							{
								script_soundUI.SoundOn(0);
							}
							if (tutorial == 3)
							{
								confirm = 8;
								Delay(1f);
							}
							else
							{
								int reforgeCost = SinglePlayerBalance.GetReforgeCoinCost(selweapon_index);
								if (coin >= reforgeCost)
								{
									confirm = 13;
								}
								else
								{
									confirm = 3;
									Delay(1f);
								}
							}
						}
					}
					if (!string.IsNullOrEmpty(reforgeNotice) && Time.realtimeSinceStartup < reforgeNoticeUntil)
					{
						GUI.Box(Crypto.Rect2(184f, 36f, 256f, 22f), reforgeNotice);
					}
					// subkind = 0 显示普通背包 6 格，subkind > 0 显示可横向拖拽的 10 把特殊武器
					if (subkind == 0)
					{
						for (int weaponSlotIndex = 0; weaponSlotIndex < 6; weaponSlotIndex++)
						{
							if (GUI.Button(Crypto.Rect2(weaponSlotIndex * 76 + 18, icon_posY + 8, 64f, 64f), string.Empty, bt_equip))
							{
								if (sound_UI != null)
								{
									script_soundUI.SoundOn(0);
								}
								if (weaponSlotIndex >= slot_weapon)
								{
									confirm = 7;
								}
								else if (weapon_seed[weaponSlotIndex] > 0 && selectweapon != weaponSlotIndex)
								{
									selectweapon = weaponSlotIndex;
									SetUpWeapon(weapon_seed[selectweapon]);
									script_weapon.SetWeapon(selweapon_meshkind, selweapon_kind);
								}
							}
							if (weaponSlotIndex == cur_weapon)
							{
								GUI.DrawTexture(Crypto.Rect2(weaponSlotIndex * 76 + 18, icon_posY + 8, 64f, 64f), c_equip);
							}
							if (weapon_seed[weaponSlotIndex] > 0)
							{
								GUI.DrawTexture(Crypto.Rect2(weaponSlotIndex * 76 + 18, icon_posY + 8, 64f, 64f), weaponicon[bottom_weaponicon[weaponSlotIndex]]);
								for (int slotStarIndex = 0; slotStarIndex < weapon_grade[weaponSlotIndex]; slotStarIndex++)
								{
									GUI.DrawTexture(Crypto.Rect2(weaponSlotIndex * 76 + 49 - weapon_grade[weaponSlotIndex] * 5 + slotStarIndex * 10, icon_posY + 10, 12f, 12f), star_grade);
								}
								GUI.Box(Crypto.Rect2(weaponSlotIndex * 76 + 28, icon_posY + 58, 44f, 18f), "+ " + weapon_plusup[weaponSlotIndex]);
							}
							else if (weaponSlotIndex >= slot_weapon)
							{
								GUI.DrawTexture(Crypto.Rect2(weaponSlotIndex * 76 + 18, icon_posY + 8, 64f, 64f), icon_lock);
							}
						}
					}
					else if (subkind > 0)
					{
						for (int uniqueWeaponIdx = 0; uniqueWeaponIdx < 10; uniqueWeaponIdx++)
						{
							if (GUI.Button(Crypto.Rect2((float)(uniqueWeaponIdx * 76 + 18) + dragposX, icon_posY + 8, 64f, 64f), string.Empty, bt_equip))
							{
								if (sound_UI != null)
								{
									script_soundUI.SoundOn(0);
								}
								if (selectweapon != uniqueWeaponIdx + 6 && !scrollOn)
								{
									selectweapon = uniqueWeaponIdx + 6;
									SetUpWeapon(weapon_seed[selectweapon]);
									script_weapon.SetWeapon(selweapon_meshkind, selweapon_kind);
								}
							}
							if (uniqueWeaponIdx + 6 == cur_weapon)
							{
								GUI.DrawTexture(Crypto.Rect2((float)(uniqueWeaponIdx * 76 + 18) + dragposX, icon_posY + 8, 64f, 64f), c_equip);
							}
							GUI.DrawTexture(Crypto.Rect2((float)(uniqueWeaponIdx * 76 + 18) + dragposX, icon_posY + 8, 64f, 64f), weaponicon[uniqueWeaponIdx + 16]);
							if (unlock_weapon[uniqueWeaponIdx] == 0)
							{
								GUI.DrawTexture(Crypto.Rect2((float)(uniqueWeaponIdx * 76 + 18) + dragposX, icon_posY + 8, 64f, 64f), icon_lock);
							}
						}
					}
				}
				if (tutorial == 3)
				{
					if (cur_weapon == 0)
					{
						if (selectweapon != 0)
						{
							if (subkind != 0)
							{
								GUI.DrawTexture(Crypto.Rect2(22f, icon_posY - 50, icon_size * 64, icon_size * 64), please_touch);
							}
							else
							{
								GUI.DrawTexture(Crypto.Rect2(22f, icon_posY + 10, icon_size * 64, icon_size * 64), please_touch);
							}
						}
						else if (pop_upgrade == 5)
						{
							GUI.DrawTexture(Crypto.Rect2(382f, 126f, icon_size * 64, icon_size * 64), please_touch);
						}
						else if (pop_upgrade == 2)
						{
							GUI.DrawTexture(Crypto.Rect2(312f, 164f, icon_size * 64, icon_size * 64), please_touch);
						}
						else if (pop_upgrade == 1)
						{
							GUI.DrawTexture(Crypto.Rect2(204f, 214f, icon_size * 64, icon_size * 64), please_touch);
						}
						else if (pop_upgrade == 0)
						{
							GUI.DrawTexture(Crypto.Rect2(330f, 76f, icon_size * 64, icon_size * 64), please_touch);
						}
					}
					else if (subkind != 0)
					{
						GUI.DrawTexture(Crypto.Rect2(22f, icon_posY - 50, icon_size * 64, icon_size * 64), please_touch);
					}
					else if (selectweapon != 0)
					{
						GUI.DrawTexture(Crypto.Rect2(22f, icon_posY + 10, icon_size * 64, icon_size * 64), please_touch);
					}
					else if (cur_weapon != 0)
					{
						GUI.DrawTexture(Crypto.Rect2(312f, 166f, icon_size * 64, icon_size * 64), please_touch);
					}
					else
					{
						GUI.DrawTexture(Crypto.Rect2(22f, icon_posY + 10, icon_size * 64, icon_size * 64), please_touch);
					}
				}
			}
			else if (menu_kind == 2)
			{
				GUI.DrawTexture(Crypto.Rect2(256f, 69f, 146f, 16f), titlebase);
				GUI.Label(Crypto.Rect2(266f, 70f, 128f, 14f), string.Empty + script_name.txt_cos[language, selequip_index + 1], "txt12_w");
				if (GUI.Button(Crypto.Rect2(378f, 198f, 64f, 32f), Language.intxt[language, 3], bt_yesno))
				{
					if (sound_UI != null)
					{
						script_soundUI.SoundOn(1);
					}
					selectequip = cur_equip;
					SetUpArmor(costume_seed[selectequip]);
					script_costume.Costume(selequip_index);
					menu_kind = 0;
					subkind = 0;
					HideCha(true);
				}
				// 槽位 6~15 为商店特殊时装，槽位 0~5 为普通背包防具
				if (selectequip >= 6)
				{
					for (int uniqueArmorRow = 0; uniqueArmorRow < 3; uniqueArmorRow++)
					{
						GUI.DrawTexture(Crypto.Rect2(302f, 104 + uniqueArmorRow * 20, 140f, 16f), titlebase_w);
					}
					GUI.Label(Crypto.Rect2(292f, 80f, 150f, 64f), Language.intxt[language, 142] + " + " + selequip_hp, "txt12_0");
					if (selectequip != cur_equip)
					{
						DrawStatDeltaBadge(Crypto.Rect2(430f, 104f, 48f, 16f), selequip_hp - equipped_armor_def);
					}
					GUI.Label(Crypto.Rect2(292f, 100f, 150f, 64f), string.Empty + script_name.txt_cos[language, 35], "txt12_b");
					GUI.Label(Crypto.Rect2(292f, 120f, 150f, 64f), string.Empty + script_name.txt_cos[language, selequip_special + 21], "txt12_b");
					if (unlock_costume[selectequip - 6] > 0)
					{
						if (cur_equip != selectequip && GUI.Button(Crypto.Rect2(308f, 198f, 64f, 32f), Language.intxt[language, 10], bt_yesno))
						{
							if (sound_UI != null)
							{
								script_soundUI.SoundOn(0);
							}
							Crypto.Save_int_key(SaveKeys.EquippedArmorSlotIndex, selectequip);
							Crypto.Save_int_key(SaveKeys.EquippedArmorAppearanceIndex, selequip_index);
							cur_equip = selectequip;
							RefreshEquippedComparisonCache();
						}
					}
					else
					{
						GUI.Box(Crypto.Rect2(214f, 190f, 64f, 20f), "    " + selequip_cost);
						GUI.DrawTexture(Crypto.Rect2(218f, 192f, 16f, 16f), icon_jade);
						if (GUI.Button(Crypto.Rect2(308f, 198f, 64f, 32f), Language.intxt[language, 6], bt_yesno))
						{
							if (sound_UI != null)
							{
								script_soundUI.SoundOn(0);
							}
							if (jade >= selequip_cost)
							{
								confirm = 1;
							}
							else
							{
								confirm = 2;
								Delay(1f);
							}
						}
					}
				}
				else
				{
					for (int normalArmorRow = 0; normalArmorRow < 2; normalArmorRow++)
					{
						GUI.DrawTexture(Crypto.Rect2(302f, 104 + normalArmorRow * 20, 140f, 16f), titlebase_w);
					}
					GUI.Label(Crypto.Rect2(292f, 80f, 150f, 64f), Language.intxt[language, 142] + " + " + selequip_hp, "txt12_0");
					if (selectequip != cur_equip)
					{
						DrawStatDeltaBadge(Crypto.Rect2(430f, 104f, 48f, 16f), selequip_hp - equipped_armor_def);
					}
					if (selequip_special == 0)
					{
						GUI.Label(Crypto.Rect2(292f, 100f, 150f, 64f), string.Empty + script_name.txt_cos[language, selequip_special + 21], "txt12_0");
					}
					else
					{
						GUI.Label(Crypto.Rect2(292f, 100f, 150f, 64f), string.Empty + script_name.txt_cos[language, selequip_special + 21], "txt12_b");
					}
					if (cur_equip != selectequip && GUI.Button(Crypto.Rect2(308f, 198f, 64f, 32f), Language.intxt[language, 10], bt_yesno))
					{
						if (sound_UI != null)
						{
							script_soundUI.SoundOn(0);
						}
						Crypto.Save_int_key(SaveKeys.EquippedArmorSlotIndex, selectequip);
						Crypto.Save_int_key(SaveKeys.EquippedArmorAppearanceIndex, selequip_index);
						cur_equip = selectequip;
						RefreshEquippedComparisonCache();
					}
					if (GUI.Button(Crypto.Rect2(260f, 198f, 32f, 32f), string.Empty, erase))
					{
						if (sound_UI != null)
						{
							script_soundUI.SoundOn(0);
						}
						if (selectequip != cur_equip)
						{
							confirm = 12;
						}
						else
						{
							confirm = 6;
							Delay(1f);
						}
					}
				}
				if (subkind == 0)
				{
					for (int armorSlotIndex = 0; armorSlotIndex < 6; armorSlotIndex++)
					{
						if (GUI.Button(Crypto.Rect2(armorSlotIndex * 76 + 18, icon_posY + 8, 64f, 64f), string.Empty, bt_equip))
						{
							if (sound_UI != null)
							{
								script_soundUI.SoundOn(0);
							}
							if (armorSlotIndex >= slot_costume)
							{
								confirm = 7;
							}
							else if (costume_seed[armorSlotIndex] > 0 && selectequip != armorSlotIndex && !scrollOn)
							{
								selectequip = armorSlotIndex;
								SetUpArmor(costume_seed[selectequip]);
								script_costume.Costume(selequip_index);
							}
						}
						if (costume_seed[armorSlotIndex] > 0)
						{
							if (armorSlotIndex == cur_equip)
							{
								GUI.DrawTexture(Crypto.Rect2(armorSlotIndex * 76 + 18, icon_posY + 8, 64f, 64f), c_equip);
							}
							GUI.DrawTexture(Crypto.Rect2(armorSlotIndex * 76 + 18, icon_posY + 8, 64f, 64f), equipicon[bottom_equipicon[armorSlotIndex]]);
						}
						else if (armorSlotIndex >= slot_costume)
						{
							GUI.DrawTexture(Crypto.Rect2(armorSlotIndex * 76 + 18, icon_posY + 8, 64f, 64f), icon_lock);
						}
					}
				}
				else if (subkind > 0)
				{
					for (int uniqueArmorIdx = 0; uniqueArmorIdx < 10; uniqueArmorIdx++)
					{
						if (GUI.Button(Crypto.Rect2((float)(uniqueArmorIdx * 76 + 18) + dragposX, icon_posY + 8, 64f, 64f), string.Empty, bt_equip))
						{
							if (sound_UI != null)
							{
								script_soundUI.SoundOn(0);
							}
							if (selectequip != uniqueArmorIdx + 6 && !scrollOn)
							{
								selectequip = uniqueArmorIdx + 6;
								SetUpArmor(costume_seed[selectequip]);
								script_costume.Costume(selequip_index);
							}
						}
						if (uniqueArmorIdx + 6 == cur_equip)
						{
							GUI.DrawTexture(Crypto.Rect2((float)(uniqueArmorIdx * 76 + 18) + dragposX, icon_posY + 8, 64f, 64f), c_equip);
						}
						GUI.DrawTexture(Crypto.Rect2((float)(uniqueArmorIdx * 76 + 18) + dragposX, icon_posY + 8, 64f, 64f), equipicon[uniqueArmorIdx + 7]);
						if (unlock_costume[uniqueArmorIdx] == 0)
						{
							GUI.DrawTexture(Crypto.Rect2((float)(uniqueArmorIdx * 76 + 18) + dragposX, icon_posY + 8, 64f, 64f), icon_lock);
						}
					}
				}
			}
		}
		if (confirm <= 0)
		{
			return;
		}
		GUI.enabled = true;
		// 确认弹窗状态机：1=购买特殊时装，2=曲玉不足，3=金币不足，4=出售武器，5=无法继续，6=装备中不可出售，
		// 7=消耗3曲玉扩展背包槽位，8=教程阶段限制，9=强化教程完成，10=购买特殊武器，11=曲玉初始化强化，12=出售防具
		if (confirm == 1)
		{
			GUI.DrawTexture(Crypto.Rect2(112f, 90f, 256f, 128f), pop_blank2);
			GUI.Label(Crypto.Rect2(112f, 120f, 256f, 14f), Language.intxt[language, 310], "txt12_0");
			GUI.DrawTexture(Crypto.Rect2(200f, 148f, 16f, 16f), icon_jade);
			GUI.Label(Crypto.Rect2(224f, 148f, 48f, 16f), string.Empty + selequip_cost, "txt12_b");
			if (GUI.Button(Crypto.Rect2(170f, 180f, 64f, 32f), Language.intxt[language, 0], bt_yesno))
			{
				if (Crypto.Property_change(-selequip_cost, true))
				{
					if (sound_UI != null)
					{
						script_soundUI.SoundOn(0);
					}
					unlock_costume[selectequip - 6] = 1;
					jade -= selequip_cost;
					PlayerPrefsX.SetIntArray(SaveKeys.UnlockedCostumes, unlock_costume);
					PurchaseLog.LogOn(Language.intxt[language, 234] + " (" + selequip_cost + ")\t" + script_name.txt_cos[language, selequip_index + 1]);
				}
				confirm = 0;
			}
			else if (GUI.Button(Crypto.Rect2(240f, 180f, 64f, 32f), Language.intxt[language, 3], bt_yesno))
			{
				if (sound_UI != null)
				{
					script_soundUI.SoundOn(1);
				}
				confirm = 0;
			}
		}
		else if (confirm == 2)
		{
			GUI.DrawTexture(Crypto.Rect2(112f, 90f, 256f, 128f), pop_blank2);
			GUI.Label(Crypto.Rect2(120f, 130f, 230f, 16f), Language.intxt[language, 21], "txt12_0");
			if (GUI.Button(Crypto.Rect2(170f, 180f, 64f, 32f), Language.intxt[language, 1], bt_yesno))
			{
				if (sound_UI != null)
				{
					script_soundUI.SoundOn(0);
				}
				Crypto.Save_int_key("cashshopkind", 1);
				confirm = 0;
				if (cashshop == null)
				{
					cashshop = Resources.Load("CashShop") as GameObject;
				}
				Object.Instantiate(cashshop.transform, Vector3.zero, Quaternion.identity);
			}
			else if (GUI.Button(Crypto.Rect2(240f, 180f, 64f, 32f), Language.intxt[language, 2], bt_yesno))
			{
				if (sound_UI != null)
				{
					script_soundUI.SoundOn(1);
				}
				confirm = 0;
			}
		}
		else if (confirm == 3)
		{
			GUI.DrawTexture(Crypto.Rect2(112f, 90f, 256f, 128f), pop_blank2);
			GUI.Label(Crypto.Rect2(120f, 130f, 230f, 16f), Language.intxt[language, 22], "txt12_0");
			if (GUI.Button(Crypto.Rect2(170f, 180f, 64f, 32f), Language.intxt[language, 1], bt_yesno))
			{
				if (sound_UI != null)
				{
					script_soundUI.SoundOn(0);
				}
				Crypto.Save_int_key("cashshopkind", 2);
				confirm = 0;
				if (cashshop == null)
				{
					cashshop = Resources.Load("CashShop") as GameObject;
				}
				Object.Instantiate(cashshop.transform, Vector3.zero, Quaternion.identity);
			}
			else if (GUI.Button(Crypto.Rect2(240f, 180f, 64f, 32f), Language.intxt[language, 2], bt_yesno))
			{
				if (sound_UI != null)
				{
					script_soundUI.SoundOn(1);
				}
				confirm = 0;
			}
		}
		else if (confirm == 4)
		{
			GUI.DrawTexture(Crypto.Rect2(112f, 90f, 256f, 128f), pop_blank2);
			GUI.Label(Crypto.Rect2(112f, 120f, 256f, 14f), Language.intxt[language, 12], "txt12_0");
			GUI.DrawTexture(Crypto.Rect2(200f, 148f, 16f, 16f), icon_coin);
			GUI.Label(Crypto.Rect2(224f, 148f, 48f, 16f), string.Empty + ((float)selweapon_index + (float)selweapon_grade * 0.1f) * 10f, "txt12_b");
			if (GUI.Button(Crypto.Rect2(170f, 180f, 64f, 32f), Language.intxt[language, 1], bt_yesno))
			{
				if (sound_UI != null)
				{
					script_soundUI.SoundOn(0);
				}
				confirm = 0;
				Crypto.Property_change((int)(((float)selweapon_index + (float)selweapon_grade * 0.1f) * 10f), false);
				coin += (int)(((float)selweapon_index + (float)selweapon_grade * 0.1f) * 10f);
				weapon_seed[selectweapon] = 0;
				weapon_plusup[selectweapon] = 0;
				PlayerPrefsX.SetIntArray(SaveKeys.WeaponSeeds, weapon_seed);
				PlayerPrefsX.SetIntArray(SaveKeys.WeaponEnhanceLevels, weapon_plusup);
				script_weapon.SetWeapon(oldweapon_meshkind, oldweapon_kind);
				selectweapon = cur_weapon;
				SetUpWeapon(weapon_seed[selectweapon]);
			}
			else if (GUI.Button(Crypto.Rect2(240f, 180f, 64f, 32f), Language.intxt[language, 2], bt_yesno))
			{
				if (sound_UI != null)
				{
					script_soundUI.SoundOn(1);
				}
				confirm = 0;
			}
		}
		else if (confirm == 5)
		{
			GUI.DrawTexture(Crypto.Rect2(112f, 110f, 256f, 64f), pop_blank);
			GUI.Label(Crypto.Rect2(112f, 110f, 256f, 64f), Language.intxt[language, 267], "txt12_0");
			if (f_delay == 0f)
			{
				confirm = 0;
			}
		}
		else if (confirm == 6)
		{
			GUI.DrawTexture(Crypto.Rect2(112f, 110f, 256f, 64f), pop_blank);
			GUI.Label(Crypto.Rect2(112f, 110f, 256f, 64f), Language.intxt[language, 206], "txt12_0");
			if (f_delay == 0f)
			{
				confirm = 0;
			}
		}
		else if (confirm == 7)
		{
			int slotCost = SinglePlayerBalance.GetSlotExpandJadeCost();
			GUI.DrawTexture(Crypto.Rect2(112f, 90f, 256f, 128f), pop_blank2);
			GUI.DrawTexture(Crypto.Rect2(160f, 98f, 160f, 18f), titlebase);
			GUI.Label(Crypto.Rect2(120f, 120f, 230f, 16f), Language.intxt[language, 300], "txt12_0");
			GUI.DrawTexture(Crypto.Rect2(186f, 134f, 32f, 32f), icon_unlock);
			GUI.DrawTexture(Crypto.Rect2(244f, 142f, 16f, 16f), icon_jade);
			GUI.Label(Crypto.Rect2(264f, 142f, 16f, 16f), slotCost.ToString(), "txt12_b");
			GUI.Label(Crypto.Rect2(112f, 162f, 256f, 16f), Language.intxt[language, 350], "txt12_b");
			if (menu_kind == 1)
			{
				GUI.Label(Crypto.Rect2(120f, 98f, 230f, 16f), Language.intxt[language, 235] + " +1", "txt12_w");
			}
			else
			{
				GUI.Label(Crypto.Rect2(120f, 98f, 230f, 16f), Language.intxt[language, 198] + " +1", "txt12_w");
			}
			if (GUI.Button(Crypto.Rect2(170f, 180f, 64f, 32f), Language.intxt[language, 1], bt_yesno))
			{
				if (sound_UI != null)
				{
					script_soundUI.SoundOn(0);
				}
				confirm = 0;
				if (jade >= slotCost)
				{
					if (Crypto.Property_change(-slotCost, true))
					{
						jade -= slotCost;
						if (menu_kind == 1)
						{
							slot_weapon = Mathf.Min(6, slot_weapon + 1);
							Crypto.Save_int_key(SaveKeys.WeaponSlotCount, slot_weapon);
							PurchaseLog.LogOn(Language.intxt[language, 234] + " (" + slotCost + ")\t" + Language.intxt[language, 235]);
						}
						else
						{
							slot_costume = Mathf.Min(6, slot_costume + 1);
							Crypto.Save_int_key(SaveKeys.ArmorSlotCount, slot_costume);
							PurchaseLog.LogOn(Language.intxt[language, 234] + " (" + slotCost + ")\t" + Language.intxt[language, 198]);
						}
					}
				}
				else
				{
					confirm = 2;
				}
			}
			else if (GUI.Button(Crypto.Rect2(240f, 180f, 64f, 32f), Language.intxt[language, 2], bt_yesno))
			{
				if (sound_UI != null)
				{
					script_soundUI.SoundOn(1);
				}
				confirm = 0;
			}
		}
		else if (confirm == 8)
		{
			GUI.DrawTexture(Crypto.Rect2(112f, 110f, 256f, 64f), pop_blank);
			GUI.Label(Crypto.Rect2(112f, 110f, 256f, 64f), Language.intxt[language, 98], "txt12_0");
			if (f_delay == 0f)
			{
				confirm = 0;
			}
		}
		else if (confirm == 9)
		{
			GUI.Box(Crypto.Rect2(112f, 140f, 256f, 32f), Language.intxt[language, 258]);
			if (f_delay == 0f)
			{
				confirm = 0;
			}
		}
		if (confirm == 10)
		{
			GUI.DrawTexture(Crypto.Rect2(112f, 90f, 256f, 128f), pop_blank2);
			GUI.Label(Crypto.Rect2(112f, 120f, 256f, 14f), Language.intxt[language, 310], "txt12_0");
			GUI.DrawTexture(Crypto.Rect2(200f, 148f, 16f, 16f), icon_jade);
			GUI.Label(Crypto.Rect2(224f, 148f, 48f, 16f), string.Empty + selweapon_cost, "txt12_b");
			if (GUI.Button(Crypto.Rect2(170f, 180f, 64f, 32f), Language.intxt[language, 0], bt_yesno))
			{
				if (selweapon_cost < 1000)
				{
					if (sound_UI != null)
					{
						script_soundUI.SoundOn(0);
					}
					confirm = 0;
					if (Crypto.Property_change(-selweapon_cost, true))
					{
						unlock_weapon[selectweapon - 6] = 1;
						jade -= selweapon_cost;
						PurchaseLog.LogOn(Language.intxt[language, 234] + " (" + selweapon_cost + ")\t" + script_name.txt_cos[language, selweapon_name]);
					}
					confirm = 0;
				}
				else
				{
					if (sound_UI != null)
					{
						script_soundUI.SoundOn(0);
					}
					confirm = 0;
					if (Crypto.Property_change(-selectweapon, false))
					{
						unlock_weapon[selectweapon - 6] = 1;
						coin -= selweapon_cost;
					}
				}
				PlayerPrefsX.SetIntArray(SaveKeys.UnlockedWeapons, unlock_weapon);
			}
			else if (GUI.Button(Crypto.Rect2(240f, 180f, 64f, 32f), Language.intxt[language, 3], bt_yesno))
			{
				if (sound_UI != null)
				{
					script_soundUI.SoundOn(1);
				}
				confirm = 0;
			}
		}
		else if (confirm == 11)
		{
			int resetCost = SinglePlayerBalance.GetForgeResetJadeCost(margin);
			GUI.DrawTexture(Crypto.Rect2(112f, 90f, 256f, 128f), pop_blank2);
			GUI.Label(Crypto.Rect2(125f, 100f, 230f, 16f), Language.intxt[language, 385], "txt12_0");
			GUI.Label(Crypto.Rect2(125f, 120f, 230f, 22f), Language.intxt[language, 386], "txt12_r");
			GUI.DrawTexture(Crypto.Rect2(200f, 146f, 16f, 16f), icon_jade);
			GUI.Label(Crypto.Rect2(224f, 146f, 48f, 16f), string.Empty + resetCost, "txt12_b");
			GUI.Label(Crypto.Rect2(125f, 164f, 230f, 16f), Language.intxt[language, 350], "txt12_b");
			if (GUI.Button(Crypto.Rect2(170f, 180f, 64f, 32f), Language.intxt[language, 1], bt_yesno))
			{
				if (jade >= resetCost)
				{
					if (Crypto.Property_change(-resetCost, true))
					{
						if (sound_UI != null)
						{
							script_soundUI.SoundOn(0);
						}
						jade -= resetCost;
						// 清空武器种子十万位上的已强化次数，并归零强化攻击加成
						weapon_seed[selectweapon] -= selweapon_upgrade * 100000;
						weapon_plusup[selectweapon] = 0;
						selweapon_upgrade = 0;
						PlayerPrefsX.SetIntArray(SaveKeys.WeaponSeeds, weapon_seed);
						PlayerPrefsX.SetIntArray(SaveKeys.WeaponEnhanceLevels, weapon_plusup);
						SetUpWeapon(weapon_seed[selectweapon]);
						if (selectweapon == cur_weapon)
						{
							Crypto.Save_int_key(SaveKeys.EquippedWeaponMaxAtk, selweapon_maxatk);
							Crypto.Save_int_key(SaveKeys.EquippedWeaponMinAtk, selweapon_minatk);
							RefreshEquippedComparisonCache();
						}
						maxupgrade = false;
						PurchaseLog.LogOn(Language.intxt[language, 234] + " (" + resetCost + ")\t" + Language.intxt[language, 384]);
					}
					confirm = 0;
				}
				else
				{
					confirm = 2;
				}
			}
			else if (GUI.Button(Crypto.Rect2(240f, 180f, 64f, 32f), Language.intxt[language, 2], bt_yesno))
			{
				if (sound_UI != null)
				{
					script_soundUI.SoundOn(0);
				}
				confirm = 0;
			}
		}
		else if (confirm == 12)
		{
			GUI.DrawTexture(Crypto.Rect2(112f, 90f, 256f, 128f), pop_blank2);
			GUI.Label(Crypto.Rect2(112f, 120f, 256f, 14f), Language.intxt[language, 12], "txt12_0");
			GUI.DrawTexture(Crypto.Rect2(200f, 148f, 16f, 16f), icon_coin);
			GUI.Label(Crypto.Rect2(224f, 148f, 48f, 16f), string.Empty + selequip_hp * 5, "txt12_b");
			if (GUI.Button(Crypto.Rect2(170f, 180f, 64f, 32f), Language.intxt[language, 1], bt_yesno))
			{
				if (sound_UI != null)
				{
					script_soundUI.SoundOn(0);
				}
				confirm = 0;
				Crypto.Property_change(selequip_hp * 5, false);
				coin += selequip_hp * 5;
				costume_seed[selectequip] = 0;
				PlayerPrefsX.SetIntArray(SaveKeys.ArmorSeeds, costume_seed);
				selectequip = cur_equip;
				SetUpArmor(costume_seed[cur_equip]);
				script_costume.Costume(selequip_index);
			}
			else if (GUI.Button(Crypto.Rect2(240f, 180f, 64f, 32f), Language.intxt[language, 2], bt_yesno))
			{
				if (sound_UI != null)
				{
					script_soundUI.SoundOn(1);
				}
				confirm = 0;
			}
		}
		else if (confirm == 13)
		{
			int reforgeCost = SinglePlayerBalance.GetReforgeCoinCost(selweapon_index);
			GUI.DrawTexture(Crypto.Rect2(112f, 90f, 256f, 128f), pop_blank2);
			GUI.Label(Crypto.Rect2(120f, 98f, 240f, 16f), (language == 1) ? "重铸武器特殊词条" : "Reforge Weapon Affix", "txt12_0");
			string curAffixLabel = (selweapon_grade > 1)
				? script_name.txt_cos[language, selweapon_special_txt]
				: ((language == 1) ? "无词条(1星将觉醒为2星)" : "None (1-Star -> 2-Star)");
			GUI.Label(Crypto.Rect2(120f, 118f, 240f, 24f), ((language == 1) ? "当前：" : "Current: ") + curAffixLabel, "txt12_b");
			GUI.DrawTexture(Crypto.Rect2(194f, 148f, 16f, 16f), icon_coin);
			GUI.Label(Crypto.Rect2(216f, 148f, 64f, 16f), reforgeCost.ToString(), "txt12_b");
			if (GUI.Button(Crypto.Rect2(170f, 180f, 64f, 32f), Language.intxt[language, 1], bt_yesno))
			{
				if (coin >= reforgeCost && Crypto.Property_change(-reforgeCost, false))
				{
					coin -= reforgeCost;
					int newSeed = SinglePlayerBalance.ReforgeWeaponAffixSeed(weapon_seed[selectweapon]);
					weapon_seed[selectweapon] = newSeed;
					PlayerPrefsX.SetIntArray(SaveKeys.WeaponSeeds, weapon_seed);
					if (selectweapon >= 0 && selectweapon < 6)
					{
						weapon_grade[selectweapon] = (short)(newSeed % 100000 / 10000);
					}
					SetUpWeapon(weapon_seed[selectweapon]);
					if (selectweapon == cur_weapon)
					{
						Crypto.Save_int_key(SaveKeys.EquippedWeaponMaxAtk, selweapon_maxatk);
						Crypto.Save_int_key(SaveKeys.EquippedWeaponMinAtk, selweapon_minatk);
						int saveGrade = (selectweapon >= 6) ? selweapon_grade : Mathf.Min(selweapon_grade, 3);
						Crypto.Save_int_key(SaveKeys.EquippedWeaponGradeAndSpecial, saveGrade * 10 + selweapon_special);
						RefreshEquippedComparisonCache();
					}
					if (sound_UI != null)
					{
						script_soundUI.SoundOn(0);
					}
					AudioSource anvilSfx = base.GetComponent<AudioSource>();
					if (anvilSfx != null)
					{
						anvilSfx.Play();
					}
					string newAffixName = script_name.txt_cos[language, selweapon_special_txt];
					reforgeNotice = (language == 1) ? ("重铸成功：" + newAffixName) : ("Reforged: " + newAffixName);
					reforgeNoticeUntil = Time.realtimeSinceStartup + 2.4f;
					confirm = 0;
				}
				else
				{
					confirm = 3;
					Delay(1f);
				}
			}
			else if (GUI.Button(Crypto.Rect2(240f, 180f, 64f, 32f), Language.intxt[language, 2], bt_yesno))
			{
				if (sound_UI != null)
				{
					script_soundUI.SoundOn(1);
				}
				confirm = 0;
			}
		}
	}
}
