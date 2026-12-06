using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 商城界面控制器（IMGUI）：负责曲玉充值、金币兑换、道具/武器/防具/饰品购买、3D 装备预览、购买记录查看及免费曲玉评价引导。
/// </summary>
public class UI_cashshop : MonoBehaviour
{
	public GUIStyle bt_empty;

	public GUIStyle bt_yesno;

	public GUIStyle bt_back;

	public GUIStyle bt_history;

	public GUISkin basicSkin;

	public Texture2D prt_shop;

	public Texture2D[] img_jade = new Texture2D[6];

	public Texture2D[] img_coin = new Texture2D[6];

	public Texture2D[] img_pr = new Texture2D[6];

	public Texture2D[] img_weapon = new Texture2D[10];

	public Texture2D[] img_armor = new Texture2D[10];

	public Texture2D[] img_acce = new Texture2D[6];

	public Texture2D[] img_etc = new Texture2D[6];

	public Texture2D[] img_menu = new Texture2D[6];

	private Texture2D icon_gem;

	public Texture2D bg_asset;

	public Texture2D bg_black;

	public Texture2D titlebase;

	public Texture2D icon_jade;

	public Texture2D icon_coin;

	public Texture2D pop_blank2;

	public Texture2D pop_blank3;

	public Texture2D bg_cashlist;

	public Texture2D icon_doller;

	public Texture2D icon_won;

	public Texture2D icon_yen;

	public Texture2D soldout;

	public Texture2D freejade;

	private Texture2D icon_cashcost;

	public Texture2D bg_item;

	public Texture2D bg_item_0;

	public Texture2D[] weapon_kindicon = new Texture2D[3];

	public Texture2D titlebase_w;

	public Texture2D[] txt_amount = new Texture2D[6];

	public Transform weapon_dummy;

	public Transform spine_dummy;

	private short confirm;

	private bool dragOn;

	private bool scrollOn;

	private float dragposX;

	private float prevposX;

	private float currentX;

	private float dragrange;

	private GameObject ui;

	private GameObject ui2;

	private int language;

	private int select_itemidx;

	private int coin;

	private int jade;

	private int linecount = 10;

	private float starttime;

	private float bg_posX_l = -380f;

	private float bg_posX_r = 480f;

	private float icon_posY = 340f;

	private int[] get_jade_amount = new int[6] { 5, 15, 22, 45, 110, 220 };

	private float[] cost_jade = new float[6] { 1.9f, 3.9f, 4.9f, 9.9f, 19.9f, 29.9f };

	private int[] cost_acce = new int[6] { 50, 50, 15, 20, 30, 20 };

	private int[] cost_coin = new int[6] { 10, 20, 40, 80, 160, 320 };

	private int[] goods_coin = new int[6] { 1000, 2100, 4300, 8700, 17700, 36000 };

	private int[] cost_weapon = new int[10];

	private int[] cost_armor = new int[10] { 80, 80, 80, 150, 150, 150, 290, 290, 290, 360 };

	private int[] cost_etc = new int[6] { 3, 1, 5, 9, 0, 0 };

	private string[] itemindex = new string[6];

	private int[] unlock_costume = new int[20];

	private int[] unlock_weapon = new int[20];

	private int[] gem_inven = new int[5];

	private int[] accessory = new int[6];

	private Vector2 scrollPosition = Vector2.zero;

	private Vector2 prev_scrollPosition = Vector2.zero;

	private float startMousePosY;

	private float curMousePosY;

	private bool popupOn;

	private bool freecash;

	private string log_string;

	private short kind_cash;

	private int review;

	private int gameNo;

	private string reviewURL;

	private int cur_weapon = -1;

	private int cur_equip = -1;

	private int selectweapon = -1;

	private int selectequip = -1;

	private int selweapon_meshkind;

	private int selweapon_kind;

	private int selweapon_grade;

	private int selweapon_name;

	private int selweapon_maxatk;

	private int selweapon_minatk;

	private float selweapon_spd;

	private int selweapon_special;

	private int selweapon_special_txt;

	private int selequip_index;

	private int selequip_special;

	private int selequip_hp;

	private Language_Costume script_name;

	private WeaponStat script_weaponstat;

	private Cha_Costume_shop script_costume;

	private Cha_Weapon script_weapon;

	private int[] weapon_seed = new int[26];

	private int[] costume_seed = new int[26];

	private short scene_kind;

	private string st_cashkind = "CNY";

	private int cashing;

	/// <summary>
	/// 初始化装备数据、3D 模型预览组件及当前已装备的武器/防具槽位。
	/// </summary>
	private void Awake()
	{
		script_weaponstat = GetComponent<WeaponStat>();
		script_name = GetComponent<Language_Costume>();
		script_costume = base.transform.GetChild(0).GetChild(0).GetComponent<Cha_Costume_shop>();
		script_weapon = weapon_dummy.GetComponent<Cha_Weapon>();
		cur_equip = Crypto.Load_int_key(SaveKeys.EquippedArmorSlotIndex);
		cur_weapon = Crypto.Load_int_key(SaveKeys.EquippedWeaponSlotIndex);
		gameNo = Crypto.gameNo;
	}

	/// <summary>
	/// 激活商城时重置入场计时、隐藏 3D 预览模型，并刷新武器/防具解锁标记与装备种子。
	/// </summary>
	private void OnEnable()
	{
		starttime = Time.realtimeSinceStartup;
		base.transform.GetChild(0).GetChild(0).position = new Vector3(0f, 2f, 2f);
		base.transform.GetChild(0).GetChild(1).position = new Vector3(0f, 2f, 2f);
		unlock_costume = PlayerPrefsX.GetIntArray(SaveKeys.UnlockedCostumes);
		unlock_weapon = PlayerPrefsX.GetIntArray(SaveKeys.UnlockedWeapons);
		weapon_seed = PlayerPrefsX.GetIntArray(SaveKeys.WeaponSeeds);
		costume_seed = PlayerPrefsX.GetIntArray(SaveKeys.ArmorSeeds);
	}

