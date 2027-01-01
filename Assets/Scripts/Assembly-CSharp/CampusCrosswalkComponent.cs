using System;
using System.Collections.Generic;
using System.Linq;
using Mirror;
using UnityEngine;
using UnityEngine.AI;

public sealed class CampusCrosswalkComponent : UnitComponent
{
	internal readonly struct RoadSpace
	{
		private readonly Transform space;

		private readonly Matrix4x4 inverse;

		private readonly Vector3 center;

		internal readonly Vector3 half;

		internal readonly Vector3 right;

		internal readonly Vector3 worldCenter;

		internal readonly float scaleX;

		internal RoadSpace(BoxCollider box)
		{
			Transform transform = (space = box.transform);
			inverse = transform.worldToLocalMatrix;
			center = box.center;
			half = box.size * 0.5f;
			right = transform.right;
			worldCenter = transform.TransformPoint(center);
			scaleX = transform.TransformVector(Vector3.right).magnitude;
		}

		internal Vector3 Local(Vector3 point)
		{
			Vector3 result = inverse.MultiplyPoint3x4(point) - center;
			if (Mathf.Abs(result.z) < 0.0001f || Mathf.Abs(Mathf.Abs(result.z) - half.z) < 0.0001f || Mathf.Abs(Mathf.Abs(result.x) - half.x) < 0.0001f)
			{
				return space.InverseTransformPoint(point) - center;
			}
			return result;
		}
	}

	private const float GreenStartSpreadSeconds = 3f;

	private readonly Dictionary<ulong, Vector3> waitingSpots = new Dictionary<ulong, Vector3>();

	private readonly Dictionary<ulong, float> crossingLanes = new Dictionary<ulong, float>();

	private CampusCrosswalkConfig config;

	private readonly CampusTrafficCandidates candidates = new CampusTrafficCandidates();

	private readonly CampusAudioLoop ambience = new CampusAudioLoop(AudioEvents.sfx_ChagangAmbience_sfx);

	private readonly CampusAudioLoop crosswalkNotice = new CampusAudioLoop(AudioEvents.sfx_ChagangCrosswalk_sfx);

	private CampusSignalConfig streetSideSignal;

	private bool trafficAudible;

	private CampusCarComponent[] cars;

	private CampusCarComponent[] ungroupedCars;

	private CampusTrafficLane[] branchLanes;

	private CampusSignalComponent[] signals;

	private bool ready;

	private double vehiclePhaseStart;

	private double nextTrafficQuery;

	private float redDuration;

	private float greenDuration;

	private bool hasSignal;

	private bool green;

	private int displayedSeconds;

	private RoadSpace road;

	private bool bridgeReady;

	private int bridgeAgent;

	private int bridgeMask;

	private Vector3 bridgeMid;

	private Vector3 bridgeEnd;

	private float curbHalfWidth;

	private Vector3 curbCenter;

	private Vector3 curbRight;

	private Vector3 curbForward;

	private Vector3 curbOffset;

	internal bool WalkSignalOn
	{
		get
		{
			if (ready)
			{
				return green;
			}
			return false;
		}
	}

	public override void OnBindObj(ObjectModel obj)
	{
		config = (CampusCrosswalkConfig)obj;
		bridgeReady = false;
		BindCurb();
		cars = new CampusCarComponent[config.cars.Length];
		signals = new CampusSignalComponent[config.signals.Length];
	}

