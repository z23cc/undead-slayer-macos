using UnityEngine;

/// <summary>
/// 战场掉落道具控制器，负责抛物掉落着地、触发玩家拾取以及 10~14 秒超时闪烁回收。
/// </summary>
public class Itemdrop : MonoBehaviour
{
	private Cha_Control script_cha;

	private int itemindex;

	private int itemlevel;

	private Transform mytransform;

	private Renderer myrenderer;

	private Transform cha1;

	private float maxy = 1.4f;

	private float distime;

	private bool drop;

	private void Awake()
	{
		mytransform = base.transform;
		myrenderer = base.GetComponent<Renderer>();
		// 提升渲染队列至 4003，确保掉落道具显示在透明特效之上
		base.GetComponent<Renderer>().sharedMaterial.renderQueue = 4003;
		cha1 = GameObject.FindWithTag("Player").transform;
		script_cha = cha1.GetComponent<Cha_Control>();
	}

	private void Start()
	{
		base.gameObject.SetActive(false);
	}

	/// <summary>
	/// 设置该掉落物的道具类型索引与品质/等级参数。
	/// </summary>
	public void Whatsindex(int _index, int _level)
	{
		itemindex = _index;
		itemlevel = _level;
	}

	/// <summary>
	/// 玩家角色碰撞体进入时发放道具并回收掉落物。
	/// </summary>
	private void OnTriggerEnter(Collider other)
	{
		if (other.transform.IsChildOf(cha1))
		{
			script_cha.GetItem(itemindex, itemlevel);
			Disappear();
		}
	}

	/// <summary>
	/// 回收掉落道具并重置高度初速度与生命周期计时。
	/// </summary>
	public void Disappear()
	{
		mytransform.position = Vector3.one * 5f;
		base.GetComponent<Collider>().enabled = false;
		base.gameObject.SetActive(false);
		maxy = 1.4f;
		distime = 0f;
		drop = false;
	}

	/// <summary>
	/// 每帧更新下落抛物运动、落地开启拾取提示，以及 10 秒闪烁提醒和 14 秒自动消失。
	/// </summary>
	private void Update()
	{
		distime += Time.deltaTime;
		if (distime > 14f)
		{
			Disappear();
		}
		else if (distime > 10f)
		{
			// 存在超过 10 秒后以 0.4 秒周期闪烁提示即将消失
			if (distime * 10f % 4f > 2f)
			{
				myrenderer.enabled = true;
			}
			else
			{
				myrenderer.enabled = false;
			}
		}
		if (!drop)
		{
			if (mytransform.position.y >= 0.05f)
			{
				maxy -= 4.5f * Time.deltaTime;
				mytransform.position += Vector3.up * maxy * Time.deltaTime;
				return;
			}
			drop = true;
			script_cha.FindItem(mytransform);
			base.GetComponent<Collider>().enabled = true;
			mytransform.position = Vector3.right * mytransform.position.x + Vector3.forward * mytransform.position.z;
		}
	}
}
