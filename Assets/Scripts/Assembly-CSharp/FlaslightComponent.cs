using System;
using System.Collections.Generic;
using FMOD.Studio;
using FMODUnity;
using Mirror;
using UnityEngine;
using UnityEngine.Rendering;

public class FlaslightComponent : UnitComponent
{
	public const int UnitID = 4012;

	public const int Teacher2UnitID = 4016;

	public const int DetectorUnitID = 4018;

	public const int Teacher2DetectorUnitID = 4019;

	private static readonly Dictionary<Transform, FlaslightComponent> lightOwners = new Dictionary<Transform, FlaslightComponent>();

	private RoleData _roleData;

	private Transform _light;

	private FlashlightBeamPose _beamPose;

	private ulong _boundTeacherUID;

	private bool _mounted;

	private Light detectorBeam;

	private float appliedBeamDepth;

	private float appliedBeamAngle;

	private bool appliedBeamVisible;

	private Transform detectorTip;

	private Transform detectorHead;

	private CameraComponent detectorView;

	private FlashlightGlareSource detectorGlare;

	private FlashlightGlareSource detectorGlareSource;

	private Vector4 appliedAppearance;

	private float appliedRedIntensity;

	private Unit detectorHolder;

	private Renderer detectorCone;

	private MaterialPropertyBlock detectorMaterial;

	private EventInstance? detectorSound;

	private bool detectorAlarm;

	private float alarmPhase;

	private CampusDetectorConfig detectorSettings;

	private const float DetectorScanInterval = 0.1f;

	private const float DetectorTimeTolerance = 1E-05f;

	private float nextDetectorScan;

	private float? detectorLostAt;

	private bool detectorTriggered;

	private SprintEnergyAccumulator detectorDrain;

	private int detectorStartFrame;

	private HashSet<ObjectModel> outlinedModels;

	private HashSet<ObjectModel> scannedModels;

	private List<Unit> detectorItems;

	private static FlaslightComponent localOutlineOwner;

	public bool IsDetector
	{
		get
		{
			int iD = base.owner.ID;
			return iD == 4018 || iD == 4019;
		}
	}

	internal ulong IssuedTeacherUID { get; private set; }

	private bool OwnsLight
	{
		get
		{
			if ((object)_light != null && lightOwners.TryGetValue(_light, out var value))
			{
				return value == this;
			}
			return false;
		}
	}

	private Camera DetectorCamera
	{
		get
		{
			if (detectorView == null || detectorView.isSpectatorView)
			{
				return null;
			}
			return detectorView.MainCamera;
		}
	}

	internal override bool ShouldRunFixedUpdate
	{
		get
		{
			if (detectorSettings != null && base.owner.isLocal)
			{
				Unit unit = detectorHolder;
				if (unit != null && unit.isLocalPlayer)
				{
					return unit.IsTeacher;
				}
				return false;
			}
			return false;
		}
	}

	internal bool CanToggleIn(EClassroomState state)
	{
		if (state != EClassroomState.Prepare && state != EClassroomState.Classing && (!Application.isEditor || state != EClassroomState.BeforeClass))
		{
			if (!IsDetector)
			{
				return state == EClassroomState.ClassFinish;
			}
			return false;
		}
		return true;
	}

	public bool IsHeldBy(Unit teacher)
	{
		if (!base.IsActive || base.owner.backNextFrame || teacher == null || _light == null || !OwnsLight)
		{
			return false;
		}
		MountingPointDataNet mountingPointNet = _roleData.NetData.MountingPointNet;
		if (_boundTeacherUID == teacher.UID && mountingPointNet.HaveValue && mountingPointNet.MountingUID == teacher.UID)
		{
			return mountingPointNet.MountingPoint == EUnitPartType.HandPosition_L;
		}
		return false;
	}

