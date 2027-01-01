using System;
using System.Collections.Generic;
using Cinemachine;
using Cysharp.Threading.Tasks;
using Mirror;
using UnityEngine;

public sealed class ElevatorComponent : UnitComponent, IInterectComponent, IUnitComponent, IComponent, IRecycle, IDisposable
{
	private ElevatorState_S2C state;

	private static readonly int ButtonParameter = Animator.StringToHash("button");

	private const string HappyTip = "Happy！";

	private static readonly ElevatorButtonType[] HappySequence = new ElevatorButtonType[6]
	{
		ElevatorButtonType.Floor9,
		ElevatorButtonType.Floor3,
		ElevatorButtonType.Floor1,
		ElevatorButtonType.Floor2,
		ElevatorButtonType.Floor1,
		ElevatorButtonType.Floor2
	};

	private readonly Dictionary<ulong, int> happyProgress = new Dictionary<ulong, int>();

	private int OpenDoorParameter;

	private int CloseDoorParameter;

	private int resetButtonFrame = -1;

	private ElevatorButtonConfig selected;

	private bool ready;

	private double nextStateRequest;

	private ElevatorState_S2C? lastPublishedState;

	private float doorRemaining;

	private float doorDuration;

	private float doorFrom;

	private float doorTo;

	private float doorAmount;

	private ElevatorCameraEffect cameraEffect;

	private const float PreviewTimeout = 30f;

	private readonly Dictionary<ulong, bool> previewResponses = new Dictionary<ulong, bool>();

	private float previewWait;

	private uint reportedTrip;

	public ElevatorConfig Config { get; private set; }

	public ElevatorState State => state.state;

	public int SelectedFloor
	{
		get
		{
			if (!ready || !state.hasSelection || !ClassroomManager.IsClassroomFloor((int)state.selectedButtonType))
			{
				return 0;
			}
			return (int)state.selectedButtonType;
		}
	}

	internal int? LocalPreparedFloor
	{
		get
		{
			int selectedFloor = SelectedFloor;
			if (selectedFloor != 15)
			{
				return selectedFloor;
			}
			if (State == ElevatorState.Processing)
			{
				return null;
			}
			if (State != ElevatorState.Traveling || !MonoSingletonT<UnitManager>.IsSingletonActive())
			{
				return 0;
			}
			Unit localPlayer = MonoSingletonT<UnitManager>.Instance.localPlayer;
			return (localPlayer != null && localPlayer.isActived && !localPlayer.IsDead && localPlayer.transform != null && (localPlayer.LastArrivedFloor ?? 2) == Config.floorNumber && Config.ContainsPlayer(localPlayer.Position)) ? selectedFloor : 0;
		}
	}

	private bool WaitForPreview
	{
		get
		{
			if (SelectedFloor == 15)
			{
				return MonoSingletonT<ClassroomManager>.Instance.curState == EClassroomState.BeforeClass;
			}
			return false;
		}
	}

	private static bool Authority => NetRuntime.IsAuthority;

	private static bool LeavingRoom => ClassroomConfig.Active?.IsLeavingRoom ?? false;

	private bool DoorsBlockedDuringClass
	{
		get
		{
			if (!Config.backroomsReturnOnly && MonoSingletonT<ClassroomManager>.Instance != null)
			{
				return MonoSingletonT<ClassroomManager>.Instance.curState == EClassroomState.Classing;
			}
			return false;
		}
	}

	private float DoorAmount => doorAmount;

	public event Action<ElevatorState> StateChanged;

	public event Action<ElevatorButtonType> ButtonConfirmed;

	internal static bool HasLeftOrIsLeavingFloor(Unit player, int floorNumber)
	{
		if (player == null || !player.isPlayer)
		{
			return false;
		}
		int? lastArrivedFloor = player.LastArrivedFloor;
		if (lastArrivedFloor.HasValue)
		{
			int valueOrDefault = lastArrivedFloor.GetValueOrDefault();
			if (valueOrDefault != floorNumber)
			{
				return true;
			}
		}
		Vector3? vector = ((player.transform != null) ? new Vector3?(player.Position) : player.GetData<TransformData>()?.Position);
		if (!vector.HasValue)
		{
			return false;
		}
		foreach (Unit value in MonoSingletonT<UnitManager>.Instance.unitsDict.Values)
		{
			if (!value.isActived || value.UnitSubType != EUnitSubType.Elevator)
			{
				continue;
			}
			ElevatorComponent component = value.GetComponent<ElevatorComponent>();
			if (component?.Config == null || component.Config.floorNumber != floorNumber)
			{
				continue;
			}
			ElevatorState elevatorState = component.State;
			if (elevatorState == ElevatorState.Closing || elevatorState == ElevatorState.Traveling || elevatorState == ElevatorState.Processing)
			{
				int selectedFloor = component.SelectedFloor;
				if (selectedFloor != 0 && selectedFloor != floorNumber && component.Config.ContainsPlayer(vector.Value))
				{
					return true;
				}
			}
		}
		return false;
	}

