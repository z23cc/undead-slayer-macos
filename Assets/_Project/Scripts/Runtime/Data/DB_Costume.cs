using UnityEngine;

/// <summary>
/// 角色时装/外观配置数据库，存储全部 17 套时装的玉石价格、Boss 解锁索引、额外生命加成及名称/描述文本编号。
/// </summary>
public class DB_Costume : MonoBehaviour
{
	[System.NonSerialized]
	public coustume[] ci = new coustume[17];

	/// <summary>
	/// 初始化 17 套时装的静态数值表。
	/// </summary>
	private void Awake()
	{
		ci[0]._jadecost = 0;
		ci[0]._bossindex = -1;
		ci[0]._plushp = 0;
		ci[0]._name = 1;
		ci[0]._info = 21;
		ci[1]._jadecost = 1500;
		ci[1]._bossindex = -1;
		ci[1]._plushp = 20;
		ci[1]._name = 2;
		ci[1]._info = 22;
		ci[2]._jadecost = 3000;
		ci[2]._bossindex = -1;
		ci[2]._plushp = 40;
		ci[2]._name = 3;
		ci[2]._info = 23;
		ci[3]._jadecost = 100;
		ci[3]._bossindex = -1;
		ci[3]._plushp = 20;
		ci[3]._name = 4;
		ci[3]._info = 24;
		ci[4]._jadecost = 100;
		ci[4]._bossindex = -1;
		ci[4]._plushp = 20;
		ci[4]._name = 5;
		ci[4]._info = 25;
		ci[5]._jadecost = 100;
		ci[5]._bossindex = -1;
		ci[5]._plushp = 20;
		ci[5]._name = 6;
		ci[5]._info = 26;
		ci[6]._jadecost = 100;
		ci[6]._bossindex = -1;
		ci[6]._plushp = 20;
		ci[6]._name = 7;
		ci[6]._info = 27;
		ci[7]._jadecost = 100;
		ci[7]._bossindex = -1;
		ci[7]._plushp = 20;
		ci[7]._name = 8;
		ci[7]._info = 28;
		ci[8]._jadecost = 100;
		ci[8]._bossindex = -1;
		ci[8]._plushp = 20;
		ci[8]._name = 9;
		ci[8]._info = 29;
		ci[9]._jadecost = 100;
		ci[9]._bossindex = -1;
		ci[9]._plushp = 20;
		ci[9]._name = 10;
		ci[9]._info = 30;
		ci[10]._jadecost = 100;
		ci[10]._bossindex = -1;
		ci[10]._plushp = 20;
		ci[10]._name = 11;
		ci[10]._info = 31;
		ci[11]._jadecost = 100;
		ci[11]._bossindex = -1;
		ci[11]._plushp = 20;
		ci[11]._name = 12;
		ci[11]._info = 32;
		ci[12]._jadecost = 100;
		ci[12]._bossindex = -1;
		ci[12]._plushp = 20;
		ci[12]._name = 13;
		ci[12]._info = 33;
		ci[13]._jadecost = 100;
		ci[13]._bossindex = -1;
		ci[13]._plushp = 20;
		ci[13]._name = 14;
		ci[13]._info = 34;
		ci[14]._jadecost = 100;
		ci[14]._bossindex = -1;
		ci[14]._plushp = 20;
		ci[14]._name = 15;
		ci[14]._info = 35;
		ci[15]._jadecost = 100;
		ci[15]._bossindex = -1;
		ci[15]._plushp = 20;
		ci[15]._name = 16;
		ci[15]._info = 36;
		ci[16]._jadecost = 300;
		ci[16]._bossindex = -1;
		ci[16]._plushp = 20;
		ci[16]._name = 17;
		ci[16]._info = 37;
	}
}
