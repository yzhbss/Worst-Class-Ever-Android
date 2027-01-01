using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using UnityEngine;

public class SportsEquipmentComponent : UnitComponent, IInterectComponent, IUnitComponent, IComponent, IRecycle, IDisposable
{
	private ulong reservedNPC;

	private float reservationUntil;

	private Vector3 exitPosition;

	private float queryRemaining;

	private bool receivedState;

	private bool pendingOccupant;

	private float nextOccupantRetry;

	private SportsEquipmentState_S2C lastState;

	public SportsEquipmentConfig Config { get; private set; }

	public Transform ActPos { get; private set; }

	public ulong OccupantUID { get; private set; }

	public uint Version { get; private set; }

	public bool Ready
	{
		get
		{
			if (base.IsActive && Config != null && ActPos != null)
			{
				return !string.IsNullOrEmpty(Config.animationBool);
			}
			return false;
		}
	}

	internal override bool ShouldRunUpdate
	{
		get
		{
			if (!NetRuntime.IsServer)
			{
				if (receivedState)
				{
					if (pendingOccupant)
					{
						return Time.unscaledTime >= nextOccupantRetry;
					}
					return false;
				}
				return true;
			}
			return OccupantUID != 0;
		}
	}

	public bool TryReserveNPC(Unit npc)
	{
		if (!NetRuntime.IsServer || !Ready || OccupantUID != 0L || npc == null || !npc.isActived || npc.IsDead || (reservedNPC != 0L && reservedNPC != npc.UID && Time.time < reservationUntil))
		{
			return false;
		}
		reservedNPC = npc.UID;
		reservationUntil = Time.time + ConfigManager.GameSetting.NpcSportsReservationDuration;
		return true;
	}

	public void ReleaseNPCReservation(ulong uid)
	{
		if (reservedNPC == uid)
		{
			reservedNPC = 0uL;
			reservationUntil = 0f;
		}
	}

	internal void RetryOccupant(ulong uid)
	{
		if (!NetRuntime.IsServer && uid != 0L && lastState.occupantUID == uid)
		{
			pendingOccupant = true;
			nextOccupantRetry = 0f;
		}
	}

	public override void OnBindObj(ObjectModel obj)
	{
		base.OnBindObj(obj);
		Config = obj.GetComponent<SportsEquipmentConfig>();
		ActPos = obj.GetPart(EUnitPartType.Part1);
		base.owner.GetComponent<SyncTransformComponet>()?.SetBlockSyncEnt(isStop: true);
		if (!NetRuntime.IsServer && receivedState)
		{
			OccupantUID = lastState.occupantUID;
			RetryOccupant(OccupantUID);
		}
	}

	public bool CanEnter(Unit player)
	{
		if (Ready && OccupantUID == 0L && player != null && player.isActived && player.IsStudent && (player.isPlayer || reservedNPC == 0L || reservedNPC == player.UID || Time.time >= reservationUntil) && !player.IsDead && !player.BodyActionsBlocked && player.transform != null && player.GetComponent<StudentSportsComponent>()?.Equipment == null && (player.CurState() == 0 || player.CurState() == 1))
		{
			return Vector3.Distance(player.Position, base.owner.Position) <= ConfigManager.GameSetting.InteractionSportsEquipmentDistance;
		}
		return false;
	}

	public bool Execute(Unit player, SportsEquipmentRequest_C2S request)
	{
		if (!NetRuntime.IsServer || player == null || request.expectedVersion != Version)
		{
			return false;
		}
		if (request.enter)
		{
			if (!CanEnter(player) || player.GetComponent<StudentSportsComponent>() == null)
			{
				return false;
			}
			reservedNPC = 0uL;
			reservationUntil = 0f;
			exitPosition = player.Position;
			OccupantUID = player.UID;
			Publish(0uL);
			return true;
		}
		if (OccupantUID != player.UID || player.IsBeControlled())
		{
			return false;
		}
		Release(player.UID, normalExit: true);
		return true;
	}

	public SportsEquipmentState_S2C CreateState()
	{
		return new SportsEquipmentState_S2C
		{
			equipmentUID = base.owner.UID,
			occupantUID = OccupantUID,
			version = Version,
			exitPosition = exitPosition
		};
	}

	private void Publish(ulong released = 0uL, bool normalExit = false)
	{
		Version++;
		lastState = CreateState();
		lastState.releasedUID = released;
		lastState.normalExit = normalExit;
		ApplyActors(lastState);
		MonoSingletonT<RoomManager>.Instance.BroadcastToAllExceptHost(lastState);
	}

	public void Release(ulong playerUID, bool normalExit = false)
	{
		if (NetRuntime.IsServer && playerUID != 0L && OccupantUID == playerUID)
		{
			OccupantUID = 0uL;
			Publish(playerUID, normalExit);
		}
	}

