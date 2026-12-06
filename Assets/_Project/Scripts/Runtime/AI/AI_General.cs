using UnityEngine;

/// <summary>
/// 友军副将（辅助武将）AI 控制器，负责随玩家移动巡逻与战场边界限制、自动索敌并周期性释放特殊武器攻击、
/// 处理受击减伤与霸体无敌时间、更新副将 HUD 血条 UV 以及阵亡退场与复活逻辑。
/// </summary>
public class AI_General : MonoBehaviour, IDamageable
{
	private Transform mytransform;

	private Animation myanimation;

	private Collider mycollider;

	private int maxhp;

	public int hp;

	private float power;

	private int defence;

	private int dash;

	private float runspeed;

	private float atkspeed;

	private float distance_cha;

	private float hp_length;

	private float fb;

	private bool life = true;

	private bool call;

	private bool disable;

	private float delay_invicibility;

	private float delay_call;

	private Vector3 rndpos;

	private Vector3 directionVector;

	private Vector3 behitdir;

	private Transform cha1;

	private Transform g_hp;

	private Transform c_weapon;

	private Transform c_spweapon;

	private Transform sp_selweapon;

	private AnimationState attack_i;

	private bool attack_start;

	private bool superarmor;

	private bool showme;

	private int generalmovestat;

	private int grade;

	private int atkcount;

	private int damage;

	private short unique = -1;

	private bool efattach;

	public AudioClip snd_attack;

	public Transform ef_weapon;

	public Transform[] sp_weapon = new Transform[2];

	public Transform direction_arrow;

	private Vector3 efpos;

	private Vector3 arrowTargetVector;

	private Vector3 arrowRotVector;

	private Quaternion efrot;

	private Gauge_UV gauge_hp;

	private Cam_Move script_cam;

	/// <summary>
	/// 缓存常用组件并初始化基础动画的速度与混合层级。
	/// </summary>
	private void Awake()
	{
		mytransform = base.transform;
		myanimation = base.GetComponent<Animation>();
		mycollider = base.GetComponent<Collider>();
		myanimation["move"].speed = 0.5f;
		myanimation["down"].speed = 0.2f;
		myanimation["dead_general"].speed = 0.2f;
		myanimation["idle"].speed = 0.25f;
		myanimation["down"].layer = 4;
		myanimation["dead_general"].layer = 4;
		myanimation["m_attack1"].layer = 1;
		myanimation["m_attack1_i"].layer = 1;
	}

	/// <summary>
	/// 绑定玩家引用、启动随机巡逻点刷新定时器，并在界面层创建副将专属血条。
	/// </summary>
	private void Start()
	{
		cha1 = GameObject.FindWithTag("Player").transform;
		InvokeRepeating("SetRndPosition", 0.1f, 1f);
		myanimation.Play("idle");
		g_hp = GameObject.FindWithTag("p_plan").GetComponent<MakeUI>().CreatCustomPlane(new Vector2(0.2f, 0.06f), 0f, new Vector3(-1.4f, 2.36f, 1.8f), new Vector2(0f, 0.5625f), new Vector2(0.25f, 0.625f), "general_hp", "Gauge_UV", 0.1f, 0);
		gauge_hp = g_hp.GetComponent<Gauge_UV>();
		HPgaugeSet();
		script_cam = Camera.main.GetComponent<Cam_Move>();
	}

	/// <summary>
	/// 按外部传入的武将属性初始化攻击力、防御力、生命值、攻速、品阶及特殊武器配置。
	/// </summary>
	public void Set_stat(int _power, int _defence, int _mhp, int _hp, int _dash, float _speed, float _atkspeed, int _grade, short _unique, bool _efattach)
	{
		grade = _grade;
		unique = _unique;
		efattach = _efattach;
		// unique 为 -1 表示无特殊武器，将 atkcount 置为 -1 使其永不触发特殊攻击分支
		if (unique == -1)
		{
			atkcount = -1;
		}
		sp_selweapon = sp_weapon[(int)((float)unique * 0.2f)];
		atkspeed = _atkspeed;
		myanimation["m_attack1"].speed = atkspeed;
		myanimation["m_attack1_i"].speed = atkspeed;
		power = 1f + (float)_power * 0.5f;
		defence = 1 + _defence;
		maxhp = _mhp;
		hp = _hp;
		if (hp > maxhp)
		{
			hp = maxhp;
		}
		runspeed = _speed;
		dash = _dash;
		myanimation["move"].speed = runspeed;
	}

	/// <summary>
	/// 触发副将特写镜头，使主摄像机临时聚焦当前副将。
	/// </summary>
	public void CallGeneral()
	{
		script_cam.LookTarget(mytransform, 30, 2f);
	}

