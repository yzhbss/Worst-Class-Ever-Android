using UnityEngine;

public class StudentRadioExerciseComponent : UnitComponent, IPlayerInputContext
{
	private static readonly (AudioEvents original, AudioEvents alternate)[] ComboSounds = new (AudioEvents, AudioEvents)[5]
	{
		(AudioEvents.sfx_guangbocaoX1_sfx, AudioEvents.sfx_guangbocaoX1new_sfx),
		(AudioEvents.sfx_guangbocaoX2_sfx, AudioEvents.sfx_guangbocaoX2new_sfx),
		(AudioEvents.sfx_guangbocaoX3_sfx, AudioEvents.sfx_guangbocaoX3new_sfx),
		(AudioEvents.sfx_guangbocaoX4_sfx, AudioEvents.sfx_guangbocaoX4new_sfx),
		(AudioEvents.sfx_guangbocaoX5_sfx, AudioEvents.sfx_guangbocaoX5new_sfx)
	};

	private StudentRadioExercisePoseComponent mPose;

	private RadioExerciseTimeline mSaved;

	private ulong mLayoutUID;

	private uint mPhaseSequence;

	private uint mSeekSequence;

	private int mRound;

	private int mGeneration;

	private bool mModelBound;

	private int mRewardQueryQuestion;

	private float mRewardQueryRetryAt;

	internal static bool DebugUseNewComboSounds { get; set; }

	public RadioExerciseTimeline Timeline { get; private set; }

	internal RadioExerciseTimeline HudTimeline => Timeline;

	public int Round => mRound;

	public bool IsParticipating => Timeline?.CanSubmit ?? false;

	public static AudioEvents GetComboSound(int tier)
	{
		(AudioEvents, AudioEvents) tuple = ComboSounds[tier - 1];
		if (!DebugUseNewComboSounds)
		{
			return tuple.Item1;
		}
		return tuple.Item2;
	}

	public override void OnActive()
	{
		mPose = base.owner.GetComponent<StudentRadioExercisePoseComponent>();
	}

	public override void OnBindObj(ObjectModel obj)
	{
		mModelBound = true;
	}

	public override void OnDisBindObj(ObjectModel obj)
	{
		mModelBound = false;
		Suspend();
	}

	public override void OnPassive()
	{
		ResetRound();
	}

	public override void OnRecycle()
	{
		ResetRound();
		mModelBound = false;
		mGeneration = 0;
		mPose = null;
		base.owner = null;
	}

	public override void OnUpdate(float dt)
	{
		UpdateParticipation(RadioExerciseComponent.ClockTime);
	}

	private void UpdateParticipation(double now)
	{
		RadioExerciseComponent current = RadioExerciseComponent.Current;
		if (current == null || base.owner == null || !base.owner.isLocalPlayer || !base.owner.IsStudent)
		{
			Suspend();
			return;
		}
		ClassroomManager instance = MonoSingletonT<ClassroomManager>.Instance;
		int round = current.Round;
		if (current.LayoutUID != mLayoutUID || instance.PhaseSequence != mPhaseSequence)
		{
			ResetRound();
			mLayoutUID = current.LayoutUID;
			mPhaseSequence = instance.PhaseSequence;
		}
		if (mSeekSequence != instance.PhaseSeekSequence)
		{
			Interrupt();
		}
		mRound = round;
		mSeekSequence = instance.PhaseSeekSequence;
		IPlayerInputContext playerInputContext = MonoSingletonT<InputManager>.Instance.PlayerInputContext;
		if (mModelBound && base.owner.transform != null && current.Contains(base.owner.Position) && !base.owner.IsDead && !base.owner.IsStun && !base.owner.BodyActionsBlocked && !base.owner.IsCarryingWithPliers && base.owner.GetComponent<BeCatchedComponent>()?.catcher == null && !base.owner.IsSitting && !base.owner.IsOnBed && base.owner.GetComponent<StudentSportsComponent>()?.Equipment == null)
		{
			InputComponent component = base.owner.GetComponent<InputComponent>();
			if ((component == null || !component.IsControlLocked) && (playerInputContext == null || playerInputContext == this) && round != 0 && instance.curState == EClassroomState.Classing && current.TryGetRoundStartOffset(round, out var firstBeatOffset, out var seed) && !(now < firstBeatOffset - current.Setting.BeatSeconds) && !(now >= RadioExerciseComponent.EndTime))
			{
				bool isParticipating = IsParticipating;
				if (mSaved == null)
				{
					mSaved = new RadioExerciseTimeline(current.Setting, firstBeatOffset, RadioExerciseComponent.EndTime, seed, mLayoutUID, base.owner.UID, AddQuestionScore, current);
				}
				Timeline = mSaved;
				if (!Timeline.RewardKnown && (mRewardQueryQuestion != Timeline.QuestionNumber || Time.unscaledTime >= mRewardQueryRetryAt))
				{
					mRewardQueryQuestion = Timeline.QuestionNumber;
					mRewardQueryRetryAt = Time.unscaledTime + 1f;
					RadioExerciseRewardQuery_C2S radioExerciseRewardQuery_C2S = new RadioExerciseRewardQuery_C2S
					{
						layoutUID = mLayoutUID,
						phaseSequence = instance.PhaseSequence,
						question = mRewardQueryQuestion
					};
					if (NetRuntime.IsServer)
					{
						MonoSingletonT<RoomManager>.Instance.GetClassroomMessageHandler().OnRadioExerciseRewardQuery(null, radioExerciseRewardQuery_C2S);
					}
					else
					{
						MonoSingletonT<RoomManager>.Instance.SendToServer(radioExerciseRewardQuery_C2S);
					}
				}
				bool isShowtime = Timeline.IsShowtime;
				Timeline.Advance(now);
				if (isShowtime && !Timeline.IsShowtime)
				{
					mPose?.ExitShowtime();
				}
				if (!Timeline.IsShowtime)
				{
					ReleaseShowtimeInput();
				}
				if (!isParticipating && IsParticipating)
				{
					mPose?.BeginParticipation(mLayoutUID, round, ++mGeneration);
					MonoSingletonT<InputManager>.Instance.RefreshRadioExerciseBindings();
				}
				return;
			}
		}
		Suspend();
	}

