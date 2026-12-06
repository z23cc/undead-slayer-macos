using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 关卡结算界面控制器：解析通关结果与三星任务评定、播放奖励面板与星级动画、
/// 滚动累计金币与英雄经验升级，并在开箱结束后提供返回地图、重玩、铁匠铺、技能与训练跳转入口。
/// </summary>
public class UI_result : MonoBehaviour
{
	private float show_delay;

	private bool openbox;

	private bool getpoint = true;

	private bool startexpgain;

	public int isclear;

	private int clear_grade;

	private int cur_stage_index;

	public int max_stage_index;

	private int coin;

	private int dropcoin;

	private int jade;

	private int dropjade;

	private int getcoin;

	private int getexp;

	private int chalv;

	private int chaexp;

	private int language;

	private float getcoin_f;

	private float getexp_f;

	private bool gonext;

	private bool starmove;

	public GUISkin basicSkin;

	public Texture2D bg_asset;

	public Texture2D gauge_exp;

	public Texture2D bg_list;

	public Texture2D bg_gauge;

	public Texture2D icon_coin;

	public Texture2D icon_jade;

	public Texture2D star_big;

	public Texture2D bg_speech2;

	public Texture2D[] img_bts = new Texture2D[5];

	public Texture2D[] icon_mission = new Texture2D[3];

	public GUIStyle bt_empty;

	public Transform pt_star;

	public Transform inven_weapon;

	private float[] icon_size = new float[3] { 300f, 300f, 300f };

	private float posX = 1000f;

	private GameObject cashshop;

	private bool movefinish;

	private bool b_getgem;

	private int changelevel;

	private short icon_pluspos;

	private int cur_stage_kind;

	private bool b_openshop;

	private short[] mission_archive_current = new short[3];

	private short[] mission_archive_already = new short[3];

	private bool[] efon = new bool[3];

	private int[] curtraining = new int[6];

	private bool trainmax;

	public AudioClip bgm_victory;

	public AudioClip bgm_defeat;

	private int cur_difficulty;

	private int previousRawGrade;

	private int mergedGradeCode;

	private int newlyEarnedStars;

	private bool isBossRushResult;

	private string milestoneSummaryText = string.Empty;

	private CombatEnhancements.RunStats runStats;

	private static Texture2D highlightsPixelTex;

	private GUIStyle highlightsTitleStyle;

	private GUIStyle highlightsRowStyle;

	private GUIStyle highlightsBoonStyle;

