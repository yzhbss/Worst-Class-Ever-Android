using System;
using FMOD;
using FMOD.Studio;
using FMODUnity;
using Mirror;
using UnityEngine;

public sealed class StudentRadioExercisePoseComponent : UnitComponent
{
	private readonly RadioExerciseAnimator _pose = new RadioExerciseAnimator();

	private RadioExercisePoseState _state;

	private bool _received;

	private float _nextQuery;

	private AudioEvents _localIntroSound;

	private const AudioEvents ShowtimeTrack = AudioEvents.sfx_guangbocaoX6_sfx;

	private const float ShowtimePlaybackRate = 1.015625f;

	private double _localIntroStart = double.PositiveInfinity;

	private EventInstance? _showtimeSound;

	private EventInstance? _introTail;

	private double _playingShowtimeStart = -1.0;

	private bool _musicPaused;

	private double _rewardSampleTime;

	private int? _interruptedGeneration;

	public bool IsParticipating => _state.participating;

	public Vector3 CameraRotation => _pose.CameraRotation;

	private bool IsPoseOwner
	{
		get
		{
			if (base.owner != null)
			{
				if (!base.owner.isLocalPlayer)
				{
					if (base.owner.isLocal && base.owner.UnitSubType == EUnitSubType.Student_NPC)
					{
						return NetRuntime.IsServer;
					}
					return false;
				}
				return true;
			}
			return false;
		}
	}

	private bool PoseBlocked
	{
		get
		{
			if (!base.owner.BodyActionsBlocked && !base.owner.IsCarryingWithPliers && !base.owner.IsDead && !base.owner.IsStun)
			{
				return base.owner.GetComponent<BeCatchedComponent>()?.catcher != null;
			}
			return true;
		}
	}

	internal float GetTrickCameraRoll(double now)
	{
		double elapsed = now - _state.trickStart;
		if (!IsParticipating || now >= _state.trickEnd)
		{
			return 0f;
		}
		return TrickCameraRoll(_state.trickPose, elapsed);
	}

	internal static float TrickCameraRoll(int pose, double elapsed)
	{
		if (pose == 0 || elapsed <= 0.0 || elapsed >= 0.2800000011920929)
		{
			return 0f;
		}
		float num = Mathf.Sin(MathF.PI * (float)elapsed / 0.28f);
		return ((pose == 2) ? (-0.3f) : 0.3f) * num * num;
	}

	public void BeginParticipation(ulong layoutUID, int round, int generation)
	{
		RadioExerciseComponent current = RadioExerciseComponent.Current;
		if (base.owner != null && current != null && current.LayoutUID == layoutUID && current.TryGetRoundStartOffset(round, out var _, out var seed))
		{
			float startOffsetSeconds = RadioExerciseAnimator.GetStartOffsetSeconds(seed, base.owner.UID, 1f);
			BeginParticipation(layoutUID, round, generation, startOffsetSeconds);
		}
	}

	internal void BeginParticipation(ulong layoutUID, int round, int generation, float poseOffsetSeconds)
	{
		if (IsPoseOwner && base.owner.IsStudent)
		{
			ResetRound(layoutUID, round);
			_state.generation = generation;
			_state.poseOffsetSeconds = poseOffsetSeconds;
			_state.participating = true;
			Publish();
		}
	}

	public void EndParticipation()
	{
		if (IsParticipating && IsPoseOwner)
		{
			_state.participating = false;
			_state.showtimeMusicStart = (_state.showtimeEnd = (_state.trickEnd = 0.0));
			_state.trickPose = 0;
			InterruptShowtimeMusic();
			_pose.Hide();
			Publish();
		}
	}

	internal void PlayTrick(double now)
	{
		if (IsParticipating && base.owner.isLocalPlayer)
		{
			StartTrick(now, now + 2.0);
			Publish();
		}
	}

	internal bool IsPlayingTrick(double now)
	{
		if (IsParticipating && _interruptedGeneration != _state.generation && _state.trickPose != 0 && now >= _state.trickStart)
		{
			return now < _state.trickEnd;
		}
		return false;
	}

