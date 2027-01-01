using System;
using UnityEngine;
using cfg;

public sealed class TaserComponent : UnitComponent, IAimedMouthItem, IStudentItemComponent, IUnitComponent, IComponent, IRecycle, IDisposable, IItemMountHandler
{
	private readonly TaserBallistics aimSweep = new TaserBallistics();

	private Unit user;

	private bool aiming;

	private bool pending;

	private bool spent;

	private InputManager input;

	private Renderer[] renderers;

	private bool[] previousRenderingOff;

	private bool hiddenWhileSuspended;

	internal bool CanReturnToBackpack
	{
		get
		{
			if (!pending)
			{
				return !spent;
			}
			return false;
		}
	}

	public bool IsAiming
	{
		get
		{
			if (aiming)
			{
				return CanUseLocally();
			}
			return false;
		}
	}

	public float AimFieldOfView => ConfigManager.TaserSetting.aimFieldOfView;

	public float AimTransitionSpeed => ConfigManager.TaserSetting.aimTransitionSpeed;

	public override void OnActive()
	{
		user = null;
		aiming = (pending = (spent = false));
	}

	public void ReconcileMount(MountingPointDataNet mount)
	{
		Unit unit = ((mount.HaveValue && mount.MountingPoint == EUnitPartType.Mouth) ? MonoSingletonT<UnitManager>.Instance.GetUnitByUID(mount.MountingUID) : null);
		if (unit == user)
		{
			RefreshMouthVisibility();
			return;
		}
		Unit unit2 = user;
		Detach();
		user = unit;
		if (user == null)
		{
			if (mount.HaveValue && mount.MountingUID == 0L && unit2 != null)
			{
				base.owner.GetComponent<ForceComponent>()?.IgnoreThrowerCollisions(unit2);
			}
			return;
		}
		user.GetComponent<MouthItemUseComponent>()?.EquipAimedItem(base.owner);
		StudentItemComponent component = base.owner.GetComponent<StudentItemComponent>();
		if (component != null)
		{
			component.holder = user;
		}
		RefreshMouthVisibility();
		if (user.isLocalPlayer)
		{
			input = MonoSingletonT<InputManager>.Instance;
			input.UseInputSuspended += CancelAim;
		}
	}

	public bool CanChangeMount(Unit player, MountingPointDataNet next)
	{
		if (player == null || !player.isActived || !player.IsStudent || player.IsDead || player.IsStun || player.IsBeControlled() || spent || !next.HaveValue)
		{
			return false;
		}
		MountingPointDataNet mountingPointNet = base.owner.GetData<RoleData>().NetData.MountingPointNet;
		if (next.MountingUID != player.UID)
		{
			return mountingPointNet.MountingUID == player.UID;
		}
		if (next.MountingPoint != EUnitPartType.Mouth)
		{
			return false;
		}
		Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(mountingPointNet.MountingUID);
		if (unitByUID != null && unitByUID.isPlayer && unitByUID != player)
		{
			return false;
		}
		foreach (Unit value in MonoSingletonT<UnitManager>.Instance.unitsDict.Values)
		{
			if (value != base.owner && value != null && value.isActived && !value.IsDead)
			{
				MountingPointDataNet mountingPointDataNet = value.GetData<RoleData>()?.NetData.MountingPointNet ?? default(MountingPointDataNet);
				if (mountingPointDataNet.HaveValue && mountingPointDataNet.MountingUID == player.UID && mountingPointDataNet.MountingPoint == EUnitPartType.Mouth)
				{
					return false;
				}
			}
		}
		return true;
	}

	private bool CanUseLocally()
	{
		if (!spent && !pending && user != null && user.isLocalPlayer && user.isActived && !user.IsDead && !user.IsStun && !user.BodyActionsBlocked && !user.BedBlocksItems)
		{
			MouthItemUseComponent component = user.GetComponent<MouthItemUseComponent>();
			if ((component == null || !component.BalloonAvailable) && user.GetComponent<MouthItemUseComponent>()?.currentMouthItem == base.owner)
			{
				return MonoSingletonT<InputManager>.Instance.CanUseItemInput;
			}
		}
		return false;
	}

