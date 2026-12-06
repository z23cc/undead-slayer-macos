using System.Collections;
using UnityEngine;

/// <summary>
/// 战斗场景核心关卡构建与刷怪控制器。
/// 负责按关卡玩法（常规清怪、敌将讨伐、马车护送、敌阵攻城、无尽模式）初始化地图、建筑与出战副将，
/// 并管理波次刷怪状态机、Boss 登场/击杀统计、召唤雾效、敌人残骸/魂石对象池及副将离线回血存档。
/// </summary>
public class Spawn : MonoBehaviour
{
	private const int ENEMY_POOL = 16;

	private const int BOSS_POOL = 11;

	public Transform[] stage = new Transform[11];

	public Transform[] mon_destroy = new Transform[4];

	public Transform[] enemy_source = new Transform[16];

	public Transform[] boss = new Transform[11];

	public Transform general_portrait;

	public Transform collider_ground;

	public Transform cart;

	public Transform tower;

	public Transform barrack;

	public Transform basecamp;

	public Transform tank;

	public Transform plane_staff;

	public Transform pt_soul;

	private Texture prt_general;

	private Texture prt_cha;

	private Transform c_basecamp;

	private Transform[] c_tower = new Transform[6];

	private Transform[] c_barrack = new Transform[6];

	private Transform c_tank;

	private Transform spawnenemy;

	private Transform clone_enemy;

	private Transform clone_Boss;

	private Transform c_stage;

	private Transform c_extraunit;

	private Transform[] enemyset = new Transform[4];

	private Transform[] clone_destroy = new Transform[6];

	private Transform[] clone_soul = new Transform[3];

	public Transform cut_boss;

	public int monnum;

	public short rewardkind;

	public Transform pt_summonfog;

	private int WAVEEMEMYNUM = 40;

	private int totalEnemyNum;

	private int maxEnemyNum = 15;

	private int regen = -1;

	public int wave = 1;

	public int finalstage = 3;

	private float spawndelay = 1f;

	private float set_spawndelay = 1f;

	private float g_hp_length;

	private bool countdown;

	private int play_kind;

	private int bosscount;

	private short cur_stage_index;

	private short infinity_stage_index;

	private int destroy_human_kind;

	private int destroy_beast_kind = 3;

	private int destroy_last_kind;

	private int enemykind;

	private int cur_difficulty;

	public int enemykill;

	public int grappling;

	private Vector3 rndpos;

	private Vector3 temprndpos;

	private int rndpoint;

	private int rndoldpoint = -1;

	private int mapline;

	private short allycount;

	private short general_index;

	private short g_grade;

	private int soulcount;

	private short barrack_count = 6;

	private short tower_count = 6;

	private GameObject last_mon;

	public bool infinitymode;

	private DB_Stage script_stageDB;

	private UI_Ingame script_IngameUI;

	private General_Stat script_generalstat;

	private Gauge_UV script_g_hpgauge;

	private DB_General script_DBgeneral;

	private Icon_Skill script_iconskill;

	private Transform g_hpgauge;

	public Transform icon_dead;

	private Vector3[] spawpoint = new Vector3[8];

	private int[] general_hp = new int[6];

	private short[] bossindex = new short[3];

	private short negativefactor = 1;

	public Texture lightmap_tank;

	private int[] bosskill = new int[12];

	public int cur_general = -1;

	private short bossremain;

	private int summon_amount;

	private Vector3 summonpos = Vector3.zero;

	private bool bossRushMode;

	private bool trainingMode;

	private int bossRushStep;

	private int bossRushMaxStage;

	private int bossRushHeroLv;

