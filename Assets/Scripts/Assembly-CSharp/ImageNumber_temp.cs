using UnityEngine;

/// <summary>
/// 早期/临时版图集数字 UV 计算组件：将最多 4 位整数逐位拆解，并按 5×2 图集网格返回对应数字的 UV 起点数组。
/// </summary>
public class ImageNumber_temp : MonoBehaviour
{
	private const int SIZE = 6;

	public Vector2[] imagenumber = new Vector2[6];

	public int[] number = new int[6];

	public Texture num;

	private int index;

	private int uvAnimationTileX = 5;

	private int uvAnimationTileY = 2;

	private short size_a;

	private void Start()
	{
	}

	private void Update()
	{
	}

	/// <summary>拆解传入整数的各位数字，计算各位在 5×2 数字图集中的左下角 UV 坐标并写入 imagenumber。</summary>
	public Vector2[] ImageNum(int a)
	{
		size_a = 0;
		for (int i = 0; i < 4; i++)
		{
			number[i] = a % 10;
			a /= 10;
			if (a != 0)
			{
				size_a++;
			}
		}
		for (int j = 0; j < size_a; j++)
		{
			index = number[j];
			Vector2 tileSize = new Vector2(1f / (float)uvAnimationTileX, 1f / (float)uvAnimationTileY);
			float columnIndex = index % uvAnimationTileX;
			int rowIndex = index / uvAnimationTileX;
			// UV V 轴自底向上，因此从顶部 (1 - tileSize.y) 逐行向下偏移
			imagenumber[j] = new Vector2(columnIndex * tileSize.x, 1f - tileSize.y - (float)rowIndex * tileSize.y);
		}
		return imagenumber;
	}
}