	public void HandleInput(eCmdType command, eClickType click)
	{
		if (command == eCmdType.UseItem2 && click == eClickType.Release)
		{
			CancelAim();
		}
		if (click != eClickType.Down || !CanUseLocally())
		{
			return;
		}
		switch (command)
		{
		case eCmdType.UseItem2:
			user.GetComponent<StudentExpressionComponent>()?.OnItemActionStarted();
			aiming = true;
			break;
		case eCmdType.UseItem:
		{
			Camera mainCamera = MonoSingletonT<SceneManager>.Instance.MainCamera;
			if (!(mainCamera == null) && TryBuildShot(user, mainCamera.transform, out var shot))
			{
				user.GetComponent<StudentExpressionComponent>()?.OnItemActionStarted();
				CancelAim();
				TaserFire_C2S taserFire_C2S = new TaserFire_C2S
				{
					shot = shot
				};
				if (NetRuntime.IsServer)
				{
					MonoSingletonT<RoomManager>.Instance.GetUnitMessageHandler().OnTaserFire(null, taserFire_C2S);
					break;
				}
				pending = true;
				RefreshMouthVisibility();
				TaserProjectile.PlayFire(shot);
				MonoSingletonT<RoomManager>.Instance.SendToServer(taserFire_C2S);
			}
			break;
		}
		}
	}

	public override void OnUpdate(float dt)
	{
		RefreshMouthVisibility();
		if (aiming && (!CanUseLocally() || !MonoSingletonT<InputManager>.Instance.IsUseActionPressed(eCmdType.UseItem2)))
		{
			CancelAim();
		}
	}

	private bool TryBuildShot(Unit player, Transform camera, out TaserFired_S2C shot)
	{
		shot = default;
		ItemData data = base.owner.GetData<ItemData>();
		if (data == null || !(data.CurrentDurability > 0f))
		{
			return false;
		}
		Item config = Tables.TbItem.GetOrDefault(base.owner.ID);
		float num = Mathf.Clamp(Effect(2, 25f), 1f, 100f);
		float radius = Mathf.Clamp(Effect(3, 0.035f), 0.005f, 0.2f);
		Vector3 vector5 = camera.forward;
		Vector3 vector6 = camera.position + vector5 * 0.2f;
		CameraComponent component = player.GetComponent<CameraComponent>();
		if (component != null && component.IsLocalThirdPersonView)
		{
			Transform partRoot = player.GetPartRoot(EUnitPartType.Mouth);
			if (partRoot == null)
			{
				return false;
			}
			Vector3 vector7 = vector6 + vector5 * num;
			if (aimSweep.TryHit(vector6, vector5 * num, radius, TaserBallistics.CollisionMask, (Collider collider2) => TaserBallistics.Accepts(collider2, player.UID, base.owner.UID), out var _, out var position))
			{
				vector7 = position;
			}
			vector6 = partRoot.position;
			Vector3 vector8 = vector7 - vector6;
			if (vector8.sqrMagnitude > 1E-06f)
			{
				vector5 = vector8.normalized;
			}
		}
		shot = new TaserFired_S2C
		{
			accepted = true,
			itemUID = base.owner.UID,
			userUID = player.UID,
			origin = vector6,
			direction = vector5,
			speed = Mathf.Clamp(Effect(1, 40f), 1f, 200f),
			range = num,
			radius = radius,
			stunDuration = Effect(0, 5f)
		};
		return true;
		float Effect(int index, float fallback)
		{
			if (config == null || config.Effect.Count <= index || !(config.Effect[index] > 0f) || float.IsInfinity(config.Effect[index]))
			{
				return fallback;
			}
			return config.Effect[index];
		}
	}

	internal bool TryConsumeShot(Unit player)
	{
		if (spent || !base.owner.isActived || player == null || !player.isActived || !player.IsStudent)
		{
			return false;
		}
		MountingPointDataNet mountingPointNet = base.owner.GetData<RoleData>().NetData.MountingPointNet;
		if (!mountingPointNet.HaveValue || mountingPointNet.MountingUID != player.UID || mountingPointNet.MountingPoint != EUnitPartType.Mouth)
		{
			return false;
		}
		ItemData data = base.owner.GetData<ItemData>();
		if (data == null || data.CurrentDurability <= 0f)
		{
			return false;
		}
		spent = true;
		data.CurrentDurability = 0f;
		return true;
	}

	internal void CompleteShot(Unit player)
	{
		base.owner.GetComponent<StudentItemComponent>()?.NotifyUseCompleted(player);
		base.owner.SyncBack();
	}

	public void RejectFire()
	{
		pending = false;
		CancelAim();
		RefreshMouthVisibility();
	}

	public void MarkSpent()
	{
		spent = true;
		pending = false;
		Detach();
	}

