using UnityEngine;

/// <summary>
/// 陨石坠落技能弹体控制器：沿斜下方高速坠落，触地瞬间启用伤害碰撞体并触发地面爆炸贴图（Ef_boom），停留 2 秒后关闭粒子并失活回收。
/// </summary>
public class Sk_meteo : MonoBehaviour
{
	private Transform mytransform;

	private bool falldown;

	private Vector3 currentpos;

	private Vector3 directionVector;

	private Collider mycollider;

	private float finish_delay;

	private Ef_boom script_boom;

	private void Awake()
	{
		mytransform = base.transform;
		mycollider = base.GetComponent<Collider>();
		script_boom = GameObject.FindWithTag("skill").GetComponent<Ef_boom>();
	}

	private void OnEnable()
	{
		mytransform.GetChild(0).GetComponent<LegacyParticleEmitter>().emit = true;
		mytransform.GetChild(1).GetComponent<LegacyParticleEmitter>().emit = true;
		falldown = true;
		finish_delay = 0f;
		directionVector = mytransform.forward - Vector3.up * 0.7f;
		mytransform.up = -directionVector;
		currentpos = mytransform.position;
	}

	private void Update()
	{
		if (falldown)
		{
			if (mytransform.position.y > 0f)
			{
				currentpos += directionVector * 0.08f;
			}
			else
			{
				// 陨石触地：激活碰撞体并在落点播放类型 0 爆炸贴图特效
				mycollider.enabled = true;
				falldown = false;
				currentpos[1] = 0f;
				script_boom.SetTex(0, currentpos, true);
			}
			mytransform.position = currentpos;
		}
		else if (finish_delay > 2f)
		{
			mytransform.GetChild(0).GetComponent<LegacyParticleEmitter>().emit = false;
			mytransform.GetChild(1).GetComponent<LegacyParticleEmitter>().emit = false;
			base.gameObject.SetActive(false);
			mycollider.enabled = false;
		}
		else
		{
			finish_delay += Time.deltaTime;
		}
	}
}
