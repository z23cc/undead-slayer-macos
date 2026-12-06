using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

/// <summary>
/// 跨设备明文 JSON 存档备份与恢复工具。
/// 解决原版存档绑定 SystemInfo.deviceUniqueIdentifier 导致卸载重装或换机丢档的问题：
/// 导出时解密读取全部 PlayerPrefs / Crypto / PlayerPrefsX 键值并同时写入本地文件与系统剪贴板；
/// 导入时优先从剪贴板（否则从本地备份文件）解析 JSON，并按当前设备密钥重新加密写回 PlayerPrefs。
/// </summary>
public static class SaveBackup
{
	public const string BackupFileName = "save_backup.json";

	private static readonly string[] EncryptedIntKeys = new string[]
	{
		SaveKeys.WeaponSlotCount,
		SaveKeys.EquippedWeaponMinAtk,
		SaveKeys.EquippedArmorSlotIndex,
		SaveKeys.MaxStageIndex,
		SaveKeys.LegacyHeroLevel,
		SaveKeys.HitRateLevel,
		SaveKeys.GeneralSlotCount,
		SaveKeys.CaveKeyCount,
		SaveKeys.HeroExp,
		SaveKeys.ReviewPromptFlag,
		SaveKeys.CurrentDifficulty,
		SaveKeys.ReservedInitialCount,
		SaveKeys.Coin,
		SaveKeys.HpBonusLevel,
		SaveKeys.Jade,
		SaveKeys.Vitality,
		SaveKeys.EnduranceLevel,
		SaveKeys.EvasionLevel,
		SaveKeys.EquippedWeaponMaxAtk,
		SaveKeys.CriticalLevel,
		SaveKeys.EquippedWeaponKindAndMesh,
		SaveKeys.EquippedWeaponAtkSpeedX100,
		SaveKeys.EventStageIndex,
		SaveKeys.EquippedWeaponGradeAndSpecial,
		SaveKeys.ArmorSlotCount,
		SaveKeys.EquippedArmorAppearanceIndex,
		SaveKeys.EquippedWeaponSlotIndex,
		SaveKeys.SaveSchemaVersion,
		SaveKeys.HeroLevel,
		"camfov",
		"cashing",
		"cashshopkind",
		"caveplay",
		"changelevel",
		"cur_general",
		"cur_stage_index",
		"cur_stage_kind",
		"death",
		"dropcoin",
		"dropjade",
		"enemykill",
		"exattack",
		"generalsearch",
		"grappling",
		"perfectplay",
		"petgrade",
		"play_kind",
		"resurrection",
		"score_cave",
		"score_cave_best",
		"stage_clear",
		"storycutin",
		"tutorial"
	};

	private static readonly string[] EncryptedIntArrayKeys = new string[]
	{
		SaveKeys.GeneralSeeds,
		SaveKeys.StageClearGrades,
		SaveKeys.UnlockedCostumes,
		SaveKeys.WeaponEnhanceLevels,
		SaveKeys.TrainingLevels,
		SaveKeys.SkillGrades,
		SaveKeys.PetActiveSkillLevels,
		SaveKeys.PetHunger,
		SaveKeys.PetPassiveSkillLevels,
		SaveKeys.GeneralExps,
		SaveKeys.GeneralHps,
		SaveKeys.Accessories,
		SaveKeys.GemCounts,
		SaveKeys.UnlockedWeapons,
		SaveKeys.WeaponSeeds,
		SaveKeys.ArmorSeeds,
		"skill_slot",
		"treasure",
		"staff",
		"archive",
		"bosskill",
		"skill_use",
		"pet_skill_use"
	};

	[Serializable]
	private class IntEntry
	{
		public string k;
		public int v;
	}

	[Serializable]
	private class IntArrayEntry
	{
		public string k;
		public int[] v;
	}

	[Serializable]
	private class SaveSnapshot
	{
		public int formatVersion = 1;
		public string exportedAtUtc;
		public int isContinue;
		public int language;
		public float volBgm = 1f;
		public float volMaster = 1f;
		public Vector3 uiCampos = new Vector3(0f, 0.6f, 1f);
		public string[] workStartTime;
		public List<IntEntry> ints = new List<IntEntry>();
		public List<IntArrayEntry> intArrays = new List<IntArrayEntry>();
	}

	public static string BackupFilePath
	{
		get { return Path.Combine(Application.persistentDataPath, BackupFileName); }
	}

	/// <summary>
	/// 在桌面端文件管理器（macOS Finder）中直接打开本地存档备份所在目录。
	/// </summary>
	public static bool OpenBackupFolder(out string statusMessage, int language)
	{
		try
		{
			string dir = Application.persistentDataPath;
			if (!Directory.Exists(dir))
			{
				Directory.CreateDirectory(dir);
			}
#if UNITY_STANDALONE_OSX
			System.Diagnostics.Process.Start("open", "\"" + dir + "\"");
#else
			Application.OpenURL("file://" + dir);
#endif
			statusMessage = (language == 1) ? "已在 Finder 中打开存档目录" : "Opened save folder";
			return true;
		}
		catch (Exception ex)
		{
			Debug.LogWarning("SaveBackup.OpenBackupFolder failed: " + ex.Message);
			statusMessage = (language == 1) ? "打开存档目录失败" : "Failed to open folder";
			return false;
		}
	}