	private bool TryBindTraffic()
	{
		UnitManager instance = MonoSingletonT<UnitManager>.Instance;
		for (int i = 0; i < cars.Length; i++)
		{
			cars[i] = instance.GetUnitByUID(config.cars[i].UID)?.GetComponent<CampusCarComponent>();
			if (cars[i]?.owner.model == null)
			{
				return false;
			}
		}
		for (int j = 0; j < signals.Length; j++)
		{
			signals[j] = instance.GetUnitByUID(config.signals[j].UID)?.GetComponent<CampusSignalComponent>();
			if (signals[j]?.owner.model == null)
			{
				return false;
			}
		}
		streetSideSignal = config.signals.FirstOrDefault((CampusSignalConfig signal) => !IsNorthOfRoad(signal.transform.position));
		redDuration = Mathf.Max(0.1f, config.redSeconds);
		greenDuration = Mathf.Max(0.1f, config.greenSeconds);
		CampusCarComponent[] array = cars;
		for (int num = 0; num < array.Length; num++)
		{
			array[num].Configure(config.crosswalk, candidates);
		}
		ConfigureBranchLanes();
		hasSignal = NetRuntime.IsServer;
		vehiclePhaseStart = NetworkTime.time;
		nextTrafficQuery = 0.0;
		SetLight(walk: false);
		UpdateCountdown(0);
		UpdateCarPoses(0.0, instant: true);
		return true;
	}

	public override void OnPassive()
	{
		StopTrafficAudio();
	}

	private void StopTrafficAudio()
	{
		if (!trafficAudible)
		{
			return;
		}
		trafficAudible = false;
		crosswalkNotice.Stop();
		ambience.Stop();
		if (cars != null)
		{
			CampusCarComponent[] array = cars;
			for (int i = 0; i < array.Length; i++)
			{
				array[i]?.StopTrafficAudio();
			}
		}
	}

	public override void OnDisBindObj(ObjectModel obj)
	{
		StopTrafficAudio();
		waitingSpots.Clear();
		crossingLanes.Clear();
		hasSignal = false;
		ready = false;
		config = null;
		road = default;
		bridgeReady = false;
		candidates.Clear();
		cars = null;
		ungroupedCars = null;
		branchLanes = null;
		streetSideSignal = null;
		signals = null;
	}

	private CampusTrafficState_S2C Snapshot()
	{
		return new CampusTrafficState_S2C
		{
			crosswalkUID = base.owner.UID,
			vehiclePhaseStart = vehiclePhaseStart
		};
	}

	internal static void SendTrafficState(NetworkConnectionToClient connection, CampusTrafficQuery_C2S query)
	{
		CampusCrosswalkComponent campusCrosswalkComponent = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(query.crosswalkUID)?.GetComponent<CampusCrosswalkComponent>();
		if (connection != null && campusCrosswalkComponent != null && campusCrosswalkComponent.hasSignal && campusCrosswalkComponent.owner.UID == query.crosswalkUID)
		{
			MonoSingletonT<RoomManager>.Instance.SendToClient(connection, campusCrosswalkComponent.Snapshot());
		}
	}

	internal static void ReceiveTrafficState(CampusTrafficState_S2C state)
	{
		CampusCrosswalkComponent campusCrosswalkComponent = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(state.crosswalkUID)?.GetComponent<CampusCrosswalkComponent>();
		if (!NetRuntime.IsServer && campusCrosswalkComponent != null && campusCrosswalkComponent.ready && (!campusCrosswalkComponent.hasSignal || !(campusCrosswalkComponent.vehiclePhaseStart >= state.vehiclePhaseStart)))
		{
			bool instant = !campusCrosswalkComponent.hasSignal;
			campusCrosswalkComponent.hasSignal = true;
			campusCrosswalkComponent.vehiclePhaseStart = state.vehiclePhaseStart;
			campusCrosswalkComponent.ApplyPhase(NetworkTime.time, instant);
		}
	}

	public override void OnFixedUpdate(float dt)
	{
		if (!ready && !(ready = TryBindTraffic()))
		{
			return;
		}
		double time = NetworkTime.time;
		if (!hasSignal)
		{
			if (NetworkClient.isConnected)
			{
				NetworkConnectionToServer connection = NetworkClient.connection;
				if (connection != null && connection.isAuthenticated && time >= nextTrafficQuery)
				{
					nextTrafficQuery = time + 1.0;
					MonoSingletonT<RoomManager>.Instance.SendToServer(new CampusTrafficQuery_C2S
					{
						crosswalkUID = base.owner.UID
					});
				}
			}
		}
		else
		{
			ApplyPhase(time, instant: false);
		}
	}

