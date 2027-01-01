using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using FMOD.Studio;
using Mirror;
using UnityEngine;

public class BlackBoardComponent : UnitComponent, IInterectComponent, IUnitComponent, IComponent, IRecycle, IDisposable
{
	public BlackboardConfig config;

	public float coolDown;

	public float useTimeCount;

	public bool isUsing;

	private readonly SprintEnergyAccumulator recoveryAccumulator = new SprintEnergyAccumulator();

	private Unit usingTeacher;

	private ulong writingSoundTeacherUID;

	private EventInstance? writingSoundInstance;

	private float writingProgress;

	private float displayedWritingProgress;

	private float writingDisplayStart;

	private float writingDisplayElapsed;

	private float writingProgressAtPress;

	private float holdTimeAtPress;

	private double writingFadeStartedAt;

	private const int WritingSyncRate = 5;

	private const float WritingDisplayDuration = 0.2f;

	private const float WritingProgressThreshold = 0.001f;

	private long lastWritingSample;

	private float lastSentWritingProgress;

	private uint localWritingSession;

	private uint localWritingSequence;

	private bool mLocalWritingSessionOpen;

	private bool receivedWritingState;

	private float nextWritingQueryTime;

	private BlackboardWritingState_S2C serverWritingState;

	private ulong serverWritingOwner;

	private uint serverWritingSession;

	private BlackboardWritingState_S2C lastReceivedWritingState;

	private double lastWritingUpdate;

	private NetworkConnectionToClient mWriterConnection;

	private const double WriterCheckInterval = 1.0;

	private double mNextWriterCheckAt;

	private int CooldownSeconds => Mathf.CeilToInt(Mathf.Max(0f, coolDown));

	private bool HasWritingSurface
	{
		get
		{
			if (config != null)
			{
				return config.writingRenderer != null;
			}
			return false;
		}
	}

	private float WritingFadeDuration => Mathf.Max(0.01f, config.writingFadeDuration);

	private double WritingFadeTimeLeft => (double)Mathf.Max(0f, config.writingFadeDelay) + (double)WritingFadeDuration - (NetRuntime.SessionTime - writingFadeStartedAt);

	private float WritingOpacity
	{
		get
		{
			if (!(writingFadeStartedAt <= 0.0))
			{
				return Mathf.Clamp01((float)(WritingFadeTimeLeft / (double)WritingFadeDuration));
			}
			return 1f;
		}
	}

	public override void OnBindObj(ObjectModel obj)
	{
		base.OnBindObj(obj);
		config = obj.GetComponent<BlackboardConfig>();
		coolDown = 0f;
		recoveryAccumulator.Reset();
		BindWriting();
	}

	public override void OnRecycle()
	{
		base.OnRecycle();
		SetUsing(use: false);
		recoveryAccumulator.Reset();
		MsgCenter.UnRegister(301, this);
		MsgCenter.UnRegister(2017, this);
		ClearWriting();
		SetWritingSurfaceVisible(visible: false);
		config = null;
	}

	public override void OnPassive()
	{
		base.OnPassive();
		SetWritingSurfaceVisible(visible: false);
		SetUsing(use: false);
		StopWritingSound();
		recoveryAccumulator.Reset();
		MsgCenter.UnRegister(301, this);
		MsgCenter.UnRegister(2017, this);
	}

	public override void OnDisBindObj(ObjectModel obj)
	{
		base.OnDisBindObj(obj);
		SetUsing(use: false);
		StopWritingSound();
		recoveryAccumulator.Reset();
		config?.ShowWriting(0f, 0f);
		SetWritingSurfaceVisible(visible: false);
		config = null;
	}

	public override void OnResetData()
	{
		base.OnResetData();
		SetUsing(use: false);
		recoveryAccumulator.Reset();
		ClearWriting();
	}

	private void SetUsing(bool use)
	{
		if (isUsing == use)
		{
			return;
		}
		if (use)
		{
			usingTeacher = MonoSingletonT<UnitManager>.Instance.localPlayer;
			if (usingTeacher == null || !usingTeacher.IsTeacher || !usingTeacher.isLocalPlayer)
			{
				usingTeacher = null;
				return;
			}
		}
		isUsing = use;
		SkillComponent skillComponent = usingTeacher?.GetComponent<SkillComponent>();
		if (skillComponent != null)
		{
			skillComponent.PauseAutoEnergyConsume = use;
		}
		if (use)
		{
			BeginWriting();
			if (mLocalWritingSessionOpen)
			{
				PlayWritingSound(usingTeacher.UID);
			}
		}
		else
		{
			recoveryAccumulator.Reset();
			usingTeacher?.GetComponent<AnimationComponent>()?.PlayAnimSync("Writing", ESyncAnimType.Bool, "false");
			MsgCenter.Broadcast(MsgID.OnHoldStateChanged, argument0: false, 0f);
			StopWriting();
			StopWritingSound();
			usingTeacher = null;
		}
	}

