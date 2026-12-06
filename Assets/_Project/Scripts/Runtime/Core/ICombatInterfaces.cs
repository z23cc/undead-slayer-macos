using UnityEngine;

/// <summary>
/// 统一强类型受击接口（取代遗留字符串反射消息传递，零 GC 与零反射开销）。
/// </summary>
public interface IDamageable
{
	void Damaged(Vector3 damageVector);
}

/// <summary>
/// 统一强类型擒拿受控接口（取代遗留字符串反射消息传递）。
/// </summary>
public interface IGrabbable
{
	void Grabed();
}

/// <summary>
/// 统一强类型关卡加载完成回调接口（取代遗留字符串反射消息传递）。
/// </summary>
public interface ILoadingFinishListener
{
	void LoadingFinish();
}
