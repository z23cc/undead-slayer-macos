using UnityEngine;

/// <summary>
/// 世界地图/选关界面的宽屏正交摄像机控制器，负责拖拽平移、自动聚焦关卡节点、全图缩放动画与宽屏无黑边适配。
/// </summary>
public class CamScroll : MonoBehaviour
{
	/// <summary>世界地图底图网格（Plane01_10 × scale 23）的安全半宽/半高边界（实测 ±3.579）。</summary>
	private const float MapHalfExtent = 3.55f;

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

	private Camera myCam;

	private float current_camsize = 1.2f;

	private float camsize = 1.2f;

	private bool camsizechange;

	private int movecamspeed = 7;

	private float lastAspect = -1f;

	private void Awake()
	{
		mytransform = base.transform;
		myCam = base.GetComponent<Camera>();
	}

	/// <summary>
	/// 按当前有效宽屏比例初始化正交投影矩阵，并恢复且安全钳制上次保存的地图摄像机位置。
	/// </summary>
	private void Start()
	{
		current_camsize = 1.2f;
		camsize = 1.2f;
		ApplyMapProjection();
		mytransform.position = ClampMapPosition(PlayerPrefsX.GetVector3("uiCampos"));
	}

	private float GetEffectiveAspect()
	{
		return Mathf.Max(ScreenAdapter.ReferenceAspect, ScreenAdapter.Active3DAspect);
	}

	private float GetEffectiveHalfHeight()
	{
		float aspect = GetEffectiveAspect();
		return Mathf.Min(current_camsize, MapHalfExtent / aspect);
	}

	private void ApplyMapProjection()
	{
		if (myCam == null)
		{
			myCam = base.GetComponent<Camera>();
		}
		if (myCam == null)
		{
			return;
		}
		float aspect = GetEffectiveAspect();
		lastAspect = aspect;
		float halfH = GetEffectiveHalfHeight();
		float halfW = halfH * aspect;
		myCam.projectionMatrix = Matrix4x4.Ortho(0f - halfW, halfW, 0f - halfH, halfH, 0.1f, 5f);
	}

	private Vector3 ClampMapPosition(Vector3 pos)
	{
		float aspect = GetEffectiveAspect();
		float halfH = GetEffectiveHalfHeight();
		float halfW = halfH * aspect;
		float maxX = Mathf.Min(1.7f, Mathf.Max(0f, MapHalfExtent - halfW));
		float maxY = Mathf.Min(2.3f, Mathf.Max(0f, MapHalfExtent - halfH));
		pos.x = Mathf.Clamp(pos.x, 0f - maxX, maxX);
		pos.y = Mathf.Clamp(pos.y, 0f - maxY, maxY);
		pos.z = 1f;
		return pos;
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
			targetpos = ClampMapPosition(_pos);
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
		targetpos = ClampMapPosition(_target.position);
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
	/// 每帧更新摄像机的宽屏投影、目标插值移动、触摸/鼠标拖拽平移及正交视野缩放。
	/// </summary>
	private void Update()
	{
		float aspect = GetEffectiveAspect();
		if (!Mathf.Approximately(lastAspect, aspect))
		{
			ApplyMapProjection();
			mytransform.position = ClampMapPosition(mytransform.position);
		}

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
				if (camsizechange)
				{
					UpdateZoomProjection();
				}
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
			mytransform.position = ClampMapPosition(new Vector3(tempx, tempy, 1f));
		}
		if (camsizechange)
		{
			UpdateZoomProjection();
		}
	}

	private void UpdateZoomProjection()
	{
		if (Mathf.Approximately(current_camsize, camsize))
		{
			camsizechange = false;
		}
		current_camsize = Mathf.MoveTowards(current_camsize, camsize, Time.deltaTime * 3f);
		ApplyMapProjection();
		mytransform.position = ClampMapPosition(mytransform.position);
	}
}
