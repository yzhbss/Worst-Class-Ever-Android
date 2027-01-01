using Mirror;
using UnityEngine;
using cfg;

public sealed class PlayerDroneComponent : UnitComponent
{
	private DroneComponent drone;

	private DronePilotView view;

	private DroneInteraction interaction;

	private int floor;

	private bool exitRequested;

	private ulong lastDeployedAirframe;

	public DroneFlightNet State { get; private set; }

	public bool IsPiloting => view != null;

	public Collider Hull => drone?.Hull;

	internal DroneSettings Settings
	{
		get
		{
			if (!(drone?.Config != null))
			{
				return null;
			}
			return drone.Config.settings;
		}
	}

	internal Item ItemConfig => drone?.ItemConfig;

	internal Vector3 SpeedLimits => drone.SpeedLimits;

	private bool BodyAvailable
	{
		get
		{
			if (base.owner.isActived && base.owner.transform != null && !base.owner.IsDead && !base.owner.IsStun && !base.owner.IsBeControlled() && !base.owner.IsOnCaptureMount && base.owner.GetComponent<BeCatchedComponent>()?.catcher == null)
			{
				InputComponent component = base.owner.GetComponent<InputComponent>();
				if ((component == null || !component.IsControlLocked) && (!base.owner.isLocalPlayer || !MonoSingletonT<InputManager>.Instance.FrozedPlayerInput))
				{
					if (!base.owner.IsHalfLying)
					{
						int num = base.owner.CurState();
						return num == 0 || num == 1 || num == 100 || num == 104;
					}
					return true;
				}
			}
			return false;
		}
	}

	internal bool CanDeploy
	{
		get
		{
			if (State.token == 0L && base.owner.isPlayer && base.owner.IsStudent)
			{
				return BodyAvailable;
			}
			return false;
		}
	}

	internal DroneInteraction Interaction => interaction ?? (interaction = new DroneInteraction(this));

	internal bool CanInteract
	{
		get
		{
			if (!exitRequested && State.token != 0L)
			{
				DroneComponent droneComponent = drone;
				if (droneComponent != null && droneComponent.IsFlying && drone.Config != null && BodyAvailable && NetRuntime.SessionTime < State.endsAt)
				{
					if (NetRuntime.IsServer)
					{
						return floor == MonoSingletonT<ClassroomManager>.Instance.currentFloor;
					}
					return true;
				}
			}
			return false;
		}
	}

	internal bool TryLaunch(Unit item, DroneDeployRequest_C2S request)
	{
		if (!NetRuntime.IsServer || !CanDeploy || request.airframeUID <= lastDeployedAirframe || !(request.yaw >= 0f) || !(request.yaw <= 360f) || !SphereSweep.IsFinite(request.position))
		{
			return false;
		}
		Room currentRoom = MonoSingletonT<RoomManager>.Instance.CurrentRoom;
		uint joinId = UnitUID.GetJoinId(request.airframeUID);
		if (currentRoom == null || joinId == 0 || joinId != currentRoom.GetJoinIdBySeatIndex(currentRoom.GetPlayerSeatIndex(base.owner.UID)) || UnitUID.GetSequence(request.airframeUID) <= 1)
		{
			return false;
		}
		DroneComponent droneComponent = MonoSingletonT<UnitManager>.Instance.CreateDroneUnit(6106, request.airframeUID, request.position, request.yaw);
		if (droneComponent == null || droneComponent.Config == null || droneComponent.Config.itemID != item.ID)
		{
			droneComponent?.owner.Back();
			MonoSingletonT<GameNotifyManager>.Instance.RejectForPlayer(base.owner, "Drone_Blocked");
			return false;
		}
		DroneFlightNet flight = new DroneFlightNet
		{
			token = item.UID,
			airframeUID = request.airframeUID,
			origin = request.position,
			position = request.position,
			yaw = request.yaw,
			range = Mathf.Max(0.5f, droneComponent.ItemConfig.DroneRange),
			endsAt = NetRuntime.SessionTime + (double)Mathf.Max(0.1f, droneComponent.ItemConfig.DroneDuration)
		};
		StartFlight(flight, droneComponent);
		MonoSingletonT<RoomManager>.Instance.BroadcastToAllExceptHost(new DroneLaunched_S2C
		{
			pilot = base.owner.UID,
			flight = flight
		});
		return true;
	}

