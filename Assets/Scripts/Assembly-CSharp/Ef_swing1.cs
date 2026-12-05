using UnityEngine;

/// <summary>
/// 主角武器挥砍 UV 序列帧特效与受击判定盒控制器，支持按武器元素词条概率切换攻击物理层并在命中帧触发火花粒子。
/// </summary>
public class Ef_swing1 : MonoBehaviour
{
	private int uvAnimationTileX;

	private int uvAnimationTileY;

	private int framesPerSecond = 20;

	private int index;

	private int oldindex = -1;

	private float starttime;

	private int lastframe;

	private bool efon;

	private float delay;

	private int impactframe = 1;

	private Rigidbody cha_rigidbody;

	public Transform pt_hit;

	private Cha_Control script_cha;

	private Vector2 size;

	private Vector2 offset;

	private float uIndex;

	private int vIndex;

	private Pt_hit script_pthit;

	private short layerindex;

	private bool layerchange;

	private bool pton;

	private short rndefamount;

	private int addforce;

	private Renderer myrenderer;

	private Collider mycollider;

	private void Awake()
	{
		myrenderer = base.GetComponent<Renderer>();
		mycollider = base.GetComponent<Collider>();
	}

	/// <summary>绑定根节点角色刚体与控制器，忽略与角色自身碰撞并初始化隐藏状态。</summary>
	private void Start()
	{
		GameObject ownerObject = base.transform.root.gameObject;
		cha_rigidbody = ownerObject.GetComponent<Rigidbody>();
		script_pthit = pt_hit.GetComponent<Pt_hit>();
		script_cha = ownerObject.GetComponent<Cha_Control>();
		Physics.IgnoreCollision(ownerObject.GetComponent<Collider>(), mycollider);
		starttime = 0f;
		myrenderer.enabled = false;
		mycollider.isTrigger = true;
		mycollider.enabled = false;
		delay = 0f;
		base.gameObject.SetActive(false);
	}

	/// <summary>启动一次挥砍特效：配置延迟、UV 网格行列、帧率、命中帧与前冲推力，并按概率切换到元素攻击层。</summary>
	public void SwingOn(float _delay, int cnt_x, int cnt_y, int uvspeed, int impact, int _addforce)
	{
		base.gameObject.layer = 20; // 默认普通攻击判定层
		base.gameObject.SetActive(true);
		delay = _delay;
		efon = true;
		uvAnimationTileX = cnt_x;
		uvAnimationTileY = cnt_y;
		lastframe = uvAnimationTileX * uvAnimationTileY;
		framesPerSecond = uvspeed;
		impactframe = impact;
		addforce = _addforce;
		size = new Vector2(1f / (float)uvAnimationTileX, 1f / (float)uvAnimationTileY);
		if (layerchange)
		{
			int procRoll = Random.Range(0, 100);
			if (procRoll < rndefamount)
			{
				base.gameObject.layer = layerindex;
			}
		}
	}

	/// <summary>强制中止挥砍特效并重置渲染、碰撞与帧计数状态。</summary>
	public void SwingOff()
	{
		efon = false;
		base.gameObject.SetActive(false);
		myrenderer.enabled = false;
		mycollider.enabled = false;
		pton = false;
		oldindex = -1;
		index = 0;
		starttime = 0f;
	}

	/// <summary>配置武器附加元素属性的触发概率与对应攻击物理层（0=无，1=火30，2=冰31，3=雷18，4=暗19）。</summary>
	public void RndEfOn(int _index, int _amount)
	{
		rndefamount = (short)_amount;
		// 将武器属性档位映射为百分比触发概率（2->5%，3->10%，4->20%）
		switch (_amount)
		{
		case 2:
			rndefamount = 5;
			break;
		case 3:
			rndefamount = 10;
			break;
		case 4:
			rndefamount = 20;
			break;
		}
		layerchange = true;
		switch (_index)
		{
		case 0:
			layerindex = 20;
			layerchange = false;
			break;
		case 1:
			layerindex = 30;
			break;
		case 2:
			layerindex = 31;
			break;
		case 3:
			layerindex = 18;
			break;
		case 4:
			layerindex = 19;
			break;
		}
	}

	/// <summary>处理起手延迟、前冲施力，并逐帧推进 UV 序列帧与命中窗口碰撞体开关。</summary>
	private void Update()
	{
		if (efon)
		{
			if (delay > 0f)
			{
				delay -= Time.deltaTime;
			}
			else
			{
				if (addforce > 0)
				{
					cha_rigidbody.AddForce(base.transform.root.forward * addforce);
				}
				myrenderer.enabled = true;
				starttime = 0f;
				efon = false;
				script_cha.SwingStart();
			}
		}
		if (!myrenderer.enabled)
		{
			return;
		}
		starttime += Time.deltaTime;
		index = (int)(starttime * (float)framesPerSecond);
		uIndex = index % uvAnimationTileX;
		vIndex = index / uvAnimationTileX;
		if (index == oldindex)
		{
			return;
		}
		if (index >= lastframe)
		{
			myrenderer.enabled = false;
			base.gameObject.SetActive(false);
			mycollider.enabled = false;
			pton = false;
			oldindex = -1;
		}
		else if (index == impactframe || index == impactframe + 1)
		{
			mycollider.enabled = true;
			if (!pton)
			{
				script_pthit.ParticleOn();
				pton = true;
			}
		}
		else
		{
			mycollider.enabled = false;
		}
		offset = Vector2.right * uIndex * size.x + Vector2.up * (1f - size.y - (float)vIndex * size.y);
		myrenderer.material.mainTextureOffset = offset;
		myrenderer.material.mainTextureScale = size;
		oldindex = index;
	}
}
