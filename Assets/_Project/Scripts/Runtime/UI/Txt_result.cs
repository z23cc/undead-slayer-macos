using UnityEngine;

/// <summary>
/// 战斗结算/阶段结果横幅文字特效控制器：按起始 UV 截取 1/4 高度的条幅贴图，激活时从 3 倍缩放回落至原尺寸，2 秒后移出画面并失活。
/// </summary>
public class Txt_result : MonoBehaviour
{
	private Mesh thismesh;

	private float destroydelay;

	private Vector3 originpos;

	private Transform mytransform;

	private Vector3 originscale;

	private void Awake()
	{
		mytransform = base.transform;
		thismesh = GetComponent<MeshFilter>().mesh;
		originpos = mytransform.position;
		originscale = mytransform.localScale;
	}

	private void Start()
	{
	}

	private void OnEnable()
	{
		destroydelay = 0f;
		mytransform.position = originpos;
		mytransform.localScale = Vector3.one * 3f;
	}

	private void Update()
	{
		mytransform.localScale = Vector3.Lerp(mytransform.localScale, originscale, Time.deltaTime * 12f);
		if (destroydelay < 2f)
		{
			destroydelay += Time.deltaTime;
			return;
		}
		base.gameObject.SetActive(false);
		mytransform.position = Vector3.one * 5f;
		destroydelay = 0f;
	}

	/// <summary>根据传入左下角基准 UV 设置 1×0.25 条幅区域的网格 UV。</summary>
	public void UvMove(Vector2 _startUV)
	{
		thismesh.uv = new Vector2[4]
		{
			_startUV + Vector2.up * 0.25f,
			_startUV + Vector2.right + Vector2.up * 0.25f,
			_startUV,
			_startUV + Vector2.right
		};
	}
}
