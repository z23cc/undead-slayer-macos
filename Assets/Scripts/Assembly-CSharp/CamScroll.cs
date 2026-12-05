using UnityEngine;

/// <summary>
/// 世界地图/选关界面的正交摄像机控制器，负责拖拽平移、自动聚焦关卡节点及全图缩放动画。
/// </summary>
public class CamScroll : MonoBehaviour
{
	private bool stopmove;

	private bool scrollOn;

	private bool isevent;

	public bool drag;

	private float movedelay;

	private float tempx;

	private float tempy;

	private float prevMposX;

	private float prevMposY;

	private Vector3 currentCampos;

	private Vector3 targetpos;

	private Transform mytransform;

	private Transform target;

	private float current_camsize = 1f;

	private float camsize = 1f;

	private bool camsizechange;

	private int movecamspeed = 7;

	private void Awake()
	{
		mytransform = base.transform;
	}

	/// <summary>
	/// 初始化正交投影矩阵并恢复上次保存的地图摄像机位置。
	/// </summary>
	private void Start()
	{
		base.GetComponent<Camera>().projectionMatrix = Matrix4x4.Ortho(-1.8f, 1.8f, -1.2f, 1.2f, 0.3f, 5f);
		mytransform.position = PlayerPrefsX.GetVector3("uiCampos");
	}

	/// <summary>
	/// 禁止玩家手动拖拽地图。
	/// </summary>
	public void DisableMove()
	{
		stopmove = true;
	}

	/// <summary>
	/// 允许玩家手动拖拽地图。
	/// </summary>
	public void EnableMove()
	{
		stopmove = false;
	}

	/// <summary>
	/// 切换世界地图缩放视图：缩小时居中展示全局，放大时聚焦到指定坐标。
	/// </summary>
	public void Zoom(bool _zoomout, Vector3 _pos)
	{
		drag = false;
		camsizechange = true;
		isevent = false;
		if (_zoomout)
		{
			stopmove = true;
			camsize = 2.3f;
			targetpos = new Vector3(0f, -0.05f, 1f);
			movedelay = 0.6f;
			movecamspeed = 7;
		}
		else
		{
			stopmove = false;
			camsize = 1.2f;
			targetpos = _pos;
			targetpos[0] = Mathf.Clamp(targetpos[0], -1.7f, 1.7f);
			targetpos[1] = Mathf.Clamp(targetpos[1], -2.3f, 2.3f);
			targetpos[2] = 1f;
			movedelay = 0.8f;
			movecamspeed = 3;
		}
	}

	/// <summary>
	/// 平滑移动摄像机至目标关卡节点位置并持久化坐标，可选在到达后自动触发关卡点击事件。
	/// </summary>
	public void MoveTarget(Transform _target, bool _isevent)
	{
		target = _target;
		targetpos = _target.position;
		targetpos[0] = Mathf.Clamp(targetpos[0], -1.7f, 1.7f);
		targetpos[1] = Mathf.Clamp(targetpos[1], -2.3f, 2.3f);
		targetpos[2] = 1f;
		movedelay = 0.6f;
		tempx = 0f;
		tempy = 0f;
		PlayerPrefsX.SetVector3("uiCampos", targetpos);
		isevent = _isevent;
		movecamspeed = 7;
	}

	/// <summary>
	/// 立即取消当前的自动聚焦移动与到达回调。
	/// </summary>
	public void MoveTargetCancel()
	{
		movedelay = 0f;
		isevent = false;
	}

	/// <summary>
	/// 每帧更新摄像机的目标插值移动、触摸/鼠标拖拽平移及正交视野缩放。
	/// </summary>
	private void Update()
	{
		if (movedelay > 0f)
		{
			movedelay -= Time.deltaTime;
			mytransform.position = Vector3.Lerp(mytransform.position, targetpos, Time.deltaTime * (float)movecamspeed);
			currentCampos = mytransform.position;
			scrollOn = false;
			if (isevent && movedelay <= 0f)
			{
				target.GetComponent<Icon_Stage>().IconDown();
			}
		}
		else
		{
			if (stopmove)
			{
				return;
			}
			if (Input.GetMouseButtonDown(0))
			{
				drag = false;
				scrollOn = true;
				prevMposX = Input.mousePosition.x;
				prevMposY = Input.mousePosition.y;
				currentCampos = mytransform.position;
			}
			else if (Input.GetMouseButtonUp(0))
			{
				scrollOn = false;
			}
		}
		if (scrollOn)
		{
			// 以 480x320 为基准分辨率换算拖拽偏移，超过阈值 0.06 判定为有效拖拽
			tempx = 0.006f * (Input.mousePosition.x - prevMposX) * (480f / ScreenAdapter.ViewportWidth);
			tempy = -0.006f * (Input.mousePosition.y - prevMposY) * (320f / ScreenAdapter.ViewportHeight);
			if (Mathf.Abs(tempx) > 0.06f || Mathf.Abs(tempy) > 0.06f)
			{
				drag = true;
			}
			tempx += currentCampos.x;
			tempy += currentCampos.y;
			tempx = Mathf.Clamp(tempx, -1.7f, 1.7f);
			tempy = Mathf.Clamp(tempy, -2.3f, 2.3f);
			mytransform.position = new Vector3(tempx, tempy, 1f);
		}
		if (camsizechange)
		{
			if (current_camsize == camsize)
			{
				camsizechange = false;
			}
			current_camsize = Mathf.MoveTowards(current_camsize, camsize, Time.deltaTime * 3f);
			base.GetComponent<Camera>().projectionMatrix = Matrix4x4.Ortho(-1.5f * current_camsize, 1.5f * current_camsize, 0f - current_camsize, current_camsize, 0.1f, 5f);
		}
	}
}
