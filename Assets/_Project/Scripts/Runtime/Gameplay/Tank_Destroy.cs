using UnityEngine;

/// <summary>
/// 战车摧毁特效控制器，负责播放战车损毁动画、控制烟雾粒子短时喷发并在延时结束后移出视野并隐藏回池。
/// </summary>
public class Tank_Destroy : MonoBehaviour
{
	private float delay;

	private bool fogon;

	private Animation myanimation;

	public Transform pt_fog;

	/// <summary>
	/// 缓存动画组件并将战车摧毁动画播放速率设为 0.25 倍。
	/// </summary>
	private void Awake()
	{
		myanimation = base.GetComponent<Animation>();
		myanimation["tank_destroy"].speed = 0.25f;
	}

	/// <summary>
	/// 对象激活时重置计时器、开启烟雾粒子发射并重新播放摧毁动画。
	/// </summary>
	private void OnEnable()
	{
		pt_fog.GetComponent<LegacyParticleEmitter>().emit = true;
		delay = 0f;
		fogon = true;
		myanimation.Stop();
		myanimation.Play("tank_destroy");
	}

	/// <summary>
	/// 按经过时间控制烟雾停发（0.5 秒）与对象移出隐藏（2.5 秒）。
	/// </summary>
	private void Update()
	{
		if (delay > 2.5f)
		{
			// 移至高处远离视野并失活回池
			base.transform.position = Vector3.up * 25f;
			base.gameObject.SetActive(false);
		}
		if (delay > 0.5f && fogon)
		{
			pt_fog.GetComponent<LegacyParticleEmitter>().emit = false;
			fogon = false;
		}
		delay += Time.deltaTime;
	}
}
