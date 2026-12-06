using UnityEngine;

/// <summary>
/// 飞虫持续攻击技能控制器：启用后开启自身与子节点粒子并每 0.3 秒刷新碰撞体造成多段伤害，3 秒后停止发射与判定，6 秒后失活。
/// </summary>
public class Sk_flybug : MonoBehaviour
{
	private Transform mytransform;

	private float delay;

	private Collider mycollider;

	private bool shootfinish;

	private void Awake()
	{
		mytransform = base.transform;
		mycollider = base.GetComponent<Collider>();
	}

	private void OnEnable()
	{
		shootfinish = false;
		delay = 0f;
		InvokeRepeating("Shoot", 0.5f, 0.3f);
		base.GetComponent<LegacyParticleEmitter>().emit = true;
		mytransform.GetChild(0).GetComponent<LegacyParticleEmitter>().emit = true;
		mycollider.enabled = false;
	}

	/// <summary>通过瞬时关开碰撞体周期性触发多段命中。</summary>
	public void Shoot()
	{
		mycollider.enabled = false;
		mycollider.enabled = true;
	}

	private void Update()
	{
		delay += Time.deltaTime;
		if (delay > 6f)
		{
			base.gameObject.SetActive(false);
			mytransform.GetChild(0).gameObject.SetActive(false);
		}
		else if (delay > 3f && !shootfinish)
		{
			base.GetComponent<LegacyParticleEmitter>().emit = false;
			mytransform.GetChild(0).GetComponent<LegacyParticleEmitter>().emit = false;
			CancelInvoke("Shoot");
			mycollider.enabled = false;
			shootfinish = true;
		}
	}
}
