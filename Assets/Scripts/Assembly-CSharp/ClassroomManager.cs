using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Cysharp.Threading.Tasks;
using Mirror;
using Unity.AI.Navigation;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using cfg;

public class ClassroomManager : MonoSingletonT<ClassroomManager>
{
	private sealed class RoundPlacement
	{
		public int slot;

		public int teacherCount = 1;

		public Vector3 rotation;

		public bool playerReady;

		public ulong hiddenTeacherUID;

		public ulong sentToUID;
	}

	private const double CleaningGroundBudgetSeconds = 0.001;

	private static readonly ProfilerMarker ExteriorGroundMarker = new ProfilerMarker("Cleaning.ValidateExteriorGround");

	private static readonly ProfilerMarker InteriorGroundMarker = new ProfilerMarker("Cleaning.ValidateInteriorGround");

	private static readonly (int id, float groundOffset)[] CleaningLeftovers = new (int, float)[3]
	{
		(6001, 0.0325f),
		(6004, 0.022f),
		(6007, 0.063f)
	};

	private readonly List<Vector3> cleaningExteriorPoints = new List<Vector3>();

	private readonly List<ulong> cleaningExteriorUnits = new List<ulong>();

	private ClassroomItem cleaningExteriorRoom;

	private ClassroomPhaseClock phaseClock;

	private readonly List<float> mechanismGrantPercents = new List<float>();

	private int mechanismGrants;

	private bool mechanismRoundActive;

	private bool mechanismProgressDirty;

	private MechanismUses_S2C? mLastPublishedMechanismUses;

	public float currentTrickCount;

	public bool classing;

	public float classTimeCount;

	public float prepareTimeCount;

	public bool preparing;

	public float finishTimeCount;

	public bool finishing;

	public TableSettingComponent currentSetting;

	public EClassroomState curState;

	public Dictionary<ulong, float> playerScoreList = new Dictionary<ulong, float>();

	public List<ulong> catchedPlayerList = new List<ulong>();

	private int captureFinishVersion;

	private bool captureFinishPending;

	private bool busStartSoundPending;

	private bool hasCompletedClass;

	private readonly HashSet<uint> lastClassTeacherJoinIDs = new HashSet<uint>();

	private bool hasShownFirstElevatorArrival;

	public int currentFloor = 2;

	public const int PlaygroundClassroomFloor = 1;

	public const int NormalClassroomFloor = 2;

	public const int NightClassroomFloor = 3;

	public const int LectureClassroomFloor = 4;

	public const int ComputerClassroomFloor = 5;

	public const int ToiletClassroomFloor = 6;

	public const int HotPotClassroomFloor = 7;

	public const int DormitoryFloor = 8;

	public const int BuffetClassroomFloor = 9;

	public const int ExamClassroomFloor = 10;

	public const int BusClassroomFloor = 11;

	public const int CleaningClassroomFloor = 12;

	public const int ArtClassroomFloor = 13;

	public const int CampusGateFloor = 15;

	public const int RadioExerciseClassroomFloor = 14;

	public const int BackroomsFloor = 10000;

	public const int InitialFloor = 2;

	private bool telemetryRoundParticipated;

	private int telemetryRoundFloor;

	private readonly SteamHostRoundTracker hostRoundTelemetry = new SteamHostRoundTracker();

	private int hostPreparedClassroomFloor;

	private bool returnFromCleaningRound;

	private int classroomLoadVersion;

	private UnityEngine.SceneManagement.Scene currentLayoutScene;

	public Unit currentRing;

	private ulong teacherFlashlightUID;

	private ulong bookLayoutUID;

	private RadioExerciseSetting radioExerciseSchedule;

	private readonly Dictionary<uint, RoundPlacement> pendingRoundPlacements = new Dictionary<uint, RoundPlacement>();

	private Transform teacherSpawnPoint;

	private StudentNPCSpawner campusStudentSpawn;

	private uint nextPlacementRound;

	private ClassroomTeacherSpawnPlan_S2C roundSpawnPlan;

	private bool placementLayoutReady;

	internal PlaygroundNavigationArea CurrentCleaningArea
	{
		get
		{
			if (curState != EClassroomState.Classing)
			{
				return currentSetting?.CleaningInteriorArea;
			}
			return currentSetting?.CleaningFloorArea;
		}
	}

	public uint PhaseSequence => phaseClock.sequence;

	public uint PhaseSeekSequence => phaseClock.seekSequence;

	public bool PhaseClockPaused => phaseClock.paused;

	public double PhaseStartTime => phaseClock.anchorTime - phaseClock.elapsedAtAnchor;

	public double PhaseElapsedSeconds
	{
		get
		{
			if (phaseClock.sequence != 0)
			{
				return phaseClock.ElapsedAt(NetRuntime.SessionTime);
			}
			return 0.0;
		}
	}

	public bool DebugPauseCountdown
	{
		get
		{
			return PhaseClockPaused;
		}
		set
		{
			if (value != PhaseClockPaused)
			{
				RevisePhaseClock(value, null);
			}
		}
	}

	public int MechanismUses { get; private set; }

	public bool CanUseMechanism
	{
		get
		{
			if (curState == EClassroomState.Classing)
			{
				return MechanismUses > 0;
			}
			return false;
		}
	}

	public float StudentTargetScore => GetStudentTargetScore(MonoSingletonT<UnitManager>.Instance.StudentCount);

	public float ClassDuration { get; private set; }

	private bool IsPreparingOrClassing
	{
		get
		{
			EClassroomState eClassroomState = curState;
			return eClassroomState == EClassroomState.Prepare || eClassroomState == EClassroomState.Classing;
		}
	}

	public bool IsAssigningClassRoles { get; private set; }

	public bool DebugFreezeTrickCount { get; set; }

	public bool DebugUseTargetScore1000 { get; private set; }

	public bool DebugFastEating { get; set; }

	internal bool DebugBackroomsElevatorUnlocked { get; private set; }

	public bool SupportsTeacherFlashlight
	{
		get
		{
			if (currentFloor != 3)
			{
				return currentFloor == 8;
			}
			return true;
		}
	}

	internal int ClassroomLoadVersion => classroomLoadVersion;

	public EBookSubject BookSubject { get; private set; }

	internal bool IsRadioExerciseClass { get; private set; }

	internal bool RadioExerciseInProgress
	{
		get
		{
			if (IsRadioExerciseClass)
			{
				return IsPreparingOrClassing;
			}
			return false;
		}
	}

	internal bool HasRadioExerciseSchedule
	{
		get
		{
			if (radioExerciseSchedule != null)
			{
				return RadioExerciseInProgress;
			}
			return false;
		}
	}

	internal double RadioExerciseElapsedSeconds
	{
		get
		{
			if (HasRadioExerciseSchedule)
			{
				return (classing ? ((double)radioExerciseSchedule.startSeconds) : 0.0) + PhaseElapsedSeconds;
			}
			return 0.0;
		}
	}

	internal ulong RadioExerciseLayoutUID { get; private set; }

	public event Action<int> MechanismUsesChanged;

	internal event Action<float> LocalRadioExerciseShowtimeScored;

	internal async UniTask CacheCleaningExteriorGroundAsync(ClassroomItem room, CancellationToken cancellationToken)
	{
		cleaningExteriorRoom = null;
		cleaningExteriorPoints.Clear();
		if (room == null || room.CleaningFloorBox == null)
		{
			return;
		}
		IReadOnlyList<Vector3> points = room.CleaningExteriorLocalPoints;
		int areaFromName = NavMesh.GetAreaFromName("Walkable");
		if (points == null || points.Count == 0 || areaFromName < 0)
		{
			Debug.LogWarning("大扫除室外缺少已烘焙的候选点或 Walkable 区域。", room);
			return;
		}
		NavMeshQueryFilter filter = new NavMeshQueryFilter
		{
			agentTypeID = 0,
			areaMask = 1 << areaFromName
		};
		Transform space = room.CleaningFloorBox.transform;
		Func<Vector3, bool> contains = room.ContainsCleaningExterior;
		int index = 0;
		while (index < points.Count)
		{
			await UniTask.NextFrame(cancellationToken);
			if (this == null || room == null || space == null || !NetRuntime.IsServer)
			{
				return;
			}
			if (index == 0)
			{
				Physics.SyncTransforms();
			}
			using (ExteriorGroundMarker.Auto())
			{
				double num = Time.realtimeSinceStartupAsDouble + 0.001;
				int num2 = Mathf.Min(index + 128, points.Count);
				do
				{
					Vector3 ground = space.TransformPoint(points[index++]);
					if (TryGetCleaningGround(ground, ground.y, filter, contains, 0.1f, out var hit))
					{
						cleaningExteriorPoints.Add(hit.point);
					}
				}
				while (index < num2 && Time.realtimeSinceStartupAsDouble < num);
			}
		}
		cleaningExteriorRoom = room;
		if (curState == EClassroomState.BeforeClass && HasPlayerOnCleaningFloor())
		{
			SpawnCleaningExteriorVisit();
		}
	}

	private static bool TryGetCleaningGround(Vector3 ground, float feetY, NavMeshQueryFilter filter, Func<Vector3, bool> contains, float maxHorizontalOffset, out RaycastHit hit)
	{
		hit = default;
		if (!NavMesh.SamplePosition(ground, out var hit2, 0.25f, filter) || !contains(hit2.position))
		{
			return false;
		}
		Vector3 vector5 = hit2.position - ground;
		if (vector5.x * vector5.x + vector5.z * vector5.z <= maxHorizontalOffset * maxHorizontalOffset && BroomComponent.TryGetSweepFloor(hit2.position, feetY, out hit) && contains(hit.point))
		{
			return HasCleaningLeftoverClearance(hit.point);
		}
		return false;
	}

	internal void OnCleaningElevatorArrived(int sourceFloor, int destinationFloor)
	{
		if (PortDllVm.HasHookMethod("OnCleaningElevatorArrived")) PortDllVm.PrefixByMethod("OnCleaningElevatorArrived", this, new object[] { sourceFloor, destinationFloor });
		if (NetRuntime.IsServer && curState == EClassroomState.BeforeClass)
		{
			if (destinationFloor == 12)
			{
				SpawnCleaningExteriorVisit();
			}
			else if (sourceFloor == 12)
			{
				OnCleaningPlayersChanged();
			}
		}
	
		if (PortDllVm.HasHookMethod("OnCleaningElevatorArrived")) PortDllVm.PostfixByMethod("OnCleaningElevatorArrived", this, new object[] { sourceFloor, destinationFloor }, null);}

	private void OnCleaningPlayersChanged()
	{
		if (PortDllVm.HasHookMethod("OnCleaningPlayersChanged")) PortDllVm.PrefixByMethod("OnCleaningPlayersChanged", this, null);
		if (NetRuntime.IsServer && curState == EClassroomState.BeforeClass && cleaningExteriorUnits.Count != 0 && !HasPlayerOnCleaningFloor())
		{
			ClearCleaningExteriorVisit();
		}
	
		if (PortDllVm.HasHookMethod("OnCleaningPlayersChanged")) PortDllVm.PostfixByMethod("OnCleaningPlayersChanged", this, null, null);}

	private static bool HasPlayerOnCleaningFloor()
	{
		if (PortDllVm.HasHookMethod("HasPlayerOnCleaningFloor")) PortDllVm.PrefixByMethod("HasPlayerOnCleaningFloor", null, null);
		foreach (Unit player in MonoSingletonT<UnitManager>.Instance.playerList)
		{
			if (player != null && player.isActived && player.LastArrivedFloor == 12)
			{
				return true;
			}
		}
		return false;
	}

	private void OnCleaningReturnToCorridor(int floor)
	{
		if (PortDllVm.HasHookMethod("OnCleaningReturnToCorridor")) PortDllVm.PrefixByMethod("OnCleaningReturnToCorridor", this, new object[] { floor });
		if (NetRuntime.IsServer && floor == 12 && curState == EClassroomState.BeforeClass)
		{
			SpawnCleaningExteriorVisit();
		}
	
		if (PortDllVm.HasHookMethod("OnCleaningReturnToCorridor")) PortDllVm.PostfixByMethod("OnCleaningReturnToCorridor", this, new object[] { floor }, null);}

	private void SpawnCleaningExteriorVisit()
	{
		if (PortDllVm.HasHookMethod("SpawnCleaningExteriorVisit")) PortDllVm.PrefixByMethod("SpawnCleaningExteriorVisit", this, null);
		int cleaningExteriorLeftoversCount = ConfigManager.GameSetting.CleaningExteriorLeftoversCount;
		if (cleaningExteriorUnits.Count > 0 || cleaningExteriorRoom == null || cleaningExteriorLeftoversCount <= 0)
		{
			return;
		}
		if (cleaningExteriorPoints.Count == 0)
		{
			Debug.LogWarning("大扫除室外范围缺少有效的 Walkable 地面落点。", cleaningExteriorRoom);
			return;
		}
		int remaining = cleaningExteriorPoints.Count;
		for (int i = 0; i < cleaningExteriorLeftoversCount; i++)
		{
			if (remaining == 0)
			{
				remaining = cleaningExteriorPoints.Count;
			}
			Unit unit = CreateCleaningLeftover(DrawCleaningGround(cleaningExteriorPoints, ref remaining), locked: true);
			if (unit != null)
			{
				cleaningExteriorUnits.Add(unit.UID);
			}
		}
	
		if (PortDllVm.HasHookMethod("SpawnCleaningExteriorVisit")) PortDllVm.PostfixByMethod("SpawnCleaningExteriorVisit", this, null, null);}

	private static Vector3 DrawCleaningGround(List<Vector3> points, ref int remaining)
	{
		int index = UnityEngine.Random.Range(0, remaining);
		Vector3 vector5 = points[index];
		remaining--;
		points[index] = points[remaining];
		points[remaining] = vector5;
		return vector5;
	}

	private void UnlockCleaningExteriorLeftovers()
	{
		if (PortDllVm.HasHookMethod("UnlockCleaningExteriorLeftovers")) PortDllVm.PrefixByMethod("UnlockCleaningExteriorLeftovers", this, null);
		foreach (ulong cleaningExteriorUnit in cleaningExteriorUnits)
		{
			Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(cleaningExteriorUnit);
			if (unitByUID != null)
			{
				MountingPointDataNet mountingPointNet = unitByUID.GetData<RoleData>().NetData.MountingPointNet;
				mountingPointNet.IsInteraction = true;
				mountingPointNet.IsKinematic = false;
				unitByUID.SetMountingPoint(mountingPointNet);
			}
		}
		cleaningExteriorUnits.Clear();
	
		if (PortDllVm.HasHookMethod("UnlockCleaningExteriorLeftovers")) PortDllVm.PostfixByMethod("UnlockCleaningExteriorLeftovers", this, null, null);}

	private void ClearCleaningExteriorVisit()
	{
		if (PortDllVm.HasHookMethod("ClearCleaningExteriorVisit")) PortDllVm.PrefixByMethod("ClearCleaningExteriorVisit", this, null);
		if (cleaningExteriorUnits.Count > 0 && MonoSingletonT<NetManager>.IsSingletonActive() && MonoSingletonT<UnitManager>.IsSingletonActive() && MonoSingletonT<RoomManager>.IsSingletonActive() && NetRuntime.IsServer)
		{
			foreach (ulong cleaningExteriorUnit in cleaningExteriorUnits)
			{
				if (MonoSingletonT<UnitManager>.Instance.GetUnitByUID(cleaningExteriorUnit) != null)
				{
					MonoSingletonT<RoomManager>.Instance.GetUnitMessageHandler().OnUnitDestroyMessageRequest(null, new UnitDestroyMessageRequest_C2S
					{
						unitUID = cleaningExteriorUnit
					});
				}
			}
		}
		cleaningExteriorUnits.Clear();
	
		if (PortDllVm.HasHookMethod("ClearCleaningExteriorVisit")) PortDllVm.PostfixByMethod("ClearCleaningExteriorVisit", this, null, null);}

	private async UniTask SpawnCleaningLeftoversAsync(GameObject layout, ClassroomItem classroom, Func<bool> isCurrentLoad)
	{
		int count = ConfigManager.GameSetting.CleaningInitialLeftoversCount;
		int areaFromName = NavMesh.GetAreaFromName("CleaningArea");
		NavMeshSurface navMeshSurface = Array.Find(layout.GetComponentsInChildren<NavMeshSurface>(), (NavMeshSurface candidate) => candidate.isActiveAndEnabled && candidate.navMeshData != null);
		if (areaFromName < 0 || navMeshSurface == null)
		{
			Debug.LogWarning("大扫除布局缺少已烘焙的 CleaningArea 导航面，无法生成开局残渣。", layout);
			return;
		}
		float floorY = classroom.transform.position.y;
		Func<Vector3, bool> contains = classroom.Contains;
		PlaygroundNavigationArea sampler = new PlaygroundNavigationArea(navMeshSurface, 1 << areaFromName, classroom.InteriorWorldBounds, contains, floorY, classroom);
		currentSetting.CleaningInteriorArea = sampler;
		int areaFromName2 = NavMesh.GetAreaFromName("Walkable");
		int areaMask = ((areaFromName2 >= 0) ? ((1 << areaFromName) | (1 << areaFromName2)) : (1 << areaFromName));
		currentSetting.CleaningFloorArea = new PlaygroundNavigationArea(navMeshSurface, areaMask, classroom.CleaningFloorWorldBounds, classroom.ContainsCleaningFloor, floorY, classroom);
		if (count <= 0 || !CanContinue())
		{
			return;
		}
		IReadOnlyList<Vector3> baked = layout.GetComponent<CleaningInteriorGround>()?.LocalPoints;
		if (baked == null || baked.Count == 0)
		{
			Debug.LogWarning("大扫除布局缺少已烘焙的室内残渣落点。", layout);
			return;
		}
		List<Vector3> candidates = new List<Vector3>(baked);
		int remaining = candidates.Count;
		List<Vector3> spawnPoints = new List<Vector3>(Mathf.Min(count, remaining));
		Transform space = layout.transform;
		NavMeshQueryFilter filter = new NavMeshQueryFilter
		{
			agentTypeID = navMeshSurface.agentTypeID,
			areaMask = 1 << areaFromName
		};
		Physics.SyncTransforms();
		while (remaining > 0 && spawnPoints.Count < count)
		{
			using (InteriorGroundMarker.Auto())
			{
				int num = Mathf.Max(0, remaining - 128);
				double num2 = Time.realtimeSinceStartupAsDouble + 0.001;
				do
				{
					Vector3 vector5 = space.TransformPoint(DrawCleaningGround(candidates, ref remaining));
					if (TryGetCleaningGround(vector5, floorY, filter, contains, 0.001f, out var hit))
					{
						vector5.y = hit.point.y;
						spawnPoints.Add(vector5);
					}
				}
				while (remaining > num && spawnPoints.Count < count && Time.realtimeSinceStartupAsDouble < num2);
			}
			if (remaining > 0 && spawnPoints.Count < count)
			{
				await UniTask.NextFrame();
				if (!CanContinue())
				{
					return;
				}
			}
		}
		int spawned = 0;
		for (int i = 0; i < spawnPoints.Count; i++)
		{
			if (i > 0 && i % 16 == 0)
			{
				await UniTask.NextFrame();
				if (!CanContinue())
				{
					return;
				}
			}
			if (CreateCleaningLeftover(spawnPoints[i], locked: false) != null)
			{
				spawned++;
			}
		}
		if (spawned < count)
		{
			Debug.LogWarning($"大扫除开局残渣生成了 {spawned}/{count} 个，{baked.Count} 个烘焙点中选出 {spawnPoints.Count} 个，请检查落点和道具配置。", layout);
		}
		bool CanContinue()
		{
			if (isCurrentLoad() && layout != null && classroom != null && sampler.IsValid)
			{
				return currentSetting?.CleaningInteriorArea == sampler;
			}
			return false;
		}
	}

