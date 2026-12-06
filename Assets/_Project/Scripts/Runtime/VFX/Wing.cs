using UnityEngine;

/// <summary>
/// 羽翼/赤兔之翼技能动画控制器：按时间轴依次播放展开（wing_start）、振翅（wing_fly）与攻击（wing_attack）三段动画，4 秒后停止并隐藏翅膀模型。
/// </summary>
public class Wing : MonoBehaviour
{
	private Transform mytransform;

	private Transform wingmesh;

	private float delay;

	private Animation myanimation;

	private void Awake()
	{
		mytransform = base.transform;
		myanimation = base.GetComponent<Animation>();
		wingmesh = mytransform.GetChild(2);
	}

	private void OnEnable()
	{
		wingmesh.gameObject.SetActive(true);
		myanimation.Play("wing_start");
		delay = 0f;
	}

	private void Start()
	{
		myanimation["wing_fly"].speed = 0.5f;
		myanimation["wing_attack"].speed = 0.25f;
		myanimation["wing_start"].speed = 2.2f;
	}

	private void Update()
	{
		delay += Time.deltaTime;
		// 0~0.6s: wing_start；0.6~3s: wing_fly；3~4s: wing_attack；>4s: 隐藏复位
		if (delay > 4f)
		{
			base.gameObject.SetActive(false);
			wingmesh.gameObject.SetActive(false);
			myanimation.Stop();
		}
		else if (delay > 3f)
		{
			myanimation.CrossFade("wing_attack");
		}
		else if (delay > 0.6f)
		{
			myanimation.Play("wing_fly");
		}
	}
}