	/// <summary>
	/// 初始化商城页签、暂停场景原有 UI 与时间流速、读取货币余额与商品价格，并配置初始 3D 武器/防具预览。
	/// </summary>
	private void Start()
	{
		dragrange = ScreenAdapter.GetBottomDragMaxY(0.375f);
		kind_cash = (short)Crypto.Load_int_key("cashshopkind");
		accessory = PlayerPrefsX.GetIntArray(SaveKeys.Accessories);
		language = PlayerPrefs.GetInt("language");
		cashing = Crypto.Load_int_key("cashing");
		st_cashkind = Language.intxt[language, 62];
		if (GameObject.Find("UI_Ingame_GUI") != null)
		{
			ui = GameObject.Find("UI_Ingame_GUI");
			scene_kind = 2;
		}
		else if (SceneManager.GetActiveScene().name == "Result")
		{
			ui = GameObject.FindWithTag("ui");
			ui2 = GameObject.FindWithTag("dummy");
			scene_kind = 2;
		}
		else
		{
			ui = GameObject.FindWithTag("ui");
		}
		ui.SetActive(false);
		if (ui2 != null)
		{
			ui2.SetActive(false);
		}
		coin = Crypto.Load_int_key(SaveKeys.Coin);
		jade = Crypto.Load_int_key(SaveKeys.Jade);
		Time.timeScale = 0f;
		review = Crypto.Load_int_key(SaveKeys.ReviewPromptFlag);
		TextAsset hspVersionAsset = Resources.Load("hsp_version") as TextAsset;
		string hspVersionText = (hspVersionAsset != null) ? hspVersionAsset.text : "1.0";
		icon_cashcost = icon_doller;
		reviewURL = "https://play.google.com/store/apps/details?id=com.nhncorp.skundeadgr";
		itemindex = new string[6] { "000", "001", "002", "003", "004", "005" };
		// 商城专属武器存放在 weapon_seed 的槽位 6~15
		for (int weaponIndex = 0; weaponIndex < 10; weaponIndex++)
		{
			cost_weapon[weaponIndex] = script_weaponstat.Cost_only(weapon_seed[weaponIndex + 6]);
		}
		SetUpWeapon(weapon_seed[cur_weapon]);
		SetUpArmor(costume_seed[cur_equip]);
		selectequip = cur_equip - 6;
		script_weapon.SetWeapon(selweapon_meshkind, selweapon_kind);
		// 将背部武器挂点子物体设为 Layer 2（Ignore Raycast）以便预览相机独立渲染
		for (int childIndex = 0; childIndex < spine_dummy.childCount; childIndex++)
		{
			spine_dummy.GetChild(childIndex).gameObject.layer = 2;
		}
	}

	/// <summary>
	/// Android 计费 SDK 回调：解析 "商品编码|状态码"（"1" 表示支付成功并触发发货同步，"3" 为取消）。
	/// </summary>
	public void OnBillingResult(string result)
	{
		Debug.Log("BillingResult=" + result);
		string[] resultParts = result.Split('|');
		if ("1" == resultParts[1])
		{
			ItemDelivery(resultParts[0]);
			CmBillingAndroid.Instance.SyncFeeInfo(resultParts[0], "wlss");
		}
		else if (!("3" == resultParts[1]))
		{
		}
	}

	/// <summary>
	/// 解析武器种子并将攻击力、攻速、品阶与特殊属性同步到当前选中预览字段。
	/// </summary>
	public void SetUpWeapon(int _index)
	{
		script_weaponstat.SetStat(_index);
		selweapon_meshkind = script_weaponstat.weapon_meshkind;
		selweapon_kind = script_weaponstat.weapon_kind;
		selweapon_grade = script_weaponstat.weapon_grade;
		selweapon_name = script_weaponstat.weapon_name;
		selweapon_maxatk = script_weaponstat.weapon_maxatk;
		selweapon_minatk = script_weaponstat.weapon_minatk;
		selweapon_spd = script_weaponstat.weapon_spd;
		selweapon_special = script_weaponstat.weapon_special;
		selweapon_special_txt = script_weaponstat.weapon_special_txt;
	}

	/// <summary>
	/// 按十进制位解码防具/时装种子：低 2 位为外观编号，百位保留，千位为特殊词条索引，万位及以上为生命值加成。
	/// </summary>
	public void SetUpArmor(int _index)
	{
		selequip_index = _index % 100;
		_index /= 100;
		int[] seedDigits = new int[2];
		for (int digitIndex = 0; digitIndex < 2; digitIndex++)
		{
			seedDigits[digitIndex] = _index % 10;
			_index /= 10;
		}
		selequip_special = seedDigits[1];
		selequip_hp = _index;
	}

	/// <summary>
	/// 应用切回前台时检测五星好评标记：若玩家此前点击了评价引导（review &lt; 0），则发放 2 曲玉奖励。
	/// </summary>
	private void OnApplicationPause()
	{
		if (review < 0)
		{
			review = 0;
			Crypto.Save_int_key(SaveKeys.ReviewPromptFlag, 0);
			jade += 2;
			Crypto.Property_change(2, true);
		}
	}

	/// <summary>
	/// 调试用快捷购买入口：直接发放当前选中档位的曲玉。
	/// </summary>
	public void Test_CashBuy()
	{
		jade += get_jade_amount[select_itemidx];
		Crypto.Save_int_key(SaveKeys.Jade, jade);
	}

	/// <summary>
	/// 根据商品编码发放对应档位曲玉，累加充值额度并写入本地购买日志。
	/// </summary>
	public void ItemDelivery(string _itemindex)
	{
		for (int productIndex = 0; productIndex < 6; productIndex++)
		{
			if (itemindex[productIndex] == _itemindex)
			{
				cashing += (int)(cost_jade[productIndex] + 0.1f);
				Crypto.Save_int_key("cashing", cashing);
				jade += get_jade_amount[productIndex];
				Crypto.Property_change(get_jade_amount[productIndex], true);
				PurchaseLog.LogOn(Language.intxt[language, 233] + " (" + get_jade_amount[productIndex] + ")\t" + cost_jade[productIndex] + st_cashkind);
				break;
			}
		}
	}

	/// <summary>
	/// 更新面板滑入动画（基于 realtimeSinceStartup，不受 timeScale=0 影响）并处理武器/防具列表横向拖拽。
	/// </summary>
	private void Update()
	{
		bg_posX_l = Mathf.MoveTowards(bg_posX_l, -64f, (Time.realtimeSinceStartup - starttime) * 500f);
		bg_posX_r = Mathf.MoveTowards(480f, 0f, (Time.realtimeSinceStartup - starttime) * 1500f);
		icon_posY = Mathf.MoveTowards(340f, 230f, (Time.realtimeSinceStartup - starttime) * 500f);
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
		// PC 鼠标滚轮 / 触控板滚动商城武器/防具横向栏与购买记录纵向列表
		float wheelDelta = Input.mouseScrollDelta.y - Input.mouseScrollDelta.x;
		if (Mathf.Abs(wheelDelta) > 0.01f)
		{
			if (kind_cash == 10)
			{
				scrollPosition.y = Mathf.Max(0f, scrollPosition.y - Input.mouseScrollDelta.y * 30f);
			}
			else
			{
				dragposX = Mathf.Clamp(dragposX + wheelDelta * 26f, -300f, 0f);
			}
		}
	}

