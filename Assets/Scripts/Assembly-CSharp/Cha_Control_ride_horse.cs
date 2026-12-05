using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 骑乘奖励关（马战）战马控制器，负责入场/终点过场演出、触屏拖拽转向、上滑或双击跳跃及动作状态同步。
/// </summary>
public class Cha_Control_ride_horse : MonoBehaviour
{
	public GameObject map;

	private Transform mytransform;

	private Vector3 pickPoint;

	private Vector3 prevPoint;

	private float startdelay;

	private bool isintro = true;

	private float dubbleclick;

	private float movespeed;

	private float action_delay;

	private bool finish;

	private short changeScene;

	public AudioClip run;

	public AudioClip behit;

	public AudioClip jump;

	public Transform pt_stepfog;

	private short monmovestat;

	private Vector2 dragStartpos = Vector2.zero;

	private float dragSumposY;

	private float dragdistanceY;

	private bool keydown;

	private RaycastHit casthit;

	private Vector3 rightlean = new Vector3(1f, 0f, 2f);

	private Vector3 leftlean = new Vector3(-1f, 0f, 2f);

	public Texture[] tex_stepfog = new Texture[5];

	public Transform cha1;

	private Cha_Control_ride_cha script_cha;

	private Animation myanimation;

	private AudioSource myaudio;

	private Rigidbody myrigidbody;

	private Collider mapCollider;

	private Camera mainCam;

	public bool IsGamepadControllable
	{
		get { return !isintro && !finish && SceneManager.GetActiveScene().name == "Stage_ride"; }
	}

	private void OnEnable()
	{
		VirtualGamepad.RegisterHorse(this);
	}

	private void OnDisable()
	{
		VirtualGamepad.UnregisterHorse(this);
	}

	/// <summary>保持战马跨场景存活以衔接结算场景演出，并缓存常用组件引用。</summary>
	private void Awake()
	{
		Object.DontDestroyOnLoad(base.gameObject);
		mytransform = base.transform;
		myanimation = base.GetComponent<Animation>();
		myaudio = base.GetComponent<AudioSource>();
		myrigidbody = base.GetComponent<Rigidbody>();
	}

	/// <summary>绑定骑手组件、初始化战马动画层级，并按当前地形类型切换马蹄扬尘贴图。</summary>
	private void Start()
	{
		script_cha = cha1.GetComponent<Cha_Control_ride_cha>();
		mapCollider = (map != null) ? map.GetComponent<Collider>() : null;
		mainCam = Camera.main;
		mytransform.position = new Vector3(0f, 0f, -0.5f);
		myanimation["horse_run"].speed = 0.7f;
		myanimation["horse_jump"].speed = 0.34f;
		myanimation["horse_cry"].speed = 0.5f;
		myanimation["horse_jump"].layer = 1;
		myanimation["horse_cry"].layer = 2;
		myanimation.Play("horse_run");
		int stageKind = Crypto.Load_int_key("cur_stage_kind");
		pt_stepfog.GetComponent<Renderer>().sharedMaterial.mainTexture = tex_stepfog[stageKind - 1];
	}

	/// <summary>骑乘到达终点时进入过场冲线状态并通知骑手结束战斗。</summary>
	public void RidingFinish()
	{
		myaudio.clip = run;
		myaudio.Play();
		isintro = true;
		startdelay = 0f;
		finish = true;
		script_cha.Finish();
	}

	/// <summary>受撞击时向后施加冲击力并播放战马受惊嘶鸣动画。</summary>
	public void FallDown()
	{
		if (!finish)
		{
			myrigidbody.AddForce(Vector3.forward * -130f);
			myanimation.Play("horse_cry");
		}
	}

	/// <summary>播放跳跃音效与战马跳跃动画。</summary>
	public void HorseJump()
	{
		myaudio.clip = jump;
		myaudio.Play();
		myanimation.Play("horse_jump");
	}

