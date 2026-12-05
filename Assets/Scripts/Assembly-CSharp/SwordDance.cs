using UnityEngine;

/// <summary>
/// 剑舞技能（Sk_SwordDance）多段命中与贴图扫光控制器：沿 U 轴持续滚动材质贴图并按 hitrate 周期开关碰撞体，偏移达 0.9 时结束并移出回收。
/// </summary>
public class SwordDance : MonoBehaviour
{
	public float uvspeed = 1f;

	public float hitrate = 0.2f;

	public float startdelay = 0.1f;

	private Material mymaterial;

	private Collider mycollider;

	private Vector2 offset;

	private void Awake()
	{
		mymaterial = base.GetComponent<Renderer>().sharedMaterial;
		mycollider = base.GetComponent<Collider>();
	}

	private void OnEnable()
	{
		offset = Vector2.zero;
		mymaterial.mainTextureOffset = Vector2.zero;
		InvokeRepeating("DanceHit", startdelay, hitrate);
	}

	/// <summary>通过瞬时关开碰撞体周期性触发多段剑舞伤害。</summary>
	private void DanceHit()
	{
		mycollider.enabled = false;
		mycollider.enabled = true;
	}

	private void Update()
	{
		offset += Vector2.right * Time.deltaTime * uvspeed;
		if (offset.x >= 0.9f)
		{
			CancelInvoke();
			mycollider.enabled = false;
			base.transform.position = Vector3.one * 38f;
			base.gameObject.SetActive(false);
		}
		else
		{
			mymaterial.mainTextureOffset = offset;
		}
	}
}
