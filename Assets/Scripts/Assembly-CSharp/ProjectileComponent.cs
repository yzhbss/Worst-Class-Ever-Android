using System;
using UnityEngine;

public class ProjectileComponent : UnitComponent, ITriggerComponent
{
	public UnitDataNet netData;

	protected bool isShooting;

	private ProjectileTrailVfx trailVfx;

	private int flightVersion;

	private FxInstance fxIns;

	public TriggerObject triggerObject;

	private bool _isActived;

	private bool _impactReported;

	private RaycastHit[] hitBuffer = new RaycastHit[16];

	private Collider[] overlapBuffer = new Collider[16];

	private bool previousReceivePhysicsCallbacks;

	private static readonly int HitBoxLayer = LayerMask.NameToLayer("HitBox");

	private bool IsLocalThrower
	{
		get
		{
			if (base.owner.isLocal)
			{
				return netData.CreaterUID == MonoSingletonT<UnitManager>.Instance.localPlayerUID;
			}
			return false;
		}
	}

	public void TrackChalkAchievement(ulong teacherUID)
	{
		MonoSingletonT<SteamAchievementManager>.Instance.RecordLocalChalkThrown(teacherUID, base.owner.UID, MonoSingletonT<ClassroomManager>.Instance.curState == EClassroomState.Classing);
	}

	public void StartShooting()
	{
	}

	public override void OnBindObj(ObjectModel obj)
	{
		base.OnBindObj(obj);
		RestoreTriggerCallbacks();
		isShooting = true;
		base.owner.transform.forward = netData.ShootForward;
		trailVfx = obj.GetComponentInChildren<ProjectileTrailVfx>(includeInactive: true);
		trailVfx?.ClearForTeleport();
		trailVfx?.SetTrailPlaying(playing: true);
		Transform part = obj.GetPart(EUnitPartType.Part1);
		if ((bool)part)
		{
			triggerObject = part.GetComponent<TriggerObject>();
			if (triggerObject != null)
			{
				previousReceivePhysicsCallbacks = triggerObject.ReceivePhysicsCallbacks;
				triggerObject.ReceivePhysicsCallbacks = false;
			}
		}
		base.owner.GetComponent<SyncTransformComponet>()?.SetBlockSyncEnt(isStop: true);
	}

	public override void OnActive()
	{
		base.OnActive();
		netData = base.owner.GetData<RoleData>().NetData;
		MsgCenter.Register<ulong, bool>(2017, OnPlayerUnitRemoved);
		if (!base.owner.isLocal && !MonoSingletonT<NetManager>.Instance.IsHost())
		{
			return;
		}
		int version = ++flightVersion;
		MonoSingletonT<TimeManager>.Instance.DelayCall(ConfigManager.GameSetting.ProjectileChalkMaxFlightDuration, (object arg) =>
		{
			if (version == flightVersion && base.owner != null && !base.owner.IsDead && !base.owner.backNextFrame)
			{
				if (MonoSingletonT<NetManager>.Instance.IsHost())
				{
					MonoSingletonT<RoomManager>.Instance.GetUnitMessageHandler().OnUnitDestroyMessageRequest(null, new UnitDestroyMessageRequest_C2S
					{
						unitUID = base.owner.UID,
						nextFrameBack = true
					});
				}
				else
				{
					base.owner.BackNextFrame();
				}
			}
		});
	}

	public override void OnPassive()
	{
		MsgCenter.UnRegister(2017, this);
		base.OnPassive();
		isShooting = false;
		RestoreTriggerCallbacks();
		Array.Clear(hitBuffer, 0, hitBuffer.Length);
		Array.Clear(overlapBuffer, 0, overlapBuffer.Length);
		flightVersion++;
		trailVfx?.SetTrailPlaying(playing: false);
		trailVfx = null;
		_isActived = false;
		_impactReported = false;
		netData = default;
	}

