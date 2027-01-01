using System.Collections.Generic;
using Mirror;

public struct ClassroomStateChangeMessageResponse_S2C : NetworkMessage
{
	public EClassroomState state;

	public ClassroomPhaseClock clock;

	public bool debugUseTargetScore1000;

	public int currentFloor;

	public ulong ringUID;

	public List<StudentBodyMeshData> studentBodyMeshes;
}
