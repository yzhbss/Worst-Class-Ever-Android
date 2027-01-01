using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using FMOD.Studio;
using UnityEngine;
using WorstClassEver.Music;

public class PlaygroundBroadcastComponent : UnitComponent, IInterectComponent, IUnitComponent, IComponent, IRecycle, IDisposable
{
	private PlaygroundBroadcastConfig config;

	private Transform button;

	private Vector3 buttonStartLocalPosition;

	private Tween buttonTween;

	private EventInstance? musicInstance;

	private float exerciseVolume = 1f;

	private Transform cleaningSpeakerVisual;

	private Vector3 cleaningSpeakerBaseScale;

	private ObjectModel busMusicLayout;

	private BusBoardingArea busMusicArea;

	private bool busMusicOutside;

	internal const float WallSpeakerExtraInteractionDistance = 0.8f;

	private bool cleaningFloorVisible;

	private const double CleaningIntroSeconds = 12.0;

	private bool cleaningIntroActive;

	private bool bound;

	private bool selected;

	private bool holding;

	private double holdStarted;

	private uint holdVersion;

	private ulong localHolderUID;

	private float nextQuery;

	private bool receivedState;

	private static readonly AudioEvents[] MusicSequence = new AudioEvents[5]
	{
		AudioEvents.bgm_RunBell,
		AudioEvents.bgm_YuAi,
		AudioEvents.bgm_Hajimi1,
		AudioEvents.bgm_Hajimi2,
		AudioEvents.bgm_YuAids
	};

	private byte musicIndex;

	private byte lastTrickMusicIndex;

	private readonly List<byte> remainingTrickMusic = new List<byte>();

	private uint version;

	private ulong lastStudentUID;

	private float trickElapsed;

	public AudioEvents CurrentMusic { get; private set; }

	internal static bool IsBusClassroom
	{
		get
		{
			if (!MonoSingletonT<ClassroomManager>.IsSingletonActive())
			{
				return false;
			}
			ClassroomManager instance = MonoSingletonT<ClassroomManager>.Instance;
			Unit unit = instance.currentSetting?.owner;
			if (unit == null)
			{
				return instance.currentFloor == 11;
			}
			return unit.UnitTable?.SubType == instance.GetTableSetSubtype(11);
		}
	}

	private bool IsBusTv
	{
		get
		{
			if (config != null)
			{
				return config.MusicMode == BroadcastMusicMode.Bus;
			}
			return false;
		}
	}

	private bool IsCleaningSpeaker
	{
		get
		{
			if (config != null)
			{
				return config.MusicMode == BroadcastMusicMode.CleaningCorridor;
			}
			return false;
		}
	}

	private bool IsRadioExerciseSpeaker
	{
		get
		{
			if (config != null)
			{
				return config.MusicMode == BroadcastMusicMode.RadioExercise;
			}
			return false;
		}
	}

	private int MusicOptionCount
	{
		get
		{
			if (!IsRadioExerciseSpeaker)
			{
				if (!IsWallSpeaker)
				{
					return MusicSequence.Length;
				}
				return 2;
			}
			RadioExercisePrankTrack[] prankTracks = ConfigManager.RadioExerciseSetting.prankTracks;
			return 1 + ((prankTracks != null) ? prankTracks.Length : 0);
		}
	}

	internal RadioExercisePrankTrack ExercisePrankTrack
	{
		get
		{
			if (!IsRadioExerciseSpeaker || musicIndex <= 0 || musicIndex >= MusicOptionCount)
			{
				return null;
			}
			return ConfigManager.RadioExerciseSetting.prankTracks[musicIndex - 1];
		}
	}

	private bool IsWallSpeaker
	{
		get
		{
			if (!IsBusTv)
			{
				return IsCleaningSpeaker;
			}
			return true;
		}
	}

	private static double CleaningIntroElapsed => Time.realtimeSinceStartupAsDouble - (ClassroomConfig.Active?.CleaningElevatorArrivalTime ?? double.NegativeInfinity);

