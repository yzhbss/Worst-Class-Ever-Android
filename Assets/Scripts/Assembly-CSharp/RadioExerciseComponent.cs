using System;
using System.Collections.Generic;
using FMOD;
using FMOD.Studio;
using UnityEngine;

public class RadioExerciseComponent : UnitComponent
{
	private static RadioExerciseComponent bound;

	private RadioExerciseAreaConfig area;

	private readonly Dictionary<ulong, int> npcFormations = new Dictionary<ulong, int>();

	private readonly HashSet<int> reservedPoints = new HashSet<int>();

	private Vector3[] formationPositions = Array.Empty<Vector3>();

	private float[] playerFormationDistances = Array.Empty<float>();

	private float lastFormationSampleTime = float.NegativeInfinity;

	private int lastFormationSampleFrame = -1;

	private uint audioSeekSequence;

	private int audioRound;

	private int lastClick;

	private AudioEvents playingTrack;

	private EventInstance trackInstance;

	private RadioExercisePrankTrack playingPrank;

	private double trackStartTime;

	private bool trackPaused;

	private bool broadcastStarted;

	private AutoSyncObject speakerModel;

	private RadioExercisePrankTrack selectedPrank;

	private bool trackDirty;

	private int poseFrame = -1;

	private uint posePhase;

	private uint poseSeek;

	private bool posePaused;

	private (int round, int seed, double now, double beat) poseSample;

	internal bool IsPlayingPrankMusic => playingPrank != null;

	public static RadioExerciseComponent Current
	{
		get
		{
			if (bound?.area == null || !bound.IsActive || !MonoSingletonT<ClassroomManager>.IsSingletonActive())
			{
				return null;
			}
			ClassroomManager instance = MonoSingletonT<ClassroomManager>.Instance;
			if (instance.RadioExerciseLayoutUID == bound.LayoutUID)
			{
				EClassroomState curState = instance.curState;
				if (curState == EClassroomState.Prepare || curState == EClassroomState.Classing)
				{
					return bound;
				}
			}
			return null;
		}
	}

	public RadioExerciseSetting Setting { get; private set; }

	internal Transform MusicSpeaker => area.musicSpeaker;

	public ulong LayoutUID => base.owner.UID;

	public static double ClockTime
	{
		get
		{
			if (!MonoSingletonT<ClassroomManager>.IsSingletonActive())
			{
				return 0.0;
			}
			return MonoSingletonT<ClassroomManager>.Instance.RadioExerciseElapsedSeconds;
		}
	}

	internal static double EndTime => ConfigManager.RadioExerciseSetting.startSeconds + (MonoSingletonT<ClassroomManager>.Instance.classing ? MonoSingletonT<ClassroomManager>.Instance.ClassDuration : ((float)SingletonT<RoomRuleDataManager>.Instance.GetCurrentIntValue(ERoomRuleId.ClassDuration)));

	public int Round => GetRoundAt(ClockTime);

	internal bool IsRoundInProgress
	{
		get
		{
			double clockTime = ClockTime;
			if (GetRoundAt(clockTime) > 0)
			{
				return clockTime >= Setting.FirstBeatSeconds;
			}
			return false;
		}
	}

	public int ScheduledRounds
	{
		get
		{
			if (Current != this || !MonoSingletonT<ClassroomManager>.Instance.HasRadioExerciseSchedule)
			{
				return 0;
			}
			return 1;
		}
	}

	public double FirstBeatTime
	{
		get
		{
			if (!TryGetRound(Round, out var firstBeatTime, out var _))
			{
				return 0.0;
			}
			return firstBeatTime;
		}
	}

	internal double FirstBeatOffset
	{
		get
		{
			if (!TryGetRoundStartOffset(Round, out var firstBeatOffset, out var _))
			{
				return 0.0;
			}
			return firstBeatOffset;
		}
	}

	public int Seed
	{
		get
		{
			if (!TryGetRoundStartOffset(Round, out var _, out var seed))
			{
				return 0;
			}
			return seed;
		}
	}

	private double IntroDuration
	{
		get
		{
			if (Setting.introMusic == AudioEvents.None)
			{
				return 0.0;
			}
			return (double)Setting.introMusicDurationMs / 1000.0;
		}
	}

