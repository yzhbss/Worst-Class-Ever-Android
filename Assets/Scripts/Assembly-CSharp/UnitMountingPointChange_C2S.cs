using Mirror;

public struct UnitMountingPointChange_C2S : NetworkMessage
{
	public uint RequestID;

	public ulong LocalPlayerUID;

	public ulong UnitUID;

	public MountingPointDataNet MountingPointDataNet;

	public ulong ExpectedParentUID;
}
