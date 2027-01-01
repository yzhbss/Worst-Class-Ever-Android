using Mirror;

public struct ElevatorPreviewReady_C2S : NetworkMessage
{
	public ulong unitUID;

	public uint trip;

	public bool failed;
}