	private double MainDuration => (double)Setting.musicDurationMs / 1000.0 - IntroDuration;

	internal static void SpeakerChanged(Transform speaker, RadioExercisePrankTrack prank)
	{
		if (!(bound?.speakerModel == null) && !(bound.speakerModel.transform != speaker))
		{
			bound.selectedPrank = prank;
			bound.trackDirty = true;
		}
	}

	internal (int round, int seed, double now, double beat) GetPoseSample()
	{
		ClassroomManager instance = MonoSingletonT<ClassroomManager>.Instance;
		if (poseFrame == Time.frameCount && posePhase == instance.PhaseSequence && poseSeek == instance.PhaseSeekSequence && posePaused == instance.PhaseClockPaused)
		{
			return poseSample;
		}
		double clockTime = ClockTime;
		int roundAt = GetRoundAt(clockTime);
		TryGetRoundStartOffset(roundAt, out var _, out var seed);
		poseFrame = Time.frameCount;
		posePhase = instance.PhaseSequence;
		poseSeek = instance.PhaseSeekSequence;
		posePaused = instance.PhaseClockPaused;
		poseSample = (round: roundAt, seed: seed, now: clockTime, beat: (roundAt == 0) ? 0.0 : GetMusicBeat(clockTime));
		return poseSample;
	}

	public bool Contains(Vector3 feet)
	{
		if (area != null)
		{
			return area.Contains(feet);
		}
		return false;
	}

	internal bool IsInExerciseArea(Unit player)
	{
		if (player.IsStudent)
		{
			return Contains(player.Position);
		}
		return false;
	}

	internal bool IsActiveExerciseAreaAt(Vector3 feet)
	{
		if (ScheduledRounds != 0 && ClockTime < EndTime)
		{
			return Contains(feet);
		}
		return false;
	}

	internal float ExitFraction(Vector3 inside, Vector3 outside)
	{
		return area.ExitFraction(inside, outside);
	}

	internal bool TryGetNpcFormation(ulong npcUID, out Transform point)
	{
		point = null;
		Transform[] array = ((area != null) ? area.formationPoints : null);
		if (npcUID == 0L || Current != this || !NetRuntime.IsServer || array == null || array.Length == 0)
		{
			return false;
		}
		if (npcFormations.TryGetValue(npcUID, out var value))
		{
			if (value < array.Length && array[value] != null)
			{
				point = array[value];
				return true;
			}
			ReleaseNpcFormation(npcUID);
		}
		if (npcFormations.Count >= array.Length)
		{
			return false;
		}
		int num = UnityEngine.Random.Range(0, array.Length);
		for (int i = 0; i < array.Length; i++)
		{
			value = (num + i) % array.Length;
			if (array[value] != null && !reservedPoints.Contains(value))
			{
				npcFormations.Add(npcUID, value);
				reservedPoints.Add(value);
				point = array[value];
				return true;
			}
		}
		return false;
	}

	internal bool TryGetWalkingNpcFormation(ulong npcUID, Vector3 position, StudentNPCBehaviorPool pool, bool verifyArrival, out Transform point)
	{
		point = null;
		if (!TryGetNpcFormation(npcUID, out var point2))
		{
			return false;
		}
		Transform[] formationPoints = area.formationPoints;
		float num = ((pool != null) ? pool.RadioExerciseOccupancyCheckInterval : 0.5f);
		float num2 = ((pool != null) ? pool.RadioExerciseOccupancyRadius : 0.45f);
		float num3 = num2 * num2;
		if (playerFormationDistances.Length != formationPoints.Length || Time.time - lastFormationSampleTime >= num)
		{
			SampleFormationOccupancy(formationPoints);
		}
		int num4 = npcFormations[npcUID];
		bool flag = playerFormationDistances[num4] <= num3;
		if (verifyArrival)
		{
			bool flag2 = IsFormationOccupiedAtArrival(formationPoints, num4, num3);
			if (flag2 != flag || (flag2 && lastFormationSampleFrame != Time.frameCount))
			{
				SampleFormationOccupancy(formationPoints);
			}
			flag = flag2;
		}
		if (!flag)
		{
			point = point2;
			return true;
		}
		int num5 = -1;
		float num6 = float.PositiveInfinity;
		for (int i = 0; i < formationPoints.Length; i++)
		{
			if (!(formationPoints[i] == null) && !(playerFormationDistances[i] <= num3) && !reservedPoints.Contains(i))
			{
				float sqrMagnitude = (formationPositions[i] - position).sqrMagnitude;
				if (sqrMagnitude < num6)
				{
					num5 = i;
					num6 = sqrMagnitude;
				}
			}
		}
		if (num5 < 0)
		{
			return false;
		}
		reservedPoints.Remove(num4);
		reservedPoints.Add(num5);
		npcFormations[npcUID] = num5;
		point = formationPoints[num5];
		return true;
	}