	private bool IsCleaningFloorVisible
	{
		get
		{
			if (config.isActiveAndEnabled)
			{
				ClassroomConfig active = ClassroomConfig.Active;
				if ((object)active == null)
				{
					return false;
				}
				return active.VisibleFloor == 12;
			}
			return false;
		}
	}

	internal float ExtraInteractionDistance
	{
		get
		{
			if (!IsWallSpeaker)
			{
				return 0f;
			}
			return 0.8f;
		}
	}

	internal uint Version => version;

	private float HoldDuration
	{
		get
		{
			if (!(config != null))
			{
				return ConfigManager.GameSetting.InteractionBroadcastHoldDuration;
			}
			return Mathf.Max(0.1f, ConfigManager.LevelInteractionSetting.broadcastHoldDuration);
		}
	}

	internal string GetSwitchMusicInteractionKey(Unit player)
	{
		if (IsRadioExerciseSpeaker && musicIndex != 0 && player.IsStudent)
		{
			return "Unit_Interact_SwitchPlaygroundBGM";
		}
		if (!IsWallSpeaker && !IsRadioExerciseSpeaker)
		{
			return "Unit_Interact_SwitchPlaygroundBGM";
		}
		if (musicIndex != 0)
		{
			return "Unit_Interact_BusPrankMusicOff";
		}
		return "Unit_Interact_BusPrankMusicOn";
	}

	public override void OnActive()
	{
		base.OnActive();
		MsgCenter.Register<EClassroomState>(301, OnClassStateChanged);
	}

	private void OnClassStateChanged(EClassroomState state)
	{
		if (state != EClassroomState.Classing)
		{
			StopButtonTween();
			CancelLocalHold();
			trickElapsed = 0f;
		}
		if (state != EClassroomState.Prepare && state != EClassroomState.Classing)
		{
			lastStudentUID = 0uL;
		}
		if ((IsCleaningSpeaker || IsRadioExerciseSpeaker) && state != EClassroomState.Classing && NetRuntime.IsServer && musicIndex != 0)
		{
			musicIndex = 0;
			version++;
			MonoSingletonT<RoomManager>.Instance.BroadcastToAllExceptHost(CreateState());
		}
		if (bound)
		{
			RefreshMusic();
		}
		RefreshInteraction();
	}

	private void StopMusic()
	{
		if (cleaningSpeakerVisual != null)
		{
			cleaningSpeakerVisual.localScale = cleaningSpeakerBaseScale;
		}
		cleaningSpeakerVisual = null;
		if (IsCleaningSpeaker && musicInstance.HasValue)
		{
			CleaningBeatAnimation.StopMusic(musicInstance.Value);
		}
		if (IsBusTv)
		{
			Dance.Stop(this);
		}
		if (CurrentMusic != AudioEvents.None && MonoSingletonT<AudioManager>.IsSingletonActive())
		{
			MonoSingletonT<AudioManager>.Instance.StopAudio(CurrentMusic, base.owner.UID);
		}
		musicInstance = null;
		busMusicLayout = null;
		busMusicArea = null;
		CurrentMusic = AudioEvents.None;
		exerciseVolume = 1f;
	}

	private static AudioEvents GetPlaygroundTrack(int floor, byte index)
	{
		if (floor != 14 || index != 0)
		{
			return MusicSequence[index];
		}
		return AudioEvents.None;
	}

	public override void OnBindObj(ObjectModel obj)
	{
		base.OnBindObj(obj);
		StopButtonTween();
		config = obj.GetComponent<PlaygroundBroadcastConfig>();
		button = obj.GetPart(EUnitPartType.Part1);
		buttonStartLocalPosition = ((button != null) ? button.localPosition : Vector3.zero);
		bound = true;
		base.owner.GetComponent<SyncTransformComponet>()?.SetBlockSyncEnt(isStop: true);
		RefreshMusic();
	}

	public bool CanInteract(Unit player)
	{
		if (player != null && !player.IsControllingRemoteDevice && MonoSingletonT<ClassroomManager>.IsSingletonActive() && MonoSingletonT<ClassroomManager>.Instance.curState == EClassroomState.Classing)
		{
			return CanShowInteraction(player);
		}
		return false;
	}

