using System;
using System.Collections.Generic;
using UnityEngine;

internal sealed class DroneInteraction
{
	private readonly PlayerDroneComponent pilot;

	private static readonly int Characters = LayerMask.GetMask("Player", "PlayerSelf");

	private static readonly int SearchMask = -5 & ~LayerMask.GetMask("HitBox", "HitBox_Self", "IngorePhysics");

	private readonly SphereSweep sight = new SphereSweep();

	private readonly Func<Collider, bool> blocksSight;

	private readonly List<Collider> targetColliders = new List<Collider>(8);

	private readonly HashSet<ulong> searchedUnits = new HashSet<ulong>();

	private Collider[] nearby = new Collider[16];

	private Transform targetRoot;

	private Transform relatedRoot;

	private DroneInteractionOption candidate;

	private DroneInteractionOption localOption;

	private uint nextPress;

	private uint lastServerPress;

	private double localStart;

	private double nextSearch;

	private bool pressConsumed;

	private ulong unlockSoundUID;

	private ulong lastServerToken;

	private ObjectModel selectedModel;

	private ulong selectedUID;

	private float Range => Mathf.Max(0.1f, pilot.ItemConfig?.DroneRescueDistance ?? 0f);

	internal Unit SelectedTarget
	{
		get
		{
			if (!(selectedModel != null) || selectedModel.UID != selectedUID)
			{
				return null;
			}
			return MonoSingletonT<UnitManager>.Instance.GetUnitByUID(selectedUID);
		}
	}

	internal uint PresentationRevision { get; private set; }

	internal bool IsHolding
	{
		get
		{
			if (localOption.target != 0L)
			{
				return localOption.duration > 0f;
			}
			return false;
		}
	}

	internal float HoldProgress
	{
		get
		{
			if (IsHolding)
			{
				return Mathf.Clamp01((float)(Time.timeAsDouble - localStart) / localOption.duration);
			}
			return 0f;
		}
	}

	internal DroneInteraction(PlayerDroneComponent pilot)
	{
		DroneInteraction droneInteraction = this;
		this.pilot = pilot;
		blocksSight = (Collider other) => other != pilot.Hull && !other.isTrigger && !other.transform.IsChildOf(droneInteraction.targetRoot) && (droneInteraction.relatedRoot == null || !other.transform.IsChildOf(droneInteraction.relatedRoot));
	}

	private bool InReach(ulong uid, float penalty, out DroneInteractionOption option, out Vector3 point)
	{
		point = default;
		Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(uid);
		Vector3 position = pilot.State.position;
		if (!DroneInteractionTarget.TryDescribe(unitByUID, pilot.owner, position, penalty, out option))
		{
			return false;
		}
		targetRoot = unitByUID.transform;
		relatedRoot = null;
		Vector3 position2;
		if (option.kind == DroneInteractionKind.Rescue)
		{
			PunishPillarComponent punishPillarComponent = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(option.related)?.GetComponent<PunishPillarComponent>();
			if (punishPillarComponent == null || !punishPillarComponent.TryGetRescuePoint(unitByUID, position, out point))
			{
				return false;
			}
			relatedRoot = punishPillarComponent.owner.transform;
		}
		else
		{
			targetColliders.Clear();
			unitByUID.model.GetComponentsInChildren(includeInactive: false, targetColliders);
			float num = float.PositiveInfinity;
			foreach (Collider targetCollider in targetColliders)
			{
				if (!targetCollider.enabled || (SearchMask & (1 << targetCollider.gameObject.layer)) == 0)
				{
					continue;
				}
				Vector3 vector5;
				if (targetCollider is MeshCollider { convex: false })
				{
					Vector3 direction = targetCollider.bounds.center - position;
					if (!targetCollider.Raycast(new Ray(position, direction), out var hitInfo, direction.magnitude + Range))
					{
						continue;
					}
					vector5 = hitInfo.point;
				}
				else
				{
					vector5 = targetCollider.ClosestPoint(position);
				}
				position2 = vector5 - position;
				float sqrMagnitude = position2.sqrMagnitude;
				if (!(sqrMagnitude >= num))
				{
					num = sqrMagnitude;
					point = vector5;
				}
			}
			targetColliders.Clear();
			if (float.IsPositiveInfinity(num))
			{
				return false;
			}
			if (option.kind == DroneInteractionKind.Door || option.kind == DroneInteractionKind.Light)
			{
				float interactionDistance = ConfigManager.LevelInteractionSetting.GetInteractionDistance(pilot.owner);
				Vector3 vector6 = point - position;
				vector6.y = 0f;
				if (vector6.sqrMagnitude > interactionDistance * interactionDistance)
				{
					return false;
				}
			}
		}
		Vector3 delta = point - position;
		if (delta.sqrMagnitude > Range * Range)
		{
			return false;
		}
		Collider collider;
		return !sight.TryHit(position, delta, 0.015f, SearchMask & ~Characters, blocksSight, out collider, out position2);
	}

