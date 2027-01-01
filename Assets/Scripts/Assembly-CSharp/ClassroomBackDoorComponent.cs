using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using Mirror;
using UnityEngine;

public sealed class ClassroomBackDoorComponent : UnitComponent, IInterectComponent, IUnitComponent, IComponent, IRecycle, IDisposable
{
	private bool moving;

	private bool open;

	private Transform doorPivot;

	private Quaternion closedRotation;

	private Collider[] colliders;

	private bool holding;

	private bool holdConsumed;

	private float heldTime;

	private ulong unlockSoundUID;

	private EClassroomState? appliedPhase;

	private bool receivedDoorState;

	private float nextStateQueryTime;

	public ClassroomBackDoorConfig Config { get; private set; }

	public bool IsOpen
	{
		get
		{
			return open;
		}
		private set
		{
			open = value;
			moving = true;
		}
	}

	internal override bool ShouldRunFixedUpdate => moving;

	private bool IsDormitoryDoor => base.owner.ID == 3018;

	internal float HoldDuration
	{
		get
		{
			LevelInteractionSetting levelInteractionSetting = ConfigManager.LevelInteractionSetting;
			return Mathf.Max(0.1f, IsDormitoryDoor ? levelInteractionSetting.dormitoryDoorHoldDuration : levelInteractionSetting.backDoorHoldDuration);
		}
	}

	private bool OpensDuringPreparation
	{
		get
		{
			if (Config != null)
			{
				return Config.behavior == ClassroomDoorBehavior.AutoOpenAndManualDuringClass;
			}
			return false;
		}
	}

	private bool OpensAtClassStart
	{
		get
		{
			if (Config != null)
			{
				return Config.behavior == ClassroomDoorBehavior.OpenAtClassStart;
			}
			return false;
		}
	}

	private static bool IsDuringClass => MonoSingletonT<ClassroomManager>.Instance.curState == EClassroomState.Classing;

	private Quaternion TargetRotation => closedRotation * Quaternion.Euler(0f, IsOpen ? Config.openAngle : 0f, 0f);

	private bool IsMoving
	{
		get
		{
			if (doorPivot != null && Config != null)
			{
				return Quaternion.Angle(doorPivot.localRotation, TargetRotation) > 0.1f;
			}
			return false;
		}
	}

	public bool IsPassable
	{
		get
		{
			if (IsOpen)
			{
				return !IsMoving;
			}
			return false;
		}
	}

	public static float NPCInteractDistance => ConfigManager.GameSetting.NpcDoorInteractionDistance;

	public Vector3 NPCInteractionPosition
	{
		get
		{
			if (!(doorPivot != null))
			{
				return base.owner.Position;
			}
			return doorPivot.position;
		}
	}

	private bool ShouldAutomaticallyOpen(EClassroomState phase)
	{
		if (phase == EClassroomState.Classing)
		{
			if (!OpensAtClassStart)
			{
				if (OpensDuringPreparation)
				{
					return !IsDormitoryDoor;
				}
				return false;
			}
			return true;
		}
		if (OpensDuringPreparation)
		{
			return phase != EClassroomState.BeforeClass;
		}
		return false;
	}

	public override void OnBindObj(ObjectModel obj)
	{
		base.OnBindObj(obj);
		Config = obj.GetComponent<ClassroomBackDoorConfig>();
		if (Config == null)
		{
			Debug.LogWarning("教室后门需要配置 ClassroomBackDoorConfig。", obj);
			return;
		}
		Transform transform = ((Config.doorPivot != null) ? Config.doorPivot : obj.transform);
		if (doorPivot != transform)
		{
			closedRotation = transform.localRotation;
		}
		doorPivot = transform;
		moving = true;
		colliders = obj.GetComponentsInChildren<Collider>(includeInactive: true);
		base.owner.GetComponent<SyncTransformComponet>()?.SetStopSyncState(isStop: true);
		MsgCenter.UnRegister(301, this);
		MsgCenter.Register<EClassroomState>(301, OnClassroomStateChanged);
		EClassroomState curState = MonoSingletonT<ClassroomManager>.Instance.curState;
		if (appliedPhase != curState || curState != EClassroomState.Classing)
		{
			SetAutomaticState(ShouldAutomaticallyOpen(curState), instant: true);
		}
		appliedPhase = curState;
		RefreshDoorState();
	}

	private void RefreshDoorState()
	{
		receivedDoorState = false;
		nextStateQueryTime = 0f;
		TryRequestDoorState();
	}

