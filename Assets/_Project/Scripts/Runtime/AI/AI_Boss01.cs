using System.Collections;
using UnityEngine;

/// <summary>
/// Boss 通用 AI 控制器，负责读取 Boss 配置数据、驱动移动与三段攻击状态机、
/// 处理受击/格挡/中毒/石化/分段倒地召怪、屏幕外指示箭头以及死亡结算与二阶段变身。
/// </summary>
public class AI_Boss01 : MonoBehaviour, IGrabbable
{
	public int enemykind;

	public Transform[] ef_weapon = new Transform[3];

	public Transform ef_secondweapon;

	private Texture originTex;

	public short monmovestat;

	public AudioClip snd_move;

	public AudioClip snd_scream;

	public AudioClip snd_attack;

	public Transform direction_arrow;

	private AnimationState attack_impact;

	private Transform[] clone_weapon = new Transform[3];

	private Transform mytransform;

	private Animation myanimation;

	private Transform hpbar;

	public Transform weapon;

	private bool life = true;

	private bool impact;

	private bool attackstart;

	private bool bosscutin;

	private short[] attach_weaponEf = new short[3];

	private bool[] collideroff = new bool[3];

	private float turnspeed;

	private float behaviour_delay = 2f;

	private short level;

	private short maxhp;

	private short hp;

	private short[] power = new short[3];

	private float haveExp;

	private short block;

	private int behaviour;

	private short currentAtk;

	private float petrify_rate;

	private float runspeed;

	private float firerange1;

	private float firerange2;

	private float firerange3;

	private short[] dash = new short[3];

	private Vector2[] moving_atk = new Vector2[3];

	private Vector3 arrowTargetVector;

	private float m_atk_delay;

	private float attackrange;

	private float attackforce;

	private int blockrate;

	private bool poison;

	private float poison_delay;

	private short old_delay;

	private float poison_damage;

	private bool showme;

	private bool jump;

	private bool setattackkind;

	private short atkkind;

	private Collider mycollider;

	private float pluspower = 1f;

	private float plusmaxhp = 1f;

	private bool invince;

	private int chamovestat;

	private Transform cha1;

	private Transform target;

	private Transform clone_arrow;

	private Vector3 attackdir;

	private Vector3 directionVector;

	private Quaternion lookrotation;

	private float damage;

	private int atk;

	private int accuracy;

	private AudioSource myaudio;

	private Rigidbody myrigidbody;

	private Renderer monrender;

	private Cha_Control script_cha;

	private SoundEf_slash script_sound;

	private Cam_Move script_cam;

	private Hp_bar script_hpbar;

	private Monster_efs script_monEf;

	private Spawn script_spawn;

	private bossmonster enemy;

	private float poiseMax = 100f;

	private float currentPoise = 100f;

	private bool isBroken;

	private float breakTimeRemaining;

	private bool isCounterableWindup;

	private bool counterWarningFired;

	private bool enragedPhaseTriggered;

	public int CurrentHp
	{
		get { return hp; }
	}

	public int MaxHp
	{
		get { return maxhp; }
	}

	public int EnemyKind
	{
		get { return enemykind; }
	}

	public bool IsAlive
	{
		get { return life && hp > 0; }
	}

	public bool IsPhaseTwo
	{
		get { return enemykind == 0; }
	}

	public float PoiseRatio
	{
		get { return (poiseMax > 0.01f) ? Mathf.Clamp01(currentPoise / poiseMax) : 0f; }
	}

	public bool IsBroken
	{
		get { return isBroken; }
	}

	public float BreakTimeRemaining
	{
		get { return breakTimeRemaining; }
	}

	public bool IsCounterableWindup
	{
		get { return isCounterableWindup; }
	}

	public bool IsEnraged
	{
		get { return enragedPhaseTriggered; }
	}

	/// <summary>极限闪避命中 Boss 金光破招重击窗口时调用：震碎 28% 架势并关闭当前破招标记。</summary>
	public bool ConsumeGoldenCounterByDodge()
	{
		if (!life || !isCounterableWindup)
		{
			return false;
		}
		isCounterableWindup = false;
		ApplyPoisePercentDamage(0.28f);
		return true;
	}

	/// <summary>演武场重置木人桩满血与架势。</summary>
	public void ResetTrainingDummyVitals()
	{
		hp = maxhp;
		currentPoise = poiseMax;
		isBroken = false;
		breakTimeRemaining = 0f;
		isCounterableWindup = false;
		if (script_hpbar != null)
		{
			script_hpbar.Damaged(maxhp, hp, mytransform, 0.4f, -1);
		}
	}

	private void OnDestroy()
	{
		CombatEnhancements.UnregisterBoss(this);
		CombatTelegraphAndFlash.HideTelegraph(mytransform);
	}

