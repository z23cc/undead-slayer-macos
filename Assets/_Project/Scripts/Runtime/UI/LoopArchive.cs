using UnityEngine;

/// <summary>
/// 成就与宝物红点检测器：供外部界面轮询判断是否存在待领取的成就奖励或已集齐可兑换的宝物套装。
/// </summary>
public class LoopArchive : MonoBehaviour
{
	private const int MAXSKILL = 20;

	private const int MAXARCHIVE = 76;

	private const int MAXGENERALPOOL = 30;

	private DB_Archive script_archive;

	private bool gift_archive;

	private int[] temp_staff = new int[30];

	private int[] temp_treasure = new int[24];

	private int[] complete_archive = new int[76];

	private int[] unlock_costume = new int[20];

	private int[] bosskill = new int[12];

	private int[] skill_use = new int[20];

	private int[] pet_skill_use = new int[2];

	private int[] cur_skill_grade = new int[20];

	private int enemykill;

	private int grappling;

	private int exattack;

	private int death;

	private int resurrection;

	private int cashing;

	private int max_stage_index = -1;

	private int remain_arch;

	private int generalsearch;

	private int caveplay;

	private int perfectplay;

	/// <summary>
	/// 预加载成就完成状态与各项玩法累计统计数据，并获取同物体上的成就配置表 DB_Archive。
	/// </summary>
	private void Awake()
	{
		complete_archive = PlayerPrefsX.GetIntArray("archive");
		bosskill = PlayerPrefsX.GetIntArray("bosskill");
		skill_use = PlayerPrefsX.GetIntArray("skill_use");
		pet_skill_use = PlayerPrefsX.GetIntArray("pet_skill_use");
		enemykill = Crypto.Load_int_key("enemykill");
		grappling = Crypto.Load_int_key("grappling");
		exattack = Crypto.Load_int_key("exattack");
		death = Crypto.Load_int_key("death");
		resurrection = Crypto.Load_int_key("resurrection");
		max_stage_index = Crypto.Load_int_key(SaveKeys.MaxStageIndex);
		unlock_costume = PlayerPrefsX.GetIntArray(SaveKeys.UnlockedCostumes);
		script_archive = GetComponent<DB_Archive>();
		cur_skill_grade = PlayerPrefsX.GetIntArray(SaveKeys.SkillGrades);
		caveplay = Crypto.Load_int_key("caveplay");
		perfectplay = Crypto.Load_int_key("perfectplay");
	}