	internal bool TryGetActiveTrick(out double start, out bool showtime)
	{
		start = _state.trickStart;
		showtime = false;
		RadioExerciseComponent current = RadioExerciseComponent.Current;
		if (!IsParticipating || current == null || current.LayoutUID != _state.layoutUID)
		{
			return false;
		}
		(int, int, double, double) poseSample = current.GetPoseSample();
		if (poseSample.Item1 == 0 || poseSample.Item1 != _state.round || poseSample.Item4 < 0.0 || !IsPlayingTrick(poseSample.Item3) || PoseBlocked)
		{
			return false;
		}
		showtime = _state.showtimeEnd > poseSample.Item3;
		return true;
	}

	private void StartTrick(double start, double end)
	{
		_state.trickPose = UnityEngine.Random.Range(1, RadioExerciseAnimator.TrickCount + 1);
		_state.trickStart = start;
		_state.trickEnd = end;
		base.owner.GetComponent<StudentCrawlComponent>()?.TryStandForExercise();
	}

	internal static double ShowtimeMusicDelay()
	{
		return EventDuration(AudioEvents.sfx_guangbocaoX5_sfx, 1.787) * 0.5;
	}

	internal static double ShowtimeMusicDuration()
	{
		return EventDuration(AudioEvents.sfx_guangbocaoX6_sfx, 15.0) / 1.015625;
	}

	private static double EventDuration(AudioEvents track, double fallback)
	{
		if (RuntimeManager.IsInitialized && AudioEventsMap.TryGetResource(track, out var resource) && RuntimeManager.StudioSystem.getEventByID(resource.Guid, out var _event) == RESULT.OK && _event.getLength(out var length) == RESULT.OK && length > 0)
		{
			return (double)length * 0.001;
		}
		return fallback;
	}

	internal void SetShowtime(RadioExerciseTimeline timeline)
	{
		if (IsParticipating && base.owner.isLocalPlayer)
		{
			StartTrick(timeline.ShowtimeStart, timeline.ShowtimeEnd);
			_rewardSampleTime = timeline.ShowtimeStart;
			_localIntroStart = timeline.ShowtimeStart;
			_localIntroSound = StudentRadioExerciseComponent.GetComboSound(5);
			_state.showtimeMusicStart = timeline.ShowtimeMusicStart;
			_state.showtimeEnd = timeline.ShowtimeEnd;
			UpdateShowtimeMusic(timeline.ShowtimeStart);
			Publish();
		}
	}

	internal void ExitShowtime()
	{
		if (IsPoseOwner && !(_state.showtimeEnd <= 0.0))
		{
			SettleShowtime(RadioExerciseComponent.Current, RadioExerciseComponent.ClockTime);
			_state.showtimeMusicStart = (_state.showtimeEnd = (_state.trickEnd = 0.0));
			_state.trickPose = 0;
			StopShowtimeMusic();
			Publish();
		}
	}

	private AudioEvents GetShowtimeTrack(double now, out double trackStart)
	{
		bool flag = now < _state.showtimeMusicStart;
		trackStart = (flag ? _localIntroStart : _state.showtimeMusicStart);
		if (!IsParticipating || now < trackStart || now >= _state.showtimeEnd)
		{
			return AudioEvents.None;
		}
		if (!flag)
		{
			return AudioEvents.sfx_guangbocaoX6_sfx;
		}
		return _localIntroSound;
	}

	private void UpdateShowtimeMusic(double now)
	{
		AudioEvents showtimeTrack = GetShowtimeTrack(now, out var trackStart);
		if (showtimeTrack == AudioEvents.None || base.owner.gameObject == null || !base.owner.gameObject.activeInHierarchy)
		{
			StopShowtimeMusic();
			return;
		}
		bool phaseClockPaused = MonoSingletonT<ClassroomManager>.Instance.PhaseClockPaused;
		if (_playingShowtimeStart != trackStart)
		{
			if (showtimeTrack == AudioEvents.sfx_guangbocaoX6_sfx && _playingShowtimeStart == _localIntroStart)
			{
				_introTail = _showtimeSound;
			}
			else
			{
				StopShowtimeMusic(fadeOut: false);
			}
			_playingShowtimeStart = trackStart;
			double elapsed = now - trackStart;
			_showtimeSound = PlayFeedbackSound(showtimeTrack, base.owner.gameObject, elapsed, phaseClockPaused);
		}
		if (phaseClockPaused == _musicPaused)
		{
			return;
		}
		_musicPaused = phaseClockPaused;
		_showtimeSound?.setPaused(phaseClockPaused);
		EventInstance? introTail = _introTail;
		if (introTail.HasValue)
		{
			EventInstance valueOrDefault = introTail.GetValueOrDefault();
			if (valueOrDefault.isValid())
			{
				valueOrDefault.setPaused(phaseClockPaused);
			}
		}
	}

