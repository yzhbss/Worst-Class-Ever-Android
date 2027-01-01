using System;

internal static class EdgegapPopupText
{
	internal static string StartupKey(Exception error)
	{
		if (error is TimeoutException)
		{
			return "RoomError_ConnectionTimeout";
		}
		switch ((error as EdgegapApiException)?.Code)
		{
		case "ALREADY_CONNECTED":
			return "RoomError_EdgegapAlreadyConnected";
		case "PLAYER_ROOM_EXISTS":
			return "RoomError_EdgegapPlayerRoomExists";
		case "ROOM_CREATE_RATE_LIMITED":
			return "RoomError_EdgegapCreateRateLimited";
		case "CONNECTION_CONFIRMATION_INVALID":
			return "RoomError_EdgegapConfirmation";
		case "BACKEND_UNREACHABLE":
			return "RoomError_EdgegapUnreachable";
		case "REQUEST_TIMEOUT":
		case "ALLOCATION_TIMEOUT":
			return "RoomError_ConnectionTimeout";
		case "STEAM_SESSION_CHANGED":
			return "RoomTips_CloudSteamChanged";
		case "AUTH_IDENTITY_MISMATCH":
		case "API_CREDENTIAL_REQUIRED":
		case "INVALID_API_CREDENTIAL":
		case "INVALID_API_SESSION":
		case "API_SESSION_REQUIRED":
			return "RoomTips_CloudUnauthorized";
		case "STEAM_NOT_INITIALIZED":
		case "STEAM_UNAVAILABLE":
			return "RoomTips_CallbackPumpActive";
		case "AUTH_QUEUE_FULL":
		case "AUTH_QUEUE_TIMEOUT":
		case "AUTH_CAPACITY":
			return "RoomTips_CloudUnavailable";
		case "ROOM_FULL":
			return "RoomError_Full";
		case "ROOM_PLAYER_LIMIT_EXCEEDED":
			return "RoomTips_RoomPlayerLimitExceeded";
		case "ROOM_CLOSED":
			return "RoomError_NotFoundOrClosed";
		case "ROOM_UNAVAILABLE":
		case "ROOM_STATE_CONFLICT":
			return "RoomError_RoomUnavailable";
		default:
			return "RoomError_EdgegapGeneric";
		}
	}

	internal static string SettingsKey(Exception error)
	{
		string text = (error as EdgegapApiException)?.Code;
		if (!(text == "ROOM_PLAYER_LIMIT_EXCEEDED"))
		{
			if (text == "ROOM_FULL")
			{
				return "RoomError_Full";
			}
			return "RoomTips_UpdateRoomInfoFail";
		}
		return "RoomTips_RoomPlayerLimitExceeded";
	}

	internal static string Format(string messageKey, Exception error = null)
	{
		string text = null;
		if (error is EdgegapApiException ex)
		{
			text = ex.Code;
			if (ex.StatusCode >= 100 && ex.StatusCode <= 599)
			{
				text += $" (HTTP {ex.StatusCode})";
			}
		}
		return FormatMessage(messageKey, text);
	}

	internal static string FormatCode(string messageKey, Enum code)
	{
		return FormatMessage(messageKey, code?.ToString());
	}

	private static string FormatMessage(string messageKey, string code)
	{
		LocalizationMgr instance = SingletonT<LocalizationMgr>.Instance;
		string text = instance.GetText(messageKey);
		if (string.IsNullOrEmpty(code))
		{
			return text;
		}
		return string.Format(instance.GetText("RoomError_EdgegapWithCode"), text, code);
	}
}
