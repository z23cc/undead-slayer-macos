using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 战宠战马行为控制器：负责剧情演出与常规战斗中的战马召唤奔袭、骑乘挂载、
/// 奔跑/待机动画与马蹄音效切换以及下马后自动奔离退场。
/// </summary>
public class Pet_horse : MonoBehaviour
{
	private bool story_scene;

	private float horsedistance;

	private Transform cha1;

	private bool rideon;

	private bool skillon;

	private bool disappear;

	private float disappeardelay;

	private Cha_Control script_cha1;

	public AudioClip horse_cry;

	private Transform mytransform;

	private AnimationState temp;

	/// <summary>缓存自身 Transform。</summary>
	private void Awake()
	{
		mytransform = base.transform;
	}

	/// <summary>配置战马动画层级与播放速度；非剧情场景下直接挂载到主角身下并关闭触发器。</summary>
	private void Start()
	{
		base.GetComponent<Animation>()["horse_run"].layer = 1;
		base.GetComponent<Animation>()["horse_stand"].layer = 1;
		base.GetComponent<Animation>()["horse_cry"].layer = 1;
		base.GetComponent<Animation>()["horse_jump"].layer = 1;
		base.GetComponent<Animation>()["horse_run"].speed = 0.6f;
		base.GetComponent<Animation>()["horse_stand"].speed = 0.1f;
		base.GetComponent<Animation>()["horse_cry"].speed = 0.32f;
		base.GetComponent<Animation>()["horse_jump"].speed = 0.3f;
		cha1 = GameObject.FindWithTag("Player").transform;
		script_cha1 = cha1.GetComponent<Cha_Control>();
		if (SceneManager.GetActiveScene().name == "Story")
		{
			story_scene = true;
		}
		if (!story_scene)
		{
			base.GetComponent<Collider>().enabled = false;
			rideon = true;
			mytransform.parent = cha1;
			mytransform.position = mytransform.root.position;
			mytransform.rotation = mytransform.root.rotation;
		}
		base.GetComponent<Animation>().Play("horse_stand");
	}

	/// <summary>结束骑乘：解除父子挂载、播放嘶鸣衔接奔跑动画并进入自动奔离退场状态。</summary>
	public void GetOffHorse()
	{
		rideon = false;
		mytransform.parent = null;
		base.GetComponent<Animation>().Stop();
		base.GetComponent<Animation>().Play("horse_cry");
		temp = base.GetComponent<Animation>().PlayQueued("horse_run", QueueMode.CompleteOthers);
		temp.speed = base.GetComponent<Animation>()["horse_run"].speed;
		disappear = true;
		base.GetComponent<AudioSource>().Stop();
	}

	/// <summary>挂载至主角并对齐根节点位姿，播放上马嘶鸣音效与动画后切回待机。</summary>
	public void RideandCry()
	{
		mytransform.parent = cha1;
		mytransform.position = mytransform.root.position;
		mytransform.rotation = mytransform.root.rotation;
		base.GetComponent<Collider>().enabled = false;
		base.GetComponent<Animation>().Stop();
		base.GetComponent<AudioSource>().PlayOneShot(horse_cry);
		base.GetComponent<Animation>().Play("horse_cry");
		temp = base.GetComponent<Animation>().PlayQueued("horse_stand");
		temp.speed = base.GetComponent<Animation>()["horse_stand"].speed;
	}

	/// <summary>按移动状态切换战马奔跑或待机动画，并同步启停循环马蹄音效。</summary>
	public void RunStart(bool a)
	{
		if (a)
		{
			base.GetComponent<Animation>().Play("horse_run");
			base.GetComponent<AudioSource>().Play();
		}
		else
		{
			base.GetComponent<Animation>().CrossFade("horse_stand");
			base.GetComponent<AudioSource>().Stop();
		}
	}

	/// <summary>剧情场景中主角走入战马触发范围时通知主角上马。</summary>
	private void OnTriggerEnter(Collider other)
	{
		if (other.transform.IsChildOf(cha1) && !rideon)
		{
			script_cha1.RideHorse();
			rideon = true;
		}
	}

	/// <summary>技能召唤战马：在主角周围半径 2 的圆周上随机位置现身并面向主角疾奔靠近。</summary>
	public void SkillOn()
	{
		base.gameObject.SetActive(true);
		// 随机圆周角度（原逻辑直接将 0~359 整数传入 Cos/Sin 弧度函数）
		float spawnAngle = Random.Range(0, 360);
		Vector3 spawnPosition = cha1.position + new Vector3(Mathf.Cos(spawnAngle), 0f, Mathf.Sin(spawnAngle)) * 2f;
		mytransform.position = spawnPosition;
		skillon = true;
		disappear = false;
		Vector3 toPlayerDir = cha1.position - mytransform.position;
		toPlayerDir = new Vector3(toPlayerDir.x, 0f, toPlayerDir.z);
		if (toPlayerDir != Vector3.zero)
		{
			mytransform.rotation = Quaternion.LookRotation(toPlayerDir);
		}
		base.GetComponent<Collider>().enabled = false;
		base.GetComponent<Animation>().Play("horse_run");
	}

	/// <summary>每帧处理下马后的 3 秒奔跑离场（超时隐藏至场外坐标）及技能召唤时的奔近跃停。</summary>
	private void Update()
	{
		// 下马嘶鸣结束后向前奔跑 3 秒，随后移至场外 (4, 4, 4) 并隐藏
		if (disappear && !base.GetComponent<Animation>().IsPlaying("horse_cry"))
		{
			if (disappeardelay < 3f)
			{
				disappeardelay += Time.deltaTime;
				mytransform.position += mytransform.forward * Time.deltaTime * 0.8f;
				return;
			}
			disappear = false;
			disappeardelay = 0f;
			mytransform.position = Vector3.one * 4f;
			base.gameObject.SetActive(false);
		}
		// 技能召唤奔向主角：进入 1.5 距离时跃起衔接待机，待机播放后结束召唤移动
		else if (skillon)
		{
			horsedistance = Vector3.Distance(cha1.position, mytransform.position);
			if (horsedistance <= 1.5f && !rideon)
			{
				base.GetComponent<Animation>().Stop();
				base.GetComponent<Animation>().Play("horse_jump");
				temp = base.GetComponent<Animation>().PlayQueued("horse_stand");
				temp.speed = base.GetComponent<Animation>()["horse_stand"].speed;
				rideon = true;
			}
			if (!base.GetComponent<Animation>().IsPlaying("horse_stand"))
			{
				mytransform.position = Vector3.Lerp(mytransform.position, cha1.position, Time.deltaTime * 3.5f);
			}
			else
			{
				skillon = false;
			}
		}
	}
}
