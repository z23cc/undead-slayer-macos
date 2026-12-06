using UnityEngine;

/// <summary>
/// 敌方攻击/投射物伤害判定碰撞体控制器，命中受击层（layer 15）时通过 SendMessage 传递伤害与方向，并支持限时关判与自动回收。
/// </summary>
public class WeaponDamage : MonoBehaviour
{
	private Transform mytransform;

	public int damage;

	public bool impactDestroy;

	public float destroytime;

	public float colliderofftime;

	private float currenttime;

	private Collider mycollider;

	private Vector3 forceVector;

	private void Awake()
	{
		mytransform = base.transform;
		mycollider = base.GetComponent<Collider>();
		currenttime = 0f;
	}

	private void OnEnable()
	{
		currenttime = 0f;
	}

	/// <summary>
	/// 命中 layer 15（玩家或护送/攻城受击单位）时通过强类型 IDamageable 接口直接传递伤害与方向（零 SendMessage 反射），若配置了命中销毁则立即回收。
	/// </summary>
	private void OnTriggerEnter(Collider other)
	{
		if (other.gameObject.layer == 15)
		{
			forceVector = mytransform.forward;
			forceVector[1] = 0f;
			Vector3 dmgVec = mytransform.forward + Vector3.up * damage;
			if (other.transform.root.TryGetComponent<IDamageable>(out IDamageable rootTarget))
			{
				rootTarget.Damaged(dmgVec);
			}
			else if (other.TryGetComponent<IDamageable>(out IDamageable localTarget))
			{
				localTarget.Damaged(dmgVec);
			}
			if (impactDestroy)
			{
				base.gameObject.SetActive(false);
				mytransform.position = Vector3.one * 5f;
			}
		}
	}

	/// <summary>
	/// 动态设置本次攻击的伤害数值。
	/// </summary>
	public void PressDamage(int a)
	{
		damage = a;
	}

	/// <summary>
	/// 若设置了存活时长，则按时间关闭碰撞判定并在到期后隐藏复位以供复用。
	/// </summary>
	private void Update()
	{
		if (destroytime > 0f)
		{
			currenttime += Time.deltaTime;
			if (colliderofftime > 0f && currenttime >= colliderofftime)
			{
				mycollider.enabled = false;
			}
			if (currenttime >= destroytime)
			{
				currenttime = 0f;
				base.gameObject.SetActive(false);
				mytransform.position = Vector3.one * 5f;
				mycollider.enabled = true;
			}
		}
	}
}
