using UnityEngine;

/// <summary>
/// 浮游炮激光技能（Fin Cannon）控制器，按时间轴依次控制炮台展开、周期性多段光束判定与收缩退场。
/// </summary>
public class Sk_fincanon : MonoBehaviour
{
	public Transform beam;

	private Transform mytransform;

	private float delay;

	private CapsuleCollider beamcollider;

	private Vector3 originscale = new Vector3(1f, 1f, 0.1f);

	private bool stat;

	private void Awake()
	{
		mytransform = base.transform;
		base.GetComponent<Animation>()["wait"].speed = 1.2f;
		base.GetComponent<Animation>()["creat"].speed = 0.25f;
		base.GetComponent<Animation>()["destroy"].speed = 0.25f;
		base.GetComponent<Animation>()["beam"].speed = 0.8f;
		beam.gameObject.SetActive(false);
		beamcollider = (CapsuleCollider)beam.GetComponent<Collider>();
	}

	private void Start()
	{
		// 将本体刚体 mass（技能伤害值）同步给光束碰撞体
		beam.GetComponent<Rigidbody>().mass = base.GetComponent<Rigidbody>().mass;
	}

	/// <summary>
	/// 激活时重置缩放与光束状态，并启动每 0.2 秒一次的多段伤害刷新定时器。
	/// </summary>
	private void OnEnable()
	{
		mytransform.localScale = Vector3.one * 1.5f;
		stat = false;
		beam.localScale = Vector3.zero;
		delay = 0f;
		beamcollider.enabled = false;
		beamcollider.height = 0f;
		InvokeRepeating("Shoot", 0.1f, 0.2f);
		beam.gameObject.SetActive(true);
		base.GetComponent<Animation>().Play("wait");
	}

	/// <summary>
	/// 定时回调：在 0.5 秒后通过快速开关光束胶囊碰撞体触发多段连续命中判定。
	/// </summary>
	public void Shoot()
	{
		if (delay > 0.5f)
		{
			beamcollider.enabled = false;
			beamcollider.enabled = true;
		}
	}

	/// <summary>
	/// 按时间轴推进技能各阶段：0.2s 脱手展开 -> 0.8s 拉伸光束 -> 1.0s 全力照射 -> 2.2s 停判收束 -> 3.4s 回收隐藏。
	/// </summary>
	private void Update()
	{
		delay += Time.deltaTime;
		if (delay > 3.4f)
		{
			base.gameObject.SetActive(false);
			mytransform.localScale = Vector3.zero;
			beam.gameObject.SetActive(false);
			CancelInvoke("Shoot");
		}
		else if (delay > 2.2f)
		{
			base.GetComponent<Animation>().Play("destroy");
			if (!stat)
			{
				beamcollider.enabled = false;
				stat = true;
			}
			beam.localScale = Vector3.Lerp(beam.localScale, Vector3.forward, Time.deltaTime * 15f);
		}
		else if (delay > 1f)
		{
			beam.localScale = Vector3.Lerp(beam.localScale, Vector3.one, Time.deltaTime * 15f);
			base.GetComponent<Animation>().Play("beam");
		}
		else if (delay > 0.8f)
		{
			beamcollider.height = Mathf.Lerp(beamcollider.height, 0.7f, Time.deltaTime * 6f);
			beam.localScale = Vector3.Lerp(beam.localScale, originscale, Time.deltaTime * 6f);
			stat = false;
		}
		else if (delay > 0.2f)
		{
			if (!stat)
			{
				mytransform.parent = null;
				stat = true;
			}
			base.GetComponent<Animation>().Play("creat");
		}
	}
}
