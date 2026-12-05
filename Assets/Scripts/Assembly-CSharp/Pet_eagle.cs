using UnityEngine;

/// <summary>
/// 战宠飞鹰行为控制器：负责战斗中在主角周围随机盘旋、技能释放时的伴随跟随，
/// 以及触发被动时自动飞向掉落物并将其衔回交付给主角。
/// </summary>
public class Pet_eagle : MonoBehaviour
{
	private Transform cha1;

	private Vector3 rndPos;

	private float skilldelay = 2f;

	private int currentmotion;

	private bool skillon;

	private Vector3 directionVector;

	private Vector3 tochaV;

	private Transform finditem;

	private int itembehaviour;

	private Quaternion rotate;

	private Transform mytransform;

	private Vector3 edgepos;

	private bool anispeedchange;

	private float flyspeed = 0.5f;

	private float finishdelay = -3f;

	private float getitem_delay;

	private Animation myanimation;

	/// <summary>缓存自身变换、动画组件以及主角 Transform。</summary>
	private void Awake()
	{
		mytransform = base.transform;
		myanimation = base.GetComponent<Animation>();
		cha1 = GameObject.FindWithTag("Player").transform;
	}

	/// <summary>激活飞鹰时在主角周围随机象限生成初始偏移位置，并启动定时朝向与盘旋点刷新。</summary>
	public void OnEnable()
	{
		InvokeRepeating("LoadDir", 0.1f, 0.1f);
		InvokeRepeating("SetRndPosition", 0.1f, 2f);
		// 随机生成 -1 或 +1，使飞鹰从主角左/右、前/后四个象限之一切入
		float spawnSignX = 2 * Random.Range(0, 2) - 1;
		float spawnSignZ = 2 * Random.Range(0, 2) - 1;
		finishdelay = 0f;
		edgepos = new Vector3(spawnSignX * 0.6f, 0.3f, spawnSignZ * 0.5f);
		mytransform.position = cha1.position + edgepos;
		flyspeed = 0.5f;
		myanimation.CrossFade("fly_flap");
	}

	/// <summary>初始化滑翔与扇翅动画层级及默认播放速度，并重置离场计时器。</summary>
	private void Start()
	{
		myanimation["fly_glide"].layer = 1;
		myanimation["fly_flap"].layer = 1;
		myanimation["fly_glide"].speed = 0.4f;
		myanimation["fly_flap"].speed = 0.4f;
		finishdelay = -3f;
	}

	/// <summary>由 InvokeRepeating 定时调用：计算飞鹰指向主角周边随机偏移点的水平朝向。</summary>
	public void LoadDir()
	{
		rndPos = cha1.position + edgepos;
		directionVector = rndPos - mytransform.position;
		directionVector[1] = 0f;
		if (directionVector != Vector3.zero)
		{
			rotate = Quaternion.LookRotation(directionVector);
		}
	}

	/// <summary>由 InvokeRepeating 定时调用：更新主角上方的盘旋偏移点，并以 70% 概率扇翅、30% 概率滑翔（技能期间强制扇翅）。</summary>
	public void SetRndPosition()
	{
		edgepos = Random.insideUnitSphere * 0.1f;
		edgepos[1] = 0.3f;
		currentmotion = Random.Range(0, 10);
		if (currentmotion < 7 || skillon)
		{
			myanimation.CrossFade("fly_flap");
		}
		else
		{
			myanimation.CrossFade("fly_glide");
		}
	}

	/// <summary>开启飞鹰技能伴随模式，准备贴近主角上方并加快扇翅频率。</summary>
	public void SkillOn()
	{
		skillon = true;
		anispeedchange = true;
	}

	/// <summary>关闭飞鹰技能伴随模式，标记恢复常规扇翅速度。</summary>
	public void SkillOff()
	{
		skillon = false;
		anispeedchange = true;
	}

	/// <summary>在空闲且未释放技能时接收掉落物拾取指令，暂停盘旋并进入飞向掉落物阶段。</summary>
	public void GetItem(Transform _finditem)
	{
		if (itembehaviour == 0 && !skillon)
		{
			finishdelay = 5.5f;
			finditem = _finditem;
			itembehaviour = 1;
			directionVector = finditem.position - mytransform.position;
			directionVector[1] = 0f;
			CancelInvoke("LoadDir");
			CancelInvoke("SetRndPosition");
		}
	}

