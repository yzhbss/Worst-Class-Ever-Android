using System;
using System.Collections.Generic;
using FMODUnity;
using Mirror;
using UnityEngine;
using UnityEngine.AI;

public sealed class CampusCarComponent : UnitComponent
{
	private struct EnginePoseSampler
	{
		private Vector3 lastPosition;

		private bool initialized;

		private bool stopped;

		private double interval;

		private double next;

		internal bool Sample(double now, float distanceSquared, Vector3 position, bool stationary)
		{
			if ((initialized & stationary) && stopped && position.Equals(lastPosition))
			{
				return false;
			}
			double num = ((distanceSquared <= 64f) ? 0.0 : ((distanceSquared <= 225f) ? 0.05 : ((distanceSquared <= 625f) ? 0.1 : 0.2)));
			bool flag = !initialized || num != interval || stationary != stopped || now < next - interval - 1E-05 || now >= next + interval;
			if (!flag && now + 1E-05 < next)
			{
				return false;
			}
			initialized = true;
			stopped = stationary;
			lastPosition = position;
			interval = num;
			next = (flag ? now : next) + num;
			return true;
		}
	}

	private const float SidePushClearance = 0.25f;

	private const float SidePushLift = 0.18f;

	private readonly Dictionary<ulong, bool> characterContacts = new Dictionary<ulong, bool>();

	private CampusTrafficCandidates candidates;

	private Rigidbody body;

	private BoxCollider bumper;

	private Transform road;

	private Matrix4x4 roadToWorld;

	private Matrix4x4 worldToRoad;

	private Vector3 lane;

	private int direction;

	private float halfLength;

	private float speed;

	private float delay;

	private float ramp;

	private float stopX;

	private bool brakePending;

	private float currentSpeed;

	private CampusCarConfig.RoutePoint[] routePoints;

	private Vector3 routeTranslation;

	private int routeSegment;

	private float routeLength;

	private float routeStartDistance;

	private Quaternion modelRotation;

	private CampusCarRouteFade routeFade;

	private float fadeDistance;

	private float visibility;

	private readonly CampusAudioLoop engine = new CampusAudioLoop(AudioEvents.sfx_ChagangCarEngine_sfx);

	private readonly CampusCarHorn horn = new CampusCarHorn();

	private EnginePoseSampler enginePose;

	private double nextHornCheck = -1.0;

	private bool hornOccupied;

	private bool hornApproaching;

	private bool hornGreen;

	private bool ignoreCrosswalkSignal;

	private double lastSignalAge;

	private double signalLapStart;

	private bool signalLapStartsStopped;

	private Vector3 travelForward;

	private GameObject vehicleVisual;

	private Renderer[] hiddenRenderers;

	private static RaycastHit[] sideHits = new RaycastHit[8];

	private static Collider[] sideOverlaps = new Collider[8];

	private static readonly int SpeakerFloorMask = LayerMask.GetMask("Ground", "BlackGround");

	private static readonly int SpeakerBlockers = LayerMask.GetMask("Default", "Ground", "BlackGround", "Wall", "Door", "Obstacle");

	internal bool CanUseLaneSchedule
	{
		get
		{
			if (!ignoreCrosswalkSignal && routeFade != null)
			{
				return speed > 0f;
			}
			return false;
		}
	}

	internal float RouteLength => routeLength;

	internal float RouteStopPosition => routeStartDistance;

	internal float CruiseSpeed => speed;

	internal float BrakeTime => ramp;

	internal void Configure(BoxCollider stripes, CampusTrafficCandidates traffic)
	{
		candidates = traffic;
		visibility = 1f;
		routeFade?.Dispose();
		routeFade = null;
		CampusCarConfig campusCarConfig = (CampusCarConfig)base.owner.model;
		body = campusCarConfig.body;
		direction = (campusCarConfig.eastbound ? 1 : (-1));
		speed = Mathf.Max(0f, campusCarConfig.speed);
		delay = Mathf.Max(0f, campusCarConfig.startDelay);
		road = body.transform.parent;
		bumper = campusCarConfig.bumper;
		ramp = Mathf.Max(0f, campusCarConfig.rampSeconds);
		ignoreCrosswalkSignal = campusCarConfig.ignoreCrosswalkSignal;
		lastSignalAge = -1.0;
		bool flag = ConfigureRoute(campusCarConfig);
		ApplyVehicleVisual(campusCarConfig, flag);
		if (flag)
		{
			fadeDistance = Mathf.Min(campusCarConfig.loopFadeDistance, routeLength * 0.25f);
			if (fadeDistance > 0f)
			{
				routeFade = new CampusCarRouteFade(body.transform);
			}
			return;
		}
		roadToWorld = road.localToWorldMatrix;
		worldToRoad = road.worldToLocalMatrix;
		lane = body.transform.localPosition;
		float x = road.InverseTransformPoint(stripes.transform.TransformPoint(stripes.center)).x;
		float num = road.InverseTransformPoint(bumper.transform.TransformPoint(bumper.center)).x - lane.x;
		float num2 = ProjectedHalfLength(bumper);
		float num3 = ProjectedHalfLength(stripes) + num2 + Mathf.Max(0f, campusCarConfig.stopGap);
		stopX = x - num - (float)direction * num3;
		halfLength = Mathf.Max(campusCarConfig.laneHalfLength, Mathf.Abs(x - num) + num3 + num2);
		ramp = ((speed > 0f) ? Mathf.Min(ramp, 2f * halfLength / speed) : 0f);
		travelForward = road.right * direction;
	}