	public override void Init(Unit owner)
	{
		base.Init(owner);
		_roleData = owner.GetData<RoleData>();
		IssuedTeacherUID = _roleData.NetData.MountingPointNet.MountingUID;
	}

	public override void OnActive()
	{
		base.OnActive();
		if (base.owner.isLocal)
		{
			MsgCenter.Register<eCmdType, eClickType, float>(100, GetCmdInput);
		}
	}

	public override void OnPassive()
	{
		base.OnPassive();
		MsgCenter.UnRegister(100, this);
		ReleaseLight();
		MsgCenter.Broadcast(MsgID.OnTeacherFlashlightChanged);
	}

	public override void OnBindObj(ObjectModel obj)
	{
		base.OnBindObj(obj);
		ReleaseLight();
		detectorSettings = obj.GetComponent<CampusDetectorConfig>();
		if (detectorSettings != null)
		{
			detectorSettings.AimOffset = ((base.owner.ID == 4019) ? new Vector2(5.4f, 5.5f) : new Vector2(8f, 5.6f));
		}
		TryMount();
	}

	public override void OnLateUpdate(float iDt)
	{
		base.OnLateUpdate(iDt);
		if (base.IsActive && !_mounted && base.owner.model != null)
		{
			TryMount();
		}
		if (detectorHolder != null)
		{
			if (base.owner.isLocal && detectorHolder.isLocalPlayer && _roleData.NetData.FlashlightOn)
			{
				UpdateDetectorEnergy(iDt);
			}
			if (!NetworkServer.active || NetworkClient.active)
			{
				UpdateDetectorBeam();
			}
		}
	}

	private void TryMount()
	{
		MountingPointDataNet mountingPointNet = _roleData.NetData.MountingPointNet;
		Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(mountingPointNet.MountingUID);
		if (!mountingPointNet.HaveValue || unitByUID?.GetPartRoot(EUnitPartType.HandPosition_L) == null)
		{
			return;
		}
		Transform partRoot = base.owner.GetPartRoot(EUnitPartType.ItemHandPos);
		if (partRoot != null)
		{
			mountingPointNet.UseLocalPose = true;
			mountingPointNet.LocalPosition = partRoot.localPosition;
			mountingPointNet.LocalRotation = partRoot.localEulerAngles;
			mountingPointNet.LocalScale = base.owner.transform.localScale;
		}
		base.owner.SetMountingPoint(mountingPointNet, sendMsg: false);
		_mounted = true;
		_light = unitByUID.GetPartRoot(EUnitPartType.Light_Head);
		if (_light == null || (lightOwners.TryGetValue(_light, out var value) && value._boundTeacherUID == unitByUID.UID && value.owner.UID > base.owner.UID))
		{
			return;
		}
		lightOwners[_light] = this;
		_boundTeacherUID = unitByUID.UID;
		if (IsDetector)
		{
			detectorHolder = unitByUID;
			detectorTip = base.owner.GetPartRoot(EUnitPartType.Part1);
			detectorHead = unitByUID.GetPartRoot(EUnitPartType.HeadPosition) ?? unitByUID.transform;
			if (unitByUID.isLocalPlayer)
			{
				detectorView = unitByUID.GetComponent<CameraComponent>();
				RenderPipelineManager.beginCameraRendering += AlignDetectorBeforeRender;
			}
		}
		_beamPose = (IsDetector ? null : _light.GetComponentInChildren<FlashlightBeamPose>(includeInactive: true));
		if (_beamPose != null)
		{
			CharacterObject characterObject = unitByUID.model as CharacterObject;
			Transform remoteViewOrigin = ((characterObject != null && characterObject.TargetObj != null) ? characterObject.TargetObj.transform : null);
			_beamPose.Bind(unitByUID.GetPartRoot(EUnitPartType.HeadPosition) ?? unitByUID.transform, base.owner.GetPartRoot(EUnitPartType.Part1), unitByUID.transform, base.owner.transform, unitByUID.isLocalPlayer ? unitByUID.GetComponent<CameraComponent>() : null, remoteViewOrigin);
		}
		_light.SafeSetActive(!IsDetector && _roleData.NetData.FlashlightOn);
		RefreshTeacherAnimation(_roleData.NetData.FlashlightOn);
		MsgCenter.Broadcast(MsgID.OnTeacherFlashlightChanged);
	}