	public override void OnBindObj(ObjectModel obj)
	{
		Release();
		Config = obj.GetComponent<ElevatorConfig>();
		if (Config == null)
		{
			return;
		}
		HashSet<ElevatorButtonType> hashSet = new HashSet<ElevatorButtonType>();
		if (Config.animator == null)
		{
			Config.animator = obj.GetComponentInChildren<Animator>(includeInactive: true);
		}
		if (Config.buttons == null || Config.animator == null)
		{
			InvalidConfig(obj);
			return;
		}
		if (!TryFindTrigger("openDoor", out OpenDoorParameter) || !TryFindTrigger("closeDoor", out CloseDoorParameter))
		{
			InvalidConfig(obj);
			return;
		}
		foreach (ElevatorButtonConfig button in Config.buttons)
		{
			if (button == null || button.Elevator != Config || !Enum.IsDefined(typeof(ElevatorButtonType), button.buttonType) || !hashSet.Add(button.buttonType))
			{
				InvalidConfig(obj);
				return;
			}
		}
		Config.animator.SetInteger(ButtonParameter, 0);
		Config.animator.ResetTrigger(OpenDoorParameter);
		Config.animator.ResetTrigger(CloseDoorParameter);
		state = new ElevatorState_S2C
		{
			unitUID = base.owner.UID,
			state = ElevatorState.Closed,
			coverUnlocked = (Authority && MonoSingletonT<ClassroomManager>.IsSingletonActive() && MonoSingletonT<ClassroomManager>.Instance.DebugBackroomsElevatorUnlocked)
		};
		Config.SetCoverOpen(open: false, immediate: true);
		ready = Authority;
		RefreshButtonMaterials();
		if (ready)
		{
			if (Config.openOnStart)
			{
				OpenDoors();
			}
			else
			{
				Publish();
			}
		}
	}

	private void InvalidConfig(ObjectModel obj)
	{
		Release();
	}

	private bool TryFindTrigger(string name, out int hash)
	{
		AnimatorControllerParameter[] parameters = Config.animator.parameters;
		foreach (AnimatorControllerParameter animatorControllerParameter in parameters)
		{
			if (animatorControllerParameter.type == AnimatorControllerParameterType.Trigger && string.Equals(animatorControllerParameter.name, name, StringComparison.OrdinalIgnoreCase))
			{
				hash = animatorControllerParameter.nameHash;
				return true;
			}
		}
		hash = 0;
		return false;
	}

	public bool CanSelect(Unit player, ElevatorButtonConfig button)
	{
		if (!LeavingRoom && base.IsActive && ready && Config != null && Config.isActiveAndEnabled && State != ElevatorState.Processing && player != null && player.isPlayer && player.isActived && !player.IsDead && button != null && button.isActiveAndEnabled && button.Elevator == Config && Config.buttons.Contains(button))
		{
			return CanPressButtonType(button.buttonType);
		}
		return false;
	}

	private bool CanPressButtonType(ElevatorButtonType buttonType)
	{
		if (buttonType == ElevatorButtonType.EmergencyCover)
		{
			if (State == ElevatorState.Open)
			{
				return Config.emergencyCover != null;
			}
			return false;
		}
		if (IsCoveredButton(buttonType))
		{
			if (State == ElevatorState.Open && state.coverUnlocked)
			{
				return Config.CoverReady;
			}
			return false;
		}
		if (ElevatorButtonConfig.IsReserved(buttonType))
		{
			return State == ElevatorState.Open;
		}
		if (DoorsBlockedDuringClass && (buttonType == ElevatorButtonType.OpenDoor || buttonType == ElevatorButtonType.CloseDoor))
		{
			return true;
		}
		if (buttonType == ElevatorButtonType.OpenDoor)
		{
			return State == ElevatorState.Closed;
		}
		if (State == ElevatorState.Open)
		{
			if (buttonType != ElevatorButtonType.CloseDoor)
			{
				return ClassroomManager.IsClassroomFloor((int)buttonType);
			}
			return true;
		}
		return false;
	}

	private bool AreCurrentFloorPlayersInside()
	{
		if (Config == null || Config.cabinArea == null || MonoSingletonT<UnitManager>.Instance == null)
		{
			return false;
		}
		bool result = false;
		foreach (Unit player in MonoSingletonT<UnitManager>.Instance.playerList)
		{
			if (player == null || !player.isPlayer || !player.isActived || player.IsDead || (player.LastArrivedFloor ?? 2) != Config.floorNumber)
			{
				continue;
			}
			if (Config.backroomsReturnOnly)
			{
				if (player.transform != null && Config.ContainsPlayer(player.Position))
				{
					return true;
				}
				continue;
			}
			result = true;
			if (player.transform == null || !Config.ContainsPlayer(player.Position))
			{
				return false;
			}
		}
		return result;
	}

	private static bool IsCoveredButton(ElevatorButtonType type)
	{
		if (type != ElevatorButtonType.AnomalyFloor)
		{
			return type == ElevatorButtonType.BackroomsFloor;
		}
		return true;
	}

	internal void SetCoverUnlocked(bool unlocked)
	{
		if (Authority && ready && !(Config == null) && !(Config.emergencyCover == null) && state.coverUnlocked != unlocked)
		{
			state.coverUnlocked = unlocked;
			if (!unlocked)
			{
				state.coverOpen = false;
			}
			ApplyCoverState();
			Publish();
		}
	}

