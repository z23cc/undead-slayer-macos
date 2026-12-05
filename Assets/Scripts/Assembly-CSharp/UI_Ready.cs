using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 游戏启动首屏（Logo 与初始化场景）控制器。
/// 负责初始化加密存档、中国移动计费 SDK 与系统音频开关，展示厂商 CI 标志后自动切入 Intro 场景。
/// </summary>
public class UI_Ready : MonoBehaviour
{
	public Texture2D ci;

	public Texture2D review_icon;

	public Texture2D txt_loading;

	public GUISkin basicSkin;

	private short step = 0;

	private int language;

	private float shutdowndelay;

	private short islogin;

	/// <summary>
	/// 读取语言设置并初始化加密工具模块。
	/// </summary>
	private void Awake()
	{
		language = PlayerPrefs.GetInt("language");
		Crypto.Init();
	}

	/// <summary>
	/// 初始化移动计费 SDK、同步渠道音乐开关至主音量，并定时推进启动流程。
	/// </summary>
	private void Start()
	{
		CmBillingAndroid.Instance.InitializeApp();
		if (CmBillingAndroid.Instance.IsMusicEnabled())
		{
			Debug.Log("IsMusicEnabled=true");
			PlayerPrefs.SetFloat("vol_master", 1f);
		}
		else
		{
			Debug.Log("IsMusicEnabled=false");
			PlayerPrefs.SetFloat("vol_master", 0f);
		}
		InvokeRepeating("NextScreen", 1.2f, 1.5f);
	}

	/// <summary>
	/// 定时推进启动阶段（0=展示 CI Logo，1=触发加载 Intro 场景）。
	/// </summary>
	private void NextScreen()
	{
		step++;
	}

	/// <summary>
	/// 绘制启动 Logo 或加载提示图，并在进入阶段 1 时跳转至 Intro 场景。
	/// </summary>
	private void OnGUI()
	{
		GUI.skin = basicSkin;
		GUI.matrix = ScreenAdapter.GuiMatrix;
		// step 状态机：0=展示厂商 CI，1=触发跳转 Intro 并置为 2，>=1=右下角显示 Loading 图
		if (step == 1)
		{
			step = 2;
			CancelInvoke();
			SceneManager.LoadScene("Intro");
		}
		if (step >= 1)
		{
			if (txt_loading != null)
			{
				GUI.DrawTexture(Crypto.Rect2(370f, 292f, 100f, 25f), txt_loading);
			}
		}
		else if (ci != null)
		{
			GUI.DrawTexture(Crypto.Rect2(112f, 96f, 256f, 128f), ci);
		}
	}
}
