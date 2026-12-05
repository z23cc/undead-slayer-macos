using UnityEngine;

/// <summary>
/// 落雷技能投射物组件，激活时在玩家正上方小范围随机偏移处生成，渲染开启后垂直下落并贴合地面。
/// </summary>
public class Bullet_lightning : MonoBehaviour
{
	private Transform cha1;

	private Transform mytransform;

	private void Awake()
	{
		mytransform = base.transform;
		cha1 = GameObject.FindWithTag("Player").transform;
	}

	/// <summary>
	/// 激活时将落雷定位至玩家上方 1.5 单位并附加微小水平随机偏移。
	/// </summary>
	private void OnEnable()
	{
		mytransform.position = cha1.transform.position + new Vector3(Random.Range(-0.02f, 0.04f), 1.5f, Random.Range(-0.02f, 0.04f));
	}

	/// <summary>
	/// 渲染开启后高速竖直下落，触地后将高度钳位到地面（Y = 0）。
	/// </summary>
	private void Update()
	{
		if (base.GetComponent<Renderer>().enabled)
		{
			if (mytransform.position.y > 0f)
			{
				mytransform.position -= Vector3.up * 5f * Time.deltaTime;
			}
			else
			{
				mytransform.position = Vector3.right * mytransform.position.x + Vector3.forward * mytransform.position.z;
			}
		}
	}
}