	private void ApplyPhase(double now, bool instant)
	{
		double trafficAge = TrafficAge(now);
		float num = PhaseElapsed(trafficAge);
		bool flag = num >= redDuration;
		if (green != flag)
		{
			SetLight(flag);
		}
		float num2 = (flag ? (redDuration + greenDuration) : redDuration);
		UpdateCountdown(CountdownSeconds(num2 - num));
		UpdateCarPoses(trafficAge, instant);
	}

	private double TrafficAge(double now)
	{
		return Math.Max(0.0, now - vehiclePhaseStart);
	}

	private float PhaseElapsed(double trafficAge)
	{
		return (float)(trafficAge % ((double)redDuration + (double)greenDuration));
	}

	private void SetLight(bool walk)
	{
		green = walk;
		displayedSeconds = -1;
		CampusSignalComponent[] array = signals;
		for (int i = 0; i < array.Length; i++)
		{
			array[i].SetWalk(walk);
		}
		if (config.countdownSignals == null)
		{
			return;
		}
		CampusSignalCountdown[] countdownSignals = config.countdownSignals;
		foreach (CampusSignalCountdown campusSignalCountdown in countdownSignals)
		{
			if (campusSignalCountdown != null)
			{
				campusSignalCountdown.SetWalk(walk);
			}
		}
	}

	internal static int CountdownSeconds(double remaining)
	{
		if (!(remaining > 0.0) || !(remaining <= 99.0))
		{
			return 0;
		}
		return (int)Math.Ceiling(remaining);
	}

	private void UpdateCountdown(int seconds)
	{
		if (displayedSeconds == seconds)
		{
			return;
		}
		displayedSeconds = seconds;
		if (config.countdownSignals == null)
		{
			return;
		}
		CampusSignalCountdown[] countdownSignals = config.countdownSignals;
		foreach (CampusSignalCountdown campusSignalCountdown in countdownSignals)
		{
			if (campusSignalCountdown != null)
			{
				campusSignalCountdown.Show(seconds);
			}
		}
	}

	private void UpdateCarPoses(double trafficAge, bool instant)
	{
		using (new NetworkQualityLog.HostUpdateTimer(NetworkQualityLog.UpdatePhase.Traffic))
		{
			candidates.Invalidate();
			CampusCarComponent[] array = ungroupedCars ?? cars;
			for (int i = 0; i < array.Length; i++)
			{
				array[i].UpdatePose(trafficAge, redDuration, greenDuration, instant);
			}
			if (branchLanes != null)
			{
				CampusTrafficLane[] array2 = branchLanes;
				for (int i = 0; i < array2.Length; i++)
				{
					array2[i].Update(trafficAge, vehiclePhaseStart, instant);
				}
			}
			if (!instant && NetRuntime.IsServer)
			{
				Unit unit = CampusGateLayoutComponent.ActiveLayout?.Speaker;
				if (unit != null && unit.isActived && !unit.backNextFrame && !unit.IsDead && unit.GetData<RoleData>().NetData.MountingPointNet.MountingUID == 0L && unit.transform != null && unit.transform.TryGetComponent<BoxCollider>(out var component) && component.enabled && !component.isTrigger && component.gameObject.activeInHierarchy)
				{
					Bounds bounds = component.bounds;
					array = cars;
					for (int i = 0; i < array.Length && !array[i].TryPushLooseSpeaker(unit, component, bounds); i++)
					{
					}
				}
			}
			if (!hasSignal || !base.IsActive || !config.isActiveAndEnabled || !CampusAudioLoop.AtCampus(MonoSingletonT<UnitManager>.Instance.localPlayer))
			{
				StopTrafficAudio();
				return;
			}
			trafficAudible = true;
			ambience.Play(base.owner.UID, Vector3.zero);
			if (streetSideSignal != null && streetSideSignal.isActiveAndEnabled)
			{
				if (crosswalkNotice.NeedsBroadcastUpdate)
				{
					Vector3 position = streetSideSignal.redLight.transform.position;
					Vector3 position2 = streetSideSignal.greenLight.transform.position;
					crosswalkNotice.Play(streetSideSignal.UID, (position + position2) * 0.5f);
				}
			}
			else
			{
				crosswalkNotice.Stop();
			}
			array = cars;
			for (int i = 0; i < array.Length; i++)
			{
				array[i].UpdateTrafficAudio(in road, trafficAge, !green);
			}
		}
	}

