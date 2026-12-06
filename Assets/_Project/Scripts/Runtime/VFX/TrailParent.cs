using UnityEngine;

/// <summary>
/// 拖尾特效位置跟随组件，每帧将自身坐标同步至场景中的玩家（"Player"）对象位置。
/// </summary>
public class TrailParent : MonoBehaviour
{
	private Transform parent_cha;

	private Transform mytransform;

	private void Awake()
	{
		mytransform = base.transform;
		parent_cha = GameObject.FindWithTag("Player").transform;
	}

	private void Update()
	{
		mytransform.position = parent_cha.position;
	}
}