	/// <summary>
	/// 削减 Boss 架势/韧性槽；清零时立刻触发「破防！BREAK」（强制倒地 + 5 秒 1.5x 易伤窗口）。
	/// </summary>
	public void ApplyPoiseDamage(float amount)
	{
		if (!life || isBroken || amount <= 0f)
		{
			return;
		}
		currentPoise = Mathf.Max(0f, currentPoise - amount);
		if (currentPoise <= 0f)
		{
			isBroken = true;
			breakTimeRemaining = 5.0f;
			CombatTelegraphAndFlash.HideTelegraph(mytransform);
			myanimation.Stop();
			myanimation.Play("b_down");
			if ((bool)clone_weapon[currentAtk])
			{
				clone_weapon[currentAtk].gameObject.SetActive(false);
				clone_weapon[currentAtk].position = Vector3.one * 8f;
			}
			if (ef_secondweapon != null)
			{
				ef_secondweapon.gameObject.SetActive(false);
			}
			myaudio.clip = snd_scream;
			myaudio.Play();
			CombatEnhancements.NotifyBossBroken();
		}
	}

	/// <summary>按最大架势比例削减 Boss 架势槽（供双重神力「残影崩山」调用）。</summary>
	public void ApplyPoisePercentDamage(float ratio)
	{
		if (!life || isBroken || ratio <= 0f)
		{
			return;
		}
		ApplyPoiseDamage(poiseMax * Mathf.Clamp01(ratio));
	}

	/// <summary>战魂双重神力范围爆发伤害结算（无碰撞层依赖，直接触发受击闪白、架势削减与血条/伤害飘字）。</summary>
	public void ApplyDuoAoEDamage(int rawDamage, float poiseDamage)
	{
		if (!life || rawDamage <= 0)
		{
			return;
		}
		float breakMul = isBroken ? 1.5f : 1f;
		int finalDmg = Mathf.Max(1, Mathf.RoundToInt(rawDamage * breakMul));
		hp -= (short)finalDmg;
		CombatTelegraphAndFlash.TriggerHitFlash(monrender, 0.065f);
		if (poiseDamage > 0f)
		{
			ApplyPoiseDamage(poiseDamage);
		}
		CombatEnhancements.RegisterHit(finalDmg, true, true, hp <= 0);
		if (script_monEf != null)
		{
			script_monEf.SetDamageNum(mytransform.position, (short)finalDmg, Vector3.up);
		}
		if (script_hpbar != null)
		{
			script_hpbar.Damaged(maxhp, hp, mytransform, 0.4f, -1);
		}
		if (EndgameModes.TrainingModeActive && hp <= 1)
		{
			hp = maxhp;
			if (script_hpbar != null)
			{
				script_hpbar.Damaged(maxhp, hp, mytransform, 0.4f, -1);
			}
			return;
		}
		if (hp <= 0 && life)
		{
			Dead(2);
		}
	}

	private void TriggerPhaseTwoEnrage()
	{
		enragedPhaseTriggered = true;
		float boost = 1.12f;
		runspeed *= boost;
		turnspeed *= boost;
		if (myanimation != null)
		{
			myanimation["b_move"].speed *= boost;
			myanimation["b_attack1"].speed *= boost;
			myanimation["b_attack1_i"].speed *= boost;
			myanimation["b_attack2"].speed *= boost;
			myanimation["b_attack2_i"].speed *= boost;
			myanimation["b_attack3"].speed *= boost;
			myanimation["b_attack3_i"].speed *= boost;
		}
		CombatTelegraphAndFlash.SpawnPulseRing(mytransform.position, 1.35f, new Color(0.95f, 0.22f, 0.45f, 0.92f), 0.55f);
		if (myaudio != null && snd_scream != null)
		{
			myaudio.PlayOneShot(snd_scream);
		}
		int lang = PlayerPrefs.GetInt("language", 1);
		string bossName = CombatEnhancements.GetBossDisplayName(enemykind, lang);
		CombatEnhancements.ShowToast(
			(lang == 1) ? (bossName + " · 狂暴觉醒（二阶段）！") : (bossName + " · ENRAGED PHASE II!"),
			new Color(1.0f, 0.34f, 0.52f, 1f),
			1.8f
		);
		CombatEvents.RaiseBossEnraged(enemykind);
	}

	/// <summary>
	/// 缓存常用组件引用（Transform、Animation、AudioSource）。
	/// </summary>
	private void Awake()
	{
		mytransform = base.transform;
		myanimation = base.GetComponent<Animation>();
		myaudio = base.GetComponent<AudioSource>();
		myrigidbody = base.GetComponent<Rigidbody>();
	}

