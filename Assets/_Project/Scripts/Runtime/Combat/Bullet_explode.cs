using UnityEngine;

/// <summary>
/// 爆炸型技能判定与表现控制器：启用时向前偏移 distance、播放 dt1 动画并激活双粒子发射器与碰撞体，0.5 秒后关闭判定与发射，1.5 秒后移出并回收。
/// </summary>
public class Bullet_explode : MonoBehaviour
{
	private Transform pt1;

	private Transform pt2;

	private Transform ptm;

	private float c_delay;

	private Transform mytransform;

	private bool c_emit;

	public float distance;

	private void Awake()
	{
		mytransform = base.transform;
		pt1 = mytransform.GetChild(1);
		pt2 = mytransform.GetChild(2);
		ptm = mytransform.GetChild(0);
		ptm.GetComponent<Animation>()["dt1"].speed = 0.35f;
	}

	private void OnEnable()
	{
		pt1.GetComponent<LegacyParticleEmitter>().emit = true;
		pt2.GetComponent<LegacyParticleEmitter>().emit = true;
		ptm.GetComponent<Animation>().Play("dt1");
		base.GetComponent<Collider>().enabled = true;
		mytransform.position += mytransform.forward * distance;
	}

	private void Update()
	{
		c_delay += Time.deltaTime;
		if (c_delay > 1.5f)
		{
			ptm.GetComponent<Animation>().Stop("dt1");
			base.gameObject.SetActive(false);
			mytransform.position = Vector3.one * 25f;
			c_delay = 0f;
			c_emit = false;
		}
		else if (!c_emit && c_delay > 0.5f)
		{
			// 0.5 秒后停止双粒子发射与碰撞伤害，保留残余动画至 1.5 秒结束
			pt1.GetComponent<LegacyParticleEmitter>().emit = false;
			pt2.GetComponent<LegacyParticleEmitter>().emit = false;
			base.GetComponent<Collider>().enabled = false;
			c_emit = true;
		}
	}
}
