using UnityEngine;

/// <summary>
/// 定时延迟开启/关闭碰撞体的技能判定组件，支持在存活期间通过 moveleft 持续向左平移。
/// </summary>
public class Bullet_delay2 : MonoBehaviour
{
	public float show_delay;

	public float disable_delay;

	public bool moveleft;

	private Transform mytransform;

	private void Awake()
	{
		mytransform = base.transform;
	}

	private void OnEnable()
	{
		Invoke("StartObj", show_delay);
		Invoke("finishObj", disable_delay);
		base.GetComponent<Collider>().enabled = false;
	}

	/// <summary>到达 show_delay 时激活对象并开启伤害碰撞体。</summary>
	private void StartObj()
	{
		base.gameObject.SetActive(true);
		base.GetComponent<Collider>().enabled = true;
	}

	/// <summary>到达 disable_delay 时关闭碰撞体并失活对象。</summary>
	private void finishObj()
	{
		base.gameObject.SetActive(false);
		base.GetComponent<Collider>().enabled = false;
	}

	private void Update()
	{
		if (moveleft)
		{
			mytransform.position -= mytransform.right * Time.deltaTime * 0.2f;
		}
	}
}
