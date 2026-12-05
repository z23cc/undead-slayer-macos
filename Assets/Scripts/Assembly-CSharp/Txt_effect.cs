using UnityEngine;

/// <summary>
/// 战斗提示飘字特效控制器：通过切换材质纵向 UV 偏移（每档 0.25）展示不同状态字样，横向展开 0.7 秒后自动隐藏。
/// </summary>
public class Txt_effect : MonoBehaviour
{
	private Material mymaterial;

	private Transform mytransform;

	private Vector3 startscale;

	private Vector3 targetscale = new Vector3(4f, 1f, 0f);

	private float finish_delay;

	private bool isdelay;

	private void Awake()
	{
		mymaterial = base.GetComponent<Renderer>().sharedMaterial;
		mytransform = base.transform;
		startscale = mytransform.localScale;
	}

	/// <summary>
	/// 激活并切换到对应状态飘字：0=处决终结，1=闪避，2=暴击（延迟 0.2 秒弹出），3=格挡。
	/// </summary>
	public void TxtEfOn(short _index)
	{
		base.gameObject.SetActive(true);
		mytransform.localScale = startscale;
		finish_delay = 0f;
		if (_index == 2)
		{
			mytransform.localScale = Vector3.zero;
			isdelay = true;
		}
		mymaterial.mainTextureOffset = Vector2.up * 0.25f * _index;
	}

	private void Update()
	{
		finish_delay += Time.deltaTime;
		if (finish_delay > 0.7f)
		{
			base.gameObject.SetActive(false);
		}
		else if (isdelay)
		{
			if (finish_delay > 0.2f)
			{
				mytransform.localScale = startscale;
				isdelay = false;
			}
		}
		else
		{
			mytransform.localScale = Vector3.Lerp(mytransform.localScale, targetscale, Time.deltaTime * 15f);
		}
	}
}
