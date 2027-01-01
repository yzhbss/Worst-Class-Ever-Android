using Mirror;

public struct PlaygroundBroadcastRequest_C2S : NetworkMessage
{
	public ulong pillarUID;

	public ulong playerUID;

	public uint expectedVersion;
}