	private void GetCmdInput(eCmdType cmdType, eClickType clickType, float holdTime)
	{
		if (cmdType != eCmdType.ToggleFlashlight || clickType != eClickType.Down)
		{
			return;
		}
		Unit localPlayer = MonoSingletonT<UnitManager>.Instance.localPlayer;
		ClassroomManager instance = MonoSingletonT<ClassroomManager>.Instance;
		if (IsHeldBy(localPlayer) && instance.GetTeacherHandheldID(localPlayer) == base.owner.ID && CanToggleIn(instance.curState))
		{
			bool flag = !_roleData.NetData.FlashlightOn;
			if (!flag || !IsDetector || TryStartDetector(localPlayer))
			{
				RequestLightState(flag);
			}
		}
	}

	private void RequestLightState(bool active)
	{
		FlashlightStateRequest_C2S flashlightStateRequest_C2S = new FlashlightStateRequest_C2S
		{
			unitUID = base.owner.UID,
			teacherUID = _boundTeacherUID,
			active = active
		};
		if (NetRuntime.IsServer)
		{
			MonoSingletonT<RoomManager>.Instance.GetUnitMessageHandler().OnFlashlightStateRequest(null, flashlightStateRequest_C2S);
			return;
		}
		ApplyLightState(flashlightStateRequest_C2S.active);
		MonoSingletonT<RoomManager>.Instance.SendToServer(flashlightStateRequest_C2S);
	}

	public void ApplyLightState(bool active)
	{
		bool flag = _roleData.NetData.FlashlightOn != active;
		_roleData.NetData.FlashlightOn = active;
		if (flag && IsDetector)
		{
			detectorDrain?.Reset();
			detectorStartFrame = Time.frameCount;
			detectorLostAt = null;
			nextDetectorScan = 0f;
			if (!active)
			{
				detectorTriggered = false;
				ClearDetectorOutlines();
			}
		}
		if (!(_light == null) && OwnsLight)
		{
			_light.SafeSetActive(!IsDetector & active);
			RefreshTeacherAnimation(active);
			if (flag)
			{
				AudioEvents eventName = (active ? AudioEvents.sfx_flashlightOn_sfx : AudioEvents.sfx_flashlightOff_sfx);
				MonoSingletonT<AudioManager>.Instance.PlayOneShot(eventName, _light.position);
			}
		}
	}

	private void RefreshTeacherAnimation(bool active)
	{
		MonoSingletonT<UnitManager>.Instance.GetUnitByUID(_boundTeacherUID)?.GetComponent<AnimationComponent>()?.PlayAnim(Animator.StringToHash("Light"), ESyncAnimType.Bool, 0, 0f, active);
	}

	public override void OnDisBindObj(ObjectModel obj)
	{
		base.OnDisBindObj(obj);
		ReleaseLight();
		MsgCenter.Broadcast(MsgID.OnTeacherFlashlightChanged);
	}

	private void ReleaseLight()
	{
		detectorDrain?.Reset();
		ClearDetectorOutlines();
		SetDetectorAlarm(active: false);
		if (detectorBeam != null)
		{
			detectorBeam.gameObject.SetActive(value: false);
			UnityEngine.Object.Destroy(detectorBeam.gameObject);
			detectorBeam = null;
		}
		RenderPipelineManager.beginCameraRendering -= AlignDetectorBeforeRender;
		detectorHead = null;
		detectorView = null;
		detectorGlare = (detectorGlareSource = null);
		detectorCone = null;
		detectorMaterial = null;
		detectorSettings = null;
		nextDetectorScan = 0f;
		detectorLostAt = null;
		detectorHolder = null;
		detectorTip = null;
		if (OwnsLight)
		{
			lightOwners.Remove(_light);
			_light.SafeSetActive(active: false);
			if (_beamPose != null)
			{
				_beamPose.ClearBinding();
			}
			RefreshTeacherAnimation(active: false);
		}
		_beamPose = null;
		_light = null;
		_boundTeacherUID = 0uL;
		_mounted = false;
	}