	/// <summary>
	/// 响应 Android 返回键：弹窗打开时关闭弹窗，子页返回商城主菜单，主菜单关闭商城并恢复原界面与时间流速。
	/// </summary>
	public void HandleBackKey()
	{
		if (confirm > 0)
		{
			confirm = 0;
			return;
		}
		if (popupOn)
		{
			popupOn = false;
			return;
		}
		if (kind_cash != 0)
		{
			kind_cash = 0;
			if (base.transform.childCount > 0 && base.transform.GetChild(0).childCount > 1)
			{
				base.transform.GetChild(0).GetChild(0).position = new Vector3(0f, 2f, 2f);
				base.transform.GetChild(0).GetChild(1).position = new Vector3(0f, 2f, 2f);
			}
			return;
		}
		if (ui != null)
		{
			ui.SetActive(true);
		}
		if (ui2 != null)
		{
			ui2.SetActive(true);
		}
		Time.timeScale = 1f;
		Object.Destroy(base.gameObject);
	}

	/// <summary>
	/// 绘制商城各子页面（kind_cash：0=主菜单，1=曲玉，2=金币，3=道具，4=武器，5=防具，6=饰品，10=购买记录，11=免费曲玉）
	/// 以及二次确认/结果弹窗（confirm：2=换金币，3=曲玉不足，4=饰品，5=武器，6=强化石，7=洞穴钥匙，8=防具，9=强化石抽取结果）。
	/// </summary>
	private void OnGUI()
	{
		GUI.depth = -10;
		ScreenAdapter.DrawFullScreenDim(0.75f);
		GUI.matrix = ScreenAdapter.GuiMatrix;
		GUI.skin = basicSkin;
		GUI.BeginGroup(new Rect(0f, 0f, ScreenAdapter.ReferenceWidth, ScreenAdapter.ReferenceHeight));
		try
		{
		GUI.DrawTexture(Crypto.Rect2(112f, 0f, 256f, 32f), bg_asset);
		GUI.Label(Crypto.Rect2(146f, 6f, 80f, 14f), string.Empty + coin, "txt12_w");
		GUI.Label(Crypto.Rect2(280f, 6f, 64f, 14f), string.Empty + jade, "txt12_w");
		GUI.DrawTexture(Crypto.Rect2(bg_posX_l, 0f, 320f, 320f), prt_shop);
		if (confirm > 0)
		{
			GUI.enabled = false;
		}
		// kind_cash == 0：商城主入口（6 个商品分类 + 购买记录按钮）
		if (kind_cash == 0)
		{
			GUI.DrawTexture(Crypto.Rect2(200f, 84f, 256f, 256f), pop_blank3);
			for (short menuIndex = 0; menuIndex < 6; menuIndex++)
			{
				GUI.DrawTexture(Crypto.Rect2(220 + 76 * (menuIndex % 3), 116 + 90 * (menuIndex / 3), 64f, 64f), img_menu[menuIndex]);
				if (GUI.Button(Crypto.Rect2(220 + 76 * (menuIndex % 3), 116 + 90 * (menuIndex / 3), 64f, 64f), string.Empty, bt_empty))
				{
					starttime = Time.realtimeSinceStartup;
					kind_cash = (short)(menuIndex + 1);
					if (kind_cash == 4)
					{
						popupOn = true;
						if (cur_weapon >= 6)
						{
							selectweapon = cur_weapon - 6;
						}
						base.transform.GetChild(0).GetChild(0).position = new Vector3(0f, -0.1f, -2f);
						base.transform.GetChild(0).GetChild(1).position = new Vector3(-0.6f, 0.3f, -3f);
						base.transform.GetChild(0).GetChild(0).forward = -Vector3.forward;
					}
					else if (kind_cash == 5)
					{
						popupOn = true;
						base.transform.GetChild(0).GetChild(0).position = new Vector3(0f, -0.1f, -2f);
						base.transform.GetChild(0).GetChild(1).position = new Vector3(-0.6f, 0.3f, -3f);
						base.transform.GetChild(0).GetChild(0).forward = Vector3.forward;
					}
				}
			}
			GUI.Box(Crypto.Rect2(220f, 98f, 64f, 20f), Language.intxt[language, 233]);
			GUI.Box(Crypto.Rect2(296f, 98f, 64f, 20f), Language.intxt[language, 237]);
			GUI.Box(Crypto.Rect2(372f, 98f, 64f, 20f), Language.intxt[language, 370]);
			GUI.Box(Crypto.Rect2(220f, 188f, 64f, 20f), Language.intxt[language, 369]);
			GUI.Box(Crypto.Rect2(296f, 188f, 64f, 20f), Language.intxt[language, 199]);
			GUI.Box(Crypto.Rect2(372f, 188f, 64f, 20f), Language.intxt[language, 264]);
			if (GUI.Button(Crypto.Rect2(416f, 0f, 64f, 64f), string.Empty, bt_back))
			{
				Object.Destroy(base.gameObject);
				ui.SetActive(true);
				if (ui2 != null)
				{
					ui2.SetActive(true);
				}
				Time.timeScale = 1f;
			}
			if (GUI.Button(Crypto.Rect2(188f, 32f, 128f, 32f), Language.intxt[language, 358], bt_history))
			{
				linecount = 0;
				log_string = string.Empty;
				string logPath = Application.persistentDataPath + "/purchaselog.txt";
				if (File.Exists(logPath))
				{
					using (StreamReader logReader = new StreamReader(logPath))
					{
						string logLine;
						while ((logLine = logReader.ReadLine()) != null)
						{
							log_string = log_string + "\r\n" + logLine;
							linecount++;
						}
					}
				}
				kind_cash = 10;
			}
		}
		else
		{
			if (!popupOn && GUI.Button(Crypto.Rect2(416f, 0f, 64f, 64f), string.Empty, bt_back))
			{
				kind_cash = 0;
				base.transform.GetChild(0).GetChild(0).position = new Vector3(0f, 2f, 2f);
				base.transform.GetChild(0).GetChild(1).position = new Vector3(0f, 2f, 2f);
			}
			// kind_cash == 1：曲玉充值页（6 档内购包）
			if (kind_cash == 1)
			{
				GUI.DrawTexture(Crypto.Rect2(bg_posX_r, 200f, 480f, 120f), bg_black);
				if (freecash && GUI.Button(Crypto.Rect2(250f, 120f, 128f, 32f), Language.intxt[language, 371], bt_history))
				{
					kind_cash = 11;
				}
				for (int jadePackIndex = 0; jadePackIndex < 6; jadePackIndex++)
				{
					GUI.DrawTexture(Crypto.Rect2(jadePackIndex * 76 + 18, icon_posY, 64f, 84f), bg_item);
					if (GUI.Button(Crypto.Rect2(jadePackIndex * 76 + 18, icon_posY, 64f, 84f), string.Empty, bt_empty))
					{
						select_itemidx = jadePackIndex;
						if (!CmBillingAndroid.Instance.GetActivateFlag(itemindex[select_itemidx]))
						{
							CmBillingAndroid.Instance.DoBilling(true, true, itemindex[select_itemidx], "CashShop(Clone)", "OnBillingResult");
						}
					}
					GUI.DrawTexture(Crypto.Rect2(jadePackIndex * 76 + 18, icon_posY, 64f, 64f), img_jade[jadePackIndex]);
					GUI.Label(Crypto.Rect2(jadePackIndex * 76 + 8, icon_posY + 62f, 64f, 20f), string.Empty + cost_jade[jadePackIndex], "txt12_w");
					GUI.DrawTexture(Crypto.Rect2(jadePackIndex * 76 + 62, icon_posY + 64f, 16f, 16f), icon_cashcost);
					GUI.DrawTexture(Crypto.Rect2(jadePackIndex * 76 + 18, icon_posY - 30f, 64f, 64f), txt_amount[jadePackIndex]);
				}
			}
			// kind_cash == 2：曲玉兑换金币页
			else if (kind_cash == 2)
			{
				GUI.DrawTexture(Crypto.Rect2(bg_posX_r, 200f, 480f, 120f), bg_black);
				for (int coinPackIndex = 0; coinPackIndex < 6; coinPackIndex++)
				{
					GUI.DrawTexture(Crypto.Rect2(coinPackIndex * 76 + 18, icon_posY, 64f, 84f), bg_item);
					if (GUI.Button(Crypto.Rect2(coinPackIndex * 76 + 18, icon_posY, 64f, 84f), string.Empty, bt_empty))
					{
						if (jade >= cost_coin[coinPackIndex])
						{
							select_itemidx = coinPackIndex;
							confirm = 2;
						}
						else
						{
							confirm = 3;
						}
					}
					GUI.DrawTexture(Crypto.Rect2(coinPackIndex * 76 + 18, icon_posY, 64f, 64f), img_coin[coinPackIndex]);
					GUI.DrawTexture(Crypto.Rect2(coinPackIndex * 76 + 20, icon_posY - 17f, 16f, 16f), icon_coin);
					GUI.DrawTexture(Crypto.Rect2(coinPackIndex * 76 + 21, icon_posY + 64f, 16f, 16f), icon_jade);
					GUI.Label(Crypto.Rect2(coinPackIndex * 76 + 26, icon_posY + 62f, 64f, 20f), string.Empty + cost_coin[coinPackIndex], "txt12_w");
					GUI.Label(Crypto.Rect2(coinPackIndex * 76 + 23, icon_posY - 20f, 64f, 20f), string.Empty + goods_coin[coinPackIndex], "txt12_w");
				}
			}
			// kind_cash == 11：免费曲玉（商店五星好评引导）
			else if (kind_cash == 11)
			{
				if (freecash && review > 0)
				{
					if (GUI.Button(Crypto.Rect2(200f, icon_posY - 70f, 256f, 64f), string.Empty, bt_empty))
					{
						try
						{
							Application.OpenURL(reviewURL);
						}
						catch (System.Exception ex)
						{
							Debug.LogWarning("OpenURL skipped in offline mode: " + ex.Message);
						}
						review = -1;
						Crypto.Save_int_key(SaveKeys.ReviewPromptFlag, -1);
					}
					GUI.DrawTexture(Crypto.Rect2(200f, icon_posY - 70f, 256f, 64f), img_pr[1]);
					GUI.Label(Crypto.Rect2(200f, icon_posY - 70f, 256f, 64f), Language.intxt[language, 376], "txt12_0");
				}
			}
			// kind_cash == 4：商城武器预览、购买与装备页（槽位偏移 +6）
			else if (kind_cash == 4)
			{
				GUI.DrawTexture(Crypto.Rect2(bg_posX_r, 200f, 480f, 120f), bg_black);
				for (int weaponIndex = 0; weaponIndex < 10; weaponIndex++)
				{
					if (unlock_weapon[weaponIndex] == 0)
					{
						GUI.DrawTexture(Crypto.Rect2((float)(weaponIndex * 76) + dragposX + 18f, icon_posY, 64f, 84f), bg_item);
						GUI.DrawTexture(Crypto.Rect2((float)(weaponIndex * 76) + dragposX + 18f, icon_posY, 64f, 64f), img_weapon[weaponIndex]);
						GUI.Box(Crypto.Rect2((float)(weaponIndex * 76) + dragposX + 18f, icon_posY - 30f, 64f, 28f), script_name.txt_cos[language, 71 + weaponIndex]);
						GUI.DrawTexture(Crypto.Rect2((float)(weaponIndex * 76) + dragposX + 21f, icon_posY + 64f, 16f, 16f), icon_jade);
						GUI.Label(Crypto.Rect2((float)(weaponIndex * 76) + dragposX + 26f, icon_posY + 62f, 64f, 20f), string.Empty + cost_weapon[weaponIndex], "txt12_w");
					}
					else
					{
						GUI.DrawTexture(Crypto.Rect2((float)(weaponIndex * 76) + dragposX + 18f, icon_posY, 64f, 84f), bg_item_0);
						GUI.DrawTexture(Crypto.Rect2((float)(weaponIndex * 76) + dragposX + 18f, icon_posY, 64f, 64f), img_weapon[weaponIndex]);
						GUI.DrawTexture(Crypto.Rect2((float)(weaponIndex * 76) + dragposX + 18f, icon_posY, 64f, 64f), soldout);
					}
					if (GUI.Button(Crypto.Rect2((float)(weaponIndex * 76) + dragposX + 18f, icon_posY, 64f, 84f), string.Empty, bt_empty) && !scrollOn)
					{
						popupOn = true;
						base.transform.GetChild(0).GetChild(0).position = new Vector3(0f, -0.1f, -2f);
						base.transform.GetChild(0).GetChild(1).position = new Vector3(-0.6f, 0.3f, -3f);
						selectweapon = weaponIndex;
						SetUpWeapon(weapon_seed[selectweapon + 6]);
						script_weapon.SetWeapon(selweapon_meshkind, selweapon_kind);
						for (int childIndex = 0; childIndex < spine_dummy.childCount; childIndex++)
						{
							spine_dummy.GetChild(childIndex).gameObject.layer = 2;
						}
					}
					if (weaponIndex == cur_weapon - 6)
					{
						GUI.Box(Crypto.Rect2((float)(weaponIndex * 76) + dragposX + 18f, icon_posY - 30f, 64f, 20f), Language.intxt[language, 89]);
					}
				}
				if (popupOn)
				{
					GUI.Label(Crypto.Rect2(266f, 46f, 128f, 14f), script_name.txt_cos[language, selweapon_name], "txt12_w");
					GUI.DrawTexture(Crypto.Rect2(410f, 40f, 26f, 26f), weapon_kindicon[selweapon_kind]);
					for (int weaponStatRowIndex = 0; weaponStatRowIndex < 3; weaponStatRowIndex++)
					{
						GUI.DrawTexture(Crypto.Rect2(302f, 76 + weaponStatRowIndex * 20, 140f, 16f), titlebase_w);
					}
					if (selectweapon < 0)
					{
						GUI.Label(Crypto.Rect2(306f, 116f, 128f, 16f), script_name.txt_cos[language, selweapon_special_txt], "txt12_b");
					}
					else
					{
						GUI.DrawTexture(Crypto.Rect2(302f, 136f, 140f, 16f), titlebase_w);
						GUI.Label(Crypto.Rect2(306f, 116f, 128f, 16f), script_name.txt_cos[language, 120], "txt12_b");
						GUI.Label(Crypto.Rect2(306f, 136f, 128f, 16f), script_name.txt_cos[language, selweapon_special_txt], "txt12_b");
					}
					GUI.Label(Crypto.Rect2(300f, 76f, 128f, 16f), Language.intxt[language, 141] + "   " + selweapon_minatk + " - " + selweapon_maxatk, "txt12_0");
					GUI.Label(Crypto.Rect2(306f, 96f, 128f, 16f), Language.intxt[language, 153] + "   " + (selweapon_spd * 100f).ToString("F1"), "txt12_0");
					if (selectweapon >= 0)
					{
						if (unlock_weapon[selectweapon] == 0)
						{
							if (GUI.Button(Crypto.Rect2(308f, 156f, 64f, 32f), Language.intxt[language, 6], bt_yesno))
							{
								select_itemidx = selectweapon;
								confirm = 5;
							}
						}
						else if (cur_weapon != selectweapon + 6)
						{
							// 战斗内/结算界面（scene_kind > 0）禁止直接切换装备
							if (scene_kind > 0)
							{
								return;
							}
							if (GUI.Button(Crypto.Rect2(308f, 156f, 64f, 32f), Language.intxt[language, 10], bt_yesno))
							{
								cur_weapon = selectweapon + 6;
								Crypto.Save_int_key(SaveKeys.EquippedWeaponSlotIndex, selectweapon + 6);
								Crypto.Save_int_key(SaveKeys.EquippedWeaponKindAndMesh, selweapon_meshkind + selweapon_kind * 100);
								Crypto.Save_int_key(SaveKeys.EquippedWeaponMaxAtk, selweapon_maxatk);
								Crypto.Save_int_key(SaveKeys.EquippedWeaponMinAtk, selweapon_minatk);
								Crypto.Save_int_key(SaveKeys.EquippedWeaponAtkSpeedX100, (int)(selweapon_spd * 100f));
								Crypto.Save_int_key(SaveKeys.EquippedWeaponGradeAndSpecial, selweapon_grade * 10 + selweapon_special);
							}
						}
					}
					if (GUI.Button(Crypto.Rect2(378f, 156f, 64f, 32f), Language.intxt[language, 3], bt_yesno))
					{
						popupOn = false;
						base.transform.GetChild(0).GetChild(0).position = new Vector3(0f, 2f, 2f);
						base.transform.GetChild(0).GetChild(1).position = new Vector3(0f, 2f, 2f);
					}
				}
			}
			// kind_cash == 5：商城防具/时装预览、购买与装备页（槽位偏移 +6）
			else if (kind_cash == 5)
			{
				GUI.DrawTexture(Crypto.Rect2(bg_posX_r, 200f, 480f, 120f), bg_black);
				for (int armorIndex = 0; armorIndex < 10; armorIndex++)
				{
					if (unlock_costume[armorIndex] == 0)
					{
						GUI.DrawTexture(Crypto.Rect2((float)(armorIndex * 76) + dragposX + 18f, icon_posY, 64f, 84f), bg_item);
						GUI.DrawTexture(Crypto.Rect2((float)(armorIndex * 76) + dragposX + 18f, icon_posY, 64f, 64f), img_armor[armorIndex]);
						GUI.Box(Crypto.Rect2((float)(armorIndex * 76) + dragposX + 18f, icon_posY - 30f, 64f, 28f), script_name.txt_cos[language, 8 + armorIndex]);
						GUI.DrawTexture(Crypto.Rect2((float)(armorIndex * 76) + dragposX + 21f, icon_posY + 64f, 16f, 16f), icon_jade);
						GUI.Label(Crypto.Rect2((float)(armorIndex * 76) + dragposX + 26f, icon_posY + 62f, 64f, 20f), string.Empty + cost_armor[armorIndex], "txt12_w");
					}
					else
					{
						GUI.DrawTexture(Crypto.Rect2((float)(armorIndex * 76) + dragposX + 18f, icon_posY, 64f, 84f), bg_item_0);
						GUI.DrawTexture(Crypto.Rect2((float)(armorIndex * 76) + dragposX + 18f, icon_posY, 64f, 64f), img_armor[armorIndex]);
						GUI.DrawTexture(Crypto.Rect2((float)(armorIndex * 76) + dragposX + 18f, icon_posY, 64f, 64f), soldout);
					}
					if (GUI.Button(Crypto.Rect2((float)(armorIndex * 76) + dragposX + 18f, icon_posY, 64f, 84f), string.Empty, bt_empty) && !scrollOn)
					{
						popupOn = true;
						base.transform.GetChild(0).GetChild(0).position = new Vector3(0f, -0.1f, -2f);
						base.transform.GetChild(0).GetChild(1).position = new Vector3(-0.6f, 0.3f, -3f);
						selectequip = armorIndex;
						SetUpArmor(costume_seed[selectequip + 6]);
						script_costume.Costume(selequip_index);
					}
					if (armorIndex == cur_equip - 6)
					{
						GUI.Box(Crypto.Rect2((float)(armorIndex * 76) + dragposX + 18f, icon_posY - 30f, 64f, 20f), Language.intxt[language, 89]);
					}
				}
				if (popupOn)
				{
					for (int armorStatRowIndex = 0; armorStatRowIndex < 2; armorStatRowIndex++)
					{
						GUI.DrawTexture(Crypto.Rect2(302f, 80 + armorStatRowIndex * 20, 140f, 16f), titlebase_w);
					}
					GUI.Label(Crypto.Rect2(266f, 46f, 128f, 16f), script_name.txt_cos[language, selequip_index + 1], "txt12_w");
					GUI.Label(Crypto.Rect2(292f, 80f, 150f, 16f), Language.intxt[language, 142] + " + " + selequip_hp, "txt12_0");
					if (selectequip < 0)
					{
						GUI.Label(Crypto.Rect2(292f, 100f, 150f, 16f), string.Empty + script_name.txt_cos[language, selequip_special + 21], "txt12_b");
					}
					else
					{
						GUI.DrawTexture(Crypto.Rect2(302f, 120f, 140f, 16f), titlebase_w);
						GUI.Label(Crypto.Rect2(292f, 100f, 150f, 16f), string.Empty + script_name.txt_cos[language, 35], "txt12_b");
						GUI.Label(Crypto.Rect2(292f, 120f, 150f, 16f), string.Empty + script_name.txt_cos[language, selequip_special + 21], "txt12_b");
					}
					if (selectequip >= 0)
					{
						if (unlock_costume[selectequip] == 0)
						{
							if (GUI.Button(Crypto.Rect2(308f, 156f, 64f, 32f), Language.intxt[language, 6], bt_yesno))
							{
								select_itemidx = selectweapon;
								confirm = 8;
							}
						}
						else if (cur_equip != selectequip + 6)
						{
							// 战斗内/结算界面（scene_kind > 0）禁止直接切换防具
							if (scene_kind > 0)
							{
								return;
							}
							if (GUI.Button(Crypto.Rect2(308f, 156f, 64f, 32f), Language.intxt[language, 10], bt_yesno))
							{
								cur_equip = selectequip + 6;
								Crypto.Save_int_key(SaveKeys.EquippedArmorSlotIndex, selectequip + 6);
								Crypto.Save_int_key(SaveKeys.EquippedArmorAppearanceIndex, selequip_index);
							}
						}
					}
					if (GUI.Button(Crypto.Rect2(378f, 156f, 64f, 32f), Language.intxt[language, 3], bt_yesno))
					{
						popupOn = false;
						base.transform.GetChild(0).GetChild(0).position = new Vector3(0f, 2f, 2f);
						base.transform.GetChild(0).GetChild(1).position = new Vector3(0f, 2f, 2f);
					}
				}
			}
			// kind_cash == 6：永久饰品商店页（6 种被动加成饰品）
			else if (kind_cash == 6)
			{
				GUI.DrawTexture(Crypto.Rect2(bg_posX_r, 200f, 480f, 120f), bg_black);
				for (int accessoryIndex = 0; accessoryIndex < 6; accessoryIndex++)
				{
					if (accessory[accessoryIndex] > 0)
					{
						GUI.DrawTexture(Crypto.Rect2(accessoryIndex * 76 + 18, icon_posY, 64f, 84f), bg_item_0);
						GUI.DrawTexture(Crypto.Rect2(accessoryIndex * 76 + 18, icon_posY, 64f, 64f), img_acce[accessoryIndex]);
						GUI.DrawTexture(Crypto.Rect2(accessoryIndex * 76 + 18, icon_posY, 64f, 64f), soldout);
					}
					else
					{
						GUI.DrawTexture(Crypto.Rect2(accessoryIndex * 76 + 18, icon_posY, 64f, 84f), bg_item);
						GUI.DrawTexture(Crypto.Rect2(accessoryIndex * 76 + 18, icon_posY, 64f, 64f), img_acce[accessoryIndex]);
						if (GUI.Button(Crypto.Rect2(accessoryIndex * 76 + 18, icon_posY, 64f, 84f), string.Empty, bt_empty))
						{
							select_itemidx = accessoryIndex;
							confirm = 4;
						}
						GUI.DrawTexture(Crypto.Rect2(accessoryIndex * 76 + 21, icon_posY + 64f, 16f, 16f), icon_jade);
						GUI.Label(Crypto.Rect2(accessoryIndex * 76 + 26, icon_posY + 62f, 64f, 20f), string.Empty + cost_acce[accessoryIndex], "txt12_w");
					}
					GUI.Box(Crypto.Rect2(accessoryIndex * 76 + 18, icon_posY - 30f, 64f, 28f), string.Empty + Language.intxt[language, 331 + accessoryIndex]);
				}
			}
			// kind_cash == 3：消耗道具商店页（0=随机守护石，1~3=封印洞穴钥匙 x1/x5/x10）
			else if (kind_cash == 3)
			{
				GUI.DrawTexture(Crypto.Rect2(bg_posX_r, 200f, 480f, 120f), bg_black);
				for (int etcItemIndex = 0; etcItemIndex < 6; etcItemIndex++)
				{
					GUI.DrawTexture(Crypto.Rect2(etcItemIndex * 76 + 18, icon_posY, 64f, 84f), bg_item);
					if (img_etc[etcItemIndex] != null)
					{
						GUI.DrawTexture(Crypto.Rect2(etcItemIndex * 76 + 18, icon_posY, 64f, 64f), img_etc[etcItemIndex]);
						if (GUI.Button(Crypto.Rect2(etcItemIndex * 76 + 18, icon_posY, 64f, 84f), string.Empty, bt_empty))
						{
							select_itemidx = etcItemIndex;
							if (select_itemidx == 0)
							{
								confirm = 6;
							}
							else
							{
								confirm = 7;
							}
						}
						GUI.DrawTexture(Crypto.Rect2(etcItemIndex * 76 + 21, icon_posY + 64f, 16f, 16f), icon_jade);
						GUI.Label(Crypto.Rect2(etcItemIndex * 76 + 26, icon_posY + 62f, 64f, 20f), string.Empty + cost_etc[etcItemIndex], "txt12_w");
					}
					else
					{
						GUI.DrawTexture(Crypto.Rect2(etcItemIndex * 76 + 18, icon_posY, 64f, 84f), bg_item_0);
					}
				}
				GUI.Box(Crypto.Rect2(18f, icon_posY - 30f, 64f, 28f), string.Empty + Language.intxt[language, 253]);
				GUI.Box(Crypto.Rect2(94f, icon_posY - 30f, 64f, 28f), Language.intxt[language, 255] + "\r\nx 1");
				GUI.Box(Crypto.Rect2(170f, icon_posY - 30f, 64f, 28f), Language.intxt[language, 255] + "\r\nx 5");
				GUI.Box(Crypto.Rect2(246f, icon_posY - 30f, 64f, 28f), Language.intxt[language, 255] + "\r\nx 10");
			}
			// kind_cash == 10：购买历史记录滚动页
			else if (kind_cash == 10)
			{
				GUI.DrawTexture(Crypto.Rect2(210f, 60f, 256f, 256f), bg_cashlist);
				if (Input.GetMouseButtonDown(0))
				{
					startMousePosY = Input.mousePosition.y;
					prev_scrollPosition = scrollPosition;
				}
				if (Input.GetMouseButton(0) && Crypto.Rect2(230f, 70f, 220f, 224f).Contains(Event.current.mousePosition))
				{
					curMousePosY = Input.mousePosition.y;
					scrollPosition = prev_scrollPosition + Vector2.up * (curMousePosY - startMousePosY) * (320f / ScreenAdapter.ViewportHeight);
				}
				scrollPosition = GUI.BeginScrollView(Crypto.Rect2(230f, 70f, 240f, 224f), scrollPosition, Crypto.Rect2(0f, 0f, 220f, linecount * 14 + 10));
				if (linecount == 0)
				{
					GUI.Label(Crypto.Rect2(0f, 0f, 220f, 64f), Language.intxt[language, 159], "txt12_0");
				}
				else
				{
					GUI.Label(Crypto.Rect2(0f, 0f, 220f, linecount * 14 + 10), log_string);
				}
				GUI.EndScrollView();
			}
		}
		GUI.enabled = true;
		// confirm == 2：曲玉兑换金币确认弹窗
		if (confirm == 2)
		{
			GUI.DrawTexture(Crypto.Rect2(112f, 90f, 256f, 128f), pop_blank2);
			GUI.Box(Crypto.Rect2(176f, 96f, 128f, 20f), Language.intxt[language, 237] + "  " + goods_coin[select_itemidx]);
			GUI.DrawTexture(Crypto.Rect2(204f, 120f, 16f, 16f), icon_jade);
			GUI.Label(Crypto.Rect2(208f, 120f, 64f, 16f), string.Empty + cost_coin[select_itemidx], "txt12_b");
			GUI.Label(Crypto.Rect2(120f, 140f, 230f, 16f), Language.intxt[language, 350], "txt12_b");
			GUI.Label(Crypto.Rect2(120f, 160f, 230f, 16f), Language.intxt[language, 310], "txt12_0");
			if (GUI.Button(Crypto.Rect2(170f, 180f, 64f, 32f), Language.intxt[language, 1], bt_yesno))
			{
				if (Crypto.Property_change(-cost_coin[select_itemidx], true))
				{
					jade -= cost_coin[select_itemidx];
					coin += goods_coin[select_itemidx];
					Crypto.Property_change(goods_coin[select_itemidx], false);
					PurchaseLog.LogOn(Language.intxt[language, 234] + " (" + cost_coin[select_itemidx] + ")\t" + Language.intxt[language, 237]);
				}
				confirm = 0;
			}
			else if (GUI.Button(Crypto.Rect2(240f, 180f, 64f, 32f), Language.intxt[language, 2], bt_yesno))
			{
				confirm = 0;
			}
		}
		// confirm == 3：曲玉不足提示弹窗（点击“是”跳转到曲玉充值页）
		else if (confirm == 3)
		{
			GUI.DrawTexture(Crypto.Rect2(112f, 90f, 256f, 128f), pop_blank2);
			GUI.Label(Crypto.Rect2(120f, 130f, 230f, 16f), Language.intxt[language, 21], "txt12_0");
			if (GUI.Button(Crypto.Rect2(170f, 180f, 64f, 32f), Language.intxt[language, 1], bt_yesno))
			{
				starttime = Time.realtimeSinceStartup;
				popupOn = false;
				base.transform.GetChild(0).GetChild(0).position = new Vector3(0f, 2f, 2f);
				base.transform.GetChild(0).GetChild(1).position = new Vector3(0f, 2f, 2f);
				kind_cash = 1;
				confirm = 0;
			}
			else if (GUI.Button(Crypto.Rect2(240f, 180f, 64f, 32f), Language.intxt[language, 2], bt_yesno))
			{
				confirm = 0;
			}
		}
		// confirm == 4：饰品购买确认弹窗
		else if (confirm == 4)
		{
			GUI.DrawTexture(Crypto.Rect2(112f, 90f, 256f, 128f), pop_blank2);
			GUI.Box(Crypto.Rect2(176f, 96f, 128f, 20f), Language.intxt[language, 331 + select_itemidx]);
			GUI.Label(Crypto.Rect2(120f, 122f, 230f, 16f), Language.intxt[language, 351 + select_itemidx], "txt12_0");
			GUI.DrawTexture(Crypto.Rect2(164f, 144f, 16f, 16f), icon_jade);
			GUI.Label(Crypto.Rect2(120f, 144f, 230f, 16f), string.Empty + cost_acce[select_itemidx] + "   " + Language.intxt[language, 350], "txt12_b");
			GUI.Label(Crypto.Rect2(120f, 162f, 230f, 16f), Language.intxt[language, 310], "txt12_0");
			if (GUI.Button(Crypto.Rect2(170f, 180f, 64f, 32f), Language.intxt[language, 1], bt_yesno))
			{
				if (jade >= cost_acce[select_itemidx])
				{
					if (Crypto.Property_change(-cost_acce[select_itemidx], true))
					{
						accessory[select_itemidx] = 1;
						jade -= cost_acce[select_itemidx];
						PlayerPrefsX.SetIntArray(SaveKeys.Accessories, accessory);
						confirm = 0;
						PurchaseLog.LogOn(Language.intxt[language, 234] + " (" + cost_acce[select_itemidx] + ")\t" + Language.intxt[language, 331 + select_itemidx]);
					}
				}
				else
				{
					confirm = 3;
				}
			}
			else if (GUI.Button(Crypto.Rect2(240f, 180f, 64f, 32f), Language.intxt[language, 2], bt_yesno))
			{
				confirm = 0;
			}
		}
		// confirm == 5：商城武器购买确认弹窗
		else if (confirm == 5)
		{
			GUI.DrawTexture(Crypto.Rect2(112f, 90f, 256f, 128f), pop_blank2);
			GUI.Box(Crypto.Rect2(176f, 96f, 128f, 20f), script_name.txt_cos[language, selweapon_name]);
			GUI.DrawTexture(Crypto.Rect2(200f, 124f, 16f, 16f), icon_jade);
			GUI.Label(Crypto.Rect2(120f, 124f, 230f, 16f), string.Empty + cost_weapon[select_itemidx], "txt12_b");
			GUI.Label(Crypto.Rect2(120f, 144f, 230f, 16f), string.Empty + Language.intxt[language, 350], "txt12_b");
			GUI.Label(Crypto.Rect2(120f, 162f, 230f, 16f), Language.intxt[language, 310], "txt12_0");
			if (GUI.Button(Crypto.Rect2(170f, 180f, 64f, 32f), Language.intxt[language, 1], bt_yesno))
			{
				if (jade >= cost_weapon[selectweapon])
				{
					if (Crypto.Property_change(-cost_weapon[selectweapon], true))
					{
						jade -= cost_weapon[selectweapon];
						unlock_weapon[selectweapon] = 1;
						PlayerPrefsX.SetIntArray(SaveKeys.UnlockedWeapons, unlock_weapon);
						confirm = 0;
						PurchaseLog.LogOn(Language.intxt[language, 234] + " (" + cost_weapon[selectweapon] + ")\t" + script_name.txt_cos[language, selweapon_name]);
					}
				}
				else
				{
					confirm = 3;
				}
			}
			else if (GUI.Button(Crypto.Rect2(240f, 180f, 64f, 32f), Language.intxt[language, 2], bt_yesno))
			{
				confirm = 0;
			}
		}
		// confirm == 6：守护石/强化石购买确认弹窗
		else if (confirm == 6)
		{
			GUI.DrawTexture(Crypto.Rect2(112f, 90f, 256f, 128f), pop_blank2);
			if (select_itemidx == 0)
			{
				GUI.Box(Crypto.Rect2(160f, 96f, 160f, 22f), Language.intxt[language, 253] + " (???) x 1");
			}
			GUI.DrawTexture(Crypto.Rect2(204f, 120f, 16f, 16f), icon_jade);
			GUI.Label(Crypto.Rect2(208f, 120f, 64f, 16f), string.Empty + cost_etc[select_itemidx], "txt12_b");
			GUI.Label(Crypto.Rect2(120f, 140f, 230f, 16f), Language.intxt[language, 350], "txt12_b");
			GUI.Label(Crypto.Rect2(120f, 162f, 230f, 16f), Language.intxt[language, 310], "txt12_0");
			if (GUI.Button(Crypto.Rect2(170f, 180f, 64f, 32f), Language.intxt[language, 1], bt_yesno))
			{
				if (jade >= cost_etc[select_itemidx])
				{
					if (Crypto.Property_change(-cost_etc[select_itemidx], true))
					{
						gem_inven = PlayerPrefsX.GetIntArray(SaveKeys.GemCounts);
						if (select_itemidx == 0)
						{
							// 随机守护石权重分布（0~99）：1阶 41%(0~40)、2阶 28%(41~68)、3阶 20%(69~88)、4阶 8%(89~96)、5阶 3%(97~99)
							int gemRoll = Random.Range(0, 100);
							int gemTierIndex = 0;
							gemTierIndex = ((gemRoll > 96) ? 4 : ((gemRoll > 88) ? 3 : ((gemRoll > 68) ? 2 : ((gemRoll > 40) ? 1 : 0))));
							gem_inven[gemTierIndex]++;
							icon_gem = Resources.Load("jewel0" + (gemTierIndex + 1) + "a") as Texture2D;
							confirm = 9;
						}
						else if (select_itemidx == 1)
						{
							gem_inven[4]++;
							confirm = 0;
						}
						else
						{
							gem_inven[4] += 5;
							confirm = 0;
						}
						PlayerPrefsX.SetIntArray(SaveKeys.GemCounts, gem_inven);
						jade -= cost_etc[select_itemidx];
						PurchaseLog.LogOn(Language.intxt[language, 234] + " (" + cost_etc[select_itemidx] + ")\t" + Language.intxt[language, 253]);
					}
				}
				else
				{
					confirm = 3;
				}
			}
			else if (GUI.Button(Crypto.Rect2(240f, 180f, 64f, 32f), Language.intxt[language, 2], bt_yesno))
			{
				confirm = 0;
			}
		}
		// confirm == 7：封印洞穴钥匙购买确认弹窗（select_itemidx：1=1把，2=5把，其余=10把）
		else if (confirm == 7)
		{
			GUI.DrawTexture(Crypto.Rect2(112f, 90f, 256f, 128f), pop_blank2);
			if (select_itemidx == 1)
			{
				GUI.Box(Crypto.Rect2(160f, 96f, 160f, 22f), Language.intxt[language, 255] + " x 1");
			}
			else if (select_itemidx == 2)
			{
				GUI.Box(Crypto.Rect2(160f, 96f, 160f, 22f), Language.intxt[language, 255] + " x 5");
			}
			else
			{
				GUI.Box(Crypto.Rect2(160f, 96f, 160f, 22f), Language.intxt[language, 255] + " x 10");
			}
			GUI.DrawTexture(Crypto.Rect2(204f, 120f, 16f, 16f), icon_jade);
			GUI.Label(Crypto.Rect2(208f, 120f, 64f, 16f), string.Empty + cost_etc[select_itemidx], "txt12_b");
			GUI.Label(Crypto.Rect2(120f, 140f, 230f, 16f), Language.intxt[language, 350], "txt12_b");
			GUI.Label(Crypto.Rect2(120f, 162f, 230f, 16f), Language.intxt[language, 310], "txt12_0");
			if (GUI.Button(Crypto.Rect2(170f, 180f, 64f, 32f), Language.intxt[language, 1], bt_yesno))
			{
				if (jade >= cost_etc[select_itemidx])
				{
					if (Crypto.Property_change(-cost_etc[select_itemidx], true))
					{
						int caveKeyCount = Crypto.Load_int_key(SaveKeys.CaveKeyCount);
						caveKeyCount = ((select_itemidx == 1) ? (caveKeyCount + 1) : ((select_itemidx != 2) ? (caveKeyCount + 10) : (caveKeyCount + 5)));
						Crypto.Save_int_key(SaveKeys.CaveKeyCount, caveKeyCount);
						jade -= cost_etc[select_itemidx];
						PurchaseLog.LogOn(Language.intxt[language, 234] + " (" + cost_etc[select_itemidx] + ")\t" + Language.intxt[language, 255]);
					}
					confirm = 0;
				}
				else
				{
					confirm = 3;
				}
			}
			else if (GUI.Button(Crypto.Rect2(240f, 180f, 64f, 32f), Language.intxt[language, 2], bt_yesno))
			{
				confirm = 0;
			}
		}
		// confirm == 8：商城防具/时装购买确认弹窗
		else if (confirm == 8)
		{
			GUI.DrawTexture(Crypto.Rect2(112f, 90f, 256f, 128f), pop_blank2);
			GUI.Box(Crypto.Rect2(176f, 96f, 128f, 20f), script_name.txt_cos[language, selectequip + 8]);
			GUI.DrawTexture(Crypto.Rect2(200f, 124f, 16f, 16f), icon_jade);
			GUI.Label(Crypto.Rect2(120f, 124f, 230f, 16f), string.Empty + cost_armor[selectequip], "txt12_b");
			GUI.Label(Crypto.Rect2(120f, 144f, 230f, 16f), string.Empty + Language.intxt[language, 350], "txt12_b");
			GUI.Label(Crypto.Rect2(120f, 162f, 230f, 16f), Language.intxt[language, 310], "txt12_0");
			if (GUI.Button(Crypto.Rect2(170f, 180f, 64f, 32f), Language.intxt[language, 1], bt_yesno))
			{
				if (jade >= cost_armor[selectequip])
				{
					if (Crypto.Property_change(-cost_armor[selectequip], true))
					{
						jade -= cost_armor[selectequip];
						unlock_costume[selectequip] = 1;
						PlayerPrefsX.SetIntArray(SaveKeys.UnlockedCostumes, unlock_costume);
						PurchaseLog.LogOn(Language.intxt[language, 234] + " (" + cost_armor[selectequip] + ")\t" + script_name.txt_cos[language, selectequip + 8]);
					}
					confirm = 0;
				}
				else
				{
					confirm = 3;
				}
			}
			else if (GUI.Button(Crypto.Rect2(240f, 180f, 64f, 32f), Language.intxt[language, 2], bt_yesno))
			{
				confirm = 0;
			}
		}
		// confirm == 9：随机守护石抽取结果弹窗
		else if (confirm == 9)
		{
			GUI.DrawTexture(Crypto.Rect2(112f, 90f, 256f, 128f), pop_blank2);
			GUI.Label(Crypto.Rect2(120f, 110f, 230f, 16f), Language.intxt[language, 375], "txt12_0");
			if (icon_gem != null)
			{
				GUI.DrawTexture(Crypto.Rect2(224f, 130f, 32f, 32f), icon_gem);
			}
			if (GUI.Button(Crypto.Rect2(208f, 180f, 64f, 32f), Language.intxt[language, 0], bt_yesno))
			{
				confirm = 0;
			}
		}
		}
		finally
		{
			GUI.EndGroup();
		}
	}
}
