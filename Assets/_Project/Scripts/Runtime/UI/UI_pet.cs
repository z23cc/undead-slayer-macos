using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 宠物养成界面控制器（基于 OnGUI 绘制）。
/// 管理绝影马（索引 0）与铜雀鹰（索引 1）的选择、3D 模型展示、喂食恢复精力（0~5）以及被动特性/主动战斗技能的升级。
/// </summary>
public class UI_pet : MonoBehaviour
{
	private const int MAXPET = 2;

	public Texture2D bg_pet;

	public Texture2D txt_name;

	public Texture2D bg_black;

	public Texture2D pop_detail;

	public Texture2D pop_blank;

	public Texture2D pop_blank2;

	public Texture2D[] item_stat = new Texture2D[2];

	public Texture2D[] skill_stat = new Texture2D[4];

	public GUIStyle bt_yesno;

	public GUIStyle bt_back;

	public GUIStyle bt_petkind;

	public GUIStyle bt_info;

	public GUIStyle bt_empty;

	public Texture2D bg_asset;

	public Texture2D cost_icon;

	public Texture2D jade_icon;

	public Texture2D titlebase;

	public Texture2D ico_feed;

	public Texture2D ico_arrow;

	public Texture2D ico_stamina;

	public Texture2D ico_stamina_empty;

	public Texture2D ico_warn;

	public Texture2D[] petkind = new Texture2D[2];

	public GUISkin basicSkin;

	private Cha_Costume script_costume;

	private GameObject cashshop;

	private GameObject sound_UI;

	private SoundEf_UI script_soundUI;

	private petset[,] ps = new petset[2, 10];

	private int bg_posX_l;

	private int bg_posX_r;

	private int icon_posY;

	private int currentpet;

	private int confirm;

	private int icon_size;

	private int coin;

	private int jade;

	private int cost_feed;

	private int menu_kind;

	public Transform[] pet_mesh = new Transform[2];

	private int language;

	private int[] pet_activeskill = new int[2];

	private int[] pet_passiveskill = new int[2];

	private int[] pet_hunger = new int[2];

	private bool b_delay;

	private float f_delay;

	private bool warning_hungry;

	/// <summary>
	/// 界面激活时同步最新的金币与玉余额。
	/// </summary>
	private void OnEnable()
	{
		coin = Crypto.Load_int_key(SaveKeys.Coin);
		jade = Crypto.Load_int_key(SaveKeys.Jade);
	}

	/// <summary>
	/// 读取宠物技能数据库、精力值与技能等级存档，检查饥饿警告并启动警告图标闪烁定时器。
	/// </summary>
	private void Start()
	{
		language = PlayerPrefs.GetInt("language");
		ps = GetComponent<DB_PetSkill>().ps;
		bg_posX_l = -380;
		bg_posX_r = 480;
		icon_posY = 340;
		cost_feed = 20;
		pet_activeskill = PlayerPrefsX.GetIntArray(SaveKeys.PetActiveSkillLevels);
		pet_passiveskill = PlayerPrefsX.GetIntArray(SaveKeys.PetPassiveSkillLevels);
		pet_hunger = PlayerPrefsX.GetIntArray(SaveKeys.PetHunger);
		for (int i = 0; i < 2; i++)
		{
			if (pet_hunger[i] <= 0)
			{
				warning_hungry = true;
			}
		}
		InvokeRepeating("Warning_iconsize", 0.5f, 0.34f);
		sound_UI = GameObject.FindWithTag("sound");
		if (sound_UI != null)
		{
			script_soundUI = sound_UI.GetComponent<SoundEf_UI>();
		}
	}

	/// <summary>
	/// 定时在 0 与 1 之间翻转标记，驱动宠物饥饿警示图标闪烁。
	/// </summary>
	private void Warning_iconsize()
	{
		icon_size = (icon_size + 1) % 2;
	}

	/// <summary>
	/// 启动短时提示弹窗的自动关闭倒计时。
	/// </summary>
	public void Delay(float t)
	{
		b_delay = true;
		f_delay = t;
	}

