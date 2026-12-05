using UnityEngine;

/// <summary>
/// 关卡结算后的装备奖励（武器/防具）领取、背包槽位对比、出售及曲玉扩格界面控制器。
/// </summary>
public class Inventory_Weapon : MonoBehaviour
{
	private bool popupOn;

	public GUISkin basicSkin;

	public Texture2D bg_black;

	public Texture2D bg_weapon;

	public Texture2D bg_weapon_l;

	public Texture2D titlebase;

	public Texture2D titlebase2;

	public Texture2D icon_lock;

	public Texture2D icon_unlock;

	public Texture2D icon_coin;

	public Texture2D icon_jade;

	public Texture2D pop_blank2;

	public Texture2D[] weapon_kindicon = new Texture2D[3];

	public Texture2D[] weaponicon = new Texture2D[20];

	public Texture2D[] armoricon = new Texture2D[7];

	private int[] bottom_icon = new int[6];

	public Texture2D c_equip;

	public Texture2D pop_blank;

	public Texture2D star_grade;

	public Texture2D icon_new;

	public GUIStyle bt_yesno;

	public GUIStyle bt_equip;

	public GUIStyle erase;

	private bool imagemovefinish;

	private bool getitem;

	private bool nextstart;

	private int bg_posX_r = 480;

	private float icon_posY = 320f;

	private int selectslot = -1;

	private int getitem_seed;

	private int slot_item = 3;

	private int cur_difficulty;

	private int cur_stage_index;

	private int cur_item;

	private short confirm;

	private float nextdelay = 0.5f;

	private bool b_delay;

	private float f_delay;

	private bool stopgui;

	private short rewardkind;

	private int getweapon_meshkind;

	private int getitem_grade;

	private int getweapon_name;

	private int getweapon_maxatk;

	private int getweapon_minatk;

	private int getweapon_kind;

	private float getweapon_spd;

	private int getweapon_special;

	private int getweapon_special_txt;

	private int getweapon_index;

	private int getequip_hp;

	private int getequip_index;

	private int getequip_special;

	private int selequip_index;

	private int selequip_special;

	private int selequip_hp;

	private int selweapon_index;

	private int selweapon_grade;

	private int selweapon_name;

	private int selweapon_maxatk;

	private int selweapon_minatk;

	private int selweapon_kind;

	private float selweapon_spd;

	private int selweapon_special_txt;

	private int sellcost_get;

	private int sellcost_sel;

	private int icon_size = 32;

	private float icon_delay;

	private float posX = 112f;

	private int posY = 90;

	private int posX2;

	private int posY2;

	private int language;

	private int _getslot = -1;

	private UI_result script_ui;

	private Language_Costume script_name;

	private WeaponStat script_weaponstat;

	private int[] item_seed = new int[26];

	private int[] weapon_plusup = new int[26];

	/// <summary>
	/// 初始化当前关卡、难度、语言与结算界面引用。
	/// </summary>
	private void Awake()
	{
		cur_stage_index = Crypto.Load_int_key("cur_stage_index");
		script_ui = GameObject.FindWithTag("ui").GetComponent<UI_result>();
		language = PlayerPrefs.GetInt("language");
		script_name = GetComponent<Language_Costume>();
		cur_difficulty = Crypto.Load_int_key(SaveKeys.CurrentDifficulty);
	}

	/// <summary>
	/// 加载武器背包存档、已开启槽位数及底部槽位图标缓存。
	/// </summary>
	private void Start_Weapon()
	{
		script_weaponstat = GetComponent<WeaponStat>();
		cur_item = Crypto.Load_int_key(SaveKeys.EquippedWeaponSlotIndex);
		slot_item = Crypto.Load_int_key(SaveKeys.WeaponSlotCount);
		item_seed = PlayerPrefsX.GetIntArray(SaveKeys.WeaponSeeds);
		weapon_plusup = PlayerPrefsX.GetIntArray(SaveKeys.WeaponEnhanceLevels);
		for (int i = 0; i < slot_item; i++)
		{
			bottom_icon[i] = script_weaponstat.IconImage_Only(item_seed[i]);
		}
	}

