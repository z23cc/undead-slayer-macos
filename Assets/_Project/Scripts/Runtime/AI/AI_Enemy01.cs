using System.Collections;
using UnityEngine;

/// <summary>
/// 常规关卡敌方小怪核心 AI 控制器，负责怪物属性初始化与等级成长、各属性攻击受击与异常状态、
/// 抓取处决连段、追击/攻击状态机以及最后一只敌人的屏幕外方位指引。
/// </summary>
public class AI_Enemy01 : MonoBehaviour, IGrabbable
{
	public int enemykind;

	public Transform ef_weapon;

	public short monmovestat;

	private AudioClip snd_move;

	public AudioClip snd_attack;

	public Transform direction_arrow;

	private Transform clone_weapon;

	private Transform clone_arrow;

	private Transform cha1;

	private Transform target;

	private Transform target_onlyone;

	private Transform hpbar;

	private Texture originTex;

	private bool life = true;

	private bool pierce;

	private bool impact;

	private bool attackstart;

	private bool attach_weaponEf;

	private bool showme;

	private bool lastmon;

	private bool targetreset;

	private short kind;

	private int shadow_index;

	private bool target_fix;

	private bool poison;

	private float poison_delay;

	private float magnitude_behitdir;

	private short old_delay;

	private float poison_damage;

	private int petrify_rate;

	private float movespeed;

	private float behaviour_delay = 2f;

	private float hpbar_height;

	private int behaviour;

	private short hp;

	private short level;

	private short maxhp;

	private short power;

	private float haveExp;

	private short block;

	private short sizekind;

	private float runspeed;

	private float backspeed;

	private float firerange;

	private float moving_atk;

	private int grabstyle;

	private bool grabed;

	private bool downhigh;

	private bool risedrop;

	private float f_risefactor;

	private int chamovestat;

	private Vector3 directionVector;

	private Vector3 attackstartVector;

	private Vector3 attackdir;

	private float damage;

	private int accuracy;

	private float speed_idle;

	private float attackrange = 5f;

	private short dash;

	private Cha_Control script_cha;

	private SoundEf_slash script_sound;

	private Cam_Move script_cam;

	private Hp_bar script_hpbar;

	private Monster_efs script_monEf;

	private AnimationState bethrust;

	private AnimationState bekicked;

	private AnimationState attack_impact;

	private AnimationState getup;

	private Quaternion lookrotation;

	private float attackforce;

	private int playkind;

	private Transform mytransform;

	private Animation myanimation;

	private AudioSource myaudio;

	private Rigidbody myrigidbody;

	private Collider mycollider;

	private Renderer monrender;

	private short att_status;

	private monster enemy;

	/// <summary>
	/// 缓存自身常用组件及场景中的怪物特效管理器引用。
	/// </summary>
	private void Awake()
	{
		mytransform = base.transform;
		myanimation = base.GetComponent<Animation>();
		myaudio = base.GetComponent<AudioSource>();
		myrigidbody = base.GetComponent<Rigidbody>();
		mycollider = base.GetComponent<Collider>();
		script_monEf = GameObject.FindWithTag("efs_mon").GetComponent<Monster_efs>();
	}

	/// <summary>
	/// 从怪物数据库加载基础数值、配置动画层级与播放速度，并绑定血条与脚底阴影。
	/// </summary>
	private void OnDestroy()
	{
		CombatEnhancements.UnregisterEnemy(this);
		CombatTelegraphAndFlash.HideTelegraph(mytransform);
	}

