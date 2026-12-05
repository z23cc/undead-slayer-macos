using UnityEngine;

/// <summary>
/// 骑乘小游戏马背远程敌人（骑手）AI 控制器，与坐骑 AI_Ride_Enemy 协同工作，
/// 负责定时播放射击动画、按状态限制转向角平滑瞄准玩家并复用单发投射物实例进行射击。
/// </summary>
public class AI_Ride_Enemy2 : MonoBehaviour
{
	private Transform mytransform;

	private Transform cha1;

	private Vector3 targetdir;

	private AnimationState state;

	private float rot_limit;

	private float rot_speed;

	private bool impact;

	private bool live;

	public Transform bullet;

	private Transform c_bullet;

	private AnimationState temp;

	/// <summary>
	/// 缓存自身 Transform 引用。
	/// </summary>
	private void Awake()
	{
		mytransform = base.transform;
	}

	/// <summary>
	/// 绑定玩家引用、初始化骑乘/射击动画参数，启动定时射击回调并预实例化复用的子弹对象。
	/// </summary>
	private void Start()
	{
		cha1 = GameObject.FindWithTag("Player").transform;
		base.GetComponent<Animation>()["ride_mon"].speed = 0.25f;
		base.GetComponent<Animation>()["ride_mon_shoot"].speed = 0.25f;
		base.GetComponent<Animation>()["ride_mon_shoot"].layer = 1;
		base.GetComponent<Animation>().Play("ride_mon");
		InvokeRepeating("Attack", 4f, Random.Range(3f, 5f));
		c_bullet = (Transform)Object.Instantiate(bullet, Vector3.one * 10f, Quaternion.identity);
		c_bullet.gameObject.SetActive(false);
	}

	/// <summary>
	/// 定时射击回调：存活状态下播放蓄力射击动画并排队触发实际发射帧动画。
	/// </summary>
	public void Attack()
	{
		if (live)
		{
			base.GetComponent<Animation>().Play("ride_mon_shoot");
			temp = base.GetComponent<Animation>().PlayQueued("ride_mon_shoot_i");
			temp.speed = 0.25f;
			temp.layer = 1;
		}
	}

	/// <summary>
	/// 由坐骑启用时调用，恢复骑手存活与射击状态。
	/// </summary>
	public void Wake()
	{
		live = true;
	}

	/// <summary>
	/// 由坐骑击倒或失活时调用，停止骑手瞄准与射击。
	/// </summary>
	public void Defeat()
	{
		live = false;
	}

	/// <summary>
	/// 逐帧检查射击发射帧并激活投射物，同时依据动画阶段调整允许转向的前向阈值与平滑插值速度。
	/// </summary>
	private void Update()
	{
		if (!live)
		{
			return;
		}
		if (base.GetComponent<Animation>().IsPlaying("ride_mon_shoot_i"))
		{
			// 发射帧：解除前方视角限制（rot_limit = -1）并仅触发一次子弹复用发射
			rot_limit = -1f;
			rot_speed = 8f;
			if (!impact)
			{
				c_bullet.gameObject.SetActive(true);
				c_bullet.position = mytransform.position + Vector3.up * 0.08f;
				c_bullet.rotation = mytransform.rotation;
				impact = true;
			}
		}
		else if (base.GetComponent<Animation>().IsPlaying("ride_mon_shoot"))
		{
			// 蓄力瞄准帧：允许全向快速跟踪玩家并重置发射标记
			rot_limit = -1f;
			rot_speed = 8f;
			impact = false;
		}
		else if (base.GetComponent<Animation>().IsPlaying("ride_mon"))
		{
			// 常规骑行状态：仅当玩家位于前方（targetdir.z > 0）时才缓慢转向注视，否则回正朝前
			rot_limit = 0f;
			rot_speed = 4f;
		}
		targetdir = cha1.position - mytransform.position;
		targetdir[1] = 0f;
		targetdir = Vector3.Normalize(targetdir);
		if (targetdir.z > rot_limit)
		{
			mytransform.forward = Vector3.Lerp(mytransform.forward, targetdir, Time.deltaTime * rot_speed);
		}
		else
		{
			mytransform.forward = Vector3.Lerp(mytransform.forward, Vector3.forward, Time.deltaTime * 6f);
		}
	}
}
