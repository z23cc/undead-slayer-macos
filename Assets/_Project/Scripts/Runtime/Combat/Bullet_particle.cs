using UnityEngine;

/// <summary>
/// 基于时间轴控制粒子发射与可选碰撞体的技能弹体组件：在 [start_delay, active_delay) 区间内开启发射与判定，到达 disable_delay 后失活。
/// </summary>
public class Bullet_particle : MonoBehaviour
{
	public float start_delay;

	public float active_delay;

	public float disable_delay;

	private float current_time;

	private LegacyParticleEmitter myemitter;

	private Collider mycollider;

	private bool colliderexist;

	private void Awake()
	{
		myemitter = base.GetComponent<LegacyParticleEmitter>();
		if ((bool)base.GetComponent<Collider>())
		{
			mycollider = base.GetComponent<Collider>();
			colliderexist = true;
		}
		base.gameObject.SetActive(false);
	}

	private void OnEnable()
	{
		current_time = 0f;
		myemitter.emit = false;
		if (colliderexist)
		{
			mycollider.enabled = false;
		}
	}

	private void Update()
	{
		current_time += Time.deltaTime;
		if (current_time >= disable_delay)
		{
			base.gameObject.SetActive(false);
		}
		if (current_time >= active_delay)
		{
			// 超过有效判定窗口：停止粒子发射并关闭碰撞体，等待已发射粒子自然消散
			myemitter.emit = false;
			if (colliderexist)
			{
				mycollider.enabled = false;
			}
		}
		else if (current_time >= start_delay)
		{
			myemitter.emit = true;
			if (colliderexist)
			{
				mycollider.enabled = true;
			}
		}
	}
}