	private void OnPlayerUnitRemoved(ulong playerUID, bool isStudentPlayer)
	{
		if (netData.CreaterUID == playerUID)
		{
			base.owner.BackNextFrame();
		}
	}

	public override void OnDisBindObj(ObjectModel obj)
	{
		RestoreTriggerCallbacks();
		base.OnDisBindObj(obj);
	}

	public void ClearTrailForTeleport()
	{
		trailVfx?.ClearForTeleport();
	}

	public override void OnFixedUpdate(float iDt)
	{
		if (!isShooting || _isActived)
		{
			return;
		}
		base.OnFixedUpdate(iDt);
		float num = Math.Max(1f, netData.ShootSpeed);
		Vector3 vector5 = netData.ShootForward * num * iDt;
		Vector3 position = base.owner.Position;
		LocomotionComponent component = base.owner.GetComponent<LocomotionComponent>();
		if (IsLocalThrower)
		{
			float magnitude = vector5.magnitude;
			if (magnitude <= 0f)
			{
				return;
			}
			Vector3 normalized = vector5.normalized;
			Collider collider = FindProjectileContact(position, normalized, magnitude, out var nearestDistance);
			if (collider != null)
			{
				component?.SetPosition(position + normalized * nearestDistance);
				DroneComponent drone = DroneCombat.GetDrone(collider);
				if (drone != null)
				{
					ReportChalkImpact(drone.owner.UID, hitStudent: false);
					return;
				}
				triggerObject?.OnNextFrameEnter(collider);
				if (base.owner.backNextFrame && !_impactReported)
				{
					base.owner.SyncBack(isNextFrame: true);
				}
				return;
			}
		}
		component?.SetPosition(position + vector5);
	}

	private Collider FindProjectileContact(Vector3 origin, Vector3 direction, float distance, out float nearestDistance)
	{
		Collider collider = SweepChalk(origin, 0f, direction, distance, ConstantDefine.ChalkColliderMask, studentsOnly: false, out nearestDistance);
		if (collider != null && nearestDistance == 0f)
		{
			return collider;
		}
		float distance2 = ((collider != null) ? nearestDistance : distance);
		Collider collider2 = SweepChalk(origin, ConfigManager.GameSetting.ProjectileChalkCollisionRadius, direction, distance2, 1 << HitBoxLayer, studentsOnly: true, out var nearestDistance2);
		if (collider2 != null && (collider == null || nearestDistance2 < nearestDistance))
		{
			nearestDistance = nearestDistance2;
			return collider2;
		}
		return collider;
	}

	private Collider SweepChalk(Vector3 origin, float radius, Vector3 direction, float distance, int mask, bool studentsOnly, out float nearestDistance)
	{
		Collider collider = null;
		nearestDistance = float.MaxValue;
		int num;
		while (true)
		{
			num = Physics.OverlapSphereNonAlloc(origin, radius, overlapBuffer, mask, QueryTriggerInteraction.Collide);
			if (num < overlapBuffer.Length)
			{
				break;
			}
			Array.Resize(ref overlapBuffer, overlapBuffer.Length * 2);
		}
		for (int i = 0; i < num; i++)
		{
			if (AcceptsChalkContact(overlapBuffer[i], studentsOnly))
			{
				collider = overlapBuffer[i];
				nearestDistance = 0f;
				break;
			}
		}
		Array.Clear(overlapBuffer, 0, num);
		if (collider != null || distance <= 0f)
		{
			return collider;
		}
		int num2;
		while (true)
		{
			num2 = (studentsOnly ? Physics.SphereCastNonAlloc(origin, radius, direction, hitBuffer, distance, mask, QueryTriggerInteraction.Collide) : Physics.RaycastNonAlloc(origin, direction, hitBuffer, distance, mask, QueryTriggerInteraction.Collide));
			if (num2 < hitBuffer.Length)
			{
				break;
			}
			Array.Resize(ref hitBuffer, hitBuffer.Length * 2);
		}
		for (int j = 0; j < num2; j++)
		{
			RaycastHit raycastHit = hitBuffer[j];
			if (raycastHit.distance < nearestDistance && AcceptsChalkContact(raycastHit.collider, studentsOnly))
			{
				collider = raycastHit.collider;
				nearestDistance = raycastHit.distance;
			}
		}
		Array.Clear(hitBuffer, 0, num2);
		return collider;
	}