	internal void ApplyLaunch(DroneFlightNet flight)
	{
		if (flight.airframeUID > lastDeployedAirframe && flight.airframeUID > State.airframeUID)
		{
			Clear(destroyed: false, default);
			DroneComponent spawned = MonoSingletonT<UnitManager>.Instance.CreateDroneUnit(6106, flight.airframeUID, flight.position, flight.yaw);
			StartFlight(flight, spawned);
		}
	}

	private void StartFlight(DroneFlightNet flight, DroneComponent spawned)
	{
		lastDeployedAirframe = flight.airframeUID;
		State = flight;
		floor = MonoSingletonT<ClassroomManager>.Instance.currentFloor;
		AttachDrone(spawned, flight);
		StudentItemUseComponent component = base.owner.GetComponent<StudentItemUseComponent>();
		if (component?.currentHoldUnit?.UID == flight.token)
		{
			component.ClearHandItem(backItem: false);
		}
		TryEnterView();
	}

	private void AttachDrone(DroneComponent spawned, DroneFlightNet flight)
	{
		drone = spawned;
		if (drone != null)
		{
			drone.FlightChanged += OnFlightChanged;
			drone.EndRequested += OnEndRequested;
			drone.Removed += OnDroneRemoved;
			drone.BeginFlight(base.owner.UID, flight);
		}
	}

	private void OnFlightChanged(DroneComponent source)
	{
		if (source == drone)
		{
			if (State.endsAt != source.State.endsAt || State.token != source.State.token)
			{
				PlayerHudDurationSource.Changed(base.owner);
			}
			State = source.State;
		}
	}

	private void OnEndRequested(DroneComponent source, bool destroyed)
	{
		if (source == drone)
		{
			EndServer(State.token, destroyed);
		}
	}

	private void DetachDrone()
	{
		if (drone != null)
		{
			drone.FlightChanged -= OnFlightChanged;
			drone.EndRequested -= OnEndRequested;
			drone.Removed -= OnDroneRemoved;
			drone = null;
		}
	}

	private void OnDroneRemoved(DroneComponent source)
	{
		if (source == drone)
		{
			DetachDrone();
			StopFlight();
		}
	}

	private void TryEnterView()
	{
		if (!base.owner.isLocalPlayer || view != null || exitRequested || drone?.Config == null)
		{
			return;
		}
		CameraComponent component = base.owner.GetComponent<CameraComponent>();
		if (!(component?.VirtualCamera == null) && !(component.MainCamera == null))
		{
			InputComponent component2 = base.owner.GetComponent<InputComponent>();
			component2?.ForceStopMove();
			component2?.ChangeRunningState(isRunning: false);
			if (base.owner.CurState() == 1)
			{
				base.owner.ChangeState(EUnitFsmStateType.PlayerIdle);
			}
			view = new DronePilotView(this, component, State);
			PlayerHudDurationSource.Changed(base.owner);
		}
	}

	internal void SetLocalFlightInput(Vector3 movement, float yaw)
	{
		drone?.SetLocalFlightInput(movement, yaw);
	}

	internal void ReceivePilotPose(NetworkConnectionToClient connection, DronePose_C2S pose, int channel)
	{
		drone?.ReceivePilotPose(connection, pose, channel);
	}

	public void RequestExit()
	{
		CloseView();
		if (!exitRequested && State.token != 0L)
		{
			exitRequested = true;
			if (NetRuntime.IsServer)
			{
				EndServer(State.token);
				return;
			}
			MonoSingletonT<RoomManager>.Instance.SendToServer(new ExitDrone_C2S
			{
				token = State.token
			});
		}
	}

