using Mirror;

public struct PlaygroundBroadcastState_S2C : NetworkMessage
{
	public ulong pillarUID;

	public uint version;

	public byte musicIndex;

	public bool playButton;
}
