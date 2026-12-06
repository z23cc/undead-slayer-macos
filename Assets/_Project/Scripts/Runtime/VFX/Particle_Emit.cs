using UnityEngine;

/// <summary>
/// 旧版粒子发射器（<see cref="LegacyParticleEmitter"/>）生命周期与位移控制器：启用后按时间表自动启停发射、沿前方或上方移动并周期性开关伤害碰撞体。
/// </summary>
public class Particle_Emit : MonoBehaviour
{
	public float emitfinish_time;

	public float destroy_time;

	public float show_time;

	public float movespeed;

	public bool ismoveup;

	private bool move;

	private Transform mytransform;

	private Collider mycollider;

	private bool colliderexist;

	private void Awake()
	{
		mytransform = base.transform;
		if (base.GetComponent<Collider>() != null)
		{
			mycollider = base.GetComponent<Collider>();
			colliderexist = true;
		}
	}

	/// <summary>激活时预约发射启动、停止及隐藏回收三个定时回调。</summary>
	private void OnEnable()
	{
		Invoke("EmitStart", show_time);
		Invoke("EmitFinish", emitfinish_time);
		Invoke("DestroyEmitter", destroy_time);
		move = false;
	}

	/// <summary>定时回调：开始发射粒子与位移，若存在碰撞体则每 0.3 秒脉冲式触发一次伤害判定。</summary>
	public void EmitStart()
	{
		base.GetComponent<LegacyParticleEmitter>().emit = true;
		move = true;
		if (colliderexist)
		{
			InvokeRepeating("RepeatDamage", 0.1f, 0.3f);
		}
	}

	/// <summary>定时回调：停止发射粒子并关闭持续伤害碰撞体。</summary>
	public void EmitFinish()
	{
		base.GetComponent<LegacyParticleEmitter>().emit = false;
		if (colliderexist)
		{
			CancelInvoke("RepeatDamage");
			mycollider.enabled = false;
		}
	}

	/// <summary>定时回调：隐藏当前粒子特效对象以供复用。</summary>
	public void DestroyEmitter()
	{
		base.gameObject.SetActive(false);
	}

	/// <summary>通过瞬时关闭再启用碰撞体强制重触发 OnTriggerEnter，实现多段持续伤害。</summary>
	private void RepeatDamage()
	{
		mycollider.enabled = false;
		mycollider.enabled = true;
	}

	/// <summary>在运动阶段按配置速度向前或向上平移特效节点。</summary>
	private void Update()
	{
		if (move)
		{
			if (!ismoveup)
			{
				mytransform.position += mytransform.forward * Time.deltaTime * movespeed;
			}
			else
			{
				mytransform.position += Vector3.up * Time.deltaTime * movespeed;
			}
		}
	}
}
