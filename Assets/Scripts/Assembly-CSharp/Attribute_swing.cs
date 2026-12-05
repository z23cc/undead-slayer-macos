using UnityEngine;

/// <summary>
/// 武器挥砍刀光属性切换组件，根据装备武器的元素词条更换刀光材质并同步触发对应元素命中特效。
/// </summary>
public class Attribute_swing : MonoBehaviour
{
	/// <summary>
	/// 5 种挥砍刀光材质数组（0=无属性默认，1=火，2=冰，3=雷，4=暗）。
	/// </summary>
	public Material[] attribute_mat = new Material[5];

	/// <summary>
	/// 切换挥砍刀光材质，并通知同物体上的 Ef_swing1 设置元素命中层与触发概率等级。
	/// </summary>
	public void ChangeAttribute(int _index, int _amount)
	{
		base.GetComponent<Renderer>().material = attribute_mat[_index];
		GetComponent<Ef_swing1>().RndEfOn(_index, _amount);
	}
}
