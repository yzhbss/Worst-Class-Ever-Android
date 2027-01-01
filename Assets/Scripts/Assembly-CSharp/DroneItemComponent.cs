using System;
using UnityEngine;
using cfg;
using libx;

public sealed class DroneItemComponent : HandheldDeviceComponent, IServerConsumedItem, IUnitComponent, IComponent, IRecycle, IDisposable
{
	private bool charging;

	private static readonly DroneFlight launchQuery = new DroneFlight();

	public override void OnItemStartUse(Unit user, EStudentItemUseType useType)
	{
		if (useType == EStudentItemUseType.Type1 && user.isLocalPlayer)
		{
			StudentItemUseComponent component = user.GetComponent<StudentItemUseComponent>();
			if (!CanHoldButton(user))
			{
				component?.StopUseItem();
				return;
			}
			component._useDura = 0f;
			charging = true;
		}
	}

	public override void OnItemUsing(Unit user, EStudentItemUseType useType)
	{
		if (!charging || !CanHoldButton(user))
		{
			user.GetComponent<StudentItemUseComponent>()?.StopUseItem();
		}
	}

	public override void OnItemStopUse(Unit user, EStudentItemUseType useType)
	{
		charging = false;
	}

	public override void OnStopHeld(Unit user)
	{
		OnItemStopUse(user, EStudentItemUseType.Type1);
		base.OnStopHeld(user);
	}

	public override void OnItemUseSuccess(Unit user, EStudentItemUseType useType)
	{
		if (useType != EStudentItemUseType.Type1)
		{
			return;
		}
		StudentItemUseComponent component = user.GetComponent<StudentItemUseComponent>();
		CameraComponent component2 = user.GetComponent<CameraComponent>();
		if (!charging || !CanHoldButton(user) || component2?.MainCamera == null || component2.VirtualCamera == null)
		{
			component?.StopUseItem();
			return;
		}
		charging = false;
		component.StopUseItem(infiniteDura: false, stopUseAction: false);
		float y = component2.MainCamera.transform.eulerAngles.y;
		if (!TryGetLaunchRadius(out var radius) || !launchQuery.TryLaunch(user, base.owner, y, radius, out var position))
		{
			MonoSingletonT<GameNotifyManager>.Instance.ShowRejected("Drone_Blocked");
			return;
		}
		DroneDeployRequest_C2S droneDeployRequest_C2S = new DroneDeployRequest_C2S
		{
			itemUID = base.owner.UID,
			airframeUID = MonoSingletonT<UnitManager>.Instance.GenerateUnitUID(),
			position = position,
			yaw = y
		};
		if (NetRuntime.IsServer)
		{
			HandleDeploy(user, droneDeployRequest_C2S);
		}
		else
		{
			MonoSingletonT<RoomManager>.Instance.SendToServer(droneDeployRequest_C2S);
		}
	}

	private bool TryGetLaunchRadius(out float radius)
	{
		radius = 0f;
		cfg.Unit orDefault = Tables.TbUnit.GetOrDefault(6106);
		if (string.IsNullOrEmpty(orDefault?.ModelPath))
		{
			return false;
		}
		AssetRequest assetRequest = AssetsMgr.Load<GameObject>(orDefault.ModelPath);
		if (assetRequest == null)
		{
			return false;
		}
		try
		{
			if (!(assetRequest.asset is GameObject gameObject) || !gameObject.TryGetComponent<DroneConfig>(out var component) || !component.IsValid || component.itemID != base.owner.ID)
			{
				return false;
			}
			radius = component.GetCollisionRadius();
			return true;
		}
		finally
		{
			assetRequest.Release();
		}
	}

	private bool CanHoldButton(Unit user)
	{
		StudentItemUseComponent component = user.GetComponent<StudentItemUseComponent>();
		if (component?.currentHoldUnit == base.owner && component.IsPrimaryUsePressed)
		{
			MouthItemUseComponent component2 = user.GetComponent<MouthItemUseComponent>();
			if (component2 == null || !component2.HasUsePriority)
			{
				return CanUseRemote(user);
			}
		}
		return false;
	}

	private bool CanUseRemote(Unit user)
	{
		if (base.owner.isActived && !base.owner.IsDead && user != null && user.GetComponent<PlayerDroneComponent>()?.CanDeploy == true)
		{
			MouthItemUseComponent component = user.GetComponent<MouthItemUseComponent>();
			if (component == null || !component.MouthHaveItem)
			{
				ItemData data = base.owner.GetData<ItemData>();
				MountingPointDataNet mountingPointNet = base.owner.GetData<RoleData>().NetData.MountingPointNet;
				if (data != null && data.CurrentDurability > 0f && mountingPointNet.HaveValue && mountingPointNet.MountingUID == user.UID)
				{
					return mountingPointNet.MountingPoint == EUnitPartType.HandPosition;
				}
				return false;
			}
		}
		return false;
	}

	internal void HandleDeploy(Unit user, DroneDeployRequest_C2S request)
	{
		if (NetRuntime.IsServer && CanUseRemote(user) && user.GetComponent<PlayerDroneComponent>().TryLaunch(base.owner, request))
		{
			base.owner.GetData<ItemData>().CurrentDurability = 0f;
			base.owner.GetComponent<StudentItemComponent>()?.NotifyUseCompleted(user);
			base.owner.SyncBack();
		}
	}

	public override void OnUpdate(float dt)
	{
		if (charging)
		{
			Unit localPlayer = MonoSingletonT<UnitManager>.Instance.localPlayer;
			StudentItemUseComponent studentItemUseComponent = localPlayer?.GetComponent<StudentItemUseComponent>();
			if (studentItemUseComponent == null || !studentItemUseComponent._isHoldingUse || studentItemUseComponent.currentHoldUnit != base.owner)
			{
				OnItemStopUse(localPlayer, EStudentItemUseType.Type1);
			}
		}
	}

	public override void OnResetData()
	{
		charging = false;
	}

	public override void OnPassive()
	{
		base.OnPassive();
		charging = false;
	}

	public override void OnRecycle()
	{
		charging = false;
	}
}
