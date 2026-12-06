using UnityEngine;

/// <summary>
/// 连射机枪/机关炮技能控制器：按时间轴依次经历“生成(0~0.6s) → 双光束连射并每 0.2 秒刷新碰撞判定(0.6~4s) → 销毁(4~4.5s)”，4.5 秒后解除父级并失活回收。
/// </summary>
public class Sk_machinegun : MonoBehaviour
{
	private Transform mytransform;

	private float delay;

	private Collider mycollider;

	private bool shooton;

	public Transform beam1;

	public Transform beam2;

	private void Awake()
	{
		mytransform = base.transform;
		mycollider = base.GetComponent<Collider>();
		base.GetComponent<Animation>()["shoot"].speed = 0.2f;
		base.GetComponent<Animation>()["creat"].speed = 0.5f;
		base.GetComponent<Animation>()["destroy"].speed = 0.4f;
	}

	private void Start()
	{
	}

	private void OnEnable()
	{
		shooton = false;
		delay = 0f;
		InvokeRepeating("Shoot", 0.8f, 0.2f);
		base.GetComponent<Animation>().Play("creat");
		beam1.GetComponent<LegacyParticleEmitter>().emit = false;
		beam2.GetComponent<LegacyParticleEmitter>().emit = false;
		mycollider.enabled = false;
	}

	/// <summary>周期性重置碰撞体开关以实现高速连射的多段伤害判定。</summary>
	public void Shoot()
	{
		mycollider.enabled = false;
		mycollider.enabled = true;
	}

	private void Update()
	{
		delay += Time.deltaTime;
		if (delay > 4.5f)
		{
			base.gameObject.SetActive(false);
			mytransform.position = Vector3.one * 40f;
			mytransform.parent = null;
		}
		else if (delay > 4f)
		{
			beam1.GetComponent<LegacyParticleEmitter>().emit = false;
			beam2.GetComponent<LegacyParticleEmitter>().emit = false;
			base.GetComponent<Animation>().Play("destroy");
			CancelInvoke("Shoot");
			mycollider.enabled = false;
		}
		else if (delay > 0.6f && !shooton)
		{
			shooton = true;
			beam1.GetComponent<LegacyParticleEmitter>().emit = true;
			beam2.GetComponent<LegacyParticleEmitter>().emit = true;
			base.GetComponent<Animation>().Play("shoot");
		}
	}
}
