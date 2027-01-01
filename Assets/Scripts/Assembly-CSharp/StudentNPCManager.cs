using System;
using System.Collections.Generic;
using System.Linq;
using Cysharp.Threading.Tasks;
using Unity.AI.Navigation;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Pool;
using UnityEngine.SceneManagement;

public class StudentNPCManager : MonoSingletonT<StudentNPCManager>
{
	private sealed class NPCEntry
	{
		private readonly Unit source;

		private readonly StudentNPCComponent component;

		public readonly ulong uid;

		public readonly int creationOrder;

		public bool seatCheckQueued;

		public float seatCheckAt = float.PositiveInfinity;

		public ulong seatUID;

		public float? leaveBusToiletAt;

		public StudentNPCBehaviorPool behaviorPool;

		public ClassroomItem bellReturnRoom;

		public float nextBellSeatCheck;

		public float nextSeatRetry;

		public readonly List<ulong> replacementSeats = new List<ulong>();

		public ulong failedSeatUID;

		public ClassroomItem failedSeatRoom;

		public Unit unit
		{
			get
			{
				if (source.UID != uid)
				{
					return null;
				}
				return source;
			}
		}

		public StudentNPCComponent Component
		{
			get
			{
				if (unit == null)
				{
					return null;
				}
				return component;
			}
		}

		public NPCEntry(Unit npc, int creationOrder)
		{
			this.creationOrder = creationOrder;
			source = npc;
			uid = npc.UID;
			component = npc.GetComponent<StudentNPCComponent>();
		}
	}

	private static readonly ProfilerMarker AssignSeatMarker = new ProfilerMarker("NPC.Spawn.AssignSeat");

	private const int MaxFailedSpawnRounds = 4;

	private const int SeatChangeChecksPerFrame = 4;

	private readonly List<NPCEntry> npcEntries = new List<NPCEntry>();

	private List<NPCEntry> seatChecks = new List<NPCEntry>();

	private List<NPCEntry> currentSeatChecks = new List<NPCEntry>();

	private int nextCreationOrder;

	private bool seatChecksNeedSort;

	private float nextSeatAudit;

	private readonly List<NPCEntry> timedSeatChecks = new List<NPCEntry>();

	private float nextTimedSeatCheck = float.PositiveInfinity;

	private EClassroomState lastSeatAuditPhase;

	private readonly Queue<NPCEntry> pendingSeatChanges = new Queue<NPCEntry>();

	private readonly Dictionary<ulong, NPCEntry> entriesByUID = new Dictionary<ulong, NPCEntry>();

	private readonly Dictionary<ulong, ulong> reservedSeatOwners = new Dictionary<ulong, ulong>();

	private bool isCreating;

	private bool isReturningToSeats;

	private bool seatAssignmentEnabled;

	private int operationVersion;

	private int creationVersion;

	private PlaygroundNavigationArea playgroundArea;

	private ClassroomItem seatingClassroom;

	private Transform seatingLayout;

	private bool isArtClassroom;

	private BusBoardingArea bus;

	private ToiletConfig[] busToilets;

	private StudentNPCBehaviorDefinition busToiletBehavior;

	private float? nextBusToiletPickAt;

	private readonly Dictionary<ulong, StudentNPCComponent> cleaningReservations = new Dictionary<ulong, StudentNPCComponent>();

	private ClassroomItem emptyLitterRoom;

	private PlaygroundNavigationArea emptyLitterArea;

	private ClassroomConfig emptyLitterLayout;

	private uint emptyLitterRevision;

	private int emptyLitterFrame;

	private int emptyLitterMask;

	private int emptyLitterAgentType;

	private bool allLitterReserved;

	private readonly List<ClassroomItem> bellRooms = new List<ClassroomItem>();

	private IEnumerator<int> bellSeatSearch;

	private bool bellSeatsDirty;

	private const int BellChecksPerFrame = 4;

	private const double BellSearchSecondsPerFrame = 0.001;

	private bool IsCleaningClassroom
	{
		get
		{
			if (seatingClassroom != null)
			{
				return seatingClassroom.floorIndex == 12;
			}
			return false;
		}
	}

	internal bool IsBusClassroom => bus != null;

	private bool CanScheduleBusToiletVisit
	{
		get
		{
			if (IsBusClassroom && busToiletBehavior != null && seatAssignmentEnabled)
			{
				return MonoSingletonT<ClassroomManager>.Instance.curState == EClassroomState.Classing;
			}
			return false;
		}
	}

	internal int DebugCancelCurrentCleaningActions()
	{
		int num = 0;
		foreach (NPCEntry npcEntry in npcEntries)
		{
			StudentNPCComponent component = npcEntry.Component;
			if (component != null && component.DebugCancelCurrentCleaningAction())
			{
				num++;
			}
		}
		return num;
	}

	internal bool KnowsNoFreeLitter(ClassroomItem room, PlaygroundNavigationArea area, NavMeshAgent agent)
	{
		if ((object)emptyLitterRoom == room && emptyLitterRevision == ToiletFoodComponent.GroundRevision)
		{
			if (!allLitterReserved)
			{
				if (emptyLitterFrame == Time.frameCount && emptyLitterArea == area && (object)emptyLitterLayout == ClassroomConfig.Active && emptyLitterMask == agent.areaMask)
				{
					return emptyLitterAgentType == agent.agentTypeID;
				}
				return false;
			}
			return true;
		}
		return false;
	}

	internal void RememberNoFreeLitter(ClassroomItem room, PlaygroundNavigationArea area, NavMeshAgent agent, bool allReserved)
	{
		emptyLitterRoom = room;
		emptyLitterArea = area;
		emptyLitterLayout = ClassroomConfig.Active;
		emptyLitterRevision = ToiletFoodComponent.GroundRevision;
		allLitterReserved = allReserved;
		emptyLitterFrame = Time.frameCount;
		emptyLitterMask = agent.areaMask;
		emptyLitterAgentType = agent.agentTypeID;
	}

	internal bool HasCleaningReservation(ulong uid)
	{
		return cleaningReservations.ContainsKey(uid);
	}

	internal bool TryReserveCleaningTarget(ulong targetUID, StudentNPCComponent npc)
	{
		return cleaningReservations.TryAdd(targetUID, npc);
	}

	internal void ReleaseCleaningTarget(ulong targetUID, StudentNPCComponent npc)
	{
		if (cleaningReservations.TryGetValue(targetUID, out var value) && value == npc)
		{
			cleaningReservations.Remove(targetUID);
			if (emptyLitterRoom != null && MonoSingletonT<UnitManager>.Instance.GetUnitByUID(targetUID)?.GetComponent<ToiletFoodComponent>() != null)
			{
				emptyLitterRoom = null;
			}
		}
	}

	internal void RecycleCleaningTarget(ulong targetUID)
	{
		if (cleaningReservations.Remove(targetUID))
		{
			emptyLitterRoom = null;
		}
	}