	private void ApplyVehicleVisual(CampusCarConfig config, bool hasRoute)
	{
		RestoreVehicleVisual();
		if (!(config.vehicleVisual == null))
		{
			hiddenRenderers = Array.FindAll(body.GetComponentsInChildren<Renderer>(), (Renderer renderer) => renderer.enabled);
			vehicleVisual = UnityEngine.Object.Instantiate(config.vehicleVisual, body.transform, worldPositionStays: false);
			float y = config.visualYaw - (hasRoute ? config.modelYaw : 0f);
			vehicleVisual.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.Euler(0f, y, 0f));
			Renderer[] array = hiddenRenderers;
			for (int num = 0; num < array.Length; num++)
			{
				array[num].enabled = false;
			}
		}
	}

	private void RestoreVehicleVisual()
	{
		if (vehicleVisual != null)
		{
			vehicleVisual.SetActive(value: false);
			UnityEngine.Object.Destroy(vehicleVisual);
		}
		vehicleVisual = null;
		if (hiddenRenderers == null)
		{
			return;
		}
		Renderer[] array = hiddenRenderers;
		foreach (Renderer renderer in array)
		{
			if (renderer != null)
			{
				renderer.enabled = true;
			}
		}
		hiddenRenderers = null;
	}

	private bool ConfigureRoute(CampusCarConfig config)
	{
		routeLength = 0f;
		if (config.route == null || config.route.childCount < 2)
		{
			return false;
		}
		CampusCarConfig.RouteData route = config.GetRoute();
		routePoints = route.points;
		routeSegment = 1;
		routeTranslation = config.route.position - route.origin;
		routeLength = routePoints[routePoints.Length - 1].distance;
		routeStartDistance = route.startDistance;
		modelRotation = Quaternion.Euler(0f, config.modelYaw, 0f);
		return routeLength > 0.001f;
	}

	public override void OnBindObj(ObjectModel obj)
	{
		base.owner.GetComponent<SyncTransformComponet>()?.SetBlockSyncEnt(isStop: true);
		CampusTrafficDropCollisions.RegisterVehicle(((CampusCarConfig)obj).bumper);
	}

	public override void OnPassive()
	{
		StopTrafficAudio();
	}

	public override void OnDisBindObj(ObjectModel obj)
	{
		StopTrafficAudio();
		routeFade?.Dispose();
		routeFade = null;
		RestoreVehicleVisual();
		CampusTrafficDropCollisions.UnregisterVehicle(((CampusCarConfig)obj).bumper);
		candidates = null;
		body = null;
		bumper = null;
		road = null;
		routePoints = null;
		routeLength = 0f;
		currentSpeed = 0f;
		characterContacts.Clear();
	}

	private float ProjectedHalfLength(BoxCollider box)
	{
		Matrix4x4 matrix4x = road.worldToLocalMatrix * box.transform.localToWorldMatrix;
		return 0.5f * (Mathf.Abs(matrix4x.m00) * box.size.x + Mathf.Abs(matrix4x.m01) * box.size.y + Mathf.Abs(matrix4x.m02) * box.size.z);
	}

	internal void UpdatePose(double trafficAge, float vehicleGreenSeconds, float vehicleRedSeconds, bool instant)
	{
		bool flag = currentSpeed == speed;
		float num = ((routeLength > 0.001f) ? routeLength : (2f * halfLength));
		float num2 = (ignoreCrosswalkSignal ? ContinuousDistance(trafficAge, num) : SignalDistance(trafficAge, vehicleGreenSeconds, vehicleRedSeconds, num));
		brakePending = ((!instant && !ignoreCrosswalkSignal) & flag) && currentSpeed < speed;
		if (routeLength > 0.001f)
		{
			UpdateRoutePose(num2, instant);
			return;
		}
		Vector3 point = lane;
		float num3 = (ignoreCrosswalkSignal ? lane.x : stopX);
		point.x = Mathf.Repeat(num3 + (float)direction * num2 + halfLength, num) - halfLength;
		Vector3 vector = roadToWorld.MultiplyPoint3x4(point);
		Vector3 vector2 = (instant ? vector : body.position);
		bool flag2 = instant || Mathf.Abs(worldToRoad.MultiplyPoint3x4(vector2).x - point.x) > halfLength;
		MoveCar(vector, body.rotation, flag2, flag2 ? 0f : (vector - vector2).sqrMagnitude);
	}

	private float ContinuousDistance(double trafficAge, float pathLength)
	{
		double num = Math.Max(0.0, trafficAge - (double)delay);
		if (num < (double)ramp)
		{
			currentSpeed = speed * (float)(num / (double)ramp);
			return (float)(0.5 * (double)currentSpeed * num % (double)pathLength);
		}
		currentSpeed = ((num > 0.0) ? speed : 0f);
		return (float)((double)currentSpeed * (num - 0.5 * (double)ramp) % (double)pathLength);
	}

	private float SignalDistance(double trafficAge, float greenSeconds, float redSeconds, float pathLength)
	{
		currentSpeed = 0f;
		if (speed <= 0f)
		{
			return 0f;
		}
		double num = (double)greenSeconds + (double)redSeconds;
		if (lastSignalAge < 0.0 || trafficAge < lastSignalAge)
		{
			double num2 = (double)delay % num;
			signalLapStart = ((num2 < (double)greenSeconds) ? ((double)delay) : ((double)delay + num - num2));
			signalLapStartsStopped = true;
		}
		lastSignalAge = trafficAge;
		double num3 = (double)pathLength / (double)speed;
		double num4 = Math.Min(ramp, num3);
		while (trafficAge > signalLapStart)
		{
			double num5 = (signalLapStartsStopped ? num4 : 0.0);
			double num6 = signalLapStart + num3 + num5 * 0.5;
			double num7 = num6 % num;
			bool flag = num7 >= (double)greenSeconds;
			double num8 = (flag ? num4 : 0.0);
			double num9 = num6 + num8 * 0.5;
			if (trafficAge < num9)
			{
				double num10 = trafficAge - signalLapStart;
				if (num10 < num5)
				{
					currentSpeed = speed * (float)(num10 / num5);
					return (float)((double)currentSpeed * num10 * 0.5);
				}
				double num11 = num9 - trafficAge;
				if (num11 < num8)
				{
					currentSpeed = speed * (float)(num11 / num8);
					return (float)((double)pathLength - (double)currentSpeed * num11 * 0.5);
				}
				currentSpeed = speed;
				return (float)((double)speed * (num10 - num5 * 0.5));
			}
			signalLapStart = (flag ? Math.Max(num9, num6 + num - num7) : num9);
			signalLapStartsStopped = flag;
		}
		if (!signalLapStartsStopped && trafficAge == signalLapStart)
		{
			currentSpeed = speed;
		}
		return 0f;
	}

	private void UpdateRoutePose(float distance, bool instant)
	{
		MoveAlongRoute(Mathf.Repeat(routeStartDistance + distance, routeLength), instant);
	}

	internal void SetScheduledPose(float along, float velocity, bool instant, bool beginsBraking = false)
	{
		brakePending = !instant & beginsBraking;
		currentSpeed = velocity;
		if (along < 0f)
		{
			visibility = 0f;
			routeFade.SetOpacity(0f);
			characterContacts.Clear();
		}
		else
		{
			MoveAlongRoute(along, instant);
		}
	}

	internal void GetApproachDimensions(out float nose, out float length)
	{
		SampleRoute(routeStartDistance, out var _, out var forward);
		Quaternion rotation = Quaternion.LookRotation(forward, Vector3.up) * modelRotation;
		Vector3 vector = body.transform.rotation * Quaternion.Inverse(rotation) * forward;
		Transform transform = bumper.transform;
		float num = BumperExtent(vector);
		nose = num + Vector3.Dot(vector, transform.TransformPoint(bumper.center) - body.transform.position);
		length = 2f * num;
	}

	private void MoveAlongRoute(float along, bool instant)
	{
		if (routeFade != null)
		{
			float value = Mathf.Min(along, routeLength - along);
			float t = Mathf.InverseLerp(Mathf.Min(1f, fadeDistance * 0.2f), fadeDistance, value);
			visibility = Mathf.SmoothStep(0f, 1f, t);
			routeFade.SetOpacity(visibility);
		}
		SampleRoute(along, out var position, out travelForward);
		Quaternion rotation = Quaternion.LookRotation(travelForward, Vector3.up) * modelRotation;
		float num = (instant ? 0f : (position - body.position).sqrMagnitude);
		MoveCar(position, rotation, instant || num > 64f, num);
	}

	private void SampleRoute(float distance, out Vector3 position, out Vector3 forward)
	{
		int i = routeSegment;
		if (distance < routePoints[i - 1].distance)
		{
			i = 1;
		}
		for (; i < routePoints.Length - 1 && routePoints[i].distance <= distance; i++)
		{
		}
		routeSegment = i;
		ref CampusCarConfig.RoutePoint reference = ref routePoints[i - 1];
		ref CampusCarConfig.RoutePoint reference2 = ref routePoints[i];
		float t = Mathf.InverseLerp(reference.distance, reference2.distance, distance);
		position = Vector3.Lerp(reference.position, reference2.position, t) + routeTranslation;
		Vector3 heading = reference.heading;
		forward = (heading.Equals(reference2.heading) ? reference.heading : Vector3.Slerp(reference.heading, reference2.heading, t).normalized);
	}

	private void MoveCar(Vector3 target, Quaternion rotation, bool instant, float stepSquared)
	{
		if (instant)
		{
			enginePose = default;
			nextHornCheck = -1.0;
			characterContacts.Clear();
			body.position = target;
			body.rotation = rotation;
		}
		else if (stepSquared > 1E-07f)
		{
			if (currentSpeed > 0f && bumper.enabled)
			{
				CheckCharacterContacts(target, rotation);
			}
			body.MovePosition(target);
			body.MoveRotation(rotation);
		}
		if (currentSpeed <= 0f)
		{
			characterContacts.Clear();
		}
	}

	internal void StopTrafficAudio()
	{
		nextHornCheck = -1.0;
		brakePending = false;
		enginePose = default;
		engine.Stop();
		horn.Stop();
	}

	internal void UpdateTrafficAudio(in CampusCrosswalkComponent.RoadSpace crossing, double age, bool vehicleGreen)
	{
		if (!base.IsActive || body == null || !body.gameObject.activeInHierarchy || !bumper.enabled || visibility <= 0f)
		{
			StopTrafficAudio();
			return;
		}
		Vector3 velocity = travelForward * currentSpeed;
		Vector3 vector = bumper.transform.TransformPoint(bumper.center);
		float t = ((speed > 0f) ? Mathf.Clamp01(currentSpeed / speed) : 0f);
		float distanceSquared = StudioListener.DistanceSquaredToNearestListener(vector);
		bool updatePose = enginePose.Sample(Time.fixedTimeAsDouble, distanceSquared, vector, currentSpeed <= 0f);
		engine.Play(base.owner.UID, vector, velocity, visibility * Mathf.Lerp(0.28f, 1f, t), updatePose);
		if (brakePending)
		{
			brakePending = false;
			if (MonoSingletonT<AudioManager>.IsSingletonActive())
			{
				MonoSingletonT<AudioManager>.Instance.PlayOneShot(AudioEvents.sfx_ChagangCarBrake_sfx, vector);
			}
		}
		if (currentSpeed <= 0.1f)
		{
			nextHornCheck = -1.0;
			horn.Stop();
			return;
		}
		if (age >= nextHornCheck || age < nextHornCheck - 0.08 || hornGreen != vehicleGreen || hornApproaching || hornOccupied)
		{
			hornOccupied = PedestrianAhead(in crossing, vector, vehicleGreen, out hornApproaching);
			hornGreen = vehicleGreen;
			double num = (double)(base.owner.UID % 4) * 0.02;
			nextHornCheck = (Math.Floor((age - num) / 0.08) + 1.0) * 0.08 + num;
		}
		horn.Update(base.owner.UID, age, vector, velocity, visibility, hornApproaching || hornOccupied, hornOccupied, ignoreCrosswalkSignal | vehicleGreen);
	}

	private bool PedestrianAhead(in CampusCrosswalkComponent.RoadSpace crossing, Vector3 center, bool vehicleGreen, out bool approaching)
	{
		Vector3 normalized = Vector3.Cross(Vector3.up, travelForward).normalized;
		Transform transform = bumper.transform;
		Vector3 size = bumper.size;
		Vector3 x = transform.TransformVector(Vector3.right * size.x);
		Vector3 y = transform.TransformVector(Vector3.up * size.y);
		Vector3 z = transform.TransformVector(Vector3.forward * size.z);
		Vector3 vector = center + travelForward * ProjectExtent(travelForward, x, y, z);
		float num = ProjectExtent(normalized, x, y, z);
		float num2 = Mathf.Clamp(currentSpeed * 0.75f, 2f, 8.5f);
		approaching = false;
		Vector3 half = crossing.half;
		if (!ignoreCrosswalkSignal)
		{
			Vector3 vector2 = crossing.Local(vector);
			float f = Vector3.Dot(travelForward, crossing.right);
			float num3 = vector2.x * Mathf.Sign(f);
			float num4 = (0f - half.x - num3) * crossing.scaleX;
			bool flag = Mathf.Abs(f) > 0.1f && Mathf.Abs(vector2.z) <= half.z && num3 <= half.x && num4 <= num2 * Mathf.Abs(f);
			approaching = flag & vehicleGreen;
			if (flag && !vehicleGreen && num4 >= 0f)
			{
				num2 = Mathf.Min(num2, num4 / Mathf.Abs(f));
			}
		}
		List<(Unit, Vector3, float)> characters = candidates.GetCharacters();
		if (!approaching && Mathf.Abs(travelForward.y) < 0.001f && !candidates.Intersects(vector.x, vector.z, num2 + num + 0.05f))
		{
			return false;
		}
		foreach (var item in characters)
		{
			if (float.IsInfinity(item.Item3) || Mathf.Abs(item.Item2.y - vector.y) > 2.5f)
			{
				continue;
			}
			Vector3 lhs = item.Item2 - vector;
			float num5 = Vector3.Dot(lhs, travelForward);
			if (num5 <= 0f)
			{
				continue;
			}
			bool flag2 = false;
			if (approaching)
			{
				Vector3 vector3 = crossing.Local(item.Item2);
				flag2 = Mathf.Abs(vector3.x) <= half.x && Mathf.Abs(vector3.z) <= half.z;
			}
			float num6 = Mathf.Abs(Vector3.Dot(lhs, normalized));
			if (!flag2 && (num5 > num2 || num6 > num + item.Item3))
			{
				continue;
			}
			var (unit, _, _) = item;
			if (!CanHitCharacter(unit))
			{
				continue;
			}
			Transform transform2 = unit.transform;
			if (!(transform2 == null) && transform2.gameObject.activeInHierarchy && transform2.TryGetComponent<CapsuleCollider>(out var component) && component.enabled)
			{
				if (flag2)
				{
					return true;
				}
				Vector3 lossyScale = transform2.lossyScale;
				float num7 = component.radius * Mathf.Max(Mathf.Abs(lossyScale.x), Mathf.Abs(lossyScale.z));
				if (num6 <= num + num7)
				{
					return true;
				}
			}
		}
		return false;
	}

	private float BumperExtent(Vector3 axis)
	{
		Transform transform = bumper.transform;
		Vector3 size = bumper.size;
		return ProjectExtent(axis, transform.TransformVector(Vector3.right * size.x), transform.TransformVector(Vector3.up * size.y), transform.TransformVector(Vector3.forward * size.z));
	}

	private static float ProjectExtent(Vector3 axis, Vector3 x, Vector3 y, Vector3 z)
	{
		return 0.5f * (Mathf.Abs(Vector3.Dot(axis, x)) + Mathf.Abs(Vector3.Dot(axis, y)) + Mathf.Abs(Vector3.Dot(axis, z)));
	}

	private void CheckCharacterContacts(Vector3 target, Quaternion rotation)
	{
		Transform transform = bumper.transform;
		Quaternion quaternion = rotation * Quaternion.Inverse(body.transform.rotation);
		Vector3 vector = target + quaternion * (transform.position - body.transform.position);
		Quaternion bumperRotation = quaternion * transform.rotation;
		float num = CampusTrafficCandidates.Radius(transform, bumper.center, bumper.size.magnitude * 0.5f);
		List<(Unit, Vector3, float)> characters = candidates.GetCharacters();
		if (!candidates.Intersects(vector.x, vector.z, num))
		{
			if (characterContacts.Count != 0)
			{
				characterContacts.Clear();
			}
			return;
		}
		bool isServer = NetRuntime.IsServer;
		foreach (var item in characters)
		{
			if (item.Item1.isPlayer ? (!item.Item1.isLocalPlayer) : (!isServer))
			{
				continue;
			}
			float num2 = num + item.Item3;
			if (candidates.IsCurrent && (item.Item2 - vector).sqrMagnitude > num2 * num2)
			{
				if (characterContacts.Count != 0)
				{
					characterContacts.Remove(item.Item1.UID);
				}
			}
			else
			{
				CheckContact(item.Item1, vector, bumperRotation, quaternion);
			}
		}
	}

	private void CheckContact(Unit character, Vector3 bumperPosition, Quaternion bumperRotation, Quaternion turn)
	{
		if (character == null)
		{
			return;
		}
		Transform transform = character.transform;
		if (!CanHitCharacter(character) || transform == null || !transform.gameObject.activeInHierarchy || !transform.TryGetComponent<CapsuleCollider>(out var component) || !component.enabled || !Physics.ComputePenetration(bumper, bumperPosition, bumperRotation, component, transform.position, transform.rotation, out var _, out var _))
		{
			characterContacts.Remove(character.UID);
			return;
		}
		bool flag = characterContacts.TryGetValue(character.UID, out var value);
		if (value)
		{
			return;
		}
		if (!flag && MonoSingletonT<AudioManager>.IsSingletonActive())
		{
			Vector3 position = Physics.ClosestPoint(transform.TransformPoint(component.center), bumper, bumperPosition, bumperRotation);
			MonoSingletonT<AudioManager>.Instance.PlayOneShot(AudioEvents.sfx_ChagangCarHit_sfx, position, new PlaySoundRequest
			{
				AudioName = AudioEvents.sfx_ChagangCarHit_sfx,
				PlaySoundType = EPlaySoundType.OneShoot,
				Position = position,
				UserUID = base.owner.UID
			});
		}
		CampusTrafficHit message = new CampusTrafficHit
		{
			carUID = base.owner.UID,
			playerUID = character.UID,
			firstContact = !flag
		};
		if (message.firstContact)
		{
			if (NetRuntime.IsServer)
			{
				CampusCarriedItems.DropAll(character, this);
			}
			if (!character.IsStun)
			{
				ApplyStun(character);
			}
		}
		message.pushesAside = TryPushAside(character, component, bumperPosition, turn, out message.pushedPosition);
		characterContacts[character.UID] = message.pushesAside;
		if (message.firstContact || message.pushesAside)
		{
			if (NetRuntime.IsClientOnly)
			{
				MonoSingletonT<RoomManager>.Instance.SendToServer(message);
			}
			if (message.pushesAside)
			{
				character.ApplyPlayerRelocation(message.pushedPosition);
			}
			candidates.Invalidate();
			if (NetRuntime.IsServer)
			{
				MonoSingletonT<RoomManager>.Instance.BroadcastToAllExceptHost(message);
			}
		}
	}

	private bool TryPushAside(Unit character, CapsuleCollider capsule, Vector3 bumperPosition, Quaternion turn, out Vector3 position)
	{
		position = character.Position;
		if (character.GetData<RoleData>().NetData.MountingPointNet.MountingUID != 0L)
		{
			return false;
		}
		NavMeshAgent component = null;
		Vector3 point;
		Vector3 point2;
		float radius;
		if (character.isPlayer)
		{
			InputComponent component2 = character.GetComponent<InputComponent>();
			if (component2 == null || !component2.TryGetCapsuleWorld(out point, out point2, out radius, out var _))
			{
				return false;
			}
		}
		else
		{
			if (capsule.direction != 1 || !capsule.TryGetComponent<NavMeshAgent>(out component))
			{
				return false;
			}
			Vector3 lossyScale = capsule.transform.lossyScale;
			float num = capsule.radius * Mathf.Max(Mathf.Abs(lossyScale.x), Mathf.Abs(lossyScale.z));
			radius = Mathf.Max(0.01f, num - 0.01f);
			float num2 = Mathf.Max(0f, capsule.height * Mathf.Abs(lossyScale.y) * 0.5f - num);
			Vector3 vector = capsule.transform.TransformPoint(capsule.center);
			point = vector + capsule.transform.up * num2;
			point2 = vector - capsule.transform.up * num2;
		}
		if (!TryGetSideOffset(character.transform, point, point2, radius, bumperPosition, turn, component, out var offset))
		{
			return false;
		}
		position += offset;
		return true;
	}

	private bool TryGetSideOffset(Transform characterRoot, Vector3 top, Vector3 bottom, float radius, Vector3 bumperPosition, Quaternion turn, NavMeshAgent agent, out Vector3 offset)
	{
		Vector3 normalized = Vector3.Cross(Vector3.up, travelForward).normalized;
		Transform transform = bumper.transform;
		Vector3 vector = bumperPosition + turn * transform.TransformVector(bumper.center);
		Vector3 lhs = Quaternion.Inverse(turn) * normalized;
		float num = 0.5f * (Mathf.Abs(Vector3.Dot(lhs, transform.TransformVector(Vector3.right * bumper.size.x))) + Mathf.Abs(Vector3.Dot(lhs, transform.TransformVector(Vector3.up * bumper.size.y))) + Mathf.Abs(Vector3.Dot(lhs, transform.TransformVector(Vector3.forward * bumper.size.z))));
		float num2 = radius + 0.5f * Mathf.Abs(Vector3.Dot(normalized, top - bottom));
		float num3 = num + num2 + 0.25f;
		float num4 = Vector3.Dot(normalized, (top + bottom) * 0.5f - vector);
		float num5 = ((num4 < 0f) ? (-1f) : 1f);
		if (!TrySideLanding(characterRoot, top, bottom, radius, normalized * num5, num3 - num5 * num4, agent, out offset))
		{
			return TrySideLanding(characterRoot, top, bottom, radius, -normalized * num5, num3 + num5 * num4, agent, out offset);
		}
		return true;
	}

	private bool TrySideLanding(Transform root, Vector3 top, Vector3 bottom, float radius, Vector3 side, float distance, NavMeshAgent agent, out Vector3 offset)
	{
		offset = side * distance + Vector3.up * 0.18f;
		if (agent != null)
		{
			NavMeshQueryFilter filter = new NavMeshQueryFilter
			{
				agentTypeID = agent.agentTypeID,
				areaMask = agent.areaMask
			};
			if (!NavMesh.SamplePosition(root.position + offset, out var hit, 0.45f, filter))
			{
				return false;
			}
			offset = hit.position - root.position;
			if (Vector3.Dot(offset, side) < distance - 0.125f)
			{
				return false;
			}
		}
		return IsSidePathClear(root, top, bottom, radius, offset);
	}

	private bool IsSidePathClear(Transform playerRoot, Vector3 top, Vector3 bottom, float radius, Vector3 offset)
	{
		int num;
		while ((num = Physics.CapsuleCastNonAlloc(top, bottom, radius, offset.normalized, sideHits, offset.magnitude, -5, QueryTriggerInteraction.Ignore)) == sideHits.Length)
		{
			Array.Resize(ref sideHits, sideHits.Length * 2);
		}
		for (int i = 0; i < num; i++)
		{
			if (BlocksSidePush(sideHits[i].collider, playerRoot))
			{
				return false;
			}
		}
		while ((num = Physics.OverlapCapsuleNonAlloc(top + offset, bottom + offset, radius, sideOverlaps, -5, QueryTriggerInteraction.Ignore)) == sideOverlaps.Length)
		{
			Array.Resize(ref sideOverlaps, sideOverlaps.Length * 2);
		}
		bool result = true;
		for (int j = 0; j < num; j++)
		{
			if (BlocksSidePush(sideOverlaps[j], playerRoot))
			{
				result = false;
				break;
			}
		}
		Array.Clear(sideOverlaps, 0, num);
		return result;
	}

	private bool BlocksSidePush(Collider collider, Transform playerRoot)
	{
		if (!PlayerMovementProbe.Ignored(collider, playerRoot))
		{
			return !collider.transform.IsChildOf(body.transform);
		}
		return false;
	}

	private static bool CanHitCharacter(Unit character)
	{
		if (character != null && character.isActived && !character.IsDead)
		{
			if (!character.isPlayer)
			{
				if (character.UnitSubType == EUnitSubType.Student_NPC)
				{
					return character.GetData<RoleData>().NetData.MountingPointNet.MountingUID == 0;
				}
				return false;
			}
			if (!character.IsStudent)
			{
				return character.IsTeacher;
			}
			return true;
		}
		return false;
	}

	internal bool TryPushLooseSpeaker(Unit speaker, BoxCollider box, Bounds bounds)
	{
		if (currentSpeed <= 0f || bumper == null || !bumper.enabled || !bumper.bounds.Intersects(bounds))
		{
			return false;
		}
		Transform transform = bumper.transform;
		Quaternion quaternion = body.rotation * Quaternion.Inverse(body.transform.rotation);
		Vector3 positionA = bumper.bounds.center - quaternion * transform.TransformVector(bumper.center);
		Rigidbody attachedRigidbody = box.attachedRigidbody;
		if (attachedRigidbody == null || !Physics.ComputePenetration(bumper, positionA, quaternion * transform.rotation, box, attachedRigidbody.position, attachedRigidbody.rotation, out var _, out var _))
		{
			return false;
		}
		return PlaceSpeaker(speaker, attachedRigidbody.position, attachedRigidbody.rotation.eulerAngles.y, dropping: false);
	}

	private bool TrySpeakerLanding(Vector3 origin, BoxCollider box, out Vector3 landing)
	{
		landing = origin;
		if (bumper == null || !bumper.enabled || body == null || box == null)
		{
			return false;
		}
		Vector3 normalized = Vector3.Cross(Vector3.up, travelForward).normalized;
		if (normalized.sqrMagnitude < 0.5f)
		{
			return false;
		}
		Bounds bounds = bumper.bounds;
		Vector3 center = bounds.center;
		Quaternion quaternion = body.transform.rotation * Quaternion.Inverse(body.rotation);
		Vector3 vector = box.size * 0.5f;
		float num = Mathf.Sqrt(vector.x * vector.x + vector.z * vector.z);
		float num2 = BumperExtent(quaternion * normalized) + num + 0.25f;
		float num3 = Vector3.Dot(origin - center, normalized);
		if (Mathf.Abs(num3) >= num2 || Mathf.Abs(Vector3.Dot(origin - center, travelForward)) > BumperExtent(quaternion * travelForward) + 1f)
		{
			return false;
		}
		PhysicsScene physicsScene = bumper.gameObject.scene.GetPhysicsScene();
		float num4 = ((num3 < 0f) ? (-1f) : 1f);
		int num5 = 0;
		while (num5 < 2)
		{
			Vector3 vector2 = normalized * (num4 * num2 - num3);
			Vector3 origin2 = origin + vector2;
			origin2.y = bounds.min.y + 1f;
			if (physicsScene.Raycast(origin2, Vector3.down, out var hitInfo, 2f, SpeakerFloorMask, QueryTriggerInteraction.Ignore) && !(hitInfo.normal.y < 0.9f))
			{
				Vector3 vector3 = hitInfo.point + Vector3.up * (vector.y + 0.04f);
				Vector3 halfExtents = new Vector3(num, vector.y, num);
				int num6 = physicsScene.OverlapBox(vector3, halfExtents, sideOverlaps, Quaternion.identity, SpeakerBlockers, QueryTriggerInteraction.Ignore);
				if (num6 != 0)
				{
					Array.Clear(sideOverlaps, 0, num6);
				}
				else
				{
					int num7 = physicsScene.BoxCast(vector3 - vector2, halfExtents, vector2.normalized, sideHits, Quaternion.identity, vector2.magnitude, SpeakerBlockers, QueryTriggerInteraction.Ignore);
					bool flag = num7 < sideHits.Length;
					for (int i = 0; i < num7; i++)
					{
						if (sideHits[i].collider != bumper)
						{
							flag = false;
						}
					}
					if (flag)
					{
						landing = vector3 - box.center;
						return true;
					}
				}
			}
			num5++;
			num4 = 0f - num4;
		}
		return false;
	}

	private bool PlaceSpeaker(Unit speaker, Vector3 origin, float yaw, bool dropping)
	{
		BoxCollider box = ((speaker.transform != null) ? speaker.transform.GetComponent<BoxCollider>() : null);
		if (!TrySpeakerLanding(origin, box, out var landing) && !dropping)
		{
			return false;
		}
		speaker.SetMountingPoint(new MountingPointDataNet
		{
			HaveValue = true,
			IsInteraction = true,
			isSync = true,
			ServerSimulatedDrop = true,
			IgnoreCampusTraffic = true,
			LayerName = "Interaction",
			UseLocalPose = true,
			LocalPosition = landing,
			LocalRotation = new Vector3(0f, yaw, 0f),
			LocalScale = Vector3.one
		});
		Rigidbody rigidbody = speaker.GetComponent<ForceComponent>()?.rigidBody;
		if (rigidbody != null && !rigidbody.isKinematic)
		{
			rigidbody.position = landing;
			rigidbody.rotation = Quaternion.Euler(0f, yaw, 0f);
			Vector3 velocity = (rigidbody.angularVelocity = Vector3.zero);
			rigidbody.velocity = velocity;
		}
		return true;
	}

	internal void DropSpeaker(Unit speaker, Unit carrier)
	{
		PlaceSpeaker(speaker, carrier.Position + Vector3.up * 0.4f, carrier.Rotation.y, dropping: true);
	}

	internal static void OnPlayerHit(NetworkConnectionToClient connection, CampusTrafficHit hit)
	{
		if (connection == null || !NetRuntime.IsServer || MonoSingletonT<RoomManager>.Instance.CurrentRoom == null)
		{
			return;
		}
		CampusCarComponent campusCarComponent = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(hit.carUID)?.GetComponent<CampusCarComponent>();
		if (campusCarComponent == null || !campusCarComponent.IsActive || (!hit.firstContact && !hit.pushesAside) || (hit.pushesAside && !SphereSweep.IsFinite(hit.pushedPosition)))
		{
			return;
		}
		hit.playerUID = MonoSingletonT<RoomManager>.Instance.GetPlayerUIDByConnection(connection);
		Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(hit.playerUID);
		if (unitByUID != null && unitByUID.isPlayer && !unitByUID.isLocalPlayer && CanHitCharacter(unitByUID))
		{
			if (hit.firstContact)
			{
				CampusCarriedItems.DropAll(unitByUID, campusCarComponent);
			}
			ApplyHit(unitByUID, hit);
			campusCarComponent.candidates?.Invalidate();
			MonoSingletonT<RoomManager>.Instance.BroadcastToAllExcept(hit, connection, includeHost: false);
		}
	}

	internal static void ReceiveHit(CampusTrafficHit hit)
	{
		Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(hit.playerUID);
		if (CanHitCharacter(unitByUID) && !unitByUID.isLocalPlayer)
		{
			ApplyHit(unitByUID, hit);
		}
	}

	private static void ApplyHit(Unit character, CampusTrafficHit hit)
	{
		if (hit.firstContact && !character.IsStun)
		{
			ApplyStun(character);
		}
		if (hit.pushesAside)
		{
			character.ApplyPlayerRelocation(hit.pushedPosition);
		}
	}

	private static void ApplyStun(Unit character)
	{
		if (character.IsTeacher)
		{
			character.GetComponent<TeacherStunComponent>()?.GetTrafficStun();
		}
		else
		{
			character.GetComponent<StudentStunComponent>()?.GetTrafficStun();
		}
	}
}
