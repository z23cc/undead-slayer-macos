using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 战斗内 HUD 与关卡流程核心控制器。
/// 管理血量、体力(SP)、魂石(MP)、经验、蓄力与关卡进度等 UV 计量条，
/// 处理无尽模式波次、限时/三击挑战难度、副将切换、战果保存与战斗教学触发。
/// </summary>
public class UI_Ingame : MonoBehaviour, ILoadingFinishListener
{
	private int chamaxhp = 100;

	private int chahp = 100;

	private float chasp = 100f;

	private float chamaxsp = 100f;

	private float chaexp;

	private int chalv = 1;

	private int atk;

	private int def;

	private int hit;

	private int spr;

	private bool chargeon;

	private bool infinitymode;

	private bool returnmap;

	private int soul = 1;

	private float f_soul;

	private int jade;

	private int coin;

	private int dropcoin;

	private int dropjade;

	private float soulgain;

	public Transform pack;

	public Transform pt_levelup;

	public Transform num_level;

	public Transform ui_ingame_gui;

	private Transform txt_result;

	private Transform g_mp;

	private Transform g_hp;

	private Transform g_power;

	private TextMesh stage_num;

	private Transform getcoin_num;

	private int chaprevlv;

	private int damagecount;

	private float finishdelay;

	private float hp_length;

	private float sp_length;

	private float mp_length;

	private float exp_height;

	private float playtime;

	private bool general;

	private bool generaldead;

	private bool gauge_scalechange;

	private int cur_general = -1;

	public int cur_difficulty;

	private int play_kind;

	private float f_charge;

	private bool loadingfinish;

	private int enemykill;

	private int grappling;

	private int finalstage;

	private int exattack;

	private int max_stage_index;

	private int cur_stage_index;

	private int tutorial = -1;

	private int getcoin;

	private short killcount;

	private short rewardkind;

	private int totalkillcount;

	private short stage_progress;

	private Cha_Control script_cha;

	private MakeUI script_pack;

	private Spawn script_spawn;

	private UI_Ingame_GUI script_OnGUI;

	private Icon_Skill script_icon;

	private Gauge_UV gauge_hp;

	private Gauge_UV gauge_sp;

	private Gauge_UV gauge_mp;

	private Gauge_UV gauge_exp;

	private Gauge_UV gauge_power;

	private Gauge_UV gauge_stage;

	/// <summary>
	/// 应用切入后台时自动弹出暂停界面。
	/// </summary>
	private void OnApplicationPause()
	{
		if (script_OnGUI != null && !ui_ingame_gui.gameObject.activeSelf)
		{
			PauseOn();
		}
	}