	internal bool AllowsRandomStep(Vector3 point)
	{
		if (!(seatingClassroom == null))
		{
			return seatingClassroom.AllowsNpcWanderPoint(point);
		}
		return true;
	}

	public async UniTask CreateNPCsAsync(IList<StudentNPCSpawner> spawners, ClassroomItem classroom = null)
	{
		if (spawners == null || spawners.Count == 0 || isCreating || npcEntries.Count > 0 || MonoSingletonT<NetManager>.Instance == null || !MonoSingletonT<NetManager>.Instance.IsHost())
		{
			return;
		}
		playgroundArea = null;
		int areaFromName = NavMesh.GetAreaFromName("PlaygroundArea");
		TableSettingComponent setting = MonoSingletonT<ClassroomManager>.Instance.currentSetting;
		ObjectModel settingModel = setting?.owner?.model;
		seatingClassroom = classroom;
		seatingLayout = ((settingModel != null) ? settingModel.transform : null);
		isArtClassroom = setting?.allUnits.Any((Unit unit2) => unit2.GetComponent<DoodleBoardComponent>() != null) ?? false;
		bus = ((settingModel != null) ? settingModel.GetComponentInChildren<BusBoardingArea>() : null);
		busToilets = ((bus != null) ? seatingLayout.GetComponentsInChildren<ToiletConfig>() : null);
		StudentNPCBehaviorPool busPool = ((bus != null) ? bus.npcBehaviorPool : null);
		busToiletBehavior = busPool?.Behaviors.FirstOrDefault((StudentNPCBehaviorDefinition behavior) => behavior != null && behavior.BehaviorType == StudentNPCBehaviorType.GoToBusToilet);
		nextBusToiletPickAt = null;
		ulong settingUID = (setting?.owner?.UID).GetValueOrDefault();
		if (areaFromName >= 0 && settingModel != null)
		{
			NavMeshSurface[] componentsInChildren = settingModel.GetComponentsInChildren<NavMeshSurface>();
			foreach (NavMeshSurface navMeshSurface in componentsInChildren)
			{
				if (navMeshSurface.isActiveAndEnabled && navMeshSurface.defaultArea == areaFromName && navMeshSurface.navMeshData != null)
				{
					playgroundArea = new PlaygroundNavigationArea(navMeshSurface, areaFromName, classroom);
					break;
				}
			}
		}
		seatAssignmentEnabled = playgroundArea == null && !IsCleaningClassroom && CampusGateLayoutComponent.ActiveLayout == null;
		isCreating = true;
		int currentCreationVersion = ++creationVersion;
		bool waitBetweenStudents = false;
		try
		{
			if (MonoSingletonT<UnitManager>.Instance == null)
			{
				return;
			}
			if (seatAssignmentEnabled && spawners.Any((StudentNPCSpawner studentNPCSpawner) =>
			{
				if (studentNPCSpawner != null)
				{
					StudentNPCBehaviorPool studentNPCBehaviorPool = PoolFor(studentNPCSpawner);
					if ((object)studentNPCBehaviorPool == null)
					{
						return true;
					}
					return !studentNPCBehaviorPool.IsDormitory;
				}
				return false;
			}))
			{
				await WaitForChairsReady(currentCreationVersion, creating: true);
			}
			if (currentCreationVersion != creationVersion || this == null)
			{
				return;
			}
			foreach (StudentNPCSpawner spawner in spawners)
			{
				if (spawner == null)
				{
					continue;
				}
				StudentNPCBehaviorPool behaviorPool = PoolFor(spawner);
				Scene scene = spawner.gameObject.scene;
				int planned = (IsCleaningClassroom ? ConfigManager.GameSetting.CleaningNpcSpawnCount : spawner.SpawnCount);
				int created = 0;
				int failedRounds = 0;
				string failure = null;
				while (created < planned)
				{
					if (waitBetweenStudents)
					{
						await UniTask.Delay(UnityEngine.Random.Range(200, 1001));
						waitBetweenStudents = false;
					}
					if (this == null || currentCreationVersion != creationVersion || !MonoSingletonT<UnitManager>.IsSingletonActive() || MonoSingletonT<NetManager>.Instance == null || !MonoSingletonT<NetManager>.Instance.IsHost() || !MonoSingletonT<ClassroomManager>.IsSingletonActive() || MonoSingletonT<ClassroomManager>.Instance.currentSetting != setting)
					{
						return;
					}
					if (setting != null)
					{
						Unit owner = setting.owner;
						if (owner == null || owner.UID != settingUID || setting.owner?.model != settingModel)
						{
							return;
						}
					}
					if (spawner == null || !scene.isLoaded || spawner.gameObject.scene != scene)
					{
						break;
					}
					if (spawner.TryGetSpawnPosition(out var worldPosition))
					{
						Unit unit = SpawnStudentNpc(worldPosition, spawner.GetRandomRotation());
						if (unit != null)
						{
							NPCEntry nPCEntry = new NPCEntry(unit, nextCreationOrder++)
							{
								behaviorPool = behaviorPool
							};
							npcEntries.Add(nPCEntry);
							QueueSeatCheck(nPCEntry);
							entriesByUID[nPCEntry.uid] = nPCEntry;
							nPCEntry.Component?.SetBehaviorPool(nPCEntry.behaviorPool);
							if (IsCleaningClassroom)
							{
								nPCEntry.Component?.SetCleaningRoom(classroom);
							}
							else if (playgroundArea != null)
							{
								nPCEntry.Component?.SetPlaygroundArea(playgroundArea);
								RadioExerciseComponent current = RadioExerciseComponent.Current;
								if (current != null)
								{
									nPCEntry.Component?.ReserveRadioExercisePoint(current);
								}
							}
							using (AssignSeatMarker.Auto())
							{
								AssignSeatIfNeeded(nPCEntry);
							}
							created++;
							failedRounds = 0;
							waitBetweenStudents = true;
							continue;
						}
						failure = "单位创建失败";
					}
					else
					{
						failure = "出生区域没有找到有效落点";
					}
					failedRounds++;
					if (failedRounds >= 4)
					{
						break;
					}
					await UniTask.Delay(100);
				}
				if (!(spawner == null) && scene.isLoaded && !(spawner.gameObject.scene != scene) && created < planned)
				{
					Debug.LogWarning($"[NPC] {spawner.name} 生成 {created}/{planned}，连续 {failedRounds} 轮{failure}。", spawner);
				}
			}
		}
		finally
		{
			if (currentCreationVersion == creationVersion)
			{
				isCreating = false;
			}
		}
		StudentNPCBehaviorPool PoolFor(StudentNPCSpawner studentNPCSpawner)
		{
			return busPool ?? (isArtClassroom ? studentNPCSpawner.ArtBehaviorPool : null) ?? studentNPCSpawner.BehaviorPool;
		}
	}