	private bool CanShowInteraction(Unit player)
	{
		if (player != null)
		{
			return CanShowInteractionFrom(player, player.Position, ExtraInteractionDistance);
		}
		return false;
	}

	internal bool CanInteractFrom(Unit player, Vector3 origin)
	{
		if (MonoSingletonT<ClassroomManager>.Instance.curState == EClassroomState.Classing)
		{
			return CanShowInteractionFrom(player, origin);
		}
		return false;
	}

	private bool CanShowInteractionFrom(Unit player, Vector3 origin, float extraDistance = 0f)
	{
		if (CanSwitchMusic(player) && Vector3.Distance(origin, base.owner.Position) <= ConfigManager.GameSetting.InteractionPlaygroundBroadcastDistance + extraDistance)
		{
			return IsInInteractionArea(origin);
		}
		return false;
	}

	internal bool IsInInteractionArea(Vector3 origin)
	{
		if (IsCleaningSpeaker)
		{
			if (MonoSingletonT<ClassroomManager>.IsSingletonActive() && MonoSingletonT<ClassroomManager>.Instance.curState == EClassroomState.Classing)
			{
				return MonoSingletonT<ClassroomManager>.Instance.currentFloor == 12;
			}
			return false;
		}
		bool hasActiveTrigger;
		if (IsBusTv)
		{
			return GetBusArea()?.ContainsLowerDeck(origin, out hasActiveTrigger) ?? false;
		}
		return true;
	}

	private bool CanSwitchMusic(Unit player)
	{
		if (MonoSingletonT<ClassroomManager>.IsSingletonActive() && (MonoSingletonT<ClassroomManager>.Instance.curState == EClassroomState.Prepare || MonoSingletonT<ClassroomManager>.Instance.curState == EClassroomState.Classing) && bound && base.IsActive && base.owner != null && base.owner.isActived && player != null && player.isActived && player.isPlayer && (player.IsStudent || player.IsTeacher) && (!player.IsTeacher || musicIndex != 0) && MusicOptionCount > 1 && !player.IsDead && !player.IsBeControlled() && player.transform != null && base.owner.transform != null)
		{
			if (player.CurState() != 0 && player.CurState() != 1)
			{
				return player.IsControllingRemoteDevice;
			}
			return true;
		}
		return false;
	}

	internal void CommitPlayerSwitch(Unit player, uint expectedVersion)
	{
		if (NetRuntime.IsServer && version == expectedVersion && CanInteract(player))
		{
			CompleteSwitch(player);
		}
	}

	private bool CanContinueHold(Unit player)
	{
		if (selected && CanInteract(player) && player.UID == localHolderUID && version == holdVersion && Application.isFocused && !MonoSingletonT<InputManager>.Instance.FrozedAllInput && !MonoSingletonT<InputManager>.Instance.FrozedPlayerInput)
		{
			return !MonoSingletonT<InputManager>.Instance.FrozedAllWithoutBase;
		}
		return false;
	}

	private void TryCompleteHold(Unit player)
	{
		if (holding && CanContinueHold(player) && !(Time.timeAsDouble - holdStarted < (double)HoldDuration))
		{
			CancelLocalHold();
			PlaygroundBroadcastRequest_C2S playgroundBroadcastRequest_C2S = new PlaygroundBroadcastRequest_C2S
			{
				pillarUID = base.owner.UID,
				playerUID = player.UID,
				expectedVersion = holdVersion
			};
			if (NetRuntime.IsServer)
			{
				MonoSingletonT<RoomManager>.Instance.GetUnitMessageHandler().OnPlaygroundBroadcastRequest(null, playgroundBroadcastRequest_C2S);
			}
			else
			{
				MonoSingletonT<RoomManager>.Instance.SendToServer(playgroundBroadcastRequest_C2S);
			}
		}
	}

	private void CancelLocalHold()
	{
		if (holding)
		{
			holding = false;
			localHolderUID = 0uL;
			MsgCenter.Broadcast(MsgID.OnHoldStateChanged, argument0: false, 0f);
		}
	}