	internal static bool HasCleaningLeftoverClearance(Vector3 ground)
	{
		if (PortDllVm.HasHookMethod("HasCleaningLeftoverClearance")) PortDllVm.PrefixByMethod("HasCleaningLeftoverClearance", null, new object[] { ground });
		return !Physics.CheckCapsule(ground + Vector3.up * 0.12f, ground + Vector3.up * 0.8f, 0.1f, -5, QueryTriggerInteraction.Ignore);
	}

	private static Unit CreateCleaningLeftover(Vector3 ground, bool locked)
	{
		if (PortDllVm.HasHookMethod("CreateCleaningLeftover")) PortDllVm.PrefixByMethod("CreateCleaningLeftover", null, new object[] { ground, locked });
		(int, float) tuple = CleaningLeftovers[UnityEngine.Random.Range(0, CleaningLeftovers.Length)];
		Vector3 pos = ground + Vector3.up * (locked ? tuple.Item2 : 0.12f);
		UnitDataNet data = MonoSingletonT<UnitManager>.Instance.CreateUnitNetData(tuple.Item1, pos, Vector3.up * UnityEngine.Random.Range(0f, 360f), locked ? new UnitManager.RefAction(SetLockedCleaningLeftoverSpawnData) : new UnitManager.RefAction(SetCleaningLeftoverSpawnData), 0uL);
		return MonoSingletonT<UnitManager>.Instance.CreateCommonUnit(data, isLocal: true);
	}

	private static void SetLockedCleaningLeftoverSpawnData(ref UnitDataNet data)
	{
		SetCleaningLeftoverSpawnData(ref data);
		data.IsInteraction = false;
		data.MountingPointNet.IsInteraction = false;
		data.MountingPointNet.IsKinematic = true;
	}

	private static void SetCleaningLeftoverSpawnData(ref UnitDataNet data)
	{
		data.ToiletFoodLeftovers = true;
		data.MountingPointNet = new MountingPointDataNet
		{
			HaveValue = true,
			MountingPoint = EUnitPartType.None,
			IsInteraction = true,
			LayerName = "Interaction",
			isSync = true
		};
	}

	private ClassroomPhaseClock GetPhaseClockFor(EClassroomState state)
	{
		if (phaseClock.sequence != 0 && state == curState)
		{
			return phaseClock;
		}
		return new ClassroomPhaseClock
		{
			sequence = phaseClock.sequence + 1,
			anchorTime = NetRuntime.SessionTime,
			duration = state switch
			{
				EClassroomState.Prepare => (hostPreparedClassroomFloor != 14) ? ConfigManager.LevelSceneSetting.maxPrepareTimeCount : ConfigManager.RadioExerciseSetting.startSeconds, 
				EClassroomState.Classing => SingletonT<RoomRuleDataManager>.Instance.GetCurrentIntValue(ERoomRuleId.ClassDuration), 
				EClassroomState.ClassFinish => ConfigManager.LevelSceneSetting.maxFinishTimeCount, 
				_ => 0f, 
			}
		};
	}

	internal bool ApplyPhaseClock(ClassroomStateChangeMessageResponse_S2C response)
	{
		ClassroomPhaseClock clock = response.clock;
		if (!clock.IsNewerThan(phaseClock))
		{
			return false;
		}
		bool flag = clock.sequence != phaseClock.sequence;
		if (!flag && response.state != curState)
		{
			return false;
		}
		phaseClock = clock;
		if (DebugUseTargetScore1000 != response.debugUseTargetScore1000)
		{
			DebugUseTargetScore1000 = response.debugUseTargetScore1000;
			InvalidateMechanismProgress();
			MsgCenter.Broadcast(MsgID.OnTrickCountChanged);
		}
		if (response.state == EClassroomState.Classing)
		{
			ClassDuration = phaseClock.duration;
		}
		RefreshPhaseCountdown(response.state);
		return flag;
	}

	private void RefreshPhaseCountdown(EClassroomState state)
	{
		float num = phaseClock.RemainingAt(NetRuntime.SessionTime);
		switch (state)
		{
		case EClassroomState.Prepare:
			prepareTimeCount = num;
			break;
		case EClassroomState.Classing:
			classTimeCount = num;
			break;
		case EClassroomState.ClassFinish:
			finishTimeCount = num;
			break;
		}
	}

	public void SetDebugCountdownRemaining(float seconds)
	{
		if (!(seconds < 0f) && !float.IsNaN(seconds) && !float.IsInfinity(seconds))
		{
			RevisePhaseClock(PhaseClockPaused, seconds);
		}
	}

	private void RevisePhaseClock(bool paused, float? remaining)
	{
		if (NetRuntime.IsServer && (classing || preparing || finishing))
		{
			ClassroomStateChangeMessageResponse_S2C classroomStateChangeMessageResponse_S2C = CreateClassroomStateResponse(curState);
			double sessionTime = NetRuntime.SessionTime;
			classroomStateChangeMessageResponse_S2C.clock.elapsedAtAnchor = (remaining.HasValue ? ((double)phaseClock.duration - (double)remaining.Value) : phaseClock.ElapsedAt(sessionTime));
			classroomStateChangeMessageResponse_S2C.clock.anchorTime = sessionTime;
			classroomStateChangeMessageResponse_S2C.clock.paused = paused;
			classroomStateChangeMessageResponse_S2C.clock.revision++;
			if (remaining.HasValue)
			{
				classroomStateChangeMessageResponse_S2C.clock.seekSequence++;
			}
			MonoSingletonT<RoomManager>.Instance.BroadcastToAllExceptHost(classroomStateChangeMessageResponse_S2C);
			ApplyPhaseClock(classroomStateChangeMessageResponse_S2C);
		}
	}

	internal static void InvalidateMechanismProgress()
	{
		if (PortDllVm.HasHookMethod("InvalidateMechanismProgress")) PortDllVm.PrefixByMethod("InvalidateMechanismProgress", null, null);
		if (MonoSingletonT<ClassroomManager>.IsSingletonActive() && MonoSingletonT<ClassroomManager>.Instance.mechanismRoundActive)
		{
			MonoSingletonT<ClassroomManager>.Instance.mechanismProgressDirty = true;
		}
	
		if (PortDllVm.HasHookMethod("InvalidateMechanismProgress")) PortDllVm.PostfixByMethod("InvalidateMechanismProgress", null, null, null);}

	internal static string FormatScoreForDisplay(float score)
	{
		return Mathf.FloorToInt(score).ToString();
	}

	internal bool ReachesStudentTarget(float score, float target)
	{
		if (target > 0f)
		{
			return score >= target;
		}
		return false;
	}

	internal void SetDebugBackroomsElevatorUnlocked(bool unlocked)
	{
		if (!NetRuntime.IsAuthority || DebugBackroomsElevatorUnlocked == unlocked)
		{
			return;
		}
		DebugBackroomsElevatorUnlocked = unlocked;
		foreach (Unit value in MonoSingletonT<UnitManager>.Instance.unitsDict.Values)
		{
			if (value != null && value.UnitSubType == EUnitSubType.Elevator)
			{
				value.GetComponent<ElevatorComponent>()?.SetCoverUnlocked(unlocked);
			}
		}
	}

	internal int GetTeacherHandheldID(Unit teacher)
	{
		if (teacher == null || !teacher.IsTeacher)
		{
			return 0;
		}
		bool flag = teacher.ID == 1002;
		if (currentFloor == 15)
		{
			if (!flag)
			{
				return 4018;
			}
			return 4019;
		}
		if (SupportsTeacherFlashlight)
		{
			if (!flag)
			{
				return 4012;
			}
			return 4016;
		}
		return 0;
	}

	protected override void OnInit()
	{
		if (PortDllVm.HasHookMethod("OnInit")) PortDllVm.PrefixByMethod("OnInit", this, null);
		base.OnInit();
		phaseClock = default;
		teacherFlashlightUID = 0uL;
		MsgCenter.Register(161, RefreshTeacherFlashlight);
		MsgCenter.Register<ulong, bool>(2017, OnPlayerUnitRemoved);
		curState = EClassroomState.BeforeClass;
		IsAssigningClassRoles = false;
		telemetryRoundParticipated = false;
		telemetryRoundFloor = 0;
		SteamAchievementManager.ResetLocalClassParticipation();
		hostRoundTelemetry.Cancel();
		hostPreparedClassroomFloor = 0;
		mLastPublishedMechanismUses = null;
		playerScoreList.Clear();
		catchedPlayerList.Clear();
		lastClassTeacherJoinIDs.Clear();
		currentFloor = 2;
		currentTrickCount = 0f;
		classing = false;
		preparing = false;
		finishing = false;
		hasCompletedClass = false;
		hasShownFirstElevatorArrival = false;
	
		if (PortDllVm.HasHookMethod("OnInit")) PortDllVm.PostfixByMethod("OnInit", this, null, null);}

	private void OnDestroy()
	{
		if (PortDllVm.HasHookMethod("OnDestroy")) PortDllVm.PrefixByMethod("OnDestroy", this, null);
		UIScreenFader.ClearDelivery();
		ClearCleaningExteriorVisit();
		ClearRoundPlacements();
		SteamAchievementManager.ResetLocalClassParticipation();
		hostRoundTelemetry.Cancel();
		CancelCaptureFinish();
		MsgCenter.UnRegister(161, this);
		MsgCenter.UnRegister(2017, this);
		teacherFlashlightUID = 0uL;
		playerScoreList.Clear();
		catchedPlayerList.Clear();
		lastClassTeacherJoinIDs.Clear();
		currentFloor = 2;
		currentTrickCount = 0f;
		classing = false;
		preparing = false;
		finishing = false;
	
		if (PortDllVm.HasHookMethod("OnDestroy")) PortDllVm.PostfixByMethod("OnDestroy", this, null, null);}

	private bool CanStartIdentifyChange(Unit player)
	{
		if (PortDllVm.HasHookMethod("CanStartIdentifyChange")) PortDllVm.PrefixByMethod("CanStartIdentifyChange", this, new object[] { player });
		if (!IsAssigningClassRoles && player != null && player.isPlayer)
		{
			return player.isActived;
		}
		return false;
	}

	internal bool CanRequestChangeIdentify(Unit player, int targetID)
	{
		if (PortDllVm.HasHookMethod("CanRequestChangeIdentify")) PortDllVm.PrefixByMethod("CanRequestChangeIdentify", this, new object[] { player, targetID });
		return CanChangeIdentify(player, targetID);
	}

	internal bool CanChangeIdentify(Unit player, int targetID)
	{
		if (PortDllVm.HasHookMethod("CanChangeIdentify")) PortDllVm.PrefixByMethod("CanChangeIdentify", this, new object[] { player, targetID });
		if (!CanStartIdentifyChange(player))
		{
			return false;
		}
		if (curState == EClassroomState.BeforeClass)
		{
			return true;
		}
		if (curState == EClassroomState.Prepare && player.IsTeacher && player.ID != targetID)
		{
			if (targetID != 1001)
			{
				return targetID == 1002;
			}
			return true;
		}
		return false;
	}

	private void BeginBookLayout(ulong layoutUID, EBookSubject subject)
	{
		if (PortDllVm.HasHookMethod("BeginBookLayout")) PortDllVm.PrefixByMethod("BeginBookLayout", this, new object[] { layoutUID, subject });
		if (bookLayoutUID == layoutUID)
		{
			return;
		}
		bookLayoutUID = layoutUID;
		BookSubject = subject;
		foreach (Unit value in MonoSingletonT<UnitManager>.Instance.unitsDict.Values)
		{
			if (value != null && value.isActived)
			{
				value.GetComponent<BookComponent>()?.ApplyPage(subject, 1, animate: false);
			}
		}
	
		if (PortDllVm.HasHookMethod("BeginBookLayout")) PortDllVm.PostfixByMethod("BeginBookLayout", this, new object[] { layoutUID, subject }, null);}

	public void ChangeState(EClassroomState newState)
	{
		if (PortDllVm.HasHookMethod("ChangeState")) PortDllVm.PrefixByMethod("ChangeState", this, new object[] { newState });
		if (!MonoSingletonT<NetManager>.Instance.IsHost())
		{
			return;
		}
		bool num = curState == EClassroomState.BeforeClass && (newState == EClassroomState.Prepare || newState == EClassroomState.Classing);
		bool flag = newState == EClassroomState.Classing && curState != newState;
		ClassroomStateChangeMessageResponse_S2C classroomStateChangeMessageResponse_S2C = CreateClassroomStateResponse(newState);
		HandleHostRoundTelemetryState(newState);
		MonoSingletonT<RoomManager>.Instance.BroadcastToAllExceptHost(classroomStateChangeMessageResponse_S2C);
		MonoSingletonT<RoomManager>.Instance.GetClassroomMessageHandler().OnClassroomStateChangeMessageResponse(classroomStateChangeMessageResponse_S2C);
		if (num)
		{
			returnFromCleaningRound = classroomStateChangeMessageResponse_S2C.currentFloor == 12;
			if (!returnFromCleaningRound)
			{
				ClearCleaningExteriorVisit();
			}
		}
		if (!flag)
		{
			return;
		}
		if (classroomStateChangeMessageResponse_S2C.currentFloor == 12)
		{
			UnlockCleaningExteriorLeftovers();
			DrawerComponent[] array = (from unit in MonoSingletonT<UnitManager>.Instance.unitsDict.Values
				select unit?.GetComponent<DrawerComponent>() into drawer
				where drawer != null && drawer.IsCleaningClassroomDesk && drawer.openState
				select drawer).ToArray();
			for (int num2 = 0; num2 < array.Length; num2++)
			{
				array[num2].TryInitOpenCleaningDrawer();
			}
		}
		BoardBusStudents();
	
		if (PortDllVm.HasHookMethod("ChangeState")) PortDllVm.PostfixByMethod("ChangeState", this, new object[] { newState }, null);}

	private void ApplyClassroomState(EClassroomState newState)
	{
		if (PortDllVm.HasHookMethod("ApplyClassroomState")) PortDllVm.PrefixByMethod("ApplyClassroomState", this, new object[] { newState });
		if (newState != EClassroomState.Classing)
		{
			busStartSoundPending = false;
		}
		if (NetRuntime.IsServer && curState != newState && newState == EClassroomState.Classing)
		{
			RecordClassTeachers();
		}
		bool num = curState != newState && newState == EClassroomState.ClassFinish;
		if (newState == EClassroomState.BeforeClass || newState == EClassroomState.Prepare)
		{
			UIScreenFader.ClearDelivery();
		}
		if (newState == EClassroomState.BeforeClass || newState == EClassroomState.ClassFinish)
		{
			ClearRoundPlacements();
		}
		if (newState != EClassroomState.Classing)
		{
			DebugFreezeTrickCount = false;
		}
		curState = newState;
		ClassroomConfig.Active?.ApplyClassSessionVisibility(newState, currentFloor);
		if (num)
		{
			BalloonComponent.ClearHitEffects();
		}
	
		if (PortDllVm.HasHookMethod("ApplyClassroomState")) PortDllVm.PostfixByMethod("ApplyClassroomState", this, new object[] { newState }, null);}

	private void RecordClassTeachers()
	{
		if (PortDllVm.HasHookMethod("RecordClassTeachers")) PortDllVm.PrefixByMethod("RecordClassTeachers", this, null);
		lastClassTeacherJoinIDs.Clear();
		Dictionary<ulong, Unit> dictionary = MonoSingletonT<RoomManager>.Instance.CurrentRoom?.GetPlayers();
		if (dictionary == null)
		{
			return;
		}
		foreach (Unit value in dictionary.Values)
		{
			if (IsAvailableClassPlayer(value) && value.IsTeacher)
			{
				uint classPlayerJoinID = GetClassPlayerJoinID(value);
				if (classPlayerJoinID != 0)
				{
					lastClassTeacherJoinIDs.Add(classPlayerJoinID);
				}
			}
		}
	
		if (PortDllVm.HasHookMethod("RecordClassTeachers")) PortDllVm.PostfixByMethod("RecordClassTeachers", this, null, null);}

	private static uint GetClassPlayerJoinID(Unit unit)
	{
		if (PortDllVm.HasHookMethod("GetClassPlayerJoinID")) PortDllVm.PrefixByMethod("GetClassPlayerJoinID", null, new object[] { unit });
		Room currentRoom = MonoSingletonT<RoomManager>.Instance.CurrentRoom;
		if (currentRoom == null || unit == null)
		{
			return 0u;
		}
		return currentRoom.GetPlayerJoinId(unit.UID);
	}