	/// <summary>
	/// 更新短时提示倒计时以及左侧人物背景与底部培养栏的滑入动画。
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
		if (bg_posX_l < -64)
		{
			bg_posX_l = (int)((float)bg_posX_l + Mathf.Min(-bg_posX_l, Time.deltaTime * 600f));
		}
		else
		{
			bg_posX_l = -64;
		}
		if (menu_kind > 0)
		{
			bg_posX_r = (int)((float)bg_posX_r - Mathf.Min(bg_posX_r, Time.deltaTime * 1500f));
			if (bg_posX_r <= 0)
			{
				bg_posX_r = 0;
				icon_posY = (int)((float)icon_posY - Mathf.Min(icon_posY, Time.deltaTime * 500f));
				if (icon_posY <= 230)
				{
					icon_posY = 230;
				}
			}
		}
		else
		{
			bg_posX_r = 480;
			icon_posY = 340;
		}
	}

	/// <summary>
	/// 绘制宠物主界面、宠物选择/培养详情视图以及喂食、技能升级、余额不足和帮助弹窗。
	/// </summary>
	private void OnGUI()
	{
		GUI.matrix = ScreenAdapter.GuiMatrix;
		GUI.skin = basicSkin;
		GUI.DrawTexture(Crypto.Rect2(bg_posX_l, 0f, 320f, 320f), bg_pet);
		GUI.DrawTexture(Crypto.Rect2(126f, 30f, 100f, 50f), txt_name);
		GUI.Box(Crypto.Rect2(216f, 52f, 80f, 24f), Language.intxt[language, 74]);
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
		// menu_kind：0=宠物选择菜单，1=当前选中宠物的培养界面
		if (menu_kind == 0)
		{
			if (warning_hungry)
			{
				GUI.Label(Crypto.Rect2(208f, 157f, 240f, 36f), Language.intxt[language, 268], "txt12_0");
			}
			else
			{
				GUI.Label(Crypto.Rect2(208f, 157f, 240f, 36f), Language.intxt[language, 20], "txt12_0");
			}
			for (int i = 0; i < 2; i++)
			{
				if (GUI.Button(Crypto.Rect2(240 + 110 * i, 90f, 64f, 64f), string.Empty, bt_petkind))
				{
					if (sound_UI != null)
					{
						script_soundUI.SoundOn(0);
					}
					menu_kind = 1;
					currentpet = i;
				}
				GUI.DrawTexture(Crypto.Rect2(240 + 110 * i, 90f, 64f, 64f), petkind[i]);
				if (pet_hunger[i] <= 0)
				{
					GUI.DrawTexture(Crypto.Rect2(240 + 110 * i, 88f, icon_size * 32, 32f), ico_warn);
				}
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
		else if (menu_kind == 1)
		{
			// 将选中宠物的 3D 模型移至 Z = -1 前景层展示，返回时移回 Z = 1 隐藏
			pet_mesh[currentpet].position = new Vector3(pet_mesh[currentpet].position.x, pet_mesh[currentpet].position.y, -1f);
			if (GUI.Button(Crypto.Rect2(370f, 158f, 64f, 32f), Language.intxt[language, 3], bt_yesno))
			{
				if (sound_UI != null)
				{
					script_soundUI.SoundOn(1);
				}
				menu_kind = 0;
				for (int j = 0; j < 2; j++)
				{
					pet_mesh[j].position = new Vector3(pet_mesh[j].position.x, pet_mesh[j].position.y, 1f);
				}
			}
			else if (GUI.Button(Crypto.Rect2(320f, 158f, 32f, 32f), string.Empty, bt_info))
			{
				if (sound_UI != null)
				{
					script_soundUI.SoundOn(0);
				}
				confirm = 10;
			}
			GUI.DrawTexture(Crypto.Rect2(bg_posX_r, 212f, 480f, 100f), bg_black);
			for (int k = 0; k < 2; k++)
			{
				if (GUI.Button(Crypto.Rect2(k * 76 + 94, icon_posY, 64f, 64f), string.Empty, bt_petkind))
				{
					if (sound_UI != null)
					{
						script_soundUI.SoundOn(0);
					}
					switch (k)
					{
					case 0:
						if (coin >= cost_feed)
						{
							if (pet_hunger[currentpet] < 5)
							{
								confirm = 1;
								break;
							}
							confirm = 7;
							Delay(1f);
						}
						else
						{
							confirm = 5;
							Delay(1f);
						}
						break;
					case 1:
						if (coin >= cost_feed)
						{
							if (pet_hunger[currentpet] < 5)
							{
								confirm = 2;
								break;
							}
							confirm = 7;
							Delay(1f);
						}
						else
						{
							confirm = 5;
							Delay(1f);
						}
						break;
					}
				}
				GUI.DrawTexture(Crypto.Rect2(k * 76 + 94, icon_posY, 64f, 64f), item_stat[k]);
			}
			if (cost_feed > 0)
			{
				GUI.DrawTexture(Crypto.Rect2(98f, icon_posY + 66, 16f, 16f), cost_icon);
				GUI.Label(Crypto.Rect2(94f, icon_posY + 66, 64f, 14f), "\t  " + cost_feed, "txt12_w");
			}
			// 一键补满至 5 点精力所需的金币总额
			int fullFeedCost = cost_feed * (5 - pet_hunger[currentpet]);
			if (fullFeedCost > 0)
			{
				GUI.DrawTexture(Crypto.Rect2(174f, icon_posY + 66, 16f, 16f), cost_icon);
				GUI.Label(Crypto.Rect2(170f, icon_posY + 66, 64f, 14f), "\t  " + fullFeedCost, "txt12_w");
			}
			// 0=被动特性升级，1=主动战斗技能升级（等级索引 0~9 共 10 级）
			for (int skillTypeIndex = 0; skillTypeIndex < 2; skillTypeIndex++)
			{
				if (GUI.Button(Crypto.Rect2(skillTypeIndex * 76 + 246, icon_posY, 64f, 64f), string.Empty, bt_petkind))
				{
					if (sound_UI != null)
					{
						script_soundUI.SoundOn(0);
					}
					switch (skillTypeIndex)
					{
					case 0:
						if (pet_passiveskill[currentpet] < 9)
						{
							confirm = 3;
							break;
						}
						confirm = 7;
						Delay(1f);
						break;
					case 1:
						if (pet_activeskill[currentpet] < 9)
						{
							confirm = 4;
							break;
						}
						confirm = 7;
						Delay(1f);
						break;
					}
				}
				GUI.DrawTexture(Crypto.Rect2(skillTypeIndex * 76 + 246, icon_posY, 64f, 64f), skill_stat[skillTypeIndex + currentpet * 2]);
			}
			if (pet_passiveskill[currentpet] < 9)
			{
				GUI.DrawTexture(Crypto.Rect2(248f, icon_posY + 66, 16f, 16f), jade_icon);
				GUI.Label(Crypto.Rect2(246f, icon_posY + 66, 64f, 14f), "\t  " + ps[currentpet, pet_passiveskill[currentpet]]._price, "txt12_w");
				GUI.Label(Crypto.Rect2(246f, icon_posY - 14, 64f, 14f), "Level " + (pet_passiveskill[currentpet] + 1), "txt12_w");
			}
			else
			{
				GUI.Label(Crypto.Rect2(246f, icon_posY - 14, 64f, 14f), Language.intxt[language, 60], "txt12_w");
			}
			if (pet_activeskill[currentpet] < 9)
			{
				GUI.DrawTexture(Crypto.Rect2(324f, icon_posY + 66, 16f, 16f), jade_icon);
				GUI.Label(Crypto.Rect2(322f, icon_posY + 66, 64f, 14f), "\t  " + ps[currentpet, pet_activeskill[currentpet]]._price, "txt12_w");
				GUI.Label(Crypto.Rect2(322f, icon_posY - 14, 64f, 14f), "Level " + (pet_activeskill[currentpet] + 1), "txt12_w");
			}
			else
			{
				GUI.Label(Crypto.Rect2(322f, icon_posY - 14, 64f, 14f), Language.intxt[language, 60], "txt12_w");
			}
			GUI.DrawTexture(Crypto.Rect2(310f, 85f, 128f, 16f), titlebase);
			GUI.Label(Crypto.Rect2(246f, 86f, 256f, 14f), Language.intxt[language, ps[currentpet, 0]._info], "txt12_w");
			GUI.Label(Crypto.Rect2(246f, 110f, 256f, 14f), Language.intxt[language, 265] + "  " + pet_hunger[currentpet], "txt12_0");
			for (int m = 0; m < 5; m++)
			{
				if (m >= pet_hunger[currentpet])
				{
					GUI.DrawTexture(Crypto.Rect2(324 + 20 * m, 130f, 16f, 16f), ico_stamina_empty);
				}
				else
				{
					GUI.DrawTexture(Crypto.Rect2(320 + 20 * m, 126f, 24f, 24f), ico_stamina);
				}
			}
		}
		if (confirm <= 0)
		{
			return;
		}
		GUI.enabled = true;
		// confirm 弹窗状态机：1=单次喂食，2=一键补满精力，3=升级被动特性，4=升级主动技能，5=金币不足，6=玉不足，7=已达上限提示，10=精力说明
		switch (confirm)
		{
		case 1:
			GUI.DrawTexture(Crypto.Rect2(112f, 100f, 256f, 128f), pop_blank2);
			GUI.Label(Crypto.Rect2(112f, 120f, 256f, 14f), Language.intxt[language, 269], "txt12_0");
			GUI.DrawTexture(Crypto.Rect2(144f, 150f, 192f, 16f), titlebase);
			GUI.DrawTexture(Crypto.Rect2(180f, 150f, 16f, 16f), ico_stamina);
			GUI.DrawTexture(Crypto.Rect2(236f, 150f, 16f, 16f), ico_arrow);
			GUI.Label(Crypto.Rect2(180f, 150f, 128f, 14f), string.Empty + pet_hunger[currentpet] + "            " + Mathf.Min(5, pet_hunger[currentpet] + 1), "txt12_w");
			GUI.DrawTexture(Crypto.Rect2(214f, 168f, 16f, 16f), cost_icon);
			GUI.Label(Crypto.Rect2(214f, 168f, 64f, 16f), "20", "txt12_0");
			if (GUI.Button(Crypto.Rect2(170f, 190f, 64f, 32f), Language.intxt[language, 0], bt_yesno))
			{
				if (sound_UI != null)
				{
					script_soundUI.SoundOn(0);
				}
				if (Crypto.Property_change(-cost_feed, false))
				{
					coin -= cost_feed;
					pet_hunger[currentpet] = Mathf.Min(5, pet_hunger[currentpet] + 1);
					PlayerPrefsX.SetIntArray(SaveKeys.PetHunger, pet_hunger);
					warning_hungry = false;
					confirm = 0;
				}
				for (int petIndex = 0; petIndex < 2; petIndex++)
				{
					if (pet_hunger[petIndex] <= 0)
					{
						warning_hungry = true;
					}
				}
			}
			else if (GUI.Button(Crypto.Rect2(240f, 190f, 64f, 32f), Language.intxt[language, 3], bt_yesno))
			{
				if (sound_UI != null)
				{
					script_soundUI.SoundOn(1);
				}
				confirm = 0;
			}
			break;
		case 2:
			GUI.DrawTexture(Crypto.Rect2(112f, 100f, 256f, 128f), pop_blank2);
			GUI.Label(Crypto.Rect2(112f, 120f, 256f, 14f), Language.intxt[language, 270], "txt12_0");
			GUI.DrawTexture(Crypto.Rect2(144f, 150f, 192f, 16f), titlebase);
			GUI.DrawTexture(Crypto.Rect2(180f, 150f, 16f, 16f), ico_stamina);
			GUI.DrawTexture(Crypto.Rect2(236f, 150f, 16f, 16f), ico_arrow);
			GUI.Label(Crypto.Rect2(180f, 150f, 128f, 14f), string.Empty + pet_hunger[currentpet] + "            5", "txt12_w");
			GUI.DrawTexture(Crypto.Rect2(214f, 168f, 16f, 16f), cost_icon);
			GUI.Label(Crypto.Rect2(214f, 168f, 64f, 16f), string.Empty + (5 - pet_hunger[currentpet]) * 20, "txt12_0");
			if (GUI.Button(Crypto.Rect2(170f, 190f, 64f, 32f), Language.intxt[language, 0], bt_yesno))
			{
				if (sound_UI != null)
				{
					script_soundUI.SoundOn(0);
				}
				if (Crypto.Property_change(-cost_feed * (5 - pet_hunger[currentpet]), false))
				{
					coin -= cost_feed * (5 - pet_hunger[currentpet]);
					pet_hunger[currentpet] = 5;
					PlayerPrefsX.SetIntArray(SaveKeys.PetHunger, pet_hunger);
					confirm = 0;
				}
			}
			else if (GUI.Button(Crypto.Rect2(240f, 190f, 64f, 32f), Language.intxt[language, 3], bt_yesno))
			{
				if (sound_UI != null)
				{
					script_soundUI.SoundOn(1);
				}
				confirm = 0;
			}
			break;
		case 3:
			GUI.DrawTexture(Crypto.Rect2(112f, 100f, 256f, 128f), pop_blank2);
			GUI.Label(Crypto.Rect2(112f, 110f, 256f, 16f), Language.intxt[language, 271], "txt12_0");
			GUI.Label(Crypto.Rect2(128f, 132f, 224f, 16f), Language.intxt[language, ps[currentpet, 2]._info], "txt12_0");
			GUI.DrawTexture(Crypto.Rect2(144f, 156f, 192f, 16f), titlebase);
			GUI.DrawTexture(Crypto.Rect2(260f, 156f, 16f, 16f), ico_arrow);
			GUI.Label(Crypto.Rect2(160f, 156f, 80f, 14f), Language.intxt[language, ps[currentpet, 3]._info], "txt12_w");
			GUI.Label(Crypto.Rect2(204f, 156f, 128f, 14f), string.Empty + ps[currentpet, pet_passiveskill[currentpet]]._passive + "            " + ps[currentpet, pet_passiveskill[currentpet] + 1]._passive, "txt12_w");
			GUI.DrawTexture(Crypto.Rect2(214f, 174f, 16f, 16f), jade_icon);
			GUI.Label(Crypto.Rect2(214f, 174f, 64f, 16f), "2", "txt12_0");
			GUI.Label(Crypto.Rect2(240f, 174f, 128f, 16f), Language.intxt[language, 350], "txt12_b");
			if (GUI.Button(Crypto.Rect2(170f, 190f, 64f, 32f), Language.intxt[language, 0], bt_yesno))
			{
				if (jade >= ps[currentpet, pet_passiveskill[currentpet]]._price)
				{
					if (Crypto.Property_change(-ps[currentpet, pet_passiveskill[currentpet]]._price, true))
					{
						if (sound_UI != null)
						{
							script_soundUI.SoundOn(0);
						}
						jade -= ps[currentpet, pet_passiveskill[currentpet]]._price;
						pet_passiveskill[currentpet]++;
						PlayerPrefsX.SetIntArray(SaveKeys.PetPassiveSkillLevels, pet_passiveskill);
						PurchaseLog.LogOn(Language.intxt[language, 234] + " (2)\t" + Language.intxt[language, 231]);
					}
					confirm = 0;
				}
				else
				{
					confirm = 6;
					Delay(1f);
				}
			}
			else if (GUI.Button(Crypto.Rect2(240f, 190f, 64f, 32f), Language.intxt[language, 3], bt_yesno))
			{
				if (sound_UI != null)
				{
					script_soundUI.SoundOn(1);
				}
				confirm = 0;
			}
			break;
		case 4:
			GUI.DrawTexture(Crypto.Rect2(112f, 100f, 256f, 128f), pop_blank2);
			GUI.Label(Crypto.Rect2(112f, 110f, 256f, 16f), Language.intxt[language, 272], "txt12_0");
			GUI.DrawTexture(Crypto.Rect2(144f, 132f, 192f, 16f), titlebase);
			GUI.DrawTexture(Crypto.Rect2(144f, 152f, 192f, 16f), titlebase);
			GUI.DrawTexture(Crypto.Rect2(260f, 132f, 16f, 16f), ico_arrow);
			GUI.DrawTexture(Crypto.Rect2(260f, 152f, 16f, 16f), ico_arrow);
			GUI.Label(Crypto.Rect2(152f, 132f, 80f, 14f), Language.intxt[language, 274], "txt12_w");
			GUI.Label(Crypto.Rect2(152f, 152f, 80f, 14f), Language.intxt[language, 273], "txt12_w");
			GUI.Label(Crypto.Rect2(204f, 132f, 128f, 14f), string.Empty + ps[currentpet, pet_activeskill[currentpet]]._attackpoint + "            " + ps[currentpet, pet_activeskill[currentpet] + 1]._attackpoint, "txt12_w");
			GUI.Label(Crypto.Rect2(204f, 152f, 128f, 14f), string.Empty + ps[currentpet, pet_activeskill[currentpet]]._duration + "            " + ps[currentpet, pet_activeskill[currentpet] + 1]._duration, "txt12_w");
			GUI.DrawTexture(Crypto.Rect2(214f, 170f, 16f, 16f), jade_icon);
			GUI.Label(Crypto.Rect2(214f, 170f, 64f, 16f), "2", "txt12_0");
			GUI.Label(Crypto.Rect2(240f, 170f, 128f, 16f), Language.intxt[language, 350], "txt12_b");
			if (GUI.Button(Crypto.Rect2(170f, 190f, 64f, 32f), Language.intxt[language, 0], bt_yesno))
			{
				if (jade >= ps[currentpet, pet_activeskill[currentpet]]._price)
				{
					if (Crypto.Property_change(-ps[currentpet, pet_activeskill[currentpet]]._price, true))
					{
						if (sound_UI != null)
						{
							script_soundUI.SoundOn(0);
						}
						jade -= ps[currentpet, pet_activeskill[currentpet]]._price;
						pet_activeskill[currentpet]++;
						PlayerPrefsX.SetIntArray(SaveKeys.PetActiveSkillLevels, pet_activeskill);
						PurchaseLog.LogOn(Language.intxt[language, 234] + " (2)\t" + Language.intxt[language, 232]);
					}
					confirm = 0;
				}
				else
				{
					confirm = 6;
					Delay(1f);
				}
			}
			else if (GUI.Button(Crypto.Rect2(240f, 190f, 64f, 32f), Language.intxt[language, 3], bt_yesno))
			{
				if (sound_UI != null)
				{
					script_soundUI.SoundOn(1);
				}
				confirm = 0;
			}
			break;
		case 5:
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
			break;
		case 6:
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
			break;
		case 7:
			GUI.DrawTexture(Crypto.Rect2(112f, 110f, 256f, 64f), pop_blank);
			GUI.Label(Crypto.Rect2(112f, 110f, 256f, 64f), Language.intxt[language, 267], "txt12_0");
			if (f_delay == 0f)
			{
				confirm = 0;
			}
			break;
		case 10:
			GUI.DrawTexture(Crypto.Rect2(112f, 100f, 256f, 128f), pop_blank2);
			GUI.Box(Crypto.Rect2(176f, 116f, 128f, 22f), Language.intxt[language, 265]);
			GUI.Label(Crypto.Rect2(128f, 130f, 224f, 42f), Language.intxt[language, 279], "txt12_0");
			GUI.Label(Crypto.Rect2(128f, 156f, 224f, 42f), Language.intxt[language, 280], "txt12_0");
			if (GUI.Button(Crypto.Rect2(286f, 188f, 64f, 32f), Language.intxt[language, 3], bt_yesno))
			{
				if (sound_UI != null)
				{
					script_soundUI.SoundOn(1);
				}
				confirm = 0;
			}
			break;
		case 8:
		case 9:
			break;
		}
	}
}