	/// <summary>驱动入场/冲线结算过场、触屏射线寻路、上滑与双击跳跃，以及战马状态机（monmovestat）。</summary>
	private void Update()
	{
		if (isintro)
		{
			if (finish)
			{
				// 结算切场状态机：0=向前冲线并切 Result_ride，1=结算场景复位勒马嘶鸣，2=演出完成
				if (changeScene != 2)
				{
					if (changeScene == 1)
					{
						mytransform.position = Vector3.zero;
						myanimation.Play("horse_stand");
						myaudio.Stop();
						myanimation.Stop();
						myanimation["horse_cry"].speed = 0.25f;
						myanimation.Play("horse_cry");
						if (behit != null)
						{
							myaudio.PlayOneShot(behit);
						}
						AnimationState standAnimState = myanimation.PlayQueued("horse_stand");
						standAnimState.layer = 2;
						standAnimState.speed = 0.1f;
						changeScene = 2;
					}
					else if (changeScene == 0)
					{
						if (mytransform.position.z > 2f)
						{
							script_cha.CrynStop();
							Object.Destroy(pt_stepfog.gameObject);
							SceneManager.LoadScene("Result_ride");
							changeScene = 1;
						}
						else
						{
							mytransform.position += Vector3.forward * Time.deltaTime;
							mytransform.rotation = Quaternion.Lerp(mytransform.rotation, Quaternion.LookRotation(Vector3.forward), Time.deltaTime * 5f);
						}
					}
				}
			}
			else if (startdelay > 1f)
			{
				isintro = false;
			}
			else if (mytransform.position.z < 0f)
			{
				mytransform.position += Vector3.forward * 0.4f * Time.deltaTime;
			}
			startdelay += Time.deltaTime;
			return;
		}
		// 超出赛道可控边界时平滑拉回原点
		if (Mathf.Abs(mytransform.position.x) > 0.7f || mytransform.position.z > 1f || mytransform.position.z < -0.4f)
		{
			mytransform.position = Vector3.Lerp(mytransform.position, Vector3.zero, Time.deltaTime * 1f);
			pickPoint = Vector3.zero;
		}
		else if (VirtualGamepad.GamepadModeEnabled)
		{
			if (VirtualGamepad.ConsumeJump() && monmovestat == 1)
			{
				HorseJump();
			}
			Vector2 joy = VirtualGamepad.MoveVector;
			if (joy.sqrMagnitude > 0.01f)
			{
				Vector3 pos = mytransform.position;
				pos.x = Mathf.Clamp(pos.x + joy.x * 0.62f * Time.deltaTime, -0.66f, 0.66f);
				pos.z = Mathf.Clamp(pos.z + joy.y * 0.55f * Time.deltaTime, -0.36f, 0.92f);
				mytransform.position = pos;
				pickPoint = pos;
				movespeed = 0f;
				myanimation.CrossFade("horse_run");
				if (joy.x > 0.12f)
				{
					mytransform.rotation = Quaternion.Lerp(mytransform.rotation, Quaternion.LookRotation(rightlean), Time.deltaTime * 4f);
				}
				else if (joy.x < -0.12f)
				{
					mytransform.rotation = Quaternion.Lerp(mytransform.rotation, Quaternion.LookRotation(leftlean), Time.deltaTime * 4f);
				}
				else
				{
					mytransform.rotation = Quaternion.Lerp(mytransform.rotation, Quaternion.LookRotation(Vector3.forward), Time.deltaTime * 4f);
				}
			}
			else
			{
				pickPoint = mytransform.position;
				movespeed = 0f;
				mytransform.rotation = Quaternion.Lerp(mytransform.rotation, Quaternion.LookRotation(Vector3.forward), Time.deltaTime * 4f);
			}
		}
		else if (Input.anyKeyDown)
		{
			dragStartpos = Input.mousePosition;
		}
		else if (Input.anyKey)
		{
			keydown = true;
			dragdistanceY = (Input.mousePosition.y - dragStartpos.y) * Time.deltaTime;
			// 累计向上滑动量，用于判定上滑跳跃手势
			if ((double)dragdistanceY > 0.001 * (double)Screen.height)
			{
				dragSumposY += dragdistanceY;
			}
			else
			{
				dragSumposY = 0f;
			}
			dragStartpos = Input.mousePosition;
			if (mainCam == null)
			{
				mainCam = Camera.main;
			}
			Ray inputRay = mainCam.ScreenPointToRay(Input.mousePosition);
			// 仅在正常奔跑状态（monmovestat == 1）下响应上滑或短距离双击跳跃
			if (dragSumposY > 0.003f * (float)Screen.height && monmovestat == 1)
			{
				HorseJump();
				dragSumposY = 0f;
			}
			else if (dubbleclick < 0.25f && monmovestat == 1)
			{
				float doubleTapDistance = Vector3.Distance(Input.mousePosition, prevPoint);
				if (doubleTapDistance < 50f)
				{
					HorseJump();
				}
			}
			if (mapCollider != null && mapCollider.Raycast(inputRay, out casthit, 4f))
			{
				pickPoint = casthit.point;
				myanimation.CrossFade("horse_run");
			}
			movespeed = 0.5f;
			if (pickPoint.x - mytransform.position.x > 0.01f)
			{
				mytransform.rotation = Quaternion.Lerp(mytransform.rotation, Quaternion.LookRotation(rightlean), Time.deltaTime * 3f);
			}
			else if (pickPoint.x - mytransform.position.x < -0.01f)
			{
				mytransform.rotation = Quaternion.Lerp(mytransform.rotation, Quaternion.LookRotation(leftlean), Time.deltaTime * 3f);
			}
			else
			{
				mytransform.rotation = Quaternion.Lerp(mytransform.rotation, Quaternion.LookRotation(Vector3.forward), Time.deltaTime * 3f);
			}
		}
		else if (keydown)
		{
			dubbleclick = 0f;
			prevPoint = Input.mousePosition;
			keydown = false;
		}
		else
		{
			dubbleclick += 2f * Time.deltaTime;
			dragSumposY = 0f;
			if (movespeed > 0f)
			{
				movespeed -= Time.deltaTime;
			}
			else
			{
				movespeed = 0f;
			}
			mytransform.rotation = Quaternion.Lerp(mytransform.rotation, Quaternion.LookRotation(Vector3.forward), Time.deltaTime * 3f);
		}
		mytransform.position = Vector3.MoveTowards(mytransform.position, pickPoint, Time.deltaTime * movespeed);
		// 同步动作状态机：1=奔跑，2=跳跃，3=受击嘶鸣，4=动作硬直
		if (myanimation.IsPlaying("horse_cry"))
		{
			if (monmovestat != 3)
			{
				if (behit != null)
				{
					myaudio.PlayOneShot(behit);
				}
				monmovestat = 3;
			}
		}
		else if (action_delay > 0f)
		{
			action_delay -= Time.deltaTime;
			monmovestat = 4;
		}
		else if (myanimation.IsPlaying("horse_jump"))
		{
			monmovestat = 2;
		}
		else if (myanimation.IsPlaying("horse_run") && monmovestat != 1)
		{
			myaudio.clip = run;
			myaudio.Play();
			monmovestat = 1;
		}
	}
}