	/// <summary>
	/// 读取关卡、难度、玩法类型与副将配置，实例化场景地图、攻城/护送实体及副将属性与头像 UI。
	/// </summary>
	private void Awake()
	{
		bosskill = PlayerPrefsX.GetIntArray("bosskill");
		cur_difficulty = Crypto.Load_int_key(SaveKeys.CurrentDifficulty);
		script_stageDB = GetComponent<DB_Stage>();
		int stageKind = Crypto.Load_int_key("cur_stage_kind");
		cur_stage_index = (short)Crypto.Load_int_key("cur_stage_index");
		infinity_stage_index = (short)(cur_stage_index % 90);
		play_kind = Crypto.Load_int_key("play_kind");
		cur_general = Crypto.Load_int_key("cur_general");
		script_generalstat = GetComponent<General_Stat>();
		script_iconskill = GameObject.FindWithTag("icon_skill").GetComponent<Icon_Skill>();
		// cur_stage_kind == 11 为无尽模式；play_kind: 6=护送马车, 7=敌阵攻城, <=5=常规方形战场
		bossRushMode = EndgameModes.BossRushActive;
		trainingMode = EndgameModes.TrainingModeActive;
		if (trainingMode)
		{
			bossRushMode = false;
			stageKind = 1;
			cur_difficulty = 0;
			infinitymode = false;
			play_kind = 5;
			int heroLv = Mathf.Max(1, Crypto.Load_int_key(SaveKeys.HeroLevel));
			cur_stage_index = (short)Mathf.Clamp(heroLv, 10, 60);
			infinity_stage_index = cur_stage_index;
			finalstage = 1;
			bossremain = 1;
		}
		else if (bossRushMode)
		{
			stageKind = 1;
			cur_difficulty = 0;
			infinitymode = false;
			play_kind = 5;
			bossRushStep = 0;
			bossRushMaxStage = Crypto.Load_int_key(SaveKeys.MaxStageIndex);
			bossRushHeroLv = Crypto.Load_int_key(SaveKeys.HeroLevel);
			cur_stage_index = EndgameModes.ComputeBossRushBossLevel(0, bossRushMaxStage, bossRushHeroLv);
			infinity_stage_index = (short)(cur_stage_index % 90);
			finalstage = EndgameModes.BossRushTotalCount;
			bossremain = (short)EndgameModes.BossRushTotalCount;
		}
		else if (stageKind == 11)
		{
			cur_difficulty = 0;
			infinitymode = true;
			cur_stage_index = 2;
			infinity_stage_index = 2;
			finalstage = 1000;
		}
		else if (play_kind == 6)
		{
			mapline = 5;
			collider_ground.position = new Vector3(0f, -0.01f, 3f);
			collider_ground.localScale = new Vector3(1f, 0f, 6f);
			cur_general = -1;
			c_extraunit = (Transform)Object.Instantiate(cart, Vector3.forward * 0.5f, Quaternion.identity);
			general_portrait.gameObject.SetActive(true);
			general_portrait.GetComponent<Renderer>().material.mainTexture = Resources.Load("prt_cart") as Texture;
			set_spawndelay = 6.5f - (float)cur_stage_index * 0.03f;
			WAVEEMEMYNUM = 200;
			finalstage = 1;
		}
		else if (play_kind == 7)
		{
			mapline = 5;
			collider_ground.position = new Vector3(0f, -0.01f, 3f);
			collider_ground.localScale = new Vector3(1f, 0f, 6f);
			for (int i = 0; i < 3; i++)
			{
				c_tower[2 * i] = (Transform)Object.Instantiate(tower, Vector3.forward * (i * 3) + Vector3.forward * 3f - Vector3.right * 0.5f, Quaternion.Euler(0f, 45f, 0f));
				c_tower[2 * i + 1] = (Transform)Object.Instantiate(tower, Vector3.forward * (i * 3) + Vector3.forward * 3f + Vector3.right * 0.5f, Quaternion.Euler(0f, 45f, 0f));
				c_barrack[2 * i] = (Transform)Object.Instantiate(barrack, Vector3.forward * (i * 3) + Vector3.forward * 2f + Vector3.right * 0.4f, Quaternion.Euler(0f, 225f, 0f));
				c_barrack[2 * i + 1] = (Transform)Object.Instantiate(barrack, Vector3.forward * (i * 3) + Vector3.forward * 1f - Vector3.right * 0.4f, Quaternion.Euler(0f, -225f, 0f));
			}
			c_basecamp = (Transform)Object.Instantiate(basecamp, Vector3.forward * 10f, Quaternion.identity);
			c_tank = (Transform)Object.Instantiate(tank, Vector3.forward * -0.5f, Quaternion.Euler(0f, 180f, 0f));
			set_spawndelay = 3f;
			WAVEEMEMYNUM = 200;
			finalstage = 1;
			InvokeRepeating("RegenAlly", 2f, 2f);
		}
		else
		{
			finalstage = script_stageDB.st[cur_stage_index]._stagenum;
		}
		c_stage = (Transform)Object.Instantiate(stage[stageKind - 1 + mapline], Vector3.zero, Quaternion.identity);
		c_stage.name = "stage";
		c_stage.GetComponent<AudioSource>().volume = PlayerPrefs.GetFloat("vol_bgm");
		rewardkind = script_stageDB.st[infinity_stage_index]._reward;
		if (play_kind == 7)
		{
			c_stage.Find("amap").GetComponent<Renderer>().material.SetTexture("_LightMap", lightmap_tank);
		}
		else if (play_kind <= 5)
		{
			if (play_kind == 5 && !bossRushMode && !trainingMode)
			{
				bossremain = script_stageDB.st[cur_stage_index]._bosscount;
			}
			if (infinitymode)
			{
				WAVEEMEMYNUM = 80;
			}
			else if (cur_stage_index == 0)
			{
				WAVEEMEMYNUM = 40;
			}
			else
			{
				WAVEEMEMYNUM = 120;
			}
			for (int j = 0; j < 8; j++)
			{
				spawpoint[j] = c_stage.GetChild(0).GetChild(j).position;
			}
		}
		if (cur_general != -1)
		{
			script_DBgeneral = GetComponent<DB_General>();
			int[] generalSeeds = new int[6];
			generalSeeds = PlayerPrefsX.GetIntArray(SaveKeys.GeneralSeeds);
			general_hp = PlayerPrefsX.GetIntArray(SaveKeys.GeneralHps);
			int generalSeed = generalSeeds[cur_general];
			script_generalstat.SetGeneral(generalSeed);
			short generalKind = script_generalstat.general_kind;
			short generalMaxHp = script_generalstat.g_maxhp;
			g_grade = script_generalstat.g_grade;
			int currentGeneralHp = general_hp[cur_general];
			if (currentGeneralHp > generalMaxHp)
			{
				currentGeneralHp = generalMaxHp;
			}
			general_index = script_generalstat.general_index;
			short generalMaxAtk = script_generalstat.g_maxatk;
			float generalAtkSpeed = script_generalstat.g_atkspd;
			float skillCooldown = script_DBgeneral.gs[general_index]._cooltime - generalAtkSpeed * 40f;
			short soulCost = script_DBgeneral.gs[general_index]._soulcost;
			short voiceId = script_DBgeneral.gs[general_index]._voice;
			GameObject playerObj = GameObject.FindWithTag("Player");
			playerObj.GetComponent<Cha_Control>().Set_General(script_DBgeneral.gs[general_index]._weapon, generalKind, generalMaxHp, generalMaxAtk, script_generalstat.g_def, generalAtkSpeed, script_generalstat.g_unique, currentGeneralHp, voiceId);
			// 2 星及以上副将才拥有专属技能图标，低星副将销毁技能子节点
			if (g_grade < 2)
			{
				Object.Destroy(general_portrait.GetChild(0).gameObject);
			}
			else
			{
				playerObj.GetComponent<Cha_Skill>().Set_General_Skill(generalMaxAtk, script_DBgeneral.gs[general_index]._skillatk, script_DBgeneral.gs[general_index]._skillkind);
				script_iconskill.Set_General(soulCost, skillCooldown, generalKind);
			}
			general_portrait.gameObject.SetActive(true);
			prt_general = Resources.Load("prt_general" + (general_index + 1)) as Texture;
			prt_cha = Resources.Load("prt_cha") as Texture;
			general_portrait.GetComponent<Renderer>().material.mainTexture = prt_general;
			general_portrait.GetChild(0).GetComponent<Icon_Skill_p>().SkillKind(0, general_index, false, soulCost);
			if (cur_difficulty != 2)
			{
				g_hpgauge = GameObject.FindWithTag("p_plan").GetComponent<MakeUI>().CreatCustomPlane(new Vector2(0.24f, 0.08f), 0f, new Vector3(-1.39f, 2.36f, 1.8f), new Vector2(0.75f, 0.625f), new Vector2(0.875f, 0.6875f), "general_hp", "Gauge_UV", 0.1f, 0);
				script_g_hpgauge = g_hpgauge.GetComponent<Gauge_UV>();
				// 血条 UV 满槽偏移宽度为 0.125f，按损失生命比例右移 UV
				g_hp_length = (1f - (float)currentGeneralHp / (float)generalMaxHp) * 0.125f;
				script_g_hpgauge.UvMove(Vector2.right * g_hp_length);
			}
		}
	}