	/// <summary>
	/// 导出当前完整游戏存档为跨设备 JSON，同时写入 persistentDataPath 并复制到系统剪贴板。
	/// </summary>
	public static bool Export(out string statusMessage, int language)
	{
		try
		{
			if (PlayerPrefs.GetInt("IsContinue") <= 0)
			{
				statusMessage = (language == 1) ? "当前尚无有效存档可备份" : "No save data to backup yet";
				return false;
			}
			SaveSnapshot snap = new SaveSnapshot
			{
				formatVersion = 1,
				exportedAtUtc = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ"),
				isContinue = PlayerPrefs.GetInt("IsContinue"),
				language = PlayerPrefs.GetInt("language"),
				volBgm = PlayerPrefs.GetFloat("vol_bgm", 1f),
				volMaster = PlayerPrefs.GetFloat("vol_master", 1f),
				uiCampos = PlayerPrefsX.GetVector3("uiCampos"),
				workStartTime = PlayerPrefsX.GetStringArray("work_starttime")
			};

			for (int i = 0; i < EncryptedIntKeys.Length; i++)
			{
				string key = EncryptedIntKeys[i];
				if (PlayerPrefs.HasKey(key))
				{
					snap.ints.Add(new IntEntry { k = key, v = Crypto.Load_int_key(key) });
				}
			}
			for (int i = 0; i < EncryptedIntArrayKeys.Length; i++)
			{
				string key = EncryptedIntArrayKeys[i];
				if (PlayerPrefs.HasKey(key))
				{
					int[] arr = PlayerPrefsX.GetIntArray(key);
					if (arr != null && arr.Length > 0)
					{
						snap.intArrays.Add(new IntArrayEntry { k = key, v = arr });
					}
				}
			}

			string json = JsonUtility.ToJson(snap, false);
			File.WriteAllText(BackupFilePath, json);
			GUIUtility.systemCopyBuffer = json;

			statusMessage = (language == 1) ? "备份成功（已复制剪贴板并保存本地）" : "Backup copied & saved locally";
			return true;
		}
		catch (Exception ex)
		{
			Debug.LogWarning("SaveBackup.Export failed: " + ex.Message);
			statusMessage = (language == 1) ? "备份失败" : "Backup failed";
			return false;
		}
	}

	/// <summary>
	/// 从剪贴板（优先）或本地备份文件恢复跨设备 JSON 存档，并按当前设备密钥重加密写入 PlayerPrefs。
	/// </summary>
	public static bool Import(out string statusMessage, int language)
	{
		try
		{
			string json = null;
			string clip = GUIUtility.systemCopyBuffer;
			if (!string.IsNullOrEmpty(clip))
			{
				string trimmed = clip.Trim();
				if (trimmed.StartsWith("{") && trimmed.Contains("\"formatVersion\"") && trimmed.Contains("\"intArrays\""))
				{
					json = trimmed;
				}
			}
			if (string.IsNullOrEmpty(json) && File.Exists(BackupFilePath))
			{
				json = File.ReadAllText(BackupFilePath);
			}
			if (string.IsNullOrEmpty(json))
			{
				statusMessage = (language == 1) ? "未检测到剪贴板或本地备份" : "No clipboard or local backup found";
				return false;
			}

			SaveSnapshot snap = JsonUtility.FromJson<SaveSnapshot>(json);
			if (snap == null || snap.formatVersion <= 0 || snap.ints == null || snap.ints.Count == 0)
			{
				statusMessage = (language == 1) ? "存档格式无效" : "Invalid backup format";
				return false;
			}

			PlayerPrefs.SetString("notice", "If key and value are modified, application data will be crashed or initialized.");
			PlayerPrefs.SetInt("IsContinue", snap.isContinue > 0 ? snap.isContinue : 3);
			PlayerPrefs.SetInt("language", snap.language);
			PlayerPrefs.SetFloat("vol_bgm", snap.volBgm);
			PlayerPrefs.SetFloat("vol_master", snap.volMaster);
			PlayerPrefsX.SetVector3("uiCampos", snap.uiCampos);

			if (snap.workStartTime != null && snap.workStartTime.Length == 2)
			{
				PlayerPrefsX.SetStringArray("work_starttime", snap.workStartTime);
			}
			else
			{
				TimeControl.EraseAll();
			}

			for (int i = 0; i < snap.ints.Count; i++)
			{
				IntEntry entry = snap.ints[i];
				if (entry != null && !string.IsNullOrEmpty(entry.k))
				{
					Crypto.Save_int_key(entry.k, entry.v);
				}
			}
			if (snap.intArrays != null)
			{
				for (int i = 0; i < snap.intArrays.Count; i++)
				{
					IntArrayEntry entry = snap.intArrays[i];
					if (entry != null && !string.IsNullOrEmpty(entry.k) && entry.v != null && entry.v.Length > 0)
					{
						PlayerPrefsX.SetIntArray(entry.k, entry.v);
					}
				}
			}

			PlayerPrefs.Save();
			statusMessage = (language == 1) ? "存档恢复成功，可点击继续游戏" : "Save restored! Tap Continue";
			return true;
		}
		catch (Exception ex)
		{
			Debug.LogWarning("SaveBackup.Import failed: " + ex.Message);
			statusMessage = (language == 1) ? "恢复失败：数据损坏" : "Restore failed: corrupted data";
			return false;
		}
	}
}
