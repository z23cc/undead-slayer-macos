using UnityEngine;

/// <summary>
/// 骑马关卡（Stage_ride）中的可拾取灵魂石控制器：沿 -Z 方向高速靠近玩家并持续自转，与玩家碰撞时增加 1 颗灵魂石并归位回收。
/// </summary>
public class SoulStone_soul : MonoBehaviour
{
	private Transform mytransform;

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
		mytransform.rotation = Quaternion.Euler(0f, Random.Range(0, 360), 0f);
	}

	private void OnTriggerEnter(Collider other)
	{
		// 玩家碰触拾取 1 颗灵魂石后，立即将对象复位至 Z=-2 待下次刷出
		if (other == cha1.GetComponent<Collider>())
		{
			script_cha.GetSoulStone(1);
			mytransform.position = -2f * Vector3.forward;
		}
	}

	private void Update()
	{
		if (base.transform.position.z > -0.6f)
		{
			base.transform.position += Vector3.forward * -1.8f * Time.deltaTime;
			mytransform.Rotate(Vector3.up * 500f * Time.deltaTime);
		}
		else
		{
			mytransform.position = -2f * Vector3.forward;
		}
	}
}