	private void PlayWritingSound(ulong teacherUID)
	{
		if (HasWritingSurface && teacherUID != 0L && writingSoundTeacherUID != teacherUID)
		{
			StopWritingSound();
			PlaySoundRequest request = new PlaySoundRequest
			{
				UserUID = teacherUID,
				PlaySoundType = EPlaySoundType.None
			};
			writingSoundInstance = MonoSingletonT<AudioManager>.Instance.PlayRepeatingAtPosition(AudioEvents.sfx_BlackboardWrite_sfx, base.owner.Position, request);
			if (writingSoundInstance.HasValue)
			{
				writingSoundTeacherUID = teacherUID;
			}
		}
	}

	private void StopWritingSound()
	{
		if (writingSoundInstance.HasValue && MonoSingletonT<AudioManager>.IsSingletonActive())
		{
			MonoSingletonT<AudioManager>.Instance.StopAudioIfCurrent(AudioEvents.sfx_BlackboardWrite_sfx, writingSoundTeacherUID, writingSoundInstance.Value);
		}
		writingSoundInstance = null;
		writingSoundTeacherUID = 0uL;
	}

	public void GetInterectShow(ref List<InterectData> interectDatas)
	{
		interectDatas.Clear();
		if (!MonoSingletonT<UnitManager>.Instance.localPlayer.IsStudent && !(config == null) && MonoSingletonT<UnitManager>.Instance.localPlayer.CurrentCatchUnit == null)
		{
			interectDatas.Add(new InterectData(eCmdType.Interect1, GetInteractionDescription()));
		}
	}

	private string GetInteractionDescription()
	{
		if (!(coolDown > 0f))
		{
			return SingletonT<LocalizationMgr>.Instance.GetText("Unit_Interact_WriteBlackboard");
		}
		return string.Format(SingletonT<LocalizationMgr>.Instance.GetText("Unit_Interact_Cooldown"), CooldownSeconds);
	}

	private void RefreshCooldownDescription()
	{
		Unit localPlayer = MonoSingletonT<UnitManager>.Instance.localPlayer;
		if (localPlayer != null && localPlayer.IsTeacher && localPlayer.CurrentCatchUnit == null && localPlayer.GetComponent<TargetComponent>()?.curSelectTarget == base.owner)
		{
			(SingletonT<UIManager>.Instance.GetOpenUI(EUIWindowType.Interection) as UIInterectionView)?.RefreshDescription(base.owner, eCmdType.Interect1, GetInteractionDescription());
		}
	}

	public void Interect(eCmdType cmdType, eClickType eClickType, float holdTime)
	{
		if (!MonoSingletonT<UnitManager>.Instance.localPlayer.IsStudent && !(config == null) && MonoSingletonT<UnitManager>.Instance.localPlayer.CurrentCatchUnit == null)
		{
			if (cmdType == eCmdType.Interect1)
			{
				_ = 1;
			}
			if (cmdType == eCmdType.Interect1 && eClickType == eClickType.Down && coolDown <= 0f)
			{
				recoveryAccumulator.Reset();
				SetUsing(use: true);
				MonoSingletonT<UnitManager>.Instance.localPlayer.GetComponent<AnimationComponent>()?.PlayAnimSync("Writing", ESyncAnimType.Bool, isUsing.ToString());
			}
			if (cmdType == eCmdType.Interect1 && eClickType == eClickType.Release)
			{
				SetUsing(use: false);
				recoveryAccumulator.Reset();
				MonoSingletonT<UnitManager>.Instance.localPlayer.GetComponent<AnimationComponent>()?.PlayAnimSync("Writing", ESyncAnimType.Bool, isUsing.ToString());
			}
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
			MsgCenter.Broadcast(310, argument0: true);
		}
	}