	/// <summary>
	/// 从 DB_Boss 加载当前 Boss 属性、攻击参数与动画倍速，初始化血条/阴影/方向箭头，
	/// 并针对二阶段变身 Boss（enemykind == 0）执行出场变身演出。
	/// </summary>
	private void Start()
	{
		monrender = mytransform.Find("mon").GetComponent<Renderer>();
		GameObject respawnObject = GameObject.FindWithTag("Respawn");
		script_spawn = respawnObject.GetComponent<Spawn>();
		enemy = respawnObject.GetComponent<DB_Boss>().boss[enemykind];
		mycollider = base.GetComponent<Collider>();
		float shuraHp = EndgameModes.BossHpMultiplier;
		float shuraAtk = EndgameModes.BossAtkMultiplier;
		float shuraSpd = EndgameModes.BossSpeedMultiplier;
		maxhp = (short)Mathf.Clamp(Mathf.RoundToInt((float)enemy._maxhp * plusmaxhp * shuraHp), 1, short.MaxValue);
		power[0] = (short)Mathf.Clamp(Mathf.RoundToInt((float)enemy._power1 * pluspower * shuraAtk), 1, short.MaxValue);
		power[1] = (short)Mathf.Clamp(Mathf.RoundToInt((float)enemy._power2 * pluspower * shuraAtk), 1, short.MaxValue);
		power[2] = (short)Mathf.Clamp(Mathf.RoundToInt((float)enemy._power3 * pluspower * shuraAtk), 1, short.MaxValue);
		haveExp += enemy._haveExp * (EndgameModes.ShuraEnabled ? 1.4f : 1f);
		block += enemy._block;
		runspeed = enemy._runspeed * shuraSpd;
		turnspeed = enemy._turnspeed * shuraSpd;
		firerange1 = enemy._firerange1;
		firerange2 = enemy._firerange2;
		firerange3 = enemy._firerange3;
		dash[0] = enemy._dash1;
		dash[1] = enemy._dash2;
		dash[2] = enemy._dash3;
		moving_atk[0] = enemy._moving_atk1;
		moving_atk[1] = enemy._moving_atk2;
		moving_atk[2] = enemy._moving_atk3;
		attach_weaponEf[0] = enemy._attach_ef1;
		attach_weaponEf[1] = enemy._attach_ef2;
		attach_weaponEf[2] = enemy._attach_ef3;
		collideroff[0] = enemy._collideroff1;
		collideroff[1] = enemy._collideroff2;
		collideroff[2] = enemy._collideroff3;
		myanimation["b_move"].speed = enemy._speed_move * shuraSpd;
		myanimation["b_down"].speed = enemy._speed_down;
		myanimation["b_attack1"].speed = enemy._speed_b_attack1 * shuraSpd;
		myanimation["b_attack1_i"].speed = enemy._speed_b_attack1_i * shuraSpd;
		myanimation["b_attack2"].speed = enemy._speed_b_attack2 * shuraSpd;
		myanimation["b_attack2_i"].speed = enemy._speed_b_attack2_i * shuraSpd;
		myanimation["b_attack3"].speed = enemy._speed_b_attack3 * shuraSpd;
		myanimation["b_attack3_i"].speed = enemy._speed_b_attack3_i * shuraSpd;
		myanimation["b_idle"].speed = enemy._speed_idle;
		myanimation["b_down"].layer = 2;
		myanimation["b_move"].layer = 1;
		myanimation["b_attack1"].layer = 1;
		myanimation["b_attack1_i"].layer = 1;
		myanimation["b_attack2"].layer = 1;
		myanimation["b_attack2_i"].layer = 1;
		myanimation["b_attack3"].layer = 1;
		myanimation["b_attack3_i"].layer = 1;
		myanimation["b_idle"].layer = 1;
		monmovestat = 0;
		originTex = monrender.material.mainTexture;
		cha1 = GameObject.FindWithTag("Player").transform;
		hp = maxhp;
		script_cha = cha1.gameObject.GetComponent<Cha_Control>();
		script_sound = GameObject.FindWithTag("sound").GetComponent<SoundEf_slash>();
		script_cam = Camera.main.GetComponent<Cam_Move>();
		script_monEf = GameObject.FindWithTag("efs_mon").GetComponent<Monster_efs>();
		hpbar = script_monEf.CreatHpbar(new Vector2(0.1f, 0.02f), false, false);
		hpbar.position = mytransform.position;
		script_hpbar = hpbar.GetComponent<Hp_bar>();
		script_hpbar.Damaged(maxhp, hp, mytransform, 0.4f, 0);
		accuracy = script_cha.hitrate;
		atk = script_cha.atk;
		script_monEf.CreatShadow(mytransform.GetChild(0), 2.2f);
		clone_arrow = (Transform)Object.Instantiate(direction_arrow, cha1.position, Quaternion.identity);
		clone_arrow.GetComponent<Renderer>().enabled = false;
		// enemykind == 0 为二阶段变身形态，出场时播放变身动画、震退玩家并无敌 3 秒
		if (enemykind == 0)
		{
			myanimation["trans"].speed = 0.25f;
			myanimation["trans"].layer = 3;
			myanimation.Play("trans");
			bosscutin = true;
			script_cam.LookTarget(mytransform, 30, 4f);
			cha1.GetComponent<Rigidbody>().AddForce(cha1.forward * -240f);
			script_cha.StopControl();
			invince = true;
			Invoke("TurnNormal", 3f);
		}
		else
		{
			InvokeRepeating("SetDir", 0.1f, 0.5f);
		}
		target = cha1;
		poiseMax = (100f + enemykind * 6f) * (EndgameModes.ShuraEnabled ? 1.25f : 1f);
		currentPoise = poiseMax;
		isBroken = false;
		breakTimeRemaining = 0f;
		CombatEnhancements.RegisterBoss(this);
	}

	/// <summary>
	/// 变身出场演出结束后解除无敌状态，启动 AI 定时决策。
	/// </summary>
	private void TurnNormal()
	{
		invince = false;
		InvokeRepeating("SetDir", 0.1f, 0.5f);
	}

