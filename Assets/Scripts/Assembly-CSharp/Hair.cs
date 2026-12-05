using UnityEngine;

/// <summary>
/// 角色发饰/飘带拖尾特效控制组件，根据根节点 Cha_Control 的移动状态动态开关 TrailRenderer。
/// </summary>
public class Hair : MonoBehaviour
{
	private int chamovestat;

	private void Start()
	{
		GetComponent<TrailRenderer>().enabled = true;
	}

	/// <summary>
	/// 轮询角色移动状态，处于静止/低速状态（chamovestat &lt; 2）时关闭拖尾，否则开启。
	/// </summary>
	private void Update()
	{
		chamovestat = base.transform.root.GetComponent<Cha_Control>().chamovestat;
		if (chamovestat < 2)
		{
			GetComponent<TrailRenderer>().enabled = false;
		}
		else
		{
			GetComponent<TrailRenderer>().enabled = true;
		}
	}
}
