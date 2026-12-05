using UnityEngine;

/// <summary>
/// 龙卷风投射物（B型）控制组件，随时间向前推进并呈现水平收窄、纵向拉长的形变，达到高度阈值后隐藏回池。
/// </summary>
public class Bullet_tornado_b : MonoBehaviour
{
	private Transform mytransform;

	private Vector3 originscale;

	private void Awake()
	{
		mytransform = base.transform;
		originscale = mytransform.localScale;
	}

	private void OnEnable()
	{
		mytransform.localScale = originscale;
	}

	private void Start()
	{
		base.GetComponent<Animation>()["tornado"].speed = 0.3f;
		mytransform.position += mytransform.forward * 0.1f;
	}

	/// <summary>
	/// 每帧向前推进并按比例收窄 X/Z 轴、拉长 Y 轴，Y 轴缩放超过 4 后移出视野并失活回池。
	/// </summary>
	private void Update()
	{
		float stepDelta = 0.5f * Time.deltaTime;
		// 水平收窄（-5 倍步长）同时纵向拉长（+1 倍步长）
		mytransform.localScale += new Vector3(-5f * stepDelta, stepDelta, -5f * stepDelta);
		mytransform.position += mytransform.forward * stepDelta;
		if (mytransform.localScale.y > 4f)
		{
			base.gameObject.SetActive(false);
			mytransform.position = Vector3.one * 5f;
		}
	}
}