	private static Unit SpawnStudentNpc(Vector3 position, Vector3 rotation)
	{
		UnitManager instance = MonoSingletonT<UnitManager>.Instance;
		UnitDataNet unitDataNet = instance.CreateUnitNetData(2002, position, rotation, null, 0uL, syncMsg: false);
		unitDataNet.BodyMeshIndex = UnityEngine.Random.Range(1, 5);
		StudentNpcBorn_S2C message = new StudentNpcBorn_S2C
		{
			UnitUID = unitDataNet.UID,
			Position = unitDataNet.Position,
			Rotation = unitDataNet.Rotation,
			BodyMeshIndex = unitDataNet.BodyMeshIndex
		};
		NetworkQualityLog.RecordStudentNpcSpawn(message, unitDataNet);
		MonoSingletonT<RoomManager>.Instance.BroadcastToAllExceptHost(message);
		return instance.CreateCommonUnit(unitDataNet, isLocal: true);
	}

	public bool TryReturnToRandomSeat(Unit npc)
	{
		if (MonoSingletonT<NetManager>.Instance == null || !MonoSingletonT<NetManager>.Instance.IsHost() || npc == null || !npc.isActived || npc.IsDead || npc.transform == null)
		{
			return false;
		}
		int num = npc.CurState();
		if (num == 102 || num == 103)
		{
			return false;
		}
		StudentNPCComponent component = npc.GetComponent<StudentNPCComponent>();
		entriesByUID.TryGetValue(npc.UID, out var value);
		if (component == null || value == null)
		{
			return false;
		}
		if (component.UsesCleaningBehavior || component.UsesPlaygroundBehavior || component.UsesDormitoryBehavior)
		{
			component.StartNPCAction();
			return true;
		}
		if (TryChooseReleaseSeat(value))
		{
			component.StartNPCAction();
			return true;
		}
		ulong seatUID = value.seatUID;
		ChairComponent seat = GetSeat(seatUID);
		if (seat == null || !seat.IsActive || !seat.owner.isActived || seat.sitPosTrans == null || !seat.sitPosTrans.gameObject.activeInHierarchy || !seat.AllowNPCSit || (seat.isSitted && seat.sitter != npc))
		{
			return false;
		}
		if (npcEntries.Exists((NPCEntry item) => item.unit != npc && item.seatUID == seatUID))
		{
			return false;
		}
		if (reservedSeatOwners.TryGetValue(seatUID, out var value2) && value2 != npc.UID)
		{
			return false;
		}
		if (seat.isSitted && seat.sitter == npc && component.IsSitting)
		{
			component.StartNPCAction();
			return true;
		}
		reservedSeatOwners[seatUID] = npc.UID;
		component.SetTargetSeat(seat);
		component.StartNPCAction();
		return true;
	}

	public void ReturnToSeats()
	{
		ReturnToSeatsAsync().Forget();
	}

	public async UniTask ReturnToSeatsAsync()
	{
		if (isReturningToSeats || npcEntries.Count == 0 || MonoSingletonT<NetManager>.Instance == null || !MonoSingletonT<NetManager>.Instance.IsHost())
		{
			return;
		}
		if (IsCleaningClassroom || playgroundArea != null || CampusGateLayoutComponent.ActiveLayout != null)
		{
			foreach (NPCEntry npcEntry in npcEntries)
			{
				npcEntry.Component?.StartNPCAction();
			}
			return;
		}
		seatAssignmentEnabled = true;
		isReturningToSeats = true;
		int currentOperationVersion = ++operationVersion;
		try
		{
			if (npcEntries.Any((NPCEntry entry) =>
			{
				StudentNPCBehaviorPool behaviorPool = entry.behaviorPool;
				return (object)behaviorPool == null || !behaviorPool.IsDormitory;
			}))
			{
				await WaitForChairsReady(currentOperationVersion, creating: false);
			}
			if (this == null || currentOperationVersion != operationVersion)
			{
				return;
			}
			List<UniTask> list = new List<UniTask>();
			foreach (NPCEntry npcEntry2 in npcEntries)
			{
				list.Add(ReturnNPCToSeatAsync(npcEntry2, currentOperationVersion));
			}
			if (list.Count > 0)
			{
				await UniTask.WhenAll(list);
			}
		}
		finally
		{
			if (currentOperationVersion == operationVersion)
			{
				isReturningToSeats = false;
			}
		}
	}

	private async UniTask ReturnNPCToSeatAsync(NPCEntry entry, int currentOperationVersion)
	{
		if (!IsCleaningClassroom && playgroundArea == null && !(entry.Component?.UsesPlaygroundBehavior ?? false) && (!(entry.behaviorPool != null) || !entry.behaviorPool.IsDormitory))
		{
			await UniTask.Delay(UnityEngine.Random.Range(0, 5001));
			if (currentOperationVersion == operationVersion && entry.unit != null && !entry.unit.IsDead && entry.seatUID == 0L && TryReserveSeat(out var seat, entry.unit))
			{
				entry.seatUID = seat.owner.UID;
				entry.Component?.SetTargetSeat(seat);
			}
		}
	}

	public void Clear()
	{
		creationVersion++;
		operationVersion++;
		isCreating = false;
		isReturningToSeats = false;
		seatAssignmentEnabled = false;
		foreach (NPCEntry npcEntry in npcEntries)
		{
			npcEntry.Component?.ClearTargetSeat();
			ReleaseSeat(npcEntry.seatUID, npcEntry.unit);
		}
		ClearTracking();
	}

	public bool IsSeatReserved(ulong seatUID)
	{
		return reservedSeatOwners.ContainsKey(seatUID);
	}

	public bool CanUseReservedSeat(ChairComponent seat, Unit npc)
	{
		if (seat != null && seat.IsActive && seat.owner.isActived && npc != null && reservedSeatOwners.TryGetValue(seat.owner.UID, out var value) && value == npc.UID)
		{
			if (seat.isSitted)
			{
				return seat.sitter == npc;
			}
			return true;
		}
		return false;
	}

	public void ReassignInvalidSeat(Unit npc)
	{
		if (seatAssignmentEnabled && npc != null && npc.isActived && MonoSingletonT<NetManager>.Instance.IsHost())
		{
			entriesByUID.TryGetValue(npc.UID, out var value);
			if (value != null)
			{
				ReassignSeat(value);
			}
		}
	}

	public void OnChairOccupied(ChairComponent chair, Unit sitter)
	{
		if (!seatAssignmentEnabled || chair == null || MonoSingletonT<NetManager>.Instance == null || !MonoSingletonT<NetManager>.Instance.IsHost() || !reservedSeatOwners.TryGetValue(chair.owner.UID, out var value) || !entriesByUID.TryGetValue(value, out var value2) || value2.unit == null || value2.seatUID != chair.owner.UID)
		{
			return;
		}
		if (value2.unit == sitter)
		{
			value2.bellReturnRoom = null;
			if (IsBusClassroom && chair is ToiletComponent)
			{
				NPCEntry nPCEntry = value2;
				float valueOrDefault = nPCEntry.leaveBusToiletAt.GetValueOrDefault();
				if (!nPCEntry.leaveBusToiletAt.HasValue)
				{
					valueOrDefault = Time.time + (busToiletBehavior?.GetRandomDuration() ?? 0f);
					nPCEntry.leaveBusToiletAt = valueOrDefault;
				}
				QueueSeatCheck(value2);
			}
		}
		else if (!(value2.Component?.FakeBellRoom != null))
		{
			value2.Component?.StopNavigation();
			ReassignSeat(value2);
		}
	}