	public ClassroomStateChangeMessageResponse_S2C CreateClassroomStateResponse(EClassroomState newState)
	{
		if (PortDllVm.HasHookMethod("CreateClassroomStateResponse")) PortDllVm.PrefixByMethod("CreateClassroomStateResponse", this, new object[] { newState });
		ClassroomStateChangeMessageResponse_S2C result = new ClassroomStateChangeMessageResponse_S2C
		{
			state = newState,
			clock = GetPhaseClockFor(newState),
			debugUseTargetScore1000 = (newState == EClassroomState.Classing && DebugUseTargetScore1000),
			currentFloor = ((hostPreparedClassroomFloor > 0 && (newState == EClassroomState.Prepare || newState == EClassroomState.Classing)) ? hostPreparedClassroomFloor : currentFloor),
			ringUID = ((currentRing != null) ? currentRing.UID : 0)
		};
		if (!MonoSingletonT<NetManager>.Instance.IsHost() || newState != EClassroomState.Prepare)
		{
			return result;
		}
		bool flag = curState != EClassroomState.Prepare;
		result.studentBodyMeshes = new List<StudentBodyMeshData>();
		foreach (Unit value in MonoSingletonT<UnitManager>.Instance.unitsDict.Values)
		{
			if (value == null || !value.isActived || !value.IsStudent)
			{
				continue;
			}
			RoleData data = value.GetData<RoleData>();
			if (data != null)
			{
				if (flag)
				{
					data.NetData.BodyMeshIndex = UnityEngine.Random.Range(1, 5);
				}
				result.studentBodyMeshes.Add(new StudentBodyMeshData
				{
					unitUID = value.UID,
					bodyMeshIndex = data.NetData.BodyMeshIndex
				});
			}
		}
		return result;
	}

	private int CountHostRoundParticipants()
	{
		if (PortDllVm.HasHookMethod("CountHostRoundParticipants")) PortDllVm.PrefixByMethod("CountHostRoundParticipants", this, null);
		Room currentRoom = MonoSingletonT<RoomManager>.Instance.CurrentRoom;
		if (currentRoom == null)
		{
			return 0;
		}
		int num = 0;
		foreach (Unit value2 in currentRoom.GetPlayers().Values)
		{
			if (value2 == null || !value2.isPlayer || !value2.isActived || value2.IsInBackrooms || (!value2.IsTeacher && !value2.IsStudent))
			{
				continue;
			}
			if (value2.isLocalPlayer)
			{
				num++;
				continue;
			}
			NetworkConnectionToClient connectByPlayerUID = currentRoom.GetConnectByPlayerUID(value2.UID);
			if (connectByPlayerUID != null && connectByPlayerUID.isReady && NetworkServer.connections.TryGetValue(connectByPlayerUID.connectionId, out var value) && connectByPlayerUID == value)
			{
				num++;
			}
		}
		return num;
	}

	private void HandleHostRoundTelemetryState(EClassroomState state)
	{
		if (PortDllVm.HasHookMethod("HandleHostRoundTelemetryState")) PortDllVm.PrefixByMethod("HandleHostRoundTelemetryState", this, new object[] { state });
		try
		{
			if (!NetRuntime.IsServer || !MonoSingletonT<NetManager>.Instance.IsHost())
			{
				hostRoundTelemetry.Cancel();
				return;
			}
			if (state == EClassroomState.Classing)
			{
				if (hostRoundTelemetry.IsActive)
				{
					return;
				}
				int playerCount = CountHostRoundParticipants();
				bool isPrivateRoom = MonoSingletonT<NetManager>.Instance.IsPrivateRoom;
				bool isCustom = SingletonT<RoomRuleDataManager>.Instance.HasNonDefaultTelemetryRules();
				SteamTelemetryTeacher hostTelemetryTeacher = GetHostTelemetryTeacher();
				if (hostRoundTelemetry.Begin((hostPreparedClassroomFloor > 0) ? hostPreparedClassroomFloor : currentFloor, playerCount, isPrivateRoom, isCustom, hostTelemetryTeacher, MonoSingletonT<NetManager>.Instance.IsLanSession))
				{
					SteamTelemetry.RecordHostRoundStarted(hostRoundTelemetry.Context);
				}
			}
			else
			{
				hostRoundTelemetry.Cancel();
			}
			if (state == EClassroomState.BeforeClass)
			{
				hostPreparedClassroomFloor = 0;
			}
		}
		catch (Exception ex)
		{
			hostRoundTelemetry.Cancel();
			Debug.LogWarning("[SteamTelemetry] Host round tracking skipped: " + ex.GetType().Name + ". Gameplay continues.");
		}
	
		if (PortDllVm.HasHookMethod("HandleHostRoundTelemetryState")) PortDllVm.PostfixByMethod("HandleHostRoundTelemetryState", this, new object[] { state }, null);}

	private SteamTelemetryTeacher GetHostTelemetryTeacher()
	{
		if (PortDllVm.HasHookMethod("GetHostTelemetryTeacher")) PortDllVm.PrefixByMethod("GetHostTelemetryTeacher", this, null);
		Room currentRoom = MonoSingletonT<RoomManager>.Instance.CurrentRoom;
		if (currentRoom == null)
		{
			return SteamTelemetryTeacher.Unknown;
		}
		Unit unit = null;
		foreach (Unit value in currentRoom.GetPlayers().Values)
		{
			if (value != null && value.isPlayer && value.isActived && !value.IsInBackrooms && value.IsTeacher)
			{
				if (unit != null)
				{
					return SteamTelemetryTeacher.Unknown;
				}
				unit = value;
			}
		}
		if (unit == null)
		{
			return SteamTelemetryTeacher.Unknown;
		}
		if (unit.ID != 1001)
		{
			if (unit.ID != 1002)
			{
				return SteamTelemetryTeacher.Unknown;
			}
			return SteamTelemetryTeacher.Female;
		}
		return SteamTelemetryTeacher.Male;
	}

	public void OnResponseClassroomStateChanged(EClassroomState newState)
	{
		if (PortDllVm.HasHookMethod("OnResponseClassroomStateChanged")) PortDllVm.PrefixByMethod("OnResponseClassroomStateChanged", this, new object[] { newState });
		if (newState != EClassroomState.Classing)
		{
			CancelCaptureFinish();
		}
		if (newState == EClassroomState.ClassFinish && telemetryRoundParticipated)
		{
			if (NetRuntime.IsConnected && MonoSingletonT<UnitManager>.Instance.localPlayer != null)
			{
				SteamTelemetry.MarkOnce(SteamTelemetryEvent.RoundCompleted);
			}
			telemetryRoundParticipated = false;
		}
		else if (newState == EClassroomState.BeforeClass || newState == EClassroomState.Prepare)
		{
			SteamAchievementManager.ResetLocalClassParticipation();
			telemetryRoundParticipated = false;
			telemetryRoundFloor = 0;
		}
		if (newState == EClassroomState.Prepare && curState != newState)
		{
			goto IL_0072;
		}
		if (newState == EClassroomState.Classing)
		{
			EClassroomState eClassroomState = curState;
			if (eClassroomState != EClassroomState.Prepare && eClassroomState != EClassroomState.Classing)
			{
				goto IL_0072;
			}
		}
		goto IL_0077;
		IL_0077:
		ApplyClassroomState(newState);
		preparing = newState == EClassroomState.Prepare;
		classing = newState == EClassroomState.Classing;
		finishing = newState == EClassroomState.ClassFinish;
		if (newState != EClassroomState.Classing)
		{
			MonoSingletonT<GameNotifyManager>.Instance.ClearPersistentTips();
		}
		if (newState == EClassroomState.Prepare || newState == EClassroomState.BeforeClass)
		{
			foreach (Unit value in MonoSingletonT<UnitManager>.Instance.unitsDict.Values)
			{
				if (value != null && value.isActived && value.IsStudent)
				{
					value.RefreshBodyMesh();
				}
			}
		}
		HandleMechanismClassState(newState);
		if (currentFloor == 15)
		{
			CampusGateLayoutComponent.ActiveLayout?.ResetInitialStock(newState);
		}
		MsgCenter.Broadcast(MsgID.OnClassroomStateChanged, newState);
		if (currentRing == null && MonoSingletonT<UnitManager>.Instance.localPlayer != null)
		{
			currentRing = FindNearestRing();
		}
		if (curState == EClassroomState.Prepare)
		{
			RefreshTeacherFlashlight();
			MonoSingletonT<AudioManager>.Instance.PlayOneShot(AudioEvents.sfx_ClassBell_sfx, currentRing?.Position ?? Vector3.zero);
			MonoSingletonT<AudioManager>.Instance.StopBGM();
		}
		if (curState == EClassroomState.Classing)
		{
			RefreshTeacherFlashlight();
			MonoSingletonT<SteamAchievementManager>.Instance.RecordServerClassStarted(ClassDuration);
			if (currentFloor == 11)
			{
				busStartSoundPending = true;
				TryPlayBusStartSound();
			}
			else
			{
				MonoSingletonT<AudioManager>.Instance.PlayOneShot(AudioEvents.sfx_ClassBell_sfx, currentRing?.Position ?? Vector3.zero);
			}
			MonoSingletonT<AudioManager>.Instance.StopBGM();
		}
		if (curState == EClassroomState.ClassFinish)
		{
			hasCompletedClass = true;
			MonoSingletonT<AudioManager>.Instance.PlayOneShot(AudioEvents.sfx_ClassBell_sfx, currentRing?.Position ?? Vector3.zero);
			ReleaseStudentsFromPillars();
			ClearSlipperyFruit();
			MonoSingletonT<AudioManager>.Instance.StopBGM();
		}
		if (curState == EClassroomState.BeforeClass)
		{
			BackClassSetting();
			if (hasCompletedClass && !hasShownFirstElevatorArrival)
			{
				hasShownFirstElevatorArrival = true;
				ClassroomNotify.ElevatorArrived();
				if (MonoSingletonT<NetManager>.Instance.IsHost())
				{
					foreach (Unit value2 in MonoSingletonT<UnitManager>.Instance.unitsDict.Values)
					{
						ElevatorComponent component = value2.GetComponent<ElevatorComponent>();
						if (!(component?.Config == null) && component.Config.floorNumber == currentFloor)
						{
							component.OpenDoors();
							component.PlayArrivalSound();
							break;
						}
					}
				}
			}
			if (MonoSingletonT<NetManager>.Instance.IsHost())
			{
				MonoSingletonT<NetManager>.Instance.SetRoomStarted(started: false);
			}
		}
		ClassroomNotify.ClassroomStateChanged(curState);
		return;
		IL_0072:
		StudentItemWeights.ResetRefillCooldown();
		goto IL_0077;
	
		if (PortDllVm.HasHookMethod("OnResponseClassroomStateChanged")) PortDllVm.PostfixByMethod("OnResponseClassroomStateChanged", this, new object[] { newState }, null);}

	private void RefreshTeacherFlashlight()
	{
		if (PortDllVm.HasHookMethod("RefreshTeacherFlashlight")) PortDllVm.PrefixByMethod("RefreshTeacherFlashlight", this, null);
		Unit teacher = MonoSingletonT<UnitManager>.Instance.localPlayer;
		Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(teacherFlashlightUID);
		int teacherHandheldID = GetTeacherHandheldID(teacher);
		bool flag = teacherHandheldID != 0 && (curState != EClassroomState.BeforeClass || Application.isEditor);
		if (unitByUID != null && unitByUID.isActived)
		{
			if (flag && unitByUID.ID == teacherHandheldID && unitByUID.GetData<RoleData>().NetData.MountingPointNet.MountingUID == teacher.UID)
			{
				return;
			}
			RecycleTeacherFlashlight(unitByUID);
		}
		teacherFlashlightUID = 0uL;
		if (flag && !(teacher.model == null) && curState != EClassroomState.ClassFinish && !teacher.GetData<RoleData>().NetData.WaitingForTeacherPlacement)
		{
			teacherFlashlightUID = MonoSingletonT<UnitManager>.Instance.CreateCommonUnitDirectly(teacherHandheldID, teacher.Position, default, delegate(ref UnitDataNet data)
			{
				data.IsInteraction = false;
				data.FlashlightOn = currentFloor != 15;
				data.MountingPointNet = new MountingPointDataNet
				{
					HaveValue = true,
					IsKinematic = true,
					IsTrigger = true,
					IsInteraction = false,
					MountingUID = teacher.UID,
					MountingPoint = EUnitPartType.HandPosition_L,
					OtherPlayerMountingPoint = EUnitPartType.HandPosition_L,
					LayerName = "Interaction",
					isSync = false
				};
			})?.UID ?? 0;
		}
	
		if (PortDllVm.HasHookMethod("RefreshTeacherFlashlight")) PortDllVm.PostfixByMethod("RefreshTeacherFlashlight", this, null, null);}

	private static void RecycleTeacherFlashlight(Unit flashlight)
	{
		if (PortDllVm.HasHookMethod("RecycleTeacherFlashlight")) PortDllVm.PrefixByMethod("RecycleTeacherFlashlight", null, new object[] { flashlight });
		if (NetRuntime.IsServer)
		{
			MonoSingletonT<RoomManager>.Instance.GetUnitMessageHandler().OnUnitDestroyMessageRequest(null, new UnitDestroyMessageRequest_C2S
			{
				unitUID = flashlight.UID
			});
		}
		else
		{
			flashlight.SyncBack();
			flashlight.Back();
		}
	
		if (PortDllVm.HasHookMethod("RecycleTeacherFlashlight")) PortDllVm.PostfixByMethod("RecycleTeacherFlashlight", null, new object[] { flashlight }, null);}

	private void ClearTeacherFlashlights()
	{
		if (PortDllVm.HasHookMethod("ClearTeacherFlashlights")) PortDllVm.PrefixByMethod("ClearTeacherFlashlights", this, null);
		teacherFlashlightUID = 0uL;
		if (!MonoSingletonT<NetManager>.Instance.IsHost() || MonoSingletonT<UnitManager>.Instance.unitsDict == null)
		{
			return;
		}
		List<Unit> list = new List<Unit>();
		foreach (Unit value in MonoSingletonT<UnitManager>.Instance.unitsDict.Values)
		{
			if (value.isActived && value.GetComponent<FlaslightComponent>() != null)
			{
				list.Add(value);
			}
		}
		foreach (Unit item in list)
		{
			RecycleTeacherFlashlight(item);
		}
	
		if (PortDllVm.HasHookMethod("ClearTeacherFlashlights")) PortDllVm.PostfixByMethod("ClearTeacherFlashlights", this, null, null);}

	private void ClearSlipperyFruit()
	{
		if (PortDllVm.HasHookMethod("ClearSlipperyFruit")) PortDllVm.PrefixByMethod("ClearSlipperyFruit", this, null);
		if (!MonoSingletonT<NetManager>.Instance.IsHost() || MonoSingletonT<UnitManager>.Instance.unitsDict == null)
		{
			return;
		}
		List<Unit> list = new List<Unit>();
		foreach (Unit value in MonoSingletonT<UnitManager>.Instance.unitsDict.Values)
		{
			if (value.isActived)
			{
				ThrowablePeelFoodComponent component = value.GetComponent<ThrowablePeelFoodComponent>();
				if (component != null && (component is BananaComponent || component.State == PeelFoodState.ThrownPeel))
				{
					list.Add(value);
				}
			}
		}
		foreach (Unit item in list)
		{
			item.SyncBack();
		}
	
		if (PortDllVm.HasHookMethod("ClearSlipperyFruit")) PortDllVm.PostfixByMethod("ClearSlipperyFruit", this, null, null);}

	private void ClearClassItems()
	{
		if (PortDllVm.HasHookMethod("ClearClassItems")) PortDllVm.PrefixByMethod("ClearClassItems", this, null);
		if (!MonoSingletonT<NetManager>.Instance.IsHost() || MonoSingletonT<UnitManager>.Instance.unitsDict == null)
		{
			return;
		}
		List<Unit> list = new List<Unit>();
		foreach (Unit value in MonoSingletonT<UnitManager>.Instance.unitsDict.Values)
		{
			if (value != null && value.isActived && (value.UnitType == EUnitType.StudentTrickItem || value.UnitType == EUnitType.StudentStudyItem) && (currentSetting == null || !currentSetting.OwnsBoundUnit(value)) && !cleaningExteriorUnits.Contains(value.UID))
			{
				list.Add(value);
			}
		}
		foreach (Unit item in list)
		{
			item?.SyncBack();
		}
	
		if (PortDllVm.HasHookMethod("ClearClassItems")) PortDllVm.PostfixByMethod("ClearClassItems", this, null, null);}

	private void ReleaseStudentsFromPillars()
	{
		if (PortDllVm.HasHookMethod("ReleaseStudentsFromPillars")) PortDllVm.PrefixByMethod("ReleaseStudentsFromPillars", this, null);
		if (!MonoSingletonT<NetManager>.Instance.IsHost() || MonoSingletonT<UnitManager>.Instance.unitsDict == null)
		{
			return;
		}
		foreach (Unit value in MonoSingletonT<UnitManager>.Instance.unitsDict.Values)
		{
			PunishPillarComponent punishPillarComponent = value?.GetComponent<PunishPillarComponent>();
			if (punishPillarComponent != null && punishPillarComponent.bindStudent != null)
			{
				StudentReleaseMessageRequest_C2S request = new StudentReleaseMessageRequest_C2S
				{
					pillarUID = value.UID,
					studentUID = punishPillarComponent.bindStudent.UID
				};
				MonoSingletonT<RoomManager>.Instance.GetSkillMessageHandler().ReleaseStudentOnServer(0uL, request);
			}
		}
	
		if (PortDllVm.HasHookMethod("ReleaseStudentsFromPillars")) PortDllVm.PostfixByMethod("ReleaseStudentsFromPillars", this, null, null);}