	/// <summary>
	/// 解码本场通关结果与三星任务标记，与历史通关评定合并写回存档，并按关卡类型清理不适用的宠物展示对象。
	/// </summary>
	private void Awake()
	{
		// stage_clear 编码规则：千位以上为结果/奖励类型（-1=封印之洞无尽模式，0=战败，>0=胜利礼盒类型），后三位为 3 项任务达成标记
		int stageClearCode = Crypto.Load_int_key("stage_clear");
		cur_difficulty = Crypto.Load_int_key(SaveKeys.CurrentDifficulty);
		isclear = (short)(stageClearCode / 1000);
		clear_grade = stageClearCode % 1000;
		for (int i = 0; i < 3; i++)
		{
			mission_archive_current[i] = (short)(clear_grade % 10);
			clear_grade /= 10;
		}
		int[] stageClearGrades = PlayerPrefsX.GetIntArray(SaveKeys.StageClearGrades);
		cur_stage_index = Crypto.Load_int_key("cur_stage_index");
		cur_stage_kind = Crypto.Load_int_key("cur_stage_kind");
		max_stage_index = Crypto.Load_int_key(SaveKeys.MaxStageIndex);
		int previousGradeCode = 0;
		isBossRushResult = EndgameModes.BossRushActive || EndgameModes.BossRushVictoryPending;
		if (isBossRushResult)
		{
			Object.Destroy(GameObject.Find("pet_horse_UI"));
			Object.Destroy(GameObject.Find("pet_eagle_UI"));
		}
		else if (cur_stage_kind > 5)
		{
			// 特殊关卡类型（>5）不展示宠物，也不计入普通关卡三星评定
			Object.Destroy(GameObject.Find("pet_horse_UI"));
			Object.Destroy(GameObject.Find("pet_eagle_UI"));
		}
		else
		{
			// 第 6 关（索引 5）前尚未解锁老鹰宠物，移除对应展示模型
			if (max_stage_index < 5)
			{
				Object.Destroy(GameObject.Find("pet_eagle_UI"));
			}
			previousGradeCode = stageClearGrades[cur_stage_index];
			previousRawGrade = previousGradeCode;
			for (int j = 0; j < 3; j++)
			{
				mission_archive_already[j] = (short)(previousGradeCode % 10);
				previousGradeCode /= 10;
			}
			// 将历史评定与本次评定按个/十/百位合并（111 表示三星完美通关）
			mergedGradeCode = 0;
			newlyEarnedStars = 0;
			for (int s = 0; s < 3; s++)
			{
				if (mission_archive_current[s] > 0 && mission_archive_already[s] == 0)
				{
					newlyEarnedStars++;
				}
			}
			if (mission_archive_already[2] + mission_archive_current[2] > 0)
			{
				mergedGradeCode += 100;
			}
			if (mission_archive_already[1] + mission_archive_current[1] > 0)
			{
				mergedGradeCode += 10;
			}
			if (mission_archive_already[0] + mission_archive_current[0] > 0)
			{
				mergedGradeCode++;
			}
			stageClearGrades[cur_stage_index] = mergedGradeCode;
			PlayerPrefsX.SetIntArray(SaveKeys.StageClearGrades, stageClearGrades);
		}
		Time.timeScale = 1f;
	}

	/// <summary>
	/// 界面激活时刷新持有金币与曲玉数，并启用武器背包界面。
	/// </summary>
	private void OnEnable()
	{
		coin = Crypto.Load_int_key(SaveKeys.Coin);
		jade = Crypto.Load_int_key(SaveKeys.Jade);
		inven_weapon.gameObject.GetComponent<Inventory_Weapon>().EnableGUI();
	}