	private void SampleFormationOccupancy(Transform[] points)
	{
		lastFormationSampleTime = Time.time;
		lastFormationSampleFrame = Time.frameCount;
		if (playerFormationDistances.Length != points.Length)
		{
			playerFormationDistances = new float[points.Length];
		}
		Array.Fill(playerFormationDistances, float.PositiveInfinity);
		Room room = (MonoSingletonT<RoomManager>.IsSingletonActive() ? MonoSingletonT<RoomManager>.Instance.CurrentRoom : null);
		if (room == null)
		{
			return;
		}
		foreach (Unit value in room.GetPlayers().Values)
		{
			if (CanOccupyFormation(value))
			{
				int num = FindNearestPlayerFormation(points, value.Position, out var distance);
				if (num >= 0)
				{
					playerFormationDistances[num] = Mathf.Min(playerFormationDistances[num], distance);
				}
			}
		}
	}

	private bool IsFormationOccupiedAtArrival(Transform[] points, int target, float radiusSqr)
	{
		Room room = (MonoSingletonT<RoomManager>.IsSingletonActive() ? MonoSingletonT<RoomManager>.Instance.CurrentRoom : null);
		if (room == null)
		{
			return false;
		}
		foreach (Unit value in room.GetPlayers().Values)
		{
			if (CanOccupyFormation(value))
			{
				Vector3 position = value.Position;
				if (PlayerFormationDistanceSqr(formationPositions[target], position) <= radiusSqr && FindNearestPlayerFormation(points, position, out var _) == target)
				{
					return true;
				}
			}
		}
		return false;
	}

	private static bool CanOccupyFormation(Unit player)
	{
		if (player != null && player.isPlayer && player.isActived && !player.IsDead && player.transform != null)
		{
			return player.gameObject.activeInHierarchy;
		}
		return false;
	}

	private int FindNearestPlayerFormation(Transform[] points, Vector3 feet, out float distance)
	{
		distance = float.PositiveInfinity;
		int result = -1;
		for (int i = 0; i < points.Length; i++)
		{
			if (!(points[i] == null))
			{
				float num = PlayerFormationDistanceSqr(formationPositions[i], feet);
				if (num < distance)
				{
					result = i;
					distance = num;
				}
			}
		}
		return result;
	}

	private static float PlayerFormationDistanceSqr(Vector3 point, Vector3 feet)
	{
		Vector3 vector = feet - point;
		if (!(Mathf.Abs(vector.y) <= 0.75f))
		{
			return float.PositiveInfinity;
		}
		return vector.x * vector.x + vector.z * vector.z;
	}

	internal void ReleaseNpcFormation(ulong npcUID)
	{
		if (npcFormations.Remove(npcUID, out var value))
		{
			reservedPoints.Remove(value);
		}
	}

	public bool TryGetRound(int round, out double firstBeatTime, out int seed)
	{
		firstBeatTime = 0.0;
		if (!TryGetRoundStartOffset(round, out var firstBeatOffset, out seed) || ClockTime < GetLeadStartOffset())
		{
			seed = 0;
			return false;
		}
		firstBeatTime = NetRuntime.SessionTime + (firstBeatOffset - ClockTime);
		return true;
	}

	internal bool TryGetRoundStartOffset(int round, out double firstBeatOffset, out int seed)
	{
		firstBeatOffset = 0.0;
		seed = 0;
		if (round < 1 || round > ScheduledRounds)
		{
			return false;
		}
		firstBeatOffset = Setting.FirstBeatSeconds;
		seed = ((int)LayoutUID ^ (int)(LayoutUID >> 32) ^ Setting.chartId) * 397 + round;
		return true;
	}

