# 存档键名对照表（SaveKeys / PlayerPrefs）

原版《亡灵杀手》将核心数值以 `n03` ~ `n47` 加密存储在 `PlayerPrefs`（通过 `Crypto.Save_int_key` / `Crypto.Load_int_key` 及 `PlayerPrefsX`）。
现已在 `Assets/_Project/Scripts/Runtime/Core/SaveKeys.cs` 中建立等价常量映射（底层键名字符串保持 100% 不变，完全兼容原存档）：

| 原始键名 | 常量名 (`SaveKeys.*`) | 类型 | 初始值 | 含义说明 |
| :--- | :--- | :--- | :--- | :--- |
| `n03` | `WeaponSlotCount` | `int` | `3` | 武器背包已开启格数 |
| `n04` | `EquippedWeaponMinAtk` | `int` | `8` | 当前武器最小攻击力 |
| `n05` | `EquippedArmorSlotIndex` | `int` | `0` | 当前防具在背包数组 (`n45`) 中的槽位索引 |
| `n06` | `MaxStageIndex` | `int` | `-1` | 已解锁最高关卡索引 |
| `n07` | `LegacyHeroLevel` | `int` | — | 旧版主角等级（存档升级迁移用） |
| `n08` | `HitRateLevel` | `int` | `1` | 主角命中属性等级 |
| `n09` | `GeneralSlotCount` | `int` | `4` | 副将背包槽位数 |
| `n10` | `CaveKeyCount` | `int` | `0` | 秘境/地牢钥匙数量 |
| `n11` | `HeroExp` | `int` | `0` | 主角当前经验值 |
| `n12` | `ReviewPromptFlag` | `int` | `1` | 商店好评引导状态（1/0/-1） |
| `n13` | `GeneralSeeds` | `int[12]` | `[12707979,0..]` | 12 个副将的编码种子 |
| `n14` | `CurrentDifficulty` | `int` | `0` | 当前选中难度 |
| `n15` | `StageClearGrades` | `int[90]` | `[0..]` | 90 关通关星级评定（111 = 三星完美） |
| `n16` | `ReservedInitialCount` | `int` | `3` | 原版保留初始计数项 |
| `n17` | `Coin` | `int` | `1200` | 金币数量 |
| `n18` | `UnlockedCostumes` | `int[20]` | `[0..]` | 已解锁防具/时装图鉴 |
| `n19` | `WeaponEnhanceLevels` | `int[26]` | `[0..]` | 武器背包各槽位强化等级 |
| `n20` | `TrainingLevels` | `int[6]` | `[0..]` | 6 项训练/能力升级等级 |
| `n21` | `HpBonusLevel` | `int` | `1` | 主角生命加成等级 |
| `n22` | `SkillGrades` | `int[20]` | `[-2..]` | 20 个技能当前等级（-2 = 未解锁） |
| `n23` | `PetActiveSkillLevels` | `int[2]` | `[0, 0]` | 2 只宠物主动技能等级 |
| `n24` | `Jade` | `int` | `5` | 曲玉数量 |
| `n25` | `PetHunger` | `int[2]` | `[0, 0]` | 2 只宠物饱食度/体力 |
| `n26` | `Vitality` | `int` | `100` | 主角基础生命上限 |
| `n27` | `PetPassiveSkillLevels` | `int[2]` | `[0, 0]` | 2 只宠物被动技能等级 |
| `n28` | `EnduranceLevel` | `int` | `1` | 主角防御/耐力等级 |
| `n29` | `GeneralExps` | `int[12]` | `[0..]` | 12 个副将经验值 |
| `n30` | `EvasionLevel` | `int` | `1` | 主角闪避等级 |
| `n31` | `EquippedWeaponMaxAtk` | `int` | `10` | 当前武器最大攻击力 |
| `n32` | `CriticalLevel` | `int` | `5` | 主角暴击等级 |
| `n33` | `GeneralHps` | `int[12]` | `[100,0..]` | 12 个副将当前生命值 |
| `n34` | `EquippedWeaponKindAndMesh` | `int` | `0` | 当前武器类型与外观编码 (`kind*100 + mesh`) |
| `n35` | `EquippedWeaponAtkSpeedX100` | `int` | `2` | 当前武器攻速倍率 × 100 |
| `n36` | `Accessories` | `int[6]` | `[0..]` | 6 个饰品状态 |
| `n37` | `EventStageIndex` | `int` | `-1` | 大地图随机事件关卡索引 |
| `n38` | `EquippedWeaponGradeAndSpecial` | `int` | `0` | 当前武器品级与特效编码 (`grade*10 + special`) |
| `n39` | `GemCounts` | `int[5]` | `[1,0..]` | 5 种强化石/宝石库存 |
| `n40` | `UnlockedWeapons` | `int[20]` | `[0..]` | 已解锁武器图鉴 |
| `n41` | `WeaponSeeds` | `int[26]` | `[10540..]` | 武器背包 26 槽编码种子 |
| `n42` | `ArmorSlotCount` | `int` | `3` | 防具/时装背包已开启格数 |
| `n43` | `EquippedArmorAppearanceIndex` | `int` | `0` | 当前穿戴防具外观模型索引 |
| `n44` | `EquippedWeaponSlotIndex` | `int` | `0` | 当前装备武器背包槽位索引 |
| `n45` | `ArmorSeeds` | `int[26]` | `[10000..]` | 防具/时装背包 26 槽编码种子 |
| `n46` | `SaveSchemaVersion` | `int` | `3` | 存档版本号 |
| `n47` | `HeroLevel` | `int` | `1` | 主角当前等级 |