	public override void OnUpdate(float dt)
	{
		base.OnUpdate(dt);
		if (!bound || !base.IsActive)
		{
			return;
		}
		if (IsCleaningSpeaker && (cleaningFloorVisible != IsCleaningFloorVisible || cleaningIntroActive != CleaningIntroElapsed < 12.0))
		{
			RefreshMusic();
		}
		if (cleaningSpeakerVisual != null && musicInstance.HasValue)
		{
			cleaningSpeakerVisual.localScale = cleaningSpeakerBaseScale * CleaningBeatAnimation.GetSpeakerScale(musicInstance.Value);
		}
		UpdateBusMusicMix();
		UpdateExerciseVolume();
		if (holding)
		{
			Unit localPlayer = MonoSingletonT<UnitManager>.Instance.localPlayer;
			if (CanContinueHold(localPlayer))
			{
				TryCompleteHold(localPlayer);
				if (holding)
				{
					MsgCenter.Broadcast(MsgID.OnHoldStateChanged, argument0: true, (float)((Time.timeAsDouble - holdStarted) / (double)HoldDuration));
				}
			}
			else
			{
				CancelLocalHold();
			}
		}
		if (!NetRuntime.IsServer)
		{
			if (!receivedState && Time.time >= nextQuery)
			{
				nextQuery = Time.time + 2f;
				MonoSingletonT<RoomManager>.Instance.SendToServer(new PlaygroundBroadcastQuery_C2S
				{
					pillarUID = base.owner.UID
				});
			}
		}
		else
		{
			UpdateTrickCount(dt);
		}
	}

	internal void CommitDroneSwitch(Unit player, uint expectedVersion)
	{
		if (!NetRuntime.IsServer || version != expectedVersion || MonoSingletonT<ClassroomManager>.Instance.curState != EClassroomState.Classing || !CanSwitchMusic(player))
		{
			return;
		}
		if (IsWallSpeaker)
		{
			PlayerDroneComponent component = player.GetComponent<PlayerDroneComponent>();
			if (component == null || !CanInteractFrom(player, component.State.position))
			{
				return;
			}
		}
		CompleteSwitch(player);
	}

	private void CompleteSwitch(Unit player)
	{
		if (player.IsTeacher)
		{
			musicIndex = 0;
		}
		else if (IsWallSpeaker)
		{
			musicIndex = ((musicIndex == 0) ? ((byte)1) : ((byte)0));
		}
		else
		{
			musicIndex = SelectNextTrickMusic();
		}
		lastStudentUID = ((musicIndex == 0) ? 0 : player.UID);
		if (musicIndex == 0)
		{
			trickElapsed = 0f;
		}
		version++;
		CancelLocalHold();
		RefreshMusic();
		PlayButtonTween();
		MonoSingletonT<RoomManager>.Instance.BroadcastToAllExceptHost(CreateState(playButton: true));
		RefreshInteraction();
	}

	private byte SelectNextTrickMusic()
	{
		if (remainingTrickMusic.Count == 0)
		{
			for (int i = 1; i < MusicOptionCount; i++)
			{
				remainingTrickMusic.Add((byte)i);
			}
		}
		int num = remainingTrickMusic.IndexOf(lastTrickMusicIndex);
		bool flag = num >= 0 && remainingTrickMusic.Count > 1;
		int num2 = UnityEngine.Random.Range(0, remainingTrickMusic.Count - (flag ? 1 : 0));
		if (flag && num2 >= num)
		{
			num2++;
		}
		lastTrickMusicIndex = remainingTrickMusic[num2];
		remainingTrickMusic.RemoveAt(num2);
		return lastTrickMusicIndex;
	}