	public void Apply(SportsEquipmentState_S2C state)
	{
		if (!receivedState || state.version > Version)
		{
			receivedState = true;
			ulong occupantUID = OccupantUID;
			Version = state.version;
			OccupantUID = state.occupantUID;
			exitPosition = state.exitPosition;
			lastState = state;
			if (occupantUID != 0L && occupantUID != OccupantUID && occupantUID != state.releasedUID)
			{
				MonoSingletonT<UnitManager>.Instance.GetUnitByUID(occupantUID)?.GetComponent<StudentSportsComponent>()?.ClearEquipment(this, normalExit: false, default);
			}
			ApplyActors(state);
		}
	}

	private void ApplyActors(SportsEquipmentState_S2C state)
	{
		if (state.releasedUID != 0L)
		{
			MonoSingletonT<UnitManager>.Instance.GetUnitByUID(state.releasedUID)?.GetComponent<StudentSportsComponent>()?.ClearEquipment(this, state.normalExit, state.exitPosition);
		}
		pendingOccupant = false;
		if (state.occupantUID != 0L)
		{
			ApplyOccupant(state.occupantUID);
		}
	}

	private void ApplyOccupant(ulong uid)
	{
		StudentSportsComponent studentSportsComponent = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(uid)?.GetComponent<StudentSportsComponent>();
		if (Ready)
		{
			studentSportsComponent?.ApplyEquipment(this);
		}
		pendingOccupant = !NetRuntime.IsServer && (studentSportsComponent == null || studentSportsComponent.Equipment != this || studentSportsComponent.owner.CurState() != 106);
		nextOccupantRetry = Time.unscaledTime + 0.15f;
	}

	public override void OnUpdate(float dt)
	{
		base.OnUpdate(dt);
		if (!Ready)
		{
			return;
		}
		if (NetRuntime.IsServer)
		{
			Unit unit = ((OccupantUID == 0L) ? null : MonoSingletonT<UnitManager>.Instance.GetUnitByUID(OccupantUID));
			if (OccupantUID != 0L && (unit == null || !unit.isActived || unit.IsDead || unit.IsBeControlled() || unit.CurState() != 106))
			{
				Release(OccupantUID);
			}
			return;
		}
		if (!receivedState)
		{
			queryRemaining -= dt;
		}
		if (!receivedState && queryRemaining <= 0f)
		{
			queryRemaining = 2f;
			MonoSingletonT<RoomManager>.Instance.SendToServer(new SportsEquipmentQuery_C2S
			{
				equipmentUID = base.owner.UID
			});
		}
		if (pendingOccupant)
		{
			ApplyOccupant(lastState.occupantUID);
		}
	}

	public void GetInterectShow(ref List<InterectData> data)
	{
		data.Clear();
		if (CanEnter(MonoSingletonT<UnitManager>.Instance.localPlayer))
		{
			data.Add(new InterectData(eCmdType.Interect1, SingletonT<LocalizationMgr>.Instance.GetText("Unit_Interact_Exercise")));
		}
	}

	public void Interect(eCmdType command, eClickType click, float hold)
	{
		Unit localPlayer = MonoSingletonT<UnitManager>.Instance.localPlayer;
		if (command == eCmdType.Interect1 && click == eClickType.Down && CanEnter(localPlayer))
		{
			localPlayer.GetComponent<StudentSportsComponent>()?.Request(this, enter: true);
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

	public override void OnResetData()
	{
		reservedNPC = 0uL;
		reservationUntil = 0f;
		if (NetRuntime.IsServer)
		{
			Release(OccupantUID);
		}
		base.OnResetData();
	}

	public override void OnPassive()
	{
		reservedNPC = 0uL;
		reservationUntil = 0f;
		if (OccupantUID != 0L && MonoSingletonT<UnitManager>.IsSingletonActive())
		{
			MonoSingletonT<UnitManager>.Instance.GetUnitByUID(OccupantUID)?.GetComponent<StudentSportsComponent>()?.ClearEquipment(this, normalExit: false, default);
		}
		OccupantUID = 0uL;
		pendingOccupant = false;
		base.OnPassive();
	}

	public override void OnDisBindObj(ObjectModel obj)
	{
		OnPassive();
		Config = null;
		ActPos = null;
		base.OnDisBindObj(obj);
	}

	public override void OnRecycle()
	{
		Config = null;
		ActPos = null;
		OccupantUID = (reservedNPC = 0uL);
		Version = 0u;
		reservationUntil = 0f;
		queryRemaining = 0f;
		receivedState = false;
		exitPosition = default;
		pendingOccupant = false;
		lastState = default;
		base.owner = null;
		base.OnRecycle();
	}
}