	private void ApplyCoverState(bool immediate = false)
	{
		Config.SetCoverOpen(state.coverOpen, immediate);
		if (selected != null && selected.buttonType == ElevatorButtonType.EmergencyCover)
		{
			(SingletonT<UIManager>.Instance.GetOpenUI(EUIWindowType.Interection) as UIInterectionView)?.RefreshInterect(base.owner);
		}
	}

	public bool TryPress(Unit player, ElevatorButtonType buttonType)
	{
		ElevatorButtonConfig elevatorButtonConfig = Config?.buttons?.Find((ElevatorButtonConfig b) => b != null && b.buttonType == buttonType);
		if (!Authority || !CanSelect(player, elevatorButtonConfig))
		{
			return RejectPress(buttonType, "按钮不可交互或当前门状态不允许操作");
		}
		if (buttonType == ElevatorButtonType.EmergencyCover)
		{
			if (!state.coverUnlocked)
			{
				return ShowPressTip(player, "Unit_Name_ZWKF");
			}
			state.coverOpen = !state.coverOpen;
			ApplyCoverState();
			Publish();
			return true;
		}
		if (ElevatorButtonConfig.IsReserved(buttonType))
		{
			return ShowPressTip(player, "Unit_Name_ZWKF");
		}
		SyncButtonAnimation(buttonType);
		CheckHappySequence(player, buttonType);
		if (DoorsBlockedDuringClass && (buttonType == ElevatorButtonType.OpenDoor || buttonType == ElevatorButtonType.CloseDoor))
		{
			return ShowPressTip(player, "Unit_Elevator_ClassInProgress");
		}
		if (buttonType == ElevatorButtonType.OpenDoor)
		{
			OpenDoors();
			return true;
		}
		ElevatorComponent destination;
		if (buttonType == ElevatorButtonType.CloseDoor)
		{
			if (!state.hasSelection)
			{
				return ShowPressTip(player, "Unit_Name_SWXZLC");
			}
			if (state.selectedButtonType == (ElevatorButtonType)Config.floorNumber)
			{
				return ShowPressTip(player, "Unit_Name_YZGLC");
			}
			if (!AreCurrentFloorPlayersInside())
			{
				return ShowPressTip(player, "Unit_Name_RYWDQ");
			}
			if (!TryGetDestination(state.selectedButtonType, out destination))
			{
				return RejectPress(buttonType, SingletonT<LocalizationMgr>.Instance.GetText("Unit_Name_MBDTWPZ"));
			}
			CloseDoors();
			return true;
		}
		if (buttonType != (ElevatorButtonType)Config.floorNumber && !TryGetDestination(buttonType, out destination))
		{
			return RejectPress(buttonType, SingletonT<LocalizationMgr>.Instance.GetText("Unit_Name_MBDTBXGB"));
		}
		state.hasSelection = true;
		state.selectedButtonType = elevatorButtonConfig.buttonType;
		Publish();
		return true;
	}

	private void CheckHappySequence(Unit player, ElevatorButtonType buttonType)
	{
		happyProgress.TryGetValue(player.UID, out var value);
		if (buttonType != HappySequence[value])
		{
			if (buttonType == HappySequence[0])
			{
				happyProgress[player.UID] = 1;
			}
			else
			{
				happyProgress.Remove(player.UID);
			}
			return;
		}
		value++;
		if (value < HappySequence.Length)
		{
			happyProgress[player.UID] = value;
			return;
		}
		happyProgress.Remove(player.UID);
		SendButtonTip(player, "Happy！");
	}

	private static bool ShowPressTip(Unit player, string textKey)
	{
		SendButtonTip(player, textKey);
		return false;
	}

	private static void SendButtonTip(Unit player, string text)
	{
		if (player.isLocalPlayer)
		{
			DisplayButtonTip(text);
		}
		else if (NetRuntime.IsServer)
		{
			MonoSingletonT<RoomManager>.Instance.SendToClientByUID(player.UID, new ElevatorTip_S2C
			{
				text = text
			});
		}
	}

	internal static void DisplayButtonTip(string text)
	{
		if (text == "Happy！")
		{
			MonoSingletonT<GameNotifyManager>.Instance.ShowCommonNotify(text, null, 2f);
		}
		else
		{
			MonoSingletonT<GameNotifyManager>.Instance.ShowRejected(text);
		}
	}

	private bool RejectPress(ElevatorButtonType buttonType, string reason)
	{
		Debug.LogWarning($"电梯按钮 {buttonType} 未执行：{reason}，门状态={State}，ready={ready}，已选择={state.hasSelection}", (Config != null) ? Config.gameObject : null);
		return false;
	}