	private void QueueSeatCheck(NPCEntry entry)
	{
		if (seatAssignmentEnabled && !entry.seatCheckQueued)
		{
			if (!float.IsPositiveInfinity(entry.seatCheckAt))
			{
				timedSeatChecks.Remove(entry);
				entry.seatCheckAt = float.PositiveInfinity;
			}
			entry.seatCheckQueued = true;
			if (seatChecks.Count > 0 && seatChecks[seatChecks.Count - 1].creationOrder < entry.creationOrder)
			{
				seatChecksNeedSort = true;
			}
			seatChecks.Add(entry);
		}
	}

	internal void OnNpcSeatStateChanged(Unit passenger)
	{
		if (passenger != null && entriesByUID.TryGetValue(passenger.UID, out var value))
		{
			QueueSeatCheck(value);
		}
	}

	private void ScheduleSeatCheck(NPCEntry entry, float deadline)
	{
		if (!entry.seatCheckQueued)
		{
			if (float.IsPositiveInfinity(entry.seatCheckAt))
			{
				timedSeatChecks.Add(entry);
			}
			entry.seatCheckAt = deadline;
			nextTimedSeatCheck = Mathf.Min(nextTimedSeatCheck, deadline);
		}
	}

	private void WakeDueSeatChecks(float now)
	{
		if (now < nextTimedSeatCheck)
		{
			return;
		}
		nextTimedSeatCheck = float.PositiveInfinity;
		int num = 0;
		for (int i = 0; i < timedSeatChecks.Count; i++)
		{
			NPCEntry nPCEntry = timedSeatChecks[i];
			if (now >= nPCEntry.seatCheckAt)
			{
				nPCEntry.seatCheckAt = float.PositiveInfinity;
				QueueSeatCheck(nPCEntry);
			}
			else
			{
				timedSeatChecks[num++] = nPCEntry;
				nextTimedSeatCheck = Mathf.Min(nextTimedSeatCheck, nPCEntry.seatCheckAt);
			}
		}
		timedSeatChecks.RemoveRange(num, timedSeatChecks.Count - num);
	}

	internal void OnChairVacatedOrDisabled(ChairComponent chair)
	{
		if (chair.owner != null && reservedSeatOwners.TryGetValue(chair.owner.UID, out var value) && entriesByUID.TryGetValue(value, out var value2))
		{
			QueueSeatCheck(value2);
		}
	}

	protected override void OnUpdate(float iDt)
	{
		base.OnUpdate(iDt);
		if (IsCleaningClassroom || playgroundArea != null || CampusGateLayoutComponent.ActiveLayout != null || MonoSingletonT<NetManager>.Instance == null || !MonoSingletonT<NetManager>.Instance.IsHost())
		{
			return;
		}
		UpdatePendingSeatChanges();
		if (isReturningToSeats)
		{
			return;
		}
		UpdateFakeBellSeats();
		WakeDueSeatChecks(Time.time);
		if (Time.time >= nextSeatAudit || (IsBusClassroom && MonoSingletonT<ClassroomManager>.Instance.curState != lastSeatAuditPhase))
		{
			lastSeatAuditPhase = MonoSingletonT<ClassroomManager>.Instance.curState;
			nextSeatAudit = Time.time + 1.5f;
			foreach (NPCEntry npcEntry in npcEntries)
			{
				QueueSeatCheck(npcEntry);
			}
		}
		ProcessSeatChecks();
		if (IsBusClassroom)
		{
			UpdateBusToiletSelection();
		}
	}

	private void ProcessSeatChecks()
	{
		if (seatChecks.Count == 0)
		{
			return;
		}
		using (StudentNPCComponent.SeatProjectionBatch.Begin())
		{
			if (seatChecksNeedSort && !IsBusClassroom)
			{
				seatChecks.Sort((NPCEntry left, NPCEntry right) =>
				{
					int creationOrder = right.creationOrder;
					return creationOrder.CompareTo(left.creationOrder);
				});
			}
			seatChecksNeedSort = false;
			List<NPCEntry> list = seatChecks;
			List<NPCEntry> list2 = currentSeatChecks;
			currentSeatChecks = list;
			seatChecks = list2;
			for (int num = 0; num < currentSeatChecks.Count; num++)
			{
				NPCEntry nPCEntry = currentSeatChecks[num];
				nPCEntry.seatCheckQueued = false;
				if (nPCEntry.unit == null || nPCEntry.unit.IsDead)
				{
					RemoveSeatEntry(nPCEntry);
					npcEntries.Remove(nPCEntry);
				}
				else
				{
					CheckSeatEntry(nPCEntry);
				}
			}
			currentSeatChecks.Clear();
		}
	}

	private void RemoveSeatEntry(NPCEntry entry)
	{
		entriesByUID.Remove(entry.uid);
		ReleaseSeat(entry.seatUID, entry.unit);
	}

	private void CheckSeatEntry(NPCEntry entry)
	{
		if (entry.Component?.FakeBellRoom != null)
		{
			return;
		}
		if (entry.bellReturnRoom != null && (entry.unit.IsBeControlled() || entry.unit.GetData<RoleData>().NetData.MountingPointNet.MountingUID != 0L))
		{
			entry.bellReturnRoom = null;
		}
		if (entry.seatUID == 0L)
		{
			StudentNPCBehaviorPool behaviorPool = entry.behaviorPool;
			if ((object)behaviorPool == null || !behaviorPool.IsDormitory)
			{
				if (Time.time >= entry.nextSeatRetry)
				{
					AssignSeatIfNeeded(entry);
				}
				if (entry.seatUID == 0L)
				{
					ScheduleSeatCheck(entry, (entry.bellReturnRoom == null) ? entry.nextSeatRetry : Mathf.Max(entry.nextSeatRetry, entry.nextBellSeatCheck));
				}
			}
			return;
		}
		ChairComponent seat = GetSeat(entry.seatUID);
		if (seat == null || !seat.IsActive || !seat.AllowNPCSit || seat.sitPosTrans == null || !CanUseReservedSeat(seat, entry.unit))
		{
			ReassignSeat(entry);
			return;
		}
		if (IsBusClassroom && seat is ToiletComponent && ShouldLeaveBusToilet(entry, seat))
		{
			ReassignSeat(entry);
			return;
		}
		StudentNPCComponent component = entry.Component;
		if (component != null && component.IsSitting)
		{
			if (!seat.isSitted || seat.sitter != entry.unit)
			{
				QueueSeatCheck(entry);
			}
			else if (entry.leaveBusToiletAt.HasValue && !entry.unit.IsStun)
			{
				ScheduleSeatCheck(entry, entry.leaveBusToiletAt.Value);
			}
		}
		else if (component != null && component.TargetChair != seat)
		{
			component.SetTargetSeat(seat);
		}
	}

