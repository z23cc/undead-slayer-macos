using System;
using System.IO;
using UnityEngine;

/// <summary>
/// 本地消费与内购日志记录静态工具类，负责在持久化目录下创建并按时间戳追加写入 purchaselog.txt。
/// </summary>
public static class PurchaseLog
{
	/// <summary>
	/// 初始化或追加换行分隔符至本地消费日志文件。
	/// </summary>
	public static void FileCreat()
	{
		using (StreamWriter logWriter = new StreamWriter(Application.persistentDataPath + "/purchaselog.txt", true))
		{
			logWriter.WriteLine("\r\n");
		}
	}

	/// <summary>
	/// 将带当前本地时间戳的消费记录条目追加写入 purchaselog.txt。
	/// </summary>
	public static void LogOn(string _log)
	{
		using (StreamWriter logWriter = new StreamWriter(Application.persistentDataPath + "/purchaselog.txt", true))
		{
			logWriter.WriteLine(DateTime.Now.ToString() + "\r\n\t\t" + _log + "\r\n");
		}
	}
}
