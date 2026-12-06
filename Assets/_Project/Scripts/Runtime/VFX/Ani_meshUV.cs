using UnityEngine;

/// <summary>
/// 基于 5×5 序列帧贴图（UV 网格动画）的 2D 友军群演/攻城小兵行为与状态机组件，
/// 负责前进、遇敌触发攻击（含命中帧切换攻击层）、受击死亡及面片 UV 更新。
/// </summary>
public class Ani_meshUV : MonoBehaviour, IDamageable
{
	private Mesh thismesh;

	private Vector2[] tempUV = new Vector2[4];

	private int uvAnimationTileX = 5;

	private int uvAnimationTileY = 5;

	private int framesPerSecond = 20;

	private int index;

	private int oldindex = -1;

	private int impact = 18;

	private float starttime;

	private int length = 14;

	private bool loop = true;

	private bool dead;

	private bool attack;

	private bool damaged;

	private bool visible;

	private bool loopattack;

	private Vector2 size;

	private Vector2 offset;

	private float uIndex;

	private int vIndex;

	private int startframe;

	private Transform mytransform;

	private Renderer myrenderer;

	private Material mymaterial;

	private Collider mycollider;

	/// <summary>
	/// 缓存网格、渲染器、碰撞体与 Transform，并计算 5×5 图集中单帧 UV 尺寸。
	/// </summary>
	private void Awake()
	{
		thismesh = GetComponent<MeshFilter>().mesh;
		starttime = 0f;
		mytransform = base.transform;
		mycollider = base.GetComponent<Collider>();
		myrenderer = base.GetComponent<Renderer>();
		size = new Vector2(1f / (float)uvAnimationTileX, 1f / (float)uvAnimationTileY);
	}

	/// <summary>
	/// 受击回调：切换为 22~24 帧受击倒地动画并打断当前攻击状态。
	/// </summary>
	public void Damaged(Vector3 _hitdir)
	{
		if (!damaged)
		{
			index = 0;
			starttime = 0f;
			// 第 22~24 帧：受击/死亡序列
			startframe = 22;
			length = 3;
			loop = false;
			damaged = true;
			attack = false;
			framesPerSecond = 10;
		}
	}

	/// <summary>
	/// 触发器碰到敌方单位层（Layer 8: unit）时切换为 14~22 帧攻击动画并暂时关闭碰撞体。
	/// </summary>
	private void OnTriggerEnter(Collider other)
	{
		if (!damaged && !attack && other.gameObject.layer == 8)
		{
			index = 0;
			starttime = 0f;
			// 第 14~22 帧：攻击序列（第 18 帧为命中判定帧）
			startframe = 14;
			length = 9;
			loop = false;
			attack = true;
			framesPerSecond = 12;
			mycollider.enabled = false;
		}
	}

	/// <summary>
	/// 攻击冷却结束延迟回调（通过 Invoke 触发），重新启用碰撞体。
	/// </summary>
	public void ColliderOn()
	{
		mycollider.enabled = true;
	}

	/// <summary>
	/// 驱动前进位移、5×5 序列帧状态流转、命中帧碰撞层切换及可见时的网格 UV 刷新。
	/// </summary>
	private void Update()
	{
		if (dead)
		{
			return;
		}
		visible = myrenderer.isVisible;
		if (!attack && !damaged)
		{
			// 沿 +Z 推进至前线阈值 9.4f，到达后自动进入攻击状态
			if (mytransform.position.z < 9.4f)
			{
				mytransform.position += Vector3.forward * Time.deltaTime * 0.2f;
			}
			else if (!loopattack)
			{
				startframe = 14;
				length = 9;
				loop = false;
				attack = true;
				framesPerSecond = 12;
			}
			if (!visible)
			{
				return;
			}
		}
		starttime += Time.deltaTime;
		index = (int)(starttime * (float)framesPerSecond);
		if (loop)
		{
			index = index % length + startframe;
		}
		else
		{
			index += startframe;
		}
		// 将线性帧序号映射为左上角起始的 5×5 UV 行列索引
		uIndex = index % uvAnimationTileX;
		vIndex = uvAnimationTileY - 1 - index / uvAnimationTileX;
		if (index == oldindex)
		{
			return;
		}
		if (index >= startframe + length)
		{
			if (attack)
			{
				// 攻击动画播完：恢复 0~13 帧移动循环，切回 Layer 15 (ally_behit_collider)，0.5 秒后重开碰撞体
				index = 0;
				starttime = 0f;
				startframe = 0;
				oldindex = -1;
				length = 14;
				loop = true;
				attack = false;
				framesPerSecond = 20;
				base.gameObject.layer = 15;
				Invoke("ColliderOn", 0.5f);
			}
			else if (damaged)
			{
				// 死亡动画停在末帧并在 2 秒后销毁对象
				index = startframe + length - 1;
				dead = true;
				Object.Destroy(base.gameObject, 2f);
			}
			mycollider.enabled = false;
			uIndex = index % uvAnimationTileX;
			vIndex = uvAnimationTileY - 1 - index / uvAnimationTileX;
		}
		if (index == impact)
		{
			// 到达命中帧（第 18 帧）：开启碰撞并切换至 Layer 27 (crowdattack) 产生伤害判定
			mycollider.enabled = true;
			base.gameObject.layer = 27;
		}
		if (visible)
		{
			offset = Vector2.right * uIndex * size.x + Vector2.up * vIndex * size.y;
			tempUV[2] = offset + Vector2.up * size.y;
			tempUV[3] = offset + Vector2.up * size.y + Vector2.right * size.x;
			tempUV[0] = offset;
			tempUV[1] = offset + Vector2.right * size.x;
			thismesh.uv = tempUV;
		}
		oldindex = index;
	}
}
