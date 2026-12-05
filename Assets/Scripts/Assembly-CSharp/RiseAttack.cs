using UnityEngine;

/// <summary>
/// 升腾式粒子攻击体控制器：启用后开启碰撞与粒子发射并沿自身上方（up）持续移动，按 emitfinish_time 停止判定/发射、按 destroy_time 失活回收。
/// </summary>
public class RiseAttack : MonoBehaviour
{
	public float emitfinish_time;

	public float destroy_time;

	public float movespeed;

	private Transform mytransform;

	private Collider mycollider;

	private void Awake()
	{
		mytransform = base.transform;
		mycollider = base.GetComponent<Collider>();
	}

	private void OnEnable()
	{
		Invoke("EmitFinish", emitfinish_time);
		Invoke("DestroyEmitter", destroy_time);
		mycollider.enabled = true;
		base.GetComponent<LegacyParticleEmitter>().emit = true;
	}

	/// <summary>停止粒子发射并关闭伤害碰撞体。</summary>
	public void EmitFinish()
	{
		base.GetComponent<LegacyParticleEmitter>().emit = false;
		mycollider.enabled = false;
	}

	/// <summary>隐藏并回收当前升腾攻击对象。</summary>
	public void DestroyEmitter()
	{
		base.gameObject.SetActive(false);
	}

	private void Update()
	{
		mytransform.position += mytransform.up * Time.deltaTime * movespeed;
	}
}
