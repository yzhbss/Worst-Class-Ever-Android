using Mirror;

public struct Login_S2C : NetworkMessage
{
	public ELoginErrorCode ErrorCode;

	public ulong LobbyCode;

	public bool isTestScene;

	public int HostBuildId;

	public string VersionID;

	public int VersionIndex;

	public uint UIDProtocolVersion;

	public uint RoomAuthVersion { get; set; }
}
