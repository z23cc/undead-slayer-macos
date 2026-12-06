using UnityEngine;

/// <summary>
/// 加载界面骑马角色同步组件，循环播放骑乘动画并每帧对齐马匹脊椎位置与整体朝向。
/// </summary>
public class Loading_cha : MonoBehaviour
{
	public Transform horseSpine;

	public Transform horse;

	private Transform mytransform;

	private void Awake()
	{
		mytransform = base.transform;
	}

	private void Start()
	{
		base.GetComponent<Animation>()["ride2"].speed = 0.7f;
		base.GetComponent<Animation>().Play("ride2");
	}

	/// <summary>
	/// 将角色贴合到马匹脊椎节点下方轻微偏移处并同步马匹旋转。
	/// </summary>
	private void Update()
	{
		mytransform.position = horseSpine.position + Vector3.up * -0.085f;
		mytransform.rotation = horse.rotation;
	}
}
