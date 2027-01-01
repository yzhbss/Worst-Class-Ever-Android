using System.Collections.Generic;
using Mirror;

public struct ClassSettingCreatedMessageResponse_S2C : NetworkMessage
{
	public ulong settingUID;

	public int offset;

	public int total;

	public List<ClassroomUnitSpawn> entries;
}
