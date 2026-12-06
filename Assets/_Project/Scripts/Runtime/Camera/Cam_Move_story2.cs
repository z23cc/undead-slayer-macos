using UnityEngine;

/// <summary>
/// 剧情过场镜头后拉推镜控制器（用于 Story_4 场景）。
/// 负责以 30° 透视投影沿 Z 轴加速后退，在指定景深区间淡入淡出 26 岁夏侯惇的角色特写立绘与对白，并提供 NEXT 跳过按钮。
/// </summary>
public class Cam_Move_story2 : MonoBehaviour
{
	public Texture2D cha_cutin;

	public Texture2D txt_box;

	public GUIStyle bt_skip;

	private bool trans;

	private float updelay;

	private float color_alpha;

	private bool showcut;

	public GUISkin basic;

	private int language;

	private string chaname;

	private string speech;

	private Camera myCam;

	private float lastAspect = -1f;

	/// <summary>
	/// 初始化 30° 透视投影矩阵，并按通关进度选择新档序章或尾声版本的夏侯惇立绘与台词。
	/// </summary>
	private void Start()
	{
		myCam = base.GetComponent<Camera>();
		UpdateProjectionIfNeeded();
		language = PlayerPrefs.GetInt("language");
		chaname = Language.intxt[language, 71] + " , 26 " + Language.intxt[language, 361];
		int maxStageIndex = Crypto.Load_int_key(SaveKeys.MaxStageIndex);
		if (maxStageIndex != -1)
		{
			Object.Destroy(GameObject.Find("back_head"));
			cha_cutin = Resources.Load("cc_cha3") as Texture2D;
			speech = Language.intxt[language, 373];
		}
		else
		{
			speech = Language.intxt[language, 49];
		}
	}

	/// <summary>
	/// 立即将角色立绘透明度清零，供切场前隐藏特写使用。
	/// </summary>
	public void ShowOff()
	{
		color_alpha = 0f;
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
			myCam.projectionMatrix = Matrix4x4.Perspective(30f, aspect, 0.01f, 10f);
		}
	}

	/// <summary>
	/// 驱动镜头沿 -Z 方向加速后拉并在 z &lt; -4f 时触发 2 秒转场，同时控制立绘透明度渐变。
	/// </summary>
	private void Update()
	{
		UpdateProjectionIfNeeded();
		updelay += Time.deltaTime * 0.1f;
		base.transform.position -= new Vector3(0f, 0f, 1f) * Time.deltaTime * updelay;
		if (base.transform.position.z < -4f && !trans)
		{
			GameObject.Find("scene_trans").GetComponent<Story_trans>().ScreenOn(2f);
			trans = true;
			updelay = 0f;
		}
		if (!trans && (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.JoystickButton0)))
		{
			GameObject.Find("scene_trans").GetComponent<Story_trans>().ScreenOn(1f);
			trans = true;
		}
		if (showcut)
		{
			if (color_alpha < 1f)
			{
				color_alpha += Time.deltaTime * 2f;
			}
			else
			{
				color_alpha = 1f;
			}
		}
		else if (color_alpha > 0f)
		{
			color_alpha -= Time.deltaTime * 2f;
		}
		else
		{
			color_alpha = 0f;
		}
	}

	/// <summary>
	/// 在镜头行进至 z ∈ [-3.2f, -1.2f) 区间时展示角色特写与对白，并持续提供右下角 NEXT 跳过按钮。
	/// </summary>
	private void OnGUI()
	{
		GUI.matrix = ScreenAdapter.GuiMatrix;
		GUI.skin = basic;
		GUI.depth = -5;
		GUI.BeginGroup(new Rect(0f, 0f, ScreenAdapter.ReferenceWidth, ScreenAdapter.ReferenceHeight));
		try
		{
			GUI.color = new Color(1f, 1f, 1f, color_alpha);
			GUI.DrawTexture(Crypto.Rect2(216f, 0f, 320f, 320f), cha_cutin);
			if (base.transform.position.z < -3.2f)
			{
				showcut = false;
			}
			else if (base.transform.position.z < -1.2f)
			{
				showcut = true;
				GUI.Label(Crypto.Rect2(0f, 280f, 480f, 20f), chaname, "txt12_w");
				GUI.DrawTexture(Crypto.Rect2(80f, 40f, 256f, 64f), txt_box);
				GUI.Label(Crypto.Rect2(88f, 60f, 240f, 20f), speech, "txt12_0");
			}
			if (GUI.Button(Crypto.Rect2(400f, 290f, 64f, 32f), "NEXT", bt_skip))
			{
				GameObject.Find("scene_trans").GetComponent<Story_trans>().ScreenOn(1f);
			}
		}
		finally
		{
			GUI.EndGroup();
		}
	}
}