	private void Start()
	{
		enemy = GameObject.FindWithTag("Respawn").GetComponent<DB_Monster>().enemy[enemykind];
		float shuraHp = EndgameModes.EnemyHpMultiplier;
		float shuraAtk = EndgameModes.EnemyAtkMultiplier;
		float shuraSpd = EndgameModes.EnemySpeedMultiplier;
		maxhp = (short)Mathf.Clamp(Mathf.RoundToInt((float)(maxhp + enemy._maxhp) * shuraHp), 1, short.MaxValue);
		power = (short)Mathf.Clamp(Mathf.RoundToInt((float)(power + enemy._power) * shuraAtk), 1, short.MaxValue);
		haveExp += enemy._haveExp * (EndgameModes.ShuraEnabled ? 1.3f : 1f);
		block += enemy._block;
		sizekind = enemy._sizekind;
		runspeed = enemy._runspeed * shuraSpd;
		backspeed = enemy._backspeed * shuraSpd;
		firerange = enemy._firerange;
		moving_atk = enemy._moving_atk;
		kind = enemy._kind;
		dash = enemy._dash;
		attach_weaponEf = enemy._attach_ef;
		myanimation["move"].speed = enemy._speed_move * shuraSpd;
		myanimation["down"].speed = 0.24f;
		myanimation["down_high"].speed = 0.28f;
		myanimation["m_attack1"].speed = enemy._speed_m_attack1 * shuraSpd;
		myanimation["m_attack1_i"].speed = enemy._speed_m_attack1_i * shuraSpd;
		myanimation["idle"].speed = enemy._speed_idle - 0.05f;
		speed_idle = myanimation["idle"].speed;
		myanimation["down"].layer = 2;
		myanimation["down_high"].layer = 2;
		myanimation["move"].layer = 0;
		myanimation["m_attack1"].layer = 1;
		myanimation["m_attack1_i"].layer = 1;
		myanimation["idle"].layer = 0;
		monmovestat = 0;
		monrender = mytransform.GetChild(1).GetComponent<Renderer>();
		cha1 = GameObject.FindWithTag("Player").transform;
		originTex = monrender.material.mainTexture;
		InvokeRepeating("SetDir", 0.1f, 0.5f);
		script_cha = cha1.GetComponent<Cha_Control>();
		script_sound = GameObject.FindWithTag("sound").GetComponent<SoundEf_slash>();
		script_cam = Camera.main.GetComponent<Cam_Move>();
		hp = maxhp;
		accuracy = script_cha.hitrate;
		snd_move = script_monEf.snd_move[Random.Range(0, 3)];
		hpbar = script_monEf.SetHpbar();
		hpbar.position = mytransform.position;
		hpbar_height = 0.1f + (float)sizekind * 0.005f;
		script_hpbar = hpbar.GetComponent<Hp_bar>();
		script_hpbar.Damaged(maxhp, hp, mytransform, hpbar_height, 0);
		shadow_index = script_monEf.CreatShadow(mytransform.GetChild(0), 1f);
		CombatEnhancements.RegisterEnemy(this);
	}

