using UnityEngine;

/// <summary>
/// 通用加速箭矢弹体控制器：启用时沿 Z 轴从 0 拉伸至原始尺寸，速度从 -1 蓄力加速至 bullet_speed（大于 0 后开始前进），到达 delay_finish 后回收。
/// </summary>
public class Bullet_arrow_general : MonoBehaviour
{
	public float accel_factor = 3f;

	public float bullet_speed;

	public int growspeed = 2;

	private Transform mytransform;

	public float delay_finish = 3f;

	private float delay;

	private float accel_speed;

	private Vector3 originscale;

	private Vector3 startscale;

	private void Awake()
	{
		mytransform = base.transform;
		originscale = mytransform.localScale;
		startscale = originscale;
		startscale[2] = 0f;
	}

	private void OnEnable()
	{
		mytransform.GetChild(0).GetComponent<LegacyParticleEmitter>().emit = true;
		mytransform.localScale = startscale;
		accel_speed = -1f;
		delay = 0f;
	}

	private void Update()
	{
		mytransform.localScale = Vector3.MoveTowards(mytransform.localScale, originscale, Time.deltaTime * (float)growspeed);
		accel_speed = Mathf.MoveTowards(accel_speed, bullet_speed, Time.deltaTime * accel_factor);
		delay += Time.deltaTime;
		if (delay > delay_finish)
		{
			base.gameObject.SetActive(false);
			mytransform.GetChild(0).GetComponent<LegacyParticleEmitter>().emit = false;
			delay = 0f;
		}
		// accel_speed 从 -1 起步充当短暂蓄力停顿，升至正值后才驱动箭矢前进
		if (accel_speed > 0f)
		{
			mytransform.position += mytransform.forward * Time.deltaTime * accel_speed;
		}
	}
}
