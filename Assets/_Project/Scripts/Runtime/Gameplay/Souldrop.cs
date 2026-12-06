using UnityEngine;

/// <summary>
/// 怪物击杀后掉落的灵魂球特效：激活后先向上弹出，1 秒后开启拾取碰撞并持续转向追向玩家，碰触玩家层（Layer 15）或超时后回收到对象池外。
/// </summary>
public class Souldrop : MonoBehaviour
{
	private Transform cha1;

	private Transform mytransform;

	private Vector3 directionVector;

	private Vector3 targetVector;

	private Collider mycollider;

	private Quaternion rotate;

	private float finish_delay = 4f;

	private void Awake()
	{
		mytransform = base.transform;
		mycollider = base.GetComponent<Collider>();
	}

	private void Start()
	{
		cha1 = GameObject.FindWithTag("Player").transform;
		base.gameObject.SetActive(false);
	}

	private void OnEnable()
	{
		directionVector = Vector3.up * 2f;
		base.GetComponent<LegacyParticleEmitter>().emit = true;
		finish_delay = 4f;
	}

	private void OnTriggerEnter(Collider other)
	{
		// Layer 15 为玩家受击/拾取碰撞层：吸附到玩家位置并延迟 0.5 秒回收
		if (other.gameObject.layer == 15)
		{
			mytransform.position = cha1.position;
			mycollider.enabled = false;
			base.GetComponent<LegacyParticleEmitter>().emit = false;
			Invoke("Finish", 0.5f);
		}
	}

	/// <summary>失活灵魂球并将其移至场景外暂存坐标等待复用。</summary>
	public void Finish()
	{
		base.gameObject.SetActive(false);
		mytransform.position = Vector3.one * 34f;
	}

	private void Update()
	{
		if (finish_delay < 0f)
		{
			Finish();
			finish_delay = 4f;
		}
		else if (finish_delay < 3f)
		{
			mycollider.enabled = true;
		}
		else
		{
			finish_delay -= Time.deltaTime;
		}
		targetVector = Vector3.Normalize(cha1.position - mytransform.position + Vector3.up * 0.05f);
		directionVector = Vector3.MoveTowards(directionVector, targetVector, Time.deltaTime * 5f);
		mytransform.position += directionVector * Time.deltaTime;
	}
}