	private void AlignDetectorBeforeRender(ScriptableRenderContext context, Camera camera)
	{
		if (detectorBeam == null || !detectorBeam.gameObject.activeInHierarchy || camera != DetectorCamera)
		{
			return;
		}
		if (!TryGetDetectorRay(out var ray, out var depth))
		{
			ClearDetectorOutlines();
			return;
		}
		ApplyDetectorPose(ray, depth, refresh: false);
		if (ShouldRunFixedUpdate)
		{
			ScanStudents(ray, depth, updateOutlines: true);
		}
	}

	private bool TryGetDetectorRay(out Ray ray, out float depth)
	{
		ray = default;
		depth = 0f;
		if (!CanToggleIn(MonoSingletonT<ClassroomManager>.Instance.curState) || detectorTip == null || !IsHeldBy(detectorHolder) || !_roleData.NetData.FlashlightOn || detectorHolder.IsDead || detectorHolder.IsStun || detectorHead == null)
		{
			return false;
		}
		Camera detectorCamera = DetectorCamera;
		Quaternion viewRotation = ((detectorCamera != null) ? detectorCamera.transform.rotation : detectorHead.rotation);
		ray = new Ray(detectorTip.position, detectorSettings.FieldDirection(viewRotation, detectorCamera != null));
		depth = detectorSettings.DetectorDepth;
		return true;
	}

	private void ApplyDetectorPose(Ray ray, float depth, bool refresh)
	{
		Transform transform = detectorBeam.transform;
		transform.SetPositionAndRotation(ray.origin, Quaternion.LookRotation(ray.direction));
		float detectorAngle = detectorSettings.DetectorAngle;
		if (refresh || appliedBeamDepth != depth || appliedBeamAngle != detectorAngle)
		{
			float num = depth * detectorSettings.DetectorSlope;
			transform.localScale = new Vector3(num, num, depth);
			detectorBeam.range = depth;
			detectorBeam.spotAngle = detectorAngle;
			appliedBeamDepth = depth;
			appliedBeamAngle = detectorAngle;
		}
	}

	private void UpdateDetectorBeam()
	{
		if (localOutlineOwner == this && (DetectorCamera == null || !ShouldRunFixedUpdate))
		{
			ClearDetectorOutlines();
		}
		CampusDetectorConfig campusDetectorConfig = detectorSettings;
		if (campusDetectorConfig == null || campusDetectorConfig.detectorBeamPrefab == null || !TryGetDetectorRay(out var ray, out var depth))
		{
			ClearDetectorOutlines();
			SetDetectorAlarm(active: false);
			if (detectorBeam != null && detectorBeam.gameObject.activeSelf)
			{
				detectorBeam.gameObject.SetActive(value: false);
			}
			return;
		}
		bool flag = detectorBeam == null;
		if (flag)
		{
			detectorBeam = UnityEngine.Object.Instantiate(campusDetectorConfig.detectorBeamPrefab, campusDetectorConfig.transform.position, Quaternion.identity);
			detectorGlareSource = campusDetectorConfig.detectorBeamPrefab.GetComponent<FlashlightGlareSource>();
			detectorGlare = detectorBeam.GetComponent<FlashlightGlareSource>();
			detectorGlare?.BindOwner(detectorHolder.transform, base.owner.transform, null);
			detectorCone = detectorBeam.GetComponent<Renderer>();
			detectorMaterial = new MaterialPropertyBlock();
		}
		if (!detectorBeam.gameObject.activeSelf)
		{
			detectorBeam.gameObject.SetActive(value: true);
			flag = true;
		}
		ApplyDetectorPose(ray, depth, flag);
		if (detectorAlarm)
		{
			alarmPhase = Mathf.Repeat(alarmPhase + Time.deltaTime * campusDetectorConfig.AlarmFrequency, 1f);
		}
		SetDetectorAlarm(detectorTriggered);
		ApplyDetectorAppearance(flag);
		bool flag2 = !detectorAlarm || alarmPhase < 0.5f;
		EventInstance? eventInstance = detectorSound;
		if (eventInstance.HasValue)
		{
			EventInstance valueOrDefault = eventInstance.GetValueOrDefault();
			valueOrDefault.set3DAttributes(ray.origin.To3DAttributes());
			valueOrDefault.setVolume(0.7f + 0.3f * Mathf.Sin(MathF.PI * 2f * alarmPhase));
		}
		if (flag || appliedBeamVisible != flag2)
		{
			Renderer renderer = detectorCone;
			bool enabled = (detectorBeam.enabled = flag2);
			renderer.enabled = enabled;
			appliedBeamVisible = flag2;
		}
	}

