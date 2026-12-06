using UnityEngine;

/// <summary>
/// 蛇形/阵法持续伤害区域载体：启用后由零放大至原尺寸、激活双子节点与粒子并每 0.5 秒刷新碰撞判定，6 秒后收缩停发，8 秒后失活。
/// </summary>
public class Snake_base : MonoBehaviour
{
	private Transform mytransform;

	private float finish_delay;

	private Collider mycollider;

	private void Awake()
	{
		mytransform = base.transform;
		mycollider = base.GetComponent<Collider>();
	}

	private void OnEnable()
	{
		finish_delay = 0f;
		mytransform.localScale = Vector3.zero;
		mytransform.GetChild(0).gameObject.SetActive(true);
		mytransform.GetChild(1).gameObject.SetActive(true);
		base.GetComponent<LegacyParticleEmitter>().emit = true;
		InvokeRepeating("ColliderOn", 0.3f, 0.5f);
	}

	/// <summary>通过瞬时关开碰撞体周期性触发多段范围伤害。</summary>
	private void ColliderOn()
	{
		mycollider.enabled = false;
		mycollider.enabled = true;
	}

	private void Update()
	{
		finish_delay += Time.deltaTime;
		if (finish_delay > 8f)
		{
			base.gameObject.SetActive(false);
			mytransform.GetChild(0).gameObject.SetActive(false);
			mytransform.GetChild(1).gameObject.SetActive(false);
			CancelInvoke();
		}
		else if (finish_delay > 6f)
		{
			base.GetComponent<LegacyParticleEmitter>().emit = false;
			mytransform.localScale = Vector3.MoveTowards(mytransform.localScale, Vector3.zero, Time.deltaTime * 3f);
		}
		else
		{
			mytransform.localScale = Vector3.MoveTowards(mytransform.localScale, Vector3.one, Time.deltaTime * 3f);
		}
	}
}
