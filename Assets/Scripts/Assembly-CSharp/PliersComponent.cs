using System;
using Cysharp.Threading.Tasks;
using UnityEngine;
using cfg;

public sealed class PliersComponent : HandheldDeviceComponent, IItemMountHandler, IUnitComponent, IComponent, IRecycle, IDisposable
{
	private Transform drawerVisual;

	private Transform heldVisual;

	private ulong holderUID;

	private bool destructionNotified;

	private ulong lastReleasedUserUID;

	public PliersConfig Config { get; private set; }

	internal void NotifyDestroyed()
	{
		if (destructionNotified)
		{
			return;
		}
		destructionNotified = true;
		Item orDefault = Tables.TbItem.GetOrDefault(base.owner.ID);
		if (orDefault != null && !((float)base.owner.GetData<RoleData>().NetData.PliersUsesCompleted < orDefault.Durability))
		{
			Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(lastReleasedUserUID);
			if (unitByUID != null && unitByUID.isLocalPlayer && unitByUID.isActived && MonoSingletonT<ClassroomManager>.Instance.curState != EClassroomState.ClassFinish)
			{
				MonoSingletonT<GameNotifyManager>.Instance.QueueLocalizedNotice("Tips_PliersDestroyed");
			}
		}
	}

	public override void OnBindObj(ObjectModel obj)
	{
		base.OnBindObj(obj);
		destructionNotified = false;
		lastReleasedUserUID = 0uL;
		Config = obj.GetComponent<PliersConfig>();
		drawerVisual = base.owner.GetPartRoot(EUnitPartType.Part1);
		heldVisual = base.owner.GetPartRoot(EUnitPartType.Part2);
		ReconcileMount(base.owner.GetData<RoleData>().NetData.MountingPointNet);
	}

	public bool CanChangeMount(Unit player, MountingPointDataNet mount)
	{
		return base.owner.GetComponent<StudentItemComponent>()?.CanChangeDrawerMount(player, mount) ?? false;
	}

	public void ReconcileMount(MountingPointDataNet mount)
	{
		bool flag = mount.HaveValue && mount.MountingUID != 0L && mount.MountingPoint == EUnitPartType.HandPosition;
		if (holderUID != 0L && (!flag || mount.MountingUID != holderUID))
		{
			ReleaseCarriedStudent(MonoSingletonT<UnitManager>.Instance.GetUnitByUID(holderUID));
		}
		holderUID = (flag ? mount.MountingUID : 0);
		if (drawerVisual != null)
		{
			drawerVisual.gameObject.SetActive(!flag);
		}
		if (heldVisual != null)
		{
			heldVisual.gameObject.SetActive(flag);
		}
	}

	public bool IsHeldBy(Unit user)
	{
		if (user == null || !base.owner.isActived || base.owner.IsDead)
		{
			return false;
		}
		MountingPointDataNet mountingPointNet = base.owner.GetData<RoleData>().NetData.MountingPointNet;
		if (mountingPointNet.HaveValue && mountingPointNet.MountingUID == user.UID)
		{
			return mountingPointNet.MountingPoint == EUnitPartType.HandPosition;
		}
		return false;
	}

	public static PliersComponent FindHeld(Unit user)
	{
		if (user == null)
		{
			return null;
		}
		PliersComponent pliersComponent = user.GetComponent<StudentItemUseComponent>()?.currentHoldUnit?.GetComponent<PliersComponent>();
		if (pliersComponent != null && pliersComponent.IsHeldBy(user))
		{
			return pliersComponent;
		}
		if (user.isLocalPlayer)
		{
			return null;
		}
		foreach (Unit value in MonoSingletonT<UnitManager>.Instance.unitsDict.Values)
		{
			PliersComponent pliersComponent2 = value?.GetComponent<PliersComponent>();
			if (pliersComponent2 != null && pliersComponent2.IsHeldBy(user))
			{
				return pliersComponent2;
			}
		}
		return null;
	}

	public override void OnItemUseSuccess(Unit user, EStudentItemUseType useType)
	{
	}

	internal void OnShieldReleased(Unit user)
	{
		if (base.owner == null || !base.owner.isActived || base.owner.IsDead)
		{
			return;
		}
		Item orDefault = Tables.TbItem.GetOrDefault(base.owner.ID);
		RoleData data = base.owner.GetData<RoleData>();
		if (orDefault == null || data == null || (float)data.NetData.PliersUsesCompleted >= orDefault.Durability)
		{
			return;
		}
		lastReleasedUserUID = user?.UID ?? 0;
		data.NetData.PliersUsesCompleted++;
		base.owner.GetData<ItemData>().CurrentDurability = Mathf.Max(0f, orDefault.Durability - (float)data.NetData.PliersUsesCompleted);
		if (!NetRuntime.IsServer)
		{
			return;
		}
		if ((float)data.NetData.PliersUsesCompleted < orDefault.Durability)
		{
			if (MonoSingletonT<ClassroomManager>.Instance.currentFloor == 13 && user != null && user.isPlayer && user.IsStudent)
			{
				StudentItemWeights.OnRefillItemConsumed(user.UID, base.owner.ID);
			}
		}
		else
		{
			DestroyAfterRelease(user).Forget();
		}
	}

	private async UniTask DestroyAfterRelease(Unit user)
	{
		ulong itemUID = base.owner.UID;
		await UniTask.NextFrame();
		if (base.owner != null && base.owner.UID == itemUID && base.owner.isActived && !base.owner.IsDead)
		{
			base.owner.GetComponent<StudentItemComponent>()?.NotifyUseCompleted(user);
			base.owner.SyncBack();
		}
	}

	public override void OnStopHeld(Unit user)
	{
		Unit unit = user?.GetComponent<BeCatchedComponent>()?.ShieldTarget;
		if (NetRuntime.IsServer && unit?.GetData<RoleData>().NetData.PliersItemUID == base.owner.UID)
		{
			MonoSingletonT<RoomManager>.Instance.GetSkillMessageHandler().ReleaseNpcShield(unit, forced: true);
		}
		base.OnStopHeld(user);
	}

	public override void OnPassive()
	{
		ReleaseCarriedStudent(MonoSingletonT<UnitManager>.Instance.GetUnitByUID(holderUID));
		base.OnPassive();
		StudentItemUseComponent studentItemUseComponent = (MonoSingletonT<UnitManager>.Instance.GetUnitByUID(holderUID) ?? base.owner.GetComponent<StudentItemComponent>()?.holder)?.GetComponent<StudentItemUseComponent>();
		if (studentItemUseComponent?.currentHoldUnit == base.owner)
		{
			studentItemUseComponent.StopUseItem(infiniteDura: false, stopUseAction: false);
			studentItemUseComponent.ClearHandItem(backItem: false, stopUseAction: false);
		}
	}

	private void ReleaseCarriedStudent(Unit carrier)
	{
		Unit unit = carrier?.GetComponent<BeCatchedComponent>()?.ShieldTarget;
		if (unit?.GetData<RoleData>().NetData.PliersItemUID == base.owner.UID)
		{
			if (NetRuntime.IsServer)
			{
				MonoSingletonT<RoomManager>.Instance.GetSkillMessageHandler().ReleaseNpcShield(unit, forced: true);
			}
			else if (unit.transform != null)
			{
				unit.transform.SetParent(null, worldPositionStays: true);
			}
		}
	}

	public override void OnRecycle()
	{
		Config = null;
		drawerVisual = null;
		heldVisual = null;
		holderUID = 0uL;
		lastReleasedUserUID = 0uL;
		base.OnRecycle();
	}
}