	private void ConfigureBranchLanes()
	{
		if (!config.staggerBranchTraffic)
		{
			return;
		}
		List<CampusTrafficLane> list = new List<CampusTrafficLane>();
		HashSet<CampusCarComponent> scheduled = new HashSet<CampusCarComponent>();
		foreach (IGrouping<Transform, int> item2 in from i in Enumerable.Range(0, cars.Length)
			group i by config.cars[i].route)
		{
			CampusCarComponent[] members = item2.Select((int i) => cars[i]).ToArray();
			if (members.Length < 2 || members.Any((CampusCarComponent car) => !car.CanUseLaneSchedule || !Mathf.Approximately(car.CruiseSpeed, members[0].CruiseSpeed)))
			{
				continue;
			}
			CampusTrafficLane campusTrafficLane = new CampusTrafficLane(members, (ulong)list.Count + 1uL, redDuration, greenDuration);
			if (campusTrafficLane.HasRoomForQueue)
			{
				list.Add(campusTrafficLane);
				CampusCarComponent[] array = members;
				foreach (CampusCarComponent item in array)
				{
					scheduled.Add(item);
				}
			}
		}
		branchLanes = list.ToArray();
		ungroupedCars = cars.Where((CampusCarComponent car) => !scheduled.Contains(car)).ToArray();
	}

	internal bool IsNorthOfRoad(Vector3 position)
	{
		return road.Local(position).z > 0f;
	}

	internal bool IsOffRoadOnSameSide(Vector3 from, Vector3 to)
	{
		float z = road.half.z;
		float z2 = road.Local(from).z;
		float z3 = road.Local(to).z;
		if (!(z2 < 0f - z) || !(z3 < 0f - z))
		{
			if (z2 > z)
			{
				return z3 > z;
			}
			return false;
		}
		return true;
	}

	internal static float Variation(ulong uid, uint trip, uint salt)
	{
		int num = (int)uid ^ (int)(uid >> 32) ^ ((int)trip * -1640531527) ^ (int)salt;
		uint num2 = ((uint)num ^ ((uint)num >> 16)) * 2146121005;
		int num3 = (int)(num2 ^ (num2 >> 15)) * -2073254261;
		return (float)(((uint)num3 ^ ((uint)num3 >> 16)) & 0xFFFFFF) / 16777216f;
	}

	internal float StartDelay(ulong uid, uint trip)
	{
		return Variation(uid, trip, 1u) * Mathf.Max(0f, config.startSpreadSeconds);
	}

	internal bool WantsBridge(ulong uid, uint trip)
	{
		return Variation(uid, trip, 7u) < config.bridgeProbability;
	}

	internal bool HasBridgeRoute(NavMeshQueryFilter filter)
	{
		if (bridgeReady && bridgeAgent == filter.agentTypeID)
		{
			return bridgeMask == filter.areaMask;
		}
		return false;
	}

	internal bool TryChooseBridge(ulong uid, uint trip, NavMeshQueryFilter filter, NavMeshPath path, out Vector3 midpoint, out Vector3 exit)
	{
		midpoint = (exit = default);
		if (config.bridgeMidpoint == null || config.bridgeExit == null || !config.bridgeMidpoint.gameObject.activeInHierarchy || !config.bridgeExit.gameObject.activeInHierarchy || !WantsBridge(uid, trip))
		{
			return false;
		}
		if (HasBridgeRoute(filter))
		{
			midpoint = bridgeMid;
			exit = bridgeEnd;
			return true;
		}
		if (!NavMesh.SamplePosition(config.bridgeMidpoint.position, out var hit, 0.5f, filter) || !NavMesh.SamplePosition(config.bridgeExit.position, out var hit2, 0.5f, filter) || !IsNorthOfRoad(hit2.position))
		{
			return false;
		}
		long start = NetworkQualityLog.BeginCampusPath();
		bool flag = NavMesh.CalculatePath(hit.position, hit2.position, filter, path) && path.status == NavMeshPathStatus.PathComplete;
		NetworkQualityLog.EndCampusPath(start, flag);
		if (!flag)
		{
			return false;
		}
		bridgeAgent = filter.agentTypeID;
		bridgeMask = filter.areaMask;
		midpoint = (bridgeMid = hit.position);
		exit = (bridgeEnd = hit2.position);
		bridgeReady = true;
		return true;
	}

