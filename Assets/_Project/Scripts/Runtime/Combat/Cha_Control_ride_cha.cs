using UnityEngine;

/// <summary>
/// 骑乘奖励关（马战）主角控制器，负责贴合战马移动、左右挥枪攻击、灵魂石/金币统计与结算演出。
/// </summary>
public class Cha_Control_ride_cha : MonoBehaviour
{
	public Transform horseSpine;

	public Transform horse;

	public Transform dummy_weapon;

	public Transform ef_souleat;

	public Transform ef_damage;

	public Transform ef_twirl;

	public Transform screen_effect;

	public Transform spear;

	public Transform coin;

	private Transform mytransform;

	private Transform ef_swing;

	private Transform gauge_navi;

	private bool isfinish;

	private TextMesh stage_num;

	private Ef_swing1_ride script_swing;

	private Cha_Control_ride_horse script_horse;

	private Ef_twirl script_twirl;

	private Transform pack;

	private MakeUI script_pack;

	private Cam_Move_ride script_cam;

	private Ef_Coin script_coin;

	private Animation myanimation;

	private float attackdelay;

	private float particledelay;

	private float falldowndelay;

	public int amount_soulstone;

	public int count_coin;

	public int count_monster;

	public int count_behit;

	/// <summary>保持对象跨场景存活以便向结算界面传递统计数据，并缓存核心组件。</summary>
	private void Awake()
	{
		Object.DontDestroyOnLoad(base.gameObject);
		mytransform = base.transform;
		myanimation = base.GetComponent<Animation>();
	}

	/// <summary>绑定骑乘关相关组件、配置动画层级，并生成顶部进度条与灵魂石计数文本。</summary>
	private void Start()
	{
		script_cam = Camera.main.GetComponent<Cam_Move_ride>();
		ef_swing = mytransform.Find("ef_swing1");
		pack = GameObject.FindWithTag("p_plan").transform;
		script_coin = coin.GetComponent<Ef_Coin>();
		script_swing = ef_swing.GetComponent<Ef_swing1_ride>();
		script_horse = horse.GetComponent<Cha_Control_ride_horse>();
		script_twirl = ef_twirl.GetComponent<Ef_twirl>();
		script_pack = pack.GetComponent<MakeUI>();
		myanimation["ride1"].speed = 0.7f;
		myanimation.Play("ride1");
		myanimation["attack_ride1"].speed = 0.3f;
		myanimation["attack_ride2"].speed = 0.3f;
		// 攻击动画置于 layer 1，覆盖底层骑乘待机/奔跑动作
		myanimation["attack_ride1"].layer = 1;
		myanimation["attack_ride2"].layer = 1;
		gauge_navi = script_pack.CreatCustomPlane(Vector2.one * 0.12f, 0f, new Vector3(-1.36f, 2.9f, 1.5f), new Vector2(0.8125f, 0.9375f), new Vector2(0.875f, 1f), "navi_gauge", null, 0f, 0);
		script_pack.CreatCustomPlane(new Vector2(1.6f, 0.1f), 0f, new Vector3(-0.64f, 2.9f, 1.8f), new Vector2(0f, 0.375f), new Vector2(1f, 0.4375f), "navi", null, 0f, 0);
		script_pack.CreatCustomPlane(Vector2.one * 0.15f, 0f, new Vector3(0.53f, 2.9f, 2.1f), new Vector2(0.75f, 0.9375f), new Vector2(0.8125f, 1f), "icon_soul", null, 0f, 0);
		GameObject stageNumPrefab = Resources.Load("stagenum_cave") as GameObject;
		Transform stageNumInstance = (Transform)Object.Instantiate(stageNumPrefab.transform, stageNumPrefab.transform.localPosition, Quaternion.identity);
		stageNumInstance.position += Vector3.right * 0.34f;
		stage_num = stageNumInstance.GetComponent<TextMesh>();
		stage_num.text = "0";
	}

	/// <summary>未冲线时受到敌人攻击，扣除 3 颗灵魂石。</summary>
	public void Damaged()
	{
		if (!isfinish)
		{
			GetSoulStone(-3);
		}
	}

