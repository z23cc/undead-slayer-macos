using UnityEngine;

/// <summary>
/// 格挡成功时的扩散光环特效：从 1 倍尺寸匀速放大至 1.4 倍后失活并重置原始缩放。
/// </summary>
public class Ef_block : MonoBehaviour
{
	private Transform mytransform;

	private void Awake()
	{
		mytransform = base.transform;
	}

	private void Update()
	{
		if (mytransform.localScale.x < 1.4f)
		{
			mytransform.localScale += Vector3.one * 2f * Time.deltaTime;
			return;
		}
		base.gameObject.SetActive(false);
		mytransform.localScale = Vector3.one;
	}
}
