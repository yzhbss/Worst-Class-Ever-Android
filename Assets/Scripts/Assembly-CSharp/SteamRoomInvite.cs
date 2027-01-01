using System;
using System.Globalization;
using System.Security.Cryptography;

public static class SteamRoomInvite
{
	public const string LaunchArgument = "+join_steam";

	private const string mAddressAlphabet = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz";

	private const string mSecretAlphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

	public static string CreateSecret()
	{
		byte[] array = new byte[8];
		using (RandomNumberGenerator randomNumberGenerator = RandomNumberGenerator.Create())
		{
			randomNumberGenerator.GetBytes(array);
		}
		char[] array2 = new char[8];
		for (int i = 0; i < array2.Length; i++)
		{
			array2[i] = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789"[array[i] & 0x1F];
		}
		return new string(array2);
	}

	public static bool IsValidSecret(string secret)
	{
		if (secret == null || secret.Length != 8)
		{
			return false;
		}
		for (int i = 0; i < secret.Length; i++)
		{
			if ("ABCDEFGHJKLMNPQRSTUVWXYZ23456789".IndexOf(secret[i]) < 0)
			{
				return false;
			}
		}
		return true;
	}

	public static bool Matches(string expected, string supplied)
	{
		if (!IsValidSecret(expected) || supplied == null || supplied.Length != 8)
		{
			return false;
		}
		int num = 0;
		for (int i = 0; i < 8; i++)
		{
			num |= expected[i] ^ supplied[i];
		}
		return num == 0;
	}

	public static string GetShareCode(ulong lobbyId, bool isPrivate, string secret)
	{
		if (lobbyId == 0L || (isPrivate && !IsValidSecret(secret)))
		{
			return string.Empty;
		}
		if (!isPrivate)
		{
			return "ST_" + lobbyId.ToString(CultureInfo.InvariantCulture);
		}
		char[] array = new char[11];
		int num = array.Length;
		do
		{
			array[--num] = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz"[(int)(lobbyId % 62)];
			lobbyId /= 62;
		}
		while (lobbyId != 0L);
		return "ST_" + new string(array, num, array.Length - num) + "_" + secret;
	}

	public static bool TryParse(string code, out ulong lobbyId, out string secret)
	{
		lobbyId = 0uL;
		secret = string.Empty;
		if (string.IsNullOrWhiteSpace(code) || code.Length > 64)
		{
			return false;
		}
		string text = code.Trim();
		if (text.StartsWith("ST_", StringComparison.OrdinalIgnoreCase))
		{
			text = text.Substring(3);
		}
		int num = text.IndexOf('_');
		if (num < 0)
		{
			if (text.Length <= 20 && ulong.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out lobbyId))
			{
				return lobbyId != 0;
			}
			return false;
		}
		if (num < 1 || num > 11 || text.Length != num + 9 || text[0] == '0')
		{
			return false;
		}
		string text2 = text.Substring(num + 1).ToUpperInvariant();
		if (!IsValidSecret(text2))
		{
			return false;
		}
		ulong num2 = 0uL;
		for (int i = 0; i < num; i++)
		{
			int num3 = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz".IndexOf(text[i]);
			if (num3 < 0 || num2 > (ulong)(-1L - (long)num3) / 62uL)
			{
				return false;
			}
			num2 = num2 * 62 + (ulong)num3;
		}
		if (num2 == 0L)
		{
			return false;
		}
		lobbyId = num2;
		secret = text2;
		return true;
	}
}
