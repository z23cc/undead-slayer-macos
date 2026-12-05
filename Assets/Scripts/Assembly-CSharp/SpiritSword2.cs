using UnityEngine;

/// <summary>
/// 灵剑（御剑）技能 2 阶控制器，召唤 2 把回旋追踪灵剑轮流锁定敌人，累计出击 12 次后结束技能。
/// </summary>
public class SpiritSword2 : MonoBehaviour
{
	public Transform sword;

	private Transform mytransform;

	private Collider mycollider;

	private Transform[] c_sword = new Transform[2];

	private int swordindex;

	private int creatindex;

	private float power;

	private float start_delay;

	private Transform cha1;

	private bool homing = true;

	private bool creatfinish;

	private Transform oldtarget;

	private int hitcount;

	private void Awake()
	{
		mytransform = base.transform;
		mycollider = base.GetComponent<Collider>();
		cha1 = GameObject.FindWithTag("Player").transform;
	}

	private void Start()
	{
		power = base.GetComponent<Rigidbody>().mass;
	}

	private void OnEnable()
	{
		mycollider.enabled = false;
		start_delay = 0f;
		creatindex = 0;
		swordindex = 0;
		creatfinish = false;
		homing = false;
		hitcount = 0;
	}

	/// <summary>
	/// 检测到敌人（layer 8）进入索敌范围后交替派出一把 2 阶灵剑，累计发射 12 次后收剑隐藏。
	/// </summary>
	private void OnTriggerEnter(Collider other)
	{
		if (other.gameObject.layer != 8 || homing || oldtarget == other.transform)
		{
			return;
		}
		c_sword[swordindex].GetComponent<SpiritSword_p2>().FireSword(other.transform);
		oldtarget = other.transform;
		swordindex = (swordindex + 1) % 2;
		hitcount++;
		mycollider.enabled = false;
		start_delay = 0f;
		homing = true;
		if (hitcount >= 12)
		{
			homing = false;
			base.gameObject.SetActive(false);
			mytransform.position = Vector3.up * 31f;
			for (int i = 0; i < 2; i++)
			{
				c_sword[i].GetComponent<SpiritSword_p2>().FinishSword();
			}
		}
	}

	/// <summary>
	/// 每帧跟随玩家位置与朝向：先每隔 0.2 秒召唤 2 把灵剑，随后按冷却间隔重新启用索敌触发器。
	/// </summary>
	private void Update()
	{
		if (!creatfinish)
		{
			if (start_delay > 0.2f)
			{
				start_delay = 0f;
				if (c_sword[creatindex] == null)
				{
					c_sword[creatindex] = (Transform)Object.Instantiate(sword, mytransform.position, mytransform.rotation);
					c_sword[creatindex].GetComponent<Rigidbody>().mass = power;
					c_sword[creatindex].forward = Vector3.up + mytransform.forward * 0.6f;
					c_sword[creatindex].parent = mytransform;
				}
				else
				{
					c_sword[creatindex].position = mytransform.position;
					c_sword[creatindex].rotation = mytransform.rotation;
					c_sword[creatindex].gameObject.SetActive(true);
					c_sword[creatindex].forward = Vector3.up + mytransform.forward * 0.6f;
				}
				if (creatindex < 1)
				{
					creatindex++;
				}
				else
				{
					creatfinish = true;
				}
			}
			else
			{
				start_delay += Time.deltaTime;
			}
		}
		else if (start_delay > 0.4f)
		{
			homing = false;
			mycollider.enabled = true;
			start_delay = -1f;
		}
		else if (start_delay > -1f)
		{
			start_delay += Time.deltaTime;
		}
		else
		{
			// 持续超过 1 秒未索敌成功时重置触发器并清除上次目标缓存
			start_delay -= Time.deltaTime;
			if (start_delay < -2f)
			{
				mycollider.enabled = false;
				mycollider.enabled = true;
				oldtarget = null;
			}
		}
		mytransform.position = cha1.position + Vector3.up * 0.2f;
		mytransform.rotation = Quaternion.Lerp(mytransform.rotation, cha1.rotation, Time.deltaTime * 3f);
	}
}
