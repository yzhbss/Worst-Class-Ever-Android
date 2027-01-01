using Mirror;

public struct ChangeAnimCrossFadeMessageRequest_C2S : NetworkMessage
{
	public ulong unitUID;

	public string stateID;

	public float duration;
}