	private void TryRequestDoorState()
	{
		if (NetRuntime.IsClientOnly && !receivedDoorState && !(Config == null) && !(doorPivot == null) && NetworkClient.isConnected && NetworkClient.connection != null && NetworkClient.connection.isAuthenticated && !(Time.unscaledTime < nextStateQueryTime))
		{
			nextStateQueryTime = Time.unscaledTime + 2f;
			MonoSingletonT<RoomManager>.Instance.SendToServer(new ClassroomBackDoorQuery_C2S
			{
				unitUID = base.owner.UID
			});
		}
	}

	public bool CanSelect(Unit player)
	{
		if (!base.IsActive || Config == null || !Config.isActiveAndEnabled || doorPivot == null || IsMoving || player == null || !player.isPlayer || !player.isActived || player.IsDead || player.IsStun || (!player.IsTeacher && !player.IsStudent))
		{
			return false;
		}
		if (Config.teacherOnly && (!player.IsTeacher || IsOpen))
		{
			return false;
		}
		if (player.CurState() != 102)
		{
			return player.CurState() != 103;
		}
		return false;
	}

	public void GetInterectShow(ref List<InterectData> interectDatas)
	{
		interectDatas.Clear();
		if (CanSelect(MonoSingletonT<UnitManager>.Instance.localPlayer))
		{
			string key = (Config.teacherOnly ? "CampusGate_Enable" : (IsOpen ? "Unit_Interact_Close" : "Unit_Interact_Open"));
			string text = SingletonT<LocalizationMgr>.Instance.GetText(key);
			interectDatas.Add(new InterectData(eCmdType.Interect1, text, hold: false, IsDuringClass));
		}
	}

	public void Interect(eCmdType cmdType, eClickType clickType, float holdTime)
	{
		if (cmdType != eCmdType.Interect1)
		{
			return;
		}
		switch (clickType)
		{
		case eClickType.Release:
			CancelHolding();
			holdConsumed = false;
			break;
		case eClickType.Down:
			if (holdConsumed || !CanSelect(MonoSingletonT<UnitManager>.Instance.localPlayer))
			{
				break;
			}
			if (!IsDuringClass)
			{
				holdConsumed = true;
				MonoSingletonT<GameNotifyManager>.Instance.ShowRejected("ClassroomBackDoor_Tips");
				break;
			}
			holding = true;
			heldTime = 0f;
			if (IsDormitoryDoor && !IsOpen)
			{
				unlockSoundUID = MonoSingletonT<UnitManager>.Instance.localPlayer.UID;
				PlayUnlockSound(unlockSoundUID);
			}
			break;
		}
	}

	public override void OnUpdate(float dt)
	{
		base.OnUpdate(dt);
		if (Config == null || doorPivot == null)
		{
			return;
		}
		TryRequestDoorState();
		EClassroomState curState = MonoSingletonT<ClassroomManager>.Instance.curState;
		if (appliedPhase != curState)
		{
			OnClassroomStateChanged(curState);
		}
		if (!IsDuringClass || !holding)
		{
			return;
		}
		Unit localPlayer = MonoSingletonT<UnitManager>.Instance.localPlayer;
		if (!IsDuringClass || !Application.isFocused || !CanSelect(localPlayer) || localPlayer.GetComponent<TargetComponent>()?.curSelectTarget != base.owner || MonoSingletonT<InputManager>.Instance.FrozedAllInput || MonoSingletonT<InputManager>.Instance.FrozedPlayerInput || MonoSingletonT<InputManager>.Instance.FrozedAllWithoutBase)
		{
			CancelHolding();
			return;
		}
		heldTime += Mathf.Max(0f, dt);
		float holdDuration = HoldDuration;
		MsgCenter.Broadcast(MsgID.OnHoldStateChanged, argument0: true, Mathf.Clamp01(heldTime / holdDuration));
		if (heldTime < holdDuration)
		{
			return;
		}
		holdConsumed = true;
		CancelHolding();
		if (MonoSingletonT<TargetManager>.Instance.SearchInterectTarget(out var hit) == base.owner)
		{
			Vector3 point = hit.point;
			if (NetRuntime.IsServer)
			{
				TrySetOpen(localPlayer, !IsOpen, point);
				return;
			}
			MonoSingletonT<RoomManager>.Instance.SendToServer(new ClassroomBackDoorToggle_C2S
			{
				unitUID = base.owner.UID,
				open = !IsOpen,
				hitPoint = point
			});
		}
	}

