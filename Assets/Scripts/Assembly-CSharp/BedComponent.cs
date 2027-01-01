using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using Mirror;
using UnityEngine;

public class BedComponent : UnitComponent, IInterectComponent, IUnitComponent, IComponent, IRecycle, IDisposable
{
	private float remaining;

	private float queryRemaining;

	private float nextOccupantRecovery;

	private bool receivedState;

	private BedState_S2C lastState;

	private Transform pillow;

	private Vector3 pillowInitialLocalPosition;

	private Quaternion pillowInitialLocalRotation;

	public BedConfig Config { get; private set; }

	public ulong OccupantUID { get; private set; }

	public uint Version { get; private set; }

	public BedPhase Phase { get; private set; }

	public bool Ready
	{
		get
		{
			if (base.IsActive && Config != null)
			{
				return Config.IsReady;
			}
			return false;
		}
	}

	public override void OnActive()
	{
		nextOccupantRecovery = 0f;
		Config = null;
		uint num = (Version = 0u);
		OccupantUID = num;
		Phase = BedPhase.None;
		remaining = (queryRemaining = 0f);
		receivedState = false;
		lastState = default;
	}

	public override void OnBindObj(ObjectModel obj)
	{
		RestorePillow();
		Config = obj.GetComponent<BedConfig>();
		if (Config == null && obj.GetPart(EUnitPartType.Part1) != null)
		{
			Config = obj.gameObject.AddComponent<BedConfig>();
		}
		if (Config != null)
		{
			Config.BindParts(obj);
		}
		if (Config == null || !Config.IsReady)
		{
			Debug.LogError("Bed requires Part1 (approach/exit), Part2 (half lying) and Part3 (fully lying).", obj);
			return;
		}
		Config.Bed = this;
		pillow = Config.pillow;
		if (pillow != null)
		{
			pillowInitialLocalPosition = pillow.localPosition;
			pillowInitialLocalRotation = pillow.localRotation;
		}
		UpdatePillow();
		BedManager.Register(this);
		base.owner.GetComponent<SyncTransformComponet>()?.SetBlockSyncEnt(isStop: true);
	}

	public bool CanEnter(Unit player)
	{
		if (Ready && player != null && player.IsStudent && !player.IsDead && !player.IsStun && !player.BodyActionsBlocked && !player.IsOnBed && (player.CurState() == 0 || player.CurState() == 1) && (player.isPlayer ? (OccupantUID == 0) : BedManager.CanOccupy(this, player.UID)))
		{
			return Vector3.Distance(player.Position, Config.ApproachPoint.position) <= ConfigManager.LevelInteractionSetting.bedDistance;
		}
		return false;
	}

	public bool Execute(Unit player, BedRequest_C2S request)
	{
		if (!NetRuntime.IsServer || !Ready || player == null || request.expectedVersion != Version)
		{
			return false;
		}
		if (request.action == BedAction.Enter)
		{
			if (!CanEnter(player) || player.GetComponent<StudentBedComponent>() == null)
			{
				return false;
			}
			OccupantUID = player.UID;
			BedManager.ReleaseReservation(player.UID);
			Phase = BedPhase.Entering;
			remaining = ConfigManager.LevelInteractionSetting.bedEnterDuration;
			Publish(0uL);
			return true;
		}
		if (OccupantUID != player.UID || !player.IsOnBed || player.IsStun || player.IsBeControlled())
		{
			return false;
		}
		if (Phase != BedPhase.Entering && Phase != BedPhase.HalfLying && Phase != BedPhase.FullyLying)
		{
			return false;
		}
		if (request.action == BedAction.TogglePosture)
		{
			Phase = ((Phase == BedPhase.FullyLying) ? BedPhase.HalfLying : BedPhase.FullyLying);
			Publish(0uL);
			return true;
		}
		if (request.action == BedAction.Leave)
		{
			Release(player.UID, normalExit: true);
			return true;
		}
		return false;
	}

	public BedState_S2C CreateState()
	{
		if (lastState.bedUID != base.owner.UID)
		{
			return new BedState_S2C
			{
				bedUID = base.owner.UID,
				version = Version,
				occupantUID = OccupantUID,
				phase = Phase
			};
		}
		return lastState;
	}

	private void Publish(ulong released = 0uL, bool normalExit = false)
	{
		Version++;
		lastState = new BedState_S2C
		{
			bedUID = base.owner.UID,
			version = Version,
			occupantUID = OccupantUID,
			releasedUID = released,
			phase = Phase,
			normalExit = normalExit,
			exitPosition = Config.ExitPoint.position
		};
		ApplyToActors(lastState);
		MonoSingletonT<RoomManager>.Instance.BroadcastToAllExceptHost(lastState);
	}

	public void Release(ulong user, bool normalExit = false)
	{
		if (NetRuntime.IsServer && user != 0L && OccupantUID == user)
		{
			OccupantUID = 0uL;
			Phase = BedPhase.None;
			remaining = 0f;
			Config?.Drawer?.CloseDrawer(isLocalPlayer: false);
			Publish(user, normalExit);
		}
	}

	public void Apply(BedState_S2C state)
	{
		if (!receivedState || state.version > Version)
		{
			receivedState = true;
			ulong occupantUID = OccupantUID;
			Version = state.version;
			OccupantUID = state.occupantUID;
			Phase = state.phase;
			lastState = state;
			if (occupantUID != 0L && occupantUID != OccupantUID && occupantUID != state.releasedUID)
			{
				MonoSingletonT<UnitManager>.Instance.GetUnitByUID(occupantUID)?.GetComponent<StudentBedComponent>()?.ClearBed(this, normalExit: false, default);
			}
			ApplyToActors(state);
		}
	}

