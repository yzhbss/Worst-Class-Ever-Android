using System;
using System.Collections.Generic;
using UnityEngine;

public sealed class TeacherSlashProjectile : MonoBehaviour
{
	private struct Contact
	{
		public Collider collider;

		public Unit student;

		public float distance;

		public bool blocks;

		public bool environment;
	}

	private static readonly Dictionary<(ulong, uint), TeacherSlashProjectile> active = new Dictionary<(ulong, uint), TeacherSlashProjectile>();

	private static readonly Dictionary<ulong, uint> latestSequence = new Dictionary<ulong, uint>();

	private static uint localSequence;

	private readonly HashSet<ulong> hitStudents = new HashSet<ulong>();

	private readonly HashSet<ulong> hitDrones = new HashSet<ulong>();

	private readonly List<Contact> contacts = new List<Contact>();

	private RaycastHit[] casts = new RaycastHit[16];

	private Collider[] overlaps = new Collider[16];

	private TeacherSlashFired_S2C shot;

	private Quaternion basis;

	private Transform visual;

	private Renderer[] renderers;

	private Color[] baseColors;

	private MaterialPropertyBlock propertyBlock;

	private LineRenderer leadingEdge;

	private AnimationCurve prefabBladeWidthCurve;

	private Vector3[] edgePoints;

	private float appliedArcDepth = -1f;

	private float travelled;

	private float age;

	private float fadeAge;

	private float fadeStartAlpha;

	private bool impactApplied;

	private float appearDuration;

	private float fadeDuration;

	private float environmentRadius = 0.1f;

	private BoxCollider eraserHitBox;

	private ProjectileFlightQuery eraserStudentQuery;

	private ProjectileFlightQuery eraserEnvironmentQuery;

	private bool ended;

	private bool locallyOwned;

	private EClassroomState classroomState;

	private int floor;

	private const float VerticalVisualReferenceScale = 1.25f;

	private const float VerticalVisualReferenceDepth = 1.3f;

	private const float VerticalBladeReferenceWidthScale = 1.5f;

	private static readonly int HitBoxLayer = LayerMask.NameToLayer("HitBox");

	private static readonly int SelfHitBoxLayer = LayerMask.NameToLayer("HitBox_Self");

	private static readonly int EnvironmentMask = LayerMask.GetMask("Wall", "Door");

	private static readonly int StudentHitBoxMask = LayerMask.GetMask("HitBox", "HitBox_Self");

	private static readonly int EraserEnvironmentMask = (int)ConstantDefine.ChalkColliderMask & ~StudentHitBoxMask;

	private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

	private static readonly int Reveal = Shader.PropertyToID("_Reveal");

	private static readonly int Dissolve = Shader.PropertyToID("_Dissolve");

	private static readonly int ArcDepth = Shader.PropertyToID("_ArcDepth");

	private static readonly int TrailLength = Shader.PropertyToID("_TrailLength");

	private static readonly int CoreWidth = Shader.PropertyToID("_CoreWidth");

	private static readonly int SoftWidth = Shader.PropertyToID("_SoftWidth");

	private static readonly int TipRetention = Shader.PropertyToID("_TipRetention");

	private static readonly int VerticalBlade = Shader.PropertyToID("_VerticalBlade");

	private static readonly int IntersectionFade = Shader.PropertyToID("_IntersectionFade");

	private static readonly int CenterRetention = Shader.PropertyToID("_CenterRetention");

	private static readonly int SideLengthFalloff = Shader.PropertyToID("_SideLengthFalloff");

	private static readonly int TailFalloff = Shader.PropertyToID("_TailFalloff");

	private static readonly int DistortionStrength = Shader.PropertyToID("_DistortionStrength");

	private static readonly int DistortionScale = Shader.PropertyToID("_DistortionScale");

	private static readonly int DistortionSpeed = Shader.PropertyToID("_DistortionSpeed");

	private float FlightAlpha
	{
		get
		{
			if (!(appearDuration <= 0f))
			{
				return Mathf.Clamp01(age / appearDuration);
			}
			return 1f;
		}
	}

	public static uint NextSequence()
	{
		return ++localSequence;
	}