	public override void OnUpdate(float dt)
	{
		DroneFlightNet state = State;
		if (state.token == 0L)
		{
			CloseView();
		}
		else if (!NetRuntime.HasSession)
		{
			Clear(destroyed: false, default);
		}
		else if (NetRuntime.IsServer && (!BodyAvailable || NetRuntime.SessionTime >= state.endsAt || floor != MonoSingletonT<ClassroomManager>.Instance.currentFloor))
		{
			EndServer(state.token);
		}
		else if (drone?.Config == null)
		{
			if (base.owner.isLocalPlayer)
			{
				RequestExit();
			}
		}
		else if (base.owner.isLocalPlayer && (!BodyAvailable || NetRuntime.SessionTime >= state.endsAt))
		{
			RequestExit();
			CloseView();
		}
		else
		{
			TryEnterView();
		}
	}

	public override void OnLateUpdate(float dt)
	{
		if (State.token == 0L || drone?.Config == null || !drone.IsFlying)
		{
			CloseView();
		}
		else
		{
			view?.Update(drone.DisplayPosition, drone.Tilt, dt);
		}
	}

	public override void OnFixedUpdate(float dt)
	{
		if (NetRuntime.IsServer && State.token != 0L && (!BodyAvailable || NetRuntime.SessionTime >= State.endsAt))
		{
			EndServer(State.token);
		}
	}

	public void ApplyPose(DronePose_S2C pose, int channel)
	{
		drone?.ApplyPose(pose, channel);
	}

	internal void ApplyReportedHit(ulong token, ulong attacker)
	{
		if (State.token == token)
		{
			DroneComponent droneComponent = drone;
			if (droneComponent != null && droneComponent.State.token == token)
			{
				drone.Hit(attacker);
			}
		}
	}

	internal void EndServer(ulong token, bool destroyed = false)
	{
		if (NetRuntime.IsServer && token != 0L && token == State.token)
		{
			DroneEnded_S2C droneEnded_S2C = new DroneEnded_S2C
			{
				pilot = base.owner.UID,
				token = token,
				position = State.position,
				yaw = State.yaw,
				destroyed = destroyed,
				expired = (!destroyed && NetRuntime.SessionTime >= State.endsAt)
			};
			ApplyEnd(droneEnded_S2C);
			MonoSingletonT<RoomManager>.Instance.BroadcastToAllExceptHost(droneEnded_S2C);
		}
	}

	public void ApplyEnd(DroneEnded_S2C end)
	{
		if (end.token != 0L && end.token == State.token)
		{
			lastDeployedAirframe = State.airframeUID;
			Clear(end.destroyed, end.position, end.yaw);
			if (base.owner.isLocalPlayer && (end.destroyed || end.expired))
			{
				MonoSingletonT<GameNotifyManager>.Instance.QueueLocalizedNotice(end.destroyed ? "Drone_Destroyed" : "Drone_Expired");
			}
		}
	}

	private void Clear(bool destroyed, Vector3 position, float yaw = 0f)
	{
		CloseView();
		interaction?.Close();
		interaction = null;
		DroneComponent droneComponent = drone;
		DetachDrone();
		droneComponent?.EndFlight(destroyed, position, yaw);
		State = default;
		exitRequested = false;
	}

	public override void OnResetData()
	{
		StopFlight();
	}

	public override void OnPassive()
	{
		StopFlight();
	}

	private void StopFlight()
	{
		if (State.token != 0L && NetRuntime.HasSession && NetRuntime.IsServer)
		{
			EndServer(State.token);
		}
		else
		{
			Clear(destroyed: false, default);
		}
	}

	private void CloseView()
	{
		if (view != null)
		{
			view.Close();
			SetLocalFlightInput(Vector3.zero, State.yaw);
			view = null;
			PlayerHudDurationSource.Changed(base.owner);
		}
	}

	public override void OnRecycle()
	{
		Clear(destroyed: false, default);
		lastDeployedAirframe = 0uL;
	}
}
