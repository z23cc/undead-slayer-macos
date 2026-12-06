using UnityEngine;

/// <summary>
/// 子对象联动激活组件，在自身激活（OnEnable）时自动将首个子节点设为激活状态。
/// </summary>
public class ChildActive : MonoBehaviour
{
	private Transform firstchild;

	private void Awake()
	{
		firstchild = base.transform.GetChild(0);
	}

	private void OnEnable()
	{
		firstchild.gameObject.SetActive(true);
	}
}