	public void OnDisSelect()
	{
		if (SingletonT<UIManager>.Instance.IsUIOpen(EUIWindowType.Interection))
		{
			SingletonT<UIManager>.Instance.CloseUI(EUIWindowType.Interection);
			MsgCenter.Broadcast(310, argument0: false);
		}
		SetUsing(use: false);
		recoveryAccumulator.Reset();
		MonoSingletonT<UnitManager>.Instance.localPlayer.GetComponent<AnimationComponent>()?.PlayAnimSync("Writing", ESyncAnimType.Bool, "false");
	}

	public void OnUse(bool use, bool result)
	{
	}

	public override void OnUpdate(float iDt)
	{
		base.OnUpdate(iDt);
		if (isUsing && (config == null || usingTeacher == null || !usingTeacher.isActived || !usingTeacher.IsTeacher || !usingTeacher.isLocalPlayer || usingTeacher.IsDead || usingTeacher.IsStun || usingTeacher.CurrentCatchUnit != null || MonoSingletonT<InputManager>.Instance.FrozedAllInput || MonoSingletonT<InputManager>.Instance.FrozedPlayerInput || MonoSingletonT<InputManager>.Instance.FrozedAllWithoutBase))
		{
			usingTeacher?.GetComponent<AnimationComponent>()?.PlayAnimSync("Writing", ESyncAnimType.Bool, "false");
			SetUsing(use: false);
			recoveryAccumulator.Reset();
		}
		if (config == null)
		{
			return;
		}
		if (coolDown > 0f)
		{
			int cooldownSeconds = CooldownSeconds;
			coolDown = Mathf.Max(0f, coolDown - iDt);
			if (CooldownSeconds != cooldownSeconds)
			{
				RefreshCooldownDescription();
			}
		}
		if (isUsing && coolDown <= 0f)
		{
			float seconds = Mathf.Min(iDt, Mathf.Max(0f, ConfigManager.LevelInteractionSetting.blackboardHoldTime - useTimeCount));
			usingTeacher?.GetComponent<SkillComponent>()?.RecoverBlackboardEnergy(recoveryAccumulator, seconds);
			useTimeCount += iDt;
			UpdateWritingProgress();
			if (useTimeCount >= ConfigManager.LevelInteractionSetting.blackboardHoldTime)
			{
				UseSuccess();
			}
			else
			{
				float argument = useTimeCount / ConfigManager.LevelInteractionSetting.blackboardHoldTime;
				MsgCenter.Broadcast(MsgID.OnHoldStateChanged, argument0: true, argument);
			}
		}
		else if (!isUsing && useTimeCount > 0f)
		{
			useTimeCount = Mathf.Max(0f, useTimeCount - iDt * ConfigManager.LevelInteractionSetting.blackboardReduceSpeed);
		}
		TickWriting(iDt);
	}

	public void UseSuccess()
	{
		useTimeCount = ConfigManager.LevelInteractionSetting.blackboardHoldTime;
		UpdateWritingProgress();
		float blackboardEnergyRecovery = StudentNumBalanceConfig.GetBlackboardEnergyRecovery();
		MonoSingletonT<UnitManager>.Instance.localPlayer.GetComponent<SkillComponent>()?.AddSkillEnergy(blackboardEnergyRecovery);
		coolDown = ConfigManager.LevelInteractionSetting.blackboardCooldown;
		RefreshCooldownDescription();
		MonoSingletonT<UnitManager>.Instance.localPlayer.GetComponent<TargetComponent>()?.ClearSelection();
		useTimeCount = 0f;
		SetUsing(use: false);
		recoveryAccumulator.Reset();
		MonoSingletonT<UnitManager>.Instance.localPlayer.GetComponent<AnimationComponent>()?.PlayAnimSync("Writing", ESyncAnimType.Bool, isUsing.ToString());
	}

	public override void OnActive()
	{
		base.OnActive();
		if (HasWritingSurface)
		{
			ClassroomManager instance = MonoSingletonT<ClassroomManager>.Instance;
			SetWritingSurfaceVisible((object)instance != null && instance.curState == EClassroomState.Classing);
		}
		MsgCenter.Register<EClassroomState>(301, OnWritingClassStateChanged);
		MsgCenter.Register<ulong, bool>(2017, OnPlayerUnitRemoved);
	}

	private void OnPlayerUnitRemoved(ulong playerUID, bool isStudentPlayer)
	{
		if (!base.IsActive || !base.owner.isActived || playerUID == 0L)
		{
			return;
		}
		if (isUsing)
		{
			Unit unit = usingTeacher;
			if (unit != null && unit.UID == playerUID)
			{
				usingTeacher = null;
				mLocalWritingSessionOpen = false;
				SetUsing(use: false);
			}
		}
		if (NetRuntime.IsServer && serverWritingState.writerUID == playerUID)
		{
			EndUnavailableWriter();
		}
	}