	public bool TrySetOpen(Unit player, bool open, Vector3 hitPoint)
	{
		if (player == null || player.IsControllingRemoteDevice || !CanCommitOpen(player, open))
		{
			return false;
		}
		bool flag = false;
		Collider[] array = colliders;
		foreach (Collider collider in array)
		{
			if (collider != null && collider.enabled && collider.gameObject.activeInHierarchy && (collider.ClosestPoint(hitPoint) - hitPoint).sqrMagnitude <= 0.04f)
			{
				flag = true;
				break;
			}
		}
		float interactionDistance = ConfigManager.LevelInteractionSetting.GetInteractionDistance(player);
		Vector3 vector5 = hitPoint - player.Position;
		vector5.y = 0f;
		if (!flag || !(vector5.sqrMagnitude <= interactionDistance * interactionDistance))
		{
			return false;
		}
		CommitOpen(open);
		return true;
	}

	private bool CanCommitOpen(Unit player, bool open)
	{
		if (NetRuntime.IsServer && IsDuringClass && IsOpen != open)
		{
			return CanSelect(player);
		}
		return false;
	}

	internal void CommitDroneOpen(Unit player, bool open)
	{
		if (CanCommitOpen(player, open))
		{
			CommitOpen(open);
		}
	}

	private void CommitOpen(bool open)
	{
		IsOpen = open;
		MonoSingletonT<RoomManager>.Instance.BroadcastToAllExceptHost(CreateState(instant: false));
		PlayDoorSound(open);
	}

	public bool CanOpenForNPC(Unit npc)
	{
		EClassroomState curState = MonoSingletonT<ClassroomManager>.Instance.curState;
		if (!NetRuntime.IsServer || (curState != EClassroomState.Prepare && curState != EClassroomState.Classing) || !base.IsActive || Config == null || Config.teacherOnly || (curState == EClassroomState.Prepare && !OpensDuringPreparation) || !Config.isActiveAndEnabled || doorPivot == null || npc == null || npc.isPlayer || npc.GetComponent<StudentNPCComponent>() == null || !npc.isActived || npc.IsDead || npc.IsStun || npc.IsBeControlled() || Vector3.Distance(npc.Position, NPCInteractionPosition) > NPCInteractDistance)
		{
			return false;
		}
		if (!IsOpen)
		{
			return !IsMoving;
		}
		return true;
	}

	public bool TryOpenForNPC(Unit npc, float heldDuration)
	{
		if (!CanOpenForNPC(npc))
		{
			return false;
		}
		if (!IsOpen)
		{
			if (heldDuration < HoldDuration)
			{
				return false;
			}
			IsOpen = true;
			CancelHolding();
			MonoSingletonT<RoomManager>.Instance.BroadcastToAllExceptHost(CreateState(instant: false));
			PlayDoorSound(open: true);
		}
		return true;
	}

	public void PlayUnlockSound(ulong userUID)
	{
		if (IsDormitoryDoor && !IsOpen)
		{
			PlaySoundRequest request = new PlaySoundRequest
			{
				AudioName = AudioEvents.sfx_keyUnlockDoor_sfx,
				PlaySoundType = EPlaySoundType.RepeatPosition,
				Position = NPCInteractionPosition,
				UserUID = userUID
			};
			MonoSingletonT<AudioManager>.Instance.PlayRepeatingAtPosition(request.AudioName, request.Position, request);
		}
	}

	public static void StopUnlockSound(ulong userUID)
	{
		if (userUID != 0L && MonoSingletonT<AudioManager>.IsSingletonActive())
		{
			MonoSingletonT<AudioManager>.Instance.StopAudio(AudioEvents.sfx_keyUnlockDoor_sfx, userUID, NetRuntime.IsConnected);
		}
	}

	private void PlayDoorSound(bool open)
	{
		PlaySoundRequest request = new PlaySoundRequest
		{
			AudioName = (open ? AudioEvents.sfx_DoorOpen_sfx : AudioEvents.sfx_DoorClose_sfx),
			PlaySoundType = EPlaySoundType.OneShoot,
			Position = base.owner.Position,
			UserUID = base.owner.UID
		};
		MonoSingletonT<AudioManager>.Instance.PlayOneShot(request.AudioName, request.Position, request);
	}

