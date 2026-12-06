using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

/// <summary>
/// 跨设备明文 JSON 存档备份、恢复与 3 槽位本地多存档管理器。
/// 解决原版单存档且绑定 SystemInfo.deviceUniqueIdentifier 的问题：
/// - 支持 3 个独立本地存档位（slots/slot_1~3.json）随时保存、读取、删除，并展示等级/关卡/金币/玉石摘要；
/// - 导出/导入支持剪贴板与本地文件双通道，恢复时自动按当前设备密钥重新加密写回 PlayerPrefs；
/// - 支持在 macOS Finder 中一键打开存档目录。
/// </summary>
public static class SaveBackup
{
	public const string BackupFileName = "save_backup.json";

	public const int SlotCount = 3;

	public struct SlotSummary
	{
		public bool exists;

		public int heroLevel;

		public int clearedStages;

		public int coin;

		public int jade;

		public string savedAtDisplay;
	}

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

	public static string SlotsDirectory
	{
		get { return Path.Combine(Application.persistentDataPath, "slots"); }
	}

	public static string GetSlotFilePath(int slotIndex)
	{
		int clamped = Mathf.Clamp(slotIndex, 0, SlotCount - 1);
		return Path.Combine(SlotsDirectory, "slot_" + (clamped + 1) + ".json");
	}

	/// <summary>
	/// 将当前活动存档序列化为跨设备 JSON 字符串（供剪贴板导出、多槽位保存与单元测试共用）。
	/// </summary>
	public static string CaptureCurrentSnapshotJson()
	{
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

		return JsonUtility.ToJson(snap, false);
	}

