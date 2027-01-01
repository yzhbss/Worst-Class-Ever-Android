using Mirror;
using UnityEngine;

public struct ChalkHitRequest_C2S : NetworkMessage
{
	public EStunType StunType;

	public ulong TeacherUID;

	public ulong UnitUID;

	public Vector3 Position;

	public ulong ChalkUID;

	public float HorizontalSlashStunReduction;
}
