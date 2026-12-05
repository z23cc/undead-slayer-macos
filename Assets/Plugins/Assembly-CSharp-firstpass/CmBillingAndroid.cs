using UnityEngine;

/// <summary>
/// 原移动咪咕计费（CmBilling）Android SDK 的纯 C# 离线桩实现。
/// 屏蔽第三方 Java 计费与壳依赖，默认开启音乐并直接返回计费成功回调。
/// </summary>
public class CmBillingAndroid
{
	/// <summary>计费回调结果状态码常量。</summary>
	public class BillingResult
	{
		public const string NONE = "0";

		public const string SUCCESS = "1";

		public const string FAILED = "2";

		public const string CANCELLED = "3";
	}

	private static CmBillingAndroid _instance;

	public static CmBillingAndroid Instance
	{
		get
		{
			if (_instance == null)
			{
				_instance = new CmBillingAndroid();
			}
			return _instance;
		}
	}

	public void InitializeApp()
	{
		Debug.Log("[OfflineStub] CmBillingAndroid.InitializeApp()");
	}

	public bool GetActivateFlag(string index)
	{
		// 返回 false 以允许商城重复购买消耗型曲玉包，进入 DoBilling 离线发货回调
		return false;
	}

	public void SetActivateFlag(string index, bool flag)
	{
	}

	public bool IsMusicEnabled()
	{
		return true;
	}

	public void DoBilling(bool useSms, bool isRepeated, string index, string gameObject, string runtimeScriptMethod)
	{
		Debug.Log("[OfflineStub] CmBillingAndroid.DoBilling: " + index);
		if (!string.IsNullOrEmpty(gameObject) && !string.IsNullOrEmpty(runtimeScriptMethod))
		{
			GameObject target = GameObject.Find(gameObject);
			if (target != null)
			{
				target.SendMessage(runtimeScriptMethod, index + "|" + BillingResult.SUCCESS, SendMessageOptions.DontRequireReceiver);
			}
		}
	}

	public void SyncFeeInfo(string feecode, string pCode)
	{
	}

	public string GetBillingResult(string index)
	{
		return BillingResult.SUCCESS;
	}

	public void ExitWithUI()
	{
		Application.Quit();
	}

	public void Exit()
	{
		Application.Quit();
	}
}
