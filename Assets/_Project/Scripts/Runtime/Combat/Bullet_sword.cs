using UnityEngine;

/// <summary>
/// 升龙剑/剑气技能投射物组件，每帧沿世界 Y 轴向上匀速缓升。
/// </summary>
public class Bullet_sword : MonoBehaviour
{
	private Transform mytransform;

	private void Awake()
	{
		mytransform = base.transform;
	}

	private void Update()
	{
		mytransform.position += Vector3.up * Time.deltaTime * 0.1f;
	}
}
