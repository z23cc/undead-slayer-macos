using UnityEngine;

/// <summary>
/// 剑风特效延迟显示控制器，激活后等待指定延时再开启渲染器显示。
/// </summary>
public class Swordwind_draw : MonoBehaviour
{
	private float current_delay;

	public float startdelay;

	private Renderer myrenderer;

	private bool show;

	private void Awake()
	{
		myrenderer = base.GetComponent<Renderer>();
	}

	private void Start()
	{
		myrenderer.enabled = false;
	}

	/// <summary>
	/// 每次激活时重置显示标志与延迟计时并隐藏渲染器。
	/// </summary>
	private void OnEnable()
	{
		show = false;
		current_delay = 0f;
		myrenderer.enabled = false;
	}

	/// <summary>
	/// 累计延时，超过 startdelay 后开启渲染器显示剑风特效。
	/// </summary>
	private void Update()
	{
		current_delay += Time.deltaTime;
		if (!show && current_delay > startdelay)
		{
			myrenderer.enabled = true;
			show = true;
			current_delay = 0f;
		}
	}
}
