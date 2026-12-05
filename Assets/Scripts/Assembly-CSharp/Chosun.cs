using UnityEngine;

/// <summary>
/// 召唤武将“貂蝉”（Chosun）技能实体控制器，负责慢镜头登场演出以及围绕玩家连续 6 次飞掠穿刺攻击。
/// </summary>
public class Chosun : MonoBehaviour
{
	private Transform mytransform;

	private Collider mycollider;

	private Vector3 targetpos;

	private float attack_delay;

	private int attack_count;

	private Vector3 edgepos;

	private Vector3 rndPos;

	private Vector3 directionVector;

	private Transform cha1;

	private bool attack;

	private bool flystart;

	public Transform pt_leaf;

	private void Awake()
	{
		mytransform = base.transform;
		base.GetComponent<Animation>()["appear"].speed = 2.2f;
		base.GetComponent<Animation>()["fly_chosun"].speed = 0.2f;
		mycollider = base.GetComponent<Collider>();
		mycollider.enabled = false;
	}

	private void Start()
	{
		cha1 = GameObject.FindWithTag("Player").transform;
	}

	/// <summary>
	/// 重置登场与飞掠动画队列、花瓣粒子和攻击次数计数器。
	/// </summary>
	private void OnEnable()
	{
		base.GetComponent<Animation>()["appear"].speed = 0f;
		base.GetComponent<Animation>().Play("appear");
		AnimationState flyAnimState = base.GetComponent<Animation>().PlayQueued("fly_chosun");
		flyAnimState.speed = 0.25f;
		attack = false;
		mycollider.enabled = false;
		pt_leaf.GetComponent<LegacyParticleEmitter>().emit = true;
		flystart = false;
		attack_count = 0;
		attack_delay = 0f;
	}

	/// <summary>
	/// 驱动慢动作出场、恢复常速并沿随机方向穿越玩家周围区域攻击 6 次后退场。
	/// </summary>
	private void Update()
	{
		if (!flystart)
		{
			if (attack_delay > 0.1f)
			{
				// 启动慢镜头登场演出
				base.GetComponent<Animation>()["appear"].speed = 2.2f;
				Time.timeScale = 0.1f;
				flystart = true;
			}
			else
			{
				attack_delay += Time.deltaTime;
			}
			return;
		}
		if (!attack)
		{
			if (base.GetComponent<Animation>().IsPlaying("fly_chosun"))
			{
				attack = true;
				attack_delay = 1.2f;
				base.GetComponent<Animation>()["appear"].speed = 0.25f;
				Time.timeScale = 1f;
				base.GetComponent<AudioSource>().Play();
			}
			return;
		}
		if (attack_delay > 0.5f)
		{
			// 有效攻击段：开启碰撞体低速突进
			mytransform.position += mytransform.forward * Time.deltaTime * 2.5f;
			attack_delay -= Time.deltaTime;
			mycollider.enabled = true;
			return;
		}
		if (attack_delay > 0f)
		{
			// 脱离收尾段：关闭碰撞体加速飞离
			attack_delay -= Time.deltaTime;
			mytransform.position += mytransform.forward * Time.deltaTime * 4f;
			mycollider.enabled = false;
			return;
		}
		attack_delay = 1.2f;
		edgepos = Random.onUnitSphere * 1f;
		edgepos[1] = 0f;
		attack_count++;
		if (attack_count >= 6)
		{
			mytransform.position = Vector3.one * 15f;
			base.gameObject.SetActive(false);
			mycollider.enabled = false;
			pt_leaf.GetComponent<LegacyParticleEmitter>().emit = false;
		}
		else if (attack)
		{
			// 重新在玩家半径 1 的圆周上随机选取起点并朝向玩家冲刺
			rndPos = cha1.position + edgepos;
			directionVector = cha1.position - rndPos;
			mytransform.position = rndPos;
			base.GetComponent<AudioSource>().Play();
			if (directionVector != Vector3.zero)
			{
				mytransform.rotation = Quaternion.LookRotation(directionVector);
			}
		}
	}
}
