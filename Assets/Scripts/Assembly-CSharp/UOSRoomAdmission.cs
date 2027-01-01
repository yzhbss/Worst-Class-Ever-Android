internal sealed class UOSRoomAdmission
{
	internal string RoomUuid { get; }

	internal bool IsPrivate { get; }

	internal UOSRoomAdmission(string roomUuid, bool isPrivate)
	{
		RoomUuid = roomUuid;
		IsPrivate = isPrivate;
	}
}