	public override void OnFixedUpdate(float dt)
	{
		if (LeavingRoom || !Authority || !base.IsActive || !ready || Config == null || !Config.isActiveAndEnabled)
		{
			return;
		}
		dt = Mathf.Max(0f, dt);
		if ((State == ElevatorState.Closing || State == ElevatorState.Traveling) && !AreCurrentFloorPlayersInside())
		{
			state.hasSelection = false;
			state.selectedButtonType = (ElevatorButtonType)0;
			state.rideRemaining = 0f;
			Change(ElevatorState.Opening, Mathf.Max(0.01f, ConfigManager.LevelSceneSetting.elevatorDoorDuration));
			return;
		}
		if (State == ElevatorState.Traveling)
		{
			state.rideRemaining = Mathf.Max(0f, state.rideRemaining - dt);
			if (state.rideRemaining <= 0f)
			{
				ElevatorButtonType selectedButtonType = state.selectedButtonType;
				if (!WaitForPreview || PassengersReady(dt))
				{
					Change(ElevatorState.Processing);
					if (TransferPassengers(selectedButtonType))
					{
						ButtonConfirmed?.Invoke(selectedButtonType);
						return;
					}
					DebugUtil.LogI(Config, "本次电梯传送取消，重新开门。");
					CompleteButtonAction();
				}
				return;
			}
		}
		if (State != ElevatorState.Opening && State != ElevatorState.Closing)
		{
			return;
		}
		doorRemaining = Mathf.Max(0f, doorRemaining - dt);
		if (!(doorRemaining <= 0f))
		{
			return;
		}
		if (State == ElevatorState.Opening)
		{
			Change(ElevatorState.Open);
		}
		else if (state.hasSelection)
		{
			Change(ElevatorState.Processing);
			if (!BeginRide())
			{
				CompleteButtonAction();
			}
		}
		else
		{
			Change(ElevatorState.Closed);
		}
	}

	internal void ConfirmPreview(ulong uid, uint trip, bool failed)
	{
		if (Authority && State == ElevatorState.Traveling && state.trip == trip && WaitForPreview)
		{
			previewResponses[uid] = !failed;
		}
	}

	private bool PassengersReady(float dt)
	{
		previewWait += dt;
		foreach (Unit player in MonoSingletonT<UnitManager>.Instance.playerList)
		{
			if (player == null || !player.isPlayer || !player.isActived || player.IsDead || player.transform == null || !Config.ContainsPlayer(player.Position))
			{
				continue;
			}
			bool value;
			bool flag;
			if (player.isLocalPlayer)
			{
				ClassroomConfig active = ClassroomConfig.Active;
				value = active != null && active.PreviewReady(SelectedFloor);
				flag = active != null && active.PreviewFailed(SelectedFloor);
			}
			else
			{
				flag = previewResponses.TryGetValue(player.UID, out value) && !value;
			}
			if (!value)
			{
				if (flag || previewWait >= 30f)
				{
					Debug.LogWarning($"楼层 {SelectedFloor} 场景未能及时就绪，电梯在原楼层重新开门。");
					ReopenAfterCancelledDeparture();
				}
				return false;
			}
		}
		return true;
	}

	private bool BeginRide()
	{
		if (!state.hasSelection || !AreCurrentFloorPlayersInside() || !TryGetDestination(state.selectedButtonType, out var destination))
		{
			return false;
		}
		state.rideStartDuration = Mathf.Max(0.01f, ConfigManager.LevelSceneSetting.elevatorStartDuration);
		state.rideRunningDuration = Mathf.Max(0f, ConfigManager.LevelSceneSetting.elevatorRunningDuration);
		state.rideStopDuration = Mathf.Max(0.01f, ConfigManager.LevelSceneSetting.elevatorStopDuration);
		state.rideRemaining = state.rideStartDuration + state.rideRunningDuration + state.rideStopDuration;
		state.rideDirection = destination.Config.floorNumber.CompareTo(Config.floorNumber);
		if (WaitForPreview)
		{
			if (++state.trip == 0)
			{
				state.trip++;
			}
			previewResponses.Clear();
			previewWait = 0f;
		}
		Change(ElevatorState.Traveling);
		return true;
	}

	public override void OnUpdate(float dt)
	{
		if (LeavingRoom)
		{
			return;
		}
		if (base.IsActive && !ready && Config != null && !Authority)
		{
			UnitMessageHandler.RequestMechanismState(base.owner.UID, ref nextStateRequest);
		}
		if (resetButtonFrame >= 0 && Time.frameCount > resetButtonFrame)
		{
			if (Config != null && Config.animator != null)
			{
				Config.animator.SetInteger(ButtonParameter, 0);
			}
			resetButtonFrame = -1;
		}
		if (!base.IsActive || !ready || Config == null || !Config.isActiveAndEnabled || State != ElevatorState.Traveling)
		{
			return;
		}
		if (!Authority)
		{
			state.rideRemaining = Mathf.Max(0f, state.rideRemaining - Mathf.Max(0f, dt));
		}
		Unit localPlayer = MonoSingletonT<UnitManager>.Instance.localPlayer;
		if (SelectedFloor == 15)
		{
			if (LocalPreparedFloor != 15)
			{
				return;
			}
			ClassroomConfig.Active?.BeginCampusRide(Config.floorNumber);
		}
		if (!Authority && state.trip != reportedTrip && WaitForPreview && localPlayer != null && (localPlayer.LastArrivedFloor ?? 2) == Config.floorNumber)
		{
			ClassroomConfig active = ClassroomConfig.Active;
			if ((object)active != null && (active.PreviewReady(SelectedFloor) || active.PreviewFailed(SelectedFloor)))
			{
				reportedTrip = state.trip;
				MonoSingletonT<RoomManager>.Instance.SendToServer(new ElevatorPreviewReady_C2S
				{
					unitUID = base.owner.UID,
					trip = state.trip,
					failed = active.PreviewFailed(SelectedFloor)
				});
			}
		}
		if (localPlayer == null || !localPlayer.isActived || localPlayer.IsDead || localPlayer.transform == null || !Config.ContainsPlayer(localPlayer.Position))
		{
			return;
		}
		CameraComponent component = localPlayer.GetComponent<CameraComponent>();
		if (component == null || component.isSpectatorView || component.VirtualCamera == null)
		{
			return;
		}
		CinemachineVirtualCamera virtualCamera = component.VirtualCamera;
		if (cameraEffect == null || cameraEffect.gameObject != virtualCamera.gameObject)
		{
			cameraEffect = virtualCamera.GetComponent<ElevatorCameraEffect>();
			if (cameraEffect == null)
			{
				cameraEffect = virtualCamera.gameObject.AddComponent<ElevatorCameraEffect>();
			}
		}
		cameraEffect.Elevator = this;
	}