	internal static float ShowtimeSongSeconds(float elapsed)
	{
		return Mathf.Max(0f, elapsed) * 1.015625f;
	}

	public static EventInstance? PlayFeedbackSound(AudioEvents track, GameObject performer, double elapsed, bool paused)
	{
		return MonoSingletonT<AudioManager>.Instance.Play(track, performer, default, isCache: false, (EventInstance sound) =>
		{
			if (track == AudioEvents.sfx_guangbocaoX6_sfx)
			{
				sound.setPitch(1.015625f);
				if (elapsed > 0.0)
				{
					sound.setParameterByName("X6Clarity", Mathf.Clamp01((float)(elapsed / 5.0)), ignoreseekspeed: true);
					sound.setTimelinePosition((int)(elapsed * 1.015625 * 1000.0));
				}
			}
			sound.setPaused(paused);
		});
	}

	private void InterruptShowtimeMusic()
	{
		if (!(_playingShowtimeStart < 0.0))
		{
			StopShowtimeMusic();
			if (MonoSingletonT<AudioManager>.IsSingletonActive())
			{
				MonoSingletonT<AudioManager>.Instance.ReleaseInterruptedShowtime(base.owner?.gameObject);
			}
		}
	}

	private void StopShowtimeMusic(bool fadeOut = true)
	{
		Stop(_introTail);
		Stop(_showtimeSound);
		_introTail = null;
		_showtimeSound = null;
		_playingShowtimeStart = -1.0;
		void Stop(EventInstance? instance)
		{
			if (instance.HasValue)
			{
				EventInstance valueOrDefault = instance.GetValueOrDefault();
				if (valueOrDefault.isValid())
				{
					if (fadeOut && MonoSingletonT<AudioManager>.IsSingletonActive())
					{
						MonoSingletonT<AudioManager>.Instance.FadeOutShowtime(valueOrDefault);
					}
					else
					{
						valueOrDefault.stop(FMOD.Studio.STOP_MODE.IMMEDIATE);
					}
				}
			}
		}
	}

	private void Publish()
	{
		_state.revision++;
		_state.studentUID = base.owner.UID;
		if (NetRuntime.IsServer)
		{
			MonoSingletonT<RoomManager>.Instance.GetUnitMessageHandler().OnRadioExercisePoseRequest(null, _state);
		}
		else if (NetworkClient.isConnected && NetworkClient.connection.isAuthenticated)
		{
			MonoSingletonT<RoomManager>.Instance.SendToServer(_state);
		}
	}

	internal void Receive(RadioExercisePoseState state)
	{
		if (IsPoseOwner)
		{
			return;
		}
		RadioExerciseComponent current = RadioExerciseComponent.Current;
		if (current == null || current.LayoutUID != state.layoutUID || current.Round != state.round)
		{
			return;
		}
		if (_state.layoutUID != state.layoutUID || _state.round != state.round || state.generation > _state.generation)
		{
			ResetRound(state.layoutUID, state.round);
		}
		_received = true;
		if (state.generation >= _state.generation && (state.generation > _state.generation || state.revision >= _state.revision))
		{
			if (state.showtimeEnd > 0.0 && (_state.showtimeEnd <= 0.0 || state.trickStart != _state.trickStart))
			{
				_rewardSampleTime = state.trickStart;
			}
			else if (state.participating && state.showtimeEnd <= 0.0 && _state.showtimeEnd > 0.0)
			{
				SettleShowtime(current, RadioExerciseComponent.ClockTime);
			}
			if (!state.participating)
			{
				InterruptShowtimeMusic();
			}
			else if (state.showtimeEnd <= 0.0 && _state.showtimeEnd > 0.0)
			{
				StopShowtimeMusic();
			}
			_state = state;
			if (!state.participating)
			{
				_pose.Hide();
			}
		}
	}

	public override void OnBindObj(ObjectModel obj)
	{
		_pose.Bind(base.owner.GetComponent<AnimationComponent>()?.animator);
	}

	public override void OnDisBindObj(ObjectModel obj)
	{
		StopShowtimeMusic();
		_pose.Bind(null);
	}