	/// <summary>
	/// 预生成敌人死亡残骸（人型/兽型各 3 个）与魂石粒子对象池，并读取累计击杀与擒拿统计。
	/// </summary>
	private void Start()
	{
		for (int i = 0; i < 3; i++)
		{
			clone_destroy[i] = (Transform)Object.Instantiate(mon_destroy[i], Vector3.one * 6f, Quaternion.identity);
			clone_destroy[i + 3] = (Transform)Object.Instantiate(mon_destroy[3], Vector3.one * 6f, Quaternion.identity);
			clone_soul[i] = (Transform)Object.Instantiate(pt_soul, Vector3.one * 31f, Quaternion.identity);
		}
		monnum = 0;
		totalEnemyNum = WAVEEMEMYNUM;
		script_IngameUI = GameObject.FindWithTag("ui").GetComponent<UI_Ingame>();
		enemykill = Crypto.Load_int_key("enemykill");
		grappling = Crypto.Load_int_key("grappling");
	}

	/// <summary>
	/// 攻城战中防御塔或兵营被摧毁时递减计数；全部摧毁后加速友军战车冲锋。
	/// </summary>
	public void TowerBreak(bool istower)
	{
		if (istower)
		{
			tower_count--;
		}
		else
		{
			barrack_count--;
		}
		if (tower_count <= 0 && barrack_count <= 0)
		{
			c_tank.GetComponent<Tank>().HurryUp();
		}
	}

