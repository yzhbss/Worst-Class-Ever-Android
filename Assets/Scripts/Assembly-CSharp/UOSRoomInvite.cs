using System;
using System.Security.Cryptography;

internal static class UOSRoomInvite
{
	internal const string LaunchArgument = "+connect_uos";

	private const int CodeLength = 6;

	internal static string CreateJoinCode()
	{
		byte[] array = new byte[16];
		char[] array2 = new char[6];
		int num = 0;
		using (RandomNumberGenerator randomNumberGenerator = RandomNumberGenerator.Create())
		{
			while (num < array2.Length)
			{
				randomNumberGenerator.GetBytes(array);
				byte[] array3 = array;
				foreach (byte b in array3)
				{
					if (b < 252)
					{
						array2[num++] = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789"[b % "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789".Length];
						if (num == array2.Length)
						{
							break;
						}
					}
				}
			}
		}
		return new string(array2);
	}

	internal static bool IsValidJoinCode(string value, bool allowEmpty = false)
	{
		if (string.IsNullOrEmpty(value))
		{
			return allowEmpty;
		}
		if (value.Length != 6)
		{
			return false;
		}
		foreach (char c in value)
		{
			if ((c < '0' || c > '9') && (c < 'A' || c > 'Z'))
			{
				return false;
			}
		}
		return true;
	}

	internal static string GetShareCode(string roomCode, bool isPrivate, string joinCode)
	{
		if (!IsRoomCode(roomCode) || (isPrivate && !IsValidJoinCode(joinCode)))
		{
			return string.Empty;
		}
		if (!isPrivate)
		{
			return roomCode;
		}
		return roomCode + joinCode;
	}

	internal static bool TryParseShareCode(string input, out string roomCode, out string joinCode)
	{
		roomCode = (joinCode = null);
		if (input == null)
		{
			return false;
		}
		string text = input.Trim();
		if (IsRoomCode(text))
		{
			roomCode = text;
			joinCode = string.Empty;
			return true;
		}
		if (text.Length != 12)
		{
			return false;
		}
		string text2 = text.Substring(0, 6);
		string text3 = text.Substring(6);
		if (!IsRoomCode(text2) || !IsRoomCode(text3))
		{
			return false;
		}
		roomCode = text2;
		joinCode = text3.ToUpperInvariant();
		return true;
	}

	internal static bool TryEncode(string roomUuid, string roomCode, string joinCode, out string invitation)
	{
		invitation = null;
		if (!Guid.TryParse(roomUuid, out var result) || result == Guid.Empty || !IsRoomCode(roomCode) || !IsValidJoinCode(joinCode, allowEmpty: true))
		{
			return false;
		}
		invitation = "+connect_uos 1:" + result.ToString("N") + ":" + roomCode + ":" + joinCode;
		return true;
	}

	internal static bool TryDecode(string invitation, out string roomUuid, out string roomCode, out string joinCode)
	{
		roomUuid = (roomCode = (joinCode = null));
		string text = "+connect_uos ";
		if (invitation == null || invitation.Length > 100 || !invitation.StartsWith(text, StringComparison.Ordinal))
		{
			return false;
		}
		string[] array = invitation.Substring(text.Length).Split(':');
		if (array.Length != 4 || array[0] != "1" || !Guid.TryParseExact(array[1], "N", out var result) || result == Guid.Empty || !IsRoomCode(array[2]) || !IsValidJoinCode(array[3], allowEmpty: true))
		{
			return false;
		}
		roomUuid = result.ToString("D");
		roomCode = array[2];
		joinCode = array[3];
		return true;
	}

	private static bool IsRoomCode(string code)
	{
		if (code == null || code.Length != 6)
		{
			return false;
		}
		foreach (char c in code)
		{
			if ((c < 'A' || c > 'Z') && (c < 'a' || c > 'z') && (c < '0' || c > '9'))
			{
				return false;
			}
		}
		return true;
	}
}