	public void ClassPrepare(ulong ringUID = 0uL, bool allowSinglePlayerDebug = false)
	{
		if (PortDllVm.HasHookMethod("ClassPrepare")) PortDllVm.PrefixByMethod("ClassPrepare", this, new object[] { ringUID, allowSinglePlayerDebug });
		if (!MonoSingletonT<NetManager>.Instance.IsHost() || curState != EClassroomState.BeforeClass || IsAssigningClassRoles)
		{
			return;
		}
		currentRing = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(ringUID);
		if (ringUID == 0L && MonoSingletonT<UnitManager>.Instance.localPlayer != null)
		{
			currentRing = FindNearestRing();
		}
		if (currentRing == null || currentRing.ID != 4007 || !currentRing.isActived || currentRing.GetComponent<StartClassRingComponent>() == null)
		{
			return;
		}
		StudentNPCSpawner studentNPCSpawner = ((currentRing.model != null) ? currentRing.model.GetComponent<StudentNPCSpawner>() : null);
		if (studentNPCSpawner == null)
		{
			Debug.LogWarning("上课铃没有配置 StudentNPCSpawner，无法开始上课。");
			return;
		}
		ClassroomConfig classroomConfig = UnityEngine.Object.FindFirstObjectByType<ClassroomConfig>();
		if (classroomConfig == null || classroomConfig.classroomTransList.IsNullOrEmpty())
		{
			return;
		}
		ClassroomItem classroomItem = null;
		float num = float.MaxValue;
		foreach (ClassroomItem classroomTrans in classroomConfig.classroomTransList)
		{
			if (!(classroomTrans == null) && classroomTrans.floorIndex > 0)
			{
				float sqrMagnitude = (classroomTrans.transform.position - currentRing.Position).sqrMagnitude;
				if (!(sqrMagnitude >= num))
				{
					num = sqrMagnitude;
					classroomItem = classroomTrans;
				}
			}
		}
		if (classroomItem == null || classroomItem.teacherPos == null)
		{
			return;
		}
		List<Unit> list = MonoSingletonT<RoomManager>.Instance.CurrentRoom?.GetPlayers().Values.Where(IsAvailableClassPlayer).ToList();
		if (list == null || list.Count == 0 || (list.Count == 1 && !allowSinglePlayerDebug))
		{
			return;
		}
		currentFloor = classroomItem.floorIndex;
		int targetSubtype = GetTableSetSubtype(currentFloor);
		ResetClassState();
		hostPreparedClassroomFloor = classroomItem.floorIndex;
		bool flag = hostPreparedClassroomFloor == 15;
		bool flag2 = flag || hostPreparedClassroomFloor == 11;
		teacherSpawnPoint = (flag2 ? classroomItem.teacherPos : null);
		Vector3 position = classroomItem.teacherPos.position;
		int num2 = 0;
		while (!flag && num2 < list.Count)
		{
			Unit unit = list[num2];
			if (unit != null && unit.isPlayer && unit.isActived && (unit.LastArrivedFloor ?? 2) != currentFloor)
			{
				(Vector3, Vector3) playerRoomInitPosition = MonoSingletonT<RoomManager>.Instance.GetPlayerRoomInitPosition(num2, currentFloor);
				TeleportClassPlayer(unit, playerRoomInitPosition.Item1, playerRoomInitPosition.Item2, currentFloor);
			}
			num2++;
		}
		IsAssigningClassRoles = true;
		try
		{
			if (false)
			{
				Unit unit2 = list[0];
				if (flag || (flag2 && unit2.IsTeacher))
				{
					RememberRoundPlacement(unit2, 0);
				}
				else if (unit2.IsTeacher)
				{
					TeleportClassPlayer(unit2, position, Vector3.zero);
				}
			}
			else if (!AssignClassTeacher(list, position, flag2, flag))
			{
				ClearRoundPlacements();
				Debug.LogWarning("上课身份分配未完成，请重新按铃。");
				return;
			}
			ChangeState(EClassroomState.Prepare);
		}
		finally
		{
			IsAssigningClassRoles = false;
		}
		List<cfg.Unit> list2 = Tables.TbUnit.DataList.FindAll((cfg.Unit unit3) => unit3.SubType == targetSubtype && !string.IsNullOrWhiteSpace(unit3.ModelPath));
		cfg.Unit unitConfig = ((list2.Count > 0) ? list2[UnityEngine.Random.Range(0, list2.Count)] : null);
		HostLoadTableSettingScene(unitConfig, classroomItem.LayoutPosition, studentNPCSpawner, classroomItem);
		MonoSingletonT<NetManager>.Instance.SetRoomStarted(started: true);
	
		if (PortDllVm.HasHookMethod("ClassPrepare")) PortDllVm.PostfixByMethod("ClassPrepare", this, new object[] { ringUID, allowSinglePlayerDebug }, null);}

	private void TryPlayBusStartSound()
	{
		if (PortDllVm.HasHookMethod("TryPlayBusStartSound")) PortDllVm.PrefixByMethod("TryPlayBusStartSound", this, null);
		TableSettingComponent tableSettingComponent = currentSetting;
		if (busStartSoundPending && !(tableSettingComponent?.owner?.model == null) && tableSettingComponent.owner.UnitTable?.SubType == GetTableSetSubtype(11))
		{
			busStartSoundPending = false;
			BusBoardingArea componentInChildren = tableSettingComponent.owner.model.GetComponentInChildren<BusBoardingArea>(includeInactive: true);
			if (componentInChildren != null)
			{
				MonoSingletonT<AudioManager>.Instance.PlayOneShot(AudioEvents.sfx_BusMove_sfx, componentInChildren.CabinCenter);
			}
		}
	
		if (PortDllVm.HasHookMethod("TryPlayBusStartSound")) PortDllVm.PostfixByMethod("TryPlayBusStartSound", this, null, null);}

	private void BoardBusStudents()
	{
		if (PortDllVm.HasHookMethod("BoardBusStudents")) PortDllVm.PrefixByMethod("BoardBusStudents", this, null);
		TableSettingComponent tableSettingComponent = currentSetting;
		if (curState != EClassroomState.Classing || hostPreparedClassroomFloor != 11 || tableSettingComponent == null || !tableSettingComponent.loadFinished || tableSettingComponent.owner?.model == null || tableSettingComponent.owner.UnitTable?.SubType != GetTableSetSubtype(11))
		{
			return;
		}
		Room currentRoom = MonoSingletonT<RoomManager>.Instance.CurrentRoom;
		if (currentRoom == null)
		{
			return;
		}
		BusBoardingArea componentInChildren = tableSettingComponent.owner.model.GetComponentInChildren<BusBoardingArea>();
		if (componentInChildren == null || componentInChildren.studentBoardingPoint == null)
		{
			Debug.LogWarning("校巴没有配置学生上车点。", tableSettingComponent.owner.model);
			return;
		}
		Vector3 position = componentInChildren.studentBoardingPoint.position;
		List<UnitTeleportPositionMessageResponse_S2C> list = new List<UnitTeleportPositionMessageResponse_S2C>();
		foreach (Unit value in currentRoom.GetPlayers().Values)
		{
			if (IsAvailableClassPlayer(value) && value.UnitSubType == EUnitSubType.Student && !(value.transform == null) && !componentInChildren.Contains(value.Position))
			{
				list.Add(new UnitTeleportPositionMessageResponse_S2C
				{
					unitUID = value.UID,
					position = position,
					rotation = value.Rotation,
					floor = 11
				});
			}
		}
		if (list.Count == 0)
		{
			return;
		}
		UnitMessageHandler unitMessageHandler = MonoSingletonT<RoomManager>.Instance.GetUnitMessageHandler();
		foreach (UnitTeleportPositionMessageResponse_S2C item in list)
		{
			unitMessageHandler.OnUnitTeleportPositionMessageResponse(item);
		}
		MonoSingletonT<RoomManager>.Instance.BroadcastToAllExceptHost(new BusBoarding_S2C
		{
			settingUID = tableSettingComponent.owner.UID,
			passengers = list
		});
	
		if (PortDllVm.HasHookMethod("BoardBusStudents")) PortDllVm.PostfixByMethod("BoardBusStudents", this, null, null);}

	internal void TeleportClassPlayer(Unit unit, Vector3 position, Vector3 rotation, int floor = 0)
	{
		if (PortDllVm.HasHookMethod("TeleportClassPlayer")) PortDllVm.PrefixByMethod("TeleportClassPlayer", this, new object[] { unit, position, rotation, floor });
		UnitTeleportPositionMessageResponse_S2C unitTeleportPositionMessageResponse_S2C = new UnitTeleportPositionMessageResponse_S2C
		{
			unitUID = unit.UID,
			position = position,
			rotation = rotation,
			floor = floor
		};
		MonoSingletonT<RoomManager>.Instance.GetUnitMessageHandler().OnUnitTeleportPositionMessageResponse(unitTeleportPositionMessageResponse_S2C);
		MonoSingletonT<RoomManager>.Instance.BroadcastToAllExceptHost(unitTeleportPositionMessageResponse_S2C);
	
		if (PortDllVm.HasHookMethod("TeleportClassPlayer")) PortDllVm.PostfixByMethod("TeleportClassPlayer", this, new object[] { unit, position, rotation, floor }, null);}

	private bool AssignClassTeacher(List<Unit> players, Vector3 teacherPosition, bool waitForTeacherLayout, bool campusGate)
	{
		if (PortDllVm.HasHookMethod("AssignClassTeacher")) PortDllVm.PrefixByMethod("AssignClassTeacher", this, new object[] { players, teacherPosition, waitForTeacherLayout });
		int num = 1;
		if (players == null || players.Count < 2)
		{
			Debug.LogWarning("至少需要两名玩家才能分配老师和学生。");
			return false;
		}
		num = Math.Min(players.Count - 1, MonoSingletonT<RoomManager>.Instance.PlayerLimit - 1);
		if (num < 1)
		{
			Debug.LogWarning("房间容量至少为两人才能分配老师和学生。");
			return false;
		}
		int num2 = Mathf.Clamp(SingletonT<RoomRuleDataManager>.Instance.GetCurrentIntValue(ERoomRuleId.ClassTeacherCount), 1, num);
		List<Unit> list = players.FindAll((Unit unit2) => unit2.IsTeacher);
		List<Unit> list2 = new List<Unit>(num2);
		List<Unit> list3 = new List<Unit>(players);
		AddRandomTeachers(list.FindAll((Unit unit2) => unit2.ID == 1002), list2, num2);
		RemoveSelectedTeachers(list3, list2);
		AddRandomTeachers(list3.FindAll((Unit unit2) => unit2.IsTeacher), list2, num2);
		RemoveSelectedTeachers(list3, list2);
		if (num2 == 1 && list.Count == 0)
		{
			AddRandomTeachers(list3.FindAll((Unit unit2) => !lastClassTeacherJoinIDs.Contains(GetClassPlayerJoinID(unit2))), list2, num2);
			RemoveSelectedTeachers(list3, list2);
		}
		AddRandomTeachers(list3, list2, num2);
		NetworkConnectionToClient connectByPlayerUID = MonoSingletonT<RoomManager>.Instance.GetConnectByPlayerUID(MonoSingletonT<UnitManager>.Instance.localPlayerUID);
		int num3 = 0;
		foreach (Unit player in players)
		{
			int num4 = list2.IndexOf(player);
			bool flag = num4 >= 0;
			bool flag2 = flag & waitForTeacherLayout;
			RoundPlacement roundPlacement = ((campusGate | flag2) ? RememberRoundPlacement(player, flag ? num4 : num3++) : null);
			if ((roundPlacement != null) & flag)
			{
				roundPlacement.teacherCount = num2;
			}
			if (player.IsTeacher != flag)
			{
				ForceChangeIndentifyMessageRequest_C2S request = new ForceChangeIndentifyMessageRequest_C2S
				{
					unitUID = player.UID,
					isTeacher = flag,
					position = ((flag && !waitForTeacherLayout) ? teacherPosition : Vector3.zero)
				};
				Unit unit = MonoSingletonT<RoomManager>.Instance.GetClassroomMessageHandler().OnForceChangeIndentifyMessageRequest(connectByPlayerUID, request, flag2 && roundPlacement != null);
				if (flag2 && roundPlacement != null && unit != null)
				{
					roundPlacement.hiddenTeacherUID = unit.UID;
				}
			}
			else if (flag && !waitForTeacherLayout)
			{
				TeleportClassPlayer(player, teacherPosition, Vector3.zero);
			}
		}
		return MonoSingletonT<RoomManager>.Instance.CurrentRoom.GetPlayers().Values.Count((Unit unit2) => IsAvailableClassPlayer(unit2) && unit2.IsTeacher) == num2;
	}

	private static void AddRandomTeachers(List<Unit> candidates, List<Unit> selectedTeachers, int targetCount)
	{
		if (PortDllVm.HasHookMethod("AddRandomTeachers")) PortDllVm.PrefixByMethod("AddRandomTeachers", null, new object[] { candidates, selectedTeachers, targetCount });
		while (selectedTeachers.Count < targetCount && candidates.Count > 0)
		{
			int index = UnityEngine.Random.Range(0, candidates.Count);
			selectedTeachers.Add(candidates[index]);
			candidates.RemoveAt(index);
		}
	
		if (PortDllVm.HasHookMethod("AddRandomTeachers")) PortDllVm.PostfixByMethod("AddRandomTeachers", null, new object[] { candidates, selectedTeachers, targetCount }, null);}

	private static void RemoveSelectedTeachers(List<Unit> candidates, List<Unit> selectedTeachers)
	{
		if (PortDllVm.HasHookMethod("RemoveSelectedTeachers")) PortDllVm.PrefixByMethod("RemoveSelectedTeachers", null, new object[] { candidates, selectedTeachers });
		for (int num = candidates.Count - 1; num >= 0; num--)
		{
			if (selectedTeachers.Contains(candidates[num]))
			{
				candidates.RemoveAt(num);
			}
		}
	
		if (PortDllVm.HasHookMethod("RemoveSelectedTeachers")) PortDllVm.PostfixByMethod("RemoveSelectedTeachers", null, new object[] { candidates, selectedTeachers }, null);}

	public Unit FindNearestRing()
	{
		if (PortDllVm.HasHookMethod("FindNearestRing")) PortDllVm.PrefixByMethod("FindNearestRing", this, null);
		float num = float.MaxValue;
		Unit result = null;
		foreach (Unit value in MonoSingletonT<UnitManager>.Instance.unitsDict.Values)
		{
			if (value != null && value.ID == 4007 && value.isActived && !(value.transform == null) && value.GetComponent<StartClassRingComponent>() != null)
			{
				float sqrMagnitude = (value.Position - MonoSingletonT<UnitManager>.Instance.localPlayer.Position).sqrMagnitude;
				if (!(sqrMagnitude >= num))
				{
					num = sqrMagnitude;
					result = value;
				}
			}
		}
		return result;
	}

	public async void HostLoadTableSettingScene(cfg.Unit unitConfig, Vector3 createPos, StudentNPCSpawner npcSpawner, ClassroomItem classroom = null)
	{
		ClassroomConfig active = ClassroomConfig.Active;
		if (((object)active != null && active.IsLeavingRoom) || !MonoSingletonT<NetManager>.Instance.IsHost())
		{
			return;
		}
		string scenePath = unitConfig?.ModelPath;
		if (string.IsNullOrWhiteSpace(scenePath))
		{
			BeginRoundPlacement(0uL);
			await StartClassroomNpcs(npcSpawner, classroom);
			return;
		}
		int loadVersion = ++classroomLoadVersion;
		SceneManager sceneManager = MonoSingletonT<SceneManager>.Instance;
		int roomSceneVersion = sceneManager.SceneChangeVersion;
		RoomManager roomManager = MonoSingletonT<RoomManager>.Instance;
		Room room = roomManager.CurrentRoom;
		double sceneLoadStarted = Time.realtimeSinceStartupAsDouble;
		ObjectModel objModel;
		UnitDataNet dataNet;
		Unit settingUnit;
		TableSettingComponent tableComp;
		GameObject settingObject;
		using (ClassroomConfig.RoundLayoutLoad layoutLoad = BeginRoundLayoutLoad(unitConfig.Id))
		{
			UnityEngine.SceneManagement.Scene scene = ((layoutLoad == null) ? (await ClassroomLayoutScene.LoadAsync(scenePath, IsCurrentLoad)) : (await layoutLoad.LoadAsync(scenePath, IsCurrentLoad)));
			UnityEngine.SceneManagement.Scene scene2 = scene;
			if (!IsCurrentLoad() || !scene2.IsValid() || !scene2.isLoaded)
			{
				if (IsCurrentLoad())
				{
					ClearRoundPlacements();
				}
				if (layoutLoad == null)
				{
					ClassroomLayoutScene.Unload(scene2);
				}
				return;
			}
			GameObject gameObject = scene2.GetRootGameObjects().FirstOrDefault((GameObject o) => o.GetComponent<TableSettingConfig>() != null);
			objModel = ((gameObject != null) ? gameObject.GetComponent<ObjectModel>() : null);
			if (objModel == null)
			{
				ClearRoundPlacements();
				if (layoutLoad == null)
				{
					ClassroomLayoutScene.Unload(scene2);
				}
				return;
			}
			Vector3 rot = Vector3.zero;
			if (gameObject.TryGetComponent<CampusGateLayoutConfig>(out var campus))
			{
				createPos = gameObject.transform.position;
				rot = gameObject.transform.eulerAngles;
			}
			dataNet = MonoSingletonT<UnitManager>.Instance.CreateUnitNetData(unitConfig.Id, createPos, rot, null, 0uL, syncMsg: false, fromPool: false);
			NetworkQualityLog.RecordClassroomLayout(dataNet.UID, "scene_load_finished", 0, (Time.realtimeSinceStartupAsDouble - sceneLoadStarted) * 1000.0);
			BeginBookLayout(dataNet.UID, (EBookSubject)UnityEngine.Random.Range(0, 3));
			settingUnit = MonoSingletonT<UnitManager>.Instance.CreateCommonUnitAndBindObject(dataNet, MonoSingletonT<NetManager>.Instance.IsHost(), objModel);
			tableComp = settingUnit?.GetComponent<TableSettingComponent>();
			if (tableComp == null || !IsCurrentLoad())
			{
				if (IsCurrentLoad())
				{
					ClearRoundPlacements();
				}
				DiscardLayout(scene2, settingUnit, dataNet.UID, objModel, layoutLoad == null);
				return;
			}
			RadioExerciseSetting radioExerciseSetting = ConfigManager.RadioExerciseSetting;
			LoadTableSettingSceneResponse_S2C message = new LoadTableSettingSceneResponse_S2C
			{
				bookSubject = BookSubject,
				scenePath = scenePath,
				dataNet = dataNet,
				radioExerciseChartId = ((dataNet.ID == radioExerciseSetting?.layoutId) ? radioExerciseSetting.chartId : 0)
			};
			if (campus != null)
			{
				if (campus.teacherSpawn != null)
				{
					teacherSpawnPoint = campus.teacherSpawn;
				}
				campusStudentSpawn = campus.studentSpawner;
			}
			BeginRoundPlacement(tableComp.owner.UID);
			BindRadioExerciseLayout(dataNet, message.radioExerciseChartId);
			MonoSingletonT<RoomManager>.Instance.BroadcastToAllExceptHost(message);
			tableComp.CreateUnitFromModel();
			await UniTask.WaitUntil(() => !IsCurrentLoad() || tableComp.loadFinished || tableComp.LoadFailed || !settingUnit.isActived || settingUnit.UID != dataNet.UID || settingUnit.model != objModel);
			if (!IsCurrentLoad() || !tableComp.loadFinished || tableComp.LoadFailed || !settingUnit.isActived || settingUnit.UID != dataNet.UID || settingUnit.model != objModel)
			{
				if (IsCurrentLoad())
				{
					ClearRoundPlacements();
				}
				DiscardLayout(scene2, settingUnit, dataNet.UID, objModel, layoutLoad == null);
				return;
			}
			currentSetting = tableComp;
			currentLayoutScene = scene2;
			layoutLoad?.Commit();
			ClassroomConfig.Active?.SetCampusLayout(campus);
			if (classroom != null && classroom.floorIndex == 12)
			{
				foreach (Unit allUnit in tableComp.allUnits)
				{
					allUnit.GetComponent<BroomStorageComponent>()?.TrySpawnInitialBroom();
				}
			}
			OnRoundPlacementLayoutReady(tableComp.owner.UID);
			if (curState == EClassroomState.Classing)
			{
				BoardBusStudents();
			}
			TryPlayBusStartSound();
			settingObject = ((settingUnit.model != null) ? settingUnit.model.gameObject : null);
			if (settingObject == null)
			{
				return;
			}
			if (campus == null)
			{
				await RefreshTableObstaclesAsync(settingObject);
			}
			else if (campus.NavigationReadyFrame > Time.frameCount)
			{
				await UniTask.DelayFrame(campus.NavigationReadyFrame - Time.frameCount);
			}
			if (!IsCurrentLoad() || settingObject == null || currentSetting != tableComp || !settingUnit.isActived || settingUnit.model == null || settingUnit.model.gameObject != settingObject)
			{
				return;
			}
			if (classroom != null && classroom.floorIndex == 12)
			{
				await SpawnCleaningLeftoversAsync(settingObject, classroom, IsCurrentLoad);
				if (!IsCurrentLoad() || currentSetting != tableComp || settingObject == null)
				{
					return;
				}
			}
			if (campus != null)
			{
				CampusGateLayoutComponent component = settingUnit.GetComponent<CampusGateLayoutComponent>();
				if (component != null)
				{
					component.CacheDestinations();
					await component.StockShopsAsync(tableComp.allUnits, CurrentMarket);
					if (!CurrentMarket())
					{
						return;
					}
				}
				if (campus.studentSpawner != null)
				{
					npcSpawner = campus.studentSpawner;
				}
			}
			await StartClassroomNpcs(npcSpawner, classroom, campus);
		}
		bool CurrentMarket()
		{
			if (IsCurrentLoad() && currentSetting == tableComp && settingObject != null && settingUnit.isActived && settingUnit.UID == dataNet.UID)
			{
				return settingUnit.model == objModel;
			}
			return false;
		}
		bool IsCurrentLoad()
		{
			if (this != null && loadVersion == classroomLoadVersion && sceneManager != null && sceneManager.SceneChangeVersion == roomSceneVersion && roomManager != null && room != null && roomManager.CurrentRoom == room && NetworkServer.active)
			{
				return IsPreparingOrClassing;
			}
			return false;
		}
	}