	/// <summary>
	/// 刷新副将图鉴、武将探索与充值数据后，遍历 76 项未完成成就检查是否存在任意可领奖条目。
	/// </summary>
	public bool FindArchive()
	{
		temp_staff = PlayerPrefsX.GetIntArray("staff");
		generalsearch = Crypto.Load_int_key("generalsearch");
		cashing = Crypto.Load_int_key("cashing");
		for (int archiveIndex = 0; archiveIndex < 76; archiveIndex++)
		{
			if (complete_archive[archiveIndex] != 0)
			{
				continue;
			}
			remain_arch++;
			switch (script_archive.aci[archiveIndex]._require_kind)
			{
			// 1：累计击杀敌人数
			case 1:
				if (enemykill >= script_archive.aci[archiveIndex]._require_amount)
				{
					gift_archive = true;
				}
				break;
			// 2：累计抓取/投技次数
			case 2:
				if (grappling >= script_archive.aci[archiveIndex]._require_amount)
				{
					gift_archive = true;
				}
				break;
			// 3：累计阵亡次数
			case 3:
				if (death >= script_archive.aci[archiveIndex]._require_amount)
				{
					gift_archive = true;
				}
				break;
			// 4：累计复活次数
			case 4:
				if (resurrection >= script_archive.aci[archiveIndex]._require_amount)
				{
					gift_archive = true;
				}
				break;
			// 5：累计 EX 攻击次数
			case 5:
				if (exattack >= script_archive.aci[archiveIndex]._require_amount)
				{
					gift_archive = true;
				}
				break;
			// 6：拥有任意一名 5 星副将
			case 6:
			{
				for (int generalIndex = 0; generalIndex < 30; generalIndex++)
				{
					if (temp_staff[generalIndex] == 5)
					{
						gift_archive = true;
						break;
					}
				}
				break;
			}
			// 7：最高通关关卡进度
			case 7:
				if (max_stage_index >= script_archive.aci[archiveIndex]._require_amount)
				{
					gift_archive = true;
				}
				break;
			// 8：击杀指定 Boss 次数
			case 8:
				if (bosskill[script_archive.aci[archiveIndex]._require_kind_sub] >= script_archive.aci[archiveIndex]._require_amount)
				{
					gift_archive = true;
				}
				break;
			// 9：使用指定战宠技能次数
			case 9:
				if (pet_skill_use[script_archive.aci[archiveIndex]._require_kind_sub] >= script_archive.aci[archiveIndex]._require_amount)
				{
					gift_archive = true;
				}
				break;
			// 10：使用指定角色技能次数
			case 10:
				if (skill_use[script_archive.aci[archiveIndex]._require_kind_sub] >= script_archive.aci[archiveIndex]._require_amount)
				{
					gift_archive = true;
				}
				break;
			// 11：累计武将探索次数
			case 11:
				if (generalsearch >= script_archive.aci[archiveIndex]._require_amount)
				{
					gift_archive = true;
				}
				break;
			// 12：拥有至少 5 名 4 星及以上副将
			case 12:
			{
				int highRankGeneralCount = 0;
				for (int generalIndex = 0; generalIndex < 30; generalIndex++)
				{
					if (temp_staff[generalIndex] >= 4)
					{
						highRankGeneralCount++;
					}
				}
				if (highRankGeneralCount >= 5)
				{
					gift_archive = true;
				}
				break;
			}
			// 13：已解锁技能数量（等级 >= 0）
			case 13:
			{
				int learnedSkillCount = 0;
				for (int skillIndex = 0; skillIndex < 20; skillIndex++)
				{
					if (cur_skill_grade[skillIndex] >= 0)
					{
						learnedSkillCount++;
					}
				}
				if (learnedSkillCount >= script_archive.aci[archiveIndex]._require_amount)
				{
					gift_archive = true;
				}
				break;
			}
			// 14：已升至 4 级及以上的技能数量
			case 14:
			{
				int maxedSkillCount = 0;
				for (int skillIndex = 0; skillIndex < 20; skillIndex++)
				{
					if (cur_skill_grade[skillIndex] >= 4)
					{
						maxedSkillCount++;
					}
				}
				if (maxedSkillCount >= script_archive.aci[archiveIndex]._require_amount)
				{
					gift_archive = true;
				}
				break;
			}
			// 15：封印洞穴挑战次数
			case 15:
				if (caveplay >= script_archive.aci[archiveIndex]._require_amount)
				{
					gift_archive = true;
				}
				break;
			// 16：完美通关次数
			case 16:
				if (perfectplay >= script_archive.aci[archiveIndex]._require_amount)
				{
					gift_archive = true;
				}
				break;
			// 18：累计充值额度
			case 18:
				if (cashing >= script_archive.aci[archiveIndex]._require_amount)
				{
					gift_archive = true;
				}
				break;
			// 19：已解锁防具/时装数量
			case 19:
			{
				int unlockedCostumeCount = 0;
				for (int costumeIndex = 0; costumeIndex < 20; costumeIndex++)
				{
					if (unlock_costume[costumeIndex] > 0)
					{
						unlockedCostumeCount++;
					}
				}
				if (unlockedCostumeCount >= script_archive.aci[archiveIndex]._require_amount)
				{
					gift_archive = true;
				}
				break;
			}
			// 20：完成全部成就（剩余未完成数为 0）
			case 20:
				if (remain_arch <= 0)
				{
					gift_archive = true;
				}
				break;
			}
		}
		return gift_archive;
	}

	/// <summary>
	/// 检测 6 组宝物（每组 4 件）中是否存在任一组全部集齐可供兑换。
	/// </summary>
	public bool FindTreasure()
	{
		temp_treasure = PlayerPrefsX.GetIntArray("treasure");
		bool hasCompleteSet = false;
		for (int setIndex = 0; setIndex < 6; setIndex++)
		{
			int ownedInSetCount = 0;
			if (temp_treasure[4 * setIndex] > 0)
			{
				ownedInSetCount++;
			}
			if (temp_treasure[4 * setIndex + 1] > 0)
			{
				ownedInSetCount++;
			}
			if (temp_treasure[4 * setIndex + 2] > 0)
			{
				ownedInSetCount++;
			}
			if (temp_treasure[4 * setIndex + 3] > 0)
			{
				ownedInSetCount++;
			}
			if (ownedInSetCount == 4)
			{
				hasCompleteSet = true;
				break;
			}
		}
		return hasCompleteSet;
	}
}
