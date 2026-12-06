using UnityEngine;

/// <summary>
/// 武器属性解码器，负责从十进制编码种子中提取武器索引、品质、强化等级、攻速、攻击力区间及特殊词条文本编号。
/// </summary>
public class WeaponStat : MonoBehaviour
{
	public int weapon_index;

	public int weapon_meshkind;

	public int weapon_kind;

	public int weapon_name;

	public int weapon_maxatk;

	public int weapon_minatk;

	public float weapon_spd;

	public int weapon_special;

	public int weapon_grade;

	public int weapon_upgrade;

	public int weapon_special_txt;

	public int weapon_cost;

	private int bottom_weaponicon;

	[System.NonSerialized]
	public weapon[] wi = new weapon[25];

	private int[] extractseed = new int[6];

	private void Awake()
	{
		wi = GetComponent<DB_Weapon>().wi;
	}

	/// <summary>
	/// 仅根据武器种子高位（百万位以上）查询对应的外观网格/图标索引。
	/// </summary>
	public int IconImage_Only(int _seed)
	{
		int weaponId = _seed / 1000000;
		bottom_weaponicon = wi[weaponId]._mesh;
		return bottom_weaponicon;
	}

	/// <summary>
	/// 仅根据武器种子高位（百万位以上）查询对应的玉石售价。
	/// </summary>
	public int Cost_only(int _seed)
	{
		int weaponId = _seed / 1000000;
		return wi[weaponId]._jadecost;
	}

	/// <summary>
	/// 解析完整武器十进制编码种子并填充所有武器属性字段。
	/// </summary>
	public void SetStat(int _swordindex)
	{
		// 十进制种子低 6 位依次为：[0]最大攻随机、[1]最小攻比例、[2]攻速加成、[3]特殊词条、[4]品质(1~4)、[5]强化等级；剩余高位为武器表索引
		for (int i = 0; i < 6; i++)
		{
			extractseed[i] = _swordindex % 10;
			_swordindex /= 10;
		}
		weapon_index = _swordindex;
		weapon_meshkind = wi[weapon_index]._mesh;
		weapon_kind = wi[weapon_index]._kind;
		weapon_grade = extractseed[4];
		weapon_upgrade = extractseed[5];
		weapon_name = wi[weapon_index]._name;
		if (weapon_grade != 4)
		{
			weapon_maxatk = (int)((float)(extractseed[0] * weapon_index) * 0.05f + (float)weapon_grade * (2f + (float)weapon_index * 0.05f) + (float)wi[weapon_index]._power);
		}
		else
		{
			// 4 阶传说武器采用独立线性基础攻击公式
			weapon_maxatk = extractseed[0] + weapon_grade * 3 + wi[weapon_index]._power;
		}
		weapon_minatk = (int)((0.7f + (float)extractseed[1] * 0.03f) * (float)weapon_maxatk);
		weapon_spd = (float)extractseed[2] * 0.002f + wi[weapon_index]._speed * 0.01f;
		weapon_cost = wi[weapon_index]._jadecost;
		if (weapon_grade > 1)
		{
			weapon_special = extractseed[3] % 7;
		}
		else
		{
			weapon_special = 0;
		}
		// 按武器品质映射特殊词条说明文本 ID 偏移量（2 阶 +91，3 阶 +101，4 阶按武器编号分 +101/+111）
		if (weapon_grade == 1)
		{
			weapon_special_txt = 0;
		}
		else if (weapon_grade == 2)
		{
			weapon_special_txt = weapon_special % 10 + 91;
		}
		else if (weapon_grade == 3)
		{
			weapon_special_txt = weapon_special % 10 + 101;
		}
		else if (weapon_grade == 4)
		{
			if (weapon_index < 16)
			{
				weapon_special_txt = weapon_special % 10 + 101;
			}
			else
			{
				weapon_special_txt = weapon_special % 10 + 111;
			}
		}
	}
}