	/// <summary>
	/// 初始化音频与战利品差值，检测新技能/训练提示状态，并依据胜负与关卡难度计算过关金币与经验奖励。
	/// </summary>
	private void Start()
	{
		language = PlayerPrefs.GetInt("language");
		runStats = CombatEnhancements.LastRunStats;
		base.GetComponent<AudioSource>().volume = PlayerPrefs.GetFloat("vol_bgm");
		AudioListener.volume = PlayerPrefs.GetFloat("vol_master");
		dropcoin = Crypto.Load_int_key("dropcoin");
		dropjade = Crypto.Load_int_key("dropjade");
		// 先扣除本场战利品，待金币滚字结算完成后再统一加回展示
		coin -= dropcoin;
		jade -= dropjade;
		chalv = Crypto.Load_int_key(SaveKeys.HeroLevel);
		chaexp = Crypto.Load_int_key(SaveKeys.HeroExp);
		getexp_f = chaexp;
		// 19 级前逢奇数级解锁新技能，校验战斗中记录的升级标记
		if (chalv < 19)
		{
			changelevel = Crypto.Load_int_key("changelevel");
			if (changelevel == 1 && chalv % 2 == 1)
			{
				changelevel = 1;
			}
			else
			{
				changelevel = 0;
			}
		}
		Crypto.Save_int_key("changelevel", 0);
		if (isclear == -1)
		{
			// 封印之洞无尽模式结算，不发放普通关卡胜负奖励
			int caveScore = Crypto.Load_int_key("score_cave");
			changelevel = 0;
			return;
		}
		if (isclear == 0)
		{
			if (isBossRushResult)
			{
				EndgameModes.CancelBossRush();
			}
			// 战败结算：播放失败音乐并检查 6 项训练是否已全部达到 10 级满级
			getcoin = 0;
			getexp = 0;
			base.GetComponent<AudioSource>().clip = bgm_defeat;
			base.GetComponent<AudioSource>().Play();
			curtraining = PlayerPrefsX.GetIntArray(SaveKeys.TrainingLevels);
			int maxedTrainingCount = 0;
			for (int i = 0; i < 6 && curtraining[i] >= 10; i++)
			{
				maxedTrainingCount++;
			}
			if (maxedTrainingCount == 6)
			{
				trainmax = true;
			}
			return;
		}
		// 名将连战胜利专属结算
		if (isBossRushResult && EndgameModes.BossRushVictoryPending)
		{
			getcoin = EndgameModes.BossRushLastRewardCoin;
			getexp = EndgameModes.BossRushWasShura ? 1200 : 800;
			int rushJade = EndgameModes.BossRushLastRewardJade;
			int rushGems = EndgameModes.BossRushLastRewardGems;
			if (rushJade > 0)
			{
				Crypto.Property_change(rushJade, true);
				dropjade += rushJade;
			}
			if (rushGems > 0)
			{
				SinglePlayerBalance.GrantUpgradeGems(4, rushGems);
				b_getgem = true;
			}
			string timeStr = EndgameModes.FormatTime(EndgameModes.BossRushLastClearSeconds);
			string recTag = EndgameModes.BossRushNewRecordPending ? ((language == 1) ? " [新纪录!]" : " [NEW BEST!]") : string.Empty;
			milestoneSummaryText = (language == 1)
				? ("名将连战制霸  " + timeStr + recTag + "  +" + rushJade + "曲玉 +" + rushGems + "高阶石")
				: ("Boss Rush Clear " + timeStr + recTag + "  +" + rushJade + "J +" + rushGems + "Gem");
			EndgameModes.ConsumeBossRushResult();
			base.GetComponent<AudioSource>().clip = bgm_victory;
			base.GetComponent<AudioSource>().Play();
			return;
		}
		if (isBossRushResult)
		{
			EndgameModes.ConsumeBossRushResult();
		}
		// 胜利结算：按难度倍率（普通 1.0x / 困难 1.1x / 地狱 1.5x）叠加修罗倍率计算过关金币与经验
		float difficultyCoinMultiplier = 1f;
		switch (cur_difficulty)
		{
		case 0:
			difficultyCoinMultiplier = 1f;
			break;
		case 1:
			difficultyCoinMultiplier = 1.1f;
			break;
		case 2:
			difficultyCoinMultiplier = 1.5f;
			break;
		}
		getcoin = (int)((float)(cur_stage_index * 2 + 100) * difficultyCoinMultiplier * EndgameModes.RewardCoinMultiplier);
		getexp = (cur_stage_index + 5) * 20;
		if (cur_stage_kind <= 5)
		{
			int playKind = Crypto.Load_int_key("play_kind");
			int bonusJade;
			int bonusGemTier;
			int bonusGemCount;
			SinglePlayerBalance.ComputeStageClearMilestones(
				cur_stage_index,
				playKind,
				previousRawGrade,
				mergedGradeCode,
				newlyEarnedStars,
				EndgameModes.ShuraEnabled,
				out bonusJade,
				out bonusGemTier,
				out bonusGemCount
			);
			if (bonusJade > 0)
			{
				Crypto.Property_change(bonusJade, true);
				dropjade += bonusJade;
			}
			if (bonusGemCount > 0)
			{
				SinglePlayerBalance.GrantUpgradeGems(bonusGemTier, bonusGemCount);
				b_getgem = true;
			}
			if (bonusJade > 0 || bonusGemCount > 0)
			{
				if (language == 1)
				{
					milestoneSummaryText = (EndgameModes.ShuraEnabled ? "修罗/单机奖励：" : "单机里程碑奖励：")
						+ ((bonusJade > 0) ? ("+" + bonusJade + "曲玉 ") : string.Empty)
						+ ((bonusGemCount > 0) ? ("+" + bonusGemCount + "强化石(T" + (bonusGemTier + 1) + ")") : string.Empty);
				}
				else
				{
					milestoneSummaryText = (EndgameModes.ShuraEnabled ? "Shura/SP Bonus: " : "Milestone Bonus: ")
						+ ((bonusJade > 0) ? ("+" + bonusJade + " Jade ") : string.Empty)
						+ ((bonusGemCount > 0) ? ("+" + bonusGemCount + " Gem T" + (bonusGemTier + 1)) : string.Empty);
				}
			}
		}
		base.GetComponent<AudioSource>().clip = bgm_victory;
		base.GetComponent<AudioSource>().Play();
		if (max_stage_index != cur_stage_index)
		{
		}
	}

