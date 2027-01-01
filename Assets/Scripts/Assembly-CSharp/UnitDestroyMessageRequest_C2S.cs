using Mirror;

public struct UnitDestroyMessageRequest_C2S : NetworkMessage
{
	public ulong unitUID;

	public bool nextFrameBack;
}
