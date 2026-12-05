using UnityEngine;

/// <summary>
/// 商店与展示界面主角时装预览控制器，负责按当前装备外观切换模型并驱动展示动画。
/// </summary>
public class Cha_Costume_shop : MonoBehaviour
{
	private Transform mytransform;

	private GameObject prevCostum;

	private GameObject curCostum;

	private int current_costume;

	private AnimationState tt;

	/// <summary>缓存自身 Transform 并读取当前穿戴防具的外观索引。</summary>
	private void Awake()
	{
		mytransform = base.transform;
		current_costume = Crypto.Load_int_key(SaveKeys.EquippedArmorAppearanceIndex);
	}

	/// <summary>获取展示动画状态，初始隐藏所有时装子物体并激活当前穿戴时装。</summary>
	private void Start()
	{
		tt = base.GetComponent<Animation>()["costume"];
		int childCount = base.transform.childCount;
		// 子节点索引 0 保留为基础骨骼/公共节点，时装网格从索引 1 开始
		for (int i = 1; i < childCount; i++)
		{
			mytransform.GetChild(i).gameObject.SetActive(false);
		}
		Costume(current_costume);
	}

	/// <summary>使用不受 Time.timeScale 影响的实时时间驱动时装展示动画。</summary>
	private void Update()
	{
		tt.time = Time.realtimeSinceStartup * 0.24f;
	}

	/// <summary>切换预览指定编号的时装模型，并隐藏先前激活的时装节点。</summary>
	public void Costume(int _costume)
	{
		if (_costume + 1 < base.transform.childCount)
		{
			curCostum = base.transform.GetChild(_costume + 1).gameObject;
			if (prevCostum != null)
			{
				prevCostum.SetActive(false);
			}
			curCostum.SetActive(true);
			prevCostum = curCostum;
		}
	}
}