	/// <summary>
	/// 显示底部后续跳转按钮（由开箱/结算流程回调）。
	/// </summary>
	public void GoNext()
	{
		gonext = true;
	}

	/// <summary>
	/// 同步界面显示的曲玉余额（供商城界面回调）。
	/// </summary>
	public void AmountJade(int _jade)
	{
		jade = _jade;
	}

	/// <summary>
	/// 同步界面显示的金币余额（供商城界面回调）。
	/// </summary>
	public void AmountCoin(int _coin)
	{
		coin = _coin;
	}

	/// <summary>
	/// 标记本场礼盒开出强化石/宝石，用于展示铁匠铺跳转入口。
	/// </summary>
	public void GetGem()
	{
		b_getgem = true;
	}

	/// <summary>
	/// 驱动奖励面板滑入、三星图标逐个弹入特效、延迟 3 秒开箱以及金币/经验滚字与升级保存。
	/// </summary>
	private void Update()
	{
		if (!movefinish)
		{
			posX = Mathf.MoveTowards(posX, 270f, Time.deltaTime * 1200f);
			if (posX == 270f && isclear > 0)
			{
				// 面板到位后依次播放 3 颗任务星从大缩小的入场动画及达成粒子特效
				icon_size[0] = Mathf.MoveTowards(icon_size[0], 0f, Time.deltaTime * 800f);
				if (icon_size[0] == 0f)
				{
					if (!efon[0])
					{
						if (mission_archive_current[0] > 0)
						{
							Object.Instantiate(pt_star, new Vector3(-0.44f, 0.55f, 0.1f), Quaternion.identity);
						}
						icon_size[0] = 80f;
						efon[0] = true;
					}
					icon_size[1] = Mathf.MoveTowards(icon_size[1], 0f, Time.deltaTime * 800f);
					if (icon_size[1] == 0f)
					{
						if (!efon[1])
						{
							if (mission_archive_current[1] > 0)
							{
								Object.Instantiate(pt_star, new Vector3(-0.74f, 0.55f, 0.1f), Quaternion.identity);
							}
							icon_size[1] = 80f;
							efon[1] = true;
						}
						icon_size[2] = Mathf.MoveTowards(icon_size[2], 0f, Time.deltaTime * 800f);
						if (icon_size[2] == 0f)
						{
							if (!efon[2])
							{
								if (mission_archive_current[2] > 0)
								{
									Object.Instantiate(pt_star, new Vector3(-1.04f, 0.55f, 0.1f), Quaternion.identity);
								}
								icon_size[2] = 80f;
								efon[2] = true;
							}
							else
							{
								movefinish = true;
							}
						}
					}
				}
				starmove = true;
			}
		}
		if (!openbox)
		{
			// 延迟 3 秒后：胜利播放主角开宝箱动画，失败或无尽模式直接展示导航按钮
			if (isclear > 0)
			{
				if (show_delay > 3f)
				{
					GameObject.Find("cha_ui").GetComponent<Cha_Costume>().OpenGiftBox();
					openbox = true;
				}
				else
				{
					show_delay += Time.deltaTime;
				}
			}
			else if (show_delay > 3f)
			{
				GoNext();
				openbox = true;
			}
			else
			{
				show_delay += Time.deltaTime;
			}
		}
		if (DesktopPlatform.IsDesktop && gonext)
		{
			if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.JoystickButton0) || Input.GetKeyDown(KeyCode.JoystickButton1))
			{
				SceneManager.LoadScene("Map");
				return;
			}
			if (isclear == 0 && (Input.GetKeyDown(KeyCode.R) || Input.GetKeyDown(KeyCode.JoystickButton2)))
			{
				if (isBossRushResult)
				{
					EndgameModes.StartBossRush();
				}
				SceneManager.LoadScene("Stage");
				return;
			}
		}
		if (getpoint)
		{
			// 阶段一：过关金币滚动累加，完成后统一入账并转入经验结算
			getcoin_f += Time.deltaTime * 50f;
			if (getcoin_f >= (float)getcoin)
			{
				getcoin_f = getcoin;
				startexpgain = true;
				getpoint = false;
				coin += getcoin + dropcoin;
				jade += dropjade;
				Crypto.Property_change(getcoin + dropcoin, false);
			}
		}
		else
		{
			// 阶段二：经验条滚动与英雄升级（199 级封顶，每级需求经验 = chalv * 100）
			if (!startexpgain)
			{
				return;
			}
			if (chalv >= 199)
			{
				startexpgain = false;
				chaexp = 0;
				getexp_f = 0f;
				getexp = 0;
				Crypto.Save_int_key(SaveKeys.HeroExp, 0);
				return;
			}
			getexp_f += Time.deltaTime * (float)(cur_stage_index * 20 + 50);
			if (getexp_f >= (float)(getexp + chaexp))
			{
				getexp_f = (float)getexp + (float)chaexp;
				startexpgain = false;
				Crypto.Save_int_key(SaveKeys.HeroExp, (int)getexp_f);
			}
			else if (getexp_f >= (float)(chalv * 100))
			{
				getexp_f = 0f;
				getexp -= chalv * 100;
				chalv++;
				Crypto.Save_int_key(SaveKeys.HeroLevel, chalv);
				if (chalv >= 19)
				{
					changelevel = 0;
				}
				else if (changelevel == 0 && chalv % 2 == 1)
				{
					changelevel = 1;
				}
			}
		}
	}

	/// <summary>
	/// 打开内购商城弹窗并传入商品分类编号。
	/// </summary>
	public void CashShopOn(int _kind)
	{
		Crypto.Save_int_key("cashshopkind", _kind);
		if (cashshop == null)
		{
			cashshop = Resources.Load("CashShop") as GameObject;
		}
		Object.Instantiate(cashshop.transform, Vector3.zero, Quaternion.identity);
	}

	/// <summary>
	/// 允许显示顶部金币/曲玉资产栏及内购商城入口。
	/// </summary>
	public void OpenShop()
	{
		b_openshop = true;
	}

	/// <summary>
	/// 绘制关卡编号、资产栏、过关奖励与战利品面板、经验条、三星任务动画以及底部场景跳转按钮。
	/// </summary>
	private void OnGUI()
	{
		GUI.matrix = ScreenAdapter.GuiMatrix;
		GUI.skin = basicSkin;
		if (isBossRushResult)
		{
			GUI.Box(Crypto.Rect2(360f, 4f, 112f, 20f), (language == 1) ? "名将连战" : "Boss Rush");
		}
		else if (cur_stage_kind <= 5)
		{
			GUI.Box(Crypto.Rect2(380f, 4f, 80f, 20f), Language.intxt[language, 64] + " " + (cur_stage_index + 1));
		}
		if (!string.IsNullOrEmpty(milestoneSummaryText))
		{
			GUI.Box(Crypto.Rect2(10f, 294f, 304f, 22f), milestoneSummaryText);
		}
		DrawBattleHighlightsCard();
		if (b_openshop)
		{
			GUI.DrawTexture(Crypto.Rect2(112f, 0f, 256f, 32f), bg_asset);
			GUI.Label(Crypto.Rect2(146f, 6f, 80f, 14f), string.Empty + coin, "txt12_w");
			GUI.Label(Crypto.Rect2(280f, 6f, 64f, 14f), string.Empty + jade, "txt12_w");
			if (GUI.Button(Crypto.Rect2(114f, 0f, 252f, 28f), string.Empty, bt_empty))
			{
				CashShopOn(1);
			}
		}
		if (isclear > -1)
		{
			GUI.DrawTexture(Crypto.Rect2(posX, 44f, 180f, 190f), bg_list);
			GUI.DrawTexture(Crypto.Rect2(posX + 26f, 137f, 16f, 16f), icon_coin);
			GUI.Label(Crypto.Rect2(posX + 76f, 138f, 124f, 14f), string.Empty + (int)getcoin_f, "txt12_0");
			GUI.DrawTexture(Crypto.Rect2(posX + 55f, 118f, 114f, 14f), bg_gauge);
			GUI.Label(Crypto.Rect2(posX + 4f, 118f, 50f, 16f), "      " + chalv, "txt14_w");
			GUI.DrawTexture(Crypto.Rect2(posX + 57f, 120f, getexp_f * 112f / (float)(chalv * 100), 10f), gauge_exp);
			GUI.Label(Crypto.Rect2(posX, 98f, 180f, 16f), Language.intxt[language, 262], "txt14_w");
			GUI.Label(Crypto.Rect2(posX, 167f, 180f, 16f), Language.intxt[language, 263], "txt14_w");
			GUI.DrawTexture(Crypto.Rect2(posX + 26f, 186f, 16f, 16f), icon_coin);
			GUI.DrawTexture(Crypto.Rect2(posX + 26f, 206f, 16f, 16f), icon_jade);
			GUI.Label(Crypto.Rect2(posX + 76f, 187f, 124f, 14f), string.Empty + dropcoin, "txt12_0");
			GUI.Label(Crypto.Rect2(posX + 76f, 207f, 124f, 14f), string.Empty + dropjade, "txt12_0");
			for (int i = 0; i < 3; i++)
			{
				if (mission_archive_already[i] > 0)
				{
					GUI.DrawTexture(Crypto.Rect2(277 + 50 * i, 34f, 64f, 64f), star_big);
				}
			}
			if (starmove)
			{
				for (int j = 0; j < 3; j++)
				{
					if (mission_archive_current[j] > 0)
					{
						if (!efon[j])
						{
							GUI.DrawTexture(Crypto.Rect2((float)(277 + 50 * j) - icon_size[j] * 3f, 34f, icon_size[j] + 64f, icon_size[j] + 64f), star_big);
						}
						else
						{
							GUI.DrawTexture(Crypto.Rect2((float)(277 + 50 * j) - icon_size[j] * 0.5f, 34f - icon_size[j] * 0.5f, icon_size[j] + 64f, icon_size[j] + 64f), star_big);
						}
					}
					GUI.DrawTexture(Crypto.Rect2(293 + 50 * j, 50f, 32f, 32f), icon_mission[j]);
				}
			}
		}
		if (!gonext)
		{
			return;
		}
		GUI.DrawTexture(Crypto.Rect2(400f, 250f, 64f, 64f), img_bts[0]);
		if (GUI.Button(Crypto.Rect2(400f, 250f, 64f, 64f), Language.intxt[language, 202], bt_empty))
		{
			SceneManager.LoadScene("Map");
		}
		if (isclear == 0)
		{
			// 战败时显示“重新挑战”按钮，并将左侧提示按钮左移 76 逻辑像素
			icon_pluspos = 76;
			GUI.DrawTexture(Crypto.Rect2(324f, 250f, 64f, 64f), img_bts[1]);
			if (GUI.Button(Crypto.Rect2(324f, 250f, 64f, 64f), Language.intxt[language, 201], bt_empty))
			{
				if (isBossRushResult)
				{
					EndgameModes.StartBossRush();
				}
				SceneManager.LoadScene("Stage");
			}
		}
		else if ((isclear == 2 || b_getgem) && max_stage_index >= 3)
		{
			// 解锁铁匠铺（第 4 关起）且本场获得强化石或特定奖励时，显示“铁匠铺”快捷入口
			icon_pluspos = 76;
			GUI.DrawTexture(Crypto.Rect2(324f, 250f, 64f, 64f), img_bts[3]);
			if (GUI.Button(Crypto.Rect2(324f, 250f, 64f, 64f), Language.intxt[language, 398], bt_empty))
			{
				SceneManager.LoadScene("Forge");
			}
		}
		if (changelevel == 1)
		{
			// 升级解锁新技能时，显示“技能”按钮及引导气泡
			GUI.DrawTexture(Crypto.Rect2(324 - icon_pluspos, 250f, 64f, 64f), img_bts[2]);
			if (GUI.Button(Crypto.Rect2(324 - icon_pluspos, 250f, 64f, 64f), Language.intxt[language, 395], bt_empty))
			{
				SceneManager.LoadScene("Skill");
			}
			GUI.DrawTexture(Crypto.Rect2(198 - icon_pluspos, 256f, 128f, 64f), bg_speech2);
			GUI.Label(Crypto.Rect2(206 - icon_pluspos, 264f, 112f, 32f), Language.intxt[language, 261], "txt12_0");
		}
		else if (isclear == 0 && max_stage_index >= 3 && !trainmax)
		{
			// 战败且训练尚未全满时，显示“训练”按钮及引导气泡
			GUI.DrawTexture(Crypto.Rect2(324 - icon_pluspos, 250f, 64f, 64f), img_bts[4]);
			if (GUI.Button(Crypto.Rect2(324 - icon_pluspos, 250f, 64f, 64f), Language.intxt[language, 397], bt_empty))
			{
				SceneManager.LoadScene("Status");
			}
			GUI.DrawTexture(Crypto.Rect2(198 - icon_pluspos, 256f, 128f, 64f), bg_speech2);
			GUI.Label(Crypto.Rect2(206 - icon_pluspos, 264f, 112f, 32f), Language.intxt[language, 301], "txt12_0");
		}
	}

	private static string FormatCompactDamage(int dmg)
	{
		if (dmg >= 1000000)
		{
			return (dmg / 1000000f).ToString("F2") + "M";
		}
		if (dmg >= 10000)
		{
			return (dmg / 1000f).ToString("F1") + "K";
		}
		return dmg.ToString();
	}

	private void DrawBattleHighlightsCard()
	{
		if (!runStats.hasData)
		{
			return;
		}
		if (highlightsPixelTex == null)
		{
			highlightsPixelTex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
			highlightsPixelTex.SetPixel(0, 0, Color.white);
			highlightsPixelTex.Apply();
		}
		if (highlightsTitleStyle == null)
		{
			highlightsTitleStyle = new GUIStyle(GUI.skin.label);
			highlightsTitleStyle.alignment = TextAnchor.MiddleLeft;
			highlightsTitleStyle.fontSize = 18;
			highlightsTitleStyle.fontStyle = FontStyle.Bold;
			highlightsTitleStyle.normal.textColor = new Color(1f, 0.88f, 0.42f, 1f);
		}
		if (highlightsRowStyle == null)
		{
			highlightsRowStyle = new GUIStyle(GUI.skin.label);
			highlightsRowStyle.alignment = TextAnchor.MiddleLeft;
			highlightsRowStyle.fontSize = 15;
			highlightsRowStyle.normal.textColor = new Color(0.94f, 0.96f, 1f, 0.96f);
		}
		if (highlightsBoonStyle == null)
		{
			highlightsBoonStyle = new GUIStyle(GUI.skin.label);
			highlightsBoonStyle.alignment = TextAnchor.UpperLeft;
			highlightsBoonStyle.fontSize = 14;
			highlightsBoonStyle.wordWrap = true;
			highlightsBoonStyle.normal.textColor = new Color(0.76f, 0.92f, 1f, 0.95f);
		}

		bool hasBoons = runStats.boonStacks > 0;
		float cardH = hasBoons ? 132f : 102f;
		Rect cardRect = Crypto.Rect2(8f, 36f, 166f, cardH);

		Color prev = GUI.color;
		GUI.color = new Color(0.05f, 0.06f, 0.10f, 0.78f);
		GUI.DrawTexture(cardRect, highlightsPixelTex);
		GUI.color = new Color(1f, 0.80f, 0.28f, 0.90f);
		GUI.DrawTexture(new Rect(cardRect.x, cardRect.y, cardRect.width, 3f), highlightsPixelTex);
		GUI.color = new Color(1f, 0.82f, 0.36f, 0.30f);
		GUI.DrawTexture(new Rect(cardRect.x, cardRect.y + cardRect.height - 2f, cardRect.width, 2f), highlightsPixelTex);
		GUI.color = Color.white;

		string rank = CombatEnhancements.GetComboRank(runStats.maxCombo);
		string rankTag = string.IsNullOrEmpty(rank) ? string.Empty : (" [" + rank + "]");
		string title = (language == 1) ? "本局高光战报" : "Battle Highlights";
		string line1 = (language == 1)
			? ("最高连击 " + runStats.maxCombo + rankTag + "  斩敌 " + runStats.enemiesDefeated)
			: ("Max Combo " + runStats.maxCombo + rankTag + "  KOs " + runStats.enemiesDefeated);
		string line2 = (language == 1)
			? ("极限闪避 " + runStats.perfectDodges + "  援护反击 " + runStats.assistCounters)
			: ("Perfect Dodge " + runStats.perfectDodges + "  Assist " + runStats.assistCounters);
		string line3 = (language == 1)
			? ("Boss破防 " + runStats.bossBreaks + "  切刃换武 " + runStats.weaponSwaps)
			: ("Boss Break " + runStats.bossBreaks + "  Swaps " + runStats.weaponSwaps);
		string line4 = (language == 1)
			? ("总计伤害 " + FormatCompactDamage(runStats.totalDamage))
			: ("Total Damage " + FormatCompactDamage(runStats.totalDamage));

		GUI.Label(Crypto.Rect2(14f, 40f, 154f, 16f), title, highlightsTitleStyle);
		GUI.Label(Crypto.Rect2(14f, 58f, 154f, 15f), line1, highlightsRowStyle);
		GUI.Label(Crypto.Rect2(14f, 74f, 154f, 15f), line2, highlightsRowStyle);
		GUI.Label(Crypto.Rect2(14f, 90f, 154f, 15f), line3, highlightsRowStyle);
		GUI.Label(Crypto.Rect2(14f, 106f, 154f, 15f), line4, highlightsRowStyle);
		if (hasBoons)
		{
			string summary = (language == 1) ? runStats.boonSummaryZh : runStats.boonSummaryEn;
			string boonLine = (language == 1)
				? ("赐福(" + runStats.boonStacks + "): " + summary)
				: ("Boons(" + runStats.boonStacks + "): " + summary);
			GUI.Label(Crypto.Rect2(14f, 124f, 154f, 40f), boonLine, highlightsBoonStyle);
		}
		GUI.color = prev;
	}
}
