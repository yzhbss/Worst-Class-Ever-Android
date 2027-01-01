using Mirror;
using UnityEngine;

public struct StudentReleaseMessageResponse_S2C : NetworkMessage
{
	public bool teacherRequestedDrop;

	public ulong rescuerUID;

	public ulong pliersUID;

	public double recentRescuePenaltyUntil;

	public ulong teacherUID;

	public ulong studentUID;

	public ulong pillarUID;

	public uint pillarBindingVersion;

	public bool hasReleasePosition;

	public Vector3 releasePosition;

	public bool releaseBlocked;

	public bool hasReleaseYaw;

	public float releaseYaw;
}
