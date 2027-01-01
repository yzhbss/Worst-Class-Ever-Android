using System;

public readonly struct SteamRoundContext
{
	public readonly Guid RoundId;

	public readonly int Floor;

	public readonly int StartingPlayers;

	public readonly bool? PrivateRoom;

	public readonly bool IsCustom;

	public readonly SteamTelemetryTeacher Teacher;

	public readonly bool IsLan;

	public SteamRoundContext(Guid roundId, int floor, int players, bool? privateRoom, bool isCustom, SteamTelemetryTeacher teacher, bool isLan = false)
	{
		RoundId = roundId;
		Floor = floor;
		StartingPlayers = players;
		PrivateRoom = privateRoom;
		IsCustom = isCustom;
		Teacher = teacher;
		IsLan = isLan;
	}
}