	/// <summary>
	/// 从跨设备 JSON 快照字符串还原并按当前设备密钥重新加密写入 PlayerPrefs。
	/// </summary>
	public static bool ApplySnapshotJson(string json)
	{
		if (string.IsNullOrEmpty(json))
		{
			return false;
		}
		SaveSnapshot snap = JsonUtility.FromJson<SaveSnapshot>(json);
		if (snap == null || snap.formatVersion <= 0 || snap.ints == null || snap.ints.Count == 0)
		{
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
		return true;
	}

	/// <summary>
	/// 读取指定本地槽位（0~2）的存档摘要信息，用于多存档界面展示。
	/// </summary>
	public static SlotSummary GetSlotSummary(int slotIndex)
	{
		SlotSummary summary = default(SlotSummary);
		try
		{
			string path = GetSlotFilePath(slotIndex);
			if (!File.Exists(path))
			{
				return summary;
			}
			string json = File.ReadAllText(path);
			SaveSnapshot snap = JsonUtility.FromJson<SaveSnapshot>(json);
			if (snap == null || snap.ints == null || snap.ints.Count == 0)
			{
				return summary;
			}
			summary.exists = true;
			summary.heroLevel = 1;
			for (int i = 0; i < snap.ints.Count; i++)
			{
				IntEntry e = snap.ints[i];
				if (e == null) continue;
				if (e.k == SaveKeys.HeroLevel) summary.heroLevel = Mathf.Max(1, e.v);
				else if (e.k == SaveKeys.MaxStageIndex) summary.clearedStages = Mathf.Max(0, e.v + 1);
				else if (e.k == SaveKeys.Coin) summary.coin = e.v;
				else if (e.k == SaveKeys.Jade) summary.jade = e.v;
			}
			if (!string.IsNullOrEmpty(snap.exportedAtUtc) && snap.exportedAtUtc.Length >= 16)
			{
				summary.savedAtDisplay = snap.exportedAtUtc.Substring(5, 11).Replace("T", " ");
			}
			else
			{
				summary.savedAtDisplay = string.Empty;
			}
		}
		catch
		{
			summary.exists = false;
		}
		return summary;
	}

	public static bool SaveToSlot(int slotIndex, out string statusMessage, int language)
	{
		try
		{
			if (PlayerPrefs.GetInt("IsContinue") <= 0)
			{
				statusMessage = (language == 1) ? "当前尚无有效存档可写入槽位" : "No active save data to store";
				return false;
			}
			if (!Directory.Exists(SlotsDirectory))
			{
				Directory.CreateDirectory(SlotsDirectory);
			}
			string json = CaptureCurrentSnapshotJson();
			WriteAllTextAtomic(GetSlotFilePath(slotIndex), json);
			statusMessage = (language == 1)
				? ("已保存至存档位 " + (slotIndex + 1))
				: ("Saved to Slot " + (slotIndex + 1));
			return true;
		}
		catch (Exception ex)
		{
			Debug.LogWarning("SaveBackup.SaveToSlot failed: " + ex.Message);
			statusMessage = (language == 1) ? "保存槽位失败" : "Failed to save slot";
			return false;
		}
	}

	public static bool LoadFromSlot(int slotIndex, out string statusMessage, int language)
	{
		try
		{
			string path = GetSlotFilePath(slotIndex);
			if (!File.Exists(path))
			{
				statusMessage = (language == 1)
					? ("存档位 " + (slotIndex + 1) + " 为空")
					: ("Slot " + (slotIndex + 1) + " is empty");
				return false;
			}
			string json = File.ReadAllText(path);
			if (!ApplySnapshotJson(json))
			{
				statusMessage = (language == 1) ? "槽位存档数据无效" : "Invalid slot data";
				return false;
			}
			statusMessage = (language == 1)
				? ("已载入存档位 " + (slotIndex + 1) + "，可点击继续游戏")
				: ("Loaded Slot " + (slotIndex + 1) + "! Ready to Continue");
			return true;
		}
		catch (Exception ex)
		{
			Debug.LogWarning("SaveBackup.LoadFromSlot failed: " + ex.Message);
			statusMessage = (language == 1) ? "读取槽位失败" : "Failed to load slot";
			return false;
		}
	}

	public static bool DeleteSlot(int slotIndex, out string statusMessage, int language)
	{
		try
		{
			string path = GetSlotFilePath(slotIndex);
			if (File.Exists(path))
			{
				File.Delete(path);
			}
			statusMessage = (language == 1)
				? ("已清空存档位 " + (slotIndex + 1))
				: ("Cleared Slot " + (slotIndex + 1));
			return true;
		}
		catch (Exception ex)
		{
			Debug.LogWarning("SaveBackup.DeleteSlot failed: " + ex.Message);
			statusMessage = (language == 1) ? "删除槽位失败" : "Failed to delete slot";
			return false;
		}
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
#if UNITY_STANDALONE_OSX || UNITY_EDITOR_OSX
			System.Diagnostics.ProcessStartInfo psi = new System.Diagnostics.ProcessStartInfo("open")
			{
				UseShellExecute = false
			};
			psi.ArgumentList.Add(dir);
			System.Diagnostics.Process.Start(psi);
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
			string json = CaptureCurrentSnapshotJson();
			WriteAllTextAtomic(BackupFilePath, json);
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
	/// macOS 原子化安全写文件：先写入同目录临时文件再原子替换目标存档，杜绝崩溃或断电导致 JSON 截断损坏。
	/// </summary>
	private static void WriteAllTextAtomic(string targetPath, string content)
	{
		string dir = Path.GetDirectoryName(targetPath);
		if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
		{
			Directory.CreateDirectory(dir);
		}
		string tmpPath = targetPath + ".tmp";
		File.WriteAllText(tmpPath, content, System.Text.Encoding.UTF8);
		if (File.Exists(targetPath))
		{
			File.Replace(tmpPath, targetPath, null);
		}
		else
		{
			File.Move(tmpPath, targetPath);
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
			if (!ApplySnapshotJson(json))
			{
				statusMessage = (language == 1) ? "存档格式无效" : "Invalid backup format";
				return false;
			}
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
