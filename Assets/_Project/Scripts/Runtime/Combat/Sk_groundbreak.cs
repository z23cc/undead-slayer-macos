using UnityEngine;

/// <summary>
/// 碎地技能特效与伤害判定组件，激活后播放动画并开启碰撞体，0.4 秒后关闭判定、2 秒后移出视野并隐藏回池。
/// </summary>
public class Sk_groundbreak : MonoBehaviour
{
	/// <summary>
	/// 播放碎地动画、开启伤害碰撞体并调度延迟关闭与回收回调。
	/// </summary>
	private void OnEnable()
	{
		base.GetComponent<Animation>().Play();
		base.GetComponent<Collider>().enabled = true;
		Invoke("ColliderDisable", 0.4f);
		Invoke("GameobjectDisable", 2f);
	}

	/// <summary>
	/// 关闭碎地技能碰撞体以结束伤害判定窗口。
	/// </summary>
	private void ColliderDisable()
	{
		base.GetComponent<Collider>().enabled = false;
	}

	/// <summary>
	/// 将技能对象移出场景视野、失活回池并停止动画播放。
	/// </summary>
	private void GameobjectDisable()
	{
		base.transform.position = Vector3.one * 30f;
		base.gameObject.SetActive(false);
		base.GetComponent<Animation>().Stop();
	}
}
