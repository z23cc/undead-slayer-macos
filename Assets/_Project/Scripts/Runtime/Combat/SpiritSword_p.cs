using UnityEngine;

/// <summary>
/// 灵剑/飞剑技能的单把追踪飞剑控制器：激活后先沿 Z 轴拉伸成型，发射后脱离父节点持续转向追击敌人，触地后隐藏回收。
/// </summary>
public class SpiritSword_p : MonoBehaviour
{
	private bool fireon;

	private Transform mytransform;

	private Transform target;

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
		mytransform.localScale = Vector3.right + Vector3.up;
		mycollider.enabled = false;
		dt = 0f;
	}

	/// <summary>解锁发射状态：脱离父物体并启用碰撞体与拖尾，锁定指定敌人开始追踪。</summary>
	public void FireSword(Transform enemy)
	{
		mycollider.enabled = true;
		mytransform.parent = null;
		fireon = true;
		target = enemy;
		mytrail.enabled = true;
	}

	private void Update()
	{
		if (fireon)
		{
			// 仍在空中时逐步加大转向系数 dt（上限 10）并朝目标持续追踪；落至 Y<=0 后失活回收
			if (mytransform.position.y > 0f)
			{
				if (dt < 10f)
				{
					dt += Time.deltaTime * 5f;
				}
				if ((bool)target)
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
				mycollider.enabled = false;
				mytrail.enabled = false;
				fireon = false;
				base.gameObject.SetActive(false);
			}
		}
		else if (mytransform.localScale.z < 1f)
		{
			mytransform.localScale += Vector3.forward * Time.deltaTime * 6f;
		}
		else
		{
			mytransform.localScale = Vector3.one;
		}
	}
}