	/// <summary>
	/// 响应玩家、副将或技能碰撞体的受击触发，按碰撞 Layer 分发伤害、击退、格挡及属性异常效果。
	/// </summary>
	private void OnTriggerEnter(Collider other)
	{
		int hitLayer = other.gameObject.layer;
		// 被抓取、已死亡或非攻击碰撞层（Layer < 18）直接忽略
		if (grabed || !life || hitLayer < 18)
		{
			return;
		}
		accuracy = script_cha.hitrate;
		downhigh = script_cha.attack_rising;
		if (hitLayer == 28)
		{
			// 击退类攻击（Layer 28）以玩家位置为基准计算水平击飞方向
			attackdir = mytransform.position - cha1.position;
			attackdir[1] = 0f;
			attackdir = Vector3.Normalize(attackdir);
		}
		else
		{
			attackdir = mytransform.position - other.transform.position;
			attackdir[1] = 0f;
			magnitude_behitdir = attackdir.magnitude;
			// 距离极近时放大击退向量（1.6 倍），避免贴身受击击退不足
			if (magnitude_behitdir < 0.08f)
			{
				attackdir = attackdir / magnitude_behitdir * 1.6f;
			}
			else
			{
				attackdir /= magnitude_behitdir;
			}
		}
		switch (hitLayer)
		{
		case 20:
		{
			// Layer 20：普通攻击（支持格挡判定）
			attackforce = 40f;
			int blockRoll = Random.Range(0, 100);
			if (blockRoll < block - accuracy && monmovestat >= 0)
			{
				script_cha.Blocked(mytransform.position);
				myrigidbody.AddForce(attackdir * 10f);
				return;
			}
			damage = script_cha.atk;
			script_cam.Hitcam();
			target = cha1;
			script_monEf.CreatBlood(mytransform.position, attackdir);
			break;
		}
		case 21:
			// Layer 21：重击/强攻（强制高浮空倒地与强震屏）
			attackforce = 30f;
			damage = script_cha.atk;
			script_cam.Hitcam2(1f);
			downhigh = true;
			target = cha1;
			script_monEf.CreatBlood_Only(mytransform.position, attackdir);
			break;
		case 22:
			// Layer 22：技能攻击（伤害值编码在攻击碰撞体的 Rigidbody.mass 中）
			attackforce = 10f;
			damage = other.GetComponent<Rigidbody>().mass;
			script_cam.Hitcam();
			downhigh = true;
			target = cha1;
			script_monEf.CreatBlood_Only(mytransform.position, attackdir);
			break;
		case 23:
			// Layer 23：毒属性攻击（mass 为每秒毒伤，瞬时伤害为 50 倍，持续 5 秒）
			attackforce = 10f;
			poison_damage = other.GetComponent<Rigidbody>().mass;
			damage = poison_damage * 50f;
			script_cam.Hitcam();
			downhigh = true;
			poison = true;
			poison_delay = 5f;
			target = cha1;
			script_monEf.CreatBlood_Only(mytransform.position, attackdir);
			break;
		case 24:
			// Layer 24：石化/即死攻击（切换至 Layer 10 屏蔽后续受击，2.5 秒后按 mass 概率即死）
			attackforce = 0f;
			script_cam.Hitcam();
			life = false;
			petrify_rate = (int)other.GetComponent<Rigidbody>().mass;
			base.gameObject.layer = 10;
			StartCoroutine(Petrify());
			monrender.material.mainTexture = script_monEf.attribute_tex[1];
			target = cha1;
			script_hpbar.Damaged(maxhp, hp, mytransform, hpbar_height, 2);
			break;
		case 25:
			// Layer 25：副将/友军武将攻击（高击退，不挑空）
			attackforce = 60f;
			damage = script_cha.atk;
			target = cha1;
			script_monEf.CreatBlood_Only(mytransform.position, attackdir);
			downhigh = false;
			break;
		case 26:
			// Layer 26：穿刺攻击（禁碰撞并播放 4 秒穿刺硬直）
			myanimation.AddClip(script_monEf.pierce, "pierced");
			myanimation["pierced"].speed = 0.3f;
			StartCoroutine(Pierced());
			attackforce = 0f;
			pierce = true;
			life = false;
			if (mycollider != null)
			{
				mycollider.enabled = false;
			}
			damage = other.GetComponent<Rigidbody>().mass;
			hp -= (short)damage;
			target = cha1;
			script_hpbar.Damaged(maxhp, 0, mytransform, 9f, 0);
			script_monEf.CreatBlood_Only(mytransform.position, attackdir);
			break;
		case 27:
			// Layer 27：嘲讽/聚怪攻击（临时将仇恨目标切向碰撞体，一次攻击后复位为玩家）
			attackforce = 10f;
			damage = other.GetComponent<Rigidbody>().mass;
			target = other.transform;
			script_monEf.CreatBlood_Only(mytransform.position, attackdir);
			targetreset = true;
			downhigh = false;
			break;
		case 28:
			// Layer 28：击退攻击
			attackforce = 40f;
			damage = script_cha.atk;
			script_cam.Hitcam();
			target = cha1;
			script_monEf.CreatBlood(mytransform.position, attackdir);
			break;
		case 29:
			// Layer 29：挑空浮空攻击（首次挑空赋予 3.4 升力并随机旋转，空中追击重置为 0.6）
			attackforce = 0f;
			damage = (float)script_cha.atk * 0.4f;
			downhigh = false;
			if (risedrop)
			{
				f_risefactor = 0.6f;
			}
			else
			{
				mytransform.rotation = Random.rotation;
				f_risefactor = 3.4f;
			}
			risedrop = true;
			target = cha1;
			script_monEf.CreatBlood_Only(mytransform.position, attackdir);
			break;
		case 30:
			// Layer 30：火属性攻击（非冰冻状态时施加灼烧 att_status = 1）
			attackforce = 40f;
			damage = script_cha.atk;
			script_cam.Hitcam();
			target = cha1;
			if (att_status != 2)
			{
				monrender.material.mainTexture = script_monEf.attribute_tex[0];
				script_monEf.CreatBlood(mytransform.position, attackdir);
				InvokeRepeating("BurnDamage", 0.5f, 1f);
				StartCoroutine(Burn());
				att_status = 1;
			}
			break;
		case 31:
			// Layer 31：冰属性攻击（非灼烧且非高浮空倒地时施加冰冻 att_status = 2）
			attackforce = 40f;
			downhigh = false;
			damage = script_cha.atk;
			script_cam.Hitcam();
			target = cha1;
			if (att_status != 1 && !myanimation.IsPlaying("down_high"))
			{
				myanimation.enabled = false;
				monrender.material.mainTexture = script_monEf.attribute_tex[1];
				script_monEf.CreatBlood(mytransform.position, attackdir);
				StartCoroutine(Freeze((short)damage));
				att_status = 2;
			}
			break;
		case 18:
			// Layer 18：雷属性攻击（施加感电 att_status = 3，高频打断僵直）
			attackforce = 40f;
			damage = script_cha.atk;
			script_cam.Hitcam();
			target = cha1;
			if (att_status != 3)
			{
				monrender.material.mainTexture = script_monEf.attribute_tex[2];
				script_monEf.CreatBlood(mytransform.position, attackdir);
				InvokeRepeating("ShockDamage", 0.5f, 0.1f);
				StartCoroutine(Shock((short)damage));
				att_status = 3;
			}
			break;
		case 19:
			// Layer 19：暗属性攻击（施加致盲/恐惧 att_status = 4，迫使背离目标逃跑）
			attackforce = 40f;
			damage = script_cha.atk;
			script_cam.Hitcam();
			target = cha1;
			if (att_status != 4)
			{
				monrender.material.mainTexture = script_monEf.attribute_tex[3];
				script_monEf.CreatBlood(mytransform.position, attackdir);
				StartCoroutine(Darken());
				att_status = 4;
			}
			break;
		}
		movespeed = 0f;
		script_sound.SoundOn(1);
		if (!life)
		{
			if (pierce)
			{
				myanimation.Play("pierced");
				pierce = false;
			}
			else
			{
				myanimation.Stop();
			}
		}
		else
		{
			myanimation.Stop();
			if (downhigh)
			{
				mytransform.Rotate(0f, Random.Range(0, 360), 0f);
				myanimation.Play("down_high");
			}
			else
			{
				myanimation.Play("down");
			}
			myrigidbody.AddForce(attackdir * attackforce);
			if (directionVector == Vector3.zero)
			{
				directionVector = -Vector3.forward;
			}
			float boonMul = RogueliteBoons.GetOutgoingDamageMultiplier(
				hp < maxhp * 0.4f,
				false,
				CombatEnhancements.ComboCount,
				CombatEnhancements.IsPerfectDodgeBuffActive,
				CombatEnhancements.IsSwiftSwapBuffActive
			);
			damage = Mathf.Max(1f, damage * boonMul);
			bool isHeavyHit = (hitLayer == 21 || hitLayer == 22 || hitLayer == 26 || hitLayer == 29);
			int thunderBonus = RogueliteBoons.TryTriggerThunderBonusDamage((int)damage, isHeavyHit);
			if (thunderBonus > 0)
			{
				damage += thunderBonus;
			}
			hp -= (short)damage;
			CombatTelegraphAndFlash.TriggerHitFlash(monrender, 0.05f);
			CombatEnhancements.RegisterHit((int)damage, isHeavyHit, false, hp <= 0);
			script_monEf.SetDamageNum(mytransform.position, (short)damage, attackdir);
			script_hpbar.Damaged(maxhp, hp, mytransform, hpbar_height, -1);
			if (Random.Range(0, 5) == 0)
			{
				myaudio.clip = script_monEf.ScreamSFX();
				myaudio.Play();
			}
		}
		if (hp <= 0 && life)
		{
			if (risedrop)
			{
				Dead(3);
			}
			else
			{
				Dead(2);
			}
		}
		else if (target_fix)
		{
			target = target_onlyone;
		}
	}

