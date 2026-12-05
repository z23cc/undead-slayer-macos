using System;
using System.Text;
using UnityEngine;

/// <summary>
/// PlayerPrefs 扩展持久化工具类，支持 Vector3 以及 bool/int/float/string 数组的序列化存取；
/// 其中 int 数组通过 Crypto 进行加密持久化，其余类型直接读写 PlayerPrefs。
/// </summary>
public static class PlayerPrefsX
{
	/// <summary>
	/// 将 Vector3 按 3 元 float 数组存入 PlayerPrefs。
	/// </summary>
	public static bool SetVector3(string key, Vector3 vector)
	{
		return SetFloatArray(key, vector.x, vector.y, vector.z);
	}

	/// <summary>
	/// 从 PlayerPrefs 读取 Vector3，若数据缺失或分量不足 3 个则返回 Vector3.zero。
	/// </summary>
	public static Vector3 GetVector3(string key)
	{
		float[] components = GetFloatArray(key);
		if (components.Length < 3)
		{
			return Vector3.zero;
		}
		return new Vector3(components[0], components[1], components[2]);
	}

	/// <summary>
	/// 将 bool 数组以 '|' 分隔拼接并写入 PlayerPrefs。
	/// </summary>
	public static bool SetBoolArray(string key, params bool[] boolArray)
	{
		if (boolArray.Length == 0)
		{
			return false;
		}
		StringBuilder serializedBuilder = new StringBuilder();
		for (int i = 0; i < boolArray.Length - 1; i++)
		{
			serializedBuilder.Append(boolArray[i]).Append("|");
		}
		serializedBuilder.Append(boolArray[boolArray.Length - 1]);
		try
		{
			PlayerPrefs.SetString(key, serializedBuilder.ToString());
		}
		catch
		{
			return false;
		}
		return true;
	}

	/// <summary>
	/// 从 PlayerPrefs 读取以 '|' 分隔的 bool 数组，键不存在时返回空数组。
	/// </summary>
	public static bool[] GetBoolArray(string key)
	{
		if (PlayerPrefs.HasKey(key))
		{
			string[] tokens = PlayerPrefs.GetString(key).Split("|"[0]);
			bool[] values = new bool[tokens.Length];
			for (int i = 0; i < tokens.Length; i++)
			{
				values[i] = Convert.ToBoolean(tokens[i]);
			}
			return values;
		}
		return new bool[0];
	}

	/// <summary>
	/// 读取 bool 数组，键不存在时返回指定长度并以 defaultValue 填充的默认数组。
	/// </summary>
	public static bool[] GetBoolArray(string key, bool defaultValue, int defaultSize)
	{
		if (PlayerPrefs.HasKey(key))
		{
			return GetBoolArray(key);
		}
		bool[] defaultValues = new bool[defaultSize];
		for (int i = 0; i < defaultSize; i++)
		{
			defaultValues[i] = defaultValue;
		}
		return defaultValues;
	}

	/// <summary>
	/// 将 int 数组以 '|' 分隔拼接后通过 Crypto 加密保存，用于存档数值防篡改。
	/// </summary>
	public static bool SetIntArray(string key, params int[] intArray)
	{
		if (intArray.Length == 0)
		{
			return false;
		}
		StringBuilder serializedBuilder = new StringBuilder();
		for (int i = 0; i < intArray.Length - 1; i++)
		{
			serializedBuilder.Append(intArray[i]).Append("|");
		}
		serializedBuilder.Append(intArray[intArray.Length - 1]);
		try
		{
			// 整型存档数组走 Crypto 加密通道
			Crypto.Save_string_key(key, serializedBuilder.ToString());
		}
		catch
		{
			return false;
		}
		return true;
	}

	/// <summary>
	/// 通过 Crypto 解密并解析以 '|' 分隔的 int 数组，键不存在时返回空数组。
	/// </summary>
	public static int[] GetIntArray(string key)
	{
		if (PlayerPrefs.HasKey(key))
		{
			string[] tokens = Crypto.Load_string_key(key).Split("|"[0]);
			int[] values = new int[tokens.Length];
			for (int i = 0; i < tokens.Length; i++)
			{
				values[i] = Convert.ToInt32(tokens[i]);
			}
			return values;
		}
		return new int[0];
	}