	public static Vector3 Aim(Vector3 forward, Vector3 fallback, bool vertical, float maxPitch)
	{
		Vector3 vector5 = Vector3.ProjectOnPlane(forward, Vector3.up);
		if (vector5.sqrMagnitude < 0.0001f)
		{
			vector5 = Vector3.ProjectOnPlane(fallback, Vector3.up);
		}
		if (vector5.sqrMagnitude < 0.0001f)
		{
			vector5 = Vector3.forward;
		}
		vector5.Normalize();
		if (vertical)
		{
			return vector5;
		}
		float value = Mathf.Atan2(forward.y, Vector3.ProjectOnPlane(forward, Vector3.up).magnitude) * 57.29578f;
		value = Mathf.Clamp(value, 0f - Mathf.Clamp(maxPitch, 0f, 89f), Mathf.Clamp(maxPitch, 0f, 89f)) * (MathF.PI / 180f);
		return vector5 * Mathf.Cos(value) + Vector3.up * Mathf.Sin(value);
	}

	public static void ApplyFire(TeacherSlashFired_S2C message)
	{
		(ulong, uint) key = (message.teacherUID, message.sequence);
		if (active.ContainsKey(key) || (latestSequence.TryGetValue(message.teacherUID, out var value) && message.sequence <= value))
		{
			return;
		}
		latestSequence[message.teacherUID] = message.sequence;
		GameObject gameObject = new GameObject(message.eraser ? "Blackboard Eraser Projectile" : (message.vertical ? "Super Vertical Slash Projectile" : "Horizontal Slash Projectile"));
		TeacherSlashProjectile teacherSlashProjectile = gameObject.AddComponent<TeacherSlashProjectile>();
		teacherSlashProjectile.shot = message;
		teacherSlashProjectile.locallyOwned = message.teacherUID == MonoSingletonT<UnitManager>.Instance.localPlayerUID;
		teacherSlashProjectile.basis = Quaternion.LookRotation(message.direction, Vector3.up);
		gameObject.transform.SetPositionAndRotation(message.origin, teacherSlashProjectile.basis);
		teacherSlashProjectile.classroomState = MonoSingletonT<ClassroomManager>.Instance.curState;
		teacherSlashProjectile.floor = MonoSingletonT<ClassroomManager>.Instance.currentFloor;
		WeaponEffectSetting weaponEffectSetting = ConfigManager.WeaponEffectSetting;
		teacherSlashProjectile.appearDuration = Mathf.Max(0f, weaponEffectSetting.appearDuration);
		teacherSlashProjectile.fadeDuration = Mathf.Max(0.01f, weaponEffectSetting.fadeDuration);
		if (message.eraser && weaponEffectSetting.eraserProjectilePrefab != null)
		{
			teacherSlashProjectile.InitializeEraser(UnityEngine.Object.Instantiate(weaponEffectSetting.eraserProjectilePrefab, gameObject.transform));
		}
		if (!message.eraser && weaponEffectSetting.slashProjectilePrefab != null)
		{
			Transform transform = new GameObject("Slash Visual").transform;
			transform.SetParent(gameObject.transform, worldPositionStays: false);
			transform.localRotation = (message.vertical ? Quaternion.Euler(0f, 0f, 90f) : Quaternion.identity);
			teacherSlashProjectile.visual = transform;
			if (!message.vertical)
			{
				transform.localScale = Vector3.one * (message.boxSize.x / 3f);
			}
			GameObject gameObject2 = UnityEngine.Object.Instantiate(weaponEffectSetting.slashProjectilePrefab, transform);
			teacherSlashProjectile.leadingEdge = gameObject2.GetComponentInChildren<LineRenderer>(includeInactive: true);
			if (teacherSlashProjectile.leadingEdge != null)
			{
				if (message.vertical)
				{
					teacherSlashProjectile.leadingEdge.widthCurve = AnimationCurve.Constant(0f, 1f, 1f);
				}
				else
				{
					teacherSlashProjectile.prefabBladeWidthCurve = teacherSlashProjectile.leadingEdge.widthCurve;
				}
			}
			SphereCollider component = gameObject2.GetComponent<SphereCollider>();
			if (!message.vertical)
			{
				teacherSlashProjectile.environmentRadius = Mathf.Max(0.001f, weaponEffectSetting.horizontalSlashEnvironmentRadius);
			}
			else if (component != null)
			{
				teacherSlashProjectile.environmentRadius = Mathf.Max(0.001f, component.radius);
			}
			Collider[] componentsInChildren = gameObject2.GetComponentsInChildren<Collider>(includeInactive: true);
			for (int i = 0; i < componentsInChildren.Length; i++)
			{
				componentsInChildren[i].enabled = false;
			}
			teacherSlashProjectile.renderers = gameObject2.GetComponentsInChildren<Renderer>(includeInactive: true);
			teacherSlashProjectile.baseColors = new Color[teacherSlashProjectile.renderers.Length];
			for (int j = 0; j < teacherSlashProjectile.renderers.Length; j++)
			{
				Material sharedMaterial = teacherSlashProjectile.renderers[j].sharedMaterial;
				teacherSlashProjectile.baseColors[j] = ((sharedMaterial != null && sharedMaterial.HasProperty(BaseColor)) ? sharedMaterial.GetColor(BaseColor) : Color.white);
			}
			teacherSlashProjectile.propertyBlock = new MaterialPropertyBlock();
		}
		active.Add(key, teacherSlashProjectile);
		teacherSlashProjectile.DrawVisual();
		if (teacherSlashProjectile.locallyOwned)
		{
			teacherSlashProjectile.PlayNetworkOneShot(message.eraser ? AudioEvents.sfx_ChalkThrow_sfx : AudioEvents.sfx_DoubaoSwordSwing_sfx, message.origin);
		}
	}

