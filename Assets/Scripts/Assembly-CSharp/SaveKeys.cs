/// <summary>
/// 存档与 PlayerPrefs 混淆键名（n03 ~ n47）语义常量映射表。
/// 底层字符串值与原版《亡灵杀手》完全一致，确保 100% 存档兼容。
/// </summary>
public static class SaveKeys
{
	/// <summary>武器背包已开启格数（初始值 3）</summary>
	public const string WeaponSlotCount = "n03";

	/// <summary>当前装备武器最小攻击力（初始值 8）</summary>
	public const string EquippedWeaponMinAtk = "n04";

	/// <summary>当前装备防具在背包数组（n45）中的槽位索引（初始值 0）</summary>
	public const string EquippedArmorSlotIndex = "n05";

	/// <summary>已解锁最高关卡索引（初始值 -1，首关解锁后为 0）</summary>
	public const string MaxStageIndex = "n06";

	/// <summary>旧版本主角等级（仅用于老存档向 HeroLevel 迁移）</summary>
	public const string LegacyHeroLevel = "n07";

	/// <summary>主角命中属性等级（初始值 1）</summary>
	public const string HitRateLevel = "n08";

	/// <summary>副将背包已开启槽位数（初始值 4）</summary>
	public const string GeneralSlotCount = "n09";

	/// <summary>秘境/地牢钥匙数量（初始值 0）</summary>
	public const string CaveKeyCount = "n10";

	/// <summary>主角当前经验值（初始值 0）</summary>
	public const string HeroExp = "n11";

	/// <summary>商店好评引导状态（1=未引导，0=可触发，-1=已评价）</summary>
	public const string ReviewPromptFlag = "n12";

	/// <summary>12 个副将的编码种子数组（包含等级、星级、武将类型等）</summary>
	public const string GeneralSeeds = "n13";

	/// <summary>当前选中的关卡难度（初始值 0）</summary>
	public const string CurrentDifficulty = "n14";

	/// <summary>90 个关卡的通关星级/评定数组（111 表示三星完美通关）</summary>
	public const string StageClearGrades = "n15";

	/// <summary>原版保留初始计数项（InitStat 初始化为 3）</summary>
	public const string ReservedInitialCount = "n16";

	/// <summary>金币数量（初始值 1200）</summary>
	public const string Coin = "n17";

	/// <summary>已解锁防具/时装图鉴数组（长度 20）</summary>
	public const string UnlockedCostumes = "n18";

	/// <summary>武器背包各槽位强化等级数组（长度 26）</summary>
	public const string WeaponEnhanceLevels = "n19";

	/// <summary>角色 6 项训练/能力升级等级数组（长度 6）</summary>
	public const string TrainingLevels = "n20";

	/// <summary>主角生命加成等级（初始值 1）</summary>
	public const string HpBonusLevel = "n21";

	/// <summary>20 个技能的当前等级数组（-2 表示未解锁）</summary>
	public const string SkillGrades = "n22";

	/// <summary>2 只宠物的主动技能等级数组</summary>
	public const string PetActiveSkillLevels = "n23";

	/// <summary>曲玉（付费货币）数量（初始值 5）</summary>
	public const string Jade = "n24";

	/// <summary>2 只宠物的饱食度/体力数组</summary>
	public const string PetHunger = "n25";

	/// <summary>主角基础生命上限 Vitality（初始值 100）</summary>
	public const string Vitality = "n26";

	/// <summary>2 只宠物的被动技能等级数组</summary>
	public const string PetPassiveSkillLevels = "n27";

	/// <summary>主角防御/耐力属性等级（初始值 1）</summary>
	public const string EnduranceLevel = "n28";

	/// <summary>12 个副将的经验值数组</summary>
	public const string GeneralExps = "n29";

	/// <summary>主角闪避属性等级（初始值 1）</summary>
	public const string EvasionLevel = "n30";

	/// <summary>当前装备武器最大攻击力（初始值 10）</summary>
	public const string EquippedWeaponMaxAtk = "n31";

	/// <summary>主角暴击属性等级（初始值 5）</summary>
	public const string CriticalLevel = "n32";

	/// <summary>12 个副将的当前生命值数组</summary>
	public const string GeneralHps = "n33";

	/// <summary>当前装备武器类型与外观编码（weaponKind * 100 + meshKind）</summary>
	public const string EquippedWeaponKindAndMesh = "n34";

	/// <summary>当前装备武器攻速倍率 * 100（初始值 2）</summary>
	public const string EquippedWeaponAtkSpeedX100 = "n35";

	/// <summary>6 个饰品的拥有/装备状态数组</summary>
	public const string Accessories = "n36";

	/// <summary>大地图随机事件关卡索引（-1 表示无事件）</summary>
	public const string EventStageIndex = "n37";

	/// <summary>当前装备武器品级与特效编码（grade * 10 + special）</summary>
	public const string EquippedWeaponGradeAndSpecial = "n38";

	/// <summary>5 种强化石/宝石库存数量数组</summary>
	public const string GemCounts = "n39";

	/// <summary>已解锁武器图鉴数组（长度 20）</summary>
	public const string UnlockedWeapons = "n40";

	/// <summary>武器背包 26 个槽位的武器编码种子数组</summary>
	public const string WeaponSeeds = "n41";

	/// <summary>防具/时装背包已开启格数（初始值 3）</summary>
	public const string ArmorSlotCount = "n42";

	/// <summary>当前穿戴防具/时装的外观模型索引（传给 Cha_Costume）</summary>
	public const string EquippedArmorAppearanceIndex = "n43";

	/// <summary>当前装备武器在背包数组（n41）中的槽位索引（初始值 0）</summary>
	public const string EquippedWeaponSlotIndex = "n44";

	/// <summary>防具/时装背包 26 个槽位的防具编码种子数组</summary>
	public const string ArmorSeeds = "n45";

	/// <summary>存档结构版本号（当前为 3）</summary>
	public const string SaveSchemaVersion = "n46";

	/// <summary>主角当前等级（初始值 1）</summary>
	public const string HeroLevel = "n47";
}