	private void SetWritingSurfaceVisible(bool visible)
	{
		if (HasWritingSurface)
		{
			config.writingRenderer.gameObject.SetActive(visible);
		}
	}

	private void BindWriting()
	{
		receivedWritingState = false;
		nextWritingQueryTime = 0f;
		SetWritingDisplayTarget(immediate: true);
		ClassroomManager instance = MonoSingletonT<ClassroomManager>.Instance;
		config?.SetWritingContent(instance.currentFloor, instance.BookSubject);
		config?.ShowWriting(writingProgress, WritingOpacity);
		if (HasWritingSurface)
		{
			ClassroomManager instance2 = MonoSingletonT<ClassroomManager>.Instance;
			SetWritingSurfaceVisible((object)instance2 != null && instance2.curState == EClassroomState.Classing);
		}
		RequestWritingState();
	}

	private void RequestWritingState()
	{
		if (HasWritingSurface && NetRuntime.IsClientOnly && !receivedWritingState && NetworkClient.isConnected && NetworkClient.connection != null && NetworkClient.connection.isAuthenticated && !(Time.unscaledTime < nextWritingQueryTime))
		{
			nextWritingQueryTime = Time.unscaledTime + 2f;
			MonoSingletonT<RoomManager>.Instance.SendToServer(new BlackboardWritingQuery_C2S
			{
				unitUID = base.owner.UID
			});
		}
	}

	private void BeginWriting()
	{
		if (HasWritingSurface)
		{
			bool flag = writingFadeStartedAt > 0.0 && WritingFadeTimeLeft > 0.0 && writingProgress < 1f;
			writingProgress = (flag ? writingProgress : 0f);
			writingProgressAtPress = writingProgress;
			holdTimeAtPress = useTimeCount;
			SetWritingDisplayTarget(immediate: true);
			writingFadeStartedAt = 0.0;
			config.ShowWriting(displayedWritingProgress, 1f);
			localWritingSession++;
			localWritingSequence = 0u;
			mLocalWritingSessionOpen = true;
			lastWritingSample = (long)(Time.unscaledTimeAsDouble * 5.0);
			SendWritingProgress(writing: true);
		}
	}

	private void StopWriting()
	{
		if (mLocalWritingSessionOpen)
		{
			mLocalWritingSessionOpen = false;
			writingFadeStartedAt = NetRuntime.SessionTime;
			SendWritingProgress(writing: false);
		}
	}

	private void UpdateWritingProgress()
	{
		if (HasWritingSurface)
		{
			float blackboardHoldTime = ConfigManager.LevelInteractionSetting.blackboardHoldTime;
			float t = ((useTimeCount >= blackboardHoldTime) ? 1f : Mathf.InverseLerp(holdTimeAtPress, blackboardHoldTime, useTimeCount));
			writingProgress = Mathf.Lerp(writingProgressAtPress, 1f, t);
			displayedWritingProgress = writingProgress;
		}
	}

	private void TickWriting(float dt)
	{
		RequestWritingState();
		if (NetRuntime.IsServer && serverWritingState.writerUID != 0L && NetRuntime.SessionTime >= mNextWriterCheckAt)
		{
			mNextWriterCheckAt = NetRuntime.SessionTime + 1.0;
			if (!IsServerWriterAvailable())
			{
				EndUnavailableWriter();
			}
		}
		if (!HasWritingSurface)
		{
			return;
		}
		if (isUsing)
		{
			long num = (long)(Time.unscaledTimeAsDouble * 5.0);
			if (num > lastWritingSample)
			{
				lastWritingSample = num;
				SendWritingProgress(writing: true, progressOnly: true);
			}
		}
		else
		{
			TickWritingDisplay(dt);
		}
		ClassroomManager instance = MonoSingletonT<ClassroomManager>.Instance;
		config.SetWritingContent(instance.currentFloor, instance.BookSubject);
		if (CampusGateLayoutComponent.ActiveLayout == null || config.writingRenderer.gameObject.activeInHierarchy)
		{
			config.ShowWriting(displayedWritingProgress, WritingOpacity);
		}
	}

