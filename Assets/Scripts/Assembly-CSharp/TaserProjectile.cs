using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public sealed class TaserProjectile : MonoBehaviour
{
	private static readonly Dictionary<ulong, TaserProjectile> active = new Dictionary<ulong, TaserProjectile>();

	private readonly TaserBallistics ballistics = new TaserBallistics();

	private TaserFired_S2C shot;

	private LineRenderer trail;

	private float travelled;

	private float age;

	private bool ended;

	private bool locallyOwned;

	private EClassroomState classroomState;

	private int floor;

	public static void ApplyFire(TaserFired_S2C message)
	{
		Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(message.itemUID);
		if (!message.accepted)
		{
			unitByUID?.GetComponent<TaserComponent>()?.RejectFire();
			if (active.TryGetValue(message.itemUID, out var value))
			{
				value.ended = true;
				active.Remove(message.itemUID);
				Object.Destroy(value.gameObject);
			}
		}
		else
		{
			unitByUID?.GetComponent<TaserComponent>()?.MarkSpent();
			if (unitByUID?.model != null)
			{
				unitByUID.model.gameObject.SetActive(value: false);
			}
			PlayFire(message);
		}
	}

	internal static void PlayFire(TaserFired_S2C message)
	{
		if (active.ContainsKey(message.itemUID))
		{
			return;
		}
		GameObject gameObject = new GameObject("TaserProjectile");
		TaserProjectile taserProjectile = gameObject.AddComponent<TaserProjectile>();
		taserProjectile.shot = message;
		taserProjectile.locallyOwned = message.userUID == MonoSingletonT<UnitManager>.Instance.localPlayerUID;
		taserProjectile.classroomState = MonoSingletonT<ClassroomManager>.Instance.curState;
		taserProjectile.floor = MonoSingletonT<ClassroomManager>.Instance.currentFloor;
		gameObject.transform.position = message.origin;
		gameObject.transform.rotation = Quaternion.LookRotation(message.direction);
		GameObject projectilePrefab = ConfigManager.TaserSetting.projectilePrefab;
		if (projectilePrefab != null)
		{
			GameObject gameObject2 = Object.Instantiate(projectilePrefab, gameObject.transform);
			gameObject2.transform.localPosition = Vector3.zero;
			gameObject2.transform.localRotation = Quaternion.identity;
			Collider[] componentsInChildren = gameObject2.GetComponentsInChildren<Collider>(includeInactive: true);
			for (int i = 0; i < componentsInChildren.Length; i++)
			{
				componentsInChildren[i].enabled = false;
			}
			Rigidbody[] componentsInChildren2 = gameObject2.GetComponentsInChildren<Rigidbody>(includeInactive: true);
			foreach (Rigidbody obj in componentsInChildren2)
			{
				obj.isKinematic = true;
				obj.detectCollisions = false;
			}
			gameObject2.GetComponentInChildren<ProjectileTrailVfx>(includeInactive: true)?.SetTrailPlaying(playing: true);
		}
		else
		{
			taserProjectile.trail = CreateLine(gameObject, 0.018f, 2);
		}
		taserProjectile.DrawTrail();
		active.Add(message.itemUID, taserProjectile);
		if (taserProjectile.locallyOwned)
		{
			ConfigManager.CombatFeedbackSetting.lightThrow.Play();
		}
		MonoSingletonT<AudioManager>.Instance.PlayOneShot(ConfigManager.TaserSetting.launchSound, message.origin);
	}

	private bool Accepts(Collider collider)
	{
		return TaserBallistics.Accepts(collider, shot.userUID, shot.itemUID);
	}

	private void FixedUpdate()
	{
		if (ended || !locallyOwned || WorldChanged())
		{
			return;
		}
		float num = Mathf.Max(0f, Mathf.Min(shot.range - travelled, shot.speed * Time.fixedDeltaTime));
		Vector3 delta = shot.direction * num;
		if (ballistics.TryHit(base.transform.position, delta, shot.radius, TaserBallistics.CollisionMask, Accepts, out var collider, out var position, out var normal))
		{
			base.transform.position = position;
			Finish(collider, position - normal * shot.radius);
			return;
		}
		MoveForward(num);
		if (travelled >= shot.range)
		{
			Finish(null, base.transform.position);
		}
	}

	private void Update()
	{
		if (ended)
		{
			return;
		}
		age += Time.deltaTime;
		if (WorldChanged() || !NetRuntime.IsConnected || age > shot.range / shot.speed + 3f)
		{
			ended = true;
			Object.Destroy(base.gameObject);
			return;
		}
		if (!locallyOwned)
		{
			MoveForward(Mathf.Max(0f, Mathf.Min(shot.range - travelled, shot.speed * Time.deltaTime)));
		}
		DrawTrail();
	}

	private bool WorldChanged()
	{
		if (MonoSingletonT<ClassroomManager>.Instance.curState == classroomState)
		{
			return MonoSingletonT<ClassroomManager>.Instance.currentFloor != floor;
		}
		return true;
	}

	private void MoveForward(float step)
	{
		base.transform.position += shot.direction * step;
		travelled += step;
	}

	private void Finish(Collider collision, Vector3 position)
	{
		if (!ended)
		{
			ended = true;
			DroneComponent drone = DroneCombat.GetDrone(collision);
			TaserImpact_C2S taserImpact_C2S = new TaserImpact_C2S
			{
				itemUID = shot.itemUID,
				targetUID = (TaserBallistics.GetUnit(collision)?.UID ?? 0),
				dronePilotUID = (drone?.PilotUID ?? 0),
				droneToken = (drone?.State.token ?? 0),
				position = position,
				collided = (collision != null)
			};
			Object.Destroy(base.gameObject);
			if (NetRuntime.IsServer)
			{
				MonoSingletonT<RoomManager>.Instance.GetUnitMessageHandler().OnTaserImpact(null, taserImpact_C2S);
			}
			else
			{
				MonoSingletonT<RoomManager>.Instance.SendToServer(taserImpact_C2S);
			}
		}
	}

	internal static bool TryStun(Unit target, float duration)
	{
		if (target == null || !target.isActived || target.IsDead)
		{
			return false;
		}
		if (target.IsTeacher)
		{
			return target.GetComponent<TeacherStunComponent>()?.TryGetProjectileStun(duration) ?? false;
		}
		if (target.IsStudent)
		{
			return target.GetComponent<StudentStunComponent>()?.TryGetProjectileStun(duration) ?? false;
		}
		return false;
	}

	public static void ApplyHit(TaserHit_S2C message)
	{
		if (active.TryGetValue(message.itemUID, out var value))
		{
			value.ended = true;
			Object.Destroy(value.gameObject);
		}
		Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(message.targetUID);
		if (message.stunDuration > 0f && message.userUID == MonoSingletonT<UnitManager>.Instance.localPlayerUID)
		{
			ConfigManager.CombatFeedbackSetting.lightHit.Play();
		}
		if (message.stunDuration > 0f && !NetRuntime.IsServer)
		{
			TryStun(unitByUID, message.stunDuration);
		}
		if (message.collided)
		{
			TaserSettings taserSetting = ConfigManager.TaserSetting;
			int num = ((unitByUID != null && (unitByUID.IsTeacher || unitByUID.IsStudent)) ? taserSetting.characterHitEffectID : taserSetting.environmentHitEffectID);
			if (num > 0)
			{
				SingletonT<FxManager>.Instance.SpawnFx(num, message.position, Vector3.zero, 0uL);
			}
			MonoSingletonT<AudioManager>.Instance.PlayOneShot(taserSetting.hitSound, message.position);
		}
	}

	private void DrawTrail()
	{
		if (!(trail == null))
		{
			trail.SetPosition(0, base.transform.position);
			trail.SetPosition(1, base.transform.position - shot.direction * Mathf.Min(0.3f, travelled + 0.03f));
		}
	}

	private static LineRenderer CreateLine(GameObject root, float width, int points)
	{
		LineRenderer lineRenderer = root.AddComponent<LineRenderer>();
		lineRenderer.sharedMaterial = ConfigManager.TaserSetting.trailMaterial;
		lineRenderer.useWorldSpace = true;
		lineRenderer.positionCount = points;
		float startWidth = (lineRenderer.endWidth = width);
		lineRenderer.startWidth = startWidth;
		Color startColor = (lineRenderer.endColor = ConfigManager.TaserSetting.trailColor);
		lineRenderer.startColor = startColor;
		lineRenderer.numCapVertices = 2;
		lineRenderer.shadowCastingMode = ShadowCastingMode.Off;
		lineRenderer.receiveShadows = false;
		return lineRenderer;
	}

	private void OnDestroy()
	{
		if (active.TryGetValue(shot.itemUID, out var value) && value == this)
		{
			active.Remove(shot.itemUID);
		}
	}

	public static void ClearAll()
	{
		foreach (TaserProjectile value in active.Values)
		{
			if (value != null)
			{
				value.ended = true;
				Object.Destroy(value.gameObject);
			}
		}
		active.Clear();
	}
}