	public bool GetCameraMotion(out Vector3 offset, out float roll)
	{
		offset = Vector3.zero;
		roll = 0f;
		if (!base.IsActive || !ready || Config == null || !Config.isActiveAndEnabled || State != ElevatorState.Traveling || state.rideRemaining <= 0f)
		{
			return false;
		}
		Unit localPlayer = MonoSingletonT<UnitManager>.Instance.localPlayer;
		if (localPlayer == null || !localPlayer.isActived || localPlayer.IsDead || localPlayer.transform == null || !Config.ContainsPlayer(localPlayer.Position))
		{
			return false;
		}
		CameraComponent component = localPlayer.GetComponent<CameraComponent>();
		if (component == null || component.isSpectatorView)
		{
			return false;
		}
		float num = state.rideStartDuration + state.rideRunningDuration + state.rideStopDuration;
		if (num <= 0f)
		{
			return false;
		}
		float num2 = Mathf.Clamp(num - state.rideRemaining, 0f, num);
		float num3 = 0f;
		if (num2 < state.rideStartDuration)
		{
			num3 = (float)(-state.rideDirection) * CameraPulse(num2 / state.rideStartDuration);
		}
		else if (num2 > state.rideStartDuration + state.rideRunningDuration)
		{
			num3 = (float)state.rideDirection * CameraPulse((num2 - state.rideStartDuration - state.rideRunningDuration) / state.rideStopDuration);
		}
		float num4 = Mathf.Sin(MathF.PI * num2 / num);
		num4 *= num4;
		float num5 = num2 * MathF.PI * 2f * 6f;
		offset = Vector3.up * (num3 * ConfigManager.LevelSceneSetting.elevatorCameraHeight + Mathf.Sin(num5) * ConfigManager.LevelSceneSetting.elevatorShakeDistance * num4);
		roll = Mathf.Sin(num5 * 0.7f) * ConfigManager.LevelSceneSetting.elevatorShakeAngle * num4;
		return true;
	}

	private float CameraPulse(float progress)
	{
		progress = Mathf.Clamp01(progress);
		if (Config.cameraMoveCurve == null)
		{
			return Mathf.Sin(progress * MathF.PI);
		}
		return Config.cameraMoveCurve.Evaluate(progress);
	}

	private bool TryGetDestination(ElevatorButtonType buttonType, out ElevatorComponent destination)
	{
		destination = null;
		if (Config == null || Config.cabinArea == null || MonoSingletonT<UnitManager>.Instance == null)
		{
			return false;
		}
		if (!ClassroomManager.IsClassroomFloor((int)buttonType))
		{
			return false;
		}
		if (buttonType == (ElevatorButtonType)Config.floorNumber)
		{
			return false;
		}
		foreach (Unit value in MonoSingletonT<UnitManager>.Instance.unitsDict.Values)
		{
			ElevatorComponent component = value.GetComponent<ElevatorComponent>();
			if (!(component?.Config == null) && component.Config.floorNumber == (int)buttonType)
			{
				if (destination != null)
				{
					destination = null;
					return false;
				}
				destination = component;
			}
		}
		if (destination != null && destination.Config.isActiveAndEnabled)
		{
			return destination.Config.cabinArea != null;
		}
		return false;
	}

	private bool TransferPassengers(ElevatorButtonType buttonType)
	{
		if (!Authority || !AreCurrentFloorPlayersInside() || !TryGetDestination(buttonType, out var destination))
		{
			return false;
		}
		Transform transform = Config.transform;
		Transform transform2 = destination.Config.transform;
		Quaternion quaternion = Quaternion.Euler(0f, Mathf.DeltaAngle(transform.eulerAngles.y, transform2.eulerAngles.y), 0f);
		List<ElevatorPassengerPose> list = new List<ElevatorPassengerPose>();
		foreach (Unit player in MonoSingletonT<UnitManager>.Instance.playerList)
		{
			if (player != null && player.isPlayer && player.isActived && !(player.transform == null) && Config.ContainsPlayer(player.Position) && (!Config.backroomsReturnOnly || (player.IsInBackrooms && !player.IsDead)))
			{
				Vector3 position = transform2.position + quaternion * (player.Position - transform.position);
				if (!destination.Config.ContainsPlayer(position))
				{
					return false;
				}
				list.Add(new ElevatorPassengerPose
				{
					unitUID = player.UID,
					position = position,
					rotation = (quaternion * player.transform.rotation).eulerAngles
				});
			}
		}
		if (list.Count == 0)
		{
			return false;
		}
		destination.Change(ElevatorState.Processing);
		ElevatorTransfer_S2C message = new ElevatorTransfer_S2C
		{
			arrivedFloor = destination.Config.floorNumber,
			passengers = list.ToArray()
		};
		ApplyTransfer(message);
		if (NetRuntime.IsServer)
		{
			MonoSingletonT<RoomManager>.Instance.BroadcastToAll(message);
			MonoSingletonT<ClassroomManager>.Instance.OnCleaningElevatorArrived(Config.floorNumber, message.arrivedFloor);
		}
		CompleteButtonAction(Config.backroomsReturnOnly);
		destination.CompleteButtonAction();
		destination.PlayArrivalSound();
		return true;
	}

