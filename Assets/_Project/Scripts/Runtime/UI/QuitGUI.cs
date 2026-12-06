using UnityEngine;

/// <summary>
/// 游戏退出确认弹窗（IMGUI）：显示时暂停游戏时间并临时隐藏主场景 UI 与排行榜面板；确认则退出应用，取消则恢复时间与面板并销毁自身。
/// </summary>
public class QuitGUI : MonoBehaviour
{
	public Texture2D pop_blank;

	public Texture2D bg_black;

	public GUIStyle bt_yesno;

	public GUISkin basicSkin;

	private int language = 1;

	private float timescale = 1f;

	private GameObject ui;

	private GameObject ui2;

	private void Start()
	{
		ui = GameObject.Find("scenario");
		if (ui == null)
		{
			ui = GameObject.FindWithTag("ui");
		}
		if (ui != null)
		{
			ui.SetActive(false);
		}
		ui2 = GameObject.FindWithTag("ranking");
		if (ui2 != null)
		{
			ui2.SetActive(false);
		}
		timescale = Time.timeScale;
		Time.timeScale = 0f;
		language = PlayerPrefs.GetInt("language");
	}

	private void Update()
	{
		if (Input.GetKeyDown(KeyCode.Escape))
		{
			CancelAndClose();
		}
	}

	private void CancelAndClose()
	{
		Time.timeScale = timescale;
		if (ui != null)
		{
			ui.SetActive(true);
		}
		if (ui2 != null)
		{
			ui2.SetActive(true);
		}
		Object.Destroy(base.gameObject);
	}

	private void OnGUI()
	{
		GUI.skin = basicSkin;
		GUI.depth = -90;
		// 以 960x640 为基准分辨率缩放绘制半透明黑底与退出确认弹窗（文案索引 260，按钮 1=是 / 2=否）
		GUI.matrix = ScreenAdapter.GuiMatrix;
		GUI.DrawTexture(Crypto.Rect2(0f, 0f, 480f, 320f), bg_black);
		GUI.DrawTexture(Crypto.Rect2(112f, 110f, 256f, 64f), pop_blank);
		GUI.Label(Crypto.Rect2(112f, 120f, 256f, 14f), Language.intxt[language, 260], "txt12_0");
		if (GUI.Button(Crypto.Rect2(170f, 138f, 64f, 32f), Language.intxt[language, 1], bt_yesno))
		{
			Time.timeScale = timescale;
			Application.Quit();
		}
		else if (GUI.Button(Crypto.Rect2(240f, 138f, 64f, 32f), Language.intxt[language, 2], bt_yesno))
		{
			CancelAndClose();
		}
	}
}