	private async UniTask StartClassroomNpcs(StudentNPCSpawner npcSpawner, ClassroomItem classroom, CampusGateLayoutConfig campus = null)
	{
		NavMeshLink[] array = ((campus != null) ? campus.navigationLinks : null);
		if (array == null || array.Length == 0)
		{
			array = UnityEngine.Object.FindObjectsByType<NavMeshLink>(FindObjectsSortMode.None);
		}
		NavMeshLink[] array2 = array;
		foreach (NavMeshLink navMeshLink in array2)
		{
			if (navMeshLink != null && navMeshLink.isActiveAndEnabled)
			{
				navMeshLink.UpdateLink();
			}
		}
		if (npcSpawner != null)
		{
			await MonoSingletonT<StudentNPCManager>.Instance.CreateNPCsAsync(new StudentNPCSpawner[1] { npcSpawner }, classroom);
		}
	}

	internal async void OnResponseLoadTableSettingScene(string scenePath, UnitDataNet dataNet, EBookSubject subject, ClientClassSettingWait wait)
	{
		ClassroomConfig active = ClassroomConfig.Active;
		if ((object)active != null && active.IsLeavingRoom)
		{
			wait.Cancel();
		}
		else
		{
			if (MonoSingletonT<NetManager>.Instance.IsHost())
			{
				return;
			}
			double sceneLoadStarted = Time.realtimeSinceStartupAsDouble;
			NetworkQualityLog.RecordClassroomLayout(dataNet.UID, "scene_load_started");
			using ClassroomConfig.RoundLayoutLoad layoutLoad = BeginRoundLayoutLoad(dataNet.ID);
			UnityEngine.SceneManagement.Scene scene = ((layoutLoad == null) ? (await ClassroomLayoutScene.LoadAsync(scenePath, () => wait.IsCurrent)) : (await layoutLoad.LoadAsync(scenePath, () => wait.IsCurrent)));
			UnityEngine.SceneManagement.Scene scene2 = scene;
			NetworkQualityLog.RecordClassroomLayout(dataNet.UID, "scene_load_finished", 0, (Time.realtimeSinceStartupAsDouble - sceneLoadStarted) * 1000.0);
			if (!wait.IsCurrent || !scene2.IsValid() || !scene2.isLoaded)
			{
				if (wait.IsSameLoad)
				{
					ReportRoundPlacementLayoutFailure(dataNet.UID);
				}
				wait.Cancel();
				if (layoutLoad == null)
				{
					ClassroomLayoutScene.Unload(scene2);
				}
				return;
			}
			GameObject[] rootGameObjects = scene2.GetRootGameObjects();
			GameObject tableSetting = rootGameObjects.FirstOrDefault((GameObject o) => o.GetComponent<TableSettingConfig>() != null);
			ObjectModel objModel = ((tableSetting != null) ? tableSetting.GetComponent<ObjectModel>() : null);
			if (objModel == null)
			{
				ReportRoundPlacementLayoutFailure(dataNet.UID);
				wait.Cancel();
				if (layoutLoad == null)
				{
					ClassroomLayoutScene.Unload(scene2);
				}
				return;
			}
			double realtimeSinceStartupAsDouble = Time.realtimeSinceStartupAsDouble;
			BeginBookLayout(dataNet.UID, subject);
			Unit settingUnit = MonoSingletonT<UnitManager>.Instance.CreateCommonUnitAndBindObject(dataNet, isLocal: false, objModel);
			NetworkQualityLog.RecordClassroomLayout(dataNet.UID, "root_bound", 0, (Time.realtimeSinceStartupAsDouble - realtimeSinceStartupAsDouble) * 1000.0);
			List<ClassroomUnitSpawn> list = await wait.WaitForManifest();
			TableSettingComponent tableSettingComponent = null;
			if (list != null && wait.IsCurrent && settingUnit != null && settingUnit.isActived && settingUnit.UID == dataNet.UID && settingUnit.model == objModel)
			{
				settingUnit.GetComponent<TableSettingComponent>()?.OnResponseLoadSetting(list, wait);
				tableSettingComponent = await wait.WaitForSetting();
			}
			if (!wait.IsCurrent || tableSettingComponent == null || settingUnit == null || !settingUnit.isActived || settingUnit.UID != dataNet.UID || settingUnit.model != objModel || tableSettingComponent.owner != settingUnit)
			{
				if (wait.IsSameLoad)
				{
					ReportRoundPlacementLayoutFailure(dataNet.UID);
				}
				wait.Cancel();
				DiscardLayout(scene2, settingUnit, dataNet.UID, objModel, layoutLoad == null);
			}
			else
			{
				currentSetting = tableSettingComponent;
				currentLayoutScene = scene2;
				layoutLoad?.Commit();
				ClassroomConfig.Active?.SetCampusLayout(tableSetting.GetComponent<CampusGateLayoutConfig>());
				OnRoundPlacementLayoutReady(tableSettingComponent.owner.UID);
				wait.ApplyPendingBusTeleport();
				TryPlayBusStartSound();
			}
		}
	}

	private static ClassroomConfig.RoundLayoutLoad BeginRoundLayoutLoad(int layoutId)
	{
		ClassroomConfig active = ClassroomConfig.Active;
		if (layoutId != 7057 || !(active != null))
		{
			return null;
		}
		return new ClassroomConfig.RoundLayoutLoad(active);
	}

	private static void DiscardLayout(UnityEngine.SceneManagement.Scene scene, Unit unit, ulong uid, ObjectModel model, bool unloadScene)
	{
		if (PortDllVm.HasHookMethod("DiscardLayout")) PortDllVm.PrefixByMethod("DiscardLayout", null, new object[] { scene, unit, uid, model });
		if (unit != null && unit.isActived && unit.UID == uid && model != null && unit.model == model && MonoSingletonT<UnitManager>.IsSingletonActive() && MonoSingletonT<UnitManager>.Instance.GetUnitByUID(uid) == unit)
		{
			TableSettingComponent component = unit.GetComponent<TableSettingComponent>();
			if (component != null && component.loadFinished)
			{
				component.ReleaseBoundUnits();
			}
			unit.Back();
		}
		if (unloadScene)
		{
			ClassroomLayoutScene.Unload(scene);
		}
	if (PortDllVm.HasHookMethod("DiscardLayout")) PortDllVm.PostfixByMethod("DiscardLayout", null, new object[] { scene, unit, uid, model }, null);
	}

	private async UniTask RefreshTableObstaclesAsync(GameObject settingObject)
	{
		List<NavMeshObstacle> obstacles = (from obstacle in settingObject.GetComponentsInChildren<NavMeshObstacle>(includeInactive: true)
			where obstacle.isActiveAndEnabled && obstacle.carving
			select obstacle).ToList();
		if (obstacles.Count == 0)
		{
			return;
		}
		float waitTime = 0f;
		foreach (NavMeshObstacle item in obstacles)
		{
			if (item.carveOnlyStationary)
			{
				waitTime = Mathf.Max(waitTime, item.carvingTimeToStationary);
			}
			item.enabled = false;
		}
		try
		{
			await UniTask.DelayFrame(1);
		}
		finally
		{
			foreach (NavMeshObstacle item2 in obstacles)
			{
				if (item2 != null)
				{
					item2.enabled = true;
				}
			}
		}
		if (!(settingObject == null))
		{
			if (waitTime > 0f)
			{
				await UniTask.Delay(Mathf.CeilToInt(waitTime * 1000f));
			}
			await UniTask.DelayFrame(2);
		}
	}

	public static string GetClassroomNameKey(int floor)
	{
		if (PortDllVm.HasHookMethod("GetClassroomNameKey")) PortDllVm.PrefixByMethod("GetClassroomNameKey", null, new object[] { floor });
		return $"Unit_Floor_{floor}";
	}

	internal static bool IsClassroomFloor(int floor)
	{
		if (PortDllVm.HasHookMethod("IsClassroomFloor")) PortDllVm.PrefixByMethod("IsClassroomFloor", null, new object[] { floor });
		if (floor >= 1)
		{
			return floor <= 15;
		}
		return false;
	}

	internal static bool IsPlaygroundFloor(int floor)
	{
		if (floor != 1)
		{
			return floor == 14;
		}
		return true;
	}

	public int GetTableSetSubtype(int floor)
	{
		if (PortDllVm.HasHookMethod("GetTableSetSubtype")) PortDllVm.PrefixByMethod("GetTableSetSubtype", this, new object[] { floor });
		return LayoutSubtypeForFloor(floor);
	}

	public static int LayoutSubtypeForFloor(int floor)
	{
		if (PortDllVm.HasHookMethod("LayoutSubtypeForFloor")) PortDllVm.PrefixByMethod("LayoutSubtypeForFloor", null, new object[] { floor });
		int num = (IsClassroomFloor(floor) ? floor : 2);
		return 700 + num;
	}

	public void ClassEnd(bool teacherWin)
	{
		if (PortDllVm.HasHookMethod("ClassEnd")) PortDllVm.PrefixByMethod("ClassEnd", this, new object[] { teacherWin });
		FinishClass(teacherWin, null);
	
		if (PortDllVm.HasHookMethod("ClassEnd")) PortDllVm.PostfixByMethod("ClassEnd", this, new object[] { teacherWin }, null);}

	private void FinishClass(bool teacherWin, SteamMatchOutcome? outcome, bool allowDuringPrepare = false)
	{
		if (PortDllVm.HasHookMethod("FinishClass")) PortDllVm.PrefixByMethod("FinishClass", this, new object[] { teacherWin, outcome, allowDuringPrepare });
		if (MonoSingletonT<NetManager>.Instance.IsHost() && (curState == EClassroomState.Classing || (allowDuringPrepare && curState == EClassroomState.Prepare)))
		{
			ClassEndMessageResponse_S2C classEndMessageResponse_S2C = CreateClassFinishResult(teacherWin);
			MonoSingletonT<SteamAchievementManager>.Instance.RecordServerClassAchievements(classEndMessageResponse_S2C, classTimeCount, outcome);
			MonoSingletonT<SteamAchievementManager>.Instance.RecordLocalClassAchievements(classEndMessageResponse_S2C);
			GiftListSession.RecordResult(classEndMessageResponse_S2C);
			if (outcome.HasValue && hostRoundTelemetry.TryFinish(out var snapshot))
			{
				SteamTelemetry.RecordHostRound(snapshot, outcome.Value);
			}
			ChangeState(EClassroomState.ClassFinish);
			ShowClassResult(classEndMessageResponse_S2C);
			MonoSingletonT<RoomManager>.Instance.BroadcastToAllExceptHost(classEndMessageResponse_S2C);
		}
	
		if (PortDllVm.HasHookMethod("FinishClass")) PortDllVm.PostfixByMethod("FinishClass", this, new object[] { teacherWin, outcome, allowDuringPrepare }, null);}

	internal void ShowClassResult(ClassEndMessageResponse_S2C result)
	{
		UIClassFinishData data = new UIClassFinishData(result);
		CampusDeliveryFeedback activeDelivery = UIScreenFader.ActiveDelivery;
		if (activeDelivery != null && currentFloor == 15)
		{
			activeDelivery.AfterDelivery = () =>
			{
				if (curState == EClassroomState.ClassFinish)
				{
					SingletonT<UIManager>.Instance.ShowUI(EUIWindowType.ClassFinish, data);
				}
			};
		}
		else
		{
			SingletonT<UIManager>.Instance.ShowUI(EUIWindowType.ClassFinish, data);
		}
	}

	private ClassEndMessageResponse_S2C CreateClassFinishResult(bool teacherWin)
	{
		if (PortDllVm.HasHookMethod("CreateClassFinishResult")) PortDllVm.PrefixByMethod("CreateClassFinishResult", this, new object[] { teacherWin });
		List<Unit> list = MonoSingletonT<UnitManager>.Instance.playerList.FindAll((Unit player) => player != null && player.isPlayer && !player.IsInBackrooms);
		Dictionary<ulong, int> dictionary = new Dictionary<ulong, int>();
		int num = 0;
		int num2 = 0;
		foreach (Unit item in list)
		{
			if (item.IsStudent)
			{
				num2++;
				BeCatchedComponent component = item.GetComponent<BeCatchedComponent>();
				MountingPointDataNet mountingPointNet = item.GetData<RoleData>().NetData.MountingPointNet;
				if (component?.catcher != null && mountingPointNet.HaveValue && mountingPointNet.MountingUID != 0L && mountingPointNet.MountingUID == component.catcher.UID)
				{
					num++;
					ulong capturingTeacherUID = component.CapturingTeacherUID;
					dictionary.TryGetValue(capturingTeacherUID, out var value);
					dictionary[capturingTeacherUID] = value + 1;
				}
			}
		}
		List<ClassFinishPlayerScore> list2 = new List<ClassFinishPlayerScore>();
		foreach (Unit item2 in list)
		{
			float value2 = 0f;
			if (item2.IsTeacher)
			{
				dictionary.TryGetValue(item2.UID, out var value3);
				value2 = value3;
			}
			else
			{
				playerScoreList.TryGetValue(item2.UID, out value2);
			}
			list2.Add(new ClassFinishPlayerScore
			{
				uid = item2.UID,
				steamID = item2.GetData<RoleData>().NetData.SteamID,
				playerName = item2.GetPlayerUnitName(),
				isTeacher = item2.IsTeacher,
				score = value2
			});
		}
		list2.Sort((ClassFinishPlayerScore left, ClassFinishPlayerScore right) =>
		{
			int num3 = right.isTeacher.CompareTo(left.isTeacher);
			if (num3 != 0)
			{
				return num3;
			}
			int num4 = right.score.CompareTo(left.score);
			return (num4 == 0) ? left.uid.CompareTo(right.uid) : num4;
		});
		return new ClassEndMessageResponse_S2C
		{
			isTeacherWin = teacherWin,
			isRadioExercise = IsRadioExerciseClass,
			studentScore = currentTrickCount,
			studentTargetScore = GetStudentTargetScore(num2),
			teacherScore = num,
			studentCount = num2,
			playerScores = list2.ToArray()
		};
	}

	private float GetStudentTargetScore(int studentCount)
	{
		if (PortDllVm.HasHookMethod("GetStudentTargetScore")) PortDllVm.PrefixByMethod("GetStudentTargetScore", this, new object[] { studentCount });
		if (!DebugUseTargetScore1000)
		{
			return StudentNumBalanceConfig.GetStudentTargetScore(studentCount);
		}
		return 1000f;
	}