	public override void OnPassive()
	{
		if (MonoSingletonT<RoomManager>.IsSingletonActive() && MonoSingletonT<NetManager>.IsSingletonActive() && NetRuntime.IsServer)
		{
			MonoSingletonT<RoomManager>.Instance.GetUnitMessageHandler()?.ForgetRadioExercisePose(base.owner.UID);
		}
		ResetRound(0uL, 0);
	}

	public override void OnRecycle()
	{
		ResetRound(0uL, 0);
		_pose.Bind(null);
		base.owner = null;
	}

	private void ResetRound(ulong layoutUID, int round)
	{
		_localIntroStart = double.PositiveInfinity;
		StopShowtimeMusic();
		_pose.Hide();
		_state = new RadioExercisePoseState
		{
			layoutUID = layoutUID,
			round = round
		};
		_received = false;
		_interruptedGeneration = null;
		_rewardSampleTime = 0.0;
		_nextQuery = 0f;
	}

	public override void OnUpdate(float dt)
	{
		RadioExerciseComponent current = RadioExerciseComponent.Current;
		(int, int, double, double) tuple = current?.GetPoseSample() ?? default((int, int, double, double));
		var (num, _, _, _) = tuple;
		if (num == 0)
		{
			if (_state.round != 0)
			{
				ResetRound(0uL, 0);
			}
			return;
		}
		if (_state.layoutUID != current.LayoutUID || _state.round != num)
		{
			ResetRound(current.LayoutUID, num);
		}
		if (!_received && Time.unscaledTime >= _nextQuery && !IsPoseOwner)
		{
			Query();
		}
		if (!IsParticipating)
		{
			return;
		}
		RadioExerciseSetting setting = current.Setting;
		double item = tuple.Item3;
		double item2 = tuple.Item4;
		if (item2 < 0.0 || PoseBlocked)
		{
			if (!IsPoseOwner && _state.showtimeEnd > item)
			{
				_interruptedGeneration = _state.generation;
			}
			InterruptShowtimeMusic();
			_pose.Hide();
			return;
		}
		if (_state.showtimeEnd > item && _interruptedGeneration != _state.generation)
		{
			UpdateShowtimeMusic(item);
		}
		else if (_playingShowtimeStart >= 0.0)
		{
			StopShowtimeMusic();
		}
		if (_state.showtimeEnd > 0.0)
		{
			SettleShowtime(current, item);
		}
		bool flag = IsPlayingTrick(item);
		if (!flag)
		{
			StudentCrawlComponent component = base.owner.GetComponent<StudentCrawlComponent>();
			if (component != null && component.IsCrawling)
			{
				_pose.Hide();
				return;
			}
		}
		_pose.Sample(base.owner, setting, tuple.Item2, item2, _state.poseOffsetSeconds, flag ? _state.trickPose : 0, _state.trickStart);
	}

	private void SettleShowtime(RadioExerciseComponent exercise, double now)
	{
		if (!NetRuntime.IsServer || exercise == null || exercise.LayoutUID != _state.layoutUID || _interruptedGeneration == _state.generation || MonoSingletonT<ClassroomManager>.Instance.PhaseClockPaused)
		{
			return;
		}
		double num = Math.Min(now, _state.showtimeEnd);
		if (!(num <= _rewardSampleTime))
		{
			double rewardSampleTime = _rewardSampleTime;
			_rewardSampleTime = num;
			int num2 = RadioExerciseTimeline.CountShowtimeTicks(exercise.GetMusicBeat(rewardSampleTime), exercise.GetMusicBeat(num));
			if (num2 > 0)
			{
				MonoSingletonT<RoomManager>.Instance.GetClassroomMessageHandler().AwardRadioExerciseShowtime(base.owner.UID, exercise.LayoutUID, num2);
			}
		}
	}

	private void Query()
	{
		_nextQuery = Time.unscaledTime + 2f;
		RadioExercisePoseQuery_C2S radioExercisePoseQuery_C2S = new RadioExercisePoseQuery_C2S
		{
			studentUID = base.owner.UID,
			layoutUID = _state.layoutUID,
			round = _state.round
		};
		if (NetRuntime.IsServer)
		{
			MonoSingletonT<RoomManager>.Instance.GetUnitMessageHandler().OnRadioExercisePoseQuery(null, radioExercisePoseQuery_C2S);
		}
		else if (NetworkClient.isConnected && NetworkClient.connection.isAuthenticated)
		{
			MonoSingletonT<RoomManager>.Instance.SendToServer(radioExercisePoseQuery_C2S);
		}
	}
}