	private DroneInteractionOption FindTarget()
	{
		DroneInteractionOption result = default;
		if (!pilot.CanInteract)
		{
			return result;
		}
		int num;
		while ((num = Physics.OverlapSphereNonAlloc(pilot.State.position, Range, nearby, SearchMask, QueryTriggerInteraction.Collide)) == nearby.Length)
		{
			Array.Resize(ref nearby, nearby.Length * 2);
		}
		float num2 = float.PositiveInfinity;
		searchedUnits.Clear();
		for (int i = 0; i < num; i++)
		{
			ObjectModel componentInParent = nearby[i].GetComponentInParent<ObjectModel>();
			if (!(componentInParent == null) && searchedUnits.Add(componentInParent.UID) && InReach(componentInParent.UID, 0f, out var option, out var point))
			{
				float sqrMagnitude = (point - pilot.State.position).sqrMagnitude;
				if (!(sqrMagnitude > num2) && (sqrMagnitude != num2 || option.target < result.target))
				{
					num2 = sqrMagnitude;
					result = option;
				}
			}
		}
		Array.Clear(nearby, 0, num);
		searchedUnits.Clear();
		return result;
	}

	internal void BuildPresentation(List<InterectData> items)
	{
		DroneInteractionOption droneInteractionOption = ((localOption.target != 0L) ? localOption : candidate);
		if (SelectedTarget != null && droneInteractionOption.target == selectedUID && !string.IsNullOrEmpty(droneInteractionOption.textKey))
		{
			items.Add(new InterectData(eCmdType.Interect1, SingletonT<LocalizationMgr>.Instance.GetText(droneInteractionOption.textKey), hold: false, droneInteractionOption.duration > 0f));
		}
	}

	internal void HandleButton(eClickType click)
	{
		switch (click)
		{
		case eClickType.Release:
			pressConsumed = false;
			if (localOption.target != 0L)
			{
				ClearLocal();
			}
			break;
		case eClickType.Down:
		{
			if (localOption.target != 0L || pressConsumed || !MonoSingletonT<InputManager>.Instance.CanReadGameplayInput)
			{
				break;
			}
			pressConsumed = true;
			RefreshSelection(force: true);
			if (candidate.target == 0L || !InReach(candidate.target, PunishPillarComponent.GetRecentRescuePenalty(pilot.owner), out var option, out var _))
			{
				break;
			}
			localOption = option;
			localStart = Time.timeAsDouble;
			if (localOption.kind == DroneInteractionKind.Door && localOption.value)
			{
				Unit selectedTarget = SelectedTarget;
				if (selectedTarget != null && selectedTarget.ID == 3018)
				{
					unlockSoundUID = pilot.owner.UID;
					SelectedTarget.GetComponent<ClassroomBackDoorComponent>().PlayUnlockSound(unlockSoundUID);
				}
			}
			if (localOption.duration <= 0f)
			{
				CompleteLocal();
			}
			break;
		}
		}
	}