	public void SetDebugTargetScore1000(bool enabled)
	{
		if (NetRuntime.IsServer && curState == EClassroomState.Classing && enabled != DebugUseTargetScore1000)
		{
			ClassroomStateChangeMessageResponse_S2C classroomStateChangeMessageResponse_S2C = CreateClassroomStateResponse(curState);
			classroomStateChangeMessageResponse_S2C.debugUseTargetScore1000 = enabled;
			classroomStateChangeMessageResponse_S2C.clock.revision++;
			MonoSingletonT<RoomManager>.Instance.BroadcastToAllExceptHost(classroomStateChangeMessageResponse_S2C);
			ApplyPhaseClock(classroomStateChangeMessageResponse_S2C);
			float studentTargetScore = StudentTargetScore;
			if (studentTargetScore > 0f && currentTrickCount >= studentTargetScore)
			{
				FinishClass(teacherWin: false, SteamMatchOutcome.StudentTrick);
			}
		}
	}

	public void AddTrickCount(ulong playerUID, float count, bool applyScoreMultiplier = true)
	{
		AddTrickCount(playerUID, count, applyScoreMultiplier, 0uL);
	}

	public void AddTrickCount(ulong playerUID, float count, bool applyScoreMultiplier, ulong sourceLayoutUID, int radioExerciseQuestion = 0)
	{
		if (PortDllVm.HasHookMethod("AddTrickCount")) PortDllVm.PrefixByMethod("AddTrickCount", this, new object[] { playerUID, count, applyScoreMultiplier });
		if (!(count > 0f) || currentFloor != 15)
		{
			if ((count > 0f) & applyScoreMultiplier)
			{
				count = GameUtility.CalculateScore(count);
			}
			TrickCountChangeMessageRequest_C2S trickCountChangeMessageRequest_C2S = new TrickCountChangeMessageRequest_C2S
			{
				unitUID = playerUID,
				changedCount = count,
				sourceLayoutUID = sourceLayoutUID,
				radioExerciseQuestion = radioExerciseQuestion
			};
			if (MonoSingletonT<NetManager>.Instance.IsHost())
			{
				NetworkConnectionToClient connectByPlayerUID = MonoSingletonT<RoomManager>.Instance.GetConnectByPlayerUID(MonoSingletonT<UnitManager>.Instance.localPlayerUID);
				MonoSingletonT<RoomManager>.Instance.GetClassroomMessageHandler().OnTrickCountChangeMessageRequest(connectByPlayerUID, trickCountChangeMessageRequest_C2S);
			}
			else
			{
				MonoSingletonT<RoomManager>.Instance.SendToServer(trickCountChangeMessageRequest_C2S);
			}
		}
	
		if (PortDllVm.HasHookMethod("AddTrickCount")) PortDllVm.PostfixByMethod("AddTrickCount", this, new object[] { playerUID, count, applyScoreMultiplier }, null);}

	public void OnResponseTrickCountData(ulong uid, float count, bool playgroundMusic = false, bool showTrickGain = true)
	{
		if (PortDllVm.HasHookMethod("OnResponseTrickCountData")) PortDllVm.PrefixByMethod("OnResponseTrickCountData", this, new object[] { uid, count, playgroundMusic });
		float previousScore = currentTrickCount;
		currentTrickCount += count;
		if (mechanismRoundActive)
		{
			mechanismProgressDirty = true;
		}
		Unit localPlayer = MonoSingletonT<UnitManager>.Instance.localPlayer;
		if (curState == EClassroomState.Classing && count > 0f && localPlayer != null && localPlayer.IsStudent && uid == localPlayer.UID)
		{
			SteamTelemetry.MarkOnce(SteamTelemetryEvent.CoreActionCompleted);
		}
		if (playerScoreList.TryGetValue(uid, out var value))
		{
			playerScoreList.SetKeyValue(uid, value + count);
		}
		else
		{
			playerScoreList.SetKeyValue(uid, count);
		}
		MsgCenter.Broadcast(MsgID.OnTrickCountChanged);
		if (showTrickGain)
		{
			MsgCenter.Broadcast(MsgID.OnPlayerTrickCountChanged, uid, count, playgroundMusic);
		}
		float studentTargetScore = StudentTargetScore;
		if (ReachesStudentTarget(currentTrickCount, studentTargetScore))
		{
			MonoSingletonT<SteamAchievementManager>.Instance.RecordServerTrickScore(uid, previousScore, currentTrickCount, studentTargetScore, classTimeCount, curState == EClassroomState.Classing);
			FinishClass(teacherWin: false, SteamMatchOutcome.StudentTrick);
		}
	
		if (PortDllVm.HasHookMethod("OnResponseTrickCountData")) PortDllVm.PostfixByMethod("OnResponseTrickCountData", this, new object[] { uid, count, playgroundMusic }, null);}

	public void OnStudentGetCatched(Unit student)
	{
		if (PortDllVm.HasHookMethod("OnStudentGetCatched")) PortDllVm.PrefixByMethod("OnStudentGetCatched", this, new object[] { student });
		if (student != null)
		{
			if (NetRuntime.IsServer && student.isPlayer && student.IsStudent && !catchedPlayerList.Contains(student.UID))
			{
				catchedPlayerList.Add(student.UID);
				PublishCaughtStudents();
			}
			if (student.UID == MonoSingletonT<UnitManager>.Instance.localPlayerUID)
			{
				ClassroomNotify.LocalStudentPunished();
			}
			MsgCenter.Broadcast(MsgID.OnStudentGetCaught);
			CheckIfAllStudengPunished();
		}
	
		if (PortDllVm.HasHookMethod("OnStudentGetCatched")) PortDllVm.PostfixByMethod("OnStudentGetCatched", this, new object[] { student }, null);}

	public void OnStudentGetRelease(Unit student)
	{
		if (PortDllVm.HasHookMethod("OnStudentGetRelease")) PortDllVm.PrefixByMethod("OnStudentGetRelease", this, new object[] { student });
		if (student != null && NetRuntime.IsServer && student.isPlayer && student.IsStudent)
		{
			if (catchedPlayerList.Remove(student.UID))
			{
				PublishCaughtStudents();
			}
			CancelCaptureFinish();
			MsgCenter.Broadcast(MsgID.OnStudentGetCaught);
		}
	
		if (PortDllVm.HasHookMethod("OnStudentGetRelease")) PortDllVm.PostfixByMethod("OnStudentGetRelease", this, new object[] { student }, null);}

	private CaughtStudents_S2C CreateCaughtStudentsResponse()
	{
		if (PortDllVm.HasHookMethod("CreateCaughtStudentsResponse")) PortDllVm.PrefixByMethod("CreateCaughtStudentsResponse", this, null);
		return new CaughtStudents_S2C
		{
			studentUIDs = catchedPlayerList.ToArray()
		};
	}

	private void PublishCaughtStudents()
	{
		if (PortDllVm.HasHookMethod("PublishCaughtStudents")) PortDllVm.PrefixByMethod("PublishCaughtStudents", this, null);
		if (NetRuntime.IsServer)
		{
			MonoSingletonT<RoomManager>.Instance.BroadcastToAllExceptHost(CreateCaughtStudentsResponse());
		}
	
		if (PortDllVm.HasHookMethod("PublishCaughtStudents")) PortDllVm.PostfixByMethod("PublishCaughtStudents", this, null, null);}

	public void ApplyCaughtStudents(CaughtStudents_S2C response)
	{
		if (PortDllVm.HasHookMethod("ApplyCaughtStudents")) PortDllVm.PrefixByMethod("ApplyCaughtStudents", this, new object[] { response });
		if (!NetRuntime.IsServer)
		{
			catchedPlayerList.Clear();
			if (response.studentUIDs != null)
			{
				catchedPlayerList.AddRange(response.studentUIDs);
			}
			MsgCenter.Broadcast(MsgID.OnStudentGetCaught);
		}
	
		if (PortDllVm.HasHookMethod("ApplyCaughtStudents")) PortDllVm.PostfixByMethod("ApplyCaughtStudents", this, new object[] { response }, null);}

	private void TrackLocalRoundParticipation()
	{
		if (PortDllVm.HasHookMethod("TrackLocalRoundParticipation")) PortDllVm.PrefixByMethod("TrackLocalRoundParticipation", this, null);
		if (curState == EClassroomState.Classing && !telemetryRoundParticipated)
		{
			GameRoot inst = GameRoot.Inst;
			Unit localPlayer = MonoSingletonT<UnitManager>.Instance.localPlayer;
			if (!(inst == null) && !inst.IsLoadingUIVisible && SceneHelper.CurSceneIsRoom() && NetRuntime.IsConnected && localPlayer != null && localPlayer.isActived && !(localPlayer.model == null))
			{
				telemetryRoundParticipated = true;
				telemetryRoundFloor = currentFloor;
				MonoSingletonT<SteamAchievementManager>.Instance.RecordLocalClassParticipation(localPlayer.UID);
				SteamTelemetry.MarkOnce(SteamTelemetryEvent.RoundStarted);
			}
		}
	
		if (PortDllVm.HasHookMethod("TrackLocalRoundParticipation")) PortDllVm.PostfixByMethod("TrackLocalRoundParticipation", this, null, null);}

	protected override void OnUpdate(float iDt)
	{
		if (PortDllVm.HasHookMethod("OnUpdate")) PortDllVm.PrefixByMethod("OnUpdate", this, new object[] { iDt });
		base.OnUpdate(iDt);
		TrackLocalRoundParticipation();
		if (PhaseClockPaused)
		{
			return;
		}
		if (mechanismProgressDirty)
		{
			UpdateMechanisms();
		}
		if (!preparing && !classing && !finishing)
		{
			return;
		}
		RefreshPhaseCountdown(curState);
		if (NetRuntime.IsServer)
		{
			if (classing && classTimeCount <= 0f)
			{
				classing = false;
				FinishClass(teacherWin: true, SteamMatchOutcome.TeacherTimeout);
			}
			else if (preparing && prepareTimeCount <= 0f)
			{
				ChangeState(EClassroomState.Classing);
			}
			else if (finishing && finishTimeCount <= 0f)
			{
				ChangeState(EClassroomState.BeforeClass);
			}
		}
	
		if (PortDllVm.HasHookMethod("OnUpdate")) PortDllVm.PostfixByMethod("OnUpdate", this, new object[] { iDt }, null);}

	public bool CanRingClassBell(bool isHost)
	{
		if (PortDllVm.HasHookMethod("CanRingClassBell")) PortDllVm.PrefixByMethod("CanRingClassBell", this, new object[] { isHost });
		if (!isHost)
		{
			return !MonoSingletonT<RoomManager>.Instance.ClassBellHostOnly;
		}
		return true;
	}

	private static bool IsAvailableClassPlayer(Unit player)
	{
		if (player != null && player.isPlayer && player.isActived && !player.IsDead)
		{
			return !player.IsInBackrooms;
		}
		return false;
	}

	public void SendStartClassMsg(ulong ringUID)
	{
		if (PortDllVm.HasHookMethod("SendStartClassMsg")) PortDllVm.PrefixByMethod("SendStartClassMsg", this, new object[] { ringUID });
		if (!CanRingClassBell(MonoSingletonT<NetManager>.Instance.IsHost()))
		{
			MonoSingletonT<GameNotifyManager>.Instance.ShowRejected("Unit_StartClass_HostOnly");
			return;
		}
		if (MonoSingletonT<UnitManager>.Instance.playerList.Count(IsAvailableClassPlayer) <= 1)
		{
			MonoSingletonT<GameNotifyManager>.Instance.ShowRejected("Unit_CantSingleStart");
			return;
		}
		if (MonoSingletonT<NetManager>.Instance.IsHost())
		{
			ClassPrepare(ringUID);
			return;
		}
		StartClassMessageRequest_C2S message = new StartClassMessageRequest_C2S
		{
			ringUID = ringUID
		};
		MonoSingletonT<RoomManager>.Instance.SendToServer(message);
	
		if (PortDllVm.HasHookMethod("SendStartClassMsg")) PortDllVm.PostfixByMethod("SendStartClassMsg", this, new object[] { ringUID }, null);}

	private void OnPlayerUnitRemoved(ulong playerUID, bool isStudentPlayer)
	{
		if (PortDllVm.HasHookMethod("OnPlayerUnitRemoved")) PortDllVm.PrefixByMethod("OnPlayerUnitRemoved", this, new object[] { playerUID, isStudentPlayer });
		if (NetRuntime.IsServer && curState == EClassroomState.BeforeClass)
		{
			OnCleaningPlayersChanged();
		}
		if (!NetRuntime.IsServer || !IsPreparingOrClassing)
		{
			return;
		}
		Dictionary<ulong, Unit> dictionary = MonoSingletonT<RoomManager>.Instance.CurrentRoom?.GetPlayers();
		if (dictionary != null && dictionary.ContainsKey(playerUID))
		{
			RemoveRoundPlacement(GetClassPlayerJoinID(dictionary[playerUID]));
			if (!dictionary.Values.Any((Unit player) => player.UID != playerUID && !player.IsInBackrooms && ((!isStudentPlayer) ? player.IsTeacher : player.IsStudent)))
			{
				FinishClass(isStudentPlayer, null, allowDuringPrepare: true);
			}
			else if (isStudentPlayer)
			{
				CheckIfAllStudengPunished();
			}
		}
	
		if (PortDllVm.HasHookMethod("OnPlayerUnitRemoved")) PortDllVm.PostfixByMethod("OnPlayerUnitRemoved", this, new object[] { playerUID, isStudentPlayer }, null);}

	public void CheckIfAllStudengPunished()
	{
		if (PortDllVm.HasHookMethod("CheckIfAllStudengPunished")) PortDllVm.PrefixByMethod("CheckIfAllStudengPunished", this, null);
		if (!NetRuntime.IsServer || curState != EClassroomState.Classing || captureFinishPending || !AreAllStudentsPunished())
		{
			return;
		}
		captureFinishPending = true;
		int version = ++captureFinishVersion;
		MonoSingletonT<TimeManager>.Instance.DelayCall(0.5f, (object args) =>
		{
			if (!(this == null) && version == captureFinishVersion)
			{
				captureFinishPending = false;
				if (NetRuntime.IsServer && curState == EClassroomState.Classing && AreAllStudentsPunished())
				{
					FinishClass(teacherWin: true, SteamMatchOutcome.TeacherCatch);
				}
			}
		});
	
		if (PortDllVm.HasHookMethod("CheckIfAllStudengPunished")) PortDllVm.PostfixByMethod("CheckIfAllStudengPunished", this, null, null);}

	private bool AreAllStudentsPunished()
	{
		if (PortDllVm.HasHookMethod("AreAllStudentsPunished")) PortDllVm.PrefixByMethod("AreAllStudentsPunished", this, null);
		if (!MonoSingletonT<UnitManager>.IsSingletonActive())
		{
			return false;
		}
		bool result = false;
		foreach (Unit player in MonoSingletonT<UnitManager>.Instance.playerList)
		{
			if (player != null && player.isPlayer && player.IsStudent && !player.IsInBackrooms)
			{
				result = true;
				if (player.CurState() != 103)
				{
					return false;
				}
			}
		}
		return result;
	}

	private void CancelCaptureFinish()
	{
		if (PortDllVm.HasHookMethod("CancelCaptureFinish")) PortDllVm.PrefixByMethod("CancelCaptureFinish", this, null);
		captureFinishVersion++;
		captureFinishPending = false;
	
		if (PortDllVm.HasHookMethod("CancelCaptureFinish")) PortDllVm.PostfixByMethod("CancelCaptureFinish", this, null, null);}

	public void ResetClassState()
	{
		if (PortDllVm.HasHookMethod("ResetClassState")) PortDllVm.PrefixByMethod("ResetClassState", this, null);
		ClassroomConfig.Active?.SetCampusLayout(null);
		ClearRoundPlacements();
		classroomLoadVersion++;
		ExamAuthority.ResetRound();
		SteamAchievementManager.ResetLocalClassParticipation();
		hostRoundTelemetry.Cancel();
		hostPreparedClassroomFloor = 0;
		CancelCaptureFinish();
		busStartSoundPending = false;
		if (NetRuntime.IsServer)
		{
			ResetMechanisms();
		}
		classing = false;
		preparing = false;
		prepareTimeCount = 60f;
		classTimeCount = 600f;
		ClassDuration = 0f;
		RadioExerciseLayoutUID = 0uL;
		IsRadioExerciseClass = false;
		DebugFreezeTrickCount = false;
		DebugUseTargetScore1000 = false;
		currentTrickCount = 0f;
		finishing = false;
		finishTimeCount = 60f;
		playerScoreList.Clear();
		catchedPlayerList.Clear();
		PublishCaughtStudents();
		MsgCenter.Broadcast(MsgID.OnStudentGetCaught);
	
		if (PortDllVm.HasHookMethod("ResetClassState")) PortDllVm.PostfixByMethod("ResetClassState", this, null, null);}