	public void PlayArrivalSound()
	{
		if (Authority && base.IsActive && !(Config == null) && !(base.owner?.transform == null))
		{
			PlaySoundRequest request = new PlaySoundRequest
			{
				AudioName = AudioEvents.sfx_elevatorArrive_sfx,
				PlaySoundType = EPlaySoundType.OneShoot,
				Position = base.owner.Position,
				UserUID = base.owner.UID
			};
			MonoSingletonT<AudioManager>.Instance.PlayOneShot(request.AudioName, request.Position, request);
		}
	}

	public static void ApplyTransfer(ElevatorTransfer_S2C message)
	{
		if (LeavingRoom || message.passengers == null || MonoSingletonT<UnitManager>.Instance == null)
		{
			return;
		}
		ClassroomConfig active = ClassroomConfig.Active;
		bool flag = false;
		ElevatorPassengerPose[] passengers = message.passengers;
		for (int i = 0; i < passengers.Length; i++)
		{
			ElevatorPassengerPose elevatorPassengerPose = passengers[i];
			Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(elevatorPassengerPose.unitUID);
			if (unitByUID == null)
			{
				continue;
			}
			if (unitByUID.isLocalPlayer)
			{
				active?.PrepareFloorForTransfer(message.arrivedFloor);
				flag = true;
			}
			unitByUID.RecordElevatorArrival(message.arrivedFloor);
			if (unitByUID.isLocalPlayer)
			{
				MonoSingletonT<ClassroomManager>.Instance.currentFloor = message.arrivedFloor;
			}
			if (unitByUID.transform == null)
			{
				continue;
			}
			Vector3 positionDelta = elevatorPassengerPose.position - unitByUID.Position;
			float yawDelta = Mathf.DeltaAngle(unitByUID.transform.eulerAngles.y, elevatorPassengerPose.rotation.y);
			SyncTransformComponet component = unitByUID.GetComponent<SyncTransformComponet>();
			bool flag2 = message.arrivedFloor == 15;
			if (flag2 && unitByUID.isLocalPlayer)
			{
				unitByUID.GetComponent<InputComponent>()?.ResetAfterTeleport();
			}
			component?.ApplyTransformImmediately(elevatorPassengerPose.position, elevatorPassengerPose.rotation);
			unitByUID.SetPosition(elevatorPassengerPose.position);
			unitByUID.SetRotation(elevatorPassengerPose.rotation);
			if (flag2)
			{
				RoleData data = unitByUID.GetData<RoleData>();
				if (data != null)
				{
					data.NetData.Position = elevatorPassengerPose.position;
				}
				Rigidbody rigidbody = unitByUID.GetComponent<ForceComponent>()?.rigidBody;
				if (rigidbody != null)
				{
					if (!rigidbody.isKinematic)
					{
						rigidbody.velocity = Vector3.zero;
						rigidbody.angularVelocity = Vector3.zero;
					}
					rigidbody.position = elevatorPassengerPose.position;
					rigidbody.rotation = Quaternion.Euler(elevatorPassengerPose.rotation);
				}
			}
			if (unitByUID.isLocalPlayer)
			{
				unitByUID.GetComponent<CameraComponent>()?.ApplyElevatorTransfer(positionDelta, yawDelta);
				if (ClassroomManager.IsClassroomFloor(message.arrivedFloor))
				{
					MonoSingletonT<GameNotifyManager>.Instance.QueueLocalizedNotice(ClassroomManager.GetClassroomNameKey(message.arrivedFloor));
				}
			}
			component?.ForceSendTransformSync();
		}
		if (flag)
		{
			active?.CompleteFloorTransfer(message.arrivedFloor, byElevator: true);
		}
	}

	public void CompleteButtonAction(bool openDoors = true)
	{
		if (Authority && ready && !(Config == null) && State == ElevatorState.Processing)
		{
			state.hasSelection = false;
			state.selectedButtonType = (ElevatorButtonType)0;
			Change(ElevatorState.Closed);
			if (openDoors)
			{
				OpenDoors();
			}
		}
	}

	private void ReopenAfterCancelledDeparture()
	{
		state.hasSelection = false;
		state.selectedButtonType = (ElevatorButtonType)0;
		state.rideRemaining = 0f;
		Change(ElevatorState.Opening, Mathf.Max(0.01f, ConfigManager.LevelSceneSetting.elevatorDoorDuration));
	}

	public void OpenDoors()
	{
		if (Authority && ready && !(Config == null) && !state.hasSelection && State == ElevatorState.Closed)
		{
			Change(ElevatorState.Opening, Mathf.Max(0.01f, ConfigManager.LevelSceneSetting.elevatorDoorDuration));
		}
	}