	/// <summary>
	/// 初始化角色存档数据、场景模式（普通/限时/三击/无尽）及所有自定义 UV 计量条平面。
	/// </summary>
	private void Start()
	{
		tutorial = Crypto.Load_int_key("tutorial");
		max_stage_index = Crypto.Load_int_key(SaveKeys.MaxStageIndex);
		chalv = Crypto.Load_int_key(SaveKeys.HeroLevel);
		chaprevlv = chalv;
		chaexp = Crypto.Load_int_key(SaveKeys.HeroExp);
		script_OnGUI = ui_ingame_gui.GetComponent<UI_Ingame_GUI>();
		script_cha = GameObject.FindWithTag("Player").GetComponent<Cha_Control>();
		script_icon = GameObject.FindWithTag("icon_skill").GetComponent<Icon_Skill>();
		script_spawn = GameObject.FindWithTag("Respawn").GetComponent<Spawn>();
		script_pack = pack.GetComponent<MakeUI>();
		infinitymode = script_spawn.infinitymode;
		finalstage = script_spawn.finalstage;
		// 每次击杀敌人获得的魂石充能增量，随角色等级线性提升
		soulgain = (float)chalv * 0.003f + 0.05f;
		play_kind = Crypto.Load_int_key("play_kind");
		// 难度模式：0=普通，1=限时挑战，2=受击次数限制（3次失败）；名将连战固定常规血条模式
		cur_difficulty = EndgameModes.BossRushActive ? 0 : Crypto.Load_int_key(SaveKeys.CurrentDifficulty);
		if (infinitymode)
		{
			GameObject stageNumPrefab = Resources.Load("stagenum_cave") as GameObject;
			Transform stageNumTransform = (Transform)UnityEngine.Object.Instantiate(stageNumPrefab.transform, stageNumPrefab.transform.localPosition, Quaternion.identity);
			stage_num = stageNumTransform.GetComponent<TextMesh>();
			GameObject getCoinNumPrefab = Resources.Load("getcoin_num") as GameObject;
			getcoin_num = (Transform)UnityEngine.Object.Instantiate(getCoinNumPrefab.transform, getCoinNumPrefab.transform.localPosition, Quaternion.identity);
			cur_difficulty = 0;
		}
		else if (cur_difficulty == 1)
		{
			// 限时挑战时长：play_kind == 5 为 300 秒，其余关卡类型统一为 240 秒
			if (play_kind == 5)
			{
				playtime = 300f;
			}
			else if (play_kind == 6)
			{
				playtime = 240f;
			}
			else if (play_kind == 7)
			{
				playtime = 240f;
			}
			else
			{
				playtime = 240f;
			}
			script_pack.CreatCustomPlane(Vector2.one * 0.15f, 0f, new Vector3(0.2f, 2.9f, 2.1f), new Vector2(0.375f, 0.625f), new Vector2(0.4375f, 0.6875f), "icon_clock", null, 0f, 0);
			GameObject timerNumPrefab = Resources.Load("stagenum_cave") as GameObject;
			Transform timerNumTransform = (Transform)UnityEngine.Object.Instantiate(timerNumPrefab.transform, timerNumPrefab.transform.localPosition, Quaternion.identity);
			timerNumTransform.position -= new Vector3(0.04f, 0.02f, 0f);
			stage_num = timerNumTransform.GetComponent<TextMesh>();
			stage_num.characterSize = 0.03f;
			InvokeRepeating("CountDown", 0.1f, 1f);
		}
		jade = Crypto.Load_int_key(SaveKeys.Jade);
		coin = Crypto.Load_int_key(SaveKeys.Coin);
		f_soul = soul;
		cur_general = script_spawn.cur_general;
		chamaxsp = script_cha.maxsp;
		script_pack.CreatCustomPlane(new Vector2(0.25f, 0.25f), 0f, new Vector3(-1.35f, 2.85f, 2f), new Vector2(0.5f, 0.625f), new Vector2(0.625f, 0.75f), "bg_hp", null, 0f, 0);
		if (cur_difficulty != 2)
		{
			g_hp = script_pack.CreatCustomPlane(new Vector2(0.9f, 0.1f), 0f, new Vector3(-0.757f, 2.92f, 1.8f), new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5625f), "gauge_hp", "Gauge_UV", 0.2f, 0);
		}
		else
		{
			// 难度 2 使用 3 格受击图标代替常规连续血条
			g_hp = script_pack.CreatCustomPlane(new Vector2(0.4f, 0.12f), 0f, new Vector3(-0.9f, 2.94f, 1.8f), new Vector2(0f, 0.625f), new Vector2(0.1875f, 0.6875f), "gauge_hp", "Gauge_UV", 0f, 0);
		}
		g_power = script_pack.CreatCustomPlane(new Vector2(0.4f, 0.05f), 0f, new Vector3(0f, 2.4f, 2.1f), new Vector2(0.5f, 0.5f), new Vector2(1f, 0.5625f), "gauge_power", "Gauge_UV", 0f, 0);
		g_mp = script_pack.CreatCustomPlane(new Vector2(1.06f, 0.1f), 0f, new Vector3(-0.6775f, 2.78f, 1.8f), new Vector2(0f, 0.588f), new Vector2(0.5f, 0.625f), "gauge_mp", "Gauge_UV", 0f, 0);
		Transform spGaugeTransform = script_pack.CreatCustomPlane(new Vector2(1.06f, 0.05f), 0f, new Vector3(-0.6775f, 2.85f, 1.8f), new Vector2(0f, 0.47f), new Vector2(0.5f, 0.498f), "gauge_sp", "Gauge_UV", 0.12f, 0);
		Transform expGaugeTransform = script_pack.CreatCustomPlane(Vector2.one * 0.186f, 0f, new Vector3(-1.352f, 2.85f, 2.1f), new Vector2(0.875f, 0.75f), new Vector2(1f, 0.875f), "gauge_exp", "Gauge_UV", 0f, 0);
		if (play_kind <= 5)
		{
			script_pack.CreatCustomPlane(new Vector2(0.24f, 0.08f), 0f, new Vector3(0.63f, 2.91f, 2.1f), new Vector2(0.8125f, 0.6875f), new Vector2(1f, 0.75f), "stage", null, 0f, 0);
			Transform stageGaugeTransform = script_pack.CreatCustomPlane(new Vector2(0.5f, 0.12f), 0f, new Vector3(1f, 2.91f, 2.1f), new Vector2(0.25f, 0.6875f), new Vector2(0.5f, 0.75f), "cur_stage", "Gauge_UV", 0f, 0);
			gauge_stage = stageGaugeTransform.GetComponent<Gauge_UV>();
		}
		gauge_hp = g_hp.GetComponent<Gauge_UV>();
		gauge_mp = g_mp.GetComponent<Gauge_UV>();
		gauge_sp = spGaugeTransform.GetComponent<Gauge_UV>();
		gauge_exp = expGaugeTransform.GetComponent<Gauge_UV>();
		gauge_power = g_power.GetComponent<Gauge_UV>();
		g_mp.localScale = Vector3.zero;
		script_icon.SoulMeasure(soul);
		GameObject loadingOverlay = GameObject.Find("Loading_f");
		if (loadingOverlay == null)
		{
			LoadingFinish();
			Camera.main.transform.GetChild(0).gameObject.SetActive(true);
		}
		g_power.gameObject.SetActive(false);
	}

	/// <summary>
	/// 限时挑战模式下每秒更新“分 : 秒”格式的倒计时显示。
	/// </summary>
	private void CountDown()
	{
		int minutes = (int)(playtime / 60f);
		int seconds = (int)playtime % 60;
		string separator = " : ";
		if (seconds < 10)
		{
			separator = " : 0";
		}
		stage_num.text = minutes + separator + seconds;
	}

	/// <summary>
	/// 开局魂石加成效果（饰品“魂铁”将初始魂石设为 5 颗）。
	/// </summary>
	public void SoulStartplus()
	{
		soul = 5;
	}

	/// <summary>
	/// 极限援护切将（在极限闪避子弹时间窗口内按 Q）：免除 10 SP 消耗并立即触发破阵援护与 Boss 削韧。
	/// </summary>
	public bool CallGeneralAssistCounter()
	{
		if (cur_general < 0 || !script_cha.life || generaldead)
		{
			return false;
		}
		if (!general)
		{
			general = true;
			script_icon.SkillIcon_Move(true);
			script_icon.PetIcon_Move(true);
			script_icon.GeneralSkillFillbox(true);
		}
		else
		{
			general = false;
			script_icon.SkillIcon_Move(false);
			script_icon.PetIcon_Move(false);
			script_icon.GeneralSkillFillbox(false);
		}
		g_hp.localScale = -Vector3.one;
		gauge_scalechange = true;
		script_spawn.CallGeneral(general, chahp, chamaxhp);
		// 传 _dead = 2 跳过 10 SP 扣除同时保持正常进场动作
		script_cha.GeneralOnOff(general, 0);
		script_cha.Spcharge(10f);
		CombatEnhancements.NotifyAssistCounterTriggered();
		return true;
	}

	/// <summary>
	/// 切换主角与副将出战状态（消耗至少 10 SP），并同步移动技能/宠物图标与触发血条缩放动画。
	/// </summary>
	public bool CallGeneral(short _dead)
	{
		if (cur_general < 0)
		{
			return false;
		}
		if (!script_cha.life || generaldead)
		{
			return false;
		}
		if (chasp >= 10f)
		{
			if (!general)
			{
				general = true;
				script_icon.SkillIcon_Move(true);
				script_icon.PetIcon_Move(true);
				script_icon.GeneralSkillFillbox(true);
			}
			else
			{
				general = false;
				script_icon.SkillIcon_Move(false);
				script_icon.PetIcon_Move(false);
				script_icon.GeneralSkillFillbox(false);
			}
			g_hp.localScale = -Vector3.one;
			gauge_scalechange = true;
			script_spawn.CallGeneral(general, chahp, chamaxhp);
			script_cha.GeneralOnOff(general, _dead);
			return true;
		}
		return false;
	}

	/// <summary>
	/// 副将阵亡时强制切回主角界面并标记副将不可再用。
	/// </summary>
	public void GeneralDead()
	{
		general = false;
		generaldead = true;
		script_icon.SkillIcon_Move(false);
		script_icon.PetIcon_Move(false);
		script_icon.GeneralSkillFillbox(false);
		script_icon.GeneralDead();
	}

	/// <summary>
	/// 结算当前波次进度并持久化战斗统计：_count == -1 为失败，>= finalstage 为通关，其余进入下一波。
	/// </summary>
	public void WaveSet(int _count)
	{
		enemykill = script_spawn.enemykill;
		grappling = script_spawn.grappling;
		exattack = script_cha.exattack;
		Crypto.Save_int_key("enemykill", enemykill);
		Crypto.Save_int_key("grappling", grappling);
		Crypto.Save_int_key("exattack", exattack);
		Crypto.Save_int_key("dropjade", dropjade);
		Crypto.Save_int_key("dropcoin", dropcoin);
		Crypto.Save_int_key(SaveKeys.HeroLevel, chalv);
		Crypto.Save_int_key(SaveKeys.HeroExp, (int)chaexp);
		if (infinitymode)
		{
			Crypto.Save_int_key("score_cave", totalkillcount);
			if (totalkillcount > Crypto.Load_int_key("score_cave_best"))
			{
				Crypto.Save_int_key("score_cave_best", totalkillcount);
			}
			stage_progress = 0;
			killcount = 0;
			gauge_stage.UvMove(Vector2.zero);
			stage_num.text = (_count + 1).ToString();
			if (_count % 3 == 0)
			{
				getcoin += cur_stage_index * 20 + 280;
				Crypto.Property_change(getcoin, false);
				getcoin_num.GetComponent<CaveGetCoinNum>().GetOn(getcoin);
			}
			int caveBonusJade;
			int caveGemTier;
			if (SinglePlayerBalance.TryGrantCaveWaveMilestone(_count, out caveBonusJade, out caveGemTier))
			{
				jade += caveBonusJade;
				dropjade += caveBonusJade;
				int lang = PlayerPrefs.GetInt("language", 1);
				CombatEnhancements.ShowToast(
					(lang == 1)
						? ("无尽第 " + _count + " 波里程碑：+" + caveBonusJade + " 曲玉  +1 强化石(T" + (caveGemTier + 1) + ")")
						: ("Cave Wave " + _count + " Bonus: +" + caveBonusJade + " Jade  +1 Gem T" + (caveGemTier + 1)),
					new Color(0.50f, 0.96f, 0.64f, 1f),
					2.2f
				);
			}
			ShowTxt(0);
		}
		script_icon.SaveSkillUse();
		script_spawn.GeneralHP();
		if (_count == -1)
		{
			CombatEnhancements.SnapshotRunStatsForResult();
			if (infinitymode)
			{
				Crypto.Save_int_key("stage_clear", -1000);
			}
			else
			{
				Crypto.Save_int_key("stage_clear", 0);
			}
			Stagefinish();
			ShowTxt(-1);
		}
		else if (_count >= finalstage)
		{
			CombatEnhancements.SnapshotRunStatsForResult();
			if (EndgameModes.BossRushActive || EndgameModes.BossRushVictoryPending)
			{
				Crypto.Save_int_key("stage_clear", 1001);
				Stagefinish();
				ShowTxt(1);
				return;
			}
			cur_stage_index = Crypto.Load_int_key("cur_stage_index");
			rewardkind = script_spawn.rewardkind;
			if (cur_stage_index == max_stage_index)
			{
				Crypto.Save_int_key("storycutin", 1);
				if (max_stage_index < 6)
				{
					Crypto.Save_int_key("tutorial", max_stage_index + 1);
					if (max_stage_index == 4)
					{
						Crypto.Save_int_key(SaveKeys.EventStageIndex, 2);
					}
				}
			}
			// 编码通关难度位：1=普通，11=限时挑战，101=三击限制；千位存放奖励类型 rewardkind
			short difficultyClearCode = 1;
			if (cur_difficulty == 2)
			{
				difficultyClearCode += 100;
			}
			else if (cur_difficulty == 1)
			{
				difficultyClearCode += 10;
			}
			if (infinitymode)
			{
				Crypto.Save_int_key("stage_clear", -1000);
			}
			else
			{
				Crypto.Save_int_key("stage_clear", rewardkind * 1000 + difficultyClearCode);
			}
			Stagefinish();
			ShowTxt(1);
			// 通关第 5 关之后，每次胜利有 20% 概率在已通关区域触发随机奖励关卡
			if (max_stage_index > 4)
			{
				int eventTriggerRoll = UnityEngine.Random.Range(0, 100);
				if (eventTriggerRoll < 20)
				{
					Crypto.Save_int_key(SaveKeys.EventStageIndex, UnityEngine.Random.Range(0, max_stage_index - 1));
				}
			}
		}
		else
		{
			StartCoroutine(WaveClear());
		}
	}

	/// <summary>
	/// 显示战斗阶段横幅文字（isSuccess：-1=失败，0=清波/下一波，1=胜利）。
	/// </summary>
	public void ShowTxt(int isSuccess)
	{
		// 对应贴图 V 轴 0.25 / 0.50 / 0.75 三段图元
		Vector2 startUV = Vector2.up * 0.5f + Vector2.up * ((float)isSuccess * 0.25f);
		if (txt_result == null)
		{
			txt_result = script_pack.Creat_result(new Vector2(1.6f, 0.4f), new Vector3(0f, 2.2f, 2f), "txt_result");
		}
		else
		{
			txt_result.gameObject.SetActive(true);
		}
		txt_result.GetComponent<Txt_result>().UvMove(startUV);
	}

	/// <summary>
	/// 标记关卡结束，等待 2 秒后跳转至结算场景。
	/// </summary>
	public void Stagefinish()
	{
		returnmap = true;
	}

	/// <summary>
	/// 波次间隔协程：等待 2 秒后启动下一波刷怪、补满体力并推进阶段性战斗教学。
	/// </summary>
	public IEnumerator WaveClear()
	{
		yield return new WaitForSeconds(0.9f);
		if (RogueliteBoons.TryOpenDraft())
		{
			while (RogueliteBoons.IsDraftOpen)
			{
				yield return null;
			}
			yield return new WaitForSeconds(0.5f);
		}
		else
		{
			yield return new WaitForSeconds(1.1f);
		}
		script_spawn.RegenStart();
		script_cha.Spcharge(100f);
		if (tutorial == -10)
		{
			ui_ingame_gui.gameObject.SetActive(true);
			script_OnGUI.SetTutorial(3, 0);
			tutorial = -20;
		}
		else if (tutorial == -20)
		{
			ui_ingame_gui.gameObject.SetActive(true);
			script_OnGUI.SetTutorial(4, 0);
			tutorial = -1;
		}
	}

	/// <summary>
	/// 场景加载遮罩消失后正式开启战斗：刷新经验/魂石/等级显示并触发开局教学。
	/// </summary>
	public void LoadingFinish()
	{
		loadingfinish = true;
		script_spawn.RegenStart();
		script_cha.LoadingFinish();
		exp_height = (1f - chaexp / (float)(chalv * 100)) * 0.125f;
		gauge_exp.UvMove(Vector2.up * exp_height);
		mp_length = (1f - f_soul / 8f) * 0.5f;
		g_mp.localScale = Vector3.one;
		gauge_mp.UvMove(Vector2.right * mp_length);
		num_level.GetComponent<TextMesh>().text = chalv.ToString();
		// 根据存档教学阶段触发对应开局引导：-2 技能，-4 EX 攻击，-3 副将职业
		switch (tutorial)
		{
		case -2:
			ui_ingame_gui.gameObject.SetActive(true);
			script_OnGUI.SetTutorial(1, 0);
			break;
		case -4:
			ui_ingame_gui.gameObject.SetActive(true);
			script_OnGUI.SetTutorial(5, 0);
			break;
		case -3:
			ui_ingame_gui.gameObject.SetActive(true);
			script_OnGUI.SetTutorial(6, 0);
			break;
		}
		Crypto.Save_int_key("tutorial", -1);
	}

	/// <summary>
	/// 重置并隐藏蓄力条。
	/// </summary>
	public void ResetPower()
	{
		chargeon = false;
		f_charge = 0f;
		gauge_power.UvMove(Vector2.zero);
		g_power.gameObject.SetActive(false);
	}

	/// <summary>
	/// 开始持续蓄力并显示蓄力条。
	/// </summary>
	public void PowerCharge()
	{
		chargeon = true;
		g_power.gameObject.SetActive(true);
	}

	/// <summary>
	/// 抓投/挣脱交互期间单步递增蓄力条进度。
	/// </summary>
	public void GrabCharge()
	{
		g_power.gameObject.SetActive(true);
		f_charge += 0.02f;
		gauge_power.UvMove(Vector2.right * (0f - f_charge));
	}

	/// <summary>
	/// 拾取金币并累计本局掉落收益与总资产。
	/// </summary>
	public void GainCoin(int a)
	{
		coin += a;
		dropcoin += a;
		Crypto.Property_change(a, false);
	}

	/// <summary>
	/// 拾取玉并累计本局掉落收益与总资产。
	/// </summary>
	public void GainJade(int a)
	{
		jade += a;
		dropjade += a;
		Crypto.Property_change(a, true);
	}

	/// <summary>
	/// 增减魂石充能（上限 8 颗），整数格数变化时更新魂石槽 UV 并返回 true。
	/// </summary>
	public bool GainSoul(float _amount)
	{
		bool soulChanged = false;
		f_soul += _amount;
		f_soul = Mathf.Clamp(f_soul, 0f, 8f);
		if ((int)f_soul != soul)
		{
			soul = (int)f_soul;
			mp_length = (1f - (float)soul / 8f) * 0.5f;
			gauge_mp.UvMove(Vector2.right * mp_length);
			soulChanged = true;
		}
		script_icon.SoulMeasure(soul);
		return soulChanged;
	}

	/// <summary>
	/// 击杀敌人回调：结算魂石、经验与升级特效、推进关卡击杀进度条并触发首次击杀教学。
	/// </summary>
	public bool GetExp(int _grab)
	{
		bool soulChanged = false;
		script_cha.KillEnemy();
		soulChanged = GainSoul(soulgain * RogueliteBoons.GetSoulGainMultiplier());
		chaexp = script_cha.exp;
		chalv = script_cha.level;
		killcount++;
		totalkillcount++;
		if (play_kind <= 5)
		{
			// 无尽模式每 10 击杀、常规模式每 15 击杀推进一格关卡进度条（1/32 UV）
			if (infinitymode)
			{
				if (killcount >= 10)
				{
					stage_progress--;
					gauge_stage.UvMove(Vector2.right * (1f / 32f) * stage_progress);
					killcount = 0;
				}
			}
			else if (killcount >= 15)
			{
				stage_progress--;
				gauge_stage.UvMove(Vector2.right * (1f / 32f) * stage_progress);
				killcount = 0;
			}
		}
		exp_height = (1f - chaexp / (float)(chalv * 100)) * 0.125f;
		gauge_exp.UvMove(Vector2.up * exp_height);
		if (chalv != chaprevlv)
		{
			UnityEngine.Object.Instantiate(pt_levelup, new Vector3(-1.35f, 2.84f, 1f), Quaternion.identity);
			num_level.GetComponent<TextMesh>().text = chalv.ToString();
			chaprevlv = chalv;
			Crypto.Save_int_key("changelevel", 1);
		}
		if (tutorial == -2)
		{
			ui_ingame_gui.gameObject.SetActive(true);
			script_OnGUI.SetTutorial(2, 0);
			tutorial = -10;
		}
		return soulChanged;
	}

	/// <summary>
	/// 加载完成后响应暂停请求，打开战斗暂停界面。
	/// </summary>
	public void PauseOn()
	{
		if (loadingfinish)
		{
			script_OnGUI.PauseOn();
		}
	}

	/// <summary>
	/// 复活后重新同步当前金币与玉余额。
	/// </summary>
	public void Resurrection()
	{
		coin = Crypto.Load_int_key(SaveKeys.Coin);
		jade = Crypto.Load_int_key(SaveKeys.Jade);
	}

	/// <summary>
	/// 三击挑战难度（cur_difficulty == 2）下记录受击次数，达到 3 次即判定失败。
	/// </summary>
	public void Damaged()
	{
		hp_length += 0.0625f;
		gauge_hp.UvMove(Vector2.right * hp_length);
		damagecount++;
		if (damagecount >= 3)
		{
			WaveSet(-1);
			script_cha.MissionFail();
			script_cha.StopControl();
		}
	}

	/// <summary>
	/// 角色阵亡时累加死亡次数存档，并弹出消耗玉复活的倒计时界面。
	/// </summary>
	public void GameOver()
	{
		int deathCount = Crypto.Load_int_key("death");
		deathCount++;
		Crypto.Save_int_key("death", deathCount);
		ui_ingame_gui.gameObject.SetActive(true);
		script_OnGUI.ChanceOn();
	}

	/// <summary>
	/// 更新体力(SP)条 UV（SP 低于 50 时下移 V 轴切换低体力警示色），并通知副将图标高亮状态。
	/// </summary>
	public void StatUpdate_sp(float _sp)
	{
		chasp = _sp;
		sp_length = (1f - chasp / chamaxsp) * 0.5f;
		if (chasp >= 50f)
		{
			gauge_sp.UvMove(Vector2.right * sp_length);
		}
		else
		{
			gauge_sp.UvMove(Vector2.right * sp_length - Vector2.up * (1f / 32f));
		}
		if (cur_general != -1 && !generaldead)
		{
			script_icon.ShortSp(chasp);
		}
	}

	/// <summary>
	/// 更新普通/限时难度下的血量条 UV 偏移。
	/// </summary>
	public void StatUpdate_hp(int _hp, int _maxhp)
	{
		float missingHpRatio = 0f;
		if (cur_difficulty != 2)
		{
			chahp = _hp;
			chamaxhp = _maxhp;
			missingHpRatio = 1f - (float)chahp / (float)chamaxhp;
			hp_length = missingHpRatio * 0.5f;
			gauge_hp.UvMove(Vector2.right * hp_length);
		}
	}

	/// <summary>
	/// 每帧更新蓄力进度、关卡通关/失败跳转延时、限时模式倒计时与切将血条弹回缩放。
	/// </summary>
	private void Update()
	{
		if (chargeon)
		{
			if (f_charge < 0.5f)
			{
				f_charge += Time.deltaTime * 0.6f;
			}
			else
			{
				f_charge = 0f;
				script_cha.Eximpact();
				chargeon = false;
				g_power.gameObject.SetActive(false);
			}
			gauge_power.UvMove(Vector2.right * (0f - f_charge));
		}
		if (returnmap)
		{
			if (finishdelay < 2f)
			{
				finishdelay += Time.deltaTime;
			}
			else
			{
				SceneManager.LoadScene("Result");
			}
		}
		if (cur_difficulty == 1)
		{
			playtime -= Time.deltaTime;
			if (playtime < 0f)
			{
				WaveSet(-1);
			}
		}
		if (gauge_scalechange)
		{
			g_hp.localScale = Vector3.MoveTowards(g_hp.localScale, Vector3.one, Time.deltaTime * 8f);
			if (g_hp.localScale == Vector3.one)
			{
				gauge_scalechange = false;
			}
		}
	}
}