	private void EndUnavailableWriter()
	{
		serverWritingState.writerUID = 0uL;
		serverWritingState.fadeStartedAt = NetRuntime.SessionTime;
		serverWritingState.revision++;
		serverWritingOwner = 0uL;
		mWriterConnection = null;
		BlackboardWritingState_S2C blackboardWritingState_S2C = CreateWritingState();
		ApplyWritingState(blackboardWritingState_S2C);
		MonoSingletonT<RoomManager>.Instance.BroadcastToAllExceptHost(blackboardWritingState_S2C);
	}

	private void SetWritingDisplayTarget(bool immediate)
	{
		writingDisplayStart = (immediate ? writingProgress : displayedWritingProgress);
		writingDisplayElapsed = (immediate ? 0.2f : 0f);
		if (immediate)
		{
			displayedWritingProgress = writingProgress;
		}
	}

	private void TickWritingDisplay(float dt)
	{
		writingDisplayElapsed = Mathf.Clamp(writingDisplayElapsed + dt, 0f, 0.2f);
		displayedWritingProgress = Mathf.Lerp(writingDisplayStart, writingProgress, writingDisplayElapsed / 0.2f);
	}

	private bool IsServerWriterAvailable()
	{
		Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(serverWritingOwner);
		if (unitByUID == null || !unitByUID.isActived || !unitByUID.IsTeacher || unitByUID.IsDead || unitByUID.IsStun || unitByUID.CurrentCatchUnit != null)
		{
			return false;
		}
		if (mWriterConnection == null)
		{
			if (isUsing)
			{
				return usingTeacher == unitByUID;
			}
			return false;
		}
		if (NetworkServer.connections.TryGetValue(mWriterConnection.connectionId, out var value))
		{
			return value == mWriterConnection;
		}
		return false;
	}

	private void SendWritingProgress(bool writing, bool progressOnly = false)
	{
		if (progressOnly && Mathf.Abs(writingProgress - lastSentWritingProgress) < 0.001f)
		{
			return;
		}
		BlackboardWritingRequest_C2S blackboardWritingRequest_C2S = new BlackboardWritingRequest_C2S
		{
			unitUID = base.owner.UID,
			session = localWritingSession,
			sequence = ++localWritingSequence,
			progress = writingProgress,
			writing = writing,
			progressOnly = progressOnly
		};
		if (NetRuntime.IsServer)
		{
			if (TryApplyWriting(usingTeacher, blackboardWritingRequest_C2S))
			{
				lastSentWritingProgress = blackboardWritingRequest_C2S.progress;
			}
			else if (writing)
			{
				InterruptLocalWriting();
				ApplyWritingState(CreateWritingState());
			}
		}
		else if (NetRuntime.IsConnected)
		{
			MonoSingletonT<RoomManager>.Instance.SendToServer(blackboardWritingRequest_C2S, progressOnly ? 1 : 0);
			lastSentWritingProgress = blackboardWritingRequest_C2S.progress;
		}
	}

	internal bool TryApplyWriting(Unit teacher, BlackboardWritingRequest_C2S request, NetworkConnectionToClient connection = null)
	{
		if (!NetRuntime.IsServer || (request.progressOnly && !request.writing) || teacher == null || float.IsNaN(request.progress) || float.IsInfinity(request.progress))
		{
			return false;
		}
		if (request.writing && (!base.IsActive || !base.owner.isActived || !HasWritingSurface || !teacher.isActived || !teacher.isPlayer || !teacher.IsTeacher || teacher.IsDead || teacher.IsStun || teacher.CurrentCatchUnit != null))
		{
			return false;
		}
		bool flag = serverWritingOwner == teacher.UID && request.session == serverWritingSession;
		if (request.progressOnly || !request.writing)
		{
			if (!flag || (request.progressOnly && serverWritingState.writerUID == 0L) || (int)(request.sequence - serverWritingState.sequence) <= 0)
			{
				return false;
			}
		}
		else if (serverWritingState.writerUID != 0L && serverWritingState.writerUID != teacher.UID && NetRuntime.SessionTime - lastWritingUpdate <= 1.0)
		{
			return false;
		}
		serverWritingOwner = teacher.UID;
		serverWritingSession = request.session;
		serverWritingState = new BlackboardWritingState_S2C
		{
			unitUID = base.owner.UID,
			writerUID = (request.writing ? teacher.UID : 0),
			revision = (request.progressOnly ? serverWritingState.revision : (serverWritingState.revision + 1)),
			sequence = request.sequence,
			progress = Mathf.Clamp01(request.progress),
			fadeStartedAt = (request.writing ? 0.0 : NetRuntime.SessionTime)
		};
		lastWritingUpdate = NetRuntime.SessionTime;
		mNextWriterCheckAt = lastWritingUpdate + 1.0;
		mWriterConnection = (request.writing ? connection : null);
		BlackboardWritingState_S2C blackboardWritingState_S2C = serverWritingState;
		blackboardWritingState_S2C.progressOnly = request.progressOnly;
		ApplyWritingState(blackboardWritingState_S2C);
		if (request.progressOnly)
		{
			MonoSingletonT<RoomManager>.Instance.BroadcastToAllExcept(blackboardWritingState_S2C, connection, includeHost: false, 1);
		}
		else
		{
			MonoSingletonT<RoomManager>.Instance.BroadcastToAllExceptHost(blackboardWritingState_S2C);
		}
		return true;
	}