	/// <summary>
	/// 每秒刷新一次玩家前方的随机巡逻点，根据与玩家的距离切换追随或待机，并钳制在战场边界内。
	/// </summary>
	public void SetRndPosition()
	{
		rndpos = Random.onUnitSphere * 0.2f + cha1.position + cha1.forward * 0.3f;
		rndpos[1] = 0f;
		distance_cha = Vector3.Distance(mytransform.position, cha1.position);
		if (distance_cha > 0.35f)
		{
			// 距离玩家超过 0.35 时优先奔跑追随玩家，期间暂不主动接敌
			myanimation.CrossFade("move");
			showme = true;
		}
		else
		{
			mycollider.enabled = true;
			myanimation.CrossFade("idle");
			showme = false;
		}
		// 限制副将坐标不超出战场范围（X: [-2.6, 2.6], Z: [-2.5, 2.5]）
		if ((double)Mathf.Abs(mytransform.position.x) > 2.6)
		{
			fb = Mathf.Abs(mytransform.position.x) / mytransform.position.x;
			mytransform.position = new Vector3(fb * 2.6f, mytransform.position.y, mytransform.position.z);
		}
		if ((double)Mathf.Abs(mytransform.position.z) > 2.5)
		{
			fb = Mathf.Abs(mytransform.position.z) / mytransform.position.z;
			mytransform.position = new Vector3(mytransform.position.x, mytransform.position.y, fb * 2.5f);
		}
	}

	/// <summary>
	/// 处理副将受击：_damageVector 的 y 分量携带原始伤害值，x/z 分量表示击退方向。
	/// </summary>
	public void Damaged(Vector3 _damageVector)
	{
		if (superarmor || !life)
		{
			return;
		}
		damage = (int)_damageVector.y;
		_damageVector[1] = 0f;
		myanimation.Stop();
		base.GetComponent<Rigidbody>().AddForce(_damageVector * 60f);
		damage = Mathf.Max(1, damage - defence);
		hp -= damage;
		mycollider.enabled = false;
		// 受击后进入 3.5 秒霸体/无敌保护窗口，防止连续秒杀
		delay_invicibility = 3.5f;
		superarmor = true;
		HPgaugeSet();
		if (hp <= 0)
		{
			delay_invicibility = 0f;
			myanimation.Play("dead_general");
			life = false;
			CancelInvoke();
			showme = false;
			if (c_weapon != null)
			{
				c_weapon.gameObject.SetActive(false);
				c_weapon.transform.position = Vector3.up * 24f;
			}
			g_hp.gameObject.SetActive(false);
			hp = 1;
		}
		else if (!call)
		{
			myanimation.Play("down");
		}
	}

	/// <summary>
	/// 按当前血量比例平移血条网格 UV（满血偏移 0，空血偏移 0.25）。
	/// </summary>
	public void HPgaugeSet()
	{
		hp_length = (1f - (float)hp / (float)maxhp) * 0.25f;
		gauge_hp.UvMove(Vector2.right * hp_length);
	}

	/// <summary>
	/// 将副将满血复活并传送至玩家当前位置重新投入战斗。
	/// </summary>
	public void HPfull()
	{
		g_hp.gameObject.SetActive(true);
		hp = maxhp;
		HPgaugeSet();
		InvokeRepeating("SetRndPosition", 0f, 1f);
		disable = false;
		life = true;
		superarmor = false;
		mytransform.position = new Vector3(cha1.position.x, 0f, cha1.position.z);
		myanimation.Play("idle");
		mycollider.enabled = true;
	}

	/// <summary>
	/// 索敌触发器进入回调：检测到敌方单位（Layer 8）时朝其发起攻击并暂时关闭索敌碰撞体。
	/// </summary>
	private void OnTriggerEnter(Collider other)
	{
		if (other.gameObject.layer == 8)
		{
			AttackOn(other.transform.position);
			mycollider.enabled = false;
		}
	}

	/// <summary>
	/// 朝指定敌人坐标发起攻击，并按武将品阶累加攻击计数以周期性触发特殊武器攻击。
	/// </summary>
	public void AttackOn(Vector3 _enemypos)
	{
		if (!life || showme || call)
		{
			mycollider.enabled = false;
		}
		else if (!attack_start)
		{
			if (unique >= 0)
			{
				// 每 (5 - grade) 次攻击循环回 0，触发一次特殊武器攻击
				atkcount = (atkcount + 1) % (5 - grade);
			}
			directionVector = _enemypos - mytransform.position;
			myanimation.Play("m_attack1");
			attack_i = myanimation.PlayQueued("m_attack1_i");
			attack_i.layer = 1;
			attack_i.speed = atkspeed;
			attack_start = true;
			mytransform.rotation = Quaternion.LookRotation(directionVector);
		}
	}