	/// <summary>冷却结束且处于地面高度时，向左侧或右侧挥枪攻击并触发刀光特效。</summary>
	public void Attack(bool _isright)
	{
		if (attackdelay <= 0f && mytransform.position.y < 0.01f)
		{
			if (_isright)
			{
				myanimation.Play("attack_ride1");
				ef_swing.localRotation = Quaternion.Euler(20f, 60f, 170f);
				script_swing.SwingOn(0.16f, 2, 2, 18, 1, 0);
			}
			else
			{
				myanimation.Play("attack_ride2");
				ef_swing.localRotation = Quaternion.Euler(20f, -60f, 10f);
				script_swing.SwingOn(0.16f, 2, 2, 18, 1, 0);
			}
			attackdelay = 1f;
		}
	}

	/// <summary>增减灵魂石总数（下限为 0），并按变化值区分拾取金币、受击扣分与击杀怪物统计。</summary>
	public void GetSoulStone(int a)
	{
		amount_soulstone = Mathf.Max(0, amount_soulstone + a);
		if (a == 1)
		{
			// +1 表示拾取赛道金币/灵魂石
			ef_souleat.GetComponent<LegacyParticleEmitter>().emit = true;
			script_twirl.TwirlOn(4, 4, 20, false);
			base.GetComponent<AudioSource>().Play();
			script_coin.GetCoin(mytransform.position);
			count_coin++;
		}
		else if (a < 0)
		{
			// 负值表示受击或落马惩罚
			screen_effect.gameObject.SetActive(true);
			script_cam.Hitcam();
			ef_damage.GetComponent<LegacyParticleEmitter>().emit = true;
			count_behit++;
		}
		else
		{
			// 其余正值表示击杀赛道怪物奖励
			count_monster++;
		}
		stage_num.text = amount_soulstone.ToString();
		particledelay = 0.5f;
	}

	/// <summary>触发受障碍撞击/跌退效果，扣除 3 颗灵魂石并进入 1 秒保护冷却。</summary>
	public void FallDown()
	{
		if (!isfinish && falldowndelay <= 0f)
		{
			script_horse.FallDown();
			GetSoulStone(-3);
			falldowndelay = 1f;
		}
	}

	/// <summary>标记骑乘关到达终点。</summary>
	public void Finish()
	{
		isfinish = true;
	}

	/// <summary>动画事件回调：通知结算场景钱袋对象播放拾取动画。</summary>
	public void RisePocket()
	{
		GameObject.FindWithTag("dummy").GetComponent<Obj_Pocket>().PickPocket();
	}

	/// <summary>终点过场：销毁长枪并排队播放勒马、下马、抛币与结算待机动画。</summary>
	public void CrynStop()
	{
		script_twirl.TwirlOff();
		Object.Destroy(spear.gameObject);
		myanimation.Stop();
		myanimation["ride2"].speed = 0.16f;
		myanimation["ride2"].wrapMode = WrapMode.Once;
		myanimation.Play("ride2");
		AnimationState queuedAnimState = myanimation.PlayQueued("getoff_horse");
		queuedAnimState.speed = 0.15f;
		queuedAnimState = myanimation.PlayQueued("risecoin");
		queuedAnimState.speed = 0.2f;
		queuedAnimState = myanimation.PlayQueued("idle_ridestage");
		queuedAnimState.speed = 0.1f;
	}

	/// <summary>推进关卡进度指示器、同步角色贴合马背骨骼，并更新各类冷却与特效计时器。</summary>
	private void Update()
	{
		if (!isfinish)
		{
			gauge_navi.position += Vector3.right * Time.deltaTime * 0.033f;
		}
		mytransform.position = horseSpine.position + Vector3.up * -0.085f;
		mytransform.rotation = horse.rotation;
		if (falldowndelay > 0f)
		{
			falldowndelay -= Time.deltaTime;
		}
		else if (attackdelay > 0f)
		{
			attackdelay -= Time.deltaTime;
		}
		if (particledelay > 0f)
		{
			particledelay -= Time.deltaTime;
			if (particledelay < 0f)
			{
				ef_souleat.GetComponent<LegacyParticleEmitter>().emit = false;
				ef_damage.GetComponent<LegacyParticleEmitter>().emit = false;
				particledelay = 0f;
			}
		}
	}
}
