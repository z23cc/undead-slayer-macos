/// <summary>
/// 宠物属性与技能静态配置结构体，保存宠物等级、说明文本索引、攻击威力、升级耗玉、被动加成及技能持续时间。
/// </summary>
public struct petset
{
	public short _grade;

	public short _info;

	public short _attackpoint;

	public short _price;

	public short _passive;

	public float _duration;
}
