using UnityEngine;

/// <summary>
/// 通用 UI 正交摄像机初始化脚本，将投影矩阵固定为 3:2 比例（[-1.5, 1.5] x [-1, 1]）以统一不同屏幕宽高比的界面绘制。
/// </summary>
public class Cam_UI : MonoBehaviour
{
	private Camera myCam;

	private void OnEnable()
	{
		if (myCam == null)
		{
			myCam = base.GetComponent<Camera>();
		}
		if (myCam != null)
		{
			myCam.projectionMatrix = Matrix4x4.Ortho(-1.5f, 1.5f, -1f, 1f, 0.3f, 5f);
			ScreenAdapter.ApplyUiCamera(myCam);
		}
	}

	private void Start()
	{
		OnEnable();
	}
}
