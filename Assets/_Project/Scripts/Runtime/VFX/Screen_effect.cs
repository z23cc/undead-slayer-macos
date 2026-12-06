using UnityEngine;

/// <summary>
/// 屏幕扩散/冲击波特效组件，激活时以 6.5 倍缩放起步，匀速扩大至 10 倍后自动隐藏。
/// </summary>
public class Screen_effect : MonoBehaviour
{
	private Transform mytransform;

	private void Awake()
	{
		mytransform = base.transform;
	}

	private void OnEnable()
	{
		mytransform.localScale = Vector3.one * 6.5f;
	}

	private void Update()
	{
		if (mytransform.localScale.x < 10f)
		{
			mytransform.localScale += Vector3.one * Time.deltaTime * 6f;
		}
		else
		{
			base.gameObject.SetActive(false);
		}
	}
}
