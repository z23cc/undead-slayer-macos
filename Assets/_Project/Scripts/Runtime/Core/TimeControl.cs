using System;

/// <summary>
/// 现实时间差管理工具类：将两个计时槽位（训练/派遣冷却等）的起始时间以二进制时间戳存入 PlayerPrefsX，并提供距今经过分钟数计算。
/// </summary>
public static class TimeControl
{
	private const int MAXWORK = 2;

	public static DateTime[] work_starttime = new DateTime[2];

	public static string[] string_starttime = new string[2];

	public static TimeSpan difference;

	/// <summary>从本地存档读取各计时槽位的二进制时间戳并还原为 DateTime。</summary>
	public static void InitStart()
	{
		string_starttime = PlayerPrefsX.GetStringArray("work_starttime");
		long[] binaryTimestamps = new long[2];
		for (int i = 0; i < 2; i++)
		{
			binaryTimestamps[i] = Convert.ToInt64(string_starttime[i]);
			work_starttime[i] = DateTime.FromBinary(binaryTimestamps[i]);
		}
	}

	/// <summary>将指定计时槽位的起始时间重置为当前系统时间并持久化。</summary>
	public static void SetDelay(int _index)
	{
		string_starttime = PlayerPrefsX.GetStringArray("work_starttime");
		work_starttime[_index] = DateTime.Now;
		string_starttime[_index] = work_starttime[_index].ToBinary().ToString();
		PlayerPrefsX.SetStringArray("work_starttime", string_starttime);
	}

	/// <summary>将全部计时槽位重置为当前系统时间并覆盖保存。</summary>
	public static void EraseAll()
	{
		string_starttime = new string[2];
		work_starttime = new DateTime[2];
		for (int i = 0; i < 2; i++)
		{
			work_starttime[i] = DateTime.Now;
			string_starttime[i] = work_starttime[i].ToBinary().ToString();
		}
		PlayerPrefsX.SetStringArray("work_starttime", string_starttime);
	}

	/// <summary>计算指定槽位自起始时间至今经过的整分钟数，结果钳制在 [0, 10000] 区间内。</summary>
	public static int SubtractDelay(int _index)
	{
		if (SinglePlayerBalance.Enabled)
		{
			return 10000;
		}
		difference = DateTime.Now.Subtract(work_starttime[_index]);
		int elapsedMinutes = 0;
		if (difference.TotalMinutes > 10000.0)
		{
			return 10000;
		}
		if (difference.TotalMinutes < 0.0)
		{
			return 0;
		}
		elapsedMinutes = (int)difference.TotalMinutes;
		return elapsedMinutes;
	}

	/// <summary>退出游戏时将内存中的计时起点序列化写回 PlayerPrefsX。</summary>
	private static void GameQuit()
	{
		for (int i = 0; i < 2; i++)
		{
			string_starttime[i] = work_starttime[i].ToBinary().ToString();
		}
		PlayerPrefsX.SetStringArray("work_starttime", string_starttime);
	}
}
