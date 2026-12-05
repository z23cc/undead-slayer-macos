using UnityEngine;

/// <summary>
/// 骑乘状态下的武器挥砍 UV 序列帧特效与受击判定控制器（与 <see cref="Ef_swing1"/> 结构一致，但不回调主角 <c>SwingStart</c>）。
/// </summary>
public class Ef_swing1_ride : MonoBehaviour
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

	/// <summary>绑定坐骑/角色根节点刚体与命中粒子脚本，忽略与自身碰撞并初始化为关闭状态。</summary>
	private void Start()
	{
		GameObject ownerObject = base.transform.root.gameObject;
		cha_rigidbody = ownerObject.GetComponent<Rigidbody>();
		script_pthit = pt_hit.GetComponent<Pt_hit>();
		Physics.IgnoreCollision(ownerObject.GetComponent<Collider>(), mycollider);
		starttime = 0f;
		myrenderer.enabled = false;
		mycollider.isTrigger = true;
		mycollider.enabled = false;
		delay = 0f;
		base.gameObject.SetActive(false);
	}

	/// <summary>启动一次骑乘挥砍特效并配置延迟、UV 网格参数、命中帧与推力。</summary>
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

	/// <summary>强制停止骑乘挥砍特效并复位渲染、碰撞及播放进度。</summary>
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

	/// <summary>处理起手延迟、前冲施力，并逐帧更新 UV 序列帧与命中窗口触发器。</summary>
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