	public void CloseDoors()
	{
		if (Authority && base.IsActive && ready && !(Config == null) && Config.isActiveAndEnabled && State == ElevatorState.Open && state.hasSelection && AreCurrentFloorPlayersInside() && TryGetDestination(state.selectedButtonType, out var _))
		{
			Change(ElevatorState.Closing, Mathf.Max(0.01f, ConfigManager.LevelSceneSetting.elevatorDoorDuration));
		}
	}

	private void Change(ElevatorState value, float duration = 0f)
	{
		ElevatorState elevatorState = State;
		if (elevatorState == ElevatorState.Open && value != elevatorState)
		{
			happyProgress.Clear();
			state.coverOpen = false;
			Config.SetCoverOpen(open: false);
		}
		state.state = value;
		if (value != ElevatorState.Traveling)
		{
			StopCameraEffect();
		}
		doorRemaining = Mathf.Max(0f, duration);
		if (elevatorState != value)
		{
			PlayDoorAnimation(value);
		}
		Publish();
	}

	private void Publish()
	{
		RefreshLocalFloorPreparation();
		RefreshButtonMaterials();
		if (!NetRuntime.IsServer || !(Config != null) || base.owner == null)
		{
			return;
		}
		ElevatorState_S2C? elevatorState_S2C = lastPublishedState;
		if (elevatorState_S2C.HasValue)
		{
			ElevatorState_S2C valueOrDefault = elevatorState_S2C.GetValueOrDefault();
			if (SameState(valueOrDefault, state))
			{
				return;
			}
		}
		MonoSingletonT<RoomManager>.Instance.BroadcastToAllExceptHost(state);
		lastPublishedState = state;
	}

	private static bool SameState(ElevatorState_S2C a, ElevatorState_S2C b)
	{
		if (a.unitUID == b.unitUID && a.state == b.state && a.coverUnlocked == b.coverUnlocked && a.coverOpen == b.coverOpen && a.hasSelection == b.hasSelection && a.selectedButtonType == b.selectedButtonType && a.trip == b.trip)
		{
			if (a.state == ElevatorState.Traveling)
			{
				if (a.rideDirection == b.rideDirection && a.rideStartDuration == b.rideStartDuration && a.rideRunningDuration == b.rideRunningDuration)
				{
					return a.rideStopDuration == b.rideStopDuration;
				}
				return false;
			}
			return true;
		}
		return false;
	}

	internal void SendCurrentState(NetworkConnectionToClient connection)
	{
		if (base.IsActive && ready && Config != null)
		{
			connection.Send(state);
		}
	}

	public void ApplyNetworkState(ElevatorState_S2C value)
	{
		if (!LeavingRoom && !Authority && !(Config == null) && base.owner != null && value.unitUID == base.owner.UID)
		{
			ElevatorState elevatorState = State;
			bool flag = !ready;
			state = value;
			ready = true;
			ApplyCoverState(flag);
			RefreshLocalFloorPreparation();
			if (State != ElevatorState.Traveling)
			{
				StopCameraEffect();
			}
			RefreshButtonMaterials();
			if (flag || elevatorState != State)
			{
				PlayDoorAnimation(State, flag);
			}
			if (elevatorState != State)
			{
				StateChanged?.Invoke(State);
			}
		}
	}

	private void RefreshLocalFloorPreparation()
	{
		if (Config != null)
		{
			ClassroomConfig active = ClassroomConfig.Active;
			int? localPreparedFloor = LocalPreparedFloor;
			if (localPreparedFloor == 15)
			{
				active?.BeginCampusRide(Config.floorNumber);
			}
			else if (localPreparedFloor.HasValue)
			{
				active?.UpdatePreparedFloor(Config.floorNumber, localPreparedFloor.Value);
			}
		}
	}

	private void RefreshButtonMaterials()
	{
		if (Config == null || Config.buttons == null)
		{
			return;
		}
		foreach (ElevatorButtonConfig button in Config.buttons)
		{
			if (button != null)
			{
				button.SetPressedMaterial(state.hasSelection && button.buttonType == state.selectedButtonType, button.buttonType == (ElevatorButtonType)Config.floorNumber);
			}
		}
	}

	private void SyncButtonAnimation(ElevatorButtonType buttonType)
	{
		PlayButtonAnimation(buttonType);
		if (NetRuntime.IsServer)
		{
			MonoSingletonT<RoomManager>.Instance.BroadcastToAllExceptHost(new ElevatorButtonAnimation_S2C
			{
				unitUID = base.owner.UID,
				buttonType = buttonType
			});
		}
	}

	public void PlayButtonAnimation(ElevatorButtonType buttonType)
	{
		if (!(Config == null) && !(Config.animator == null))
		{
			int num = buttonType switch
			{
				ElevatorButtonType.CloseDoor => 1001, 
				ElevatorButtonType.OpenDoor => 1000, 
				_ => (int)buttonType, 
			};
			if (num == 1000 || num == 1001 || ClassroomManager.IsClassroomFloor(num))
			{
				Config.animator.SetInteger(ButtonParameter, num);
				resetButtonFrame = Time.frameCount + 1;
			}
		}
	}

