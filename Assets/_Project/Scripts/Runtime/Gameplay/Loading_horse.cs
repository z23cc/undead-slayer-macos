using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 关卡切换加载画面的奔马控制器：按当前地形设置马蹄烟尘贴图，异步叠加加载 Stage 或 Stage_ride 场景，跑过终点且加载完成后销毁过渡场景并通知 UI。
/// </summary>
public class Loading_horse : MonoBehaviour
{
	private Transform mytransform;

	private bool camstop;

	public Transform pt_stepfog;

	public Texture[] tex_stepfog = new Texture[5];

	private int playkind;

	private AsyncOperation async;

	private void Awake()
	{
		mytransform = base.transform;
		base.GetComponent<Animation>()["horse_run"].speed = 0.7f;
		base.GetComponent<Animation>().Play("horse_run");
		int stageKind = Crypto.Load_int_key("cur_stage_kind");
		playkind = Crypto.Load_int_key("play_kind");
		pt_stepfog.GetComponent<Renderer>().sharedMaterial.mainTexture = tex_stepfog[stageKind - 1];
	}

	/// <summary>按 playkind 异步叠加加载目标战斗场景（playkind == 4 为骑马关卡 Stage_ride，其余为常规 Stage）。</summary>
	private IEnumerator Start()
	{
		if (playkind == 4)
		{
			async = SceneManager.LoadSceneAsync("Stage_ride", LoadSceneMode.Additive);
		}
		else
		{
			async = SceneManager.LoadSceneAsync("Stage", LoadSceneMode.Additive);
		}
		yield return async;
	}

	private void Update()
	{
		mytransform.position += Vector3.forward * Time.deltaTime;
		// 奔马跑至 Z>5.1 且异步加载完成时销毁加载场景并开启主摄像机子节点；经过 Z>4.55 时淡出加载摄像机
		if (mytransform.position.z > 5.1f)
		{
			if (async.isDone)
			{
				Object.Destroy(mytransform.root.gameObject);
				Camera mainCam = Camera.main;
				if (mainCam != null && mainCam.transform.childCount > 0)
				{
					mainCam.transform.GetChild(0).gameObject.SetActive(true);
				}
				GameObject uiObj = GameObject.FindWithTag("ui");
				if (uiObj != null)
				{
					ILoadingFinishListener[] listeners = uiObj.GetComponents<ILoadingFinishListener>();
					for (int i = 0; i < listeners.Length; i++)
					{
						listeners[i].LoadingFinish();
					}
				}
			}
		}
		else if (mytransform.position.z > 4.55f && !camstop)
		{
			camstop = true;
			GameObject.Find("Cam_loading").GetComponent<Cam_Loading>().DisappearCam();
		}
	}
}
