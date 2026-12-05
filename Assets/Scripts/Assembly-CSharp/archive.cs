/// <summary>
/// 成就配置数据结构体，定义成就名称/说明文本索引、奖励类型与数量以及达成条件类型与目标数值。
/// </summary>
public struct archive
{
	public short _name;

	public short _info;

	public short _reward_kind;

	public short _reward_amount;

	public short _require_kind;

	public short _require_kind_sub;

	public short _require_amount;
}
