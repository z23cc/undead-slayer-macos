using UnityEngine;

/// <summary>
/// 骑乘关卡拾取包裹道具组件，触发拾取后附着至角色左手手指骨骼并平滑放大保持竖直朝上。
/// </summary>
public class Obj_Pocket : MonoBehaviour
{
	private Transform mytransform;

	private Transform hand;

	private bool pick;

	private void Awake()
	{
		mytransform = base.transform;
		mytransform.localScale = Vector3.zero;
	}

	/// <summary>
	/// 查找角色左手手指骨骼节点并将包裹对象挂载至其下方。
	/// </summary>
	public void PickPocket()
	{
		hand = GameObject.Find("Bip01 L Finger0").transform;
		pick = true;
		mytransform.position = hand.position;
		mytransform.parent = hand;
	}

	/// <summary>
	/// 拾取状态下平滑插值放大至 0.6 倍并强制保持模型上方向与世界 Y 轴一致。
	/// </summary>
	private void Update()
	{
		if (pick)
		{
			mytransform.localScale = Vector3.Lerp(mytransform.localScale, Vector3.one * 0.6f, Time.deltaTime * 7f);
			mytransform.up = Vector3.up;
		}
	}
}