	private void SetDetectorAlarm(bool active)
	{
		if (active == detectorAlarm)
		{
			return;
		}
		detectorAlarm = active;
		if (active)
		{
			alarmPhase = 0f;
			detectorSound = MonoSingletonT<AudioManager>.Instance.Play(AudioEvents.sfx_HandheldDetectorLoop_sfx, base.owner.Position, new PlaySoundRequest
			{
				UserUID = base.owner.UID
			}, isCache: true);
			return;
		}
		if (MonoSingletonT<AudioManager>.IsSingletonActive())
		{
			MonoSingletonT<AudioManager>.Instance.StopAudio(AudioEvents.sfx_HandheldDetectorLoop_sfx, base.owner.UID, FMOD.Studio.STOP_MODE.IMMEDIATE);
		}
		detectorSound = null;
	}

	private void ApplyDetectorAppearance(bool refresh)
	{
		Light detectorBeamPrefab = detectorSettings.detectorBeamPrefab;
		float num = CampusDetectorConfig.DebugLightIntensity ?? detectorBeamPrefab.intensity;
		float num2 = Mathf.Min(appliedBeamAngle, CampusDetectorConfig.DebugInnerAngle ?? detectorBeamPrefab.innerSpotAngle);
		if (detectorBeam.intensity != num)
		{
			detectorBeam.intensity = num;
		}
		if (detectorBeam.innerSpotAngle != num2)
		{
			detectorBeam.innerSpotAngle = num2;
		}
		if (detectorGlare != null)
		{
			detectorGlare.glareStrength = CampusDetectorConfig.DebugGlare ?? detectorGlareSource.glareStrength;
			detectorGlare.bulbRadius = CampusDetectorConfig.DebugBulbRadius ?? detectorGlareSource.bulbRadius;
		}
		float num3 = (detectorAlarm ? CampusDetectorConfig.AlarmBoost : 1f);
		Vector4 vector = new Vector4(CampusDetectorConfig.FadeFraction, CampusDetectorConfig.Opacity * num3, CampusDetectorConfig.EdgeOpacity * num3, CampusDetectorConfig.ContactOpacity * num3);
		float redIntensity = CampusDetectorConfig.RedIntensity;
		if (refresh || !(vector == appliedAppearance) || redIntensity != appliedRedIntensity)
		{
			detectorMaterial.SetVector("_BeamAppearance", vector);
			detectorMaterial.SetFloat("_RedIntensity", redIntensity);
			detectorCone.SetPropertyBlock(detectorMaterial);
			appliedAppearance = vector;
			appliedRedIntensity = redIntensity;
		}
	}