	private double GetLeadStartOffset()
	{
		return Math.Max(0.0, Setting.FirstBeatSeconds - Setting.LeadSeconds);
	}

	private int GetRoundAt(double now)
	{
		if (ScheduledRounds == 0 || !(now >= GetLeadStartOffset()) || !(now < EndTime))
		{
			return 0;
		}
		return 1;
	}

	public override void OnBindObj(ObjectModel obj)
	{
		Setting = ConfigManager.RadioExerciseSetting;
		area = obj.GetComponent<RadioExerciseAreaConfig>();
		if (area != null)
		{
			Transform[] formationPoints = area.formationPoints;
			if (formationPoints != null)
			{
				formationPositions = new Vector3[formationPoints.Length];
				for (int i = 0; i < formationPoints.Length; i++)
				{
					if (formationPoints[i] != null)
					{
						formationPositions[i] = formationPoints[i].position;
					}
				}
			}
		}
		if (area != null && Setting != null)
		{
			speakerModel = ((MusicSpeaker != null) ? MusicSpeaker.GetComponent<AutoSyncObject>() : null);
			bound = this;
			selectedPrank = ((!(speakerModel != null) || speakerModel.UID == 0L) ? null : MonoSingletonT<UnitManager>.Instance.GetUnitByUID(speakerModel.UID)?.GetComponent<PlaygroundBroadcastComponent>()?.ExercisePrankTrack);
			trackDirty = true;
			poseFrame = -1;
			if (area.positionHint != null)
			{
				area.positionHint.gameObject.SetActive(value: false);
			}
		}
	}

	public override void OnUpdate(float dt)
	{
		double clockTime = ClockTime;
		int roundAt = GetRoundAt(clockTime);
		if (!MonoSingletonT<AudioManager>.IsSingletonActive())
		{
			return;
		}
		uint num = ((roundAt != 0) ? MonoSingletonT<ClassroomManager>.Instance.PhaseSeekSequence : 0u);
		if (roundAt != audioRound || num != audioSeekSequence)
		{
			StopRoundAudio();
			audioRound = roundAt;
			audioSeekSequence = num;
		}
		if (!TryGetRoundStartOffset(roundAt, out var firstBeatOffset, out var _))
		{
			return;
		}
		bool phaseClockPaused = MonoSingletonT<ClassroomManager>.Instance.PhaseClockPaused;
		if (trackPaused != phaseClockPaused && playingTrack != AudioEvents.None && trackInstance.setPaused(phaseClockPaused) == RESULT.OK)
		{
			trackPaused = phaseClockPaused;
		}
		if (phaseClockPaused)
		{
			return;
		}
		double num2 = clockTime - firstBeatOffset;
		if (Setting.music != AudioEvents.None && Setting.musicDurationMs > 0)
		{
			if ((trackDirty || playingTrack == Setting.introMusic) && clockTime >= Setting.TrackStartSeconds)
			{
				UpdateTrack(clockTime);
			}
		}
		else if (num2 >= 0.0 && Setting.testBeat != AudioEvents.None)
		{
			int num3 = 1 + (int)Math.Floor(num2 / Setting.BeatSeconds);
			if (num3 != lastClick)
			{
				lastClick = num3;
				MonoSingletonT<AudioManager>.Instance.PlayOneShot(Setting.testBeat);
			}
		}
	}

	private void UpdateTrack(double now)
	{
		RadioExercisePrankTrack radioExercisePrankTrack = selectedPrank;
		AudioEvents audioEvents = radioExercisePrankTrack?.music ?? Setting.music;
		if (radioExercisePrankTrack == null && Setting.introMusic != AudioEvents.None)
		{
			PLAYBACK_STATE state;
			if (!broadcastStarted)
			{
				audioEvents = Setting.introMusic;
			}
			else if (playingTrack == Setting.introMusic && trackInstance.getPlaybackState(out state) == RESULT.OK && (state == PLAYBACK_STATE.STARTING || state == PLAYBACK_STATE.PLAYING || state == PLAYBACK_STATE.SUSTAINING))
			{
				return;
			}
		}
		if (playingTrack == audioEvents)
		{
			trackDirty = false;
			return;
		}
		StopTrack();
		Vector3 position = ((MusicSpeaker != null) ? MusicSpeaker.position : base.owner.Position);
		float rate = PlaybackRate(radioExercisePrankTrack);
		EventInstance? eventInstance = MonoSingletonT<AudioManager>.Instance.Play(audioEvents, position, new PlaySoundRequest
		{
			UserUID = LayoutUID
		}, isCache: true, (rate != 1f) ? ((Action<EventInstance>)((EventInstance sound) =>
		{
			sound.setPitch(rate);
		})) : null);
		if (eventInstance.HasValue && eventInstance.Value.isValid())
		{
			trackInstance = eventInstance.Value;
			playingTrack = audioEvents;
			playingPrank = radioExercisePrankTrack;
			trackStartTime = now;
			broadcastStarted = true;
			trackDirty = false;
		}
	}