	private async UniTask WaitForChairsReady(int version, bool creating)
	{
		for (int frame = 0; frame < 300; frame++)
		{
			if (this == null)
			{
				break;
			}
			if (version != (creating ? creationVersion : operationVersion))
			{
				break;
			}
			if (!MonoSingletonT<UnitManager>.IsSingletonActive())
			{
				break;
			}
			if (AreChairsReady())
			{
				break;
			}
			await UniTask.DelayFrame(1);
		}
	}

	private void UpdateBusToiletSelection()
	{
		if (!CanScheduleBusToiletVisit)
		{
			nextBusToiletPickAt = null;
			return;
		}
		float time = Time.time;
		if (!nextBusToiletPickAt.HasValue)
		{
			nextBusToiletPickAt = time + busToiletBehavior.GetRandomBusToiletPickInterval();
		}
		else
		{
			if (time < nextBusToiletPickAt.Value)
			{
				return;
			}
			nextBusToiletPickAt = time + busToiletBehavior.GetRandomBusToiletPickInterval();
			List<StudentNPCComponent> value;
			using (CollectionPool<List<StudentNPCComponent>, StudentNPCComponent>.Get(out value))
			{
				foreach (NPCEntry npcEntry in npcEntries)
				{
					StudentNPCComponent component = npcEntry.Component;
					if (component != null && component.CanQueueBusToiletVisit && IsSeatedBusPassenger(npcEntry, component))
					{
						value.Add(component);
					}
				}
				if (value.Count > 0)
				{
					value[UnityEngine.Random.Range(0, value.Count)].QueueBusToiletVisit();
				}
			}
		}
	}

	internal bool TryStartBusToiletVisit(StudentNPCComponent npc)
	{
		if (!CanScheduleBusToiletVisit || !entriesByUID.TryGetValue(npc.owner.UID, out var value) || !IsSeatedBusPassenger(value, npc))
		{
			return false;
		}
		ToiletComponent toiletComponent = FindAvailableBusToilet(npc);
		if (toiletComponent == null)
		{
			return false;
		}
		ReassignSeat(value, toiletComponent);
		return true;
	}

	private bool IsSeatedBusPassenger(NPCEntry entry, StudentNPCComponent npc)
	{
		Unit owner = npc.owner;
		ChairComponent targetChair = npc.TargetChair;
		if (owner.isActived && !owner.IsDead && npc.IsSitting && owner.IsSitting && !owner.BodyActionsBlocked && npc.FakeBellRoom == null && targetChair != null && targetChair.isSitted && targetChair.sitter == owner && owner.currentSitUnit == targetChair.owner && entry.seatUID == targetChair.owner.UID && CanUseReservedSeat(targetChair, owner))
		{
			return IsClassSeat(targetChair);
		}
		return false;
	}

	private ToiletComponent FindAvailableBusToilet(StudentNPCComponent npc)
	{
		if (busToilets.Length == 0)
		{
			return null;
		}
		int num = UnityEngine.Random.Range(0, busToilets.Length);
		for (int i = 0; i < busToilets.Length; i++)
		{
			ToiletConfig toiletConfig = busToilets[(num + i) % busToilets.Length];
			if (toiletConfig == null || !toiletConfig.isActiveAndEnabled)
			{
				continue;
			}
			ToiletComponent toiletComponent = toiletConfig.GetToiletUnit()?.GetComponent<ToiletComponent>();
			if (IsReadyChair(toiletComponent) && toiletComponent.IsActive && toiletComponent.owner.isActived && !toiletComponent.isSitted && !reservedSeatOwners.ContainsKey(toiletComponent.owner.UID))
			{
				ToiletDoorComponent door = toiletConfig.GetDoor();
				if (door != null && door.Ready && !(door.EntryPoint == null) && !(door.OutsidePoint == null) && npc.CanWalkFromSeatToToilet(door.OutsidePoint.position))
				{
					return toiletComponent;
				}
			}
		}
		return null;
	}

	private bool ShouldLeaveBusToilet(NPCEntry entry, ChairComponent seat)
	{
		Unit unit = entry.unit;
		if (MonoSingletonT<ClassroomManager>.Instance.curState == EClassroomState.Classing && !unit.IsOnCaptureMount)
		{
			int num = unit.CurState();
			if (num != 102 && num != 103)
			{
				if (unit.IsStun)
				{
					return false;
				}
				if (entry.leaveBusToiletAt.HasValue)
				{
					if (seat.sitter == unit)
					{
						return Time.time >= entry.leaveBusToiletAt.Value;
					}
					return true;
				}
				return entry.Component.IsSitting;
			}
		}
		return true;
	}

	private void ReassignSeat(NPCEntry entry, ChairComponent destination = null)
	{
		StudentNPCComponent component = entry.Component;
		QueueSeatCheck(entry);
		bool num = IsBusClassroom && entry.unit.IsSitting && !entry.unit.IsOnCaptureMount;
		ulong seatUID = entry.seatUID;
		entry.seatUID = destination?.owner.UID ?? 0;
		entry.leaveBusToiletAt = null;
		if (destination != null)
		{
			reservedSeatOwners[entry.seatUID] = entry.uid;
			component.SetTargetSeat(destination);
		}
		else
		{
			component?.ClearTargetSeat();
		}
		ReleaseSeat(seatUID, entry.unit);
		if (num && entry.unit.CurState() == 0)
		{
			entry.unit.GetComponent<ForceComponent>()?.SetKinematic(isKinematic: true);
		}
		if (destination == null)
		{
			AssignSeatIfNeeded(entry);
		}
	}

	private bool TryChooseReleaseSeat(NPCEntry entry)
	{
		StudentNPCComponent component = entry.Component;
		if (!seatAssignmentEnabled || component.IsSitting || component.UsesDormitoryBehavior)
		{
			return false;
		}
		if (IsBusClassroom && component.TargetChair is ToiletComponent)
		{
			ReassignSeat(entry);
			return entry.seatUID != 0;
		}
		List<ulong> value;
		using (CollectionPool<List<ulong>, ulong>.Get(out value))
		{
			CollectReplacementSeats(entry, value);
			while (value.Count > 0)
			{
				if (TryTakeReplacementSeat(entry, value))
				{
					return true;
				}
			}
			return false;
		}
	}

	internal void RequestSeatChange(Unit npc)
	{
		if (!seatAssignmentEnabled || !entriesByUID.TryGetValue(npc.UID, out var value) || value.replacementSeats.Count > 0)
		{
			return;
		}
		StudentNPCComponent component = value.Component;
		if (component == null || !component.CanSearchReplacementSeat)
		{
			return;
		}
		if (IsBusClassroom && value.Component.TargetChair is ToiletComponent)
		{
			ReassignSeat(value);
			return;
		}
		CollectReplacementSeats(value, value.replacementSeats);
		if (value.replacementSeats.Count != 0)
		{
			value.failedSeatUID = value.seatUID;
			value.failedSeatRoom = value.bellReturnRoom;
			pendingSeatChanges.Enqueue(value);
		}
	}