	/// <summary>
	/// 处理受击碰撞：按攻击者 Layer 区分伤害与异常效果（格挡/中毒/石化/贯穿等），
	/// 并在血量跌破 30% 分段阈值时触发倒地硬直与召唤小怪。
	/// </summary>
	private void OnTriggerEnter(Collider other)
	{
		if (invince)
		{
			return;
		}
		// Layer 18 及以上为我方攻击判定层，其余层直接忽略
		int hitLayer = other.gameObject.layer;
		if (hitLayer < 18)
		{
			return;
		}
		setattackkind = true;
		accuracy = script_cha.hitrate;
		atk = script_cha.atk;
		// Layer 28（pushattack）以玩家本体位置计算击退方向，其余攻击以碰撞体位置计算
		if (hitLayer == 28)
		{
			attackdir = mytransform.position - cha1.position;
			attackdir[1] = 0f;
			attackdir = Vector3.Normalize(attackdir);
		}
		else
		{
			attackdir = mytransform.position - other.transform.position;
			attackdir[1] = 0f;
			attackdir = Vector3.Normalize(attackdir);
		}
		switch (hitLayer)
		{
		case 20: // normalattack：普攻，允许格挡判定
			other.transform.root.GetComponent<Rigidbody>().AddForce(-attackdir * 80f);
			script_cam.Hitcam();
			attackforce = 60f;
			blockrate = Random.Range(0, 100);
			if (blockrate < block - accuracy && monmovestat >= 0)
			{
				myrigidbody.AddForce(attackdir * 10f);
				script_cha.Blocked(mytransform.position);
				return;
			}
			damage = atk;
			target = cha1;
			script_monEf.CreatBlood(mytransform.position, attackdir);
			break;
		case 21: // powerattack：蓄力/重击
			script_cam.Hitcam2(1f);
			attackforce = 30f;
			damage = atk;
			target = cha1;
			script_monEf.CreatBlood_Only(mytransform.position, attackdir);
			break;
		case 22: // skillattack：技能攻击（伤害值存放在碰撞体 Rigidbody.mass 中）
			script_cam.Hitcam();
			attackforce = 10f;
			damage = other.GetComponent<Rigidbody>().mass;
			target = cha1;
			script_monEf.CreatBlood(mytransform.position, attackdir);
			break;
		case 23: // poisonattack：毒属性攻击（瞬时造成 2 倍毒伤并附加 12 秒持续中毒）
			attackforce = 10f;
			poison_damage = other.GetComponent<Rigidbody>().mass;
			damage = poison_damage * 2f;
			script_cam.Hitcam();
			poison = true;
			poison_delay = 12f;
			target = cha1;
			script_monEf.CreatBlood(mytransform.position, attackdir);
			break;
		case 24: // deathattack：石化/即死判定攻击，切至 obj 层（10）并启动石化协程
			attackforce = 0f;
			script_cam.Hitcam();
			life = false;
			petrify_rate = (float)(int)other.GetComponent<Rigidbody>().mass * 0.01f;
			base.gameObject.layer = 10;
			StartCoroutine(Petrify());
			monrender.material.mainTexture = script_monEf.attribute_tex[1];
			script_hpbar.Damaged(maxhp, hp, mytransform, 0.4f, 2);
			target = cha1;
			break;
		case 25: // generalattack：副将攻击
			attackforce = 60f;
			damage = atk;
			target = cha1;
			script_monEf.CreatBlood_Only(mytransform.position, attackdir);
			break;
		case 26: // pierceattack：贯穿/强制击倒攻击
			myanimation.Stop();
			attackforce = 10f;
			damage = other.GetComponent<Rigidbody>().mass;
			hp -= (short)damage;
			script_hpbar.Damaged(maxhp, 0, mytransform, 9f, 0);
			target = cha1;
			script_monEf.CreatBlood_Only(mytransform.position, attackdir);
			myanimation.Play("b_down");
			break;
		case 28: // pushattack：推击攻击
			attackforce = 40f;
			damage = script_cha.atk;
			script_cam.Hitcam();
			target = cha1;
			script_monEf.CreatBlood(mytransform.position, attackdir);
			break;
		case 29: // 特殊低倍率攻击（0.4 倍玩家攻击力）
			attackforce = 40f;
			damage = (float)script_cha.atk * 0.4f;
			target = cha1;
			script_monEf.CreatBlood(mytransform.position, attackdir);
			break;
		case 30:
			attackforce = 40f;
			damage = script_cha.atk;
			script_cam.Hitcam();
			target = cha1;
			script_monEf.CreatBlood(mytransform.position, attackdir);
			break;
		case 31:
			attackforce = 40f;
			damage = script_cha.atk;
			script_cam.Hitcam();
			target = cha1;
			script_monEf.CreatBlood(mytransform.position, attackdir);
			break;
		case 18:
			attackforce = 40f;
			damage = script_cha.atk;
			script_cam.Hitcam();
			target = cha1;
			script_monEf.CreatBlood(mytransform.position, attackdir);
			break;
		case 19:
			attackforce = 40f;
			damage = script_cha.atk;
			script_cam.Hitcam();
			target = cha1;
			script_monEf.CreatBlood(mytransform.position, attackdir);
			break;
		}
		if (!life)
		{
			script_sound.SoundOn(1);
			myanimation.Stop();
			return;
		}
		script_sound.SoundOn(1);
		// 以 30% 最大血量为一个分段，受击后若跨越当前分段阈值则触发倒地硬直并召唤 4 只小怪
		int staggerHpStep = (int)((float)maxhp * 0.3f);
		int staggerSegmentIndex = hp / staggerHpStep;
		if (hp == maxhp)
		{
			staggerSegmentIndex--;
		}
		// 结算破防 1.5x 易伤 + 战魂赐福伤害倍率 + 天雷引追加雷击
		float boonMul = RogueliteBoons.GetOutgoingDamageMultiplier(
			hp < maxhp * 0.4f,
			isBroken,
			CombatEnhancements.ComboCount,
			CombatEnhancements.IsPerfectDodgeBuffActive,
			CombatEnhancements.IsSwiftSwapBuffActive
		);
		float breakMul = isBroken ? 1.5f : 1f;
		bool isHeavyOrSkillHit = (hitLayer == 21 || hitLayer == 22 || hitLayer == 23 || hitLayer == 26);
		bool goldenCounterHit = isCounterableWindup && isHeavyOrSkillHit;
		float counterMul = goldenCounterHit ? 1.35f : 1f;
		damage = Mathf.Max(1f, damage * boonMul * breakMul * counterMul);
		int thunderBonus = RogueliteBoons.TryTriggerThunderBonusDamage((int)damage, isHeavyOrSkillHit);
		if (thunderBonus > 0)
		{
			damage += thunderBonus;
		}

		hp -= (short)damage;
		CombatTelegraphAndFlash.TriggerHitFlash(monrender, goldenCounterHit ? 0.11f : 0.06f);
		if (goldenCounterHit)
		{
			isCounterableWindup = false;
			ApplyPoisePercentDamage(0.35f);
			CombatEnhancements.NotifyGoldenCounter(mytransform.position, false);
		}
		else
		{
			float basePoiseDmg = (hitLayer == 21) ? 22f : ((hitLayer == 22 || hitLayer == 23 || hitLayer == 26) ? 18f : 6f);
			if (CombatEnhancements.IsPerfectDodgeBuffActive)
			{
				basePoiseDmg *= 1.4f;
			}
			ApplyPoiseDamage(basePoiseDmg * RogueliteBoons.GetPoiseDamageMultiplier(CombatEnhancements.IsSwiftSwapBuffActive));
		}

		// Boss 血量首次跌破 50% 时触发「狂暴二阶段觉醒」（提速 +12% + 绯红冲击波 + 音乐提速）
		if (!enragedPhaseTriggered && !EndgameModes.TrainingModeActive && life && hp > 0 && hp <= maxhp * 0.5f)
		{
			TriggerPhaseTwoEnrage();
		}

		bool isHeavyBossHit = (hitLayer == 21 || hitLayer == 22 || hitLayer == 26 || goldenCounterHit || hp < staggerHpStep * staggerSegmentIndex);
		bool lethalInRealCombat = !EndgameModes.TrainingModeActive && hp <= 0;
		CombatEnhancements.RegisterHit((int)damage, isHeavyBossHit, true, lethalInRealCombat);
		script_monEf.SetDamageNum(mytransform.position, (short)damage, attackdir);
		if (EndgameModes.TrainingModeActive && hp <= 1)
		{
			hp = maxhp;
			script_hpbar.Damaged(maxhp, hp, mytransform, 0.4f, -1);
			return;
		}
		script_hpbar.Damaged(maxhp, hp, mytransform, 0.4f, -1);
		if (hp <= 0 && life)
		{
			Dead(2);
		}
		else if (!EndgameModes.TrainingModeActive && hp < staggerHpStep * staggerSegmentIndex)
		{
			attackforce = 300f;
			myanimation.Stop();
			myanimation.Play("b_down");
			script_spawn.Summon(4, mytransform.position);
			if ((bool)clone_weapon[currentAtk])
			{
				clone_weapon[currentAtk].gameObject.SetActive(false);
				clone_weapon[currentAtk].position = Vector3.one * 8f;
			}
			if (ef_secondweapon != null)
			{
				ef_secondweapon.gameObject.SetActive(false);
			}
			myaudio.clip = snd_scream;
			myaudio.Play();
		}
		else
		{
			attackforce = 100f;
		}
		myrigidbody.AddForce(attackdir * attackforce);
	}