	internal Vector3 CrossingTarget(ulong uid, bool exit)
	{
		crossingLanes.TryGetValue(uid, out var value);
		Vector3 vector = CurbPoint(southbound: false, exit, value);
		if (!exit)
		{
			return vector;
		}
		return vector + curbForward * 1.5f;
	}

	internal bool HasReachedCurb(Vector3 position, bool exit)
	{
		return Vector3.Dot(position - curbCenter, curbOffset) >= (exit ? curbOffset.sqrMagnitude : (0f - curbOffset.sqrMagnitude));
	}

	internal void RetryCrossingLane(ulong uid)
	{
		if (crossingLanes.TryGetValue(uid, out var value))
		{
			float num = curbHalfWidth * 0.85f;
			if (!(num <= 0f))
			{
				float num2 = Mathf.Min(num, Mathf.Max(0.5f, config.studentSpacing * 0.7f));
				crossingLanes[uid] = Mathf.Repeat(value + num + num2, 2f * num) - num;
			}
		}
	}

	private Vector3 CurbPoint(bool southbound, bool exit, float lateralOffset)
	{
		return curbCenter + curbRight * lateralOffset + ((exit != southbound) ? curbOffset : (-curbOffset));
	}

	private void BindCurb()
	{
		BoxCollider crosswalk = config.crosswalk;
		road = new RoadSpace(crosswalk);
		Transform transform = crosswalk.transform;
		float num = 0.5f * crosswalk.size.z * transform.TransformVector(Vector3.forward).magnitude;
		curbHalfWidth = road.half.x * road.scaleX;
		curbCenter = road.worldCenter;
		curbCenter.y = transform.position.y;
		curbRight = transform.right;
		curbForward = transform.forward;
		curbOffset = curbForward * (num + config.curbSetback);
	}

	internal Vector3 WaitingSpot(ulong uid, uint trip, bool southbound)
	{
		if (waitingSpots.TryGetValue(uid, out var value))
		{
			return value;
		}
		Vector3 vector = CurbPoint(southbound, exit: false, 0f);
		Vector3 vector2 = (southbound ? curbForward : (-curbForward));
		Vector3 vector3 = curbRight;
		float num = -1f;
		value = vector;
		float num2 = Mathf.Max(0.45f, config.studentSpacing);
		for (uint num3 = 0u; num3 < 12; num3++)
		{
			uint num4 = 10 + 101 * num3;
			float num5 = (Variation(uid, trip, num4) - 0.5f) * config.waitingWidth;
			float num6 = num2 + Variation(uid, trip, num4 + 1) * config.waitingDepth;
			if (num3 >= 4)
			{
				num6 += ((num3 < 8) ? 1f : 2f) * num2;
			}
			if (!NavMesh.SamplePosition(vector + vector3 * num5 + vector2 * num6, out var hit, 0.5f, -1) || Vector3.Dot(hit.position - vector, vector2) < -0.15f)
			{
				continue;
			}
			float num7 = float.PositiveInfinity;
			foreach (Vector3 value2 in waitingSpots.Values)
			{
				num7 = Mathf.Min(num7, (hit.position - value2).sqrMagnitude);
			}
			if (!(num7 <= num))
			{
				num = num7;
				value = hit.position;
				if (num7 >= num2 * num2)
				{
					break;
				}
			}
		}
		waitingSpots.Add(uid, value);
		return value;
	}