	private void ApplyToActors(BedState_S2C state)
	{
		UpdatePillow();
		if (state.releasedUID != 0L)
		{
			MonoSingletonT<UnitManager>.Instance.GetUnitByUID(state.releasedUID)?.GetComponent<StudentBedComponent>()?.ClearBed(this, state.normalExit, state.exitPosition);
		}
		if (state.occupantUID != 0L)
		{
			MonoSingletonT<UnitManager>.Instance.GetUnitByUID(state.occupantUID)?.GetComponent<StudentBedComponent>()?.ApplyBed(this, state.phase);
		}
	}

	private void UpdatePillow()
	{
		if (pillow == null || Config == null)
		{
			return;
		}
		Transform transform = null;
		if (OccupantUID != 0L)
		{
			if (Phase == BedPhase.FullyLying)
			{
				transform = Config.pillowFullyLyingPoint;
			}
			else if (Phase == BedPhase.Entering || Phase == BedPhase.HalfLying)
			{
				transform = Config.pillowHalfLyingPoint;
			}
		}
		if (transform != null && transform != pillow && !transform.IsChildOf(pillow))
		{
			pillow.SetPositionAndRotation(transform.position, transform.rotation);
			return;
		}
		pillow.localPosition = pillowInitialLocalPosition;
		pillow.localRotation = pillowInitialLocalRotation;
	}

	private void RestorePillow()
	{
		if (pillow != null)
		{
			pillow.localPosition = pillowInitialLocalPosition;
			pillow.localRotation = pillowInitialLocalRotation;
		}
		pillow = null;
	}

	public override void OnUpdate(float dt)
	{
		if ((OccupantUID == 0L && (receivedState || NetRuntime.IsServer)) || !Ready)
		{
			return;
		}
		if (!NetRuntime.IsServer)
		{
			if (!receivedState)
			{
				queryRemaining -= dt;
			}
			if (!receivedState && queryRemaining <= 0f && NetworkClient.isConnected && NetworkClient.connection != null && NetworkClient.connection.isAuthenticated)
			{
				queryRemaining = 2f;
				MonoSingletonT<RoomManager>.Instance.SendToServer(new BedQuery_C2S
				{
					bedUID = base.owner.UID
				});
			}
			if (OccupantUID != 0L && !(Time.unscaledTime < nextOccupantRecovery))
			{
				nextOccupantRecovery = Time.unscaledTime + 0.2f;
				StudentBedComponent studentBedComponent = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(OccupantUID)?.GetComponent<StudentBedComponent>();
				if (studentBedComponent != null && studentBedComponent.Bed != this && (studentBedComponent.owner.CurState() == 0 || studentBedComponent.owner.CurState() == 1 || studentBedComponent.owner.IsOnBed))
				{
					studentBedComponent.ApplyBed(this, Phase);
				}
			}
		}
		else
		{
			if (OccupantUID == 0L)
			{
				return;
			}
			Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(OccupantUID);
			if (unitByUID == null || !unitByUID.isActived || unitByUID.IsDead || !unitByUID.IsOnBed)
			{
				Release(OccupantUID);
			}
			else if (Phase == BedPhase.Entering)
			{
				remaining -= dt;
				if (!(remaining > 0f))
				{
					Phase = BedPhase.HalfLying;
					Publish(0uL);
					Config.Drawer?.TryInitRandomItemsForSeatedPlayer();
				}
			}
		}
	}

	public override void OnPassive()
	{
		if (Config != null && NetRuntime.IsServer)
		{
			Release(OccupantUID);
		}
		else if (OccupantUID != 0L)
		{
			MonoSingletonT<UnitManager>.Instance.GetUnitByUID(OccupantUID)?.GetComponent<StudentBedComponent>()?.ClearBed(this, normalExit: false, default);
		}
		BedManager.Unregister(this);
		RestorePillow();
		if (Config != null)
		{
			Config.Bed = null;
		}
		Config = null;
	}

	public override void OnDisBindObj(ObjectModel obj)
	{
		OnPassive();
	}

	public void GetInterectShow(ref List<InterectData> data)
	{
		data.Clear();
		if (CanEnter(MonoSingletonT<UnitManager>.Instance.localPlayer))
		{
			data.Add(new InterectData(eCmdType.Interect1, SingletonT<LocalizationMgr>.Instance.GetText("Unit_Interact_GetInBed")));
		}
	}

	public void Interect(eCmdType command, eClickType click, float hold)
	{
		if (command == eCmdType.Interect1 && click == eClickType.Down && CanEnter(MonoSingletonT<UnitManager>.Instance.localPlayer))
		{
			MonoSingletonT<UnitManager>.Instance.localPlayer.GetComponent<StudentBedComponent>()?.Request(this, BedAction.Enter);
		}
	}

	public void OnSelect(Unit from, RaycastHit hit)
	{
		if (!SingletonT<UIManager>.Instance.IsUIOpen(EUIWindowType.Interection))
		{
			SingletonT<UIManager>.Instance.ShowUI(EUIWindowType.Interection, new UIInterectData
			{
				Target = base.owner
			}).Forget();
		}
	}

	public void OnDisSelect()
	{
		if (SingletonT<UIManager>.Instance.IsUIOpen(EUIWindowType.Interection))
		{
			SingletonT<UIManager>.Instance.CloseUI(EUIWindowType.Interection);
		}
	}

	public void OnUse(bool use, bool result)
	{
	}
}