	public void BackClassSetting()
	{
		if (PortDllVm.HasHookMethod("BackClassSetting")) PortDllVm.PrefixByMethod("BackClassSetting", this, null);
		foreach (Unit item in new List<Unit>(MonoSingletonT<UnitManager>.Instance.unitsDict.Values))
		{
			if (item != null && item.isActived)
			{
				item.GetComponent<ClassroomBackDoorComponent>()?.ResetForBreak();
			}
		}
		Unit[] array = MonoSingletonT<UnitManager>.Instance.playerList.Where((Unit player) => player != null && !player.IsInBackrooms).ToArray();
		UnityEngine.SceneManagement.Scene sceneByPath = UnityEngine.SceneManagement.SceneManager.GetSceneByPath(MonoSingletonT<SceneManager>.Instance.CurrentScene.SceneData.Name);
		DebugUtil.LogI("开始重置课堂状态");
		Unit[] array2 = array;
		foreach (Unit unit in array2)
		{
			if (unit != null && unit.isActived)
			{
				if (unit.transform == null)
				{
					unit.GetComponent<AnimationComponent>()?.OnResetData();
					continue;
				}
				unit.GetComponent<FsmComponent>()?.ForceExitState();
				unit.GetComponent<AnimationComponent>()?.ResetCatchAnim();
				unit.GetComponent<AnimationComponent>()?.ClearAllStudentSitAnim();
				unit.GetComponent<AnimationComponent>()?.ResetTeacherAnim();
				unit.ClearMountingPos(resetScale: true, sendMsg: false);
				unit.ResetCompData();
				UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(unit.gameObject, sceneByPath);
			}
		}
		if (MonoSingletonT<NetManager>.Instance.IsHost())
		{
			for (int num2 = 0; num2 < array.Length; num2++)
			{
				Unit unit2 = array[num2];
				if (unit2 != null && unit2.isActived && !(unit2.transform == null))
				{
					(Vector3, Vector3) playerRoomInitPosition = MonoSingletonT<RoomManager>.Instance.GetPlayerRoomInitPosition(num2, currentFloor);
					UnitTeleportPositionMessageResponse_S2C unitTeleportPositionMessageResponse_S2C = new UnitTeleportPositionMessageResponse_S2C
					{
						position = playerRoomInitPosition.Item1,
						rotation = playerRoomInitPosition.Item2,
						unitUID = unit2.UID,
						floor = currentFloor
					};
					MonoSingletonT<RoomManager>.Instance.GetUnitMessageHandler().OnUnitTeleportPositionMessageResponse(unitTeleportPositionMessageResponse_S2C);
					MonoSingletonT<RoomManager>.Instance.BroadcastToAllExceptHost(unitTeleportPositionMessageResponse_S2C);
				}
			}
			ClearTeacherFlashlights();
			MonoSingletonT<StudentNPCManager>.Instance.BackAllNpcStudent();
		}
		if (returnFromCleaningRound)
		{
			cleaningExteriorUnits.Clear();
		}
		ClearClassItems();
		if (currentSetting != null)
		{
			TableSettingComponent tableSettingComponent = currentSetting;
			currentSetting = null;
			tableSettingComponent.ReleaseBoundUnits();
			tableSettingComponent.owner.Back();
		}
		ClassroomLayoutScene.Unload(currentLayoutScene);
		currentLayoutScene = default;
		ResetClassState();
		MsgCenter.Broadcast(MsgID.OnHoldStateChanged, argument0: false, 0f);
		Unit localPlayer = MonoSingletonT<UnitManager>.Instance.localPlayer;
		if (localPlayer != null && localPlayer.IsTeacher && !localPlayer.IsInBackrooms)
		{
			(Vector3, Vector3) playerRoomInitPosition2 = MonoSingletonT<RoomManager>.Instance.GetPlayerRoomInitPosition(0, currentFloor);
			var (vector5, _) = playerRoomInitPosition2;
			vector5.x += UnityEngine.Random.Range(-0.5f, 0.5f);
			vector5.z += UnityEngine.Random.Range(-0.5f, 0.5f);
			localPlayer.SetPosition(vector5);
			localPlayer.SetRotation(playerRoomInitPosition2.Item2);
			MonoSingletonT<RoomManager>.Instance.ChangeIdentify(isTeacher: false, 1001, vector5);
		}
		if (returnFromCleaningRound && NetRuntime.IsServer)
		{
			returnFromCleaningRound = false;
			OnCleaningReturnToCorridor(currentFloor);
		}
	
		if (PortDllVm.HasHookMethod("BackClassSetting")) PortDllVm.PostfixByMethod("BackClassSetting", this, null, null);}

	private void HandleMechanismClassState(EClassroomState state)
	{
		if (PortDllVm.HasHookMethod("HandleMechanismClassState")) PortDllVm.PrefixByMethod("HandleMechanismClassState", this, new object[] { state });
		if (!NetRuntime.IsServer)
		{
			return;
		}
		if (state == EClassroomState.Classing)
		{
			if (!mechanismRoundActive)
			{
				ResetMechanisms();
				LoadMechanismGrantPercents();
				mechanismRoundActive = true;
				mechanismProgressDirty = true;
			}
		}
		else if (mechanismRoundActive || MechanismUses != 0 || mechanismGrants != 0)
		{
			ResetMechanisms();
		}
	
		if (PortDllVm.HasHookMethod("HandleMechanismClassState")) PortDllVm.PostfixByMethod("HandleMechanismClassState", this, new object[] { state }, null);}

	private void LoadMechanismGrantPercents()
	{
		if (PortDllVm.HasHookMethod("LoadMechanismGrantPercents")) PortDllVm.PrefixByMethod("LoadMechanismGrantPercents", this, null);
		RoomRuleDataManager instance = SingletonT<RoomRuleDataManager>.Instance;
		if (!instance.GetCurrentBoolValue(ERoomRuleId.ClassMechanismEnabled))
		{
			return;
		}
		float num = instance.GetCurrentFloatValue(ERoomRuleId.ClassMechanismGrantPercent) * 100f;
		mechanismGrantPercents.Clear();
		float[] array = new float[3]
		{
			num,
			num * ConfigManager.GameSetting.MechanismSecondGrantProgressMultiplier,
			num * ConfigManager.GameSetting.MechanismThirdGrantProgressMultiplier
		};
		foreach (float num2 in array)
		{
			if (!float.IsNaN(num2) && !float.IsInfinity(num2) && num2 >= 0f && num2 <= 100f)
			{
				mechanismGrantPercents.Add(num2);
			}
		}
		mechanismGrantPercents.Sort();
	
		if (PortDllVm.HasHookMethod("LoadMechanismGrantPercents")) PortDllVm.PostfixByMethod("LoadMechanismGrantPercents", this, null, null);}

	private void ResetMechanisms()
	{
		if (PortDllVm.HasHookMethod("ResetMechanisms")) PortDllVm.PrefixByMethod("ResetMechanisms", this, null);
		UnitManager instance = MonoSingletonT<UnitManager>.Instance;
		if (instance != null)
		{
			ulong[] array = instance.TrickVoiceSenseUIDs.ToArray();
			foreach (ulong uID in array)
			{
				instance.GetUnitByUID(uID)?.GetComponent<TrickVoiceSenseComponent>()?.ResetAbility();
			}
		}
		mechanismRoundActive = false;
		mechanismProgressDirty = false;
		mechanismGrants = 0;
		mechanismGrantPercents.Clear();
		SetMechanismUses(0);
		if (instance != null)
		{
			ulong[] array = instance.ClassroomMechanismUIDs.ToArray();
			foreach (ulong uID2 in array)
			{
				instance.GetUnitByUID(uID2)?.GetComponent<IClassroomMechanism>()?.ResetMechanismForRound();
			}
		}
		PublishMechanismUses();
	
		if (PortDllVm.HasHookMethod("ResetMechanisms")) PortDllVm.PostfixByMethod("ResetMechanisms", this, null, null);}

	internal static int CountReachedMechanismGrants(float score, float targetScore, IReadOnlyList<float> percents, int alreadyGranted = 0)
	{
		if (PortDllVm.HasHookMethod("CountReachedMechanismGrants")) PortDllVm.PrefixByMethod("CountReachedMechanismGrants", null, new object[] { score, targetScore, percents, alreadyGranted });
		if (targetScore <= 0f || float.IsNaN(targetScore) || float.IsInfinity(targetScore) || float.IsNaN(score) || float.IsInfinity(score))
		{
			return alreadyGranted;
		}
		int i;
		for (i = alreadyGranted; i < percents.Count && score >= targetScore * (percents[i] / 100f); i++)
		{
		}
		return i;
	}

	private void UpdateMechanisms()
	{
		if (PortDllVm.HasHookMethod("UpdateMechanisms")) PortDllVm.PrefixByMethod("UpdateMechanisms", this, null);
		if (!NetRuntime.IsServer || !classing || curState != EClassroomState.Classing || !mechanismRoundActive)
		{
			return;
		}
		mechanismProgressDirty = false;
		if (mechanismGrants >= mechanismGrantPercents.Count)
		{
			return;
		}
		int num = CountReachedMechanismGrants(currentTrickCount, StudentTargetScore, mechanismGrantPercents, mechanismGrants);
		if (mechanismGrants < num)
		{
			while (mechanismGrants < num)
			{
				mechanismGrants++;
				SetMechanismUses(MechanismUses + ConfigManager.GameSetting.MechanismUsesGrantedPerNode);
			}
			NotifyMechanismGranted();
			RefreshMechanismAvailability();
			PublishMechanismUses();
		}
	
		if (PortDllVm.HasHookMethod("UpdateMechanisms")) PortDllVm.PostfixByMethod("UpdateMechanisms", this, null, null);}

	public bool TryActivateMechanism(Unit teacher, IClassroomMechanism mechanism, Vector3 hitPoint)
	{
		if (PortDllVm.HasHookMethod("TryActivateMechanism")) PortDllVm.PrefixByMethod("TryActivateMechanism", this, new object[] { teacher, mechanism, hitPoint });
		if (!NetRuntime.IsServer || curState != EClassroomState.Classing || !mechanismRoundActive || !CanUseMechanism || mechanism == null || !mechanism.CanActivateBy(teacher, hitPoint))
		{
			return false;
		}
		MechanismUses--;
		mechanism.ActivateMechanism(teacher);
		if (mechanism is SurveillanceCameraComponent || mechanism is RadioBroadcastComponent)
		{
			MonoSingletonT<SteamAchievementManager>.Instance.RecordServerTeacherMechanismUsed(teacher.UID);
		}
		MonoSingletonT<GameNotifyManager>.Instance.HidePersistentTip("MechanismAvailable");
		if (mechanism.owner != null && MonoSingletonT<AudioManager>.Instance != null)
		{
			PlaySoundRequest request = new PlaySoundRequest
			{
				AudioName = AudioEvents.sfx_MechanismActive_sfx,
				UserUID = mechanism.owner.UID,
				Position = mechanism.owner.Position,
				PlaySoundType = EPlaySoundType.OneShoot
			};
			MonoSingletonT<AudioManager>.Instance.PlayOneShot(request.AudioName, request.Position, request);
		}
		MechanismUsesChanged?.Invoke(MechanismUses);
		RefreshMechanismAvailability();
		PublishMechanismUses();
		MechanismActivatedTips_S2C mechanismActivatedTips_S2C = new MechanismActivatedTips_S2C
		{
			remainingUses = MechanismUses,
			nextGrantTrickPercent = ((mechanismGrants < mechanismGrantPercents.Count) ? mechanismGrantPercents[mechanismGrants] : (-1f))
		};
		if (teacher.isLocalPlayer)
		{
			ShowMechanismActivatedTips(mechanismActivatedTips_S2C);
		}
		else
		{
			MonoSingletonT<RoomManager>.Instance.SendToClientByUID(teacher.UID, mechanismActivatedTips_S2C);
		}
		if (mechanism.owner != null)
		{
			MechanismActivatedTipsToStudent_S2C message = new MechanismActivatedTipsToStudent_S2C
			{
				activedMechanism = mechanism.owner.ID
			};
			NetworkConnectionToClient connectByPlayerUID = MonoSingletonT<RoomManager>.Instance.GetConnectByPlayerUID(teacher.UID);
			MonoSingletonT<RoomManager>.Instance.BroadcastToAllExcept(message, connectByPlayerUID);
		}
		return true;
	}

	private void RefreshMechanismAvailability()
	{
		if (PortDllVm.HasHookMethod("RefreshMechanismAvailability")) PortDllVm.PrefixByMethod("RefreshMechanismAvailability", this, null);
		UnitManager instance = MonoSingletonT<UnitManager>.Instance;
		if (!(instance == null))
		{
			ulong[] array = instance.ClassroomMechanismUIDs.ToArray();
			foreach (ulong uID in array)
			{
				instance.GetUnitByUID(uID)?.GetComponent<IClassroomMechanism>()?.RefreshMechanismAvailability();
			}
		}
	
		if (PortDllVm.HasHookMethod("RefreshMechanismAvailability")) PortDllVm.PostfixByMethod("RefreshMechanismAvailability", this, null, null);}

	private void SetMechanismUses(int uses)
	{
		if (PortDllVm.HasHookMethod("SetMechanismUses")) PortDllVm.PrefixByMethod("SetMechanismUses", this, new object[] { uses });
		uses = Mathf.Max(0, uses);
		if (MechanismUses != uses)
		{
			if (uses < MechanismUses)
			{
				MonoSingletonT<GameNotifyManager>.Instance.HidePersistentTip("MechanismAvailable");
			}
			MechanismUses = uses;
			MechanismUsesChanged?.Invoke(uses);
		}
	
		if (PortDllVm.HasHookMethod("SetMechanismUses")) PortDllVm.PostfixByMethod("SetMechanismUses", this, new object[] { uses }, null);}

	private void NotifyMechanismGranted()
	{
		if (PortDllVm.HasHookMethod("NotifyMechanismGranted")) PortDllVm.PrefixByMethod("NotifyMechanismGranted", this, null);
		if (CanUseMechanism)
		{
			UnitManager instance = MonoSingletonT<UnitManager>.Instance;
			if ((object)instance != null && instance.localPlayer?.IsTeacher == true)
			{
				MonoSingletonT<GameNotifyManager>.Instance.ShowPersistentTip("MechanismAvailable", SingletonT<LocalizationMgr>.Instance.GetText("UI_Notify_MechanismAvailable"));
			}
		}
	
		if (PortDllVm.HasHookMethod("NotifyMechanismGranted")) PortDllVm.PostfixByMethod("NotifyMechanismGranted", this, null, null);}

	public void ShowMechanismActivatedTips(MechanismActivatedTips_S2C value)
	{
		if (PortDllVm.HasHookMethod("ShowMechanismActivatedTips")) PortDllVm.PrefixByMethod("ShowMechanismActivatedTips", this, new object[] { value });
		UnitManager instance = MonoSingletonT<UnitManager>.Instance;
		if ((object)instance != null && instance.localPlayer?.IsTeacher == true)
		{
			MonoSingletonT<GameNotifyManager>.Instance.HidePersistentTip("MechanismAvailable");
			string notifyInfo = ((value.remainingUses > 0) ? string.Format(SingletonT<LocalizationMgr>.Instance.GetText("UI_Notify_MechanismUsesRemaining"), value.remainingUses) : ((!(value.nextGrantTrickPercent >= 0f)) ? SingletonT<LocalizationMgr>.Instance.GetText("UI_Notify_MechanismUsesExhausted") : string.Format(SingletonT<LocalizationMgr>.Instance.GetText("UI_Notify_MechanismNextGrant"), value.nextGrantTrickPercent)));
			MonoSingletonT<GameNotifyManager>.Instance.ShowCommonNotify(notifyInfo, null, 3f);
		}
	
		if (PortDllVm.HasHookMethod("ShowMechanismActivatedTips")) PortDllVm.PostfixByMethod("ShowMechanismActivatedTips", this, new object[] { value }, null);}

	private void PublishMechanismUses()
	{
		if (PortDllVm.HasHookMethod("PublishMechanismUses")) PortDllVm.PrefixByMethod("PublishMechanismUses", this, null);
		if (!NetRuntime.IsServer || MonoSingletonT<RoomManager>.Instance == null)
		{
			return;
		}
		MechanismUses_S2C mechanismUses_S2C = CreateMechanismUsesState();
		MechanismUses_S2C? mechanismUses_S2C2 = mLastPublishedMechanismUses;
		if (mechanismUses_S2C2.HasValue)
		{
			MechanismUses_S2C valueOrDefault = mechanismUses_S2C2.GetValueOrDefault();
			if (valueOrDefault.uses == mechanismUses_S2C.uses && valueOrDefault.grants == mechanismUses_S2C.grants)
			{
				return;
			}
		}
		MonoSingletonT<RoomManager>.Instance.BroadcastToAllExceptHost(mechanismUses_S2C);
		mLastPublishedMechanismUses = mechanismUses_S2C;
	
		if (PortDllVm.HasHookMethod("PublishMechanismUses")) PortDllVm.PostfixByMethod("PublishMechanismUses", this, null, null);}

	private MechanismUses_S2C CreateMechanismUsesState()
	{
		if (PortDllVm.HasHookMethod("CreateMechanismUsesState")) PortDllVm.PrefixByMethod("CreateMechanismUsesState", this, null);
		return new MechanismUses_S2C
		{
			uses = MechanismUses,
			grants = mechanismGrants
		};
	}

	public void ApplyMechanismUses(MechanismUses_S2C value)
	{
		if (PortDllVm.HasHookMethod("ApplyMechanismUses")) PortDllVm.PrefixByMethod("ApplyMechanismUses", this, new object[] { value });
		if (!NetRuntime.IsServer)
		{
			bool num = value.grants > mechanismGrants;
			mechanismGrants = value.grants;
			SetMechanismUses(value.uses);
			if (num)
			{
				NotifyMechanismGranted();
			}
		}
	
		if (PortDllVm.HasHookMethod("ApplyMechanismUses")) PortDllVm.PostfixByMethod("ApplyMechanismUses", this, new object[] { value }, null);}

	public void OnStudentUnitPassive(Unit unit)
	{
		if (PortDllVm.HasHookMethod("OnStudentUnitPassive")) PortDllVm.PrefixByMethod("OnStudentUnitPassive", this, new object[] { unit });
		if (MonoSingletonT<NetManager>.Instance.IsHost())
		{
			float valueOrDefault = playerScoreList.GetValueOrDefault(unit.UID);
			AddTrickCount(unit.UID, 0f - valueOrDefault);
		}
		OnStudentGetRelease(unit);
	
		if (PortDllVm.HasHookMethod("OnStudentUnitPassive")) PortDllVm.PostfixByMethod("OnStudentUnitPassive", this, new object[] { unit }, null);}

	internal static string FormatTargetForDisplay(float score, bool isRadioExercise)
	{
		if (!isRadioExercise)
		{
			return score.ToString("F0");
		}
		return Mathf.FloorToInt(score).ToString();
	}

	internal int GetRadioExerciseCountdown()
	{
		if (!HasRadioExerciseSchedule || !preparing)
		{
			return 0;
		}
		return (int)Math.Ceiling(Math.Max(0.0, (double)phaseClock.duration - PhaseElapsedSeconds));
	}

	internal void ApplyRadioExercisePhase(ClassroomStateChangeMessageResponse_S2C response)
	{
		IsRadioExerciseClass = response.currentFloor == 14;
		object obj;
		if (IsRadioExerciseClass)
		{
			EClassroomState state = response.state;
			if (state == EClassroomState.Prepare || state == EClassroomState.Classing)
			{
				obj = ConfigManager.RadioExerciseSetting;
				goto IL_0030;
			}
		}
		obj = null;
		goto IL_0030;
		IL_0030:
		radioExerciseSchedule = (RadioExerciseSetting)obj;
		if (!(radioExerciseSchedule == null))
		{
			float num = ((response.state == EClassroomState.Classing) ? response.clock.duration : ((float)SingletonT<RoomRuleDataManager>.Instance.GetCurrentIntValue(ERoomRuleId.ClassDuration)));
			if (!radioExerciseSchedule.CanStart(radioExerciseSchedule.startSeconds + num))
			{
				radioExerciseSchedule = null;
			}
		}
	}