	/// <summary>
	/// 抓取受控回调占位方法（Boss 不受抓取影响）。
	/// </summary>
	public void Grabed()
	{
	}

	/// <summary>
	/// 根据 0-based 关卡索引设置 Boss 等级，并按分段公式计算血量、攻击力、格挡与经验加成。
	/// </summary>
	public void SetLevel(short _level)
	{
		level = (short)(_level + 1);
		plusmaxhp = 0.55f * ((float)level / 3f) + 0.5f;
		// 攻击力倍率按等级分三档：>=61 级高阶增长、31~60 级固定 2.5 倍、<31 级基础线性增长
		if (level >= 61)
		{
			pluspower = 0.05f * ((float)level / 3f) + 3.5f;
		}
		else if (level >= 31)
		{
			pluspower = 2.5f;
		}
		else
		{
			pluspower = 0.05f * ((float)level / 3f) + 0.8f;
		}
		block += (short)((float)level * 0.5f);
		haveExp += level;
		hp = maxhp;
	}

	/// <summary>
	/// 石化持续协程：定身 2.5 秒后按 petrify_rate 判定直接击杀，未命中则恢复 unit 层（8）与原始贴图。
	/// </summary>
	public IEnumerator Petrify()
	{
		int petrifyRoll = Random.Range(0, 100);
		yield return new WaitForSeconds(2.5f);
		if (petrify_rate > (float)petrifyRoll)
		{
			Dead(0);
			yield break;
		}
		base.gameObject.layer = 8;
		mytransform.Find("mon").GetComponent<Renderer>().sharedMaterial.mainTexture = originTex;
		life = true;
		script_hpbar.Damaged(maxhp, hp, mytransform, 0.4f, 0);
	}

