using UnityEngine;

/// <summary>
/// 骑马关卡（Stage_ride）跑道障碍物控制器：沿 -Z 方向高速移向玩家，撞击玩家触发破碎特效并使其摔落，撞击敌方层（Layer 8）或越界后归位回收。
/// </summary>
public class SoulStone_obj : MonoBehaviour
{
	private Transform mytransform;

	public Transform obj_break;

	private GameObject cha1;

	private Cha_Control_ride_cha script_cha;

	private void Awake()
	{
		mytransform = base.transform;
	}

	private void Start()
	{
		cha1 = GameObject.FindWithTag("Player");
		script_cha = cha1.GetComponent<Cha_Control_ride_cha>();
	}

	private void OnTriggerEnter(Collider other)
	{
		// 撞到玩家：生成破碎特效并令骑乘角色摔倒；撞到 Layer 8（敌方层）：仅破碎回收
		if (other == cha1.GetComponent<Collider>())
		{
			Object.Instantiate(obj_break, mytransform.position, mytransform.rotation);
			script_cha.FallDown();
			mytransform.position = -2f * Vector3.forward;
		}
		else if (other.gameObject.layer == 8)
		{
			Object.Instantiate(obj_break, mytransform.position, mytransform.rotation);
			mytransform.position = -2f * Vector3.forward;
		}
	}

	private void Update()
	{
		if (base.transform.position.z > -0.6f)
		{
			base.transform.position += Vector3.forward * -1.8f * Time.deltaTime;
		}
		else
		{
			mytransform.position = -2f * Vector3.forward;
		}
	}
}
