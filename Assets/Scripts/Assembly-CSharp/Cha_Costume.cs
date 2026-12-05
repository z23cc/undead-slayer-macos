using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 角色外观/时装切换与展示动画控制器，负责按索引激活对应防具模型并在铁匠铺、结算和加载场景中播放待机、失败或开箱动作。
/// </summary>
public class Cha_Costume : MonoBehaviour
{
	private GameObject prevCostum;

	private GameObject curCostum;

	private int current_costume;

	/// <summary>
	/// 读取存档中当前穿戴的防具/时装外观索引。
	/// </summary>
	private void Awake()
	{
		current_costume = Crypto.Load_int_key(SaveKeys.EquippedArmorAppearanceIndex);
	}

	/// <summary>
	/// 根据当前场景（铁匠铺、结算、加载）设置展示动画状态，并应用默认时装外观。
	/// </summary>
	private void Start()
	{
		if (SceneManager.GetActiveScene().name == "Forge")
		{
			base.GetComponent<Animation>()["costume"].speed = 0.24f;
		}
		else if (SceneManager.GetActiveScene().name == "Result")
		{
			int stageClearState = GameObject.Find("ui_result").GetComponent<UI_result>().isclear;
			if (stageClearState > 0)
			{
				base.GetComponent<Animation>()["costume"].speed = 0.24f;
				base.GetComponent<Animation>().Play("costume");
			}
			else
			{
				base.GetComponent<Animation>()["fail"].speed = 0.24f;
				base.GetComponent<Animation>().Play("fail");
				AnimationState failLoopAnimState = base.GetComponent<Animation>().PlayQueued("fail_loop");
				failLoopAnimState.speed = 0.2f;
			}
		}
		else if (SceneManager.GetActiveScene().name == "Loading2")
		{
			base.GetComponent<Animation>()["costume"].speed = 0.24f;
		}
		Costume(current_costume);
	}

	/// <summary>
	/// 恢复为玩家当前存档装备的主角时装外观（如副将切换结束回主角色时调用）。
	/// </summary>
	public void ResetCostume()
	{
		Costume(current_costume);
	}

	/// <summary>
	/// 切换到指定索引的外观模型，关闭旧模型并激活新模型。
	/// </summary>
	public void Costume(int _costume)
	{
		// 子节点索引 0 为骨骼根节点，各时装网格从索引 1 开始排列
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

	/// <summary>
	/// 播放结算奖励开启宝箱的挥砍动画，并在结束后淡入恢复待机动作。
	/// </summary>
	public void OpenGiftBox()
	{
		base.GetComponent<Animation>()["open"].speed = 0.25f;
		base.GetComponent<Animation>()["open"].layer = 1;
		base.GetComponent<Animation>().Play("open");
		AnimationState queuedCostumeAnimState = base.GetComponent<Animation>().CrossFadeQueued("costume", 0.01f, QueueMode.CompleteOthers);
		queuedCostumeAnimState.speed = 0.24f;
		queuedCostumeAnimState.layer = 1;
	}

	/// <summary>
	/// 开箱动画事件回调：在命中瞬间触发场景中礼盒的开启表现。
	/// </summary>
	public void OpenImpact()
	{
		GameObject.Find("giftbox").GetComponent<GiftBox>().OpenBox();
	}

	/// <summary>
	/// 隐藏当前激活的角色外观模型。
	/// </summary>
	public void Disappear()
	{
		curCostum.SetActive(false);
	}

	/// <summary>
	/// 重新显示当前激活的角色外观模型。
	/// </summary>
	public void Appear()
	{
		curCostum.SetActive(true);
	}
}
