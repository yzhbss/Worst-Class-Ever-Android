using Mirror;

public struct UnitMountingPointChange_S2C : NetworkMessage
{
	public uint RequestID;

	public ulong RequesterUID;

	public ulong LocalPlayerUID;

	public ulong UnitUID;

	public MountingPointDataNet MountingPointDataNet;

	public MountingPointDataNet DrawerReturnMount;
}
