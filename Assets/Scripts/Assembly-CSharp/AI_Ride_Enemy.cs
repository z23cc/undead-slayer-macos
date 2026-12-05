using UnityEngine;

/// <summary>
/// 骑乘小游戏敌方坐骑（主体）AI 控制器，负责在玩家前方随机平滑走位、在接近玩家左右两侧时触发玩家自动挥砍，
/// 并在被击倒后后退回收、奖励魂石以及通知马背上的远程骑手（AI_Ride_Enemy2）停火。
/// </summary>
public class AI_Ride_Enemy : MonoBehaviour
{
	private Transform mytransform;

	private Transform cha1;

	private Vector3 rndposition = Vector3.zero;

	private bool life = true;

	private float attackrangeZ;

	private float attackrangeX;

	private float attackdelay;

	private Transform ef_hit;

	public Transform mon;

	private SoundEf_slash script_sound;

	private Cam_Move_ride script_cam;

	private Cha_Control_ride_cha script_cha1;

	private AI_Ride_Enemy2 script_mon;

	/// <summary>
	/// 缓存自身 Transform 与马背骑手脚本引用。
	/// </summary>
	private void Awake()
	{
		mytransform = base.transform;
		script_mon = mon.GetComponent<AI_Ride_Enemy2>();
	}

	/// <summary>
	/// 初始化动画、定时随机巡逻点及音效/摄像机/受击特效引用，初始设为未激活待对象池启用。
	/// </summary>
	private void Start()
	{
		cha1 = GameObject.FindWithTag("Player").transform;
		script_cha1 = cha1.GetComponent<Cha_Control_ride_cha>();
		base.GetComponent<Animation>()["down"].speed = 0.3f;
		base.GetComponent<Animation>().Play("move");
		InvokeRepeating("SetRndPosition", Random.Range(0.1f, 3f), Random.Range(1f, 2f));
		base.gameObject.SetActive(false);
		script_mon.Defeat();
		script_sound = GameObject.FindWithTag("sound").GetComponent<SoundEf_slash>();
		script_cam = Camera.main.GetComponent<Cam_Move_ride>();
		ef_hit = GameObject.FindWithTag("icon_skill").transform;
	}

	/// <summary>
	/// 对象池重新启用时恢复奔跑动画与存活状态，并唤醒马背骑手开始射击。
	/// </summary>
	private void OnEnable()
	{
		base.GetComponent<Animation>().Play("move");
		life = true;
		script_mon.Wake();
	}

	/// <summary>
	/// 响应玩家武器子对象碰撞：播放倒地动画、受击音效与震屏，奖励 3 颗魂石并令马背骑手停火。
	/// </summary>
	private void OnTriggerEnter(Collider other)
	{
		if (other.transform.IsChildOf(cha1))
		{
			life = false;
			base.GetComponent<Animation>().Play("down");
			script_sound.SoundOn(3);
			script_cam.Hitcam();
			ef_hit.gameObject.SetActive(true);
			ef_hit.position = mytransform.position + Vector3.up * 0.05f;
			script_cha1.GetSoulStone(3);
			script_mon.Defeat();
		}
	}

	/// <summary>
	/// 在战场限定区域（X: [-1, 1], Z: [-0.4, 0.6]）内随机生成下一个目标游走点。
	/// </summary>
	public void SetRndPosition()
	{
		rndposition = Vector3.right * Random.Range(-1f, 1f) + Vector3.forward * Random.Range(-0.4f, 0.6f);
	}

	/// <summary>
	/// 逐帧推进平滑游走或击倒后退回收，并在进入玩家挥砍判定盒时自动触发玩家向左/向右挥砍。
	/// </summary>
	private void Update()
	{
		if (life)
		{
			mytransform.position = Vector3.Lerp(mytransform.position, rndposition, Time.deltaTime * 0.5f);
		}
		else
		{
			// 被击倒后沿 -Z 方向滑出画面，超出 z < -1 时重置坐标并失活回池
			mytransform.position -= Vector3.forward * Time.deltaTime * 1f;
			if (mytransform.position.z < -1f)
			{
				mytransform.position = Vector3.one * 4f;
				base.gameObject.SetActive(false);
			}
		}
		attackrangeZ = mytransform.position.z - cha1.position.z;
		if (attackdelay > 0f)
		{
			attackdelay -= Time.deltaTime;
		}
		else
		{
			// 当与玩家纵向距离 < 0.15 且横向距离 < 0.25 时，按左右方位自动触发玩家骑乘挥砍
			if (!(Mathf.Abs(attackrangeZ) < 0.15f))
			{
				return;
			}
			attackrangeX = mytransform.position.x - cha1.position.x;
			if (Mathf.Abs(attackrangeX) < 0.25f)
			{
				if (attackrangeX > 0f)
				{
					script_cha1.Attack(true);
				}
				else
				{
					script_cha1.Attack(false);
				}
				attackdelay = 0.2f;
			}
		}
	}
}
