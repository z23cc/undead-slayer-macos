using UnityEngine;

/// <summary>
/// 固定位置血条组件（用于防御塔底座等静止目标）：通过偏移网格 UV 的 U 值表示血量比例、V 值（每档 0.25）切换状态配色，不执行每帧位置跟随。
/// </summary>
public class Hp_bar_fixed : MonoBehaviour
{
	private Mesh thismesh;

	private Vector2[] originUV = new Vector2[4];

	private Transform mytransform;

	private float _amount;

	private Vector2 amountU;

	private Vector2 amuontV;

	private int oldstatus;

	private void Awake()
	{
		mytransform = base.transform;
		thismesh = GetComponent<MeshFilter>().mesh;
		originUV = thismesh.uv;
		amuontV = Vector2.up * 0.25f;
	}

	/// <summary>更新固定血条的剩余血量比例与状态色带；_status 为 -1 时沿用上次状态。</summary>
	public void Damaged(int _maxhp, int _hp, Transform _parent, float _height, int _status)
	{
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
		oldstatus = _status;
	}

	/// <summary>将血条移至场景外暂存坐标以隐藏。</summary>
	public void FreeSelect()
	{
		mytransform.position = Vector3.one * 4f;
	}
}