	public bool IsAlive
	{
		get { return life && hp > 0; }
	}

	/// <summary>战魂双重神力范围爆发伤害结算（供「天雷切刃」「聚魂极意」冲击波调用）。</summary>
	public void ApplyDuoAoEDamage(int rawDamage)
	{
		if (!life || rawDamage <= 0)
		{
			return;
		}
		hp -= (short)rawDamage;
		CombatTelegraphAndFlash.TriggerHitFlash(monrender, 0.055f);
		CombatEnhancements.RegisterHit(rawDamage, true, false, hp <= 0);
		if (script_monEf != null)
		{
			script_monEf.SetDamageNum(mytransform.position, (short)rawDamage, Vector3.up);
		}
		if (script_hpbar != null)
		{
			script_hpbar.Damaged(maxhp, hp, mytransform, hpbar_height, -1);
		}
		if (hp <= 0 && life)
		{
			Dead(2);
		}
	}

	/// <summary>
	/// 播放召唤出场动画，期间切换至 Layer 10 免疫受击并在 1.5 秒后激活战斗状态。
	/// </summary>
	public void SummonStart()
	{
		base.gameObject.layer = 10;
		if (kind == 2)
		{
			myanimation.AddClip(script_monEf.summon[0], "summon");
		}
		else
		{
			myanimation.AddClip(script_monEf.summon[1], "summon");
		}
		life = false;
		myanimation.Stop();
		life = false;
		myanimation["summon"].speed = 0.2f;
		myanimation.Play("summon");
		Invoke("SummonFinish", 1.5f);
	}

	/// <summary>
	/// 召唤出场结束回调，恢复敌方单位层（Layer 8）并标记为存活。
	/// </summary>
	public void SummonFinish()
	{
		base.gameObject.layer = 8;
		life = true;
	}

	/// <summary>
	/// 按关卡等级计算怪物成长属性（生命、攻击、格挡、经验），并依据玩法模式锁定初始仇恨目标。
	/// </summary>
	public void SetLevel(short _level, int _playkind, bool _issummon)
	{
		level = (short)(_level + 1);
		// 按等级二次曲线累加生命值与攻击力成长
		maxhp += (short)(0.1445f * (float)level * (float)level + 6.3873f * (float)level - 5f);
		power += (short)(0.0058f * (float)level * (float)level + 1.008f * (float)level - 5f);
		block += (short)((float)level * 0.4f);
		hp = maxhp;
		haveExp += (float)level * 0.1f;
		playkind = _playkind;
		if (playkind == 6)
		{
			// 玩法 6（护送粮车关卡）：始终固定优先追击标签为 "general" 的粮车单位
			target_fix = true;
			target_onlyone = GameObject.FindWithTag("general").transform;
			target = target_onlyone;
		}
		else
		{
			target = cha1;
		}
		if (_issummon)
		{
			SummonStart();
		}
		else
		{
			myanimation.Stop();
		}
	}