	/// <summary>
	/// 处理 Boss 死亡：掉落武器、销毁相关对象并结算经验/宝箱/击杀记录；
	/// 若为变身前形态（enemykind == 9）则原地召唤二阶段 Boss。
	/// </summary>
	public void Dead(int _kind)
	{
		CombatEnhancements.UnregisterBoss(this);
		CombatTelegraphAndFlash.HideTelegraph(mytransform);
		monmovestat = -4;
		life = false;
		script_hpbar.FreeSelect();
		if (weapon != null)
		{
			weapon.parent = null;
			weapon.GetComponent<WeaponDrop>().Drop(true);
		}
		script_sound.SoundOn(4);
		Object.Destroy(base.gameObject);
		Object.Destroy(hpbar.gameObject);
		Object.Destroy(clone_arrow.gameObject);
		for (int i = 0; i < 3; i++)
		{
			if (clone_weapon[i] != null)
			{
				Object.Destroy(clone_weapon[i].gameObject);
			}
		}
		if (ef_secondweapon != null)
		{
			Object.Destroy(ef_secondweapon.gameObject);
		}
		// enemykind == 9 为二阶段变身前形态，死亡后不结算通关奖励而是直接切换为 boss[0]
		if (enemykind != 9)
		{
			script_cha.GainExp(haveExp);
			script_monEf.EnemyDead(_kind, mytransform.position, originTex, Vector3.one * 2.5f, attackdir);
			script_monEf.SetItemBox(level, mytransform.position);
			script_spawn.BossKill(enemykind);
		}
		else
		{
			script_spawn.ChangeBoss(mytransform.position, mytransform.rotation);
		}
	}

	/// <summary>
	/// 攻击动画事件回调：开启副武器伤害判定并触发受击震屏。
	/// </summary>
	public void Impact2()
	{
		ef_secondweapon.GetComponent<WeaponDamage>().PressDamage(power[currentAtk]);
		ef_secondweapon.gameObject.SetActive(true);
		script_cam.Hitcam();
	}

	/// <summary>
	/// 攻击动画事件回调：开启副武器伤害判定（无震屏）。
	/// </summary>
	public void Impact()
	{
		ef_secondweapon.GetComponent<WeaponDamage>().PressDamage(power[currentAtk]);
		ef_secondweapon.gameObject.SetActive(true);
	}

	/// <summary>
	/// 定时 AI 决策（每 0.5 秒调用）：检测与目标距离、首次靠近时播放 Boss 切入特写、
	/// 在攻击射程内随机选择三套招式（b_attack1~3）或远离时开启方向指示箭头追击。
	/// </summary>
	public void SetDir()
	{
		if (!life)
		{
			return;
		}
		if (EndgameModes.TrainingModeActive)
		{
			bosscutin = true;
			if (!EndgameModes.TrainingSparringEnabled)
			{
				showme = false;
				if (clone_arrow != null) clone_arrow.GetComponent<Renderer>().enabled = false;
				attackstart = false;
				isCounterableWindup = false;
				if (!isBroken && !myanimation.IsPlaying("b_down"))
				{
					myanimation.CrossFade("b_idle");
				}
				return;
			}
		}
		if (behaviour_delay < 0f && bosscutin)
		{
			behaviour = Random.Range(0, 6);
			if (behaviour == 0)
			{
				myaudio.clip = snd_move;
				myaudio.Play();
			}
			behaviour_delay = 1f;
		}
		if (target.position.y > 2f)
		{
			target = cha1;
		}
		attackrange = Vector3.Distance(mytransform.position, target.position);
		if (!bosscutin && attackrange < 0.7f)
		{
			script_spawn.BossCutin(enemykind);
			bosscutin = true;
			script_cam.LookTarget(mytransform, 30, 0f);
		}
		directionVector = target.position - mytransform.position;
		directionVector[1] = 0f;
		directionVector = Vector3.Normalize(directionVector);
		chamovestat = script_cha.chamovestat;
		if (attackrange < firerange3)
		{
			showme = false;
			clone_arrow.GetComponent<Renderer>().enabled = false;
			if (attackstart)
			{
				return;
			}
			if (chamovestat < 50 && monmovestat >= 0)
			{
				if (setattackkind)
				{
					atkkind = (short)Random.Range(0, 3);
					setattackkind = false;
				}
				if (atkkind == 2)
				{
					if (attackrange < firerange3)
					{
						myanimation.Play("b_attack3");
						attack_impact = myanimation.PlayQueued("b_attack3_i", QueueMode.CompleteOthers);
						attack_impact.speed = myanimation["b_attack3_i"].speed;
						attack_impact.layer = 1;
						attack_impact = myanimation.PlayQueued("b_idle", QueueMode.CompleteOthers);
						attack_impact.speed = myanimation["b_idle"].speed;
						attack_impact.layer = 1;
						currentAtk = 2;
						setattackkind = true;
					}
					else
					{
						myanimation.CrossFade("b_move");
					}
				}
				else if (atkkind == 1)
				{
					if (attackrange < firerange2)
					{
						myanimation.Play("b_attack2");
						attack_impact = myanimation.PlayQueued("b_attack2_i", QueueMode.CompleteOthers);
						attack_impact.speed = myanimation["b_attack2_i"].speed;
						attack_impact.layer = 1;
						attack_impact = myanimation.PlayQueued("b_idle", QueueMode.CompleteOthers);
						attack_impact.speed = myanimation["b_idle"].speed;
						attack_impact.layer = 1;
						currentAtk = 1;
						setattackkind = true;
					}
					else
					{
						myanimation.CrossFade("b_move");
					}
				}
				else if (attackrange < firerange1)
				{
					myanimation.Play("b_attack1");
					attack_impact = myanimation.PlayQueued("b_attack1_i", QueueMode.CompleteOthers);
					attack_impact.speed = myanimation["b_attack1_i"].speed;
					attack_impact.layer = 1;
					attack_impact = myanimation.PlayQueued("b_idle", QueueMode.CompleteOthers);
					attack_impact.speed = myanimation["b_idle"].speed;
					attack_impact.layer = 1;
					currentAtk = 0;
					setattackkind = true;
				}
				else
				{
					myanimation.CrossFade("b_move");
				}
				attackstart = true;
			}
			else if (!attackstart)
			{
				myanimation.CrossFade("b_idle");
				behaviour = 4;
				behaviour_delay = 1f;
			}
		}
		else if (!attackstart)
		{
			if (behaviour >= 5)
			{
				myanimation.CrossFade("b_idle");
			}
			else
			{
				myanimation.CrossFade("b_move");
			}
			showme = true;
			clone_arrow.GetComponent<Renderer>().enabled = true;
		}
	}