	public override void OnRecycle()
	{
		base.OnRecycle();
		MsgCenter.UnRegister(100, this);
		ReleaseLight();
		detectorTriggered = false;
		_roleData = null;
		IssuedTeacherUID = 0uL;
		base.IsActive = false;
		base.owner = null;
	}

	internal static bool HasDetectorOutlines(Camera camera)
	{
		foreach (FlaslightComponent value in lightOwners.Values)
		{
			HashSet<ObjectModel> hashSet = value.outlinedModels;
			if (hashSet != null && hashSet.Count > 0 && value.DetectorCamera == camera)
			{
				return true;
			}
		}
		return false;
	}

	private void ClearDetectorOutlines()
	{
		if (localOutlineOwner == this)
		{
			localOutlineOwner = null;
			ObjectModel.SetCharacterSelectionSuppressed(suppressed: false);
		}
		if (outlinedModels == null || outlinedModels.Count == 0)
		{
			return;
		}
		foreach (ObjectModel outlinedModel in outlinedModels)
		{
			if (outlinedModel != null)
			{
				outlinedModel.SetDetectorOutline(selected: false);
			}
		}
		outlinedModels.Clear();
	}

	private static void OutlineModel(HashSet<ObjectModel> models, ObjectModel model)
	{
		if (!(model == null))
		{
			models.Add(model);
			model.SetDetectorOutline(selected: true);
		}
	}

	internal static void OnBackpackWearerChanged(ObjectModel bag, Unit wearer)
	{
		if (bag == null)
		{
			return;
		}
		foreach (FlaslightComponent value in lightOwners.Values)
		{
			HashSet<ObjectModel> hashSet = value.outlinedModels;
			if (hashSet != null && hashSet.Count != 0)
			{
				if (wearer?.model != null && hashSet.Contains(wearer.model))
				{
					OutlineModel(hashSet, bag);
				}
				else if (hashSet.Remove(bag))
				{
					bag.SetDetectorOutline(selected: false);
				}
			}
		}
	}

	internal static CampusDetectorConfig GetDetectorSettings()
	{
		foreach (FlaslightComponent value in lightOwners.Values)
		{
			if (value.detectorSettings != null && value.IsHeldBy(value.detectorHolder))
			{
				return value.detectorSettings;
			}
		}
		return null;
	}

	private bool TryStartDetector(Unit teacher)
	{
		if (detectorSettings == null || teacher.IsDead || teacher.IsStun)
		{
			return false;
		}
		SkillComponent component = teacher.GetComponent<SkillComponent>();
		if (component == null)
		{
			return false;
		}
		float num = Mathf.Max(0f, detectorSettings.activationCost);
		if (!component.DebugInfiniteEnergy && component.currentSkillEnergy < num)
		{
			MonoSingletonT<GameNotifyManager>.Instance.ShowRejected("Unit_Skill_InsufficientEnergy");
			return false;
		}
		if (num != 0f)
		{
			return component.UseSkillEnergy(num);
		}
		return true;
	}

	private void UpdateDetectorEnergy(float dt)
	{
		SkillComponent component = detectorHolder.GetComponent<SkillComponent>();
		if (detectorSettings == null || !IsHeldBy(detectorHolder) || detectorHolder.IsDead || !CanToggleIn(MonoSingletonT<ClassroomManager>.Instance.curState) || component == null)
		{
			RequestLightState(active: false);
		}
		else if (!component.DebugInfiniteEnergy && component.currentSkillEnergy <= 0f)
		{
			StopDetectorForLowEnergy();
		}
		else
		{
			if (Time.frameCount == detectorStartFrame || detectorHolder.IsStun || dt <= 0f)
			{
				return;
			}
			float num = LevelBalanceConfig.GetSprintDrainPerSecond(detectorHolder, 1) * detectorSettings.playgroundSprintCostRatio;
			if (num <= 0f)
			{
				return;
			}
			int num2 = Mathf.Clamp(detectorSettings.drainTicksPerSecond, 1, 60);
			if (detectorDrain == null)
			{
				detectorDrain = new SprintEnergyAccumulator();
			}
			detectorDrain.Accumulate(dt, num);
			float amount;
			while (detectorDrain.TryTakeTick(1.0 / (double)num2, out amount))
			{
				if (component.currentSkillEnergy <= amount + 0.001f)
				{
					amount = component.currentSkillEnergy;
				}
				if (!component.UseSkillEnergy(amount) || (!component.DebugInfiniteEnergy && component.currentSkillEnergy <= 0f))
				{
					StopDetectorForLowEnergy();
					break;
				}
			}
		}
	}

