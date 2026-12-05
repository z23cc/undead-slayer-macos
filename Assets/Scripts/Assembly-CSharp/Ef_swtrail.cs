using UnityEngine;

/// <summary>
/// 刀光/剑气尾迹缩放消散特效：启用时初始化为 3 倍尺寸，随后匀速缩小至 0.1 以下自动隐藏归零。
/// </summary>
public class Ef_swtrail : MonoBehaviour
{
	private Transform mytransform;

	private void Awake()
	{
		mytransform = base.transform;
		mytransform.localScale = Vector3.zero;
	}

	public void OnEnable()
	{
		mytransform.localScale = Vector3.one * 3f;
	}

	private void Update()
	{
		base.transform.localScale -= Vector3.one * 10f * Time.deltaTime;
		if (mytransform.localScale.x < 0.1f)
		{
			base.gameObject.SetActive(false);
			mytransform.localScale = Vector3.zero;
		}
	}
}
