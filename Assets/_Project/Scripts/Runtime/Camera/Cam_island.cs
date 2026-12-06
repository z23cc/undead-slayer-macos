using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 关卡切入过渡场景（岛屿/据点远景）摄像机控制器。
/// 缓慢后拉镜头并抬升背景，当 Z 轴后移超过 -0.7f 时显示加载字样并切换到主战斗场景 Stage。
/// </summary>
public class Cam_island : MonoBehaviour
{
	private Transform mytransform;

	public Transform bg;

	private bool next;

	public Texture2D txt_loading;

	private void Awake()
	{
		mytransform = base.transform;
	}

	/// <summary>
	/// 沿 -Z 缓慢拉远相机并上移背景层；到达阈值 z &lt; -0.7f 后触发加载 Stage 场景。
	/// </summary>
	private void Update()
	{
		if (!next)
		{
			mytransform.position -= Vector3.forward * Time.deltaTime * 0.1f;
			if (mytransform.position.z < -0.7f)
			{
				next = true;
				SceneManager.LoadScene("Stage");
			}
			bg.position = Vector3.Lerp(bg.position, Vector3.up * 0.5f, Time.deltaTime * 0.5f);
		}
	}

	private void OnGUI()
	{
		GUI.matrix = ScreenAdapter.GuiMatrix;
		if (next)
		{
			GUI.DrawTexture(Crypto.Rect2(370f, 286f, 100f, 25f), txt_loading);
		}
	}
}
