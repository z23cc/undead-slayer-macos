using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 剧情过场镜头垂直推进控制器（用于 Story_5 终幕及其他纵向推镜场景）。
/// 驱动相机沿 Y 轴加速上移并在越过阈值时触发转场；在 Story_5 中额外以正交投影渲染角色立绘与对白气泡。
/// </summary>
public class Cam_Move_story : MonoBehaviour
{
	public Texture2D cha_cutin;

	public Texture2D txt_box;

	private Transform mytransform;

	private bool trans;

	private float updelay;

	private float color_alpha;

	private bool showcut;

	private bool story_final;

	public GUISkin basic;

	private string chaname;

	private string speech;

	private int language;

	private Camera childCam;

	private float lastAspect = -1f;

	private void Awake()
	{
		mytransform = base.transform;
	}

	/// <summary>
	/// 在 Story_5 中配置正交矩阵并根据通关进度加载对应角色立绘与对白（新档为曹操 34 岁，尾声为夏侯渊 36 岁）；其余场景配置子相机透视投影。
	/// </summary>
	private void Start()
	{
		if (SceneManager.GetActiveScene().name == "Story_5")
		{
			base.GetComponent<Camera>().projectionMatrix = Matrix4x4.Ortho(-1.5f, 1.5f, -1f, 1f, 0.01f, 10f);
			story_final = true;
			language = PlayerPrefs.GetInt("language");
			int maxStageIndex = Crypto.Load_int_key(SaveKeys.MaxStageIndex);
			if (maxStageIndex != -1)
			{
				cha_cutin = Resources.Load("cc_yun0") as Texture2D;
				chaname = Language.intxt[language, 372] + " , 36 " + Language.intxt[language, 361];
				speech = Language.intxt[language, 374];
			}
			else
			{
				chaname = Language.intxt[language, 72] + " , 34 " + Language.intxt[language, 361];
				speech = Language.intxt[language, 50];
			}
		}
		else
		{
			childCam = mytransform.GetChild(0).GetComponent<Camera>();
			UpdateChildProjectionIfNeeded();
		}
	}

	private void UpdateChildProjectionIfNeeded()
	{
		if (childCam == null)
		{
			return;
		}
		float aspect = ScreenAdapter.Active3DAspect;
		if (!Mathf.Approximately(lastAspect, aspect))
		{
			lastAspect = aspect;
			childCam.projectionMatrix = Matrix4x4.Perspective(60f, aspect, 0.01f, 5f);
		}
	}

	/// <summary>
	/// 立即将终幕角色立绘透明度清零，供切场前隐藏立绘使用。
	/// </summary>
	public void ShowOff()
	{
		color_alpha = 0f;
	}

	/// <summary>
	/// 持续加速上移相机并在 y &gt; 0.5f 时触发 2 秒转场，同时驱动终幕立绘的淡入淡出。
	/// </summary>
	private void Update()
	{
		if (!story_final)
		{
			UpdateChildProjectionIfNeeded();
		}
		updelay += Time.deltaTime * 0.04f;
		mytransform.position += Vector3.up * Time.deltaTime * updelay;
		if (mytransform.position.y > 0.5f && !trans)
		{
			GameObject.Find("scene_trans").GetComponent<Story_trans>().ScreenOn(2f);
			trans = true;
		}
		if (!story_final)
		{
			return;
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
	/// 在 Story_5 镜头行进至 y ∈ (-0.9f, 0.3f] 区间时绘制角色立绘、姓名年龄及对白气泡。
	/// </summary>
	private void OnGUI()
	{
		GUI.matrix = ScreenAdapter.GuiMatrix;
		GUI.skin = basic;
		if (story_final)
		{
			GUI.depth = -5;
			GUI.color = new Color(1f, 1f, 1f, color_alpha);
			GUI.DrawTexture(Crypto.Rect2(-64f, 0f, 320f, 320f), cha_cutin);
			if (mytransform.position.y > 0.3f)
			{
				showcut = false;
			}
			else if (mytransform.position.y > -0.9f)
			{
				showcut = true;
				GUI.Label(Crypto.Rect2(0f, 280f, 480f, 20f), chaname, "txt12_w");
				GUI.DrawTexture(Crypto.Rect2(150f, 40f, 256f, 64f), txt_box);
				GUI.Label(Crypto.Rect2(158f, 60f, 240f, 20f), speech, "txt12_0");
			}
		}
	}
}