	private static Unit Student(Collider collider)
	{
		if (collider.gameObject.layer != HitBoxLayer && collider.gameObject.layer != SelfHitBoxLayer)
		{
			return null;
		}
		ObjectModel componentInParent = collider.GetComponentInParent<ObjectModel>();
		Unit unit = ((componentInParent != null) ? MonoSingletonT<UnitManager>.Instance.GetUnitByUID(componentInParent.UID) : null);
		if (unit == null || !unit.isActived || unit.IsDead || !unit.IsStudent)
		{
			return null;
		}
		return unit;
	}

	private void InitializeEraser(GameObject model)
	{
		eraserHitBox = model.GetComponent<BoxCollider>();
		Collider[] componentsInChildren = model.GetComponentsInChildren<Collider>(includeInactive: true);
		for (int i = 0; i < componentsInChildren.Length; i++)
		{
			componentsInChildren[i].enabled = false;
		}
		if (locallyOwned && !(eraserHitBox == null))
		{
			eraserEnvironmentQuery = new ProjectileFlightQuery(EraserEnvironmentMask, IsEraserObstacle);
			eraserEnvironmentQuery.Begin(shot.origin, 0f, shot.direction);
			eraserStudentQuery = new ProjectileFlightQuery(StudentHitBoxMask, TryGetEraserStudent, eraserHitBox);
			eraserStudentQuery.Begin(shot.origin, 0f, shot.direction);
		}
	}

	private static bool TryGetEraserStudent(Collider collider, out Unit target)
	{
		target = Student(collider);
		if (target != null)
		{
			if (!target.isPlayer)
			{
				return target.UnitSubType == EUnitSubType.Student_NPC;
			}
			return true;
		}
		return false;
	}

	private static bool IsEraserObstacle(Collider collider, out Unit target)
	{
		target = null;
		if (collider.isTrigger)
		{
			return false;
		}
		ObjectModel componentInParent = collider.GetComponentInParent<ObjectModel>();
		Unit unit = ((componentInParent != null) ? MonoSingletonT<UnitManager>.Instance.GetUnitByUID(componentInParent.UID) : null);
		if (unit != null)
		{
			if (!unit.IsStudent)
			{
				return !unit.IsTeacher;
			}
			return false;
		}
		return true;
	}

	private bool TryHitEraser(float distance, out float impactDistance, out bool hitStudent)
	{
		impactDistance = distance;
		hitStudent = false;
		if (eraserEnvironmentQuery == null)
		{
			return false;
		}
		bool flag = eraserEnvironmentQuery.TryHit(base.transform.position, 0f, shot.direction * distance, out var targetUID, out var distance2, out var hitPoint);
		if (flag)
		{
			impactDistance = distance2;
			if (distance2 == 0f)
			{
				return true;
			}
		}
		if (eraserStudentQuery.TryHit(base.transform.position, 0f, shot.direction * impactDistance, out targetUID, out var distance3, out hitPoint) && (!flag || distance3 < impactDistance))
		{
			impactDistance = distance3;
			hitStudent = true;
		}
		return flag | hitStudent;
	}

	private void AddContact(Collider collider, float distance)
	{
		if (!(collider == null))
		{
			Unit unit = Student(collider);
			BeCatchedComponent beCatchedComponent = unit?.GetComponent<BeCatchedComponent>();
			bool flag = beCatchedComponent != null && beCatchedComponent.IsNpcShield && (beCatchedComponent.catcher?.IsStudent ?? false);
			if (!flag && beCatchedComponent != null && beCatchedComponent.TryBlockWithNpcShield(base.transform.position, out var shield, out var hitbox))
			{
				unit = shield;
				collider = hitbox;
				flag = true;
			}
			DroneComponent drone = DroneCombat.GetDrone(collider);
			bool flag2 = drone != null && drone.PilotUID != shot.teacherUID;
			if (unit != null || flag2)
			{
				contacts.Add(new Contact
				{
					collider = collider,
					student = unit,
					distance = distance,
					blocks = flag
				});
			}
		}
	}

