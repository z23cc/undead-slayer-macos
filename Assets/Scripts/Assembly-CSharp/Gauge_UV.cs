using UnityEngine;

/// <summary>
/// 基于四边形网格 UV 偏移的通用进度条组件，用于血条、技力条、能量条、经验条及关卡进度条的实时显示更新。
/// </summary>
public class Gauge_UV : MonoBehaviour
{
	private Mesh thismesh;

	private Vector2[] originUV = new Vector2[4];

	private void Awake()
	{
		thismesh = GetComponent<MeshFilter>().mesh;
		originUV = thismesh.uv;
	}

	/// <summary>
	/// 在初始四角 UV 坐标基础上统一叠加偏移量以驱动进度条填充变化。
	/// </summary>
	public void UvMove(Vector2 _amount)
	{
		thismesh.uv = new Vector2[4]
		{
			originUV[0] + _amount,
			originUV[1] + _amount,
			originUV[2] + _amount,
			originUV[3] + _amount
		};
	}
}
