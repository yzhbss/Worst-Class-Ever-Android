using System;

public sealed class SteamLobbyRoomException : InvalidOperationException
{
	public string Code { get; }

	internal string TelemetryCode { get; }

	public long HttpStatusCode { get; }

	public string RoomUuid { get; }

	public bool CleanupFailed { get; }

	internal SteamLobbyRoomException(string code, long httpStatusCode, string message, string roomUuid = null, bool cleanupFailed = false, string telemetryCode = null)
		: base(message)
	{
		Code = code;
		TelemetryCode = telemetryCode ?? code;
		HttpStatusCode = httpStatusCode;
		RoomUuid = roomUuid;
		CleanupFailed = cleanupFailed;
	}
}
