using UnityEngine;

/// <summary>
/// 战斗场景主摄像机控制器。
/// 负责平滑跟随主角或特写目标、按关卡类型限制镜头移动边界、主角靠近左右边缘时自动避让技能/宠物按钮，
/// 以及处理受击震屏、FOV 缩放特写和俯视（Topview）镜头演出。
/// </summary>
public class Cam_Move : MonoBehaviour
{
	private int dx = 1;

	private bool zoom;

	private bool iconmove;

	private int z_speed;

	private float z_time;

	private float zoomdelay;

	private float fov = 30f;

	private float originfov = 30f;

	private Transform cha1;

	private Transform target;

	private Transform mytransform;

	private Vector3 distancetarget;

	private Vector3 chaposition;

	private float boundfactor = 1f;

	private Vector3 hit_shake1 = new Vector3(0.06f, 0f, 0.03f);

	private Vector3 hit_shake2 = new Vector3(0f, 0.03f, 0.02f);

	private float resetcam_delay;

	private bool resetstart;

	private bool fovchange;

	private Camera mycamera;

	public Vector3 limitpos;

	private Icon_Skill script_skillicon;

	private float fovbk_delay;

	private float limit_x = 2.1f;

	private float limit_y_b = -3.3f;

	private float limit_y_f = 0.85f;

	private bool hidestop;

	private short topviewon;

	private float topviewdelay = 3f;

	private short movespeed = 10;

	private void Awake()
	{
		mytransform = base.transform;
		mycamera = base.GetComponent<Camera>();
		cha1 = GameObject.FindWithTag("Player").transform;
		script_skillicon = GameObject.FindWithTag("icon_skill").GetComponent<Icon_Skill>();
		ResetCam();
	}

	/// <summary>
	/// 按关卡玩法初始化相机活动边界（护送/攻城等纵深图收窄 X 轴并大幅延伸前向 Z 轴）。
	/// </summary>
	private void Start()
	{
		int playMode = Crypto.Load_int_key("play_kind");
		// play_kind > 5（6=护送马车，7=攻城战）使用窄长纵深地图边界
		if (playMode > 5)
		{
			limit_x = 0.5f;
			limit_y_b = -1f;
			limit_y_f = 15.5f;
		}
		distancetarget = new Vector3(0f, 1.3f, -1.04f);
	}

	/// <summary>
	/// 触发持续 3 秒的高空俯视演出（前 1.5 秒仰角抬至 80°/FOV 扩至 40°，后 1.5 秒平滑恢复）。
	/// </summary>
	public void Topview()
	{
		distancetarget = new Vector3(0f, 1.3f, -0.1f);
		topviewon = 1;
		topviewdelay = 3f;
		movespeed = 5;
	}

	/// <summary>
	/// 切换镜头注视目标，并在指定延时后自动复位回主角；若 _fov 非零则同步拉近/拉远视野。
	/// </summary>
	public void LookTarget(Transform _target, int _fov, float _delay)
	{
		target = _target;
		if (_delay > 0f)
		{
			resetstart = true;
			resetcam_delay = _delay;
		}
		if (_fov != 0)
		{
			ZoomIn(-1, _fov, _delay);
		}
	}

	public void IconHideStop(bool _hidestop)
	{
		hidestop = _hidestop;
	}

	/// <summary>
	/// 重置镜头目标为主角并恢复默认视野。
	/// </summary>
	public void ResetCam()
	{
		target = cha1;
		fov = originfov;
		fovchange = true;
		resetstart = false;
		zoom = false;
		zoomdelay = 0f;
	}

	public void FovTest(float _tempfov)
	{
		originfov = _tempfov;
		fov = originfov;
		mycamera.fieldOfView = originfov;
	}

