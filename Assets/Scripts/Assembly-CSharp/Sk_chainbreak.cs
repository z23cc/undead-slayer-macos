using UnityEngine;

/// <summary>
/// 锁链爆破技能（Chain Break）控制器，前 2 秒周期性造成持续伤害，随后引爆范围冲击波并在 4 秒后回收。
/// </summary>
public class Sk_chainbreak : MonoBehaviour
{
	private LegacyParticleEmitter myparticleEmitter;

	private Transform mytransform;

	private Transform pt_exp;

	private float delay_exp;

	private short p_step;

	private SphereCollider childcollider;

	private Collider mycollider;

	private void Awake()
	{
		myparticleEmitter = base.GetComponent<LegacyParticleEmitter>();
		mytransform = base.transform;
		mycollider = base.GetComponent<Collider>();
		pt_exp = mytransform.GetChild(0);
		childcollider = pt_exp.GetComponent<Collider>() as SphereCollider;
	}

	private void Start()
	{
		// 将本体刚体 mass（技能伤害值）同步给子爆炸节点
		pt_exp.GetComponent<Rigidbody>().mass = base.GetComponent<Rigidbody>().mass;
		pt_exp.gameObject.SetActive(false);
	}

	/// <summary>
	/// 激活时重置粒子与阶段状态，并启动每 0.4 秒一次的周期性伤害触发器。
	/// </summary>
	private void OnEnable()
	{
		myparticleEmitter.ClearParticles();
		mycollider.enabled = false;
		myparticleEmitter.emit = true;
		delay_exp = 0f;
		InvokeRepeating("RepeatDamage", 0.1f, 0.4f);
		p_step = 0;
		base.GetComponent<AudioSource>().Play();
	}

	/// <summary>
	/// 定时回调：开关本体碰撞体以触发新一轮持续伤害判定。
	/// </summary>
	private void RepeatDamage()
	{
		mycollider.enabled = false;
		mycollider.enabled = true;
	}

	/// <summary>
	/// 按三阶段状态机（p_step: 0 蓄力多段伤害 -> 1 范围引爆 -> 2 粒子余晖收尾）驱动技能生命周期。
	/// </summary>
	private void Update()
	{
		delay_exp += Time.deltaTime;
		if (mytransform.position.y < 0.1f)
		{
			mytransform.position += Vector3.up * 0.6f * Time.deltaTime;
		}
		if (p_step == 2)
		{
			// 阶段 2（2.5s~4.0s）：等待爆炸粒子自然播完后隐藏复位
			if (delay_exp > 4f)
			{
				base.gameObject.SetActive(false);
				pt_exp.gameObject.SetActive(false);
				mytransform.position = Vector3.one * 30f;
				p_step = 0;
			}
		}
		else if (p_step == 1)
		{
			// 阶段 1（2.0s~2.5s）：结束爆炸伤害判定与粒子发射
			if (delay_exp > 2.5f)
			{
				pt_exp.GetComponent<LegacyParticleEmitter>().emit = false;
				childcollider.enabled = false;
				childcollider.radius = 0.01f;
				p_step = 2;
			}
		}
		else if (p_step == 0 && delay_exp > 2f)
		{
			// 阶段 0 结束（2.0s）：停止多段伤害并引爆半径 0.7 的子爆炸球体
			mycollider.enabled = false;
			CancelInvoke();
			p_step = 1;
			myparticleEmitter.ClearParticles();
			myparticleEmitter.emit = false;
			pt_exp.gameObject.SetActive(true);
			pt_exp.GetComponent<LegacyParticleEmitter>().emit = true;
			childcollider.enabled = true;
			childcollider.radius = 0.7f;
		}
	}
}
