using UnityEngine;

/// <summary>
/// 2 阶灵剑单剑投射物控制器，负责平滑转向追踪锁定目标、触地弹起回旋至控制器及技能结束时垂直升空回收。
/// </summary>
public class SpiritSword_p2 : MonoBehaviour
{
	private bool fireon;

	private Transform mytransform;

	private Transform target;

	private Transform myparent;

	private Vector3 targetpos;

	private Vector3 directionVector;

	private float dt;

	private Collider mycollider;

	private TrailRenderer mytrail;

	private void Awake()
	{
		mytransform = base.transform;
		mycollider = base.GetComponent<Collider>();
		mytrail = GetComponent<TrailRenderer>();
	}

	private void OnEnable()
	{
		mycollider.enabled = false;
		dt = 0f;
		mytrail.enabled = true;
		fireon = true;
	}

	private void Start()
	{
		myparent = mytransform.parent;
		FireSword(myparent);
		mytransform.parent = null;
	}

	/// <summary>
	/// 启用伤害判定并将追踪目标切换为指定敌人。
	/// </summary>
	public void FireSword(Transform enemy)
	{
		mycollider.enabled = true;
		target = enemy;
	}

	/// <summary>
	/// 结束追踪攻击并切换为垂直升空收剑状态。
	/// </summary>
	public void FinishSword()
	{
		mycollider.enabled = false;
		fireon = false;
		dt = 0f;
	}

	/// <summary>
	/// 每帧执行追踪转向飞行：触及地面（y &lt;= 0）时关闭判定向上弹回并返航至控制器，结束后升至高空隐藏。
	/// </summary>
	private void Update()
	{
		if (fireon)
		{
			if (mytransform.position.y > 0f)
			{
				// 返航时保持较低转向速度，追敌时随时间加速收紧转向半径
				if (target == myparent)
				{
					dt = 2f;
				}
				else if (dt < 10f)
				{
					dt += Time.deltaTime * 5f;
				}
				if (target != null)
				{
					targetpos = target.position;
				}
				directionVector = targetpos - mytransform.position;
				if (directionVector != Vector3.zero)
				{
					mytransform.rotation = Quaternion.Lerp(mytransform.rotation, Quaternion.LookRotation(directionVector), 4f * dt * Time.deltaTime);
				}
				mytransform.position += mytransform.forward * Time.deltaTime * 1.8f;
			}
			else
			{
				// 俯冲触地后向上拉起并切回返航目标
				mycollider.enabled = false;
				target = myparent;
				mytransform.forward = Vector3.up;
				mytransform.position += mytransform.forward * Time.deltaTime * 1.8f;
				dt = 0f;
			}
		}
		else
		{
			mytransform.forward = Vector3.up;
			mytransform.position += mytransform.forward * Time.deltaTime * 1.8f;
			if (mytransform.position.y > 1f)
			{
				base.gameObject.SetActive(false);
				mytrail.enabled = false;
			}
		}
	}
}