	internal void TickLocal()
	{
		InputManager instance = MonoSingletonT<InputManager>.Instance;
		bool flag = instance.ReadActionButton("Interect1");
		if (instance.CanReadGameplayInput && !flag)
		{
			pressConsumed = false;
		}
		DroneInteractionOption option;
		Vector3 point;
		if (localOption.target == 0L)
		{
			RefreshSelection();
		}
		else if (!pilot.CanInteract || !instance.CanReadGameplayInput || !flag || !InReach(localOption.target, 0f, out option, out point) || localOption.kind != option.kind || localOption.related != option.related || localOption.revision != option.revision || localOption.value != option.value)
		{
			ClearLocal();
		}
		else if (Time.timeAsDouble - localStart >= (double)localOption.duration)
		{
			CompleteLocal();
		}
	}

	private void RefreshSelection(bool force = false)
	{
		if (!pilot.IsPiloting || !pilot.CanInteract || !MonoSingletonT<InputManager>.Instance.CanReadGameplayInput)
		{
			ClearSelection();
		}
		else if (localOption.target == 0L && (force || !(Time.unscaledTimeAsDouble < nextSearch)))
		{
			nextSearch = Time.unscaledTimeAsDouble + 0.1;
			DroneInteractionOption droneInteractionOption = FindTarget();
			if (candidate.target != droneInteractionOption.target || candidate.kind != droneInteractionOption.kind || candidate.revision != droneInteractionOption.revision || candidate.related != droneInteractionOption.related)
			{
				PresentationRevision++;
			}
			candidate = droneInteractionOption;
			SetSelection(candidate.target);
		}
	}

	private void SetSelection(ulong uid)
	{
		ObjectModel objectModel = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(uid)?.model;
		if (!(selectedModel == objectModel) || selectedUID != uid)
		{
			if (selectedModel != null && selectedModel.UID == selectedUID)
			{
				selectedModel.Select(select: false);
			}
			selectedModel = objectModel;
			selectedUID = uid;
			if (selectedModel != null)
			{
				selectedModel.Select(select: true);
			}
		}
	}

	private void ClearSelection()
	{
		SetSelection(0uL);
		if (candidate.target != 0L)
		{
			PresentationRevision++;
		}
		candidate = default;
		nextSearch = 0.0;
	}

	private void StopFeedback()
	{
		ClassroomBackDoorComponent.StopUnlockSound(unlockSoundUID);
		unlockSoundUID = 0uL;
	}

	internal void Close()
	{
		ClearLocal();
		targetColliders.Clear();
		targetRoot = (relatedRoot = null);
	}

	internal void SuspendInput()
	{
		pressConsumed = true;
		ClearLocal();
	}

	private void ClearLocal()
	{
		localOption = default;
		StopFeedback();
		ClearSelection();
	}

	private void CompleteLocal()
	{
		DroneInteractionOption droneInteractionOption = localOption;
		ClearLocal();
		Vector3 position = default;
		if (droneInteractionOption.kind == DroneInteractionKind.Rescue)
		{
			Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(droneInteractionOption.target);
			Unit unitByUID2 = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(droneInteractionOption.related);
			BeCatchedComponent beCatchedComponent = unitByUID?.GetComponent<BeCatchedComponent>();
			if (beCatchedComponent == null || !beCatchedComponent.TryGetPillarReleasePosition(unitByUID2, out position))
			{
				MonoSingletonT<GameNotifyManager>.Instance.ShowRejected("Drone_RescueBlocked");
				return;
			}
		}
		DroneInteract_C2S droneInteract_C2S = new DroneInteract_C2S
		{
			token = pilot.State.token,
			press = ++nextPress,
			target = droneInteractionOption.target,
			related = droneInteractionOption.related,
			kind = droneInteractionOption.kind,
			revision = droneInteractionOption.revision,
			value = droneInteractionOption.value,
			releasePosition = position
		};
		if (NetRuntime.IsServer)
		{
			Receive(droneInteract_C2S);
		}
		else
		{
			MonoSingletonT<RoomManager>.Instance.SendToServer(droneInteract_C2S);
		}
	}

	internal void Receive(DroneInteract_C2S result)
	{
		if (NetRuntime.IsServer && result.token != 0L && result.token == pilot.State.token && result.press != 0 && pilot.CanInteract && (result.token != lastServerToken || result.press > lastServerPress))
		{
			lastServerToken = result.token;
			lastServerPress = result.press;
			DroneInteractionTarget.Commit(pilot.owner, result);
		}
	}
}