	/// <summary>每帧更新飞鹰状态机：技能贴身跟随、自动拾取两阶段流程或常规盘旋超时离场。</summary>
	private void Update()
	{
		// 状态 1：技能释放中，前 2 秒平滑靠拢主角头顶，之后锁定跟随并加速扇翅
		if (skillon)
		{
			if (skilldelay > 0f)
			{
				mytransform.position = Vector3.Lerp(mytransform.position, cha1.position + Vector3.up * 0.3f, Time.deltaTime * 6f);
				skilldelay -= Time.deltaTime;
				tochaV = cha1.position - mytransform.position;
				tochaV[1] = 0f;
				if (tochaV != Vector3.zero)
				{
					mytransform.rotation = Quaternion.LookRotation(tochaV);
				}
			}
			else
			{
				mytransform.position = cha1.position + Vector3.up * 0.3f;
				mytransform.rotation = Quaternion.Lerp(mytransform.rotation, cha1.rotation, Time.deltaTime * 3f);
				if (anispeedchange)
				{
					myanimation["fly_flap"].speed = 0.7f;
					anispeedchange = false;
				}
			}
			return;
		}
		// 状态 2a（itembehaviour == 1）：飞向目标掉落物，2.2 秒起牵引物品，2.5 秒切入衔回阶段
		if (itembehaviour == 1)
		{
			if (finditem.gameObject.activeSelf)
			{
				myanimation.CrossFade("fly_flap");
				getitem_delay += Time.deltaTime;
				if (getitem_delay > 2.5f)
				{
					getitem_delay = 0f;
					itembehaviour = 2;
				}
				else if (getitem_delay > 2.2f)
				{
					finditem.position = Vector3.MoveTowards(finditem.position, mytransform.position, Time.deltaTime);
				}
				mytransform.position = Vector3.Lerp(mytransform.position, finditem.position, Time.deltaTime * 2f);
				if (directionVector != Vector3.zero)
				{
					mytransform.rotation = Quaternion.LookRotation(directionVector);
				}
			}
			else
			{
				itembehaviour = 0;
			}
			return;
		}
		// 状态 2b（itembehaviour == 2）：衔起掉落物飞返主角，1 秒后松口抛向主角并向前掠过，2 秒后结束拾取
		if (itembehaviour == 2)
		{
			if (finditem.gameObject.activeSelf)
			{
				getitem_delay += Time.deltaTime;
				if (getitem_delay > 2f)
				{
					itembehaviour = 0;
					getitem_delay = 0f;
					return;
				}
				if (getitem_delay > 1f)
				{
					finditem.position = Vector3.MoveTowards(finditem.position, cha1.position, Time.deltaTime * 1.2f);
					mytransform.position += mytransform.forward * Time.deltaTime * 0.8f;
					return;
				}
				directionVector = cha1.position - mytransform.position;
				directionVector[1] = 0f;
				if (directionVector != Vector3.zero)
				{
					mytransform.rotation = Quaternion.Lerp(mytransform.rotation, Quaternion.LookRotation(directionVector), Time.deltaTime * 3f);
				}
				mytransform.position = Vector3.Lerp(mytransform.position, cha1.position + Vector3.up * 0.3f, Time.deltaTime * 2f);
				finditem.position = mytransform.position - Vector3.up * 0.1f;
			}
			else
			{
				itembehaviour = 0;
			}
			return;
		}
		// 状态 3：常规盘旋；超过 8 秒后加速直线飞离，超过 9.5 秒失活并移至场外待机坐标
		finishdelay += Time.deltaTime;
		if (finishdelay > 8f)
		{
			flyspeed = 1f;
			CancelInvoke("LoadDir");
			CancelInvoke("SetRndPosition");
			if (finishdelay > 9.5f)
			{
				base.gameObject.SetActive(false);
				mytransform.position = Vector3.one * 8f;
			}
		}
		if (anispeedchange)
		{
			myanimation["fly_flap"].speed = 0.4f;
			anispeedchange = false;
		}
		skilldelay = 2f;
		mytransform.rotation = Quaternion.Lerp(mytransform.rotation, rotate, Time.deltaTime * 1.6f);
		mytransform.position += mytransform.forward * Time.deltaTime * flyspeed;
	}
}