	/// <summary>
	/// 灼烧持续伤害周期回调（每 1 秒扣除玩家攻击力的 10%，保底 1 点）。
	/// </summary>
	private void BurnDamage()
	{
		short burnDamage = (short)(script_cha.atk / 10);
		if (burnDamage < 1)
		{
			burnDamage = 1;
		}
		hp -= burnDamage;
		script_monEf.SetDamageNum(mytransform.position, burnDamage, attackdir);
		script_hpbar.Damaged(maxhp, hp, mytransform, hpbar_height, -1);
		if (hp <= 0)
		{
			Dead(0);
		}
	}

	/// <summary>
	/// 感电状态周期性强制触发倒地硬直动画。
	/// </summary>
	private void ShockDamage()
	{
		myanimation.Stop();
		myanimation.Play("down");
	}

	/// <summary>
	/// 冰冻状态协程：定身 2 秒后恢复动画播放与原始贴图。
	/// </summary>
	public IEnumerator Freeze(short _damage)
	{
		yield return new WaitForSeconds(2f);
		att_status = 0;
		myanimation.enabled = true;
		monrender.material.mainTexture = originTex;
	}

	/// <summary>
	/// 灼烧状态协程：持续 3 秒后还原贴图并停止灼烧伤害定时器。
	/// </summary>
	public IEnumerator Burn()
	{
		yield return new WaitForSeconds(3f);
		att_status = 0;
		monrender.material.mainTexture = originTex;
		CancelInvoke("BurnDamage");
	}

	/// <summary>
	/// 感电状态协程：持续 2 秒后还原贴图并停止硬直触发定时器。
	/// </summary>
	public IEnumerator Shock(short _damage)
	{
		yield return new WaitForSeconds(2f);
		att_status = 0;
		monrender.material.mainTexture = originTex;
		CancelInvoke("ShockDamage");
	}

	/// <summary>
	/// 致盲/暗属性状态协程：持续 2 秒后解除异常并恢复贴图。
	/// </summary>
	public IEnumerator Darken()
	{
		yield return new WaitForSeconds(2f);
		att_status = 0;
		monrender.material.mainTexture = originTex;
	}

	/// <summary>
	/// 石化即死协程：2.5 秒后按 petrify_rate 概率直接处决，否则解除石化恢复单位层与存活状态。
	/// </summary>
	public IEnumerator Petrify()
	{
		int petrifyRoll = Random.Range(0, 100);
		yield return new WaitForSeconds(2.5f);
		if (petrify_rate > petrifyRoll)
		{
			Dead(0);
			yield break;
		}
		base.gameObject.layer = 8;
		monrender.material.mainTexture = originTex;
		life = true;
		script_hpbar.Damaged(maxhp, hp, mytransform, hpbar_height, 0);
	}

	/// <summary>
	/// 穿刺定身协程：4 秒后结算生命值，未死则恢复碰撞体与受击倒地状态。
	/// </summary>
	public IEnumerator Pierced()
	{
		yield return new WaitForSeconds(4f);
		if (hp <= 0)
		{
			Dead(0);
		}
		else
		{
			script_hpbar.Damaged(maxhp, hp, mytransform, hpbar_height, 0);
		}
		myanimation.Stop();
		myanimation.Play("down");
		script_cam.Hitcam();
		script_monEf.CreatBlood_Only(mytransform.position, attackdir);
		movespeed = 0f;
		script_sound.SoundOn(1);
		if (mycollider != null)
		{
			mycollider.enabled = true;
		}
		life = true;
	}

