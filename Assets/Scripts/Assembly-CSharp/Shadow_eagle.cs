using UnityEngine;

/// <summary>
/// 飞鹰宠物地面阴影贴地组件，每帧将阴影对象的 Y 轴高度固定在 0.002f 以防止与地面深度冲突闪烁。
/// </summary>
public class Shadow_eagle : MonoBehaviour
{
	private Transform mytransform;

	private Vector3 shadowpos;

	private void Awake()
	{
		mytransform = base.transform;
	}

	private void Start()
	{
	}

	private void Update()
	{
		shadowpos = mytransform.position;
		shadowpos[1] = 0.002f;
		mytransform.position = shadowpos;
	}
}