	/// <summary>
	/// 按当前玩法选取下一个敌人刷新坐标：马车战围绕马车两侧、攻城战轮询存活兵营、常规战在 8 个刷怪点中去重随机。
	/// </summary>
	public Vector3 SetRndPoint()
	{
		if (play_kind == 6)
		{
			temprndpos = c_extraunit.position + Vector3.forward * Random.Range(-1.5f, 1.5f) + Vector3.right * ((float)Random.Range(-1, 1) + 0.5f) * 3f;
		}
		else if (play_kind == 7)
		{
			int foundBarrackCount = 0;
			for (int i = 0; i < 6; i++)
			{
				rndpoint = (rndpoint + 1) % 6;
				if (c_barrack[rndpoint] != null)
				{
					temprndpos = c_barrack[rndpoint].position;
					foundBarrackCount++;
					break;
				}
			}
			// 所有兵营均已摧毁时停止继续刷兵
			if (foundBarrackCount == 0)
			{
				regen = -1;
			}
		}
		else
		{
			rndpoint = Random.Range(0, 8);
			if (rndpoint == rndoldpoint)
			{
				rndpoint = (rndpoint + 1) % 8;
			}
			rndoldpoint = rndpoint;
			temprndpos = spawpoint[rndpoint];
		}
		return temprndpos;
	}

	/// <summary>
	/// 处理敌人阵亡结算：更新存活数与波次切换、按残骸类型复用碎尸对象池、累计击杀/擒拿数并在掉落魂石时触发粒子特效。
	/// </summary>
	public void EnemyDead(int _destroy, Vector3 _pos, Texture _tex, Vector3 _scale, Vector3 _forcedir)
	{
		monnum--;
		if (!bossRushMode && monnum <= 0 && regen == -2)
		{
			script_IngameUI.WaveSet(wave);
			wave++;
		}
		// _destroy: 2=人型碎尸(池0~2), 1=兽型碎尸(池3~5), 3=复用最近池位并全池轮转, 其余=擒拿/特殊击杀
		switch (_destroy)
		{
		case 2:
			clone_destroy[destroy_human_kind].position = _pos + _forcedir * 0.15f;
			clone_destroy[destroy_human_kind].rotation = Quaternion.Euler(0f, Random.Range(0, 360), 0f);
			clone_destroy[destroy_human_kind].GetComponent<Mon_Destroy>().TextureChange(_tex, _scale, _destroy);
			clone_destroy[destroy_human_kind].gameObject.SetActive(true);
			destroy_human_kind = (destroy_human_kind + 1) % 3;
			destroy_last_kind = destroy_human_kind;
			break;
		case 1:
			clone_destroy[destroy_beast_kind].position = _pos + _forcedir * 0.15f;
			clone_destroy[destroy_beast_kind].rotation = Quaternion.Euler(0f, Random.Range(0, 360), 0f);
			clone_destroy[destroy_beast_kind].GetComponent<Mon_Destroy>().TextureChange(_tex, _scale, _destroy);
			clone_destroy[destroy_beast_kind].gameObject.SetActive(true);
			destroy_beast_kind = (destroy_beast_kind + 1) % 3 + 3;
			destroy_last_kind = destroy_beast_kind;
			break;
		case 3:
			clone_destroy[destroy_last_kind].position = _pos;
			clone_destroy[destroy_last_kind].rotation = Quaternion.Euler(0f, Random.Range(0, 360), 0f);
			_destroy = ((destroy_last_kind >= 3) ? 1 : 2);
			clone_destroy[destroy_last_kind].GetComponent<Mon_Destroy>().TextureChange(_tex, _scale, _destroy);
			clone_destroy[destroy_last_kind].gameObject.SetActive(true);
			destroy_last_kind = (destroy_last_kind + 1) % 6;
			break;
		default:
			grappling++;
			break;
		}
		enemykill++;
		if (script_IngameUI.GetExp(_destroy))
		{
			clone_soul[soulcount].gameObject.SetActive(true);
			clone_soul[soulcount].position = _pos;
			soulcount = (soulcount + 1) % 3;
		}
	}

