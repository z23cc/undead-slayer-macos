using UnityEngine;

/// <summary>
/// 剑气波特效控制器：启用时同步激活前两个子特效，延迟 0.8 秒后显现并沿前方推进同时收缩 Z 轴缩放直至归位隐藏。
/// </summary>
public class Ef_swordwind : MonoBehaviour
{
	private bool movestart;

	private Transform mytransform;

	private Renderer myrenderer;

	private float delay;

	private Vector3 originscale;

	private void Awake()
	{
		mytransform = base.transform;
		myrenderer = base.GetComponent<Renderer>();
	}

	private void Start()
	{
		originscale = base.transform.localScale;
		myrenderer.enabled = false;
	}

	/// <summary>激活时同步开启前两个子特效节点。</summary>
	private void OnEnable()
	{
		for (int i = 0; i < 2; i++)
		{
			base.transform.GetChild(i).gameObject.SetActive(true);
		}
	}

	/// <summary>等待 0.8 秒蓄力延迟后显现前冲并持续压扁 Z 轴长度，缩至 1 以下后重置缩放并回收。</summary>
	private void Update()
	{
		if (!movestart)
		{
			if (delay < 0.8f)
			{
				delay += Time.deltaTime;
				return;
			}
			movestart = true;
			myrenderer.enabled = true;
			delay = 0f;
		}
		else if (mytransform.localScale.z > 1f)
		{
			mytransform.position += mytransform.forward * Time.deltaTime;
			mytransform.localScale -= Vector3.forward * 3f * Time.deltaTime;
		}
		else
		{
			base.transform.localScale = originscale;
			mytransform.position = Vector3.one * 22f;
			base.GetComponent<Renderer>().enabled = false;
			base.gameObject.SetActive(false);
			movestart = false;
		}
	}
}
