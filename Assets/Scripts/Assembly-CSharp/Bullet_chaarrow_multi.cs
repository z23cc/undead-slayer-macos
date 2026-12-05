using UnityEngine;

/// <summary>
/// 主角多重箭技能投射物组件，在 0.2 秒生命周期内沿前方飞行并同步放大，结束后重置缩放并隐藏回池。
/// </summary>
public class Bullet_chaarrow_multi : MonoBehaviour
{
	private Transform mytransform;

	private float finish_delay;

	private void Awake()
	{
		mytransform = base.transform;
	}

	private void Start()
	{
	}

	/// <summary>
	/// 持续向前飞行并均匀放大；超过 0.2 秒后隐藏回池并将缩放重置为 0.1 倍。
	/// </summary>
	private void Update()
	{
		if (finish_delay > 0.2f)
		{
			base.gameObject.SetActive(false);
			finish_delay = 0f;
			mytransform.localScale = Vector3.one * 0.1f;
		}
		else
		{
			finish_delay += Time.deltaTime;
			mytransform.localScale += 4f * Vector3.one * Time.deltaTime;
			mytransform.position += 4f * base.transform.forward * Time.deltaTime;
		}
	}
}
