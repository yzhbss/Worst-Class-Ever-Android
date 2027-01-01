using System;
using UnityEngine;
using cfg;

public sealed class FakeClassBellComponent : HandheldDeviceComponent, IServerConsumedItem, IUnitComponent, IComponent, IRecycle, IDisposable
{
	public override void OnItemUseSuccess(Unit user, EStudentItemUseType useType)
	{
		if (useType == EStudentItemUseType.Type1 && user.isLocalPlayer)
		{
			user.GetComponent<StudentItemUseComponent>().StopUseItem(infiniteDura: false, stopUseAction: false);
			if (NetRuntime.IsServer)
			{
				TryRing(user);
				return;
			}
			MonoSingletonT<RoomManager>.Instance.SendToServer(new RingFakeClassBell_C2S
			{
				itemUID = base.owner.UID
			});
		}
	}

	internal void TryRing(Unit user)
	{
		if (!NetRuntime.IsServer || !base.owner.isActived || base.owner.IsDead || user?.transform == null || !user.isActived || !user.isPlayer || !user.IsStudent || user.IsDead || user.IsStun || user.BodyActionsBlocked || user.BedBlocksItems)
		{
			return;
		}
		MountingPointDataNet mountingPointNet = base.owner.GetData<RoleData>().NetData.MountingPointNet;
		ItemData data = base.owner.GetData<ItemData>();
		if (mountingPointNet.HaveValue && mountingPointNet.MountingUID == user.UID && mountingPointNet.MountingPoint == EUnitPartType.HandPosition && data != null && !(data.CurrentDurability <= 0f))
		{
			ClassroomConfig classroomConfig = UnityEngine.Object.FindFirstObjectByType<ClassroomConfig>();
			ClassroomItem classroomItem = classroomConfig?.classroomTransList?.Find((ClassroomItem room) => room != null && room.floorIndex > 0 && room.Contains(user.Position));
			int num = classroomItem?.floorIndex ?? user.LastArrivedFloor ?? MonoSingletonT<ClassroomManager>.Instance.currentFloor;
			if ((object)classroomItem == null)
			{
				classroomItem = classroomConfig?.GetClassroomByFloor(num);
			}
			MonoSingletonT<StudentNPCManager>.Instance.RingFakeBell(classroomItem, Tables.TbItem.Get(base.owner.ID).FakeBellResponseChance);
			data.CurrentDurability = 0f;
			FakeClassBellRang_S2C message = new FakeClassBellRang_S2C
			{
				itemUID = base.owner.UID,
				userUID = user.UID,
				roomIndex = num
			};
			base.owner.GetComponent<StudentItemComponent>()?.NotifyUseCompleted(user);
			ApplyRing(message);
			MonoSingletonT<RoomManager>.Instance.BroadcastToAllExceptHost(message);
			base.owner.SyncBack();
		}
	}

	public static void ApplyRing(FakeClassBellRang_S2C message)
	{
		StudentItemUseComponent studentItemUseComponent = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(message.userUID)?.GetComponent<StudentItemUseComponent>();
		if (studentItemUseComponent?.currentHoldUnit?.UID == message.itemUID)
		{
			studentItemUseComponent.ClearHandItem(backItem: false);
		}
		MonoSingletonT<GameNotifyManager>.Instance.ShowCommonNotify(SingletonT<LocalizationMgr>.Instance.GetText("FakeBell_Used"), null, 3f);
		Camera mainCamera = MonoSingletonT<SceneManager>.Instance.MainCamera;
		GameObject targetObject = ((mainCamera != null) ? mainCamera.gameObject : MonoSingletonT<UnitManager>.Instance.localPlayer?.gameObject);
		MonoSingletonT<AudioManager>.Instance.PlayOneShot(AudioEvents.sfx_ClassBellFake_sfx, targetObject);
	}
}
