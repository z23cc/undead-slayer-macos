using UnityEngine;

/// <summary>
/// 箭雨技能单支下落箭矢子对象组件，垂直坠落至近地面后继续下沉并沿 Y 轴缩短，生成 1 秒后自动销毁。
/// </summary>
public class Bullet_arrowshower_sub : MonoBehaviour
{
	private Transform mytransform;

	private void Awake()
	{
		mytransform = base.transform;
		Object.Destroy(base.gameObject, 1f);
	}

	/// <summary>
	/// 高于 0.2 时快速下落；触近地面后减速下沉并沿 Y 轴缩短模拟箭身刺入地面效果。
	/// </summary>
	private void Update()
	{
		if (mytransform.position.y > 0.2f)
		{
			mytransform.position -= Vector3.up * Time.deltaTime * 3f;
		}
		else if (mytransform.localScale.y > 0f)
		{
			mytransform.position -= Vector3.up * Time.deltaTime;
			mytransform.localScale -= Vector3.up * Time.deltaTime;
		}
	}
}
