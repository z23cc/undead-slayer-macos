using UnityEngine;

/// <summary>
/// 可破坏物体破碎特效组件，负责以慢速播放破碎动画；普通模式延时销毁，奔跑/骑乘模式随背景后移出界后销毁。
/// </summary>
public class Obj_break : MonoBehaviour
{
	public bool isrunning;

	/// <summary>
	/// 设定破碎动画播放速率，并在非奔跑模式下安排 1.2 秒后自动销毁。
	/// </summary>
	private void Start()
	{
		base.GetComponent<Animation>()["obj_break"].speed = 0.25f;
		if (!isrunning)
		{
			Object.Destroy(base.gameObject, 1.2f);
		}
	}

	/// <summary>
	/// 奔跑模式下沿 -Z 轴随场景后退，越过边界（z <= -0.6f）时销毁。
	/// </summary>
	private void Update()
	{
		if (isrunning)
		{
			if (base.transform.position.z > -0.6f)
			{
				base.transform.position += Vector3.forward * -1.8f * Time.deltaTime;
			}
			else
			{
				Object.Destroy(base.gameObject);
			}
		}
	}
}
