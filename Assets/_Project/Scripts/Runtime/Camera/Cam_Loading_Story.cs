using UnityEngine;

/// <summary>
/// 剧情过场专用精简加载摄像机控制器（无黑边与提示文本）。
/// 以 50° 透视投影持续注视过场奔跑中的战马，直至外部调用 DisappearCam 停止跟随。
/// </summary>
public class Cam_Loading_Story : MonoBehaviour
{
	private bool stopCam;

	private Transform horse;

	private Camera myCam;

	private float lastAspect = -1f;

	private void Start()
	{
		myCam = base.GetComponent<Camera>();
		UpdateProjectionIfNeeded();
		horse = GameObject.Find("pet_horse_riding").transform;
	}

	private void UpdateProjectionIfNeeded()
	{
		if (myCam == null)
		{
			return;
		}
		float aspect = ScreenAdapter.Active3DAspect;
		if (!Mathf.Approximately(lastAspect, aspect))
		{
			lastAspect = aspect;
			myCam.projectionMatrix = Matrix4x4.Perspective(50f, aspect, 0.01f, 20f);
		}
	}

	/// <summary>
	/// 停止注视战马，用于切场过渡阶段。
	/// </summary>
	public void DisappearCam()
	{
		stopCam = true;
	}

	private void Update()
	{
		UpdateProjectionIfNeeded();
		if (!stopCam)
		{
			base.transform.LookAt(horse.position + new Vector3(-0.4f, 0.16f, 0f));
		}
	}
}