	/// <summary>
	/// 切换主角与出战副将时的头像、副将技能图标显隐及副将血条 UV 刷新。
	/// </summary>
	public void CallGeneral(bool _general, int _hp, int _maxhp)
	{
		if (!_general)
		{
			general_portrait.GetComponent<Renderer>().material.mainTexture = prt_general;
			if (g_grade >= 2)
			{
				general_portrait.GetChild(0).gameObject.SetActive(false);
			}
		}
		else
		{
			general_portrait.GetComponent<Renderer>().material.mainTexture = prt_cha;
			if (g_grade >= 2)
			{
				general_portrait.GetChild(0).gameObject.SetActive(true);
			}
		}
		if (cur_difficulty != 2)
		{
			g_hp_length = (1f - (float)_hp / (float)_maxhp) * 0.125f;
			script_g_hpgauge.UvMove(Vector2.right * g_hp_length);
		}
	}

	public void SetBGM(float _vol)
	{
		c_stage.GetComponent<AudioSource>().volume = _vol;
		PlayerPrefs.SetFloat("vol_bgm", _vol);
	}

	public void ChangeBGM()
	{
		c_stage.GetComponent<AudioSource>().clip = Resources.Load("bgm_boss") as AudioClip;
		c_stage.GetComponent<AudioSource>().Play();
	}

	/// <summary>
	/// 启动新一波刷怪，从关卡表加载本波 Boss 序列与三种基础杂兵预制体。
	/// </summary>
	public void RegenStart()
	{
		if (trainingMode)
		{
			totalEnemyNum = 0;
			bosscount = 0;
			regen = -1;
			RespawnTrainingDummy();
			return;
		}
		if (bossRushMode)
		{
			totalEnemyNum = 0;
			bosscount = 0;
			regen = -1;
			SpawnBossRushStep(bossRushStep);
			return;
		}
		bosscount = script_stageDB.st[infinity_stage_index]._bosscount;
		if (bosscount > 0)
		{
			bossindex[0] = script_stageDB.st[infinity_stage_index]._boss1;
			bossindex[1] = script_stageDB.st[infinity_stage_index]._boss2;
			bossindex[2] = script_stageDB.st[infinity_stage_index]._boss3;
		}
		totalEnemyNum = WAVEEMEMYNUM;
		regen = 0;
		enemyset[0] = enemy_source[script_stageDB.st[infinity_stage_index]._basemon1];
		enemyset[1] = enemy_source[script_stageDB.st[infinity_stage_index]._basemon2];
		enemyset[2] = enemy_source[script_stageDB.st[infinity_stage_index]._mainmon];
	}

	/// <summary>
	/// 动态提升刷怪频率与波次阶梯，并按波次偏移替换当前杂兵组合。
	/// </summary>
	public void EnemyChange()
	{
		if (set_spawndelay > 0.5f)
		{
			set_spawndelay -= 0.3f;
		}
		if (wave < 5)
		{
			wave++;
		}
		for (int i = 0; i < 3; i++)
		{
			int enemySourceIndex = wave + i + cur_stage_index % 10 - 1;
			enemyset[i] = enemy_source[enemySourceIndex];
		}
	}