	/// <summary>
	/// 读取加密 int 数组，键不存在时返回指定长度并以 defaultValue 填充的默认数组。
	/// </summary>
	public static int[] GetIntArray(string key, int defaultValue, int defaultSize)
	{
		if (PlayerPrefs.HasKey(key))
		{
			return GetIntArray(key);
		}
		int[] defaultValues = new int[defaultSize];
		for (int i = 0; i < defaultSize; i++)
		{
			defaultValues[i] = defaultValue;
		}
		return defaultValues;
	}

	/// <summary>
	/// 将 float 数组以 '|' 分隔拼接并写入 PlayerPrefs。
	/// </summary>
	public static bool SetFloatArray(string key, params float[] floatArray)
	{
		if (floatArray.Length == 0)
		{
			return false;
		}
		StringBuilder serializedBuilder = new StringBuilder();
		for (int i = 0; i < floatArray.Length - 1; i++)
		{
			serializedBuilder.Append(floatArray[i]).Append("|");
		}
		serializedBuilder.Append(floatArray[floatArray.Length - 1]);
		try
		{
			PlayerPrefs.SetString(key, serializedBuilder.ToString());
		}
		catch
		{
			return false;
		}
		return true;
	}

	/// <summary>
	/// 从 PlayerPrefs 读取以 '|' 分隔的 float 数组，键不存在时返回空数组。
	/// </summary>
	public static float[] GetFloatArray(string key)
	{
		if (PlayerPrefs.HasKey(key))
		{
			string[] tokens = PlayerPrefs.GetString(key).Split("|"[0]);
			float[] values = new float[tokens.Length];
			for (int i = 0; i < tokens.Length; i++)
			{
				values[i] = Convert.ToSingle(tokens[i]);
			}
			return values;
		}
		return new float[0];
	}

	/// <summary>
	/// 读取 float 数组，键不存在时返回指定长度并以 defaultValue 填充的默认数组。
	/// </summary>
	public static float[] GetFloatArray(string key, float defaultValue, int defaultSize)
	{
		if (PlayerPrefs.HasKey(key))
		{
			return GetFloatArray(key);
		}
		float[] defaultValues = new float[defaultSize];
		for (int i = 0; i < defaultSize; i++)
		{
			defaultValues[i] = defaultValue;
		}
		return defaultValues;
	}

	/// <summary>
	/// 使用指定分隔符将字符串数组拼接写入 PlayerPrefs。
	/// </summary>
	public static bool SetStringArray(string key, char separator, params string[] stringArray)
	{
		if (stringArray.Length == 0)
		{
			return false;
		}
		try
		{
			PlayerPrefs.SetString(key, string.Join(separator.ToString(), stringArray));
		}
		catch
		{
			return false;
		}
		return true;
	}

	/// <summary>
	/// 使用换行符 '\n' 作为默认分隔符保存字符串数组。
	/// </summary>
	public static bool SetStringArray(string key, params string[] stringArray)
	{
		if (!SetStringArray(key, "\n"[0], stringArray))
		{
			return false;
		}
		return true;
	}

	/// <summary>
	/// 按指定分隔符从 PlayerPrefs 读取字符串数组，键不存在时返回空数组。
	/// </summary>
	public static string[] GetStringArray(string key, char separator)
	{
		if (PlayerPrefs.HasKey(key))
		{
			return PlayerPrefs.GetString(key).Split(separator);
		}
		return new string[0];
	}

	/// <summary>
	/// 按默认换行符 '\n' 从 PlayerPrefs 读取字符串数组，键不存在时返回空数组。
	/// </summary>
	public static string[] GetStringArray(string key)
	{
		if (PlayerPrefs.HasKey(key))
		{
			return PlayerPrefs.GetString(key).Split("\n"[0]);
		}
		return new string[0];
	}

	/// <summary>
	/// 按指定分隔符读取字符串数组，键不存在时返回指定长度并以 defaultValue 填充的默认数组。
	/// </summary>
	public static string[] GetStringArray(string key, char separator, string defaultValue, int defaultSize)
	{
		if (PlayerPrefs.HasKey(key))
		{
			return PlayerPrefs.GetString(key).Split(separator);
		}
		string[] defaultValues = new string[defaultSize];
		for (int i = 0; i < defaultSize; i++)
		{
			defaultValues[i] = defaultValue;
		}
		return defaultValues;
	}

	/// <summary>
	/// 按默认换行符 '\n' 读取字符串数组，键不存在时返回填充了默认值的数组。
	/// </summary>
	public static string[] GetStringArray(string key, string defaultValue, int defaultSize)
	{
		return GetStringArray(key, "\n"[0], defaultValue, defaultSize);
	}
}