	private void StopDetectorForLowEnergy()
	{
		RequestLightState(active: false);
		MonoSingletonT<GameNotifyManager>.Instance.ShowRejected("Unit_Skill_InsufficientEnergy");
	}

	public override void OnFixedUpdate(float dt)
	{
		float time = Time.time;
		if (time + 1E-05f < nextDetectorScan)
		{
			return;
		}
		nextDetectorScan = time + 0.1f;
		bool flag = false;
		if (TryGetDetectorRay(out var ray, out var depth))
		{
			flag = KeepDetectorContact(ScanStudents(ray, depth, updateOutlines: false), time);
		}
		else
		{
			ClearDetectorOutlines();
			detectorLostAt = null;
		}
		if (detectorTriggered != flag)
		{
			detectorTriggered = flag;
			CampusDetectorAlarm message = new CampusDetectorAlarm
			{
				deviceUID = base.owner.UID,
				active = flag
			};
			if (NetRuntime.IsServer)
			{
				MonoSingletonT<RoomManager>.Instance.BroadcastToAllExceptHost(message);
			}
			else
			{
				MonoSingletonT<RoomManager>.Instance.SendToServer(message);
			}
		}
	}

	private bool KeepDetectorContact(bool detected, float now)
	{
		if (detected || !detectorTriggered)
		{
			detectorLostAt = null;
			return detected;
		}
		float valueOrDefault = detectorLostAt.GetValueOrDefault();
		if (!detectorLostAt.HasValue)
		{
			valueOrDefault = now;
			detectorLostAt = valueOrDefault;
		}
		return now + 1E-05f < detectorLostAt.Value + 0.1f;
	}

	internal static void ReceiveDetectorAlarm(CampusDetectorAlarm message)
	{
		FlaslightComponent flaslightComponent = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(message.deviceUID)?.GetComponent<FlaslightComponent>();
		if (flaslightComponent != null)
		{
			flaslightComponent.detectorTriggered = message.active;
		}
	}

