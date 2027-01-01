using System;

public static class EdgegapRoomInvite
{
	public const string LaunchArgument = "+edgegap_join";

	public const int ShortCodeLength = 8;

	public static string NotConfiguredMessage => SingletonT<LocalizationMgr>.Instance.GetText("RoomError_EdgegapNotConfigured");

	public static bool IsValidShareCode(string shareCode)
	{
		if (shareCode == null || shareCode.Length != 8)
		{
			return false;
		}
		foreach (char c in shareCode)
		{
			char c2 = ((c >= 'a' && c <= 'z') ? ((char)(c - 97 + 65)) : c);
			if ((c2 < 'A' || c2 > 'H') && (c2 < 'J' || c2 > 'N') && (c2 < 'P' || c2 > 'Z') && (c2 < '2' || c2 > '9'))
			{
				return false;
			}
		}
		return true;
	}

	public static bool TryNormalizeShareCode(string value, out string shareCode)
	{
		shareCode = string.Empty;
		if (!IsValidShareCode(value))
		{
			return false;
		}
		shareCode = value.ToUpperInvariant();
		return true;
	}

	public static bool TryEncode(string shareCode, out string invitation)
	{
		invitation = string.Empty;
		if (!TryNormalizeShareCode(shareCode, out var shareCode2))
		{
			return false;
		}
		invitation = "+edgegap_join " + shareCode2;
		return true;
	}

	public static bool TryDecode(string invitation, out string shareCode)
	{
		shareCode = string.Empty;
		string text = "+edgegap_join ";
		if (invitation == null || invitation.Length != text.Length + 8 || !invitation.StartsWith(text, StringComparison.Ordinal))
		{
			return false;
		}
		if (!TryNormalizeShareCode(invitation.Substring(text.Length), out shareCode))
		{
			return false;
		}
		return true;
	}
}