	/// <summary>
	/// 执行怪物死亡结算：按死亡方式触发碎尸/处决表现、发放经验与掉落箱并清理关联特效对象。
	/// </summary>
	public void Dead(int _kind)
	{
		CombatEnhancements.UnregisterEnemy(this);
		CombatTelegraphAndFlash.HideTelegraph(mytransform);
		monmovestat = -4;
		life = false;
		script_hpbar.FreeSelect();
		lastmon = false;
		hp = 0;
		Vector3 deathPosition = mytransform.position;
		attackdir[1] = 0f;
		switch (_kind)
		{
		case 2:
			// 普通击杀：按怪物种类（人形/兽形）播放碎裂尸体特效并立即销毁
			script_sound.SoundOn(4);
			Object.Destroy(base.gameObject);
			script_monEf.EnemyDead(kind, deathPosition, monrender.material.mainTexture, mytransform.localScale, attackdir);
			break;
		case 1:
			// 抓取处决击杀：定格踢飞动画并延迟 2 秒销毁，同时回收阴影
			Object.Destroy(base.gameObject, 2f);
			bekicked.wrapMode = WrapMode.ClampForever;
			script_monEf.EnemyDead(0, deathPosition, null, Vector3.zero, Vector3.zero);
			script_monEf.DestroyShadow(shadow_index);
			break;
		case 0:
			// 异常状态（灼烧/中毒/石化/穿刺）致死：通用碎裂退场
			script_sound.SoundOn(4);
			Object.Destroy(base.gameObject);
			script_monEf.EnemyDead(1, deathPosition, null, Vector3.zero, Vector3.zero);
			break;
		case 3:
			// 浮空坠地致死：播放空中碎裂特效并销毁
			script_sound.SoundOn(4);
			Object.Destroy(base.gameObject);
			script_monEf.EnemyDead(3, deathPosition, monrender.material.mainTexture, mytransform.localScale, Vector3.zero);
			break;
		}
		script_cha.GainExp(haveExp);
		script_monEf.SetItemBox(level, mytransform.position);
		if (clone_arrow != null)
		{
			Object.Destroy(clone_arrow.gameObject);
			clone_arrow = null;
		}
		if (clone_weapon != null)
		{
			Object.Destroy(clone_weapon.gameObject);
			clone_weapon = null;
		}
	}

	/// <summary>
	/// 响应玩家抓取处决技能，按体型与类型选择处决动作组并依次排队播放压制、刺穿与踢飞动画。
	/// </summary>
	public void Grabed()
	{
		if (att_status <= 0 && !grabed)
		{
			attackdir = Vector3.Normalize(mytransform.position - Vector3.right * cha1.position.x - Vector3.forward * cha1.position.z);
			mytransform.forward = -attackdir;
			myanimation.Stop();
			// 0~2 为标准人形处决动作，3~5 为大体型（sizekind == 20），6 为非人形怪物专用
			grabstyle = Random.Range(0, 3);
			if (sizekind == 20)
			{
				grabstyle += 3;
			}
			else if (kind != 2)
			{
				grabstyle = 6;
			}
			if (mycollider != null)
			{
				Object.Destroy(mycollider);
				mycollider = null;
			}
			if (grabstyle != 6)
			{
				myanimation.AddClip(script_monEf.begrab[grabstyle], "downforever");
				myanimation.AddClip(script_monEf.bethrust[grabstyle], "bethrust");
				myanimation.AddClip(script_monEf.bekicked[grabstyle], "bekicked");
				myanimation.AddClip(script_monEf.getup[grabstyle], "getup");
			}
			myanimation.Play("downforever");
			myanimation["downforever"].speed = script_monEf.speed_begrab[grabstyle];
			myanimation["downforever"].layer = 3;
			bethrust = myanimation.PlayQueued("bethrust");
			bethrust.speed = script_monEf.speed_bethrust[grabstyle];
			bethrust.layer = 3;
			bekicked = myanimation.PlayQueued("bekicked");
			bekicked.speed = script_monEf.speed_bekicked[grabstyle];
			bekicked.layer = 3;
			myrigidbody.AddForce(attackdir * script_monEf.force_grab[grabstyle]);
			script_cha.Grab(grabstyle, mytransform.position);
			grabed = true;
			poison_delay = -1f;
		}
	}

	/// <summary>
	/// 波次剩余最后少量敌人时由刷怪器调用，生成玩家脚下的屏幕外方位指引箭头。
	/// </summary>
	public void CountDown()
	{
		if (life)
		{
			clone_arrow = (Transform)Object.Instantiate(direction_arrow, cha1.position, Quaternion.identity);
			showme = true;
			lastmon = true;
		}
	}

