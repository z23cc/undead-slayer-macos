using UnityEngine;

/// <summary>
/// 离线保留的原支付回调占位组件（仅保留类名与序列化字段以维持预制体/场景引用兼容）。
/// </summary>
public class PaymentManager : MonoBehaviour
{
	private static PaymentManager _instance;

	public string androidLog = "No Log";

	private void Awake()
	{
		_instance = this;
	}

	private void AndroidLog(string newAndroidLog)
	{
		androidLog = newAndroidLog;
	}
}
