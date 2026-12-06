using UnityEngine;

/// <summary>
/// 命中火花粒子短时触发器，调用 ParticleOn 后持续发射 0.1 秒随即自动关闭。
/// </summary>
public class Pt_hit : MonoBehaviour
{
	private bool pton;

	private float s_delay;

	private LegacyParticleEmitter myparticle;

	private void Start()
	{
		myparticle = base.GetComponent<LegacyParticleEmitter>();
		myparticle.emit = false;
	}

	/// <summary>
	/// 开启命中粒子发射并启动关闭计时。
	/// </summary>
	public void ParticleOn()
	{
		myparticle.emit = true;
		pton = true;
	}

	/// <summary>
	/// 计时超过 0.1 秒后关闭粒子发射并复位计时器。
	/// </summary>
	private void Update()
	{
		if (pton)
		{
			if (s_delay > 0.1f)
			{
				myparticle.emit = false;
				pton = false;
				s_delay = 0f;
			}
			else
			{
				s_delay += Time.deltaTime;
			}
		}
	}
}