	private static double CompletedMusicLoops(double time, double start, double duration)
	{
		if (!(duration > 0.0))
		{
			return 0.0;
		}
		return Math.Floor(Math.Max(0.0, time - start) / duration);
	}

	private float PlaybackRate(RadioExercisePrankTrack track)
	{
		if (track == null || !(track.bpm > 0f))
		{
			return 1f;
		}
		return (float)(60.0 / ((double)track.bpm * Setting.BeatSeconds));
	}

	internal double GetMusicBeat(double now)
	{
		RadioExercisePrankTrack radioExercisePrankTrack = playingPrank;
		if (playingTrack == AudioEvents.None || playingTrack == Setting.introMusic)
		{
			return (now - Setting.FirstBeatSeconds) / Setting.BeatSeconds;
		}
		double num = PlaybackRate(radioExercisePrankTrack);
		double num2 = trackStartTime + ((radioExercisePrankTrack != null) ? ((double)radioExercisePrankTrack.firstBeatSeconds / num) : ((double)Setting.firstBeatOffsetMs / 1000.0 - IntroDuration));
		double num3 = now - num2;
		double beatSeconds = Setting.BeatSeconds;
		double num4 = 8.0 * Math.Round((num2 - Setting.FirstBeatSeconds) / (8.0 * beatSeconds)) + num3 / beatSeconds;
		if (num3 < 0.0)
		{
			return num4;
		}
		double num5 = ((radioExercisePrankTrack != null) ? ((double)radioExercisePrankTrack.loopSeconds / num) : MainDuration);
		if (num5 <= 0.0)
		{
			return num4;
		}
		double num6 = CompletedMusicLoops(now - trackStartTime, (double)(radioExercisePrankTrack?.loopStartSeconds ?? 0f) / num, num5);
		double num7 = num5 / beatSeconds;
		return num4 + num6 * (8.0 * Math.Round(num7 / 8.0) - num7);
	}

	private void StopTrack()
	{
		poseFrame = -1;
		trackDirty = true;
		if (playingTrack != AudioEvents.None && base.owner != null && MonoSingletonT<AudioManager>.IsSingletonActive())
		{
			MonoSingletonT<AudioManager>.Instance.StopAudio(playingTrack, LayoutUID, STOP_MODE.IMMEDIATE);
		}
		playingTrack = AudioEvents.None;
		trackInstance = default;
		playingPrank = null;
		trackPaused = false;
	}

	private void StopRoundAudio()
	{
		StopTrack();
		broadcastStarted = false;
		audioRound = (lastClick = 0);
	}

	private void Unbind()
	{
		StopRoundAudio();
		if (area != null && area.positionHint != null)
		{
			area.positionHint.gameObject.SetActive(value: false);
		}
		if (bound == this)
		{
			bound = null;
		}
		speakerModel = null;
		selectedPrank = null;
		area = null;
		Setting = null;
		audioSeekSequence = 0u;
		formationPositions = Array.Empty<Vector3>();
		playerFormationDistances = Array.Empty<float>();
		lastFormationSampleTime = float.NegativeInfinity;
		lastFormationSampleFrame = -1;
	}

	public override void OnDisBindObj(ObjectModel obj)
	{
		Unbind();
	}

	public override void OnPassive()
	{
		npcFormations.Clear();
		reservedPoints.Clear();
		Unbind();
	}

	public override void OnRecycle()
	{
		npcFormations.Clear();
		reservedPoints.Clear();
		Unbind();
		base.owner = null;
	}
}