	/// <summary>
	/// 每帧更新 Boss 动画驱动状态机（倒地、攻击前摇/判定帧与武器特效生成、追击移动）、
	/// 屏幕外指示箭头位置以及中毒持续扣血计时。
	/// </summary>
	private void Update()
	{
		if (!life)
		{
			CombatTelegraphAndFlash.HideTelegraph(mytransform);
			return;
		}
		if (isBroken)
		{
			breakTimeRemaining -= Time.deltaTime;
			if (breakTimeRemaining <= 0f)
			{
				isBroken = false;
				breakTimeRemaining = 0f;
				currentPoise = poiseMax;
			}
		}
		behaviour_delay -= Time.deltaTime;
		if (myanimation.IsPlaying("trans"))
		{
			CombatTelegraphAndFlash.HideTelegraph(mytransform);
			return;
		}
		if (myanimation.IsPlaying("b_down"))
		{
			// 倒地硬直状态
			CombatTelegraphAndFlash.HideTelegraph(mytransform);
			isCounterableWindup = false;
			counterWarningFired = false;
			monmovestat = -1;
		}
		else if (myanimation.IsPlaying("b_attack1") || myanimation.IsPlaying("b_attack2") || myanimation.IsPlaying("b_attack3"))
		{
			// 攻击前摇阶段（monmovestat = 11）：转向目标、按配置关闭碰撞体（跳攻）及延时前移，并在地面投射红色或金光破招预警
			impact = false;
			if (directionVector != Vector3.zero)
			{
				lookrotation = Quaternion.LookRotation(directionVector);
			}
			mytransform.rotation = Quaternion.Lerp(mytransform.rotation, lookrotation, Time.deltaTime * turnspeed);
			string windupClip = (currentAtk == 0) ? "b_attack1" : ((currentAtk == 1) ? "b_attack2" : "b_attack3");
			AnimationState windupState = myanimation[windupClip];
			float windupProgress = (windupState != null) ? Mathf.Clamp01(windupState.normalizedTime) : 0.5f;
			float curRange = (currentAtk == 0) ? firerange1 : ((currentAtk == 1) ? firerange2 : firerange3);

			// 重招（b_attack3）或二阶段狂暴下的 b_attack2 设为「金光可反制重击」
			bool goldenMove = (currentAtk == 2) || (enragedPhaseTriggered && currentAtk == 1);
			isCounterableWindup = goldenMove && !isBroken;
			if (isCounterableWindup && !counterWarningFired)
			{
				counterWarningFired = true;
				CombatEvents.RaiseGoldenCounterWarning();
			}

			if (dash[currentAtk] > 0)
			{
				CombatTelegraphAndFlash.UpdateLaneTelegraph(mytransform, mytransform.position, mytransform.forward, 0.42f, Mathf.Max(0.85f, curRange * 1.9f), windupProgress, isCounterableWindup);
			}
			else
			{
				CombatTelegraphAndFlash.UpdateCircleTelegraph(mytransform, mytransform.position + mytransform.forward * (curRange * 0.28f), Mathf.Max(0.32f, curRange * 0.85f), windupProgress, true, isCounterableWindup);
			}
			if (monmovestat != 11)
			{
				if (collideroff[currentAtk] && !jump)
				{
					mycollider.enabled = false;
					jump = true;
				}
				if (attach_weaponEf[currentAtk] == 2)
				{
					ef_secondweapon.gameObject.SetActive(true);
				}
			}
			if (moving_atk[currentAtk] != Vector2.zero)
			{
				if (m_atk_delay > moving_atk[currentAtk].x)
				{
					mytransform.position += directionVector * Time.deltaTime * moving_atk[currentAtk].y;
				}
				else
				{
					m_atk_delay += Time.deltaTime;
				}
			}
			monmovestat = 11;
		}
		else if (myanimation.IsPlaying("b_attack1_i") || myanimation.IsPlaying("b_attack2_i") || myanimation.IsPlaying("b_attack3_i"))
		{
			// 攻击出手/判定阶段（monmovestat = 12）：首帧关闭预警并施加前冲力、生成或复用武器伤害特效
			CombatTelegraphAndFlash.HideTelegraph(mytransform);
			monmovestat = 12;
			if (!impact)
			{
				if (jump)
				{
					mycollider.enabled = true;
					jump = false;
				}
				myrigidbody.AddForce(mytransform.forward * dash[currentAtk]);
				impact = true;
				Vector3 weaponEffectPosition = mytransform.position + Vector3.up * ef_weapon[currentAtk].localPosition.y + mytransform.forward * ef_weapon[currentAtk].localPosition.z + mytransform.right * ef_weapon[currentAtk].localPosition.x;
				Quaternion weaponEffectRotation = Quaternion.Euler(ef_weapon[currentAtk].eulerAngles.x, ef_weapon[currentAtk].eulerAngles.y + mytransform.eulerAngles.y, ef_weapon[currentAtk].eulerAngles.z);
				if (clone_weapon[currentAtk] == null)
				{
					clone_weapon[currentAtk] = (Transform)Object.Instantiate(ef_weapon[currentAtk], weaponEffectPosition, weaponEffectRotation);
					clone_weapon[currentAtk].gameObject.SetActive(true);
					clone_weapon[currentAtk].GetComponent<WeaponDamage>().PressDamage(power[currentAtk]);
					// attach_weaponEf >= 1 时特效跟随 Boss，== 2 时同步设置副武器伤害
					if (attach_weaponEf[currentAtk] >= 1)
					{
						clone_weapon[currentAtk].parent = mytransform;
						if (attach_weaponEf[currentAtk] == 2)
						{
							ef_secondweapon.GetComponent<WeaponDamage>().PressDamage(power[currentAtk]);
						}
					}
				}
				else
				{
					clone_weapon[currentAtk].position = weaponEffectPosition;
					clone_weapon[currentAtk].rotation = weaponEffectRotation;
					clone_weapon[currentAtk].gameObject.SetActive(true);
				}
				m_atk_delay = 0f;
				// 将 Y 坐标归零贴合地面
				mytransform.position = Vector3.right * mytransform.position.x + Vector3.forward * mytransform.position.z;
			}
		}
		else if (myanimation.IsPlaying("b_move"))
		{
			CombatTelegraphAndFlash.HideTelegraph(mytransform);
			isCounterableWindup = false;
			counterWarningFired = false;
			attackstart = false;
			monmovestat = 1;
			mytransform.position += directionVector * Time.deltaTime * runspeed;
			if (directionVector != Vector3.zero)
			{
				lookrotation = Quaternion.LookRotation(directionVector);
			}
			mytransform.rotation = Quaternion.Lerp(mytransform.rotation, lookrotation, Time.deltaTime * 3f);
		}
		else
		{
			isCounterableWindup = false;
			counterWarningFired = false;
			monmovestat = 1;
			attackstart = false;
		}
		// Boss 超出远程射程时，在玩家周围显示指向 Boss 的引导箭头
		if (showme)
		{
			arrowTargetVector = Vector3.Normalize(mytransform.position - cha1.position);
			if (arrowTargetVector != Vector3.zero)
			{
				clone_arrow.rotation = Quaternion.LookRotation(arrowTargetVector);
			}
			arrowTargetVector = cha1.position + Vector3.up * 0.02f + arrowTargetVector * 0.3f;
			clone_arrow.position = Vector3.Lerp(clone_arrow.position, arrowTargetVector, Time.deltaTime * 4f);
			clone_arrow.GetComponent<Renderer>().enabled = true;
			chamovestat = 0;
		}
		if (!poison)
		{
			return;
		}
		// 中毒持续扣血：每秒整秒切换时结算一次毒伤，结束时还原血条颜色
		poison_delay -= Time.deltaTime;
		if (poison_delay < 0f)
		{
			poison = false;
			script_hpbar.Damaged(maxhp, hp, mytransform, 0.4f, 0);
		}
		else if ((short)poison_delay != old_delay)
		{
			hp -= (short)poison_damage;
			script_hpbar.Damaged(maxhp, hp, mytransform, 0.4f, 1);
			old_delay = (short)poison_delay;
			if (hp <= 0)
			{
				if (EndgameModes.TrainingModeActive)
				{
					hp = maxhp;
					script_hpbar.Damaged(maxhp, hp, mytransform, 0.4f, 0);
				}
				else
				{
					Dead(1);
				}
			}
		}
	}
}