	public void Interrupt()
	{
		mSaved?.ResetAfterCapture();
		Suspend();
	}

	private void Suspend()
	{
		if (Timeline != null)
		{
			ReleaseShowtimeInput();
			Timeline.EndShowtime();
			Timeline = null;
			mPose?.EndParticipation();
			if (MonoSingletonT<InputManager>.IsSingletonActive())
			{
				MonoSingletonT<InputManager>.Instance.RefreshRadioExerciseBindings();
			}
		}
	}

	private void ResetRound()
	{
		Suspend();
		mSaved = null;
		mRound = 0;
		mLayoutUID = 0uL;
		mRewardQueryQuestion = 0;
	}

	internal void ApplyReward(RadioExerciseRewardOffer_S2C offer)
	{
		if (offer.layoutUID == mLayoutUID && offer.phaseSequence == mPhaseSequence && offer.phaseSequence == MonoSingletonT<ClassroomManager>.Instance.PhaseSequence)
		{
			mSaved?.ApplyReward(offer);
		}
	}

	private void ReleaseShowtimeInput()
	{
		if (MonoSingletonT<InputManager>.IsSingletonActive() && MonoSingletonT<InputManager>.Instance.PlayerInputContext == this)
		{
			MonoSingletonT<InputManager>.Instance.PlayerInputContext = null;
			base.owner?.GetComponent<InputComponent>()?.BlockHeldRadioExerciseJump();
		}
	}

	bool IPlayerInputContext.HandleButton(eCmdType command, eClickType click)
	{
		if (command == eCmdType.ThrowItem && click == eClickType.Down)
		{
			Timeline?.RequestShowtimeReturn(RadioExerciseComponent.ClockTime, CameraComponent.ShowtimeReturnDuration);
			mPose?.ExitShowtime();
			return true;
		}
		if (command != eCmdType.Menu && command != eCmdType.MicroActive && command != eCmdType.ShowCursor && command != eCmdType.UIEscape && command != eCmdType.UISubmit && command != eCmdType.UIHorizontal)
		{
			return command != eCmdType.UIVertical;
		}
		return false;
	}

	void IPlayerInputContext.HandleAxis(eCmdType command, float delta)
	{
		if (command == eCmdType.MoveForward || command == eCmdType.MoveBack || command == eCmdType.MoveLeft || command == eCmdType.MoveRight)
		{
			MsgCenter.Broadcast(150, command, delta);
		}
	}

	private void AddQuestionScore(float score, int question)
	{
		if (base.IsActive && base.owner.isLocalPlayer && RadioExerciseComponent.Current?.LayoutUID == mLayoutUID && MonoSingletonT<ClassroomManager>.Instance.curState == EClassroomState.Classing)
		{
			MonoSingletonT<ClassroomManager>.Instance.AddTrickCount(base.owner.UID, score, applyScoreMultiplier: false, mLayoutUID, question);
		}
	}

	public bool HandleInput(eCmdType command)
	{
		double clockTime = RadioExerciseComponent.ClockTime;
		UpdateParticipation(clockTime);
		RadioExerciseTimeline timeline = Timeline;
		if (timeline == null || !timeline.CanSubmit || !Application.isFocused)
		{
			return false;
		}
		if (timeline.IsShowtime || MonoSingletonT<ClassroomManager>.Instance.PhaseClockPaused)
		{
			return true;
		}
		if (command == eCmdType.Jump)
		{
			if (!timeline.Submit(clockTime) || Timeline != timeline)
			{
				return true;
			}
			bool flag = timeline.LastGrade != ERadioExerciseGrade.Miss;
			if (flag && !timeline.IsShowtime && timeline.SuccessStreak == 5)
			{
				timeline.BeginShowtime(clockTime, StudentRadioExercisePoseComponent.ShowtimeMusicDelay(), StudentRadioExercisePoseComponent.ShowtimeMusicDuration());
				mPose?.SetShowtime(timeline);
				base.owner.GetComponent<InputComponent>()?.CancelExpressionWheel();
				MonoSingletonT<InputManager>.Instance.BeginRadioExerciseShowtime(this);
			}
			else
			{
				if (flag)
				{
					mPose?.PlayTrick(clockTime);
				}
				MonoSingletonT<AudioManager>.Instance.PlayOneShot(flag ? GetComboSound(timeline.ComboTier) : AudioEvents.sfx_guangbocaoFailure_sfx);
			}
		}
		else
		{
			bool? flag2 = timeline.PressArrow((int)(command - 75));
			if (flag2.HasValue)
			{
				MonoSingletonT<AudioManager>.Instance.PlayOneShot(flag2.Value ? AudioEvents.sfx_guangbocaoPresskey_sfx : AudioEvents.sfx_guangbocaoPressFailure_sfx);
			}
		}
		return true;
	}
}
