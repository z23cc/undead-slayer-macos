using UnityEngine;

/// <summary>
/// 原移动咪咕计费 SDK 附带的示例脚本（游戏主流程未挂载，仅保留接口兼容性）。
/// </summary>
public class CmBillingAndroidDemo : MonoBehaviour
{
	private void Awake()
	{
		if (Application.platform == RuntimePlatform.Android)
		{
			CmBillingAndroid.Instance.InitializeApp();
			CheckGameBackgroundMusic();
		}
	}

	private void Start()
	{
		Billing("000");
	}

	/// <summary>查询并打印 SDK 背景音乐开关状态。</summary>
	public static void CheckGameBackgroundMusic()
	{
		if (CmBillingAndroid.Instance.IsMusicEnabled())
		{
			Debug.Log("IsMusicEnabled=true");
		}
		else
		{
			Debug.Log("IsMusicEnabled=false");
		}
	}

	/// <summary>处理计费回调结果（格式为 "计费点索引|状态码"）。</summary>
	private void OnBillingResult(string result)
	{
		Debug.Log("BillingResult=" + result);
		string[] resultParts = result.Split('|');
		if ("3" == resultParts[1])
		{
			CmBillingAndroid.Instance.ExitWithUI();
		}
	}

	/// <summary>若指定计费点尚未激活，则发起一次示例计费请求。</summary>
	public static void Billing(string index)
	{
		if (!CmBillingAndroid.Instance.GetActivateFlag(index))
		{
			CmBillingAndroid.Instance.DoBilling(true, false, "000", "Main Camera", "OnBillingResult");
		}
	}
}
