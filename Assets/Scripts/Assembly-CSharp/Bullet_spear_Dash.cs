using UnityEngine;

/// <summary>
/// 长枪突刺冲锋弹幕特效控制器：前摇 0.4 秒后向前高速拉长突刺（Z 缩放超过 3 后定型并进入收缩阶段），最终缩至 Z < 0.1 时失活。
/// </summary>
public class Bullet_spear_Dash : MonoBehaviour
{
	private Transform mytransform;

	private Vector3 originscale;

	private float delay;

	private bool shoot;

	private void Awake()
	{
		mytransform = base.transform;
		originscale = mytransform.localScale;
	}

	private void OnEnable()
	{
		mytransform.localScale = originscale;
		delay = 0f;
		shoot = false;
	}

	private void Update()
	{
		if (delay < 0.4f)
		{
			delay += Time.deltaTime;
		}
		else if (!shoot)
		{
			// 突刺阶段：前推并高速拉长 Z 轴，超过 3 后重置为 (2, 2, 4) 切入回收阶段
			mytransform.position += mytransform.forward * Time.deltaTime * 1.5f;
			mytransform.localScale += Vector3.forward * 30f * Time.deltaTime;
			if (mytransform.localScale.z > 3f)
			{
				mytransform.localScale = Vector3.one * 2f + Vector3.forward * 2f;
				shoot = true;
			}
		}
		else if (shoot)
		{
			mytransform.localScale -= Vector3.forward * 3f * Time.deltaTime;
			mytransform.position += mytransform.forward * Time.deltaTime * 0.5f;
			if (mytransform.localScale.z < 0.1f)
			{
				base.gameObject.SetActive(false);
			}
		}
	}
}
