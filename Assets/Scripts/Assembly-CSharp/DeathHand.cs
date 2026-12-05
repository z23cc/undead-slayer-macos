using UnityEngine;

/// <summary>
/// 角色突进技能（DeathHand）特效与冲刺控制器：0.4 秒前摇后给父级刚体施加前冲推力并启用渲染、碰撞与粒子，期间每 0.2 秒触发烟雾，1.2 秒后失活复位。
/// </summary>
public class DeathHand : MonoBehaviour
{
	private float finish_delay = 1.2f;

	private float start_delay = 0.4f;

	private float current_time;

	private Collider mycollider;

	private Transform mytransform;

	private Transform myparent;

	private Renderer myrenderer;

	private bool dash;

	private Transform pt;

	private Cha_Control script_cha;

	private float fogdelay = 0.2f;

	private void Awake()
	{
		mytransform = base.transform;
		mycollider = base.GetComponent<Collider>();
		myrenderer = base.GetComponent<Renderer>();
		mycollider.enabled = false;
	}

	private void Start()
	{
		myrenderer.enabled = false;
		pt = mytransform.GetChild(0);
		myparent = mytransform.parent;
		script_cha = myparent.GetComponent<Cha_Control>();
	}

	private void Update()
	{
		current_time += Time.deltaTime;
		if (current_time > finish_delay)
		{
			base.gameObject.SetActive(false);
			current_time = 0f;
			mycollider.enabled = false;
			myrenderer.enabled = false;
			dash = false;
			pt.GetComponent<LegacyParticleEmitter>().emit = false;
		}
		else if (current_time > start_delay)
		{
			if (!dash)
			{
				// 前摇结束瞬间触发单次前冲推力与判定开启
				dash = true;
				myparent.GetComponent<Rigidbody>().AddForce(myparent.forward * 200f);
				myrenderer.enabled = true;
				mycollider.enabled = true;
				pt.GetComponent<LegacyParticleEmitter>().emit = true;
			}
			// 冲刺期间每 0.2 秒通知主角生成一次烟雾特效
			if (fogdelay >= 0.2f)
			{
				script_cha.FogOn(1);
				fogdelay = 0f;
			}
			else
			{
				fogdelay += Time.deltaTime;
			}
		}
	}
}
