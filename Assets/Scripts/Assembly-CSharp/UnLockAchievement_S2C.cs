using Mirror;

public struct UnLockAchievement_S2C : NetworkMessage
{
	public ulong SteamID;

	public string Key;

	public ulong PlayerUID;
}
