using Mirror;

public struct FlashlightStateRequest_C2S : NetworkMessage
{
	public ulong unitUID;

	public ulong teacherUID;

	public bool active;
}
