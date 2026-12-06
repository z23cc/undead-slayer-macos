using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 剧情过场（Story_2~Story_3）中跨场景保留的战马控制器，负责控制战马疾驰、触发转场遮罩、销毁马蹄烟尘以及进入 Story_3 后的勒马长嘶演出。
/// </summary>
public class Cha_Control_ride_horse_story : MonoBehaviour
{
	private short changeScene = 1;

	public AudioClip cry;

	/// <summary>
	/// 标记战马对象在剧情场景切换时不被销毁。
	/// </summary>
	private void Awake()
	{
		Object.DontDestroyOnLoad(base.transform.gameObject);
	}

	/// <summary>
	/// 初始化战马起始位置、奔跑与嘶鸣动画速率并开始播放奔跑动画。
	/// </summary>
	private void Start()
	{
		base.transform.position = Vector3.forward;
		base.GetComponent<Animation>()["horse_run"].speed = 0.7f;
		base.GetComponent<Animation>()["horse_cry"].speed = 0.25f;
		base.GetComponent<Animation>().Play("horse_run");
	}

	/// <summary>
	/// 由剧情转场脚本调用，强制将战马切入阶段 3（原地待机并等待 Story_3 场景加载完成）。
	/// </summary>
	public void Scene_third()
	{
		changeScene = 3;
	}

	/// <summary>
	/// 按剧情阶段驱动战马位移与转场演出（1=奔跑，2=淡入转场缓冲，3=归位等待 Story_3 并嘶鸣，4=演出结束待机）。
	/// </summary>
	private void Update()
	{
		if (changeScene <= 2)
		{
			base.transform.position += Vector3.forward * Time.deltaTime;
		}
		else if (changeScene == 3)
		{
			base.transform.position = Vector3.zero;
			base.GetComponent<Animation>().Play("horse_stand");
			if (SceneManager.GetActiveScene().name == "Story_3")
			{
				base.GetComponent<AudioSource>().Stop();
				base.GetComponent<Animation>().Stop();
				base.GetComponent<Animation>().Play("horse_cry");
				base.GetComponent<AudioSource>().PlayOneShot(cry);
				AnimationState standAnimState = base.GetComponent<Animation>().PlayQueued("horse_stand");
				standAnimState.speed = 0.2f;
				changeScene = 4;
			}
		}
		// 阶段 2 跑过 z=5.5 后销毁马蹄扬尘并进入阶段 3；阶段 1 跑过 z=4.55 时启动 2 秒转场遮罩并缩短扬尘粒子寿命
		if (base.transform.position.z > 5.5f && changeScene == 2)
		{
			changeScene = 3;
			Object.Destroy(base.transform.Find("ride_stepfog").gameObject);
		}
		else if (base.transform.position.z > 4.55f && changeScene == 1)
		{
			GameObject.Find("scene_trans").GetComponent<Story_trans>().ScreenOn(2f);
			GameObject.Find("Cam_loading").GetComponent<Cam_Loading_Story>().DisappearCam();
			base.transform.Find("ride_stepfog").GetComponent<LegacyParticleEmitter>().minEnergy = 0.4f;
			base.transform.Find("ride_stepfog").GetComponent<LegacyParticleEmitter>().maxEnergy = 0.4f;
			changeScene = 2;
		}
	}
}
