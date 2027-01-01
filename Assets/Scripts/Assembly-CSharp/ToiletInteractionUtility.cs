public static class ToiletInteractionUtility
{
	public static bool CanInteract(Unit user, Unit target)
	{
		if (user == null || target == null || !user.isActived || !target.isActived || user.IsDead || user.IsStun || user.BodyActionsBlocked || user.transform == null || target.transform == null)
		{
			return false;
		}
		return true;
	}

	public static bool IsHeldBy(Unit item, Unit user)
	{
		if (item == null || user == null || !item.isActived)
		{
			return false;
		}
		MountingPointDataNet mountingPointNet = item.GetData<RoleData>().NetData.MountingPointNet;
		EUnitPartType eUnitPartType = ((item.GetComponent<PlungerComponent>() == null) ? EUnitPartType.HandPosition : EUnitPartType.StudentSnake);
		if (mountingPointNet.HaveValue && mountingPointNet.MountingUID == user.UID)
		{
			return mountingPointNet.MountingPoint == eUnitPartType;
		}
		return false;
	}

	public static void Request(Unit target, Unit user, ToiletOperation operation, Unit item = null)
	{
		ToiletRequest_C2S toiletRequest_C2S = new ToiletRequest_C2S
		{
			unitUID = target.UID,
			userUID = user.UID,
			itemUID = (item?.UID ?? 0),
			operation = operation
		};
		if (MonoSingletonT<NetManager>.Instance.IsHost())
		{
			MonoSingletonT<RoomManager>.Instance.GetUnitMessageHandler().OnToiletRequest(null, toiletRequest_C2S);
		}
		else
		{
			MonoSingletonT<RoomManager>.Instance.SendToServer(toiletRequest_C2S);
		}
	}
}