	private void GatherContacts(float distance)
	{
		contacts.Clear();
		if (Physics.CheckSphere(base.transform.position, environmentRadius, EnvironmentMask, QueryTriggerInteraction.Collide))
		{
			contacts.Add(new Contact
			{
				distance = 0f,
				blocks = true,
				environment = true
			});
			return;
		}
		if (distance > 0f && Physics.SphereCast(base.transform.position, environmentRadius, shot.direction, out var hitInfo, distance, EnvironmentMask, QueryTriggerInteraction.Collide))
		{
			distance = Mathf.Max(0f, hitInfo.distance);
			contacts.Add(new Contact
			{
				collider = hitInfo.collider,
				distance = distance,
				blocks = true,
				environment = true
			});
		}
		Vector3 halfExtents = shot.boxSize * 0.5f;
		int num = ((int)ConstantDefine.ChalkColliderMask | LayerMask.GetMask("HitBox", "HitBox_Self")) & ~EnvironmentMask;
		int num2;
		while (true)
		{
			num2 = Physics.OverlapBoxNonAlloc(base.transform.position, halfExtents, overlaps, basis, num, QueryTriggerInteraction.Collide);
			if (num2 < overlaps.Length)
			{
				break;
			}
			Array.Resize(ref overlaps, overlaps.Length * 2);
		}
		for (int i = 0; i < num2; i++)
		{
			AddContact(overlaps[i], 0f);
		}
		Array.Clear(overlaps, 0, overlaps.Length);
		while (true)
		{
			num2 = Physics.BoxCastNonAlloc(base.transform.position, halfExtents, shot.direction, casts, basis, distance, num, QueryTriggerInteraction.Collide);
			if (num2 < casts.Length)
			{
				break;
			}
			Array.Resize(ref casts, casts.Length * 2);
		}
		for (int j = 0; j < num2; j++)
		{
			AddContact(casts[j].collider, Mathf.Max(0f, casts[j].distance));
		}
		Array.Clear(casts, 0, casts.Length);
		contacts.Sort((Contact a, Contact b) =>
		{
			int num3 = a.distance.CompareTo(b.distance);
			if (num3 != 0)
			{
				return num3;
			}
			num3 = b.environment.CompareTo(a.environment);
			return (num3 == 0) ? b.blocks.CompareTo(a.blocks) : num3;
		});
	}

	private void FixedUpdate()
	{
		if (!ended && locallyOwned)
		{
			if (WorldChanged())
			{
				Finish(collided: false, hitCharacter: false);
				return;
			}
			Physics.SyncTransforms();
			AdvanceOwned(Time.fixedDeltaTime);
		}
	}

	private bool WorldChanged()
	{
		if (MonoSingletonT<ClassroomManager>.Instance.curState == classroomState)
		{
			return MonoSingletonT<ClassroomManager>.Instance.currentFloor != floor;
		}
		return true;
	}

	private void Update()
	{
		age += Time.deltaTime;
		if (WorldChanged() || !NetRuntime.IsConnected)
		{
			UnityEngine.Object.Destroy(base.gameObject);
			return;
		}
		if (!ended && !locallyOwned)
		{
			AdvanceVisual(Time.deltaTime);
		}
		if (ended)
		{
			fadeAge += Time.deltaTime;
			if (fadeAge >= (locallyOwned ? Mathf.Max(1f, fadeDuration) : fadeDuration))
			{
				UnityEngine.Object.Destroy(base.gameObject);
				return;
			}
		}
		else if (age > shot.range / shot.speed + 3f)
		{
			UnityEngine.Object.Destroy(base.gameObject);
			return;
		}
		if (!ended && shot.vertical && !shot.eraser)
		{
			UpdateNearbyWaveFeedback();
		}
		DrawVisual();
	}

