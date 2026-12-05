using UnityEngine;

/// <summary>
/// 6 号 Boss 奔跑挥砍技能的判定时序控制器：启用时打开拖尾特效 ef_trail，0.2 秒后开启碰撞判定，0.4 秒后关闭判定并失活复位。
/// </summary>
public class Bullet_runswing_b06 : MonoBehaviour
{
	public Transform ef_trail;

	private Collider mycollider;

	private float disable_delay;

	private float collideron_delay;

	private float current_time;

	private void Awake()
	{
		mycollider = base.GetComponent<Collider>();
		collideron_delay = 0.2f;
		disable_delay = 0.4f;
		base.gameObject.SetActive(false);
	}

	private void OnEnable()
	{
		ef_trail.gameObject.SetActive(true);
		mycollider.enabled = false;
		current_time = 0f;
	}

	private void Update()
	{
		current_time += Time.deltaTime;
		// 0~0.2s 为挥砍前摇，0.2~0.4s 开启命中碰撞体，超过 0.4s 回收
		if (current_time > disable_delay)
		{
			base.gameObject.SetActive(false);
			mycollider.enabled = false;
			current_time = 0f;
		}
		else if (current_time > collideron_delay)
		{
			mycollider.enabled = true;
		}
	}
}
