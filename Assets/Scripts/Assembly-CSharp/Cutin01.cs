using UnityEngine;

/// <summary>
/// 技能/必杀技特写插画（Cut-in）演出控制器，按真实经过时间控制慢动作、立绘滑入缩放、放大退出及黑底遮罩。
/// </summary>
public class Cutin01 : MonoBehaviour
{
	private float starttime;

	private float prevtimescale = 1f;

	private Vector3 originscale = Vector3.zero;

	private Vector3 originpos = Vector3.zero;

	private float startlerp;

	private float endlerp;

	private bool cinematicMode;

	private Cha_Control script_cha;

	private Cam_Move script_cam;

	private Transform mytransform;

	public Transform bg_black;

	private void Awake()
	{
		mytransform = base.transform;
	}

	private void Start()
	{
		script_cha = GameObject.FindWithTag("Player").GetComponent<Cha_Control>();
		script_cam = Camera.main.GetComponent<Cam_Move>();
		base.GetComponent<Renderer>().enabled = false;
		base.gameObject.SetActive(false);
	}

	/// <summary>
	/// 触发一次特写演出，配置起止位置、基准缩放、演出时间缩放、两段耗时阈值（a/b）及是否锁定玩家操作。
	/// </summary>
	public void CutinOn(Vector3 startpos, Vector3 finishpos, Vector3 _originscale, float timescale, float a, float b, bool cinema)
	{
		originscale = _originscale;
		base.GetComponent<Renderer>().enabled = true;
		prevtimescale = Time.timeScale;
		starttime = Time.realtimeSinceStartup;
		mytransform.position = startpos;
		mytransform.localScale = originscale * 10f;
		Time.timeScale = timescale;
		originpos = finishpos;
		startlerp = a;
		endlerp = b;
		cinematicMode = cinema;
		bg_black.gameObject.SetActive(true);
	}

	/// <summary>
	/// 依据 Time.realtimeSinceStartup 推进特写入场缩放、退场放大与结束后的时间缩放/镜头/操控恢复。
	/// </summary>
	private void Update()
	{
		if (!base.GetComponent<Renderer>().enabled)
		{
			return;
		}
		if (cinematicMode)
		{
			script_cha.StopControl();
			cinematicMode = false;
		}
		if (starttime != 0f)
		{
			// 阶段 1（< startlerp）：立绘从 10 倍缩放到基准尺寸并快速滑入目标位
			if (Time.realtimeSinceStartup - starttime < startlerp)
			{
				mytransform.position = Vector3.Lerp(mytransform.position, originpos, Time.deltaTime * 30f);
				mytransform.localScale = Vector3.Lerp(mytransform.localScale, originscale, Time.deltaTime * 50f);
				return;
			}
			// 阶段 2（< endlerp）：恢复先前时间缩放并向 10 倍尺寸放大退场
			if (Time.realtimeSinceStartup - starttime < endlerp)
			{
				Time.timeScale = prevtimescale;
				mytransform.localScale = Vector3.Lerp(mytransform.localScale, originscale * 10f, Time.deltaTime * 5.6f);
				return;
			}
			// 演出结束：复位时间缩放、镜头、玩家操控与隐藏黑底
			Time.timeScale = 1f;
			script_cam.ResetCam();
			script_cha.StartControl();
			base.GetComponent<Renderer>().enabled = false;
			starttime = 0f;
			mytransform.localScale = originscale * 10f;
			mytransform.position = new Vector3(-2f, 1f, 0f);
			base.gameObject.SetActive(false);
			bg_black.gameObject.SetActive(false);
		}
	}
}
