using UnityEngine;

/// <summary>
/// 游戏启动标题界面（Intro）开场镜头控制器。
/// 驱动正交相机从右侧特写平滑归中并展开视野（dx: 0.1f -&gt; 1f），展开过 0.8f 时唤醒标题界面 UI_intro。
/// </summary>
public class Cam_intro : MonoBehaviour
{
	private float dx = 0.1f;

	private bool startui;

	public Transform UI_intro;

	private Transform mytransform;

	private Camera mycamera;

	private void Awake()
	{
		mytransform = base.transform;
		mycamera = base.GetComponent<Camera>();
	}

	private void Start()
	{
		mycamera.orthographicSize = dx;
		mytransform.position = Vector3.right * 1f;
	}

	/// <summary>
	/// 平滑归中镜头位置并扩大正交投影尺寸，当缩放因子 dx 超过 0.8f 时激活标题 GUI。
	/// </summary>
	private void Update()
	{
		mytransform.position = Vector3.Lerp(mytransform.position, Vector3.zero, Time.deltaTime * 1f);
		dx = Mathf.Lerp(dx, 1f, Time.deltaTime);
		mycamera.projectionMatrix = Matrix4x4.Ortho(-1.5f * dx, 1.5f * dx, 0f - dx, dx, 0.3f, 5f);
		if (dx > 0.8f && !startui)
		{
			UI_intro.GetComponent<UI_intro>().StartGUI();
			startui = true;
		}
	}
}
