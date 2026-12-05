using UnityEngine;

/// <summary>
/// 加载场景天空/地面贴图与主音量初始化组件，按当前关卡类型动态加载背景贴图并同步主音量设置。
/// </summary>
public class Loading_sky : MonoBehaviour
{
	/// <summary>
	/// 读取当前关卡类型编号，加载对应 "sky_ground" 贴图至首个子节点材质，并恢复全局主音量。
	/// </summary>
	private void Awake()
	{
		int stageKind = Crypto.Load_int_key("cur_stage_kind");
		base.transform.GetChild(0).GetComponent<Renderer>().material.mainTexture = Resources.Load("sky_ground" + stageKind) as Texture;
		AudioListener.volume = PlayerPrefs.GetFloat("vol_master");
	}
}