	/// <summary>
	/// 在指定位置替换为 0 号 Boss（如变身/阶段切换场景）。
	/// </summary>
	public void ChangeBoss(Vector3 _pos, Quaternion _rot)
	{
		clone_Boss = (Transform)Object.Instantiate(boss[0], _pos, _rot);
		clone_Boss.GetComponent<AI_Boss01>().SetLevel(cur_stage_index);
	}

	/// <summary>
	/// 在随机刷怪点生成指定种类的 Boss 并按当前关卡索引初始化等级。
	/// </summary>
	public void BossAppear(short _kind)
	{
		rndpos = SetRndPoint();
		clone_Boss = (Transform)Object.Instantiate(boss[_kind], rndpos, Quaternion.identity);
		clone_Boss.GetComponent<AI_Boss01>().SetLevel(cur_stage_index);
		monnum++;
		countdown = true;
	}

	/// <summary>
	/// 触发 Boss 出场立绘特写切入演出。
	/// </summary>
	public void BossCutin(int _enemykind)
	{
		cut_boss.gameObject.SetActive(true);
		cut_boss.GetComponent<Cutin_BossTexture>().SetCutinTexture(_enemykind);
		cut_boss.gameObject.SetActive(true);
		cut_boss.GetComponent<Cutin01>().CutinOn(new Vector3(3f, 2f, 1f), new Vector3(0.5f, 2f, 1f), new Vector3(7f, 7f, 0f), 0.1f, 2.4f, 2.5f, true);
	}

	public void BossKill_Cheat()
	{
		if (clone_Boss != null)
		{
			Object.Destroy(clone_Boss.gameObject);
			monnum--;
		}
	}

	/// <summary>演武场生成或即时切换陪练名将木人桩。</summary>
	public void RespawnTrainingDummy()
	{
		if (clone_Boss != null)
		{
			AI_Boss01 oldBoss = clone_Boss.GetComponent<AI_Boss01>();
			if (oldBoss != null)
			{
				CombatEnhancements.UnregisterBoss(oldBoss);
			}
			Object.Destroy(clone_Boss.gameObject);
			clone_Boss = null;
		}
		short bossKind = EndgameModes.CurrentTrainingBossKind;
		if (bossKind < 0 || bossKind >= boss.Length || boss[bossKind] == null)
		{
			bossKind = 10;
		}
		clone_Boss = (Transform)Object.Instantiate(boss[bossKind], new Vector3(0f, 0f, 0.9f), Quaternion.Euler(0f, 180f, 0f));
		clone_Boss.GetComponent<AI_Boss01>().SetLevel(cur_stage_index);
		monnum = 1;
	}

	/// <summary>
	/// 启动 Boss 召唤小怪协程（每隔 0.5 秒调用一次 Summon_p，共召唤 _amount 只）。
	/// </summary>
	public void Summon(int _amount, Vector3 _summonpos)
	{
		CancelInvoke("Summon_p");
		summon_amount = _amount;
		summonpos = _summonpos;
		InvokeRepeating("Summon_p", 0.1f, 0.5f);
	}

	/// <summary>
	/// 单次召唤回调：在召唤中心附近半径 0.3f 的地面上释放召唤雾并生成 1 名杂兵。
	/// </summary>
	public void Summon_p()
	{
		if (monnum < maxEnemyNum)
		{
			Vector3 summonSpawnPos = summonpos + Random.onUnitSphere * 0.3f;
			summonSpawnPos[1] = 0f;
			pt_summonfog.position = summonSpawnPos;
			pt_summonfog.GetComponent<LegacyParticleEmitter>().emit = true;
			spawnenemy = enemyset[Random.Range(0, 2)];
			clone_enemy = (Transform)Object.Instantiate(spawnenemy, summonSpawnPos, Quaternion.Euler(0f, Random.Range(0, 360), 0f));
			clone_enemy.name = "enemy";
			clone_enemy.GetComponent<AI_Enemy01>().SetLevel(cur_stage_index, play_kind, true);
			monnum++;
		}
		summon_amount--;
		if (summon_amount <= 0)
		{
			CancelInvoke("Summon_p");
			pt_summonfog.position = Vector3.one * 51f;
			pt_summonfog.GetComponent<LegacyParticleEmitter>().emit = false;
		}
	}