	private void UpdateTrickCount(float dt)
	{
		if (!MonoSingletonT<ClassroomManager>.IsSingletonActive() || MonoSingletonT<ClassroomManager>.Instance.curState != EClassroomState.Classing || musicIndex == 0 || lastStudentUID == 0L)
		{
			trickElapsed = 0f;
			return;
		}
		trickElapsed += dt;
		float num = Mathf.Max(0.0001f, ConfigManager.GameSetting.PlaygroundMusicScoreTickInterval);
		while (trickElapsed >= num && MonoSingletonT<ClassroomManager>.Instance.curState == EClassroomState.Classing && musicIndex != 0 && lastStudentUID != 0L)
		{
			trickElapsed -= num;
			MonoSingletonT<RoomManager>.Instance.GetClassroomMessageHandler().AwardPlaygroundMusicScore(lastStudentUID);
		}
	}

	public PlaygroundBroadcastState_S2C CreateState(bool playButton = false)
	{
		return new PlaygroundBroadcastState_S2C
		{
			pillarUID = base.owner.UID,
			version = version,
			musicIndex = musicIndex,
			playButton = playButton
		};
	}

	public void Apply(PlaygroundBroadcastState_S2C state)
	{
		if (state.musicIndex >= MusicOptionCount || (receivedState && state.version <= version))
		{
			return;
		}
		bool flag = state.version != version;
		receivedState = true;
		version = state.version;
		musicIndex = state.musicIndex;
		if (flag)
		{
			CancelLocalHold();
		}
		if (bound)
		{
			RefreshMusic();
			if (flag && state.playButton)
			{
				PlayButtonTween();
			}
		}
		RefreshInteraction();
	}

	private void PlayButtonTween()
	{
		if (base.IsActive && !(button == null) && !(config == null))
		{
			StopButtonTween();
			buttonTween = button.DOLocalMoveX(buttonStartLocalPosition.x - Mathf.Max(0f, ConfigManager.LevelInteractionSetting.broadcastButtonPressDistance), Mathf.Max(0.01f, ConfigManager.LevelInteractionSetting.broadcastButtonMoveDuration)).SetEase(Ease.InOutSine).SetLoops(2, LoopType.Yoyo)
				.OnComplete(() =>
				{
					buttonTween = null;
				});
		}
	}

	private void StopButtonTween()
	{
		buttonTween?.Kill();
		buttonTween = null;
		if (button != null)
		{
			button.localPosition = buttonStartLocalPosition;
		}
	}

	private void RefreshInteraction()
	{
		(SingletonT<UIManager>.Instance.GetOpenUI(EUIWindowType.Interection) as UIInterectionView)?.RefreshInterect(base.owner);
	}

