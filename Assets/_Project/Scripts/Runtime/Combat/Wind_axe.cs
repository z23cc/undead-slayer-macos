using UnityEngine;

/// <summary>
/// 旋风斧技能特效控制器，实时跟随玩家位置播放龙卷风动画，并在生命周期内先放大展开再缩小收尾。
/// </summary>
public class Wind_axe : MonoBehaviour
{
	private Transform mytransform;

	private Transform cha1;

	private Vector3 originscale;

	private float finish_delay;

	/// <summary>
	/// 缓存自身与玩家变换、记录原始缩放并初始化子物体龙卷风动画速率。
	/// </summary>
	private void Awake()
	{
		mytransform = base.transform;
		cha1 = GameObject.FindWithTag("Player").transform;
		originscale = mytransform.localScale;
		mytransform.GetChild(0).GetComponent<Animation>()["tornado"].speed = 0.2f;
	}

	/// <summary>
	/// 激活时从零缩放开始展开，启用龙卷风子物体并重置计时器。
	/// </summary>
	private void OnEnable()
	{
		mytransform.localScale = Vector3.zero;
		mytransform.GetChild(0).gameObject.SetActive(true);
		finish_delay = 0f;
	}

	/// <summary>
	/// 每帧跟随玩家坐标，并在 1.5 秒前后分别执行展开与收缩缩放过渡。
	/// </summary>
	private void Update()
	{
		mytransform.position = cha1.position;
		finish_delay += Time.deltaTime;
		if (finish_delay > 1.5f)
		{
			// 持续超过 1.5 秒后快速收缩至零
			mytransform.localScale = Vector3.MoveTowards(mytransform.localScale, Vector3.zero, Time.deltaTime * 5f);
		}
		else
		{
			mytransform.localScale = Vector3.MoveTowards(mytransform.localScale, originscale, Time.deltaTime * 3f);
		}
	}
}