	public ClassroomBackDoorState_S2C CreateState(bool instant)
	{
		return new ClassroomBackDoorState_S2C
		{
			unitUID = base.owner.UID,
			open = IsOpen,
			instant = instant
		};
	}

	public void ApplyState(ClassroomBackDoorState_S2C state)
	{
		if (state.unitUID != base.owner.UID || Config == null || doorPivot == null)
		{
			return;
		}
		receivedDoorState = true;
		if (!IsDuringClass)
		{
			SetAutomaticState(ShouldAutomaticallyOpen(MonoSingletonT<ClassroomManager>.Instance.curState), state.instant);
		}
		else if (!OpensAtClassStart || IsOpen != state.open)
		{
			IsOpen = state.open;
			CancelHolding();
			if (state.instant && doorPivot != null && Config != null)
			{
				doorPivot.localRotation = TargetRotation;
			}
		}
	}

	public override void OnFixedUpdate(float dt)
	{
		if (!(doorPivot == null) && !(Config == null))
		{
			Quaternion targetRotation = TargetRotation;
			Quaternion localRotation = doorPivot.localRotation;
			float num = Mathf.Max(1f, ConfigManager.LevelInteractionSetting.backDoorRotationSpeed) * Mathf.Max(0f, dt);
			moving = Quaternion.Angle(localRotation, targetRotation) > num;
			doorPivot.localRotation = (moving ? Quaternion.RotateTowards(localRotation, targetRotation, num) : targetRotation);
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
		CancelHolding();
		holdConsumed = false;
		SingletonT<UIManager>.Instance.CloseUI(EUIWindowType.Interection);
	}

	public void OnUse(bool use, bool result)
	{
	}

	private void CancelHolding()
	{
		StopUnlockSound(unlockSoundUID);
		unlockSoundUID = 0uL;
		if (holding)
		{
			MsgCenter.Broadcast(MsgID.OnHoldStateChanged, argument0: false, 0f);
		}
		holding = false;
		heldTime = 0f;
	}

	private void OnClassroomStateChanged(EClassroomState state)
	{
		if (appliedPhase == state)
		{
			return;
		}
		appliedPhase = state;
		CancelHolding();
		holdConsumed = false;
		if (state != EClassroomState.Classing || IsDormitoryDoor || OpensAtClassStart)
		{
			bool instant = state != EClassroomState.Classing && !OpensDuringPreparation;
			SetAutomaticState(ShouldAutomaticallyOpen(state), instant);
			BroadcastAutomaticState(instant);
			if (state == EClassroomState.Classing && OpensAtClassStart && NetRuntime.IsClientOnly)
			{
				RefreshDoorState();
			}
		}
	}

	public void ResetForBreak()
	{
		appliedPhase = EClassroomState.BeforeClass;
		SetAutomaticState(open: false, instant: true);
		BroadcastAutomaticState(instant: true);
	}

	private void BroadcastAutomaticState(bool instant)
	{
		if (NetRuntime.IsServer)
		{
			MonoSingletonT<RoomManager>.Instance.BroadcastToAllExceptHost(CreateState(instant));
		}
	}

	private void SetAutomaticState(bool open, bool instant)
	{
		CancelHolding();
		holdConsumed = false;
		IsOpen = open;
		if (instant && doorPivot != null && Config != null)
		{
			doorPivot.localRotation = TargetRotation;
		}
		TargetComponent targetComponent = MonoSingletonT<UnitManager>.Instance.localPlayer?.GetComponent<TargetComponent>();
		if (targetComponent != null && targetComponent.curSelectTarget == base.owner)
		{
			targetComponent.ClearSelection();
		}
	}

	private void Release()
	{
		MsgCenter.UnRegister(301, this);
		CancelHolding();
		holdConsumed = false;
		if (doorPivot != null)
		{
			doorPivot.localRotation = closedRotation;
		}
		base.owner?.GetComponent<SyncTransformComponet>()?.SetStopSyncState(isStop: false);
		doorPivot = null;
		colliders = null;
		Config = null;
		IsOpen = false;
		moving = false;
		appliedPhase = null;
		receivedDoorState = false;
		nextStateQueryTime = 0f;
	}

	public override void OnPassive()
	{
		Release();
	}

	public override void OnDisBindObj(ObjectModel obj)
	{
		Release();
	}

	public override void OnRecycle()
	{
		Release();
	}

	public override void OnResetData()
	{
		appliedPhase = null;
		SetAutomaticState(open: false, instant: true);
	}
}