	internal bool TryShiftWaitingSpot(ulong uid, out Vector3 point)
	{
		point = default;
		if (!ready || green || !waitingSpots.TryGetValue(uid, out var value) || redDuration - PhaseElapsed(TrafficAge(NetworkTime.time)) < 1.5f)
		{
			return false;
		}
		Vector3 vector = ((UnityEngine.Random.value < 0.5f) ? curbRight : (-curbRight));
		Vector3 vector2 = value + vector * UnityEngine.Random.Range(0.45f, 0.85f);
		if (Mathf.Abs(Vector3.Dot(vector2 - curbCenter, curbRight)) > config.waitingWidth * 0.5f || !NavMesh.SamplePosition(vector2, out var hit, 0.2f, -1) || !IsOffRoadOnSameSide(value, hit.position) || NavMesh.Raycast(value, hit.position, out var _, -1))
		{
			return false;
		}
		float num = Mathf.Max(0.65f, config.studentSpacing * 0.8f);
		foreach (KeyValuePair<ulong, Vector3> waitingSpot in waitingSpots)
		{
			if (waitingSpot.Key != uid && (hit.position - waitingSpot.Value).sqrMagnitude < num * num)
			{
				return false;
			}
		}
		waitingSpots[uid] = (point = hit.position);
		return true;
	}

	internal bool TryBeginCrossing(ulong uid, uint trip, float walkSpeed)
	{
		if (!WalkSignalOn || walkSpeed <= 0f)
		{
			return false;
		}
		float num = PhaseElapsed(TrafficAge(NetworkTime.time)) - redDuration;
		float num2 = Variation(uid, trip, 3u) * Mathf.Min(3f, greenDuration);
		if (num < num2 || num >= greenDuration || !waitingSpots.TryGetValue(uid, out var value))
		{
			return false;
		}
		float num3 = curbHalfWidth;
		float num4 = Mathf.Max(0.5f * config.waitingWidth, num3);
		float num5 = Vector3.Dot(value - road.worldCenter, road.right);
		float num6 = num3 * 0.85f;
		float num7 = Mathf.Clamp(num5 / num4, -1f, 1f) * num6;
		float num8 = Mathf.Clamp(config.studentSpacing * Mathf.Lerp(0.75f, 1.25f, Variation(uid, trip, 4u)), 0.7f, 1.3f);
		Vector3 vector = CurbPoint(southbound: false, exit: false, num7);
		float num9 = Vector3.Dot(vector - value, curbForward);
		float requiredLead = num8 - Mathf.Clamp(num9 - 0.55f, 0f, 1.9f);
		if (!EntryClear(vector, requiredLead))
		{
			float num10 = ((num7 > 0f) ? (0f - num8) : num8);
			if (Mathf.Abs(num7 + num10) > num6 || !EntryClear(vector + curbRight * num10, requiredLead))
			{
				num10 = 0f - num10;
				if (Mathf.Abs(num7 + num10) > num6 || !EntryClear(vector + curbRight * num10, requiredLead))
				{
					return false;
				}
			}
			num7 += num10;
			vector += curbRight * num10;
		}
		if (num > 3f)
		{
			float num11 = (Vector3.Distance(value, vector) + 2f * curbOffset.magnitude) / walkSpeed + 0.85f;
			if (num + num11 > greenDuration)
			{
				return false;
			}
		}
		crossingLanes.Add(uid, num7);
		waitingSpots.Remove(uid);
		return true;
	}

	private bool EntryClear(Vector3 entry, float requiredLead)
	{
		foreach (KeyValuePair<ulong, float> crossingLane in crossingLanes)
		{
			Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(crossingLane.Key);
			if (!(unitByUID?.transform == null))
			{
				Vector3 lhs = unitByUID.Position - entry;
				float num = Vector3.Dot(lhs, curbForward);
				if (!(num >= requiredLead) && Mathf.Abs((num < 0f) ? (Vector3.Dot(entry - curbCenter, curbRight) - crossingLane.Value) : Vector3.Dot(lhs, curbRight)) < 0.65f)
				{
					return false;
				}
			}
		}
		return true;
	}

	internal void RemovePedestrian(ulong uid)
	{
		waitingSpots.Remove(uid);
		crossingLanes.Remove(uid);
	}
}
