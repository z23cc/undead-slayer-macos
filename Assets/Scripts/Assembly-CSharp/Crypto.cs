using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

/// <summary>
/// 本地存档加解密与货币读写工具类，基于设备标识与 AES-CBC 保护 PlayerPrefs 中的整型和字符串键值。
/// </summary>
public static class Crypto
{
	private static string KEY = "anjueolh";

	private static string IV = "45287112549354892144548565456541";

	private static string deviceid = "abcdefgh";

	public static long memberNo;

	public static int gameNo;

	/// <summary>
	/// 使用当前设备唯一标识符派生 8 字节基础密钥前缀。
	/// </summary>
	public static void Init()
	{
		deviceid = SystemInfo.deviceUniqueIdentifier ?? string.Empty;
		deviceid += "somissu2";
		KEY = deviceid.Substring(0, 8);
	}

	/// <summary>
	/// 设置平台游戏编号。
	/// </summary>
	public static void SetGameNo(int _gameNo)
	{
		gameNo = _gameNo;
	}

	/// <summary>
	/// 将逻辑坐标下的矩形按 2 倍缩放（适配 Retina/高清 GUI 坐标系）。
	/// </summary>
	public static Rect Rect2(float _posx, float _posy, float _width, float _height)
	{
		return new Rect(_posx * 2f, _posy * 2f, _width * 2f, _height * 2f);
	}

	/// <summary>
	/// 增减玩家货币余额（_jade 为 true 时操作玉石键 "n24"，为 false 时操作金币键 "n17"）；余额不足时返回 false。
	/// </summary>
	public static bool Property_change(int _value, bool _jade)
	{
		int currentBalance = 0;
		// n17: 金币, n24: 玉石
		currentBalance = ((!_jade) ? Load_int_key("n17") : Load_int_key("n24"));
		if (_value < 0 && currentBalance < _value * -1)
		{
			return false;
		}
		if (_jade)
		{
			Save_int_key("n24", currentBalance + _value);
		}
		else
		{
			Save_int_key("n17", currentBalance + _value);
		}
		return true;
	}

	/// <summary>
	/// 将整型值用由键名派生的 16 字节 AES 密钥加密后写入 PlayerPrefs。
	/// </summary>
	public static void Save_int_key(string _kind, int _key_int)
	{
		string keySuffixSource = _kind + "hideahidea";
		string encryptedValue = EncryptString(_key_int.ToString(), KEY + keySuffixSource.Substring(0, 8), IV);
		PlayerPrefs.SetString(_kind, encryptedValue);
	}

	/// <summary>
	/// 从 PlayerPrefs 读取并解密整型存档值；缺失或解析失败时返回 0。
	/// </summary>
	public static int Load_int_key(string _kind)
	{
		string keySuffixSource = _kind + "hideahidea";
		string storedValue = PlayerPrefs.GetString(_kind);
		if (string.IsNullOrEmpty(storedValue))
		{
			return 0;
		}
		storedValue = DecryptRJ256(Decode(storedValue), KEY + keySuffixSource.Substring(0, 8), IV);
		int parsed;
		return int.TryParse(storedValue, out parsed) ? parsed : 0;
	}

	/// <summary>
	/// 将字符串值用由键名派生的 AES 密钥加密后写入 PlayerPrefs。
	/// </summary>
	public static void Save_string_key(string _kind, string _key_string)
	{
		string keySuffixSource = _kind + "hideahidea";
		string encryptedValue = EncryptString(_key_string, KEY + keySuffixSource.Substring(0, 8), IV);
		PlayerPrefs.SetString(_kind, encryptedValue);
	}

	/// <summary>
	/// 从 PlayerPrefs 读取并解密字符串存档值；不存在时返回空字符串。
	/// </summary>
	public static string Load_string_key(string _kind)
	{
		string keySuffixSource = _kind + "hideahidea";
		string storedValue = PlayerPrefs.GetString(_kind);
		if (string.IsNullOrEmpty(storedValue))
		{
			return string.Empty;
		}
		return DecryptRJ256(Decode(storedValue), KEY + keySuffixSource.Substring(0, 8), IV);
	}

	/// <summary>
	/// 将 Base64 密文字符串解码为字节数组；输入非法时返回 null。
	/// </summary>
	public static byte[] Decode(string str)
	{
		if (string.IsNullOrEmpty(str))
		{
			return null;
		}
		try
		{
			return Convert.FromBase64String(str);
		}
		catch (Exception ex)
		{
			Debug.LogWarning("Crypto.Decode error: " + ex.Message);
			return null;
		}
	}

	/// <summary>
	/// 使用 AES-CBC 模式解密密文字节数组并返回明文首行；密文损坏或密钥不匹配时安全返回空字符串。
	/// </summary>
	public static string DecryptRJ256(byte[] cypher, string KeyString, string IVString)
	{
		if (cypher == null || cypher.Length == 0)
		{
			return string.Empty;
		}
		try
		{
			byte[] keyBytes = Encoding.UTF8.GetBytes(KeyString);
			byte[] ivBytes = Encoding.UTF8.GetBytes(IVString.Substring(0, 16));
			using (Aes aes = Aes.Create())
			{
				aes.Mode = CipherMode.CBC;
				aes.Key = keyBytes;
				aes.IV = ivBytes;
				using (MemoryStream stream = new MemoryStream(cypher))
				using (CryptoStream cryptoStream = new CryptoStream(stream, aes.CreateDecryptor(keyBytes, ivBytes), CryptoStreamMode.Read))
				using (StreamReader streamReader = new StreamReader(cryptoStream))
				{
					return streamReader.ReadLine() ?? string.Empty;
				}
			}
		}
		catch (Exception ex)
		{
			Debug.LogWarning("Crypto.DecryptRJ256 error: " + ex.Message);
			return string.Empty;
		}
	}

	/// <summary>
	/// 使用 AES-CBC 模式加密明文字符串并编码为 Base64 返回；异常时记录警告并返回 null。
	/// </summary>
	public static string EncryptString(string message, string KeyString, string IVString)
	{
		byte[] keyBytes = Encoding.UTF8.GetBytes(KeyString);
		byte[] ivBytes = Encoding.UTF8.GetBytes(IVString.Substring(0, 16));
		try
		{
			using (Aes aes = Aes.Create())
			{
				aes.Mode = CipherMode.CBC;
				aes.Key = keyBytes;
				aes.IV = ivBytes;
				using (MemoryStream memoryStream = new MemoryStream())
				{
					using (CryptoStream cryptoStream = new CryptoStream(memoryStream, aes.CreateEncryptor(keyBytes, ivBytes), CryptoStreamMode.Write))
					using (StreamWriter streamWriter = new StreamWriter(cryptoStream))
					{
						streamWriter.Write(message);
					}
					return Convert.ToBase64String(memoryStream.ToArray());
				}
			}
		}
		catch (Exception ex)
		{
			Debug.LogWarning("Crypto.EncryptString error: " + ex.Message);
			return null;
		}
	}
}
