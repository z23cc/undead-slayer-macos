using UnityEngine;

/// <summary>
/// 剧情场景 Story_4 中的主角演出控制器（由 Story_trans 动态替换 Cha_Control_ride_cha_story1 挂载），负责播放推门入场、衔接漫步前进并同步调慢开门动画。
/// </summary>
public class Cha_Control_ride_cha_story2 : MonoBehaviour
{
	private bool dooropen;

	private void Awake()
	{
	}

	/// <summary>
	/// 重置主角在 Story_4 门前的位置、缩放与朝向，播放推门动画并排队淡入步行动作。
	/// </summary>
	private void Start()
	{
		base.GetComponent<Animation>().Stop();
		base.transform.position = new Vector3(0f, -1.33f, -0.03f);
		base.transform.localScale = new Vector3(1.3f, 1.3f, 1.3f);
		base.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
		GameObject ridingHeroObj = GameObject.Find("cha1_riding");
		ridingHeroObj.GetComponent<Animation>()["push_door"].speed = 0.13f;
		ridingHeroObj.GetComponent<Animation>().Play("push_door");
		AnimationState walkAnimState = ridingHeroObj.GetComponent<Animation>().CrossFadeQueued("walk_free");
		walkAnimState.speed = 0.4f;
	}

	/// <summary>
	/// 推门阶段一次性设置场景大门的缓开速率，转入步行动画后沿 -Z 方向略微下行步入门内。
	/// </summary>
	private void Update()
	{
		if (base.GetComponent<Animation>().IsPlaying("walk_free"))
		{
			base.transform.position -= new Vector3(0f, 0.05f, 1f) * Time.deltaTime * 0.3f;
		}
		else if (!dooropen)
		{
			GameObject.Find("door").GetComponent<Animation>()["open_door"].speed = 0.05f;
			dooropen = true;
		}
	}
}
