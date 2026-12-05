/// <summary>
/// 单个技能在某一强化等级下的静态配置数据结构，由 DB_Skill 与 UI_skill 共享使用。
/// </summary>
public struct skillset
{
	/// <summary>解锁或学习该技能所需的最低主角等级。</summary>
	public short _requireLV;

	/// <summary>强化面板属性显示类型（1=持续时间秒数，2=即死几率，其余默认=威力百分比）。</summary>
	public short _txtkind;

	/// <summary>技能名称在 Language.intxt 中的多语言文本索引。</summary>
	public short _name;

	/// <summary>技能说明在 Language.intxt 中的多语言文本索引。</summary>
	public short _info;

	/// <summary>技能威力或对应属性的主数值。</summary>
	public short _attackpoint;

	/// <summary>解锁或升级至该等级所需的货币数量。</summary>
	public short _price;

	/// <summary>升级消耗的货币类型（0=金币，1=玉）。</summary>
	public short _pricekind;

	/// <summary>战斗中施放该技能消耗的灵力（SP）点数。</summary>
	public short _soulprice;

	/// <summary>施放技能时主角对应的动作类型编号（传给 Cha_Skill.motionkind）。</summary>
	public short _kind;

	/// <summary>技能冷却时间（秒）。</summary>
	public float _cooltime;
}
