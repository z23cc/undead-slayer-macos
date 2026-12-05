using UnityEngine;

/// <summary>
/// 骑马奔袭关卡主摄像机控制器。
/// 驱动相机围绕基准点做轻微正弦左右摆动并始终注视骑乘主角，在碰撞或攻击命中时触发震屏与 FOV 缩近回弹。
/// </summary>
public class Cam_Move_ride : MonoBehaviour
{
	public Transform cha1;

	private Transform mytransform;

	private Vector3 camPos = new Vector3(0f, 1.3f, -0.8f);

	private int dx = 1;

	private Vector3 hit_shake1 = new Vector3(0.1f, 0f, 0.06f);

	private Camera mycamera;

	private void Awake()
	{
		mytransform = base.transform;
		mycamera = base.GetComponent<Camera>();
	}

	/// <summary>
	/// 触发骑乘打击震屏，并将 FOV 瞬时缩近 1°（下限 23°）以增强速度与冲击感。
	/// </summary>
	public void Hitcam()
	{
		dx = -dx;
		mytransform.position += hit_shake1 * dx;
		if (mycamera.fieldOfView > 23f)
		{
			mycamera.fieldOfView--;
		}
	}

	/// <summary>
	/// 每帧注视主角、叠加正弦横向摇摆并将 FOV 平滑恢复至默认 38°。
	/// </summary>
	private void Update()
	{
		mytransform.LookAt(cha1);
		mytransform.position = camPos + Vector3.right * Mathf.Sin(Time.time * 0.5f) * 0.8f;
		if (mycamera.fieldOfView < 38f)
		{
			mycamera.fieldOfView = Mathf.Lerp(mycamera.fieldOfView, 38f, Time.deltaTime * 3f);
		}
		else
		{
			mycamera.fieldOfView = 38f;
		}
	}
}
