using UnityEngine;

/// <summary>
/// 均匀膨胀型粒子攻击区控制器：启用时开启粒子发射与碰撞并按 expand_factor 逐帧等比放大，定时调用 StopEmit 停止发射/判定、finishObj 失活回收。
/// </summary>
public class Bullet_particle2 : MonoBehaviour
{
	public float emitfinishdelay;

	public float disable_delay;

	public float expand_factor;

	private Transform mytransform;

	private Vector3 originscale;

	private void Awake()
	{
		mytransform = base.transform;
		originscale = mytransform.localScale;
	}

	private void OnEnable()
	{
		Invoke("StopEmit", emitfinishdelay);
		Invoke("finishObj", disable_delay);
		base.GetComponent<LegacyParticleEmitter>().emit = true;
		mytransform.localScale = originscale;
		base.GetComponent<Collider>().enabled = true;
	}

	/// <summary>停止粒子发射并关闭伤害碰撞体。</summary>
	private void StopEmit()
	{
		base.GetComponent<LegacyParticleEmitter>().emit = false;
		base.GetComponent<Collider>().enabled = false;
	}

	/// <summary>失活对象以供复用。</summary>
	private void finishObj()
	{
		base.gameObject.SetActive(false);
	}

	private void Update()
	{
		mytransform.localScale += Vector3.one * Time.deltaTime * expand_factor;
	}
}
