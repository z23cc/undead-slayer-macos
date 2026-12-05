using UnityEngine;

/// <summary>
/// 主角脚步扬尘粒子控制器：初始化延迟 0.5 秒后监控父级 Cha_Control.chamovestat，仅在角色处于奔跑状态（状态 2）时发射脚底烟尘粒子。
/// </summary>
public class Footstep : MonoBehaviour
{
	private Cha_Control script_cha;

	private int chamovestat;

	private bool turnon;

	private float s_delay;

	private LegacyParticleEmitter myparticle;

	private void Start()
	{
		myparticle = base.GetComponent<LegacyParticleEmitter>();
		script_cha = base.transform.parent.GetComponent<Cha_Control>();
		base.GetComponent<LegacyParticleEmitter>().emit = false;
	}

	private void Update()
	{
		if (s_delay > 0.5f)
		{
			chamovestat = script_cha.chamovestat;
			// 状态 2 表示角色正在移动/奔跑
			if (chamovestat == 2)
			{
				if (!turnon)
				{
					turnon = true;
					myparticle.emit = true;
				}
			}
			else
			{
				turnon = false;
				myparticle.emit = false;
			}
		}
		else
		{
			s_delay += Time.deltaTime;
		}
	}
}
