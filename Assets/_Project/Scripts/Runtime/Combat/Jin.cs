using UnityEngine;

/// <summary>
/// 阵法/光柱特效控制器：使用抵消 Time.timeScale 减速的时间步长驱动光柱纹理向上滚动，前 3 秒展开至 1.1 倍、3~4 秒收缩至零并在 4 秒后失活。
/// </summary>
public class Jin : MonoBehaviour
{
	private float finish_delay;

	private Transform mytransform;

	public Transform cyl;

	private float tune_time;

	private Material cyl_mat;

	private void Awake()
	{
		mytransform = base.transform;
		cyl_mat = cyl.GetComponent<Renderer>().sharedMaterial;
		base.gameObject.SetActive(false);
		cyl.gameObject.SetActive(false);
	}

	private void OnEnable()
	{
		mytransform.localScale = Vector3.zero;
		cyl.gameObject.SetActive(true);
	}

	private void Update()
	{
		// 除以 Time.timeScale 以在技能慢动作期间保持正常播放速度
		if (Time.timeScale != 0f)
		{
			tune_time = Time.deltaTime / Time.timeScale;
		}
		finish_delay += tune_time;
		cyl_mat.mainTextureOffset += Vector2.up * tune_time * 3f;
		if (finish_delay > 4f)
		{
			base.gameObject.SetActive(false);
			cyl.gameObject.SetActive(false);
			finish_delay = 0f;
		}
		else if (finish_delay > 3f)
		{
			mytransform.localScale = Vector3.Lerp(mytransform.localScale, Vector3.zero, tune_time * 3f);
		}
		else
		{
			mytransform.localScale = Vector3.Lerp(mytransform.localScale, Vector3.one * 1.1f, tune_time * 3f);
		}
	}
}
