using UnityEngine;

/// <summary>
/// 开场剧情场景中的遇袭 NPC 控制器：负责受创逃离动画、被剧情敌兵追击受击的惨叫与血花反馈，
/// 并在遇袭 2 秒后触发主角奔赴营救及地面特效显示。
/// </summary>
public class NPC1 : MonoBehaviour
{
	private bool startcounter;

	private float neo_delay;

	private Transform ef_split;

	public Transform blood;

	private Monster_efs script_mon;

	public AudioClip snd_scream;

	/// <summary>配置受击动画速度与层级，将主摄像机镜头对准自身并缓存血花与分裂特效引用。</summary>
	private void Start()
	{
		base.GetComponent<Animation>()["hurted1"].speed = 0.35f;
		base.GetComponent<Animation>()["hurted2"].speed = 0.3f;
		base.GetComponent<Animation>()["hurted2_i"].speed = 0.4f;
		base.GetComponent<Animation>()["hurted2_i"].layer = 1;
		Camera.main.GetComponent<Cam_Move>().LookTarget(base.transform, 16, 100f);
		ef_split = base.transform.Find("ef_split1");
		script_mon = GameObject.FindWithTag("efs_mon").GetComponent<Monster_efs>();
	}

	/// <summary>被剧情敌兵触发碰撞时播放惨叫与倒地受创动画，并启动 2 秒后主角赶来支援的计时器。</summary>
	private void OnTriggerEnter(Collider other)
	{
		base.GetComponent<AudioSource>().Stop();
		base.GetComponent<AudioSource>().PlayOneShot(snd_scream);
		if (base.GetComponent<Animation>().IsPlaying("hurted1"))
		{
			startcounter = true;
			base.GetComponent<Rigidbody>().AddForce(base.transform.forward * 120f);
			Object.Destroy(base.GetComponent<Collider>());
		}
		base.GetComponent<Animation>().Play("hurted2");
	}

	/// <summary>供 AI_StoryEnemy 攻击命中帧调用：播放持续受击抖动动画并在身前下方生成飞溅血花。</summary>
	public void Behit()
	{
		base.GetComponent<Animation>().Play("hurted2_i");
		Vector3 bloodSpawnPos = base.transform.position + base.transform.forward * 0.02f - Vector3.up * 0.07f;
		script_mon.CreatGrabBlood(bloodSpawnPos, Quaternion.Euler(70f, Random.Range(0, 360), 0f));
	}

	/// <summary>受创爬行期间缓慢移向世界原点；被击倒 2 秒后通知主角奔跑靠近并显示 ef_split1 特效。</summary>
	private void Update()
	{
		if (base.GetComponent<Animation>().IsPlaying("hurted1"))
		{
			base.transform.position = Vector3.MoveTowards(base.transform.position, Vector3.zero, Time.deltaTime * 0.08f);
		}
		if (startcounter)
		{
			neo_delay += Time.deltaTime;
			if (neo_delay >= 2f)
			{
				GameObject.FindWithTag("Player").GetComponent<Cha_Control>().WakToward(base.transform.position, true, false);
				ef_split.GetComponent<Renderer>().material.SetTextureScale("_MainTex", Vector2.one * 0.5f);
				ef_split.GetComponent<Renderer>().enabled = true;
				startcounter = false;
			}
		}
	}
}