	/// <summary>
	/// 加载防具背包存档、已开启槽位数及底部槽位图标缓存。
	/// </summary>
	private void Start_Armor()
	{
		cur_item = Crypto.Load_int_key(SaveKeys.EquippedArmorSlotIndex);
		slot_item = Crypto.Load_int_key(SaveKeys.ArmorSlotCount);
		item_seed = PlayerPrefsX.GetIntArray(SaveKeys.ArmorSeeds);
		for (int i = 0; i < slot_item; i++)
		{
			bottom_icon[i] = item_seed[i] % 100;
		}
	}

	/// <summary>
	/// 恢复结算装备界面的 OnGUI 绘制（如从充值商店返回后调用）。
	/// </summary>
	public void EnableGUI()
	{
		stopgui = false;
	}

	/// <summary>
	/// 启动定时提示倒计时，倒计时归零后自动关闭短提示弹窗。
	/// </summary>
	public void Delay(float t)
	{
		b_delay = true;
		f_delay = t;
	}

	/// <summary>
	/// 驱动底部背包栏入场/离场位移动画、新装备图标闪烁及提示延迟计时。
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
		if (!imagemovefinish)
		{
			bg_posX_r = (int)((float)bg_posX_r - Mathf.Min(bg_posX_r, Time.deltaTime * 1500f));
			if (bg_posX_r <= 0)
			{
				bg_posX_r = 0;
				icon_posY -= Mathf.Min(icon_posY, Time.deltaTime * 500f);
				if (icon_posY <= 240f)
				{
					icon_posY = 240f;
					imagemovefinish = true;
				}
			}
		}
		else if (getitem)
		{
			icon_delay += Time.deltaTime;
			if ((double)icon_delay > 0.8)
			{
				icon_size = 32;
				icon_delay = 0f;
			}
			else if (icon_delay > 0.4f)
			{
				icon_size = 0;
			}
		}
		else if (nextstart)
		{
			nextdelay -= Time.deltaTime;
			if (nextdelay <= 0f)
			{
				nextdelay = 0f;
				icon_posY += 500f * Time.deltaTime;
				if (icon_posY > 320f)
				{
					nextstart = false;
					script_ui.GoNext();
				}
			}
		}
		if (popupOn)
		{
			posX = Mathf.MoveTowards(posX, 20f, Time.deltaTime * 800f);
		}
		else
		{
			posX = Mathf.MoveTowards(posX, 112f, Time.deltaTime * 800f);
		}
	}

	/// <summary>
	/// 解析防具编码种子并填充选中槽位防具的属性与出售价格。
	/// </summary>
	public void SetUpArmor(int _index)
	{
		// 防具种子十进制位编码：[万位+: 防御加成][千位: 特殊词条][百位: 占位标志 1][十/个位: 外观索引]
		selequip_index = _index % 100;
		_index /= 100;
		int[] seedDigits = new int[2];
		for (int i = 0; i < 2; i++)
		{
			seedDigits[i] = _index % 10;
			_index /= 10;
		}
		selequip_special = seedDigits[1];
		selequip_hp = _index;
		sellcost_sel = selequip_hp * 5;
	}

	/// <summary>
	/// 解析武器编码种子并叠加选中槽位的强化攻击加成，计算出售价格。
	/// </summary>
	public void SetUpWeapon(int _index)
	{
		script_weaponstat.SetStat(_index);
		selweapon_index = script_weaponstat.weapon_index;
		selweapon_grade = script_weaponstat.weapon_grade;
		selweapon_name = script_weaponstat.weapon_name;
		selweapon_maxatk = script_weaponstat.weapon_maxatk + weapon_plusup[selectslot];
		selweapon_minatk = script_weaponstat.weapon_minatk + weapon_plusup[selectslot];
		selweapon_kind = script_weaponstat.weapon_kind;
		selweapon_spd = script_weaponstat.weapon_spd;
		selweapon_special_txt = script_weaponstat.weapon_special_txt;
		sellcost_sel = (int)(((float)selweapon_index + (float)selweapon_grade * 0.1f) * 10f);
	}

	/// <summary>
	/// 生成通关防具奖励并编码写入待领取种子，打开结算领取界面。
	/// </summary>
	public void GetArmor(int _index)
	{
		// rewardkind = 2 表示防具奖励
		rewardkind = 2;
		Start_Armor();
		getequip_hp = (int)((float)(cur_stage_index + 1) * 0.4f + (float)Random.Range(0, 2) + (float)getitem_grade);
		getequip_index = Random.Range(1, 7);
		// 按防具种子十进制格式组装：防御*10000 + 词条*1000 + 占位100 + 外观索引
		getitem_seed = getequip_index + 100 + getequip_special * 1000 + getequip_hp * 10000;
		getitem = true;
		script_ui.OpenShop();
		sellcost_get = getequip_hp * 5;
	}

	/// <summary>
	/// 按当前关卡难度抽取武器星级并组装随机属性种子，打开结算领取界面。
	/// </summary>
	public void GetWeapon(int _index)
	{
		// rewardkind = 1 表示武器奖励
		rewardkind = 1;
		Start_Weapon();
		getweapon_index = _index;
		getitem_grade = Random.Range(0, 1000);
		// 按关卡难度（0=普通，1=困难，2=最高难度）将 0~999 随机值映射为 1~4 星品级
		switch (cur_difficulty)
		{
		case 0:
			if (getitem_grade > 900)
			{
				getitem_grade = 4;
			}
			else if (getitem_grade > 700)
			{
				getitem_grade = 3;
			}
			else if (getitem_grade > 300)
			{
				getitem_grade = 2;
			}
			else
			{
				getitem_grade = 1;
			}
			break;
		case 1:
			if (getitem_grade > 900)
			{
				getitem_grade = 4;
			}
			else if (getitem_grade > 500)
			{
				getitem_grade = 3;
			}
			else if (getitem_grade > 200)
			{
				getitem_grade = 2;
			}
			else
			{
				getitem_grade = 1;
			}
			break;
		case 2:
			if (getitem_grade > 800)
			{
				getitem_grade = 4;
			}
			else if (getitem_grade > 300)
			{
				getitem_grade = 3;
			}
			else if (getitem_grade > 100)
			{
				getitem_grade = 2;
			}
			else
			{
				getitem_grade = 1;
			}
			break;
		}
		// 武器种子编码：[百万位+: 武器表索引][十万位: 强化次数(新掉落为0)][万位: 星级][低4位: 攻/速/词条随机因子]
		int statSeedDigits = Random.Range(10, 9987) + (getitem_grade - 1) * 3 + Random.Range(0, 4);
		getitem_seed = getweapon_index * 1000000 + getitem_grade * 10000 + statSeedDigits;
		script_weaponstat.SetStat(getitem_seed);
		getweapon_meshkind = script_weaponstat.weapon_meshkind;
		getitem_grade = script_weaponstat.weapon_grade;
		getweapon_name = script_weaponstat.weapon_name;
		getweapon_maxatk = script_weaponstat.weapon_maxatk;
		getweapon_minatk = script_weaponstat.weapon_minatk;
		getweapon_kind = script_weaponstat.weapon_kind;
		getweapon_spd = script_weaponstat.weapon_spd;
		getweapon_special = script_weaponstat.weapon_special;
		getweapon_special_txt = script_weaponstat.weapon_special_txt;
		getitem = true;
		sellcost_get = (int)(((float)getweapon_index + (float)getitem_grade * 0.1f) * 10f);
		script_ui.OpenShop();
	}

	/// <summary>
	/// 绘制新装备奖励卡、背包对比详情卡、底部 6 格背包栏及出售/扩格/立刻装备等确认弹窗。
	/// </summary>
	private void OnGUI()
	{
		GUI.matrix = ScreenAdapter.GuiMatrix;
		GUI.skin = basicSkin;
		GUI.depth = -5;
		if (stopgui)
		{
			return;
		}
		if (confirm > 0 || nextstart)
		{
			GUI.enabled = false;
		}
		GUI.DrawTexture(Crypto.Rect2(bg_posX_r, 230f, 480f, 84f), bg_black);
		if (getitem)
		{
			GUI.DrawTexture(Crypto.Rect2(posX, posY, 256f, 128f), bg_weapon_l);
			GUI.Box(Crypto.Rect2(posX, posY, icon_size * 8, icon_size * 4), string.Empty, "glow_box");
			if (rewardkind == 1)
			{
				GUI.DrawTexture(Crypto.Rect2(posX + 16f, posY + 33, 64f, 64f), weaponicon[getweapon_meshkind]);
				GUI.Label(Crypto.Rect2(posX + 68f, posY + 10, 128f, 16f), script_name.txt_cos[language, getweapon_name], "txt12_w");
				GUI.DrawTexture(Crypto.Rect2(posX + 212f, posY + 6, 26f, 26f), weapon_kindicon[getweapon_kind]);
				for (int i = 0; i < 3; i++)
				{
					GUI.DrawTexture(Crypto.Rect2(posX + 98f, posY + 33 + i * 20, 140f, 16f), titlebase);
				}
				GUI.Label(Crypto.Rect2(posX + 102f, posY + 33, 128f, 16f), Language.intxt[language, 141] + "   " + getweapon_minatk + " - " + getweapon_maxatk, "txt12_0");
				GUI.Label(Crypto.Rect2(posX + 102f, posY + 53, 128f, 16f), Language.intxt[language, 153] + "   " + (getweapon_spd * 100f).ToString("F1"), "txt12_0");
				GUI.Label(Crypto.Rect2(posX + 102f, posY + 73, 128f, 16f), script_name.txt_cos[language, getweapon_special_txt], "txt12_0");
			}
			else
			{
				GUI.DrawTexture(Crypto.Rect2(posX + 16f, posY + 33, 64f, 64f), armoricon[getequip_index]);
				GUI.Label(Crypto.Rect2(posX + 68f, posY + 10, 128f, 16f), script_name.txt_cos[language, getequip_index + 1], "txt12_w");
				for (int j = 0; j < 2; j++)
				{
					GUI.DrawTexture(Crypto.Rect2(posX + 98f, posY + 33 + j * 20, 140f, 16f), titlebase);
				}
				GUI.Label(Crypto.Rect2(posX + 102f, posY + 33, 128f, 16f), Language.intxt[language, 142] + " + " + getequip_hp, "txt12_0");
				GUI.Label(Crypto.Rect2(posX + 102f, posY + 53, 128f, 16f), script_name.txt_cos[language, getequip_special + 21], "txt12_0");
			}
			GUI.DrawTexture(Crypto.Rect2(posX + 32f, posY + 32, icon_size, 16f), icon_new);
			for (int k = 0; k < getitem_grade; k++)
			{
				GUI.DrawTexture(Crypto.Rect2(posX - (float)(getitem_grade * 7) + 47f + (float)(k * 14), posY + 99, 16f, 16f), star_grade);
			}
			if (GUI.Button(Crypto.Rect2(posX + 84f, posY + 90, 32f, 32f), string.Empty, erase))
			{
				selectslot = -1;
				popupOn = false;
				confirm = 1;
			}
			else if (GUI.Button(Crypto.Rect2(posX + 174f, posY + 90, 64f, 32f), Language.intxt[language, 45], bt_yesno))
			{
				// 查找首个空闲背包槽位
				_getslot = -1;
				for (int searchSlotIndex = 0; searchSlotIndex < slot_item; searchSlotIndex++)
				{
					if (item_seed[searchSlotIndex] == 0)
					{
						_getslot = searchSlotIndex;
						break;
					}
				}
				if (_getslot != -1)
				{
					item_seed[_getslot] = getitem_seed;
					if (rewardkind == 1)
					{
						PlayerPrefsX.SetIntArray(SaveKeys.WeaponSeeds, item_seed);
						bottom_icon[_getslot] = script_weaponstat.IconImage_Only(item_seed[_getslot]);
					}
					else
					{
						PlayerPrefsX.SetIntArray(SaveKeys.ArmorSeeds, item_seed);
						bottom_icon[_getslot] = item_seed[_getslot] % 100;
					}
					confirm = 7;
					getitem = false;
					popupOn = false;
					nextstart = true;
					bg_posX_r = 480;
				}
				else if (slot_item < 6)
				{
					confirm = 2;
				}
				else
				{
					Delay(1f);
					confirm = 6;
				}
			}
		}
		if (popupOn)
		{
			posX2 = 280;
			posY2 = 90;
			GUI.DrawTexture(Crypto.Rect2(posX2, posY2, 256f, 128f), bg_weapon);
			if (rewardkind == 1)
			{
				if (weapon_plusup[selectslot] > 0)
				{
					GUI.Label(Crypto.Rect2(posX2 + 26, posY2 + 10, 128f, 16f), script_name.txt_cos[language, selweapon_name] + " + " + weapon_plusup[selectslot], "txt12_w");
				}
				else
				{
					GUI.Label(Crypto.Rect2(posX2 + 26, posY2 + 10, 128f, 16f), script_name.txt_cos[language, selweapon_name], "txt12_w");
				}
				GUI.DrawTexture(Crypto.Rect2(posX2 + 137, posY2 + 6, 26f, 26f), weapon_kindicon[selweapon_kind]);
				for (int m = 0; m < 3; m++)
				{
					GUI.DrawTexture(Crypto.Rect2(posX2 + 24, posY2 + 33 + m * 20, 140f, 16f), titlebase);
				}
				for (int starIndex = 0; starIndex < selweapon_grade; starIndex++)
				{
					GUI.DrawTexture(Crypto.Rect2(posX2 - selweapon_grade * 7 + 36 + starIndex * 14, posY2 + 99, 16f, 16f), star_grade);
				}
				GUI.Label(Crypto.Rect2(posX2 + 30, posY2 + 33, 128f, 16f), Language.intxt[language, 141] + "   " + selweapon_minatk + " - " + selweapon_maxatk, "txt12_0");
				GUI.Label(Crypto.Rect2(posX2 + 30, posY2 + 53, 128f, 16f), Language.intxt[language, 153] + "   " + (selweapon_spd * 100f).ToString("F1"), "txt12_0");
				GUI.Label(Crypto.Rect2(posX2 + 30, posY2 + 73, 128f, 16f), script_name.txt_cos[language, selweapon_special_txt], "txt12_0");
			}
			else
			{
				GUI.Label(Crypto.Rect2(posX2 + 26, posY2 + 10, 128f, 16f), script_name.txt_cos[language, selequip_index + 1], "txt12_w");
				for (int armorRowIndex = 0; armorRowIndex < 2; armorRowIndex++)
				{
					GUI.DrawTexture(Crypto.Rect2(posX2 + 24, posY2 + 33 + armorRowIndex * 20, 140f, 16f), titlebase);
				}
				GUI.Label(Crypto.Rect2(posX2 + 30, posY2 + 33, 128f, 16f), Language.intxt[language, 142] + " + " + selequip_hp, "txt12_0");
				GUI.Label(Crypto.Rect2(posX2 + 30, posY2 + 53, 128f, 16f), script_name.txt_cos[language, selequip_special + 21], "txt12_0");
			}
			if (GUI.Button(Crypto.Rect2(posX2 + 62, posY2 + 90, 32f, 32f), string.Empty, erase))
			{
				if (selectslot == cur_item)
				{
					Delay(1.5f);
					confirm = 5;
				}
				else
				{
					confirm = 1;
				}
			}
			else if (GUI.Button(Crypto.Rect2(posX2 + 100, posY2 + 90, 64f, 32f), Language.intxt[language, 3], bt_yesno))
			{
				popupOn = false;
				selectslot = -1;
			}
		}
		for (int slotIndex = 0; slotIndex < 6; slotIndex++)
		{
			if (GUI.Button(Crypto.Rect2(slotIndex * 76 + 18, icon_posY, 64f, 64f), string.Empty, bt_equip))
			{
				if (slotIndex >= slot_item)
				{
					confirm = 3;
				}
				else if (item_seed[slotIndex] > 0 && selectslot != slotIndex)
				{
					selectslot = slotIndex;
					if (rewardkind == 1)
					{
						SetUpWeapon(item_seed[selectslot]);
					}
					else
					{
						SetUpArmor(item_seed[selectslot]);
					}
					popupOn = true;
				}
			}
			if (item_seed[slotIndex] > 0)
			{
				if (rewardkind == 1)
				{
					GUI.DrawTexture(Crypto.Rect2(slotIndex * 76 + 18, icon_posY, 64f, 64f), weaponicon[bottom_icon[slotIndex]]);
				}
				else
				{
					GUI.DrawTexture(Crypto.Rect2(slotIndex * 76 + 18, icon_posY, 64f, 64f), armoricon[bottom_icon[slotIndex]]);
				}
			}
			else if (slotIndex >= slot_item)
			{
				GUI.DrawTexture(Crypto.Rect2(slotIndex * 76 + 18, icon_posY, 64f, 64f), icon_lock);
			}
			if (slotIndex == cur_item && nextdelay > 0f)
			{
				GUI.Label(Crypto.Rect2(slotIndex * 76 + 18, icon_posY - 16f, 64f, 16f), Language.intxt[language, 89], "txt12_w");
			}
		}
		if (selectslot != -1)
		{
			GUI.DrawTexture(Crypto.Rect2(selectslot * 76 + 18, icon_posY, 64f, 64f), c_equip);
		}
		if (confirm <= 0)
		{
			return;
		}
		GUI.enabled = true;
		// 弹窗状态机：1=出售确认，2=背包满提示扩格，3=消耗3曲玉解锁槽位，4=曲玉不足，5=不可出售已装备，6=背包满且达上限，7=是否立即装备
		if (confirm == 1)
		{
			GUI.DrawTexture(Crypto.Rect2(112f, 90f, 256f, 128f), pop_blank2);
			GUI.Label(Crypto.Rect2(112f, 120f, 256f, 14f), Language.intxt[language, 12], "txt12_0");
			GUI.DrawTexture(Crypto.Rect2(200f, 148f, 16f, 16f), icon_coin);
			if (selectslot == -1)
			{
				GUI.Label(Crypto.Rect2(224f, 148f, 48f, 16f), string.Empty + sellcost_get, "txt12_b");
			}
			else
			{
				GUI.Label(Crypto.Rect2(224f, 148f, 48f, 16f), string.Empty + sellcost_sel, "txt12_b");
			}
			if (GUI.Button(Crypto.Rect2(170f, 180f, 64f, 32f), Language.intxt[language, 1], bt_yesno))
			{
				int coinBalance = Crypto.Load_int_key(SaveKeys.Coin);
				if (selectslot == -1)
				{
					nextstart = true;
					getitem = false;
					bg_posX_r = 480;
					if (rewardkind == 1)
					{
						Crypto.Property_change((int)(((float)getweapon_index + (float)getitem_grade * 0.1f) * 10f), false);
						coinBalance += (int)(((float)getweapon_index + (float)getitem_grade * 0.1f) * 10f);
					}
					else
					{
						Crypto.Property_change(getequip_hp * 5, false);
						coinBalance += getequip_hp * 5;
					}
				}
				else
				{
					item_seed[selectslot] = 0;
					if (rewardkind == 1)
					{
						Crypto.Property_change((int)(((float)selweapon_index + (float)selweapon_grade * 0.1f) * 10f), false);
						coinBalance += (int)(((float)selweapon_index + (float)selweapon_grade * 0.1f) * 10f);
						weapon_plusup[selectslot] = 0;
						PlayerPrefsX.SetIntArray(SaveKeys.WeaponSeeds, item_seed);
						PlayerPrefsX.SetIntArray(SaveKeys.WeaponEnhanceLevels, weapon_plusup);
					}
					else
					{
						Crypto.Property_change(selequip_hp * 5, false);
						coinBalance += selequip_hp * 5;
						PlayerPrefsX.SetIntArray(SaveKeys.ArmorSeeds, item_seed);
					}
					popupOn = false;
				}
				confirm = 0;
				script_ui.AmountCoin(coinBalance);
			}
			else if (GUI.Button(Crypto.Rect2(240f, 180f, 64f, 32f), Language.intxt[language, 2], bt_yesno))
			{
				confirm = 0;
			}
		}
		else if (confirm == 2)
		{
			GUI.DrawTexture(Crypto.Rect2(112f, 90f, 256f, 128f), pop_blank2);
			GUI.Label(Crypto.Rect2(112f, 110f, 256f, 64f), Language.intxt[language, 23], "txt12_0");
			if (GUI.Button(Crypto.Rect2(170f, 180f, 64f, 32f), Language.intxt[language, 1], bt_yesno))
			{
				confirm = 3;
			}
			else if (GUI.Button(Crypto.Rect2(240f, 180f, 64f, 32f), Language.intxt[language, 2], bt_yesno))
			{
				confirm = 0;
			}
		}
		else if (confirm == 3)
		{
			GUI.DrawTexture(Crypto.Rect2(112f, 90f, 256f, 128f), pop_blank2);
			GUI.DrawTexture(Crypto.Rect2(160f, 98f, 160f, 18f), titlebase2);
			GUI.Label(Crypto.Rect2(120f, 120f, 230f, 16f), Language.intxt[language, 300], "txt12_0");
			GUI.DrawTexture(Crypto.Rect2(186f, 134f, 32f, 32f), icon_unlock);
			GUI.DrawTexture(Crypto.Rect2(244f, 142f, 16f, 16f), icon_jade);
			GUI.Label(Crypto.Rect2(264f, 142f, 16f, 16f), "3", "txt12_b");
			GUI.Label(Crypto.Rect2(112f, 162f, 256f, 16f), Language.intxt[language, 350], "txt12_b");
			if (rewardkind == 1)
			{
				GUI.Label(Crypto.Rect2(120f, 98f, 230f, 16f), Language.intxt[language, 235] + " +1", "txt12_w");
			}
			else
			{
				GUI.Label(Crypto.Rect2(120f, 98f, 230f, 16f), Language.intxt[language, 198] + " +1", "txt12_w");
			}
			if (GUI.Button(Crypto.Rect2(170f, 180f, 64f, 32f), Language.intxt[language, 1], bt_yesno))
			{
				int jadeBalance = Crypto.Load_int_key(SaveKeys.Jade);
				confirm = 0;
				if (jadeBalance >= 3)
				{
					if (Crypto.Property_change(-3, true))
					{
						jadeBalance -= 3;
						slot_item = Mathf.Min(6, slot_item + 1);
						if (rewardkind == 1)
						{
							Crypto.Save_int_key(SaveKeys.WeaponSlotCount, slot_item);
							PurchaseLog.LogOn(Language.intxt[language, 234] + " (3)\t" + Language.intxt[language, 235]);
						}
						else
						{
							Crypto.Save_int_key(SaveKeys.ArmorSlotCount, slot_item);
							PurchaseLog.LogOn(Language.intxt[language, 234] + " (3)\t" + Language.intxt[language, 198]);
						}
						script_ui.AmountJade(jadeBalance);
					}
				}
				else
				{
					confirm = 4;
				}
			}
			else if (GUI.Button(Crypto.Rect2(240f, 180f, 64f, 32f), Language.intxt[language, 2], bt_yesno))
			{
				confirm = 0;
			}
		}
		else if (confirm == 4)
		{
			GUI.DrawTexture(Crypto.Rect2(112f, 90f, 256f, 128f), pop_blank2);
			GUI.Label(Crypto.Rect2(112f, 110f, 256f, 64f), Language.intxt[language, 21], "txt12_0");
			if (GUI.Button(Crypto.Rect2(170f, 180f, 64f, 32f), Language.intxt[language, 1], bt_yesno))
			{
				script_ui.CashShopOn(1);
				stopgui = true;
				confirm = 0;
			}
			else if (GUI.Button(Crypto.Rect2(240f, 180f, 64f, 32f), Language.intxt[language, 2], bt_yesno))
			{
				confirm = 0;
			}
		}
		else if (confirm == 5)
		{
			GUI.DrawTexture(Crypto.Rect2(112f, 110f, 256f, 64f), pop_blank);
			GUI.Label(Crypto.Rect2(112f, 110f, 256f, 64f), Language.intxt[language, 206], "txt12_0");
			if (f_delay == 0f)
			{
				confirm = 0;
			}
		}
		else if (confirm == 6)
		{
			GUI.DrawTexture(Crypto.Rect2(112f, 110f, 256f, 64f), pop_blank);
			GUI.Label(Crypto.Rect2(112f, 110f, 256f, 64f), Language.intxt[language, 267], "txt12_0");
			if (f_delay == 0f)
			{
				confirm = 0;
			}
		}
		else
		{
			if (confirm != 7)
			{
				return;
			}
			GUI.DrawTexture(Crypto.Rect2(112f, 90f, 256f, 128f), pop_blank2);
			GUI.Label(Crypto.Rect2(112f, 110f, 256f, 64f), Language.intxt[language, 27], "txt12_0");
			if (GUI.Button(Crypto.Rect2(170f, 180f, 64f, 32f), Language.intxt[language, 1], bt_yesno))
			{
				cur_item = _getslot;
				if (rewardkind == 1)
				{
					Crypto.Save_int_key(SaveKeys.EquippedWeaponSlotIndex, cur_item);
					Crypto.Save_int_key(SaveKeys.EquippedWeaponKindAndMesh, getweapon_meshkind + getweapon_kind * 100);
					Crypto.Save_int_key(SaveKeys.EquippedWeaponMaxAtk, getweapon_maxatk);
					Crypto.Save_int_key(SaveKeys.EquippedWeaponMinAtk, getweapon_minatk);
					Crypto.Save_int_key(SaveKeys.EquippedWeaponAtkSpeedX100, (int)(getweapon_spd * 100f));
					// 装备品级写入战斗存档时普通武器上限截断为 3（十位为品级，个位为特效编号）
					int cappedGrade = Mathf.Min(getitem_grade, 3);
					Crypto.Save_int_key(SaveKeys.EquippedWeaponGradeAndSpecial, cappedGrade * 10 + getweapon_special);
					GameObject.Find("dummy_weapon").GetComponent<Cha_Weapon>().SetStageWeapon();
				}
				else
				{
					Crypto.Save_int_key(SaveKeys.EquippedArmorSlotIndex, cur_item);
					Crypto.Save_int_key(SaveKeys.EquippedArmorAppearanceIndex, getequip_index);
					GameObject.FindWithTag("Player").GetComponent<Cha_Costume>().Costume(getequip_index);
				}
				confirm = 0;
			}
			else if (GUI.Button(Crypto.Rect2(240f, 180f, 64f, 32f), Language.intxt[language, 2], bt_yesno))
			{
				confirm = 0;
			}
		}
	}
}