	internal bool IsWaitingForSeatChange(Unit npc)
	{
		if (entriesByUID.TryGetValue(npc.UID, out var value) && value.replacementSeats.Count > 0 && value.seatUID == value.failedSeatUID)
		{
			return value.bellReturnRoom == value.failedSeatRoom;
		}
		return false;
	}

	private void UpdatePendingSeatChanges()
	{
		for (int i = 0; i < 4 && pendingSeatChanges.Count > 0; i++)
		{
			NPCEntry nPCEntry = pendingSeatChanges.Dequeue();
			List<ulong> replacementSeats = nPCEntry.replacementSeats;
			if (nPCEntry.seatUID == nPCEntry.failedSeatUID && !(nPCEntry.bellReturnRoom != nPCEntry.failedSeatRoom))
			{
				StudentNPCComponent component = nPCEntry.Component;
				if (component != null && component.CanSearchReplacementSeat)
				{
					if (TryTakeReplacementSeat(nPCEntry, replacementSeats))
					{
						replacementSeats.Clear();
					}
					else if (replacementSeats.Count > 0)
					{
						pendingSeatChanges.Enqueue(nPCEntry);
					}
					continue;
				}
			}
			replacementSeats.Clear();
		}
	}

	private void CollectReplacementSeats(NPCEntry entry, List<ulong> candidates)
	{
		foreach (Unit npcSeat in MonoSingletonT<UnitManager>.Instance.NpcSeats)
		{
			ChairComponent component = npcSeat.GetComponent<ChairComponent>();
			if (IsReplacementSeat(entry, component))
			{
				candidates.Add(npcSeat.UID);
			}
		}
	}

	private bool IsReplacementSeat(NPCEntry entry, ChairComponent chair)
	{
		if (IsReadyChair(chair) && chair.IsActive && chair.owner.isActived && chair.sitPosTrans.gameObject.activeInHierarchy && chair.owner.UID != entry.seatUID && !chair.isSitted && !reservedSeatOwners.ContainsKey(chair.owner.UID))
		{
			if (!(entry.bellReturnRoom == null))
			{
				return IsBellSeat(chair, entry.bellReturnRoom);
			}
			return IsClassSeat(chair);
		}
		return false;
	}

	private bool TryTakeReplacementSeat(NPCEntry entry, List<ulong> candidates)
	{
		int index = UnityEngine.Random.Range(0, candidates.Count);
		ChairComponent seat = GetSeat(candidates[index]);
		int index2 = candidates.Count - 1;
		candidates[index] = candidates[index2];
		candidates.RemoveAt(index2);
		if (!IsReplacementSeat(entry, seat) || !entry.Component.CanReachSeatForAssignment(seat))
		{
			return false;
		}
		ReleaseSeat(entry.seatUID, entry.unit);
		entry.seatUID = seat.owner.UID;
		reservedSeatOwners[entry.seatUID] = entry.uid;
		entry.Component.SetTargetSeat(seat);
		return true;
	}

	private void AssignSeatIfNeeded(NPCEntry entry)
	{
		if (IsCleaningClassroom || playgroundArea != null)
		{
			return;
		}
		StudentNPCComponent component = entry.Component;
		if ((component != null && component.UsesPlaygroundBehavior) || (entry.behaviorPool != null && entry.behaviorPool.IsDormitory) || !seatAssignmentEnabled || entry.unit == null || entry.unit.IsDead)
		{
			return;
		}
		ChairComponent seat;
		if (entry.bellReturnRoom != null)
		{
			if (Time.time >= entry.nextBellSeatCheck)
			{
				entry.nextBellSeatCheck = Time.time + 0.5f;
				StudentNPCComponent component2 = entry.Component;
				if (component2 != null && component2.PrepareBellNavigation())
				{
					RequestSeatChange(entry.unit);
				}
			}
		}
		else if (TryReserveSeat(out seat, entry.unit))
		{
			entry.seatUID = seat.owner.UID;
			entry.Component?.SetTargetSeat(seat);
		}
		else
		{
			entry.nextSeatRetry = Time.time + UnityEngine.Random.Range(0.2f, 0.45f);
		}
	}

	private bool TryReserveSeat(out ChairComponent seat, Unit npc)
	{
		List<ChairComponent> value;
		using (CollectionPool<List<ChairComponent>, ChairComponent>.Get(out value))
		{
			List<ChairComponent> value2;
			using (CollectionPool<List<ChairComponent>, ChairComponent>.Get(out value2))
			{
				foreach (Unit npcSeat in MonoSingletonT<UnitManager>.Instance.NpcSeats)
				{
					ChairComponent component = npcSeat.GetComponent<ChairComponent>();
					if (IsReadyChair(component) && IsClassSeat(component) && !component.isSitted && !reservedSeatOwners.ContainsKey(npcSeat.UID))
					{
						if (component is ToiletComponent)
						{
							value2.Add(component);
						}
						else
						{
							value.Add(component);
						}
					}
				}
				seat = null;
				if (value2.Count > 0)
				{
					StudentNPCComponent component2 = npc.GetComponent<StudentNPCComponent>();
					seat = TakeRandomReachableSeat(value2, component2) ?? TakeRandomReachableSeat(value, component2);
				}
				else if (value.Count > 0)
				{
					seat = value[UnityEngine.Random.Range(0, value.Count)];
				}
				if (seat == null)
				{
					return false;
				}
				reservedSeatOwners[seat.owner.UID] = npc.UID;
				return true;
			}
		}
	}

	private static ChairComponent TakeRandomReachableSeat(List<ChairComponent> candidates, StudentNPCComponent npc)
	{
		while (npc != null && candidates.Count > 0)
		{
			int index = UnityEngine.Random.Range(0, candidates.Count);
			ChairComponent chairComponent = candidates[index];
			if (npc.CanReachSeatForAssignment(chairComponent))
			{
				return chairComponent;
			}
			int index2 = candidates.Count - 1;
			candidates[index] = candidates[index2];
			candidates.RemoveAt(index2);
		}
		return null;
	}

	private void ReleaseSeat(ulong seatUID, Unit npc)
	{
		if (reservedSeatOwners.TryGetValue(seatUID, out var value))
		{
			Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(value);
			if ((npc != null && value == npc.UID) || unitByUID == null || !unitByUID.isActived)
			{
				reservedSeatOwners.Remove(seatUID);
			}
		}
		ChairComponent seat = GetSeat(seatUID);
		if (seat != null && npc != null && seat.sitter == npc)
		{
			npc.currentSitUnit = null;
			seat.UnitStand();
		}
	}

	private ChairComponent GetSeat(ulong seatUID)
	{
		if (seatUID == 0L || MonoSingletonT<UnitManager>.Instance?.unitsDict == null)
		{
			return null;
		}
		return MonoSingletonT<UnitManager>.Instance.GetUnitByUID(seatUID)?.GetComponent<ChairComponent>();
	}