	private bool ScanStudents(Ray ray, float depth, bool updateOutlines)
	{
		if (updateOutlines)
		{
			if (localOutlineOwner != this)
			{
				localOutlineOwner?.ClearDetectorOutlines();
				localOutlineOwner = this;
				ObjectModel.SetCharacterSelectionSuppressed(suppressed: true);
			}
			if (outlinedModels == null)
			{
				outlinedModels = new HashSet<ObjectModel>();
			}
			if (scannedModels == null)
			{
				scannedModels = new HashSet<ObjectModel>();
			}
		}
		float detectorSlope = detectorSettings.DetectorSlope;
		float num = depth * Mathf.Sqrt(1f + detectorSlope * detectorSlope) + 2.5f;
		foreach (Unit npcCharacter in MonoSingletonT<UnitManager>.Instance.NpcCharacters)
		{
			if (!npcCharacter.IsStudent || !npcCharacter.isActived || npcCharacter.IsDead || npcCharacter.model == null || (npcCharacter.Position - ray.origin).sqrMagnitude > num * num || !IsStudentInField(npcCharacter, ray, depth, detectorSlope))
			{
				continue;
			}
			if (!updateOutlines)
			{
				bool num2 = CampusDetectorConfig.DebugAnyStudent || CampusCarriedItems.CarriesContraband(npcCharacter, detectorItems ?? (detectorItems = new List<Unit>()));
				detectorItems?.Clear();
				if (num2)
				{
					return true;
				}
			}
			else if (CampusDetectorConfig.OutlinePixels > 0f)
			{
				OutlineModel(scannedModels, npcCharacter.model);
				BackpackComponent backpackComponent = BackpackComponent.FindWorn(npcCharacter);
				if (backpackComponent != null && backpackComponent.IsWorn && backpackComponent.owner.isActived && !backpackComponent.owner.backNextFrame)
				{
					OutlineModel(scannedModels, backpackComponent.owner.model);
				}
			}
		}
		if (!updateOutlines)
		{
			return false;
		}
		foreach (ObjectModel outlinedModel in outlinedModels)
		{
			if (outlinedModel != null && !scannedModels.Contains(outlinedModel))
			{
				outlinedModel.SetDetectorOutline(selected: false);
			}
		}
		HashSet<ObjectModel> hashSet = scannedModels;
		HashSet<ObjectModel> hashSet2 = outlinedModels;
		outlinedModels = hashSet;
		scannedModels = hashSet2;
		scannedModels.Clear();
		return false;
	}

	private static bool IsStudentInField(Unit student, Ray ray, float depth, float slope)
	{
		if (student.DetectorBody.node == null)
		{
			student.CacheDetectorStudent();
		}
		if (PartInField(ref student.DetectorBody, ray, depth, slope) || PartInField(ref student.DetectorHead, ray, depth, slope))
		{
			return true;
		}
		IReadOnlyList<Unit> mountedUnits = MonoSingletonT<UnitManager>.Instance.GetMountedUnits(student.UID);
		for (int i = 0; i < mountedUnits.Count; i++)
		{
			Unit unit = mountedUnits[i];
			if (!unit.isActived || unit.IsDead || unit.backNextFrame || unit.transform == null)
			{
				continue;
			}
			MountingPointDataNet mountingPointNet = unit.GetData<RoleData>().NetData.MountingPointNet;
			if (mountingPointNet.HaveValue && mountingPointNet.MountingUID == student.UID && (mountingPointNet.MountingPoint == EUnitPartType.BackpackWear || CampusCarriedItems.IsCarriedInHand(unit, mountingPointNet.MountingPoint)))
			{
				if (unit.DetectorBody.node == null)
				{
					unit.DetectorBody.Bind(unit.transform);
				}
				if (PartInField(ref unit.DetectorBody, ray, depth, slope))
				{
					return true;
				}
			}
		}
		return false;
	}

	private static bool PartInField(ref Unit.DetectorPart cached, Ray ray, float depth, float slope)
	{
		Transform node = cached.node;
		if (node == null)
		{
			return false;
		}
		if ((object)cached.shape != null && cached.shape == null)
		{
			cached.Bind(node);
		}
		Collider shape = cached.shape;
		if (shape == null || !shape.enabled || shape is MeshCollider { convex: false })
		{
			return InDetectorField(node.position, ray, depth, slope);
		}
		Vector3 center = shape.bounds.center;
		if (InDetectorField(center, ray, depth, slope))
		{
			return true;
		}
		Vector3 point = ray.GetPoint(Mathf.Clamp(Vector3.Dot(center - ray.origin, ray.direction), 0f, depth));
		return InDetectorField(shape.ClosestPoint(point), ray, depth, slope);
	}

	private static bool InDetectorField(Vector3 point, Ray ray, float depth, float slope)
	{
		Vector3 vector = point - ray.origin;
		float num = Vector3.Dot(vector, ray.direction);
		if (num <= 0f || num > depth)
		{
			return false;
		}
		float num2 = num * slope;
		return (vector - ray.direction * num).sqrMagnitude <= num2 * num2;
	}
}
