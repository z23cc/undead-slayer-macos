using UnityEngine;

/// <summary>
/// 追踪型魔法飞弹控制器：每 0.1 秒在水平面重新朝玩家计算朝向并平滑转向追踪，超过存活时间 closetime 后逐步缩小直至回收。
/// </summary>
public class Bullet_magicmissile : MonoBehaviour
{
	public float closetime = 3f;

	private float delay;

	public float homingrate;

	public float homingspeed;

	private Transform cha1;

	private Transform mytransform;

	private Vector3 directionVector;

	private Quaternion rotate;

	private Vector3 originscale;

	private Vector3 reduceVector;

	private void Awake()
	{
		mytransform = base.transform;
		originscale = mytransform.localScale;
	}

	private void Start()
	{
		cha1 = GameObject.FindWithTag("Player").transform;
		InvokeRepeating("SetDir", 0f, 0.1f);
		reduceVector = new Vector3(0.5f, 1f, 1f);
	}

	private void OnEnable()
	{
		delay = 0f;
		mytransform.localScale = originscale;
	}

	/// <summary>忽略高度差，重新计算指向玩家的水平目标朝向四元数。</summary>
	public void SetDir()
	{
		directionVector = cha1.position - mytransform.position;
		directionVector[1] = 0f;
		if (directionVector != Vector3.zero)
		{
			rotate = Quaternion.LookRotation(directionVector);
		}
	}

	private void Update()
	{
		mytransform.rotation = Quaternion.Lerp(mytransform.rotation, rotate, Time.deltaTime * homingrate);
		mytransform.position += mytransform.forward * Time.deltaTime * homingspeed;
		delay += Time.deltaTime;
		if (delay > closetime)
		{
			mytransform.localScale -= reduceVector * Time.deltaTime * 1.5f;
			if (mytransform.localScale.z < 0.02f)
			{
				base.gameObject.SetActive(false);
				mytransform.position = Vector3.one * 4f;
			}
		}
	}
}