	private bool AcceptsChalkContact(Collider other, bool studentsOnly)
	{
		if (other == null)
		{
			return false;
		}
		DroneComponent drone = DroneCombat.GetDrone(other);
		if (drone != null)
		{
			if (!studentsOnly)
			{
				return drone.PilotUID != netData.CreaterUID;
			}
			return false;
		}
		ObjectModel componentInParent = other.GetComponentInParent<ObjectModel>();
		Unit unit = ((componentInParent != null) ? MonoSingletonT<UnitManager>.Instance.GetUnitByUID(componentInParent.UID) : null);
		if (unit != null)
		{
			if (unit.UID == base.owner.UID || unit.UID == netData.CreaterUID || unit.IsTeacher)
			{
				return false;
			}
			if (unit.IsStudent)
			{
				if (studentsOnly)
				{
					return other.gameObject.layer == HitBoxLayer;
				}
				return false;
			}
			if (unit.UnitSubType == EUnitSubType.Broom)
			{
				MountingPointDataNet mountingPointNet = unit.GetData<RoleData>().NetData.MountingPointNet;
				if (mountingPointNet.HaveValue && mountingPointNet.MountingPoint == EUnitPartType.StudentSnake)
				{
					Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(mountingPointNet.MountingUID);
					if (unitByUID != null && unitByUID.IsStudent)
					{
						return false;
					}
				}
			}
		}
		if (!studentsOnly)
		{
			return !other.isTrigger;
		}
		return false;
	}

	private void RestoreTriggerCallbacks()
	{
		if (triggerObject != null)
		{
			triggerObject.ReceivePhysicsCallbacks = previousReceivePhysicsCallbacks;
			triggerObject = null;
		}
	}

	public virtual void OnTriggerEnter(Unit otherUnit, Collider other)
	{
		if (otherUnit != null && !otherUnit.IsTeacher)
		{
			bool isStudent = otherUnit.IsStudent;
			ReportChalkImpact(isStudent ? otherUnit.UID : 0, isStudent);
		}
	}

	private void ReportChalkImpact(ulong targetUID, bool hitStudent)
	{
		if (IsLocalThrower && !_isActived && !base.owner.backNextFrame)
		{
			_isActived = true;
			_impactReported = true;
			ChalkHitRequest_C2S chalkHitRequest_C2S = new ChalkHitRequest_C2S
			{
				StunType = EStunType.Chalk,
				TeacherUID = netData.CreaterUID,
				ChalkUID = base.owner.UID,
				UnitUID = targetUID,
				Position = base.owner.Position
			};
			if (MonoSingletonT<NetManager>.Instance.IsHost())
			{
				MonoSingletonT<RoomManager>.Instance.GetUnitMessageHandler().OnChalkHitRequest(null, chalkHitRequest_C2S);
				return;
			}
			MonoSingletonT<RoomManager>.Instance.SendToServer(chalkHitRequest_C2S);
			MonoSingletonT<RoomManager>.Instance.GetUnitMessageHandler().PlayPredictedChalkImpact(chalkHitRequest_C2S.ChalkUID, chalkHitRequest_C2S.Position, hitStudent);
			base.owner.BackNextFrame();
		}
	}

	public void OnTriggerExit(Unit otherUnit, Collider other)
	{
	}

	public void OnTriggerStay(Unit otherUnit, Collider other)
	{
	}

	public void OnTriggerEnter(Collider other)
	{
		ReportChalkImpact(0uL, hitStudent: false);
	}

	public void OnTriggerExit(Collider other)
	{
	}

	public void OnTriggerStay(Collider other)
	{
	}

	public virtual void DealCollision(Collider other)
	{
	}
}
