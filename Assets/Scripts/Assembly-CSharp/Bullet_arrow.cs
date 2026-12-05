using UnityEngine;

/// <summary>
/// 通用直线箭矢投射物组件，每帧按 bullet_speed 沿自身正前方匀速飞行。
/// </summary>
public class Bullet_arrow : MonoBehaviour
{
	public float bullet_speed;

	private Transform mytransform;

	private void Awake()
	{
		mytransform = base.transform;
	}

	private void Update()
	{
		mytransform.position += mytransform.forward * Time.deltaTime * bullet_speed;
	}
}