	private void RefreshMusic()
	{
		if (IsRadioExerciseSpeaker)
		{
			RadioExerciseComponent.SpeakerChanged(config.transform, ExercisePrankTrack);
		}
		else
		{
			if (!MonoSingletonT<ClassroomManager>.IsSingletonActive())
			{
				return;
			}
			EClassroomState curState = MonoSingletonT<ClassroomManager>.Instance.curState;
			bool flag = curState == EClassroomState.Prepare || curState == EClassroomState.Classing;
			double introElapsed = 0.0;
			if (IsCleaningSpeaker)
			{
				introElapsed = CleaningIntroElapsed;
				cleaningIntroActive = introElapsed < 12.0;
				cleaningFloorVisible = IsCleaningFloorVisible;
				flag = cleaningFloorVisible && curState != EClassroomState.ClassFinish;
			}
			if (!flag)
			{
				StopMusic();
			}
			else
			{
				if (!bound || base.owner?.transform == null || !MonoSingletonT<AudioManager>.IsSingletonActive() || (IsWallSpeaker && !NetRuntime.IsServer && !receivedState && (!IsCleaningSpeaker || !cleaningIntroActive)))
				{
					return;
				}
				AudioEvents audioEvents;
				if (IsWallSpeaker)
				{
					audioEvents = ((musicIndex != 0 && (!IsCleaningSpeaker || curState == EClassroomState.Classing)) ? config.PrankMusic : config.DefaultMusic);
					if (IsCleaningSpeaker && cleaningIntroActive && audioEvents == AudioEvents.bgm_menghe)
					{
						audioEvents = AudioEvents.bgm_into12;
					}
				}
				else
				{
					audioEvents = GetPlaygroundTrack(MonoSingletonT<ClassroomManager>.Instance.currentFloor, musicIndex);
				}
				if (CurrentMusic == audioEvents && musicInstance.HasValue && musicInstance.Value.isValid())
				{
					return;
				}
				StopMusic();
				if (audioEvents == AudioEvents.None)
				{
					return;
				}
				busMusicOutside = IsBusTv && IsLocalPlayerOutsideBusMusicTrigger();
				musicInstance = MonoSingletonT<AudioManager>.Instance.Play(audioEvents, base.owner.Position, new PlaySoundRequest
				{
					UserUID = base.owner.UID
				}, isCache: true, IsBusTv ? ((Action<EventInstance>)((EventInstance instance) =>
				{
					instance.setParameterByName("BusRoofBlend", busMusicOutside ? 1f : 0f);
				})) : ((audioEvents == AudioEvents.bgm_into12) ? ((Action<EventInstance>)((EventInstance instance) =>
				{
					instance.setTimelinePosition((int)(introElapsed * 1000.0));
				})) : null));
				if (!musicInstance.HasValue || !musicInstance.Value.isValid())
				{
					return;
				}
				CurrentMusic = audioEvents;
				UpdateExerciseVolume();
				if (IsCleaningSpeaker && (audioEvents == AudioEvents.bgm_menghe || audioEvents == AudioEvents.bgm_520))
				{
					cleaningSpeakerVisual = config.SpeakerVisual;
					if (cleaningSpeakerVisual != null)
					{
						cleaningSpeakerBaseScale = cleaningSpeakerVisual.localScale;
					}
					CleaningBeatAnimation.StartMusic(musicInstance.Value, audioEvents);
				}
				if (IsBusTv && audioEvents == AudioEvents.bgm_FriendsWine && config.FriendsWineBeat != null)
				{
					Dance.Start(this, musicInstance.Value, config.FriendsWineBeat.Evaluate, busMusicArea, config.FriendsWineBeat.OutsideBeatStrength, config.SpeakerVisual);
				}
			}
		}
	}

	private void UpdateExerciseVolume()
	{
		if (!IsWallSpeaker && musicInstance.HasValue)
		{
			RadioExerciseComponent current = RadioExerciseComponent.Current;
			float num = ((current != null && current.Round != 0) ? current.Setting.duckVolume : 1f);
			if (num != exerciseVolume)
			{
				musicInstance.Value.setVolume(num);
				exerciseVolume = num;
			}
		}
	}

	private void UpdateBusMusicMix()
	{
		if (IsBusTv && musicInstance.HasValue && musicInstance.Value.isValid())
		{
			bool flag = IsLocalPlayerOutsideBusMusicTrigger();
			if (busMusicOutside != flag)
			{
				busMusicOutside = flag;
				musicInstance.Value.setParameterByName("BusRoofBlend", flag ? 1f : 0f);
			}
		}
	}

	private BusBoardingArea GetBusArea()
	{
		if (!MonoSingletonT<ClassroomManager>.IsSingletonActive())
		{
			return null;
		}
		ObjectModel objectModel = MonoSingletonT<ClassroomManager>.Instance.currentSetting?.owner?.model;
		if (busMusicLayout != objectModel)
		{
			busMusicLayout = objectModel;
			busMusicArea = ((objectModel != null) ? objectModel.GetComponentInChildren<BusBoardingArea>() : null);
			Dance.UpdateMusicCabin(this, busMusicArea);
		}
		return busMusicArea;
	}

	private bool IsLocalPlayerOutsideBusMusicTrigger()
	{
		if (!MonoSingletonT<UnitManager>.IsSingletonActive())
		{
			return false;
		}
		BusBoardingArea busArea = GetBusArea();
		Unit localPlayer = MonoSingletonT<UnitManager>.Instance.localPlayer;
		if (busArea != null && localPlayer?.transform != null)
		{
			return busArea.IsListenerOutside(localPlayer);
		}
		return false;
	}

