using UnityEngine;

/// <summary>
/// 护送关卡中的粮车/马车单位控制器，负责推进、HUD 血条与路程进度条维护、受击硬直以及通关/失败判定。
/// </summary>
public class Cart : MonoBehaviour, IDamageable
{
	private UI_Ingame script_ui;

	private MakeUI script_pack;

	private Gauge_UV gauge_hp;

	public Transform horse;

	public AudioClip snd_break;

	public Transform pt_hit;

	public Transform cart_destroy;

	private Transform mytransform;

	private Transform navi_gauge;

	private Animation myanimation;

	private float delay;

	private int damage;

	private float hp_length;

	private int maxhp;

	private int hp;

	private bool life = true;

	private bool super;

	private short cur_stage_index;

	/// <summary>
	/// 按当前关卡索引初始化马车生命值并缓存 UI 与动画引用。
	/// </summary>
	private void Awake()
	{
		cur_stage_index = (short)Crypto.Load_int_key("cur_stage_index");
		maxhp = 2000 + 150 * cur_stage_index;
		hp = maxhp;
		mytransform = base.transform;
		myanimation = base.GetComponent<Animation>();
		mytransform.position = Vector3.forward * 0.5f;
		script_ui = GameObject.FindWithTag("ui").GetComponent<UI_Ingame>();
		script_pack = GameObject.FindWithTag("p_plan").GetComponent<MakeUI>();
	}

	/// <summary>
	/// 创建护送血条和底部导航进度条，启动行进动画与定时终点检测。
	/// </summary>
	private void Start()
	{
		Transform hpBarTransform = script_pack.CreatCustomPlane(new Vector2(0.2f, 0.06f), 0f, new Vector3(-1.4f, 2.36f, 1.8f), new Vector2(0.75f, 0.625f), new Vector2(0.875f, 0.6875f), "general_hp", "Gauge_UV", 0.1f, 0);
		gauge_hp = hpBarTransform.GetComponent<Gauge_UV>();
		hp = maxhp;
		HPgaugeSet();
		navi_gauge = script_pack.CreatCustomPlane(Vector2.one * 0.12f, 0f, new Vector3(-0.72f, 1.06f, 1.5f), new Vector2(0.8125f, 0.9375f), new Vector2(0.875f, 1f), "navi_gauge", null, 0f, 0);
		script_pack.CreatCustomPlane(new Vector2(1.6f, 0.1f), 0f, new Vector3(0f, 1.06f, 1.8f), new Vector2(0f, 0.375f), new Vector2(1f, 0.4375f), "navi", null, 0f, 0);
		myanimation["cart_run"].speed = 0.3f;
		myanimation["cart_damage"].speed = 0.3f;
		horse.GetComponent<Animation>()["horse_walk"].speed = 0.4f;
		base.GetComponent<AudioSource>().Play();
		InvokeRepeating("ShowDistance", 0.1f, 1f);
	}

	/// <summary>
	/// 定时检查马车是否抵达终点（z &gt; 16.8），抵达后置无敌并触发关卡通关。
	/// </summary>
	public void ShowDistance()
	{
		if (mytransform.position.z > 16.8f)
		{
			script_ui.WaveSet(100);
			super = true;
			CancelInvoke("ShowDistance");
		}
	}

	/// <summary>
	/// 处理马车受击（通过 _damageVector.y 传入伤害值），血量归零时播毁坏动画、脱缰奔逃并延迟触发关卡失败。
	/// </summary>
	public void Damaged(Vector3 _damageVector)
	{
		if (life && !super)
		{
			damage = (int)_damageVector.y;
			_damageVector[1] = 0f;
			hp = Mathf.Max(0, hp - damage);
			HPgaugeSet();
			myanimation.Stop();
			myanimation.Play("cart_damage");
			horse.GetComponent<Animation>().Stop();
			delay = 2f;
			base.GetComponent<AudioSource>().Stop();
			base.GetComponent<AudioSource>().PlayOneShot(snd_break);
			pt_hit.GetComponent<LegacyParticleEmitter>().emit = true;
			if (hp <= 0)
			{
				Transform destroyEffect = (Transform)Object.Instantiate(cart_destroy, mytransform.position, mytransform.rotation);
				destroyEffect.GetComponent<Animation>()["cart_destroy"].speed = 0.2f;
				Invoke("FailStage", 1.5f);
				horse.parent = null;
				horse.GetComponent<Animation>()["horse_run"].speed = 0.6f;
				horse.GetComponent<Animation>().Play("horse_run");
				mytransform.position = Vector3.up * 16f;
				life = false;
				Camera.main.GetComponent<Cam_Move>().LookTarget(destroyEffect, 30, 0f);
			}
		}
	}

	/// <summary>
	/// 延迟回调：通知游戏内 UI 触发关卡失败（波次 -1）。
	/// </summary>
	private void FailStage()
	{
		script_ui.WaveSet(-1);
	}

	/// <summary>
	/// 按当前血量比例更新血条 UV 偏移量。
	/// </summary>
	public void HPgaugeSet()
	{
		hp_length = (1f - (float)hp / (float)maxhp) * 0.125f;
		gauge_hp.UvMove(Vector2.right * hp_length);
	}

	/// <summary>
	/// 每帧更新马车前行、受击停顿恢复或损毁后战马独自逃跑。
	/// </summary>
	private void Update()
	{
		if (!life)
		{
			horse.position += Vector3.forward * Time.deltaTime * 1f;
		}
		else if (delay > 0f)
		{
			delay -= Time.deltaTime;
			if (delay <= 0f)
			{
				myanimation.CrossFade("cart_run");
				horse.GetComponent<Animation>().CrossFade("horse_walk");
				base.GetComponent<AudioSource>().Play();
			}
			else if (delay < 1.5f)
			{
				pt_hit.GetComponent<LegacyParticleEmitter>().emit = false;
			}
		}
		else if (life)
		{
			mytransform.position += Vector3.forward * Time.deltaTime * 0.1f;
			navi_gauge.position += Vector3.right * Time.deltaTime * 0.009f;
		}
	}
}