	private static bool IsReadyChair(ChairComponent chair)
	{
		if (chair != null && chair.AllowNPCSit && chair.sitPosTrans != null)
		{
			if (!(chair.config != null))
			{
				return chair is ToiletComponent;
			}
			return true;
		}
		return false;
	}

	private bool IsClassSeat(ChairComponent chair)
	{
		Transform transform = chair.sitPosTrans ?? chair.owner.transform;
		if (transform == null || !transform.gameObject.activeInHierarchy)
		{
			return false;
		}
		if (IsBusClassroom)
		{
			if (!(chair is ToiletComponent))
			{
				return transform.IsChildOf(seatingLayout);
			}
			return false;
		}
		if (isArtClassroom)
		{
			if (transform.IsChildOf(seatingLayout))
			{
				return chair.config?.DrawingBoard != null;
			}
			return false;
		}
		if (!(seatingClassroom == null) && (!(seatingLayout != null) || !transform.IsChildOf(seatingLayout)))
		{
			return seatingClassroom.Contains(transform.position);
		}
		return true;
	}

	internal bool IsBusPassengerSeat(ChairComponent chair)
	{
		if (IsBusClassroom)
		{
			return IsClassSeat(chair);
		}
		return false;
	}

	private bool AreChairsReady()
	{
		bool result = false;
		foreach (Unit npcSeat in MonoSingletonT<UnitManager>.Instance.NpcSeats)
		{
			ChairComponent component = npcSeat.GetComponent<ChairComponent>();
			if (component != null && component.AllowNPCSit && IsClassSeat(component))
			{
				if (!IsReadyChair(component))
				{
					return false;
				}
				result = true;
			}
		}
		return result;
	}

	private List<ChairComponent> GetReadyChairs()
	{
		List<ChairComponent> list = new List<ChairComponent>();
		foreach (Unit npcSeat in MonoSingletonT<UnitManager>.Instance.NpcSeats)
		{
			ChairComponent component = npcSeat.GetComponent<ChairComponent>();
			if (IsReadyChair(component))
			{
				list.Add(component);
			}
		}
		return list;
	}

	private void ClearTracking()
	{
		seatChecks.Clear();
		timedSeatChecks.Clear();
		nextTimedSeatCheck = float.PositiveInfinity;
		currentSeatChecks.Clear();
		nextCreationOrder = 0;
		seatChecksNeedSort = false;
		nextSeatAudit = 0f;
		pendingSeatChanges.Clear();
		bellSeatSearch?.Dispose();
		bellSeatSearch = null;
		bellRooms.Clear();
		seatingClassroom = null;
		seatingLayout = null;
		isArtClassroom = false;
		bus = null;
		busToilets = null;
		busToiletBehavior = null;
		nextBusToiletPickAt = null;
		playgroundArea = null;
		cleaningReservations.Clear();
		emptyLitterRoom = null;
		emptyLitterArea = null;
		emptyLitterLayout = null;
		npcEntries.Clear();
		entriesByUID.Clear();
		reservedSeatOwners.Clear();
	}

	public void BackAllNpcStudent()
	{
		if (MonoSingletonT<NetManager>.Instance == null || !MonoSingletonT<NetManager>.Instance.IsHost())
		{
			return;
		}
		playgroundArea = null;
		creationVersion++;
		isCreating = false;
		NPCEntry[] array = npcEntries.ToArray();
		for (int i = 0; i < array.Length; i++)
		{
			Unit unit = array[i].unit;
			if (unit != null && unit.isActived && !unit.IsDead)
			{
				unit.GetComponent<StudentNPCComponent>()?.StopNPCAction();
				unit.GetComponent<StudentItemUseComponent>()?.ReturnItem(returnImmediately: true);
				UnitDestroyMessageResponse_S2C unitDestroyMessageResponse_S2C = new UnitDestroyMessageResponse_S2C
				{
					unitUID = unit.UID
				};
				MonoSingletonT<RoomManager>.Instance.GetUnitMessageHandler().OnUnitDestroyMessageResponse(unitDestroyMessageResponse_S2C);
				MonoSingletonT<RoomManager>.Instance.BroadcastToAllExceptHost(unitDestroyMessageResponse_S2C);
			}
		}
		ClearTracking();
	}

	internal void NotifyBellSeatReadiness()
	{
		bellSeatsDirty = true;
	}

	internal void RingFakeBell(ClassroomItem room, float chance)
	{
		if (!NetRuntime.IsServer || room == null)
		{
			return;
		}
		List<StudentNPCComponent> list = new List<StudentNPCComponent>();
		foreach (NPCEntry npcEntry in npcEntries)
		{
			StudentNPCComponent component = npcEntry.Component;
			if (component != null && component.CanHearFakeBell(room))
			{
				float value = UnityEngine.Random.value;
				if (chance >= 1f || value < chance)
				{
					list.Add(component);
				}
			}
		}
		if (list.Count != 0)
		{
			bellSeatsDirty = true;
			if (list.Exists((StudentNPCComponent npc) => npc.BellReturnsToSeat) && !bellRooms.Contains(room))
			{
				bellRooms.Add(room);
			}
			int num = (list.Count + 1) / 2;
			for (int num2 = 0; num2 < list.Count; num2++)
			{
				int num3 = UnityEngine.Random.Range(num2, list.Count);
				int index = num2;
				List<StudentNPCComponent> list2 = list;
				int index2 = num3;
				StudentNPCComponent studentNPCComponent = list[num3];
				StudentNPCComponent studentNPCComponent2 = list[num2];
				StudentNPCComponent studentNPCComponent3 = (list[index] = studentNPCComponent);
				studentNPCComponent3 = (list2[index2] = studentNPCComponent2);
				bool flag = num2 < num;
				list[num2].ScheduleFakeBell(room, flag ? UnityEngine.Random.Range(0.05f, 0.65f) : UnityEngine.Random.Range(0.8f, 2.4f), flag);
			}
		}
	}

	private void UpdateFakeBellSeats()
	{
		if (bellSeatSearch != null)
		{
			AdvanceBellSeatSearch();
		}
		else
		{
			if (!bellSeatsDirty)
			{
				return;
			}
			bellSeatsDirty = false;
			for (int num = bellRooms.Count - 1; num >= 0; num--)
			{
				ClassroomItem room = bellRooms[num];
				if (room == null)
				{
					bellRooms.RemoveAt(num);
				}
				else
				{
					bool flag = false;
					bool flag2 = false;
					bool flag3 = false;
					foreach (NPCEntry npcEntry in npcEntries)
					{
						StudentNPCComponent component = npcEntry.Component;
						if (component != null && !(component.FakeBellRoom != room) && component.BellReturnsToSeat && !component.HasBellSeat)
						{
							if (component.WaitingToStandForBell)
							{
								flag = true;
								break;
							}
							if (component.ReadyForBellSeat)
							{
								flag3 = true;
							}
							else
							{
								flag2 = true;
							}
						}
					}
					if (!flag)
					{
						if (!flag2)
						{
							bellRooms.RemoveAt(num);
						}
						if (flag3)
						{
							List<NPCEntry> list = npcEntries.FindAll((NPCEntry entry) =>
							{
								StudentNPCComponent component2 = entry.Component;
								return component2 != null && component2.BellReturnsToSeat && component2.FakeBellRoom == room && component2.ReadyForBellSeat && !component2.HasBellSeat;
							});
							list.RemoveAll((NPCEntry entry) =>
							{
								StudentNPCComponent component2 = entry.Component;
								if (component2.CanFinishBellWalk)
								{
									return false;
								}
								component2.EndFakeBell();
								return true;
							});
							if (list.Count != 0)
							{
								bellSeatSearch = AssignBellSeats(room, list);
								AdvanceBellSeatSearch();
								break;
							}
						}
					}
				}
			}
		}
	}

