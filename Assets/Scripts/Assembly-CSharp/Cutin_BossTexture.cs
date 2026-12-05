using UnityEngine;

/// <summary>
/// Boss 登场特写（Cut-in）贴图与名称条控制器：按 Boss 编号动态加载立绘与名称贴图、切换 Boss 战 BGM，并在 OnGUI 中用真实时间驱动名称横幅从左侧滑入。
/// </summary>
public class Cutin_BossTexture : MonoBehaviour
{
	private float starttime;

	private float namepos;

	private Texture2D nameimg;

	private bool nameon;

	private int language = 1;

	private int cutindex = 1;

	private bool bgmon;

	public GUISkin basicSkin;

	private void Awake()
	{
		language = PlayerPrefs.GetInt("language");
	}

	/// <summary>设置指定 Boss 编号的登场立绘与名称贴图，开启滑入动画并在首次触发时切换 Boss 战 BGM。</summary>
	public void SetCutinTexture(int _index)
	{
		cutindex = _index;
		string bossIndexText = cutindex.ToString();
		base.GetComponent<Renderer>().material.mainTexture = Resources.Load("portrait_boss" + bossIndexText) as Texture;
		nameimg = Resources.Load("name_boss" + bossIndexText) as Texture2D;
		starttime = Time.realtimeSinceStartup;
		nameon = true;
		if (!bgmon)
		{
			GameObject.FindWithTag("Respawn").GetComponent<Spawn>().ChangeBGM();
			bgmon = true;
		}
	}

	private void Update()
	{
		// 使用 realtimeSinceStartup 以在特写慢动作/暂停期间保持横幅平滑滑入
		namepos = Mathf.MoveTowards(-100f, 10f, (Time.realtimeSinceStartup - starttime) * 1000f);
	}

	private void OnGUI()
	{
		GUI.matrix = ScreenAdapter.GuiMatrix;
		GUI.skin = basicSkin;
		GUI.depth = -8;
		if (nameon)
		{
			GUI.DrawTexture(Crypto.Rect2(namepos, 200f, 200f, 100f), nameimg);
			GUI.Label(Crypto.Rect2(namepos + 40f, 294f, 128f, 24f), Language.intxt[language, 74 + cutindex], "txt14_w");
		}
	}
}
