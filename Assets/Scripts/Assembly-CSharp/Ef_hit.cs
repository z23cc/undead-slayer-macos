using UnityEngine;

/// <summary>
/// 攻击命中瞬间的拉伸闪光特效（渲染队列 4051）：在 0.25 秒内横向收窄并沿 Z 轴拉长，结束后重置缩放与位置并失活回收。
/// </summary>
public class Ef_hit : MonoBehaviour
{
	private Transform mytransform;

	private float showdelay;

	private Vector3 originscale;

	private Vector3 growVector = new Vector3(-3f, 0f, 10f);

	private void Awake()
	{
		mytransform = base.transform;
	}

	private void Start()
	{
		originscale = mytransform.localScale;
		base.GetComponent<Renderer>().sharedMaterial.renderQueue = 4051;
	}

	/// <summary>在 0.25 秒显示期内按 <c>growVector</c> 拉伸形变，超时后归位对象池待命点。</summary>
	private void Update()
	{
		if (showdelay < 0.25f)
		{
			mytransform.localScale += growVector * Time.deltaTime;
			showdelay += Time.deltaTime;
			return;
		}
		showdelay = 0f;
		mytransform.position = Vector3.one * 3f;
		mytransform.localScale = originscale;
		base.gameObject.SetActive(false);
	}
}
