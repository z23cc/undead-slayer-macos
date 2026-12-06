using UnityEngine;

/// <summary>
/// 毒球抛射物控制器：生成时记录父节点前下方方向并脱离父级，蓄力 1 秒后斜向下飞行，触地时短暂开启碰撞体、扩散粒子并触发类型 2 爆炸贴图，随后销毁。
/// </summary>
public class Poisonball : MonoBehaviour
{
	private Transform mytransform;

	private float shoot_delay;

	private Vector3 shootdir;

	private bool explode;

	private LegacyParticleEmitter myparticle;

	private Transform boom;

	private void Awake()
	{
		mytransform = base.transform;
		myparticle = base.GetComponent<LegacyParticleEmitter>();
	}

	private void Start()
	{
		shootdir = mytransform.parent.forward - Vector3.up * 0.5f;
		mytransform.parent = null;
		boom = GameObject.FindWithTag("skill").transform;
	}

	private void Update()
	{
		if (explode)
		{
			return;
		}
		if (shoot_delay > 1f)
		{
			mytransform.position += shootdir * Time.deltaTime * 2.5f;
			if (mytransform.position.y <= 0f)
			{
				// 毒球落地：碰撞体仅存活 0.4 秒，整体 1.2 秒后销毁，并在落点生成毒爆贴图（索引 2）
				base.GetComponent<Collider>().enabled = true;
				Object.Destroy(base.GetComponent<Collider>(), 0.4f);
				Object.Destroy(base.gameObject, 1.2f);
				explode = true;
				myparticle.rndVelocity = Vector3.one;
				boom.GetComponent<Ef_boom>().SetTex(2, mytransform.position, true);
			}
		}
		else
		{
			shoot_delay += Time.deltaTime;
		}
	}
}
