using UnityEngine;

/// <summary>
/// 骑马关卡双页图文教学弹窗（IMGUI）：展示 guide90/guide91 操作指南与多语言文案，翻至末页点击确认后恢复时间流速、隐藏弹窗并播放武将语音。
/// </summary>
public class Tutorial_ride : MonoBehaviour
{
	private Texture guide_img;

	public Texture pop_blank;

	private int guide_curent_subindex;

	private int language;

	public GUISkin basicSkin;

	public GUIStyle bt_yesno;

	private void Start()
	{
		guide_img = Resources.Load("guide9" + guide_curent_subindex) as Texture2D;
		language = PlayerPrefs.GetInt("language");
	}

	private void OnGUI()
	{
		// 960x640 基准缩放绘制教学框（文案索引 389/390，按钮 4=确认，47=下一页）
		GUI.matrix = ScreenAdapter.GuiMatrix;
		GUI.skin = basicSkin;
		GUI.depth = 0;
		GUI.DrawTexture(Crypto.Rect2(112f, 96f, 256f, 128f), pop_blank);
		GUI.Label(Crypto.Rect2(124f, 102f, 232f, 36f), string.Empty + Language.intxt[language, 389 + guide_curent_subindex], "txt12_0");
		GUI.Label(Crypto.Rect2(124f, 200f, 232f, 14f), string.Empty + (guide_curent_subindex + 1) + " / 2", "txt12_0");
		GUI.DrawTexture(Crypto.Rect2(170f, 134f, 128f, 64f), guide_img);
		if (guide_curent_subindex >= 1)
		{
			if (GUI.Button(Crypto.Rect2(290f, 184f, 64f, 32f), Language.intxt[language, 4], bt_yesno))
			{
				Time.timeScale = 1f;
				base.gameObject.SetActive(false);
				GameObject.FindWithTag("general").GetComponent<AudioSource>().Play();
			}
		}
		else if (GUI.Button(Crypto.Rect2(290f, 184f, 64f, 32f), Language.intxt[language, 47], bt_yesno))
		{
			guide_curent_subindex++;
			guide_img = Resources.Load("guide9" + guide_curent_subindex) as Texture2D;
		}
	}
}