	private void UpdateNearbyWaveFeedback()
	{
		Camera mainCamera = MonoSingletonT<SceneManager>.Instance.MainCamera;
		if (MonoSingletonT<UnitManager>.Instance.localPlayer == null || mainCamera == null)
		{
			return;
		}
		TeacherSlashWaveShake verticalWaveShake = ConfigManager.WeaponEffectSetting.verticalWaveShake;
		Vector3 lhs = mainCamera.transform.position - base.transform.position;
		float num = Mathf.Max(0.1f, ConfigManager.GameSetting.TeacherSuperWaveShakeRadius * verticalWaveShake.radiusMultiplier);
		float a = Mathf.Clamp(verticalWaveShake.innerRadius, 0f, num - 0.01f);
		float num2 = 1f - Mathf.InverseLerp(a, num, lhs.magnitude);
		float num3 = Vector3.Dot(lhs, shot.direction);
		float num4 = Mathf.Max(0.1f, (num3 >= 0f) ? verticalWaveShake.aheadDistance : verticalWaveShake.wakeDistance);
		float num5 = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Abs(num3) / num4);
		float num6 = num2 * num5;
		if (!(num6 <= 0f))
		{
			TeacherSwordFeedback teacherSwordFeedback = mainCamera.GetComponent<TeacherSwordFeedback>();
			if (teacherSwordFeedback == null)
			{
				teacherSwordFeedback = mainCamera.gameObject.AddComponent<TeacherSwordFeedback>();
			}
			teacherSwordFeedback.SustainWave(mainCamera, shot.direction, num6, num6 * 0.25f);
		}
	}

	private void AdvanceOwned(float dt)
	{
		float num = Mathf.Max(0f, Mathf.Min(shot.range - travelled, shot.speed * dt));
		Vector3 position = base.transform.position;
		if (shot.eraser)
		{
			if (TryHitEraser(num, out var impactDistance, out var hitStudent))
			{
				base.transform.position = position + shot.direction * impactDistance;
				Finish(collided: true, hitStudent);
				return;
			}
			base.transform.position += shot.direction * num;
			travelled += num;
			if (travelled >= shot.range)
			{
				Finish(collided: false, hitCharacter: false);
			}
			return;
		}
		GatherContacts(num);
		foreach (Contact contact in contacts)
		{
			Vector3 position2 = position + shot.direction * contact.distance;
			if (contact.student != null && hitStudents.Add(contact.student.UID))
			{
				PlayLocalHitFeedback();
				PlayNetworkOneShot(AudioEvents.sfx_DoubaoSwordHit_sfx, contact.collider.ClosestPoint(position2));
				ReportStudentHit(contact.student);
			}
			DroneComponent drone = DroneCombat.GetDrone(contact.collider);
			if (drone != null && drone.PilotUID != shot.teacherUID)
			{
				ulong token = drone.State.token;
				if (token != 0L && hitDrones.Add(token))
				{
					PlayLocalHitFeedback();
					PlayNetworkOneShot(AudioEvents.sfx_DoubaoSwordHit_sfx, contact.collider.ClosestPoint(position2));
					ReportDroneHit(drone, token);
				}
			}
			if (contact.blocks)
			{
				base.transform.position = position2;
				travelled += contact.distance;
				Finish(collided: true, contact.student != null);
				return;
			}
		}
		base.transform.position = position + shot.direction * num;
		travelled += num;
		if (travelled >= shot.range)
		{
			Finish(collided: false, hitCharacter: false);
		}
	}

	private void AdvanceVisual(float dt)
	{
		float num = Mathf.Max(0f, Mathf.Min(shot.range - travelled, shot.speed * dt));
		base.transform.position += shot.direction * num;
		travelled += num;
		if (travelled >= shot.range)
		{
			BeginFade();
		}
	}

	private void ReportStudentHit(Unit target)
	{
		float horizontalSlashStunReduction = (shot.vertical ? 0f : (1f - Mathf.Pow(0.7f, hitStudents.Count - 1)));
		ChalkHitRequest_C2S chalkHitRequest_C2S = new ChalkHitRequest_C2S
		{
			TeacherUID = shot.teacherUID,
			UnitUID = target.UID,
			Position = target.Position,
			StunType = EStunType.Sword,
			HorizontalSlashStunReduction = horizontalSlashStunReduction
		};
		if (NetRuntime.IsServer)
		{
			MonoSingletonT<RoomManager>.Instance.GetUnitMessageHandler().OnChalkHitRequest(null, chalkHitRequest_C2S);
		}
		else
		{
			MonoSingletonT<RoomManager>.Instance.SendToServer(chalkHitRequest_C2S);
		}
	}

	private void ReportDroneHit(DroneComponent drone, ulong token)
	{
		TeacherSlashDroneHit_C2S teacherSlashDroneHit_C2S = new TeacherSlashDroneHit_C2S
		{
			sequence = shot.sequence,
			pilotUID = drone.PilotUID,
			token = token
		};
		if (NetRuntime.IsServer)
		{
			MonoSingletonT<RoomManager>.Instance.GetUnitMessageHandler().OnTeacherSlashDroneHit(null, teacherSlashDroneHit_C2S);
		}
		else
		{
			MonoSingletonT<RoomManager>.Instance.SendToServer(teacherSlashDroneHit_C2S);
		}
	}

	private void PlayLocalHitFeedback()
	{
		MonoSingletonT<UnitManager>.Instance.GetUnitByUID(shot.teacherUID)?.GetComponent<TeacherMeleeComponent>()?.OnSlashHit(shot.vertical);
	}

	private void PlayNetworkOneShot(AudioEvents sound, Vector3 position)
	{
		PlaySoundRequest request = new PlaySoundRequest
		{
			AudioName = sound,
			PlaySoundType = EPlaySoundType.OneShoot,
			Position = position,
			UserUID = shot.teacherUID,
			IsTrickVoice = false
		};
		MonoSingletonT<AudioManager>.Instance.PlayOneShot(sound, position, request);
	}

	private void Finish(bool collided, bool hitCharacter)
	{
		if (ended)
		{
			return;
		}
		int num;
		if (shot.eraser & collided)
		{
			num = ((!hitCharacter) ? 1 : 0);
			if (num != 0)
			{
				impactApplied = true;
				SingletonT<FxManager>.Instance.SpawnFx(100003, base.transform.position, 0uL);
				PlayNetworkOneShot(AudioEvents.sfx_EraserHitWall_sfx, base.transform.position);
				goto IL_00a5;
			}
		}
		else
		{
			num = 0;
		}
		if (collided && (shot.eraser || shot.vertical))
		{
			PlayNetworkOneShot(shot.eraser ? AudioEvents.sfx_EraserHit_sfx : AudioEvents.sfx_DoubaoSwordHit_sfx, base.transform.position);
		}
		goto IL_00a5;
		IL_00a5:
		BeginFade();
		TeacherSlashEnd_C2S teacherSlashEnd_C2S = new TeacherSlashEnd_C2S
		{
			sequence = shot.sequence,
			position = base.transform.position,
			collided = collided,
			hitCharacter = hitCharacter,
			eraserTargetUIDs = ((shot.eraser & collided & hitCharacter) ? ResolveEraserTargets(base.transform.position) : null)
		};
		if (NetRuntime.IsServer)
		{
			MonoSingletonT<RoomManager>.Instance.GetUnitMessageHandler().OnTeacherSlashEnd(null, teacherSlashEnd_C2S);
		}
		else
		{
			MonoSingletonT<RoomManager>.Instance.SendToServer(teacherSlashEnd_C2S);
		}
		if (num != 0)
		{
			UnityEngine.Object.Destroy(base.gameObject);
		}
	}

	private ulong[] ResolveEraserTargets(Vector3 position)
	{
		float radius = Mathf.Max(0f, ConfigManager.GameSetting.TeacherEraserExplosionRadius);
		HashSet<ulong> hashSet = new HashSet<ulong>();
		Collider[] array = Physics.OverlapSphere(position, radius, StudentHitBoxMask, QueryTriggerInteraction.Collide);
		for (int i = 0; i < array.Length; i++)
		{
			Unit unit = Student(array[i]);
			if (unit != null && hitStudents.Add(unit.UID))
			{
				BeCatchedComponent component = unit.GetComponent<BeCatchedComponent>();
				if (component != null && component.TryBlockExplosionWithNpcShield(position, out var shield))
				{
					unit = shield;
				}
				hashSet.Add(unit.UID);
			}
		}
		ulong[] array2 = new ulong[hashSet.Count];
		hashSet.CopyTo(array2);
		return array2;
	}

	public static void ApplyEnd(TeacherSlashEnded_S2C message)
	{
		if (active.TryGetValue((message.teacherUID, message.sequence), out var value) && value != null)
		{
			if (value.shot.eraser && message.collided && !message.hitCharacter)
			{
				if (!value.impactApplied)
				{
					value.impactApplied = true;
					SingletonT<FxManager>.Instance.SpawnFx(100003, message.position, 0uL);
				}
				value.BeginFade();
				UnityEngine.Object.Destroy(value.gameObject);
				return;
			}
			if (!value.impactApplied && message.collided && (value.shot.eraser || value.shot.vertical))
			{
				value.impactApplied = true;
				if (value.shot.eraser)
				{
					EraserExplosionVfx.Play(message.position, ConfigManager.GameSetting.TeacherEraserExplosionRadius);
				}
				else
				{
					TeacherImpactVfx.Play(message.position, 0.55f);
				}
				if (value.locallyOwned)
				{
					MonoSingletonT<UnitManager>.Instance.GetUnitByUID(message.teacherUID)?.GetComponent<SkillComponent>()?.PlayRightFeedback(hit: true);
				}
				else
				{
					Unit localPlayer = MonoSingletonT<UnitManager>.Instance.localPlayer;
					Camera mainCamera = MonoSingletonT<SceneManager>.Instance.MainCamera;
					float num = ((localPlayer == null) ? 0f : Mathf.Clamp01(1f - Vector3.Distance(localPlayer.Position, message.position) / 8f));
					if (mainCamera != null && num > 0f)
					{
						TeacherSwordFeedback teacherSwordFeedback = mainCamera.GetComponent<TeacherSwordFeedback>();
						if (teacherSwordFeedback == null)
						{
							teacherSwordFeedback = mainCamera.gameObject.AddComponent<TeacherSwordFeedback>();
						}
						teacherSwordFeedback.Play(mainCamera, new TeacherSwordShakeSettings(), SwordShakeKind.VerticalHit, num);
						ConfigManager.CombatFeedbackSetting.nearbyImpact.Play(num);
					}
				}
			}
		}
		if (active.TryGetValue((message.teacherUID, message.sequence), out value) && value != null && !value.ended)
		{
			value.transform.position = message.position;
			value.BeginFade();
		}
	}

	private void BeginFade()
	{
		if (ended)
		{
			return;
		}
		fadeStartAlpha = FlightAlpha;
		ended = true;
		if (shot.eraser)
		{
			Renderer[] componentsInChildren = GetComponentsInChildren<Renderer>();
			for (int i = 0; i < componentsInChildren.Length; i++)
			{
				componentsInChildren[i].enabled = false;
			}
		}
		fadeAge = 0f;
	}

	private void UpdateArc(float depth)
	{
		if (leadingEdge == null || Mathf.Approximately(appliedArcDepth, depth))
		{
			return;
		}
		int positionCount = leadingEdge.positionCount;
		if (positionCount >= 2)
		{
			if (edgePoints == null || edgePoints.Length != positionCount)
			{
				edgePoints = new Vector3[positionCount];
				leadingEdge.GetPositions(edgePoints);
			}
			for (int i = 0; i < positionCount; i++)
			{
				float num = (float)i * 2f / ((float)positionCount - 1f) - 1f;
				edgePoints[i].z = depth * (0.5f - num * num);
			}
			leadingEdge.SetPositions(edgePoints);
			appliedArcDepth = depth;
		}
	}

	private void UpdateBladeProfile(TeacherSlashBladeAppearance blade, float widthScale)
	{
		if (!(leadingEdge == null))
		{
			if (!shot.vertical)
			{
				leadingEdge.widthCurve = ((blade.widthAlongArc != null && blade.widthAlongArc.length > 0) ? blade.widthAlongArc : prefabBladeWidthCurve);
			}
			Material sharedMaterial = leadingEdge.sharedMaterial;
			float b = ((sharedMaterial != null && sharedMaterial.HasProperty(CoreWidth)) ? sharedMaterial.GetFloat(CoreWidth) : 0.09f);
			leadingEdge.widthMultiplier = Mathf.Max(0f, blade.width) * widthScale / (2f * Mathf.Max(0.001f, b));
		}
	}

	private void DrawVisual()
	{
		if (visual == null)
		{
			return;
		}
		WeaponEffectSetting weaponEffectSetting = ConfigManager.WeaponEffectSetting;
		if (shot.vertical)
		{
			float x = shot.boxSize.y / 3f * Mathf.Max(0.01f, weaponEffectSetting.verticalVisualHeightMultiplier);
			float num = 1.25f;
			float z = num * shot.boxSize.z / 1.3f * Mathf.Max(0.01f, weaponEffectSetting.verticalVisualDepthMultiplier);
			visual.localScale = new Vector3(x, num * 2f, z);
		}
		TeacherSlashBladeAppearance slashBlade = weaponEffectSetting.slashBlade;
		TeacherSlashTrailAppearance slashTrail = weaponEffectSetting.slashTrail;
		float num2 = Mathf.Clamp(weaponEffectSetting.slashArcDepth, 0f, 0.6f);
		float num3 = Mathf.Max(0f, slashTrail.length) * (shot.vertical ? Mathf.Max(0f, weaponEffectSetting.verticalTrailLengthMultiplier) : 1f);
		float num4 = Mathf.Clamp(slashTrail.distortionStrength, 0f, 0.15f);
		float value = (shot.vertical ? Mathf.Clamp01(weaponEffectSetting.verticalBladeTipRetention) : 0f);
		float widthScale = (shot.vertical ? (Mathf.Max(0f, weaponEffectSetting.verticalBladeWidthMultiplier) * 1.5f) : 1f);
		float value2 = (shot.vertical ? Mathf.Max(0f, weaponEffectSetting.verticalIntersectionFadeDistance) : 0f);
		UpdateArc(num2);
		UpdateBladeProfile(slashBlade, widthScale);
		float num5 = (ended ? fadeStartAlpha : FlightAlpha);
		float value3 = (ended ? Mathf.Clamp01(fadeAge / fadeDuration) : 0f);
		for (int i = 0; i < renderers.Length; i++)
		{
			Renderer renderer = renderers[i];
			Material sharedMaterial = renderer.sharedMaterial;
			bool flag = renderer == leadingEdge;
			bool flag2 = renderer is MeshRenderer && sharedMaterial != null && sharedMaterial.HasProperty(TrailLength);
			Color value4 = (flag ? slashBlade.color : (flag2 ? slashTrail.color : baseColors[i]));
			value4.a = (flag ? Mathf.Clamp01(slashBlade.opacity) : (flag2 ? Mathf.Clamp01(slashTrail.opacity) : value4.a)) * num5;
			renderer.GetPropertyBlock(propertyBlock);
			propertyBlock.SetColor(BaseColor, value4);
			propertyBlock.SetFloat(Reveal, num5);
			propertyBlock.SetFloat(Dissolve, value3);
			propertyBlock.SetFloat(ArcDepth, num2);
			if (flag | flag2)
			{
				propertyBlock.SetFloat(IntersectionFade, value2);
			}
			if (flag)
			{
				propertyBlock.SetFloat(SoftWidth, Mathf.Clamp(slashBlade.softness, 0.01f, 0.4f));
				propertyBlock.SetFloat(TipRetention, value);
				propertyBlock.SetFloat(VerticalBlade, shot.vertical ? 1f : 0f);
			}
			if (flag2)
			{
				propertyBlock.SetFloat(TrailLength, num3);
				propertyBlock.SetFloat(CenterRetention, Mathf.Clamp(slashTrail.centerRetention, 0.5f, 3f));
				propertyBlock.SetFloat(SideLengthFalloff, Mathf.Clamp(slashTrail.sideLengthFalloff, 0.1f, 3f));
				propertyBlock.SetFloat(TailFalloff, Mathf.Clamp(slashTrail.tailFalloff, 0.5f, 4f));
				propertyBlock.SetFloat(DistortionStrength, num4);
				propertyBlock.SetFloat(DistortionScale, Mathf.Clamp(slashTrail.distortionScale, 1f, 30f));
				propertyBlock.SetFloat(DistortionSpeed, Mathf.Clamp(slashTrail.distortionSpeed, 0f, 6f));
				((MeshRenderer)renderer).localBounds = new Bounds(new Vector3(0f, 0f, (0f - num3) * 0.5f), new Vector3(3.4f, 0.2f, num2 * 2f + num3 + num4 * 2f + 0.4f));
			}
			renderer.SetPropertyBlock(propertyBlock);
		}
	}

	private void OnDrawGizmosSelected()
	{
		Gizmos.color = Color.cyan;
		if (shot.eraser)
		{
			if (!(eraserHitBox == null))
			{
				Gizmos.matrix = eraserHitBox.transform.localToWorldMatrix;
				Gizmos.DrawWireCube(eraserHitBox.center, eraserHitBox.size);
				Gizmos.matrix = Matrix4x4.identity;
				Gizmos.color = Color.yellow;
				Gizmos.DrawRay(base.transform.position, shot.direction * Mathf.Max(0f, shot.range - travelled));
			}
		}
		else
		{
			Gizmos.matrix = Matrix4x4.TRS(base.transform.position, basis, Vector3.one);
			Gizmos.DrawWireCube(Vector3.zero, shot.boxSize);
			Gizmos.color = Color.yellow;
			Gizmos.DrawWireSphere(Vector3.zero, environmentRadius);
			Gizmos.matrix = Matrix4x4.identity;
		}
	}

	private void OnDestroy()
	{
		eraserEnvironmentQuery?.Dispose();
		(ulong, uint) key = (shot.teacherUID, shot.sequence);
		if (active.TryGetValue(key, out var value) && value == this)
		{
			active.Remove(key);
		}
	}

	public static void ClearAll()
	{
		foreach (TeacherSlashProjectile value in active.Values)
		{
			if (value != null)
			{
				value.ended = true;
				UnityEngine.Object.Destroy(value.gameObject);
			}
		}
		active.Clear();
		latestSequence.Clear();
	}
}
