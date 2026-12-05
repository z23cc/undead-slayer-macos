using UnityEngine;

/// <summary>
/// 11 号 Boss 范围爆炸技能特效与多段伤害判定控制器：激活后滚动材质 UV、先快速扩张后减速缩放，周期性开关碰撞体造成多段打击并在超时后回收。
/// </summary>
public class Bomb_b11 : MonoBehaviour
{
	public float uvspeed = 1f;

	public float hitrate = 0.2f;

	public float startdelay = 0.1f;

	public float finishdelay = 3f;

	private float delay;

	private Material mymaterial;

	private Collider mycollider;

	private Vector2 offset;

	private Transform mytransform;

	private float scalefactor = 12f;

	private bool particleoff;

	private void Awake()
	{
		mytransform = base.transform;
		mymaterial = base.GetComponent<Renderer>().sharedMaterial;
		mycollider = base.GetComponent<Collider>();
	}

	private void OnEnable()
	{
		offset = Vector2.zero;
		mymaterial.mainTextureOffset = Vector2.zero;
		InvokeRepeating("DanceHit", startdelay, hitrate);
		mytransform.localScale = Vector3.one * 2f;
		delay = 0f;
		scalefactor = 12f;
		mytransform.GetChild(0).GetComponent<LegacyParticleEmitter>().emit = true;
	}

	/// <summary>通过瞬时关开碰撞体重新触发 OnTriggerEnter，实现多段持续命中判定。</summary>
	private void DanceHit()
	{
		mycollider.enabled = false;
		mycollider.enabled = true;
	}

	private void Update()
	{
		offset += Vector2.up * Time.deltaTime * uvspeed;
		if (delay > finishdelay)
		{
			CancelInvoke();
			mycollider.enabled = false;
			mytransform.position = Vector3.one * 38f;
			base.gameObject.SetActive(false);
			delay = 0f;
			return;
		}
		scalefactor -= Time.deltaTime * 10f;
		delay += Time.deltaTime;
		mymaterial.mainTextureOffset = offset;
		mytransform.localScale += Vector3.one * Time.deltaTime * scalefactor;
		if (!particleoff && delay > 0.5f)
		{
			mytransform.GetChild(0).GetComponent<LegacyParticleEmitter>().emit = false;
		}
	}
}
