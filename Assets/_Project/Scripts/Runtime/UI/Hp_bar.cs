using UnityEngine;

/// <summary>
/// 跟随怪物头顶的动态血条组件：通过横向（U）偏移网格 UV 显示剩余血量比例、纵向（V，每档 0.25）切换异常/状态配色，并每帧跟随父节点头顶位置。
/// </summary>
public class Hp_bar : MonoBehaviour
{
	private Mesh thismesh;

	private Vector2[] originUV = new Vector2[4];

	private Transform mytransform;

	private Transform parentmon;

	private float _amount;

	private Vector2 amountU;

	private Vector2 amuontV;

	private float posY;

	private int oldstatus;

	private void Awake()
	{
		mytransform = base.transform;
		thismesh = GetComponent<MeshFilter>().mesh;
		originUV = thismesh.uv;
		amuontV = Vector2.up * 0.25f;
	}

	/// <summary>
	/// 更新血条绑定目标、血量比例与状态色带；当 _status 为 -1 时沿用上一次状态值。
	/// </summary>
	public void Damaged(int _maxhp, int _hp, Transform _parent, float _height, int _status)
	{
		parentmon = _parent;
		if (_maxhp != 0)
		{
			// 血条 UV 满血到空血对应 U 偏移 0 ~ 0.5
			_amount = (1f - (float)_hp / (float)_maxhp) * 0.5f;
			amountU = Vector2.right * _amount;
			if (_status == -1)
			{
				_status = oldstatus;
			}
			thismesh.uv = new Vector2[4]
			{
				originUV[0] + amountU + amuontV * _status,
				originUV[1] + amountU + amuontV * _status,
				originUV[2] + amountU + amuontV * _status,
				originUV[3] + amountU + amuontV * _status
			};
		}
		posY = _height;
		oldstatus = _status;
	}

	/// <summary>解除血条与怪物的绑定并将其移至场景外暂存。</summary>
	public void FreeSelect()
	{
		mytransform.position = Vector3.one * 4f;
		parentmon = null;
	}

	private void Update()
	{
		if (parentmon != null)
		{
			mytransform.position = parentmon.position + Vector3.up * posY;
		}
	}
}
