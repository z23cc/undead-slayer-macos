using UnityEngine;

/// <summary>
/// 加载过渡场景的简易背景音乐音量同步脚本。
/// </summary>
public class UI_loading : MonoBehaviour
{
	/// <summary>
	/// 启动时读取存档中的 BGM 音量并应用到当前 AudioSource。
	/// </summary>
	private void Start()
	{
		base.GetComponent<AudioSource>().volume = PlayerPrefs.GetFloat("vol_bgm");
	}
}
