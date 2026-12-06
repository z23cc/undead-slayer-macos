using UnityEngine;

/// <summary>
/// 副将属性解码与成长计算器，根据整数种子（_seed）的十进制各位推算副将编号、兵种、品阶、等级及攻/防/生命/攻速四维数值。
/// </summary>
public class General_Stat : MonoBehaviour
{
	private const int GENERALKIND = 5;

	public short general_index;

	public short general_kind;

	public short g_maxhp;

	public short g_maxatk;

	public short g_def;

	public float g_atkspd;

	public short g_unique = -1;

	public short g_level;

	public short g_grade;

	public int g_growth_total;

	[System.NonSerialized]
	public int[] g_growth_factors = new int[4];

	private int[] rndkey = new int[8];

	private int[] rndkey_og = new int[8];

	/// <summary>
	/// 解码副将十进制种子并计算当前等级下的四维战斗属性。
	/// 种子十进制位布局：千万位及以上=等级，百万~十万位=武将编号，万位=品阶，千/百/十/个位=攻速/生命/防御/攻击初始成长基数。
	/// </summary>
	public void SetGeneral(int _seed)
	{
		// 十万~百万位为副将编号，对 5 取模映射至 5 种兵种类型，千万位及以上为等级
		general_index = (short)(_seed % 10000000 / 100000);
		general_kind = (short)(general_index % 5);
		g_level = (short)((float)_seed / 10000000f);
		// 编号 0~9 为名将/独特武将，其余标记为普通武将（-1）
		if (general_index < 10)
		{
			g_unique = general_index;
		}
		else
		{
			g_unique = -1;
		}
		// 从个位起拆解低 8 位十进制数字：0=攻、1=防、2=血、3=攻速、4=品阶
		for (int i = 0; i < 8; i++)
		{
			rndkey_og[i] = _seed % 10;
			_seed /= 10;
			rndkey[i] = rndkey_og[i];
		}
		g_grade = (short)rndkey_og[4];
		g_growth_total = 0;
		for (int g = 0; g < 4; g++)
		{
			g_growth_factors[g] = rndkey_og[g];
			g_growth_total += rndkey_og[g];
		}
		// 逐级累加四维成长：每升 1 级轮流强化攻/防/血/攻速，每逢 4 的正整数倍步长额外追加 1 点成长
		for (int j = 0; j < g_level - 1; j++)
		{
			rndkey[j % 4]++;
			if (j != 0 && j % 4 == 0)
			{
				rndkey[(rndkey_og[j % 4] + general_index) % 4]++;
			}
		}
		// 汇总初始随机基数、升级增量与品阶加成，得出最终攻/防/生命/攻速属性
		g_maxatk = (short)((float)rndkey_og[0] * 0.5f + (float)(rndkey[0] - rndkey_og[0]) + (float)g_level + 3f + (float)(g_grade * 2));
		g_def = (short)((float)rndkey_og[1] * 0.5f + 1f + (float)(rndkey[1] - rndkey_og[1]) + (float)(g_grade * 2));
		g_maxhp = (short)(rndkey[2] * 10 + 60 + g_grade * 10);
		g_atkspd = 0.01f + (float)rndkey[3] * 0.002f + (float)g_grade * 0.004f;
	}
}