	/// <summary>
	/// 周期性（每 0.5 秒）刷新移动方向、异常状态位移倾向、攻击触发判定及屏幕外箭头显隐。
	/// </summary>
	public void SetDir()
	{
		if (!life)
		{
			return;
		}
		chamovestat = script_cha.chamovestat;
		if (target == null)
		{
			target = cha1;
		}
		switch (att_status)
		{
		case 4:
			// 致盲/暗属性：背离目标逃跑且屏蔽近战攻击
			attackrange = 2f;
			directionVector = mytransform.position - target.position;
			directionVector[1] = 0f;
			directionVector = Vector3.Normalize(directionVector);
			break;
		case 3:
			// 感电状态：保持反向朝向并屏蔽攻击
			directionVector = -mytransform.forward;
			attackrange = 2f;
			break;
		case 2:
			// 冰冻状态：原地定身并屏蔽攻击
			directionVector = Vector3.zero;
			attackrange = 2f;
			break;
		default:
			attackrange = Vector3.Distance(mytransform.position, target.position);
			directionVector = target.position - mytransform.position;
			directionVector[1] = 0f;
			directionVector = Vector3.Normalize(directionVector);
			break;
		}
		if (directionVector != Vector3.zero)
		{
			lookrotation = Quaternion.LookRotation(directionVector);
		}
		if (behaviour_delay < 0f)
		{
			behaviour = Random.Range(0, 6);
			if (behaviour == 0)
			{
				myaudio.clip = snd_move;
				myaudio.Play();
			}
			behaviour_delay = 2f;
		}
		if (attackrange < firerange)
		{
			if (attackstart)
			{
				return;
			}
			if (chamovestat < 110 && monmovestat >= 0)
			{
				myanimation.Play("m_attack1");
				attack_impact = myanimation.PlayQueued("m_attack1_i", QueueMode.CompleteOthers);
				attack_impact.speed = myanimation["m_attack1_i"].speed;
				attackstart = true;
				attackstartVector = directionVector;
				if (targetreset)
				{
					target = cha1;
					targetreset = false;
				}
			}
			else
			{
				movespeed = backspeed;
				myanimation["idle"].speed = speed_idle * -0.5f;
				myanimation.CrossFade("idle");
				behaviour = -1;
				behaviour_delay = 1f;
			}
		}
		else if (monrender.isVisible)
		{
			if (behaviour != -1)
			{
				if (behaviour >= 3)
				{
					myanimation["idle"].speed = speed_idle;
					movespeed = runspeed * 0.4f;
					myanimation.CrossFade("idle");
				}
				else
				{
					movespeed = runspeed;
					myanimation.CrossFade("move");
				}
			}
			if (lastmon)
			{
				showme = false;
				clone_arrow.GetComponent<Renderer>().enabled = false;
			}
		}
		else
		{
			movespeed = runspeed * Random.Range(0.7f, 1f);
			myanimation.Stop();
			if (directionVector != Vector3.zero)
			{
				mytransform.rotation = Quaternion.LookRotation(directionVector);
			}
			if (lastmon)
			{
				showme = true;
				clone_arrow.GetComponent<Renderer>().enabled = true;
			}
		}
	}