	internal BlackboardWritingState_S2C CreateWritingState()
	{
		BlackboardWritingState_S2C result = serverWritingState;
		result.unitUID = base.owner.UID;
		return result;
	}

	internal void ApplyWritingState(BlackboardWritingState_S2C state)
	{
		int num = (int)(state.revision - lastReceivedWritingState.revision);
		int num2 = (int)(state.sequence - lastReceivedWritingState.sequence);
		bool num3;
		if (!state.progressOnly)
		{
			if (receivedWritingState)
			{
				if (num < 0)
				{
					return;
				}
				if (num == 0)
				{
					num3 = num2 < 0;
					goto IL_0074;
				}
			}
			goto IL_0077;
		}
		if (num == 0 && state.writerUID != 0L && state.writerUID == lastReceivedWritingState.writerUID)
		{
			num3 = num2 <= 0;
			goto IL_0074;
		}
		return;
		IL_0077:
		bool flag = !receivedWritingState || (num > 0 && state.writerUID != 0);
		lastReceivedWritingState = state;
		receivedWritingState = true;
		ulong localPlayerUID = MonoSingletonT<UnitManager>.Instance.localPlayerUID;
		if ((isUsing && (state.writerUID == localPlayerUID || state.writerUID == 0L)) || (!isUsing && state.writerUID == localPlayerUID && writingFadeStartedAt > 0.0))
		{
			return;
		}
		if (isUsing && state.writerUID != 0L)
		{
			InterruptLocalWriting();
		}
		if (!state.progressOnly)
		{
			if (state.writerUID != 0L && state.writerUID != localPlayerUID)
			{
				PlayWritingSound(state.writerUID);
			}
			else
			{
				StopWritingSound();
			}
		}
		writingProgress = Mathf.Clamp01(state.progress);
		writingFadeStartedAt = state.fadeStartedAt;
		SetWritingDisplayTarget(flag || writingProgress <= 0f);
		return;
		IL_0074:
		if (num3)
		{
			return;
		}
		goto IL_0077;
	}

	private void InterruptLocalWriting()
	{
		usingTeacher?.GetComponent<AnimationComponent>()?.PlayAnimSync("Writing", ESyncAnimType.Bool, "false");
		SetUsing(use: false);
		recoveryAccumulator.Reset();
	}

	private void OnWritingClassStateChanged(EClassroomState state)
	{
		SetWritingSurfaceVisible(state == EClassroomState.Classing);
		if (state == EClassroomState.Classing)
		{
			return;
		}
		if (isUsing)
		{
			usingTeacher?.GetComponent<AnimationComponent>()?.PlayAnimSync("Writing", ESyncAnimType.Bool, "false");
			SetUsing(use: false);
		}
		StopWritingSound();
		if (state == EClassroomState.BeforeClass || state == EClassroomState.Prepare)
		{
			ClearWriting();
			if (NetRuntime.IsServer)
			{
				MonoSingletonT<RoomManager>.Instance.BroadcastToAllExceptHost(CreateWritingState());
			}
		}
	}

	private void ClearWriting()
	{
		StopWritingSound();
		writingProgress = 0f;
		SetWritingDisplayTarget(immediate: true);
		writingProgressAtPress = 0f;
		holdTimeAtPress = 0f;
		writingFadeStartedAt = 0.0;
		serverWritingState = new BlackboardWritingState_S2C
		{
			revision = serverWritingState.revision + 1
		};
		serverWritingOwner = 0uL;
		mWriterConnection = null;
		mLocalWritingSessionOpen = false;
		lastReceivedWritingState.writerUID = 0uL;
		useTimeCount = 0f;
		config?.ShowWriting(0f, 0f);
	}
}