	internal void ApplyRadioExerciseScore(TrickCountChangeMessageResponse_S2C response)
	{
		if (!IsRadioExerciseClass || !classing || response.phaseSequence != PhaseSequence)
		{
			return;
		}
		bool flag = response.unitUID == MonoSingletonT<UnitManager>.Instance.localPlayerUID;
		if (response.changedCount == 0f)
		{
			return;
		}
		if (flag)
		{
			if (response.radioExerciseShowtimeTick)
			{
				LocalRadioExerciseShowtimeScored?.Invoke(response.changedCount);
			}
			else
			{
				MonoSingletonT<UnitManager>.Instance.localPlayer?.GetComponent<StudentRadioExerciseComponent>()?.HudTimeline?.ConfirmActionScore(response.radioExerciseQuestion, response.changedCount);
			}
		}
		OnResponseTrickCountData(response.unitUID, response.changedCount, playgroundMusic: false, showTrickGain: false);
	}

	internal void BindRadioExerciseLayout(UnitDataNet layout, int chartId)
	{
		RadioExerciseSetting radioExerciseSetting = ConfigManager.RadioExerciseSetting;
		RadioExerciseLayoutUID = ((radioExerciseSetting != null && layout.ID == radioExerciseSetting.layoutId && chartId == radioExerciseSetting.chartId) ? layout.UID : 0);
	}

	private RoundPlacement RememberRoundPlacement(Unit player, int slot)
	{
		if (PortDllVm.HasHookMethod("RememberTeacher")) PortDllVm.PrefixByMethod("RememberTeacher", this, new object[] { player });
		uint classPlayerJoinID = GetClassPlayerJoinID(player);
		if (classPlayerJoinID == 0)
		{
			return null;
		}
		Vector3 rotation = Vector3.zero;
		if (!player.IsTeacher)
		{
			rotation = ((player.transform != null) ? player.Rotation : player.GetData<TransformData>().Rotation);
		}
		return pendingRoundPlacements[classPlayerJoinID] = new RoundPlacement
		{
			slot = slot,
			rotation = rotation
		};
	}

	private void BeginRoundPlacement(ulong layoutUID)
	{
		if (PortDllVm.HasHookMethod("BeginTeacherPlacement")) PortDllVm.PrefixByMethod("BeginTeacherPlacement", this, new object[] { layoutUID });
		if (pendingRoundPlacements.Count != 0 && !(teacherSpawnPoint == null) && IsPreparingOrClassing)
		{
			if (++nextPlacementRound == 0)
			{
				nextPlacementRound++;
			}
			ClassroomTeacherSpawnPlan_S2C classroomTeacherSpawnPlan_S2C = new ClassroomTeacherSpawnPlan_S2C
			{
				round = nextPlacementRound,
				floor = hostPreparedClassroomFloor,
				layoutUID = layoutUID
			};
			MonoSingletonT<RoomManager>.Instance.BroadcastToAllExceptHost(classroomTeacherSpawnPlan_S2C);
			ApplyRoundSpawnPlan(classroomTeacherSpawnPlan_S2C);
		}
	
		if (PortDllVm.HasHookMethod("BeginTeacherPlacement")) PortDllVm.PostfixByMethod("BeginTeacherPlacement", this, new object[] { layoutUID }, null);}

	internal void ApplyRoundSpawnPlan(ClassroomTeacherSpawnPlan_S2C plan)
	{
		if (PortDllVm.HasHookMethod("ApplyTeacherSpawnPlan")) PortDllVm.PrefixByMethod("ApplyTeacherSpawnPlan", this, new object[] { plan });
		if (IsPreparingOrClassing && plan.round != 0 && roundSpawnPlan.round == 0)
		{
			roundSpawnPlan = plan;
			if (plan.layoutUID == 0L)
			{
				WaitForBaseClassroom(plan).Forget();
			}
		}
	
		if (PortDllVm.HasHookMethod("ApplyTeacherSpawnPlan")) PortDllVm.PostfixByMethod("ApplyTeacherSpawnPlan", this, new object[] { plan }, null);}

	private async UniTask WaitForBaseClassroom(ClassroomTeacherSpawnPlan_S2C plan)
	{
		NetworkConnection connection = NetRuntime.Connection;
		if (!Loaded())
		{
			await UniTask.WaitUntil(() => !IsCurrent() || Loaded());
		}
		if (!IsCurrent())
		{
			return;
		}
		if (ClassroomConfig.Active.GetClassroomByFloor(plan.floor)?.teacherPos == null)
		{
			Debug.LogWarning($"第 {plan.floor} 层没有教师出生点。");
			if (NetRuntime.IsServer)
			{
				ClearRoundPlacements();
			}
			else
			{
				ReportRoundPlacementLayoutFailure(plan.layoutUID);
			}
		}
		else
		{
			OnRoundPlacementLayoutReady(0uL);
		}
		bool IsCurrent()
		{
			if (this != null && roundSpawnPlan.round == plan.round)
			{
				return connection == NetRuntime.Connection;
			}
			return false;
		}
		static bool Loaded()
		{
			if (ClassroomConfig.Active != null)
			{
				return ClassroomConfig.Active.gameObject.scene.isLoaded;
			}
			return false;
		}
	}

	private static bool CanReceiveRoundPlacement(Unit player, int floor)
	{
		if (PortDllVm.HasHookMethod("IsActiveTeacher")) PortDllVm.PrefixByMethod("IsActiveTeacher", null, new object[] { player });
		if (player != null && player.isPlayer && player.isActived && !player.IsDead)
		{
			if (!player.IsTeacher)
			{
				if (floor == 15)
				{
					return player.IsStudent;
				}
				return false;
			}
			return true;
		}
		return false;
	}

	private void OnRoundPlacementLayoutReady(ulong layoutUID)
	{
		if (PortDllVm.HasHookMethod("OnTeacherLayoutReady")) PortDllVm.PrefixByMethod("OnTeacherLayoutReady", this, new object[] { layoutUID });
		if (!IsPreparingOrClassing || roundSpawnPlan.round == 0 || roundSpawnPlan.layoutUID != layoutUID || placementLayoutReady)
		{
			return;
		}
		placementLayoutReady = true;
		if (NetRuntime.IsServer)
		{
			foreach (Unit value in MonoSingletonT<RoomManager>.Instance.CurrentRoom.GetPlayers().Values)
			{
				if (value.isLocalPlayer)
				{
					OnRoundPlacementReady(roundSpawnPlan.round, value);
				}
				else
				{
					TryPlaceRoundPlayer(value);
				}
			}
			return;
		}
		if (CanReceiveRoundPlacement(MonoSingletonT<UnitManager>.Instance.localPlayer, roundSpawnPlan.floor))
		{
			MonoSingletonT<RoomManager>.Instance.SendToServer(new ClassroomTeacherReady_C2S
			{
				round = roundSpawnPlan.round
			});
		}
	
		if (PortDllVm.HasHookMethod("OnTeacherLayoutReady")) PortDllVm.PostfixByMethod("OnTeacherLayoutReady", this, new object[] { layoutUID }, null);}

	private void ReportRoundPlacementLayoutFailure(ulong layoutUID)
	{
		if (PortDllVm.HasHookMethod("ReportTeacherLayoutFailure")) PortDllVm.PrefixByMethod("ReportTeacherLayoutFailure", this, new object[] { layoutUID });
		if (roundSpawnPlan.round != 0 && roundSpawnPlan.layoutUID == layoutUID && NetRuntime.IsConnected && CanReceiveRoundPlacement(MonoSingletonT<UnitManager>.Instance.localPlayer, roundSpawnPlan.floor))
		{
			MonoSingletonT<RoomManager>.Instance.SendToServer(new ClassroomTeacherReady_C2S
			{
				round = roundSpawnPlan.round,
				loadFailed = true
			});
		}
	
		if (PortDllVm.HasHookMethod("ReportTeacherLayoutFailure")) PortDllVm.PostfixByMethod("ReportTeacherLayoutFailure", this, new object[] { layoutUID }, null);}

	internal void OnRoundPlacementReady(uint round, Unit player, bool loadFailed = false)
	{
		if (PortDllVm.HasHookMethod("OnTeacherReady")) PortDllVm.PrefixByMethod("OnTeacherReady", this, new object[] { round, player, loadFailed });
		if (!NetRuntime.IsServer || round == 0 || roundSpawnPlan.round != round || !pendingRoundPlacements.TryGetValue(GetClassPlayerJoinID(player), out var value))
		{
			return;
		}
		if (loadFailed)
		{
			if (!value.playerReady)
			{
				RemoveRoundPlacement(GetClassPlayerJoinID(player));
			}
		}
		else
		{
			value.playerReady = true;
			TryPlaceRoundPlayer(player);
		}
	
		if (PortDllVm.HasHookMethod("OnTeacherReady")) PortDllVm.PostfixByMethod("OnTeacherReady", this, new object[] { round, player, loadFailed }, null);}

	private void TryPlaceRoundPlayer(Unit player)
	{
		if (PortDllVm.HasHookMethod("TryPlaceTeacher")) PortDllVm.PrefixByMethod("TryPlaceTeacher", this, new object[] { player });
		if (!placementLayoutReady)
		{
			return;
		}
		uint classPlayerJoinID = GetClassPlayerJoinID(player);
		if (!pendingRoundPlacements.TryGetValue(classPlayerJoinID, out var value) || !value.playerReady || value.sentToUID != 0L)
		{
			return;
		}
		int floor = roundSpawnPlan.floor;
		bool flag = floor == 15;
		Transform transform = (player.IsTeacher ? teacherSpawnPoint : ((campusStudentSpawn != null) ? campusStudentSpawn.transform : null));
		if (transform == null || !CanReceiveRoundPlacement(player, floor) || (!flag && ElevatorComponent.HasLeftOrIsLeavingFloor(player, floor)))
		{
			RemoveRoundPlacement(classPlayerJoinID);
			return;
		}
		Vector3 position = transform.position;
		if (floor == 15 && player.IsTeacher)
		{
			float x = ((float)value.slot - (float)(value.teacherCount - 1) * 0.5f) * 0.8f;
			position = transform.TransformPoint(x, 0f, 0f);
		}
		else if (flag)
		{
			int num = value.slot % 4;
			int num2 = value.slot / 4;
			Vector3 position2 = (player.IsTeacher ? new Vector3((float)num * 0.8f, 0f, (float)(-num2) * 0.9f) : new Vector3(((float)num - 1.5f) * 0.8f, 0f, (float)num2 * 0.9f));
			position = transform.TransformPoint(position2);
		}
		UnitTeleportPositionMessageResponse_S2C teleport = new UnitTeleportPositionMessageResponse_S2C
		{
			unitUID = player.UID,
			floor = floor,
			position = position,
			rotation = (flag ? transform.eulerAngles : value.rotation)
		};
		value.sentToUID = player.UID;
		SyncTransformComponet component = player.GetComponent<SyncTransformComponet>();
		if (!player.isLocalPlayer && component != null)
		{
			component.AwaitingTeleportAck = true;
		}
		ApplyRoundSpawnPose(player, teleport);
		value.hiddenTeacherUID = 0uL;
		MonoSingletonT<RoomManager>.Instance.BroadcastToAllExceptHost(new ClassroomTeacherPlacement_S2C
		{
			round = roundSpawnPlan.round,
			teleport = teleport
		});
		if (player.isLocalPlayer)
		{
			RemoveRoundPlacement(classPlayerJoinID);
			if (player.IsTeacher)
			{
				RefreshTeacherFlashlight();
			}
		}
	
		if (PortDllVm.HasHookMethod("TryPlaceTeacher")) PortDllVm.PostfixByMethod("TryPlaceTeacher", this, new object[] { player }, null);}

	private static void ApplyRoundSpawnPose(Unit player, UnitTeleportPositionMessageResponse_S2C teleport)
	{
		if (PortDllVm.HasHookMethod("ApplyTeacherSpawnPose")) PortDllVm.PrefixByMethod("ApplyTeacherSpawnPose", null, new object[] { player, teleport });
		MonoSingletonT<RoomManager>.Instance.GetUnitMessageHandler().OnUnitTeleportPositionMessageResponse(teleport);
		RoleData data = player.GetData<RoleData>();
		data.NetData.Position = teleport.position;
		data.NetData.Rotation = teleport.rotation;
		if (player.IsTeacher)
		{
			player.GetComponent<PlayerInvisibilityComponent>()?.FinishTeacherPlacement();
		}
		if (player.isLocalPlayer && teleport.floor == 15)
		{
			ClassroomNotify.CampusGateGoal(player.IsTeacher);
		}
	if (PortDllVm.HasHookMethod("ApplyTeacherSpawnPose")) PortDllVm.PostfixByMethod("ApplyTeacherSpawnPose", null, new object[] { player, teleport }, null);
	}

	internal void ApplyRoundPlacement(ClassroomTeacherPlacement_S2C message)
	{
		if (PortDllVm.HasHookMethod("ApplyTeacherPlacement")) PortDllVm.PrefixByMethod("ApplyTeacherPlacement", this, new object[] { message });
		Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(message.teleport.unitUID);
		if (!CanReceiveRoundPlacement(unitByUID, message.teleport.floor))
		{
			return;
		}
		bool waitingForTeacherPlacement = unitByUID.GetData<RoleData>().NetData.WaitingForTeacherPlacement;
		if (message.cancelled)
		{
			if (waitingForTeacherPlacement)
			{
				unitByUID.GetComponent<PlayerInvisibilityComponent>()?.FinishTeacherPlacement();
				if (unitByUID.isLocalPlayer && IsPreparingOrClassing)
				{
					RefreshTeacherFlashlight();
				}
			}
		}
		else
		{
			if (message.round == 0 || message.round != roundSpawnPlan.round || message.teleport.floor != roundSpawnPlan.floor || (unitByUID.isLocalPlayer && !placementLayoutReady))
			{
				return;
			}
			ApplyRoundSpawnPose(unitByUID, message.teleport);
			if (unitByUID.isLocalPlayer)
			{
				MonoSingletonT<RoomManager>.Instance.SendToServer(new ClassroomTeacherPlaced_C2S
				{
					round = message.round,
					placedUID = unitByUID.UID
				});
				if (unitByUID.IsTeacher)
				{
					RefreshTeacherFlashlight();
				}
			}
		}
	
		if (PortDllVm.HasHookMethod("ApplyTeacherPlacement")) PortDllVm.PostfixByMethod("ApplyTeacherPlacement", this, new object[] { message }, null);}

	internal void OnRoundPlacementConfirmed(uint round, ulong placedUID, Unit player)
	{
		if (PortDllVm.HasHookMethod("OnTeacherPlaced")) PortDllVm.PrefixByMethod("OnTeacherPlaced", this, new object[] { round, placedUID, player });
		if (NetRuntime.IsServer && roundSpawnPlan.round == round && placedUID != 0L)
		{
			uint classPlayerJoinID = GetClassPlayerJoinID(player);
			if (pendingRoundPlacements.TryGetValue(classPlayerJoinID, out var value) && value.sentToUID == placedUID)
			{
				RemoveRoundPlacement(classPlayerJoinID);
			}
		}
	
		if (PortDllVm.HasHookMethod("OnTeacherPlaced")) PortDllVm.PostfixByMethod("OnTeacherPlaced", this, new object[] { round, placedUID, player }, null);}

	private void RemoveRoundPlacement(uint joinID)
	{
		if (PortDllVm.HasHookMethod("RemoveTeacherPlacement")) PortDllVm.PrefixByMethod("RemoveTeacherPlacement", this, new object[] { joinID });
		if (pendingRoundPlacements.TryGetValue(joinID, out var value))
		{
			ReleaseRoundPlacement(value);
			pendingRoundPlacements.Remove(joinID);
		}
	
		if (PortDllVm.HasHookMethod("RemoveTeacherPlacement")) PortDllVm.PostfixByMethod("RemoveTeacherPlacement", this, new object[] { joinID }, null);}

	private void ReleaseRoundPlacement(RoundPlacement placement)
	{
		if (PortDllVm.HasHookMethod("ReleaseTeacherPose")) PortDllVm.PrefixByMethod("ReleaseTeacherPose", this, new object[] { placement });
		if (placement.hiddenTeacherUID != 0L && MonoSingletonT<UnitManager>.IsSingletonActive())
		{
			MonoSingletonT<UnitManager>.Instance.GetUnitByUID(placement.hiddenTeacherUID)?.GetComponent<PlayerInvisibilityComponent>()?.FinishTeacherPlacement();
			if (NetRuntime.IsServer && MonoSingletonT<RoomManager>.IsSingletonActive())
			{
				MonoSingletonT<RoomManager>.Instance.BroadcastToAllExceptHost(new ClassroomTeacherPlacement_S2C
				{
					round = roundSpawnPlan.round,
					cancelled = true,
					teleport = new UnitTeleportPositionMessageResponse_S2C
					{
						unitUID = placement.hiddenTeacherUID
					}
				});
			}
		}
		if (placement.sentToUID != 0L && MonoSingletonT<UnitManager>.IsSingletonActive())
		{
			SyncTransformComponet syncTransformComponet = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(placement.sentToUID)?.GetComponent<SyncTransformComponet>();
			if (syncTransformComponet != null)
			{
				syncTransformComponet.AwaitingTeleportAck = false;
			}
		}
	
		if (PortDllVm.HasHookMethod("ReleaseTeacherPose")) PortDllVm.PostfixByMethod("ReleaseTeacherPose", this, new object[] { placement }, null);}

	private void ClearRoundPlacements()
	{
		if (PortDllVm.HasHookMethod("ClearTeacherPlacements")) PortDllVm.PrefixByMethod("ClearTeacherPlacements", this, null);
		foreach (RoundPlacement value in pendingRoundPlacements.Values)
		{
			ReleaseRoundPlacement(value);
		}
		pendingRoundPlacements.Clear();
		teacherSpawnPoint = null;
		campusStudentSpawn = null;
		roundSpawnPlan = default;
		placementLayoutReady = false;
	if (PortDllVm.HasHookMethod("ClearTeacherPlacements")) PortDllVm.PostfixByMethod("ClearTeacherPlacements", this, null, null);
	}
}