	/// <summary>
	/// 逐帧推进副将阵亡退场计时、霸体/召唤计时以及由当前播放动画驱动的攻击与移动状态机。
	/// </summary>
	private void Update()
	{
		if (disable)
		{
			return;
		}
		if (!life)
		{
			// 阵亡动画播放 2 秒后移出视野上方并彻底停用更新
			delay_invicibility += Time.deltaTime;
			if (delay_invicibility > 2f)
			{
				delay_invicibility = 0f;
				mytransform.position += Vector3.up * 14f;
				myanimation.Stop();
				disable = true;
			}
			return;
		}
		if (superarmor)
		{
			delay_invicibility -= Time.deltaTime;
			if (delay_invicibility < 0f)
			{
				delay_invicibility = 0f;
				superarmor = false;
				mycollider.enabled = true;
			}
		}
		if (call)
		{
			delay_call += Time.deltaTime;
			if (delay_call > 3f)
			{
				delay_call = 0f;
				call = false;
			}
		}
		// generalmovestat 状态值：0 移动/待机，1 攻击前摇与冲刺，2 攻击判定帧（生成武器碰撞特效）
		if (myanimation.IsPlaying("down"))
		{
			attack_start = true;
		}
		else if (myanimation.IsPlaying("m_attack1_i"))
		{
			if (generalmovestat == 2)
			{
				return;
			}
			generalmovestat = 2;
			if (atkcount != 0)
			{
				// 普通攻击分支：生成或复用常规武器特效，并以 Rigidbody.mass 传递伤害值
				efpos = mytransform.position + Vector3.up * ef_weapon.localPosition.y + mytransform.forward * ef_weapon.localPosition.z + mytransform.right * ef_weapon.localPosition.x;
				efrot = Quaternion.Euler(ef_weapon.eulerAngles.x, ef_weapon.eulerAngles.y + mytransform.eulerAngles.y, ef_weapon.eulerAngles.z);
				if (c_weapon == null)
				{
					c_weapon = (Transform)Object.Instantiate(ef_weapon, efpos, efrot);
					if (efattach)
					{
						c_weapon.parent = mytransform;
					}
					c_weapon.gameObject.SetActive(true);
					c_weapon.GetComponent<Rigidbody>().mass = power;
				}
				else
				{
					c_weapon.position = efpos;
					c_weapon.rotation = efrot;
					c_weapon.gameObject.SetActive(true);
				}
			}
			else
			{
				// 特殊攻击分支（atkcount == 0）：释放特殊武器特效 sp_selweapon
				efpos = mytransform.position + Vector3.up * sp_selweapon.localPosition.y + mytransform.forward * sp_selweapon.localPosition.z + mytransform.right * sp_selweapon.localPosition.x;
				efrot = Quaternion.Euler(sp_selweapon.eulerAngles.x, sp_selweapon.eulerAngles.y + mytransform.eulerAngles.y, sp_selweapon.eulerAngles.z);
				if (c_spweapon == null)
				{
					c_spweapon = (Transform)Object.Instantiate(sp_selweapon, efpos, efrot);
					c_spweapon.gameObject.SetActive(true);
					c_spweapon.GetComponent<Rigidbody>().mass = power;
				}
				else
				{
					c_spweapon.position = efpos;
					c_spweapon.rotation = efrot;
					c_spweapon.gameObject.SetActive(true);
				}
			}
		}
		else if (myanimation.IsPlaying("m_attack1"))
		{
			if (generalmovestat != 1)
			{
				generalmovestat = 1;
				base.GetComponent<Rigidbody>().AddForce(directionVector * dash);
				// 释放特殊攻击前摇期间赋予 1.5 秒霸体防止被打断
				if (atkcount == 0)
				{
					delay_invicibility = 1.5f;
					superarmor = true;
				}
			}
		}
		else if (myanimation.IsPlaying("move"))
		{
			if (generalmovestat != 0)
			{
				mycollider.enabled = true;
				generalmovestat = 0;
			}
			attack_start = false;
			directionVector = cha1.position - mytransform.position;
			if (directionVector != Vector3.zero)
			{
				mytransform.rotation = Quaternion.Lerp(mytransform.rotation, Quaternion.LookRotation(directionVector), Time.deltaTime * 5f);
			}
			mytransform.position += mytransform.forward * Time.deltaTime * (runspeed - 0.1f);
		}
		else if (myanimation.IsPlaying("idle"))
		{
			if (generalmovestat != 0)
			{
				mycollider.enabled = true;
				generalmovestat = 0;
			}
			attack_start = false;
			directionVector = rndpos - mytransform.position;
			if (directionVector != Vector3.zero)
			{
				mytransform.rotation = Quaternion.Lerp(mytransform.rotation, Quaternion.LookRotation(directionVector), Time.deltaTime * 2f);
			}
			mytransform.position += mytransform.forward * Time.deltaTime * 0.1f;
		}
	}
}
