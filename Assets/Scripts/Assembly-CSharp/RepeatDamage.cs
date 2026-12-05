using UnityEngine;

/// <summary>
/// 周期性伤害碰撞体触发器，在激活后按设定延时与周期重复开启碰撞体以触发多段伤害判定。
/// </summary>
public class RepeatDamage : MonoBehaviour
{
	private Collider mycollider;

	public float startdelay = 0.5f;

	public float repeatdelay = 0.2f;

	private void Awake()
	{
		mycollider = base.GetComponent<Collider>();
	}

	/// <summary>
	/// 激活时启动定时轮询，按 startdelay 与 repeatdelay 周期性调用 ColliderClick。
	/// </summary>
	private void OnEnable()
	{
		InvokeRepeating("ColliderClick", startdelay, repeatdelay);
	}

	/// <summary>
	/// 取消所有定时伤害触发调度。
	/// </summary>
	public void DamageCancel()
	{
		CancelInvoke();
	}

	/// <summary>
	/// 重新开启碰撞体以触发新一轮命中检测。
	/// </summary>
	public void ColliderClick()
	{
		mycollider.enabled = true;
	}
}