	public void GetInterectShow(ref List<InterectData> data)
	{
		data.Clear();
		Unit localPlayer = MonoSingletonT<UnitManager>.Instance.localPlayer;
		if (CanShowInteraction(localPlayer))
		{
			string key = GetSwitchMusicInteractionKey(localPlayer);
			if (localPlayer.IsTeacher && !IsWallSpeaker && !IsRadioExerciseSpeaker)
			{
				key = ((GetPlaygroundTrack(MonoSingletonT<ClassroomManager>.Instance.currentFloor, 0) == AudioEvents.None) ? "Unit_Interact_BusPrankMusicOff" : "Unit_Interact_RestoreRunBell");
			}
			data.Add(new InterectData(eCmdType.Interect1, SingletonT<LocalizationMgr>.Instance.GetText(key)));
		}
	}

	public void Interect(eCmdType command, eClickType click, float holdTime)
	{
		if (command != eCmdType.Interect1)
		{
			return;
		}
		switch (click)
		{
		case eClickType.Release:
			TryCompleteHold(MonoSingletonT<UnitManager>.Instance.localPlayer);
			CancelLocalHold();
			break;
		case eClickType.Down:
			if (selected && !holding && CanShowInteraction(MonoSingletonT<UnitManager>.Instance.localPlayer))
			{
				if (MonoSingletonT<ClassroomManager>.Instance.curState == EClassroomState.Prepare)
				{
					MonoSingletonT<GameNotifyManager>.Instance.ShowRejected("Unit_Interact_PlaygroundMusicAfterClassStart");
				}
				else if (CanInteract(MonoSingletonT<UnitManager>.Instance.localPlayer))
				{
					holding = true;
					localHolderUID = MonoSingletonT<UnitManager>.Instance.localPlayer.UID;
					holdStarted = Time.timeAsDouble;
					holdVersion = version;
					MsgCenter.Broadcast(MsgID.OnHoldStateChanged, argument0: true, 0f);
				}
			}
			break;
		}
	}

	public void OnSelect(Unit from, RaycastHit hit)
	{
		selected = true;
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
		selected = false;
		CancelLocalHold();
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
		StopButtonTween();
		CancelLocalHold();
		lastStudentUID = 0uL;
		trickElapsed = 0f;
		if (NetRuntime.IsServer)
		{
			musicIndex = 0;
			lastTrickMusicIndex = 0;
			remainingTrickMusic.Clear();
			version++;
			RefreshMusic();
			MonoSingletonT<RoomManager>.Instance.BroadcastToAllExceptHost(CreateState());
			RefreshInteraction();
		}
		base.OnResetData();
	}

	public override void OnPassive()
	{
		if (IsRadioExerciseSpeaker)
		{
			RadioExerciseComponent.SpeakerChanged(config.transform, null);
		}
		StopButtonTween();
		MsgCenter.UnRegister(301, this);
		StopMusic();
		lastStudentUID = 0uL;
		trickElapsed = 0f;
		CancelLocalHold();
		selected = (bound = false);
		config = null;
		button = null;
		buttonStartLocalPosition = Vector3.zero;
		base.OnPassive();
	}

	public override void OnDisBindObj(ObjectModel obj)
	{
		if (IsRadioExerciseSpeaker)
		{
			RadioExerciseComponent.SpeakerChanged(config.transform, null);
		}
		StopButtonTween();
		StopMusic();
		trickElapsed = 0f;
		CancelLocalHold();
		selected = (bound = false);
		config = null;
		button = null;
		buttonStartLocalPosition = Vector3.zero;
		base.OnDisBindObj(obj);
	}

	public override void OnRecycle()
	{
		StopButtonTween();
		MsgCenter.UnRegister(301, this);
		StopMusic();
		config = null;
		button = null;
		buttonStartLocalPosition = Vector3.zero;
		selected = (bound = (holding = (receivedState = false)));
		musicIndex = (lastTrickMusicIndex = 0);
		remainingTrickMusic.Clear();
		nextQuery = 0f;
		localHolderUID = (lastStudentUID = 0uL);
		version = 0u;
		trickElapsed = 0f;
		base.owner = null;
		base.OnRecycle();
	}
}
