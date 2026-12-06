using UnityEngine;

/// <summary>
/// 跨场景常驻 UI 音效与背景音乐音量管理组件，负责播放按钮点击音效并同步 BGM 音量设置。
/// </summary>
public class SoundEf_UI : MonoBehaviour
{
	public AudioClip[] s_click = new AudioClip[2];

	/// <summary>
	/// 设置对象跨场景常驻并按 PlayerPrefs 中的 "vol_bgm" 恢复背景音乐音量。
	/// </summary>
	private void Start()
	{
		Object.DontDestroyOnLoad(base.transform.gameObject);
		base.GetComponent<AudioSource>().volume = PlayerPrefs.GetFloat("vol_bgm");
	}

	/// <summary>
	/// 通过子节点音源单次播放指定索引的 UI 点击音效。
	/// </summary>
	public void SoundOn(short s)
	{
		base.transform.GetChild(0).GetComponent<AudioSource>().PlayOneShot(s_click[s]);
	}

	/// <summary>
	/// 实时调整当前背景音乐音源的音量。
	/// </summary>
	public void SetBGM(float _vol)
	{
		base.GetComponent<AudioSource>().volume = _vol;
	}

	private void Update()
	{
	}
}