	/// <summary>
	/// 名将连战：生成第 stepIndex 位名将并同步刷新召唤杂兵模板与界面提示。
	/// </summary>
	private void SpawnBossRushStep(int stepIndex)
	{
		bossRushStep = stepIndex;
		EndgameModes.AdvanceBossRushIndex(stepIndex);
		cur_stage_index = EndgameModes.ComputeBossRushBossLevel(stepIndex, bossRushMaxStage, bossRushHeroLv);
		infinity_stage_index = (short)(cur_stage_index % 90);
		enemyset[0] = enemy_source[script_stageDB.st[infinity_stage_index]._basemon1];
		enemyset[1] = enemy_source[script_stageDB.st[infinity_stage_index]._basemon2];
		enemyset[2] = enemy_source[script_stageDB.st[infinity_stage_index]._mainmon];

		short bossKind = EndgameModes.BossRushSequence[stepIndex];
		BossAppear(bossKind);
		int lang = PlayerPrefs.GetInt("language", 1);
		string bossName = CombatEnhancements.GetBossDisplayName(bossKind, lang);
		CombatEnhancements.ShowToast(
			((lang == 1) ? "名将连战 " : "Boss Rush ") + (stepIndex + 1) + "/" + EndgameModes.BossRushTotalCount + " · " + bossName,
			new Color(1.0f, 0.78f, 0.34f, 1f),
			2.0f
		);
	}

	private IEnumerator BossRushNextCoroutine()
	{
		yield return new WaitForSeconds(0.9f);
		if (RogueliteBoons.TryOpenDraft())
		{
			while (RogueliteBoons.IsDraftOpen)
			{
				yield return null;
			}
			yield return new WaitForSeconds(0.7f);
		}
		else
		{
			yield return new WaitForSeconds(1.1f);
		}
		if (bossRushMode && bossRushStep < EndgameModes.BossRushTotalCount)
		{
			SpawnBossRushStep(bossRushStep);
		}
	}

	/// <summary>
	/// 记录 Boss 击杀图鉴统计；非无尽模式下所有待击败 Boss 清零后触发胜利结算（波次码 100）。
	/// </summary>
	public void BossKill(int _enemykind)
	{
		// 0 号特殊 Boss 计入索引 9 的统计槽位
		if (_enemykind == 0)
		{
			bosskill[9]++;
		}
		else
		{
			bosskill[_enemykind]++;
		}
		PlayerPrefsX.SetIntArray("bosskill", bosskill);
		if (bossRushMode)
		{
			bossRushStep++;
			if (bossRushStep >= EndgameModes.BossRushTotalCount)
			{
				bool isNewRecord;
				int rewardCoin;
				int rewardJade;
				int rewardGems;
				EndgameModes.CompleteBossRush(out isNewRecord, out rewardCoin, out rewardJade, out rewardGems);
				script_IngameUI.WaveSet(100);
			}
			else
			{
				GameObject playerObj = GameObject.FindWithTag("Player");
				if (playerObj != null)
				{
					Cha_Control hero = playerObj.GetComponent<Cha_Control>();
					if (hero != null)
					{
						hero.HealForBossRush(0.35f, 60f, 2f);
					}
				}
				StartCoroutine(BossRushNextCoroutine());
			}
			return;
		}
		if (!infinitymode && bosscount <= 0)
		{
			bossremain--;
			if (bossremain <= 0)
			{
				script_IngameUI.WaveSet(100);
			}
		}
	}

	public void FinalWave()
	{
		script_IngameUI.WaveSet(finalstage - 1);
		wave = finalstage;
	}

	/// <summary>
	/// 按距离上次记录经过的分钟数结算所有副将自然回血（0.2 HP/分钟），并保存当前出战副将剩余血量。
	/// </summary>
	public void GeneralHP()
	{
		if (cur_general != -1)
		{
			int elapsedMinutes = TimeControl.SubtractDelay(1);
			for (int i = 0; i < 6; i++)
			{
				general_hp[i] += (int)((float)elapsedMinutes * 0.2f);
			}
			general_hp[cur_general] = GameObject.FindWithTag("Player").GetComponent<Cha_Control>().g_hp;
			PlayerPrefsX.SetIntArray(SaveKeys.GeneralHps, general_hp);
			TimeControl.SetDelay(1);
		}
	}

	/// <summary>
	/// 副将阵亡处理：隐藏技能与血条、保存血量并显示阵亡图标。
	/// </summary>
	public void GeneralDead()
	{
		if (g_grade >= 2)
		{
			general_portrait.GetChild(0).gameObject.SetActive(false);
		}
		GeneralHP();
		if (cur_difficulty != 2)
		{
			g_hpgauge.gameObject.SetActive(false);
		}
		icon_dead.gameObject.SetActive(true);
	}

