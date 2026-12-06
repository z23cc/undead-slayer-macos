using UnityEngine;

/// <summary>
/// 水龙/龙头召唤技能实体控制器，按准备前冲（bite_ready）、水流冲击（bite）与四倍伤害撕咬（bite_i）三段动画驱动判定与收尾。
/// </summary>
public class Dragonhead : MonoBehaviour
{
	private Transform mytransform;

	private SphereCollider mycollider;

	private Animation myanimation;

	private float active_delay;

	private int impact;

	public Transform pt_body;

	public Transform zwater;

	private AnimationState impact_ani;

	public AudioClip snd_water;

	public AudioClip snd_bite;

	private void Awake()
	{
		mytransform = base.transform;
		mycollider = (SphereCollider)base.GetComponent<Collider>();
		myanimation = base.GetComponent<Animation>();
		myanimation["bite_ready"].speed = 0.15f;
	}

	/// <summary>
	/// 重置动画队列、碰撞阶段标志、粒子特效和水柱初始缩放。
	/// </summary>
	private void OnEnable()
	{
		mycollider.enabled = false;
		myanimation.Play("bite_ready");
		impact_ani = myanimation.PlayQueued("bite");
		impact_ani.speed = 0.15f;
		impact_ani = myanimation.PlayQueued("bite_i");
		impact_ani.speed = 0.25f;
		impact = 0;
		pt_body.GetComponent<LegacyParticleEmitter>().emit = true;
		zwater.localScale = Vector3.one * 0.32f;
	}

	/// <summary>
	/// 依据当前播放的动画片段切换龙头位移、攻击判定窗口、4 倍伤害倍率以及水柱收拢回收。
	/// </summary>
	private void Update()
	{
		if (myanimation.IsPlaying("bite_i"))
		{
			// 阶段 2（终结撕咬）：刚体 mass（伤害）翻 4 倍，0.5 秒后关判定，2 秒起缩窄水柱，3 秒后回收隐藏
			if (impact != 2)
			{
				base.GetComponent<Rigidbody>().mass *= 4f;
				mycollider.center = Vector3.forward * 0.1f;
				mycollider.enabled = true;
				impact = 2;
				active_delay = 0f;
				base.GetComponent<AudioSource>().clip = snd_bite;
				base.GetComponent<AudioSource>().Play();
			}
			else
			{
				active_delay += Time.deltaTime;
				if (active_delay > 3f)
				{
					mycollider.enabled = false;
					base.gameObject.SetActive(false);
					mytransform.position = Vector3.one * 16f;
					pt_body.GetComponent<LegacyParticleEmitter>().emit = false;
					active_delay = 0f;
				}
				else if (active_delay > 2f)
				{
					zwater.localScale -= Vector3.right * Time.deltaTime * 0.3f;
				}
				else if (active_delay > 0.5f)
				{
					mycollider.enabled = false;
				}
			}
			mytransform.position += mytransform.forward * Time.deltaTime * 0.1f;
		}
		else if (myanimation.IsPlaying("bite"))
		{
			// 阶段 1（水流破土冲击）：持续 0.5 秒的初段碰撞判定
			if (impact != 1)
			{
				base.GetComponent<AudioSource>().clip = snd_water;
				base.GetComponent<AudioSource>().Play();
				active_delay = 0f;
				mycollider.center = Vector3.zero;
				mycollider.enabled = true;
				impact = 1;
			}
			else
			{
				active_delay += Time.deltaTime;
				if (active_delay > 0.5f)
				{
					mycollider.enabled = false;
				}
			}
		}
		else if (myanimation.IsPlaying("bite_ready"))
		{
			// 阶段 0（蓄力游动）：沿正前方推进
			mytransform.position += mytransform.forward * Time.deltaTime * 0.8f;
		}
	}
}
