using UnityEngine;

/// <summary>
/// 命中触发溅射型投射物控制器：预实例化关联的溅射特效 bullet_splash 并继承刚体质量，前飞中命中敌方层（Layer 8）时激活溅射特效并回收自身。
/// </summary>
public class Bullet_trigger : MonoBehaviour
{
	public float bullet_speed;

	private Transform mytransform;

	public Transform bullet_splash;

	private Transform c_splash;

	private float delay_finish;

	private void Awake()
	{
		mytransform = base.transform;
	}

	private void Start()
	{
		c_splash = (Transform)Object.Instantiate(bullet_splash, mytransform.position, Quaternion.identity);
		c_splash.gameObject.SetActive(false);
		c_splash.GetComponent<Rigidbody>().mass = base.GetComponent<Rigidbody>().mass;
	}

	private void OnTriggerEnter(Collider other)
	{
		// Layer 8 为敌方层：在弹体前方 0.1 处激活溅射特效并将本弹体移出隐藏
		if (other.gameObject.layer == 8)
		{
			c_splash.position = mytransform.position + mytransform.forward * 0.1f;
			c_splash.gameObject.SetActive(true);
			base.gameObject.SetActive(false);
			mytransform.position = Vector3.one * 4f;
		}
	}

	private void Update()
	{
		if (delay_finish > 0.4f)
		{
			base.gameObject.SetActive(false);
			delay_finish = 0f;
		}
		mytransform.position += mytransform.forward * Time.deltaTime * bullet_speed;
	}
}
