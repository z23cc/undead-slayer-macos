using UnityEngine;

/// <summary>
/// 攻城战车单位控制器，负责沿前方推进、受击硬直与损毁回收，以及抵达城门后持续撞击主城。
/// </summary>
public class Tank : MonoBehaviour, IDamageable
{
	private Hp_bar script_hpbar;

	private Tower_base script_castle;

	public AudioClip snd_break;

	public AudioClip snd_hit;

	public Transform pt_hit;

	public Transform tank_destroy;

	public Transform behit_collider;

	private Transform mytransform;

	private Transform hpbar;

	private Transform c_destroy;

	private Animation myanimation;

	private float delay;

	private float movespeed = 0.1f;

	private int damage;

	private short maxhp;

	private short hp;

	private bool life = true;

	private bool super;

	private bool stophit;

	private short cur_stage_index;

	private Cam_Move script_cam;

	/// <summary>
	/// 按当前关卡索引初始化攻城车生命值、起始位置与头顶血条。
	/// </summary>
	private void Awake()
	{
		cur_stage_index = (short)Crypto.Load_int_key("cur_stage_index");
		maxhp = (short)(200 + 3 * cur_stage_index);
		hp = maxhp;
		mytransform = base.transform;
		myanimation = base.GetComponent<Animation>();
		mytransform.position = -Vector3.forward * 0.7f;
		hpbar = GameObject.FindWithTag("efs_mon").GetComponent<Monster_efs>().CreatHpbar(new Vector2(0.1f, 0.02f), false, true);
		hpbar.position = mytransform.position + Vector3.up * 0.3f;
		hpbar.parent = mytransform;
		script_hpbar = hpbar.GetComponent<Hp_bar>();
	}

	private void OnEnable()
	{
		life = true;
		behit_collider.GetComponent<Collider>().enabled = true;
	}

	private void Start()
	{
		myanimation["tank_run"].speed = 0.4f;
		myanimation["tank_damage"].speed = 0.3f;
		myanimation["tank_attack"].speed = 0.3f;
		base.GetComponent<AudioSource>().Play();
		script_castle = GameObject.FindWithTag("Finish").GetComponent<Tower_base>();
		script_cam = Camera.main.GetComponent<Cam_Move>();
	}

	/// <summary>
	/// 处理受击伤害（通过 _damageVector.y 传入伤害值），血量归零时生成损毁特效并隐藏复位以供复用。
	/// </summary>
	public void Damaged(Vector3 _damageVector)
	{
		if (!life || super)
		{
			return;
		}
		damage = (int)_damageVector.y;
		_damageVector[1] = 0f;
		myanimation.Stop();
		myanimation.Play("tank_damage");
		delay = 2f;
		base.GetComponent<AudioSource>().Stop();
		base.GetComponent<AudioSource>().PlayOneShot(snd_break);
		pt_hit.GetComponent<LegacyParticleEmitter>().emit = true;
		hp -= (short)damage;
		script_hpbar.Damaged(maxhp, hp, mytransform, 0.2f, -1);
		if (hp <= 0)
		{
			if (c_destroy == null)
			{
				c_destroy = (Transform)Object.Instantiate(tank_destroy, mytransform.position, mytransform.rotation);
			}
			else
			{
				c_destroy.position = mytransform.position;
				c_destroy.gameObject.SetActive(true);
			}
			behit_collider.GetComponent<Collider>().enabled = false;
			mytransform.position = Vector3.up * 20f;
			hp = maxhp;
			script_hpbar.Damaged(maxhp, hp, mytransform, 0.2f, -1);
			base.gameObject.SetActive(false);
			life = false;
		}
	}

	/// <summary>
	/// 加速推进（用于全清障碍后快速冲向城门）。
	/// </summary>
	public void HurryUp()
	{
		movespeed = 0.5f;
		myanimation["tank_run"].speed = 2f;
	}

	/// <summary>
	/// 攻城动画事件回调：对主城造成撞击伤害并触发震屏与撞击音效。
	/// </summary>
	public void AttakCastle()
	{
		if (!script_castle.TankDamage())
		{
			stophit = true;
		}
		script_cam.Hitcam();
		base.GetComponent<AudioSource>().PlayOneShot(snd_hit);
	}

	/// <summary>
	/// 每帧更新受击硬直恢复、向前推进与抵达城门（z &gt; 9.25）后的攻城状态切换。
	/// </summary>
	private void Update()
	{
		if (!life)
		{
			return;
		}
		if (delay > 0f)
		{
			delay -= Time.deltaTime;
			if (delay <= 0f)
			{
				myanimation.CrossFade("tank_run");
				base.GetComponent<AudioSource>().Play();
			}
			else if (delay < 1.5f)
			{
				pt_hit.GetComponent<LegacyParticleEmitter>().emit = false;
			}
		}
		else if (!stophit)
		{
			// 到达城门坐标阈值后切换为撞城攻击动画
			if (mytransform.position.z > 9.25f)
			{
				myanimation.Play("tank_attack");
			}
			else if (life)
			{
				mytransform.position += Vector3.forward * Time.deltaTime * movespeed;
			}
		}
	}
}