	/// <summary>
	/// 驱动镜头复位计时、目标平滑跟随与边界钳制、边缘 UI 自动避让、FOV 缩放回弹以及俯视演出状态机。
	/// </summary>
	private void Update()
	{
		if (resetstart)
		{
			if (resetcam_delay > 0f)
			{
				resetcam_delay -= Time.deltaTime;
			}
			else
			{
				resetcam_delay = 0f;
				resetstart = false;
				ResetCam();
				cha1.GetComponent<Cha_Control>().StartControl();
			}
		}
		chaposition = target.position + distancetarget;
		mytransform.position = Vector3.Lerp(mytransform.position, chaposition, Time.deltaTime * (float)movespeed);
		limitpos = mytransform.position;
		if (topviewon != 1)
		{
			limitpos[2] = Mathf.Clamp(limitpos[2], limit_y_b * boundfactor, limit_y_f * boundfactor);
		}
		// 21:9 等超宽屏下适度收紧水平边界，防止镜头移至尽头时露出战场墙外空边（16:10 / 16:9 保持原始边界）
		float effectiveLimitX = limit_x;
		float activeAspect = ScreenAdapter.Active3DAspect;
		if (activeAspect > 1.85f)
		{
			float excess = activeAspect - 1.85f;
			effectiveLimitX = (limit_x > 1f)
				? Mathf.Max(0.95f, limit_x - excess * 1.6f)
				: Mathf.Max(0.15f, limit_x - excess * 0.5f);
		}
		limitpos[0] = Mathf.Clamp(limitpos[0], (0f - effectiveLimitX) * boundfactor, effectiveLimitX * boundfactor);
		if (topviewon == 2)
		{
			mytransform.position = Vector3.MoveTowards(mytransform.position, limitpos, Time.deltaTime * 3f);
		}
		else
		{
			mytransform.position = limitpos;
		}
		// 主角接近战场左右边缘（|x| > 2.4f）时自动移开同侧技能/宠物按钮，避免遮挡角色
		if (!hidestop)
		{
			if (chaposition[0] > 2.4f)
			{
				if (!iconmove)
				{
					iconmove = true;
					script_skillicon.SkillIcon_Move(true);
				}
			}
			else if (chaposition[0] < -2.4f)
			{
				if (!iconmove)
				{
					iconmove = true;
					script_skillicon.PetIcon_Move(true);
				}
			}
			else if (iconmove)
			{
				iconmove = false;
				script_skillicon.SkillIcon_Move(false);
				script_skillicon.PetIcon_Move(false);
			}
		}
		if (fovchange)
		{
			// 随 FOV 缩放动态调节相机边界系数，防止特写拉近或拉远时画面露白
			boundfactor = 0.8f + 0.2f * originfov / mycamera.fieldOfView;
			if (zoom)
			{
				// z_speed == -1 表示立即切换 FOV，否则按速率线性插值
				if (z_speed == -1)
				{
					mycamera.fieldOfView = fov;
				}
				else
				{
					mycamera.fieldOfView = Mathf.Lerp(mycamera.fieldOfView, fov, Time.deltaTime * (float)z_speed);
				}
				if (zoomdelay < z_time)
				{
					zoomdelay += Time.deltaTime;
				}
				else
				{
					zoom = false;
					zoomdelay = 0f;
					fovbk_delay = 0f;
				}
			}
			else if (fovbk_delay < 2f)
			{
				fovbk_delay += Time.deltaTime;
				mycamera.fieldOfView = Mathf.Lerp(mycamera.fieldOfView, originfov, Time.deltaTime * 3f);
			}
			else
			{
				fovbk_delay = 0f;
				fovchange = false;
				mycamera.fieldOfView = originfov;
			}
		}
		if (topviewon <= 0)
		{
			return;
		}
		topviewdelay -= Time.deltaTime;
		// topviewon 状态机：1=抬升至 80° 俯视并放大 FOV，2=回落至默认 50° 视角与初始 FOV
		if (topviewon == 1)
		{
			mytransform.rotation = Quaternion.Lerp(mytransform.rotation, Quaternion.Euler(80f, 0f, 0f), Time.deltaTime * 5f);
			mycamera.fieldOfView = Mathf.Lerp(mycamera.fieldOfView, 40f, Time.deltaTime * 3f);
			if (topviewdelay < 1.5f)
			{
				distancetarget = new Vector3(0f, 1.3f, -1.04f);
				topviewon = 2;
				movespeed = 5;
			}
		}
		else if (topviewon == 2)
		{
			mytransform.rotation = Quaternion.Lerp(mytransform.rotation, Quaternion.Euler(50f, 0f, 0f), Time.deltaTime * 5f);
			mycamera.fieldOfView = Mathf.Lerp(mycamera.fieldOfView, originfov, Time.deltaTime * 3f);
			if (topviewdelay < 0f)
			{
				topviewon = 0;
				mytransform.rotation = Quaternion.Euler(50f, 0f, 0f);
				movespeed = 10;
			}
		}
	}

	/// <summary>
	/// 触发相机 FOV 缩放并在 _delay 秒后平滑恢复原视野。
	/// </summary>
	public void ZoomIn(int _zoomspeed, int _fov, float _delay)
	{
		zoom = true;
		z_speed = _zoomspeed;
		fov = _fov;
		z_time = _delay;
		fovchange = true;
	}

	/// <summary>
	/// 常规攻击/受击时的左右交替微震屏效果。
	/// </summary>
	public void Hitcam()
	{
		dx = -dx;
		mytransform.position += hit_shake1 * dx;
	}

	/// <summary>
	/// 重击/技能命中时按系数叠加的纵向微震屏效果。
	/// </summary>
	public void Hitcam2(float _factor)
	{
		mytransform.position += hit_shake2 * _factor;
	}
}
