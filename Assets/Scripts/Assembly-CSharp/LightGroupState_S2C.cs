using Mirror;

public struct LightGroupState_S2C : NetworkMessage
{
	public ulong unitUID;

	public uint version;

	public bool isOn;
}