	private void PlayDoorAnimation(ElevatorState value, bool firstState = false)
	{
		if (!(Config == null) && !(Config.animator == null))
		{
			bool flag = value == ElevatorState.Opening || (firstState && value == ElevatorState.Open);
			bool flag2 = value == ElevatorState.Closing;
			if (flag || flag2)
			{
				Config.animator.ResetTrigger(flag ? CloseDoorParameter : OpenDoorParameter);
				Config.animator.SetTrigger(flag ? OpenDoorParameter : CloseDoorParameter);
			}
		}
	}

	public void OnSelect(Unit from, RaycastHit hit)
	{
		ElevatorButtonConfig componentInParent = hit.collider.GetComponentInParent<ElevatorButtonConfig>();
		SetSelectedButton(CanSelect(from, componentInParent) ? componentInParent : null);
		if (!(selected == null))
		{
			SingletonT<UIManager>.Instance.ShowUI(EUIWindowType.Interection, new UIInterectData
			{
				Target = base.owner
			}).Forget();
			MsgCenter.Broadcast(310, argument0: true);
		}
	}

	public void OnDisSelect()
	{
		SetSelectedButton(null);
		if (SingletonT<UIManager>.Instance.IsUIOpen(EUIWindowType.Interection))
		{
			SingletonT<UIManager>.Instance.CloseUI(EUIWindowType.Interection);
		}
	}

	internal void RefreshSelectedButton(RaycastHit hit)
	{
		SetSelectedButton(hit.collider.GetComponentInParent<ElevatorButtonConfig>());
		(SingletonT<UIManager>.Instance.GetOpenUI(EUIWindowType.Interection) as UIInterectionView)?.RefreshInterect(base.owner);
	}

	private void SetSelectedButton(ElevatorButtonConfig button)
	{
		if (!(selected == button))
		{
			selected = button;
			if (base.owner?.model != null)
			{
				base.owner.model.SelectPart((button != null) ? button.transform : null);
			}
		}
	}

	public void GetInterectShow(ref List<InterectData> data)
	{
		data.Clear();
		if (CanSelect(MonoSingletonT<UnitManager>.Instance.localPlayer, selected))
		{
			string key = ((selected.buttonType == ElevatorButtonType.EmergencyCover && !state.coverUnlocked) ? "Unit_Name_ZWKF" : selected.PromptKey);
			data.Add(new InterectData(eCmdType.Interect1, SingletonT<LocalizationMgr>.Instance.GetText(key)));
		}
	}

	public void Interect(eCmdType cmdType, eClickType clickType, float holdTime)
	{
		if (cmdType != eCmdType.Interect1 || clickType != eClickType.Down || MonoSingletonT<TargetManager>.Instance.SearchInterectTarget(out var hit) != base.owner)
		{
			return;
		}
		ElevatorButtonConfig componentInParent = hit.collider.GetComponentInParent<ElevatorButtonConfig>();
		Unit localPlayer = MonoSingletonT<UnitManager>.Instance.localPlayer;
		if (CanSelect(localPlayer, componentInParent))
		{
			MonoSingletonT<AudioManager>.Instance.PlayOneShot(AudioEvents.sfx_UIButtonHover_sfx);
			if (NetRuntime.IsClientOnly)
			{
				MonoSingletonT<RoomManager>.Instance.SendToServer(new ElevatorButton_C2S
				{
					unitUID = base.owner.UID,
					buttonType = componentInParent.buttonType
				});
			}
			else
			{
				TryPress(localPlayer, componentInParent.buttonType);
			}
		}
	}

	public void OnUse(bool use, bool result)
	{
	}

	public override void OnPassive()
	{
		happyProgress.Clear();
		SetSelectedButton(null);
		StopCameraEffect();
	}

	public override void OnDisBindObj(ObjectModel obj)
	{
		Release();
	}

	public override void OnRecycle()
	{
		Release();
		StateChanged = null;
		ButtonConfirmed = null;
		base.owner = null;
	}

	private void Release()
	{
		happyProgress.Clear();
		StopCameraEffect();
		if (Config != null)
		{
			Config.SetCoverOpen(open: false, immediate: true);
		}
		if (Config != null && Config.buttons != null)
		{
			foreach (ElevatorButtonConfig button in Config.buttons)
			{
				if (button != null)
				{
					button.SetPressedMaterial(pressed: false);
				}
			}
		}
		if (Config != null && Config.animator != null)
		{
			Config.animator.SetInteger(ButtonParameter, 0);
			if (OpenDoorParameter != 0)
			{
				Config.animator.ResetTrigger(OpenDoorParameter);
			}
			if (CloseDoorParameter != 0)
			{
				Config.animator.ResetTrigger(CloseDoorParameter);
			}
		}
		resetButtonFrame = -1;
		SetSelectedButton(null);
		Config = null;
		ready = false;
		nextStateRequest = 0.0;
		state = default;
		lastPublishedState = null;
		reportedTrip = 0u;
		previewResponses.Clear();
		previewWait = 0f;
		doorRemaining = 0f;
	}

	private void StopCameraEffect()
	{
		if (cameraEffect != null && cameraEffect.Elevator == this)
		{
			cameraEffect.Elevator = null;
		}
		cameraEffect = null;
	}
}