	/// <summary>
	/// 逐帧更新浮空坠落物理、抓取处决阶段、动画驱动状态机、位移旋转、指引箭头与中毒持续伤害。
	/// </summary>
	private void Update()
	{
		if (!life)
		{
			return;
		}
		// 浮空抛起与重力坠落结算：落地瞬间造成一次坠地伤害
		if (risedrop)
		{
			mytransform.position += Vector3.up * f_risefactor * Time.deltaTime;
			f_risefactor -= Time.deltaTime * 5f;
			if (!(mytransform.position.y < 0f))
			{
				return;
			}
			myanimation.Play("down_high");
			mytransform.position = new Vector3(mytransform.position.x, 0f, mytransform.position.z);
			risedrop = false;
			f_risefactor = 0f;
			damage = script_cha.atk;
			hp -= (short)damage;
			if (hp <= 0)
			{
				Dead(3);
			}
			else if (attackdir != Vector3.zero)
			{
				mytransform.rotation = Quaternion.LookRotation(attackdir);
			}
			else
			{
				mytransform.rotation = Quaternion.identity;
			}
		}
		behaviour_delay -= Time.deltaTime;
		// monmovestat 状态值：-4 踢飞/死亡，-3 处决刺穿，-2 抓取压制，-1 受击倒地，0 起身，1 移动/待机，11 攻击前摇，12 攻击判定
		if (grabed)
		{
			if (myanimation.IsPlaying("downforever"))
			{
				script_cha.Grabfinish(mytransform.position, mytransform.forward);
				monmovestat = -2;
				mytransform.position = cha1.position;
			}
			else if (myanimation.IsPlaying("bethrust"))
			{
				script_cha.Grabfinish(mytransform.position, mytransform.forward);
				if (monmovestat != -3)
				{
					hp = 0;
					script_hpbar.Damaged(maxhp, hp, mytransform, hpbar_height, 0);
					Transform weaponDummy = GameObject.Find("weapon_dummy").transform;
					Quaternion bloodSprayRotation = Quaternion.LookRotation(-weaponDummy.forward, new Vector3(0f, -1.3f, 1f));
					script_monEf.CreatGrabBlood(weaponDummy.position + weaponDummy.forward * 0.01f, bloodSprayRotation);
					script_cam.Hitcam2(1f);
					script_sound.SoundOn(3);
				}
				monmovestat = -3;
			}
			else if (myanimation.IsPlaying("bekicked"))
			{
				if (monmovestat != -4)
				{
					myrigidbody.AddForce(mytransform.forward * script_monEf.force_kick[grabstyle]);
					script_cam.Hitcam2(1f);
					script_sound.SoundOn(2);
					if (hp <= 0)
					{
						Dead(1);
					}
					else
					{
						if (grabstyle != 6)
						{
							myanimation.AddClip(script_monEf.getup[grabstyle], "getup");
						}
						getup = myanimation.PlayQueued("getup");
						getup.speed = script_monEf.speed_getup[grabstyle];
					}
				}
				monmovestat = -4;
				grabed = false;
			}
		}
		else if (myanimation.IsPlaying("getup"))
		{
			monmovestat = 0;
		}
		else if (myanimation.IsPlaying("down_high"))
		{
			CombatTelegraphAndFlash.HideTelegraph(mytransform);
			monmovestat = -1;
		}
		else if (myanimation.IsPlaying("down"))
		{
			CombatTelegraphAndFlash.HideTelegraph(mytransform);
			monmovestat = -1;
		}
		else if (myanimation.IsPlaying("m_attack1"))
		{
			impact = false;
			monmovestat = 11;
			lookrotation = Quaternion.LookRotation(attackstartVector);
			mytransform.rotation = Quaternion.Lerp(mytransform.rotation, lookrotation, Time.deltaTime * 6f);
			mytransform.position += attackstartVector * Time.deltaTime * moving_atk;
			AnimationState atkSt = myanimation["m_attack1"];
			float fill = (atkSt != null) ? Mathf.Clamp01(atkSt.normalizedTime) : 0.5f;
			CombatTelegraphAndFlash.UpdateCircleTelegraph(mytransform, mytransform.position + mytransform.forward * (firerange * 0.35f), Mathf.Max(0.18f, firerange * 0.65f), fill, false);
		}
		else if (myanimation.IsPlaying("m_attack1_i"))
		{
			CombatTelegraphAndFlash.HideTelegraph(mytransform);
			monmovestat = 12;
			if (!impact)
			{
				impact = true;
				Vector3 weaponEffectPos = mytransform.position + Vector3.up * ef_weapon.localPosition.y;
				myrigidbody.AddForce(mytransform.forward * dash);
				if (clone_weapon == null)
				{
					clone_weapon = (Transform)Object.Instantiate(ef_weapon, weaponEffectPos, mytransform.rotation);
					clone_weapon.GetComponent<WeaponDamage>().PressDamage(power);
					if (attach_weaponEf)
					{
						clone_weapon.parent = mytransform;
					}
				}
				else
				{
					clone_weapon.position = weaponEffectPos;
					clone_weapon.rotation = mytransform.rotation;
					clone_weapon.gameObject.SetActive(true);
				}
				myaudio.clip = snd_attack;
				myaudio.Play();
				mytransform.position = Vector3.right * mytransform.position.x + Vector3.forward * mytransform.position.z;
			}
		}
		else if (myanimation.IsPlaying("move") || myanimation.IsPlaying("idle") || !myanimation.isPlaying)
		{
			attackstart = false;
			grabed = false;
			monmovestat = 1;
		}
		else
		{
			monmovestat = 1;
		}
		if (monmovestat == 1)
		{
			mytransform.position += directionVector * Time.deltaTime * movespeed;
			if (myanimation.isPlaying)
			{
				mytransform.rotation = Quaternion.Lerp(mytransform.rotation, lookrotation, Time.deltaTime * 3f);
			}
		}
		// 处于屏幕外且为波次残余怪物时，让指引箭头环绕玩家脚下指向怪物方位
		if (lastmon && showme)
		{
			Vector3 arrowVector = Vector3.Normalize(mytransform.position - cha1.position);
			if (arrowVector != Vector3.zero)
			{
				clone_arrow.rotation = Quaternion.LookRotation(arrowVector);
			}
			arrowVector = cha1.position + Vector3.up * 0.02f + arrowVector * 0.3f;
			clone_arrow.position = Vector3.Lerp(clone_arrow.position, arrowVector, Time.deltaTime * 4f);
		}
		if (!poison)
		{
			return;
		}
		// 中毒持续扣血：通过比较剩余秒数的整数部分实现每秒结算一次毒伤
		poison_delay -= Time.deltaTime;
		if (poison_delay < 0f)
		{
			poison = false;
			script_hpbar.Damaged(maxhp, hp, mytransform, hpbar_height, 0);
		}
		else if ((short)poison_delay != old_delay)
		{
			hp -= (short)poison_damage;
			script_monEf.SetDamageNum(mytransform.position, (short)poison_damage, attackdir);
			script_hpbar.Damaged(maxhp, hp, mytransform, hpbar_height, 1);
			old_delay = (short)poison_delay;
			if (hp <= 0)
			{
				Dead(0);
			}
		}
	}
}