	private void CancelAim()
	{
		aiming = false;
	}

	public void OnHolderStunned(Unit player)
	{
		if (!NetRuntime.IsServer || spent || player != user)
		{
			return;
		}
		Vector3 position = base.owner.Position;
		Vector3 localRotation = base.owner.Rotation;
		if (player != null && player.isLocalPlayer)
		{
			CameraComponent component = player.GetComponent<CameraComponent>();
			if (component != null && component.UsesThirdPersonStunView)
			{
				Transform partRoot = player.GetPartRoot(EUnitPartType.Mouth);
				if ((object)partRoot != null)
				{
					position = partRoot.position;
					Quaternion rotation = partRoot.rotation;
					Transform partRoot2 = base.owner.GetPartRoot(EUnitPartType.Mouth);
					if ((object)partRoot2 != null)
					{
						rotation *= Quaternion.Inverse(partRoot2.rotation) * base.owner.transform.rotation;
						position -= rotation * base.owner.transform.InverseTransformPoint(partRoot2.position);
					}
					localRotation = rotation.eulerAngles;
				}
			}
		}
		base.owner.SetMountingPoint(new MountingPointDataNet
		{
			HaveValue = true,
			IsInteraction = true,
			IsKinematic = false,
			LayerName = "Interaction",
			MountingPoint = EUnitPartType.None,
			MountingUID = 0uL,
			isSync = true,
			UseLocalPose = true,
			LocalPosition = position,
			LocalRotation = localRotation,
			LocalScale = Vector3.one
		});
	}

	public override void OnBindObj(ObjectModel obj)
	{
		SetSuspendedVisibility(suspended: false);
		renderers = obj.GetComponentsInChildren<Renderer>(includeInactive: true);
		previousRenderingOff = new bool[renderers.Length];
		RefreshMouthVisibility();
	}

	public override void OnDisBindObj(ObjectModel obj)
	{
		SetSuspendedVisibility(suspended: false);
		renderers = null;
		previousRenderingOff = null;
	}

	private void RefreshMouthVisibility()
	{
		int suspendedVisibility;
		if (!pending)
		{
			Unit unit = user;
			if (unit == null || unit.GetComponent<CameraComponent>()?.IsLocalThirdPersonView != true)
			{
				Unit unit2 = user;
				suspendedVisibility = ((unit2 != null && unit2.GetComponent<MouthItemUseComponent>()?.IsMouthItemSuspended(base.owner) == true) ? 1 : 0);
				goto IL_0097;
			}
		}
		suspendedVisibility = 1;
		goto IL_0097;
		IL_0097:
		SetSuspendedVisibility((byte)suspendedVisibility != 0);
	}

	private void SetSuspendedVisibility(bool suspended)
	{
		if (renderers == null || hiddenWhileSuspended == suspended)
		{
			return;
		}
		hiddenWhileSuspended = suspended;
		for (int i = 0; i < renderers.Length; i++)
		{
			Renderer renderer = renderers[i];
			if (!(renderer == null))
			{
				if (suspended)
				{
					previousRenderingOff[i] = renderer.forceRenderingOff;
				}
				renderer.forceRenderingOff = suspended || previousRenderingOff[i];
			}
		}
	}

	private void Detach()
	{
		CancelAim();
		pending = false;
		if (input != null)
		{
			input.UseInputSuspended -= CancelAim;
		}
		input = null;
		StudentItemComponent component = base.owner.GetComponent<StudentItemComponent>();
		if (component != null && component.holder == user)
		{
			component.holder = null;
		}
		user?.GetComponent<MouthItemUseComponent>()?.ForgetMouthItem(base.owner);
		user = null;
		SetSuspendedVisibility(suspended: false);
	}

	public override void OnPassive()
	{
		Detach();
		pending = false;
	}

	public override void OnResetData()
	{
		Detach();
		pending = false;
	}

	public void OnItemBeHeld(Unit player)
	{
		ReconcileMount(base.owner.GetData<RoleData>().NetData.MountingPointNet);
	}

	public void OnStopHeld(Unit player)
	{
		CancelAim();
		RefreshMouthVisibility();
	}

	public void OnItemStopUse(Unit player, EStudentItemUseType type)
	{
		CancelAim();
	}

	public void OnItemUseSuccess(Unit player, EStudentItemUseType type)
	{
	}

	public void OnItemUsing(Unit player, EStudentItemUseType type)
	{
	}

	public void OnItemStartUse(Unit player, EStudentItemUseType type)
	{
	}
}
