using UnityEngine;

/// <summary>
/// 长枪突刺投射物组件，激活时按 tune 偏移出生位置并在推进中沿 X 轴逐渐缩窄，缩至 0 后重置缩放并隐藏回池。
/// </summary>
public class Bullet_spear : MonoBehaviour
{
	private Transform mytransform;

	private Vector3 originscale;

	public float tune;

	private void Awake()
	{
		mytransform = base.transform;
		originscale = mytransform.localScale;
	}

	private void OnEnable()
	{
		mytransform.position += mytransform.forward * tune;
	}

	/// <summary>
	/// 沿正前方推进并持续缩减 X 轴宽度，宽度归零后隐藏对象并恢复原始缩放。
	/// </summary>
	private void Update()
	{
		mytransform.position += mytransform.forward * Time.deltaTime * (0.2f + tune);
		mytransform.localScale -= Vector3.right * 0.6f * Time.deltaTime;
		if (mytransform.localScale.x < 0f)
		{
			base.gameObject.SetActive(false);
			mytransform.localScale = originscale;
		}
	}
}