	/// <summary>
	/// 攻城战定时友军增援状态机：第 0 拍复位战车，第 1~7 拍左右交替刷新友军小兵，超过 12 拍重置循环。
	/// </summary>
	public void RegenAlly()
	{
		if (allycount == 0)
		{
			if (c_tank.position.y >= 10f)
			{
				c_tank.position = Vector3.forward * -0.5f;
				c_tank.gameObject.SetActive(true);
			}
		}
		else if (allycount < 8)
		{
			negativefactor *= -1;
			Object.Instantiate(plane_staff, Vector3.right * Random.Range(0.1f, 0.3f) * negativefactor - Vector3.forward * 0.5f, Quaternion.identity);
		}
		else if (allycount > 12)
		{
			allycount = -1;
		}
		allycount++;
	}

	/// <summary>
	/// 刷怪主循环：驱动初始三怪登场、按间隔与权重持续补怪、Boss 登场与无尽波次推进，以及残余 5 怪内的倒计时提示。
	/// </summary>
	private void Update()
	{
		// regen 状态机：0=开波首刷，1=持续刷怪，-1=停止刷怪，-2=本波出怪完毕等待清场
		if (regen == 0)
		{
			for (int i = 0; i < 3; i++)
			{
				rndpos = SetRndPoint();
				spawnenemy = enemyset[i];
				clone_enemy = (Transform)Object.Instantiate(spawnenemy, rndpos, Quaternion.identity);
				clone_enemy.name = "enemy";
				clone_enemy.GetComponent<AI_Enemy01>().SetLevel(cur_stage_index, play_kind, false);
				monnum++;
				totalEnemyNum--;
			}
			regen = 1;
			countdown = false;
		}
		else if (regen > 0)
		{
			if (spawndelay > 0f)
			{
				spawndelay -= Time.deltaTime;
			}
			else if (totalEnemyNum > 0)
			{
				if (monnum < maxEnemyNum)
				{
					rndpos = SetRndPoint();
					// 杂兵刷新概率权重：基础怪1 45%，基础怪2 35%，主力怪 20%
					enemykind = Random.Range(0, 100);
					if (enemykind < 45)
					{
						enemykind = 0;
					}
					else if (enemykind < 80)
					{
						enemykind = 1;
					}
					else
					{
						enemykind = 2;
					}
					spawnenemy = enemyset[enemykind];
					clone_enemy = (Transform)Object.Instantiate(spawnenemy, rndpos, Quaternion.identity);
					clone_enemy.name = "enemy";
					clone_enemy.GetComponent<AI_Enemy01>().SetLevel(cur_stage_index, play_kind, false);
					monnum++;
					totalEnemyNum--;
					spawndelay = set_spawndelay;
				}
			}
			else
			{
				if (totalEnemyNum > 0)
				{
					return;
				}
				if (wave >= finalstage)
				{
					if (bosscount > 0)
					{
						spawndelay = 1f;
						BossAppear(bossindex[script_stageDB.st[infinity_stage_index]._bosscount - bosscount]);
						bosscount--;
						if (bosscount <= 0)
						{
							regen = -2;
						}
					}
					else
					{
						regen = -2;
					}
				}
				else if (infinitymode)
				{
					if (bosscount > 0)
					{
						BossAppear(bossindex[script_stageDB.st[infinity_stage_index]._bosscount - bosscount]);
						bosscount--;
						if (bosscount <= 0)
						{
							// 无尽模式每清完一波 Boss 后关卡等级 +3，并按 90 关表循环取模
							cur_stage_index += 3;
							infinity_stage_index = (short)(cur_stage_index % 90);
							regen = -2;
						}
					}
					else
					{
						cur_stage_index += 3;
						infinity_stage_index = (short)(cur_stage_index % 90);
						regen = -2;
					}
				}
				else
				{
					regen = -2;
				}
			}
		}
		else if (monnum <= 5 && !countdown)
		{
			// 剩余杂兵 <= 5 时依次标记倒计时箭标，并改名防止 GameObject.Find("enemy") 重复命中
			for (int j = 0; j < monnum; j++)
			{
				last_mon = GameObject.Find("enemy");
				last_mon.GetComponent<AI_Enemy01>().CountDown();
				last_mon.name = "enemy_confirm";
			}
			countdown = true;
		}
	}
}