	private void AdvanceBellSeatSearch()
	{
		using (StudentNPCComponent.SeatProjectionBatch.Begin())
		{
			double num = Time.realtimeSinceStartupAsDouble + 0.001;
			for (int i = 0; i < 4; i++)
			{
				if (!bellSeatSearch.MoveNext())
				{
					bellSeatSearch.Dispose();
					bellSeatSearch = null;
					bellSeatsDirty = true;
					break;
				}
				if (Time.realtimeSinceStartupAsDouble >= num)
				{
					break;
				}
			}
		}
	}

	private bool IsBellSeat(ChairComponent seat, ClassroomItem room)
	{
		if (room != null && seat != null && seat.IsActive && seat.owner != null && seat.owner.isActived && seat.AllowNPCSit && (room.floorIndex != 11 || !(seat is ToiletComponent)) && seat.sitPosTrans != null && seat.sitPosTrans.gameObject.activeInHierarchy && room.Contains(seat.sitPosTrans.position))
		{
			if (isArtClassroom && !(room != seatingClassroom))
			{
				return IsClassSeat(seat);
			}
			return true;
		}
		return false;
	}

	private IEnumerator<int> AssignBellSeats(ClassroomItem room, List<NPCEntry> group)
	{
		HashSet<ulong> participants = new HashSet<ulong>();
		int[] sequences = new int[group.Count];
		for (int i = 0; i < group.Count; i++)
		{
			participants.Add(group[i].uid);
			sequences[i] = group[i].Component.BellSequence;
		}
		List<ChairComponent> seats = GetReadyChairs();
		seats.RemoveAll((ChairComponent seat) => !IsBellSeat(seat, room) || seat.isSitted || (reservedSeatOwners.TryGetValue(seat.owner.UID, out var value2) && !participants.Contains(value2)));
		ulong[] seatIds = new ulong[seats.Count];
		for (int num = 0; num < seats.Count; num++)
		{
			seatIds[num] = seats[num].owner.UID;
		}
		int[] assignments = new int[group.Count];
		bool[] occupied = new bool[seats.Count];
		sbyte[,] reachable = new sbyte[group.Count, seats.Count];
		for (int i2 = 0; i2 < group.Count; i2++)
		{
			assignments[i2] = -1;
			if (!CanAssign(i2))
			{
				continue;
			}
			for (int j = 0; j < seats.Count; j++)
			{
				if (!occupied[j] && seatIds[j] != group[i2].seatUID && SeatAvailable(j))
				{
					if (!CanAssign(i2))
					{
						break;
					}
					reachable[i2, j] = (sbyte)(group[i2].Component.CanReachSeat(seats[j]) ? 1 : (-1));
					yield return 0;
					if (reachable[i2, j] >= 0)
					{
						assignments[i2] = j;
						occupied[j] = true;
						break;
					}
				}
			}
			if (assignments[i2] >= 0)
			{
				continue;
			}
			int[] original = new int[group.Count];
			for (int num2 = 0; num2 < group.Count; num2++)
			{
				original[num2] = Array.IndexOf(seatIds, group[num2].seatUID);
			}
			bool[] withdrawn = new bool[group.Count];
			bool[] unavailable = new bool[seats.Count];
			bool flag;
			do
			{
				foreach (var (num3, num4) in FakeBellSeatPlan.Choose(reachable, original, assignments))
				{
					if (!CanAssign(num3) || !SeatAvailable(num4))
					{
						reachable[num3, num4] = -1;
						continue;
					}
					reachable[num3, num4] = (sbyte)(group[num3].Component.CanReachSeat(seats[num4]) ? 1 : (-1));
					yield return 0;
				}
				flag = false;
				for (int num5 = 0; num5 < group.Count; num5++)
				{
					if (!withdrawn[num5] && !CanAssign(num5))
					{
						withdrawn[num5] = true;
						for (int num6 = 0; num6 < seats.Count; num6++)
						{
							reachable[num5, num6] = -1;
						}
						flag = true;
					}
				}
				for (int num7 = 0; num7 < seats.Count; num7++)
				{
					if (!unavailable[num7] && (!SeatAvailable(num7) || (reservedSeatOwners.TryGetValue(seatIds[num7], out var value) && !participants.Contains(value))))
					{
						unavailable[num7] = true;
						for (int num8 = 0; num8 < group.Count; num8++)
						{
							reachable[num8, num7] = -1;
						}
						flag = true;
					}
				}
			}
			while (flag);
			break;
		}
		for (int num9 = 0; num9 < group.Count; num9++)
		{
			if (CanAssign(num9))
			{
				NPCEntry nPCEntry = group[num9];
				ReleaseSeat(nPCEntry.seatUID, nPCEntry.unit);
				QueueSeatCheck(nPCEntry);
				nPCEntry.seatUID = 0uL;
				nPCEntry.bellReturnRoom = room;
			}
		}
		for (int num10 = 0; num10 < group.Count; num10++)
		{
			if (CanAssign(num10))
			{
				NPCEntry nPCEntry2 = group[num10];
				int num11 = assignments[num10];
				if (num11 < 0 || !SeatAvailable(num11) || reservedSeatOwners.ContainsKey(seatIds[num11]))
				{
					nPCEntry2.Component.ClearTargetSeat();
					nPCEntry2.nextBellSeatCheck = Time.time + UnityEngine.Random.Range(0.1f, 0.5f);
				}
				else
				{
					nPCEntry2.seatUID = seatIds[num11];
					reservedSeatOwners[nPCEntry2.seatUID] = nPCEntry2.uid;
					nPCEntry2.Component.ScheduleBellSeatReturn(seats[num11]);
				}
			}
		}
		bool CanAssign(int student)
		{
			StudentNPCComponent component = group[student].Component;
			if (room != null && component != null && component.IsActive && component.BellSequence == sequences[student] && component.FakeBellRoom == room && component.ReadyForBellSeat && !component.HasBellSeat)
			{
				return component.CanFinishBellWalk;
			}
			return false;
		}
		bool SeatAvailable(int index)
		{
			ChairComponent chairComponent = seats[index];
			if (IsBellSeat(chairComponent, room) && chairComponent.owner.UID == seatIds[index])
			{
				return !chairComponent.isSitted;
			}
			return false;
		}
	}
}
