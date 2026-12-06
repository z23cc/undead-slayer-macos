using UnityEngine;

/// <summary>
/// 战斗加载过渡场景摄像机控制器。
/// 以 50° 透视投影持续注视奔跑中的战马，并在屏幕上渲染上下黑边、Loading 图标与随机多语言提示语。
/// </summary>
public class Cam_Loading : MonoBehaviour
{
	public Texture2D txt_loading;

	public Texture2D black;

	public GUISkin basicSkin;

	private bool stopCam;

	private Transform horse;

	private int tip_idx;

	private int language;

	private Camera myCam;

	private float lastAspect = -1f;

	/// <summary>
	/// 按当前屏幕有效宽屏比例初始化 50° 透视投影矩阵，定位战马目标并从提示表（索引 311~330）随机抽取一条加载提示。
	/// </summary>
	private void Start()
	{
		myCam = base.GetComponent<Camera>();
		UpdateProjectionIfNeeded();
		horse = GameObject.Find("pet_horse_riding").transform;
		language = PlayerPrefs.GetInt("language");
		tip_idx = Random.Range(311, 331);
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
	/// 停止追踪战马，用于加载动画退场阶段。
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

	private void OnGUI()
	{
		ScreenAdapter.DrawFullScreenCinemaBars(black, 64f, 64f);
		GUI.matrix = ScreenAdapter.GuiMatrix;
		GUI.skin = basicSkin;
		GUI.DrawTexture(Crypto.Rect2(370f, 292f, 100f, 25f), txt_loading);
		GUI.Label(Crypto.Rect2(0f, 266f, 480f, 16f), Language.intxt[language, tip_idx], "txt12_w");
	}
}
