using System;
using Mirror;
using UnityEngine;

public class SkillComponent : UnitComponent
{
	private PlayerClimbComponent climb;

	public float currentSkillEnergy;

	private bool debugRightSkillNoCooldown;

	private int _currentSelectSkillIndex = -1;

	private Unit _skillTargetUnit;

	private Vector3 targetDirect;

	private float shootSpeed;

	private float effectDura;

	private int usedItemID;

	private bool actOnUnit;

	public bool isSkillActing;

	public Vector3 tempV31;

	public Vector3 tempV32;

	private readonly SprintEnergyAccumulator autoEnergy = new SprintEnergyAccumulator();

	public float energyReduceStartTime;

	public float skillCoolDown;

	private uint lastEraserSequence;

	private float _targetBlurIntensity;

	private float _currentBlurIntensity;

	public bool DebugInfiniteEnergy { get; set; }

	public bool DebugRightSkillNoCooldown
	{
		get
		{
			return debugRightSkillNoCooldown;
		}
		set
		{
			debugRightSkillNoCooldown = value;
			if (value)
			{
				float rightSkillRemaining = (RightSkillDuration = 0f);
				RightSkillRemaining = rightSkillRemaining;
			}
		}
	}

	public bool IsPlaygroundTeacher
	{
		get
		{
			if (base.owner != null && base.owner.IsTeacher && MonoSingletonT<ClassroomManager>.IsSingletonActive())
			{
				return ClassroomManager.IsPlaygroundFloor(MonoSingletonT<ClassroomManager>.Instance.currentFloor);
			}
			return false;
		}
	}

	public bool PauseAutoEnergyConsume { get; set; }

	public float RightSkillRemaining { get; private set; }

	public float RightSkillDuration { get; private set; }

	public float RightSkillCooldown => Mathf.Max(0f, SingletonT<RoomRuleDataManager>.Instance.GetCurrentFloatValue((base.owner.GetComponent<TeacherMeleeComponent>() != null) ? ERoomRuleId.TeacherVerticalCooldown : ERoomRuleId.TeacherEraserCooldown));

	private bool HasInfiniteSkillEnergy
	{
		get
		{
			if (DebugInfiniteEnergy && base.owner.IsTeacher)
			{
				return base.owner.isLocalPlayer;
			}
			return false;
		}
	}

	public bool TryStartRightSkill()
	{
		if (DebugRightSkillNoCooldown)
		{
			return true;
		}
		if (RightSkillRemaining > 0f)
		{
			MonoSingletonT<GameNotifyManager>.Instance.ShowRejected("Tips_SkillCooldown");
			return false;
		}
		RightSkillDuration = RightSkillCooldown;
		RightSkillRemaining = RightSkillDuration;
		return true;
	}

	public void PlayRightFeedback(bool hit)
	{
		if (!base.owner.isLocalPlayer)
		{
			return;
		}
		Camera camera = base.owner.GetComponent<CameraComponent>()?.MainCamera;
		if (camera != null)
		{
			TeacherSwordFeedback teacherSwordFeedback = camera.GetComponent<TeacherSwordFeedback>();
			if (teacherSwordFeedback == null)
			{
				teacherSwordFeedback = camera.gameObject.AddComponent<TeacherSwordFeedback>();
			}
			teacherSwordFeedback.Play(camera, new TeacherSwordShakeSettings(), hit ? SwordShakeKind.VerticalHit : SwordShakeKind.VerticalSwing, hit ? 1.6f : 1.4f);
		}
		CombatFeedbackSetting combatFeedbackSetting = ConfigManager.CombatFeedbackSetting;
		(hit ? combatFeedbackSetting.heavyHit : combatFeedbackSetting.heavySwing).Play();
	}

	private void ThrowEraser()
	{
		if (base.owner.IsDead || base.owner.CurrentCatchUnit != null)
		{
			return;
		}
		InputComponent component = base.owner.GetComponent<InputComponent>();
		if ((component != null && component.IsControlLocked) || ConfigManager.WeaponEffectSetting.eraserProjectilePrefab == null)
		{
			return;
		}
		if (RightSkillRemaining > 0f)
		{
			MonoSingletonT<GameNotifyManager>.Instance.ShowRejected("Tips_SkillCooldown");
			return;
		}
		Camera camera = base.owner.GetComponent<CameraComponent>()?.MainCamera;
		if (!(camera == null) && TryUseAttackEnergy(ERoomRuleId.TeacherEraserEnergyCost) && TryStartRightSkill())
		{
			TeacherSlashFire_C2S teacherSlashFire_C2S = new TeacherSlashFire_C2S
			{
				sequence = TeacherSlashProjectile.NextSequence(),
				eraser = true,
				origin = camera.transform.position,
				direction = camera.transform.forward
			};
			base.owner.GetComponent<AnimationComponent>()?.PlayAnimSync("Throw3");
			PlayRightFeedback(hit: false);
			if (NetRuntime.IsServer)
			{
				MonoSingletonT<RoomManager>.Instance.GetUnitMessageHandler().OnTeacherSlashFire(null, teacherSlashFire_C2S);
				return;
			}
			TeacherSlashProjectile.ApplyFire(CreateEraserShot(teacherSlashFire_C2S));
			MonoSingletonT<RoomManager>.Instance.SendToServer(teacherSlashFire_C2S);
		}
	}

	public void HandleEraserFire(TeacherSlashFire_C2S request)
	{
		if (NetRuntime.IsServer && TryCreateEraserShot(request, out var shot))
		{
			MonoSingletonT<RoomManager>.Instance.GetUnitMessageHandler().RememberTeacherSlashShot(shot);
			TeacherSlashProjectile.ApplyFire(shot);
			MonoSingletonT<RoomManager>.Instance.BroadcastToAllExceptHost(shot);
		}
	}

	private bool TryCreateEraserShot(TeacherSlashFire_C2S request, out TeacherSlashFired_S2C shot)
	{
		shot = default;
		if (!base.owner.IsTeacher || base.owner.IsDead || base.owner.IsStun || base.owner.CurrentCatchUnit != null || base.owner.GetComponent<TeacherMeleeComponent>() != null || !request.eraser || request.sequence == 0 || request.sequence <= lastEraserSequence || !ConfigManager.WeaponEffectSetting.eraserProjectilePrefab || !ConfigManager.WeaponEffectSetting.eraserProjectilePrefab.TryGetComponent<BoxCollider>(out var _) || !SphereSweep.IsFinite(request.origin) || !SphereSweep.IsFinite(request.direction) || request.direction.sqrMagnitude < 0.01f || request.direction.sqrMagnitude > 4f)
		{
			return false;
		}
		lastEraserSequence = request.sequence;
		shot = CreateEraserShot(request);
		return true;
	}

	private TeacherSlashFired_S2C CreateEraserShot(TeacherSlashFire_C2S request)
	{
		return new TeacherSlashFired_S2C
		{
			teacherUID = base.owner.UID,
			sequence = request.sequence,
			eraser = true,
			origin = request.origin,
			direction = request.direction.normalized,
			speed = LevelBalanceConfig.GetEraserThrowSpeed(base.owner),
			range = Mathf.Max(0.1f, ConfigManager.GameSetting.TeacherEraserRange)
		};
	}

	public override void OnActive()
	{
		base.OnActive();
		climb = base.owner.GetComponent<PlayerClimbComponent>();
		DebugRightSkillNoCooldown = false;
		float rightSkillRemaining = (RightSkillDuration = 0f);
		RightSkillRemaining = rightSkillRemaining;
		lastEraserSequence = 0u;
		currentSkillEnergy = ConfigManager.TeacherSetting.maxSkillEnergy;
		autoEnergy.Reset();
		PauseAutoEnergyConsume = false;
		_currentBlurIntensity = 0f;
		_targetBlurIntensity = 0f;
		if (base.owner.isLocalPlayer)
		{
			MsgCenter.Register<eCmdType, eClickType, float>(100, GetCmdInput);
			MonoSingletonT<GameNotifyManager>.Instance.HidePersistentTip("EnergyRecovery");
			MonoSingletonT<SceneManager>.Instance.ChangeThreatBlurIntensity(0f);
		}
	}

	public override void OnPassive()
	{
		DebugInfiniteEnergy = false;
		DebugRightSkillNoCooldown = false;
		autoEnergy.Reset();
		PauseAutoEnergyConsume = false;
		base.OnPassive();
		MsgCenter.UnRegister(100, this);
		_currentBlurIntensity = 0f;
		_targetBlurIntensity = 0f;
		if (base.owner.isLocalPlayer)
		{
			MonoSingletonT<GameNotifyManager>.Instance.HidePersistentTip("EnergyRecovery");
			MonoSingletonT<SceneManager>.Instance.ChangeThreatBlurIntensity(0f);
		}
	}

	public override void OnRecycle()
	{
		base.OnRecycle();
		climb = null;
		DebugRightSkillNoCooldown = false;
		autoEnergy.Reset();
		PauseAutoEnergyConsume = false;
	}

	public override void OnResetData()
	{
		base.OnResetData();
		DebugRightSkillNoCooldown = false;
		float rightSkillRemaining = (RightSkillDuration = 0f);
		RightSkillRemaining = rightSkillRemaining;
		lastEraserSequence = 0u;
		autoEnergy.Reset();
		PauseAutoEnergyConsume = false;
	}

	internal void RecoverBlackboardEnergy(SprintEnergyAccumulator accumulator, float seconds)
	{
		LevelInteractionSetting levelInteractionSetting = ConfigManager.LevelInteractionSetting;
		float costPerSecond = StudentNumBalanceConfig.GetBlackboardEnergyRecoveryPerTick() * (float)Mathf.Clamp(levelInteractionSetting.blackboardEnergyTicksPerSecond, 1, 60) * LevelBalanceConfig.GetBlackboardRecoveryRateMultiplier(base.owner);
		accumulator.Accumulate(seconds, costPerSecond);
		float amount;
		while (accumulator.TryTakeTick(levelInteractionSetting.blackboardEnergyTickInterval, out amount))
		{
			AddSkillEnergy(amount);
		}
	}

	public void AddSkillEnergy(float count)
	{
		currentSkillEnergy += count;
		currentSkillEnergy = Math.Min(ConfigManager.TeacherSetting.maxSkillEnergy, currentSkillEnergy);
		if (climb != null)
		{
			base.owner.GetComponent<MountainStaminaComponent>()?.OnTeacherEnergyRestored(count);
		}
		RefreshEnergyState();
		if (base.owner.isLocalPlayer)
		{
			MsgCenter.Broadcast(MsgID.OnSkillEnergyChanged);
		}
	}

	public bool TryUseAttackEnergy(ERoomRuleId costRule)
	{
		if (MonoSingletonT<ClassroomManager>.Instance.curState != EClassroomState.Classing || HasInfiniteSkillEnergy)
		{
			return true;
		}
		float currentFloatValue = SingletonT<RoomRuleDataManager>.Instance.GetCurrentFloatValue(costRule);
		if (UseSkillEnergy(Math.Max(0f, currentFloatValue)))
		{
			return true;
		}
		MonoSingletonT<GameNotifyManager>.Instance.ShowRejected("Unit_Skill_InsufficientEnergy");
		return false;
	}

	public bool UseSkillEnergy(float count)
	{
		if (HasInfiniteSkillEnergy)
		{
			return true;
		}
		if (currentSkillEnergy <= 0f)
		{
			return false;
		}
		currentSkillEnergy -= count;
		currentSkillEnergy = Math.Max(0f, currentSkillEnergy);
		if (base.owner.isLocalPlayer)
		{
			MsgCenter.Broadcast(MsgID.OnSkillEnergyChanged);
		}
		RefreshEnergyState();
		return true;
	}

	public bool CheckCatchEnergy()
	{
		if (currentSkillEnergy > 0f || (DebugInfiniteEnergy && base.owner.IsTeacher && base.owner.isLocalPlayer))
		{
			return true;
		}
		MonoSingletonT<GameNotifyManager>.Instance.ShowRejected("Unit_Skill_InsufficientEnergy");
		return false;
	}

	public void RefreshEnergyState()
	{
		if (!base.owner.isLocalPlayer)
		{
			return;
		}
		if (MonoSingletonT<ClassroomManager>.Instance.curState == EClassroomState.Classing)
		{
			PlayerClimbComponent playerClimbComponent = climb;
			if (playerClimbComponent == null || !playerClimbComponent.IsClimbing)
			{
				_targetBlurIntensity = ((currentSkillEnergy <= 10f) ? 1f : 0f);
				if (!base.owner.isLocalPlayer || !base.owner.IsTeacher)
				{
					return;
				}
				if (currentSkillEnergy < 8f)
				{
					if (!MonoSingletonT<GameNotifyManager>.Instance.IsPersistentTipActive("EnergyRecovery"))
					{
						MonoSingletonT<GameNotifyManager>.Instance.ShowPersistentTip("EnergyRecovery", SingletonT<LocalizationMgr>.Instance.GetText("Unit_Skill_EnergyRecovery"));
					}
				}
				else if (currentSkillEnergy > 20f)
				{
					MonoSingletonT<GameNotifyManager>.Instance.HidePersistentTip("EnergyRecovery");
				}
				return;
			}
		}
		_targetBlurIntensity = 0f;
		if (base.owner.isLocalPlayer)
		{
			MonoSingletonT<GameNotifyManager>.Instance.HidePersistentTip("EnergyRecovery");
		}
	}

	private void GetCmdInput(eCmdType cmdType, eClickType clickType, float holdTime)
	{
		if ((base.owner.GetComponent<StudentItemUseComponent>()?.currentHoldUnit?.GetComponent<ExamAnswerItemComponent>() != null && (cmdType == eCmdType.UseItem || cmdType == eCmdType.UseItem2 || cmdType == eCmdType.ThrowItem)) || base.owner.IsStun || !base.owner.isLocalPlayer || ((cmdType == eCmdType.UseItem || cmdType == eCmdType.UseItem2) && base.owner.GetComponent<TeacherMeleeComponent>() != null))
		{
			return;
		}
		if (base.owner.CurrentCatchUnit != null && cmdType == eCmdType.UseItem)
		{
			if (clickType == eClickType.Down)
			{
				MonoSingletonT<GameNotifyManager>.Instance.ShowRejected("Tips_PutStudentDown");
			}
			return;
		}
		switch (cmdType)
		{
		case eCmdType.UseItem:
			if (clickType == eClickType.Down)
			{
				DealSkillEffect();
			}
			break;
		case eCmdType.UseItem2:
			if (clickType == eClickType.Down && base.owner.IsTeacher)
			{
				ThrowEraser();
			}
			break;
		case eCmdType.ThrowItem:
			if (clickType == eClickType.Down)
			{
				DropStudent();
			}
			break;
		}
	}

	private void TryEquipSkill(int slotIndex)
	{
		if (slotIndex != 1 && slotIndex != 2)
		{
			if (_currentSelectSkillIndex == slotIndex)
			{
				_currentSelectSkillIndex = -1;
			}
			else
			{
				_currentSelectSkillIndex = slotIndex;
			}
			MsgCenter.Broadcast(MsgID.OnSelectedSkill, _currentSelectSkillIndex);
		}
	}

	public override void OnUpdate(float iDt)
	{
		base.OnUpdate(iDt);
		RightSkillRemaining = Mathf.Max(0f, RightSkillRemaining - iDt);
		if (!base.owner.isLocalPlayer)
		{
			return;
		}
		if (base.owner.isLocalPlayer && base.owner.IsTeacher)
		{
			RefreshEnergyState();
		}
		if (_currentSelectSkillIndex != -1)
		{
			_skillTargetUnit = MonoSingletonT<TargetManager>.Instance.SearchSkillTarget(out var _);
		}
		else
		{
			_skillTargetUnit = null;
		}
		if (MonoSingletonT<ClassroomManager>.Instance.curState == EClassroomState.Classing)
		{
			PlayerClimbComponent playerClimbComponent = climb;
			if (playerClimbComponent == null || !playerClimbComponent.IsClimbing)
			{
				DrainNormalEnergy(iDt);
			}
		}
		if (skillCoolDown > 0f)
		{
			skillCoolDown -= iDt;
		}
		if (!Mathf.Approximately(_currentBlurIntensity, _targetBlurIntensity))
		{
			if (MonoSingletonT<ClassroomManager>.Instance.curState == EClassroomState.Classing)
			{
				_currentBlurIntensity = Mathf.MoveTowards(_currentBlurIntensity, _targetBlurIntensity, iDt);
				MonoSingletonT<SceneManager>.Instance.ChangeThreatBlurIntensity(_currentBlurIntensity);
			}
			else
			{
				_currentBlurIntensity = 0f;
				_targetBlurIntensity = 0f;
				MonoSingletonT<SceneManager>.Instance.ChangeThreatBlurIntensity(_currentBlurIntensity);
			}
		}
	}

	private void DrainNormalEnergy(float seconds)
	{
		if (!(seconds <= 0f) && !PauseAutoEnergyConsume)
		{
			float rate = StudentNumBalanceConfig.GetTeacherEnergyDrainPerTick() * (float)Mathf.Clamp(ConfigManager.TeacherSetting.energyDrainTicksPerSecond, 1, 60) * LevelBalanceConfig.GetPassiveDrainMultiplier(base.owner);
			DrainEnergyOverTime(seconds, rate);
		}
	}

	private void DrainEnergyOverTime(float seconds, float rate)
	{
		autoEnergy.Accumulate(seconds, rate);
		float amount;
		while (autoEnergy.TryTakeTick(ConfigManager.TeacherSetting.energyDrainTickInterval, out amount))
		{
			UseSkillEnergy(amount);
		}
	}

	private void DealSkillEffect()
	{
		if (!(skillCoolDown > 0f) && DealChalkEffect())
		{
			skillCoolDown = Mathf.Max(0f, SingletonT<RoomRuleDataManager>.Instance.GetCurrentFloatValue(ERoomRuleId.UseFBCD));
		}
	}

	public bool DealChalkEffect()
	{
		if (base.owner.CurrentCatchUnit != null)
		{
			return false;
		}
		if (!TryUseAttackEnergy(ERoomRuleId.TeacherFBXHTI))
		{
			return false;
		}
		return ShootChalk(4002, LevelBalanceConfig.GetChalkThrowSpeed(base.owner), ConfigManager.TeacherSetting.chalkLifetime);
	}

	public bool ShootChalk(int fuID, float speed, float duration)
	{
		base.owner.GetComponent<AnimationComponent>()?.PlayAnimSync("Throw3");
		Camera camera = base.owner.GetComponent<CameraComponent>()?.MainCamera;
		if (base.owner.transform == null || camera == null)
		{
			return false;
		}
		Vector3 position = camera.transform.position;
		Ray ray = camera.ScreenPointToRay(new Vector3((float)Screen.width / 2f, (float)Screen.height / 2f, 0f));
		Vector3 normalized = ((Physics.Raycast(ray, out var hitInfo, ConfigManager.GameSetting.TeacherChalkAimRayDistance, ConstantDefine.MouseAimMask, QueryTriggerInteraction.Ignore) ? hitInfo.point : ray.GetPoint(200f)) - position).normalized;
		targetDirect = normalized;
		shootSpeed = speed;
		effectDura = duration;
		Unit unit = MonoSingletonT<UnitManager>.Instance.CreateCommonUnitDirectly(fuID, position, Vector3.zero, OnRefAction);
		if (unit == null)
		{
			return false;
		}
		if (base.owner.isLocalPlayer)
		{
			ConfigManager.CombatFeedbackSetting.lightThrow.Play();
		}
		unit?.GetComponent<ProjectileComponent>()?.TrackChalkAchievement(base.owner.UID);
		PlaySoundRequest request = new PlaySoundRequest
		{
			AudioName = AudioEvents.sfx_ChalkThrow_sfx,
			IsTrickVoice = false,
			PlaySoundType = EPlaySoundType.OneShoot,
			Position = base.owner.Position,
			UserUID = base.owner.UID
		};
		MonoSingletonT<AudioManager>.Instance.PlayOneShot(AudioEvents.sfx_ChalkThrow_sfx, base.owner.Position, request);
		return true;
	}

	private void OnRefAction(ref UnitDataNet arg)
	{
		arg.CreaterUID = base.owner.UID;
		arg.ShootForward = targetDirect;
		arg.ShootSpeed = shootSpeed;
		arg.EffectDuration = effectDura;
		arg.IgnoreSync = true;
	}

	public void DealCallEffect()
	{
		if (_skillTargetUnit == null)
		{
			DebugUtil.LogI("无目标");
		}
		else if (!isSkillActing && UseSkillEnergy(ConfigManager.TeacherSetting.callEnergyCost))
		{
			if (DebugUtil.IsLogEnabled)
			{
				DebugUtil.LogI($"对目标{_skillTargetUnit.UID}使用技能{_currentSelectSkillIndex}");
			}
			isSkillActing = true;
			UseSkillMessageRequest_C2S useSkillMessageRequest_C2S = new UseSkillMessageRequest_C2S
			{
				skillID = _currentSelectSkillIndex,
				targetUID = _skillTargetUnit.UID,
				userUID = base.owner.UID
			};
			if (MonoSingletonT<NetManager>.Instance.IsHost())
			{
				NetworkConnectionToClient connectByPlayerUID = MonoSingletonT<RoomManager>.Instance.GetConnectByPlayerUID(MonoSingletonT<UnitManager>.Instance.localPlayerUID);
				MonoSingletonT<RoomManager>.Instance.GetSkillMessageHandler().OnUseSkillMessageRequest(connectByPlayerUID, useSkillMessageRequest_C2S);
			}
			else
			{
				MonoSingletonT<RoomManager>.Instance.SendToServer(useSkillMessageRequest_C2S);
			}
		}
	}

	public void DealArrestEffect()
	{
		if (base.owner.IsStun)
		{
			return;
		}
		if (_skillTargetUnit == null)
		{
			DebugUtil.LogI("无目标");
		}
		else
		{
			if (base.owner.CurrentCatchUnit != null)
			{
				return;
			}
			tempV31 = base.owner.Position;
			tempV32 = _skillTargetUnit.Position;
			tempV31.y = 0f;
			tempV32.y = 0f;
			if (!(Vector3.Distance(tempV32, tempV31) > ConfigManager.TeacherSetting.arrestDistance) && CheckCatchEnergy())
			{
				if (DebugUtil.IsLogEnabled)
				{
					DebugUtil.LogI($"对目标{_skillTargetUnit.UID}使用技能{_currentSelectSkillIndex}");
				}
				UseSkillMessageRequest_C2S useSkillMessageRequest_C2S = new UseSkillMessageRequest_C2S
				{
					skillID = _currentSelectSkillIndex,
					targetUID = _skillTargetUnit.UID,
					userUID = base.owner.UID
				};
				if (MonoSingletonT<NetManager>.Instance.IsHost())
				{
					NetworkConnectionToClient connectByPlayerUID = MonoSingletonT<RoomManager>.Instance.GetConnectByPlayerUID(MonoSingletonT<UnitManager>.Instance.localPlayerUID);
					MonoSingletonT<RoomManager>.Instance.GetSkillMessageHandler().OnUseSkillMessageRequest(connectByPlayerUID, useSkillMessageRequest_C2S);
				}
				else
				{
					MonoSingletonT<RoomManager>.Instance.SendToServer(useSkillMessageRequest_C2S);
				}
			}
		}
	}

	public void DropStudent()
	{
		CatchComponent component = base.owner.GetComponent<CatchComponent>();
		if ((!base.owner.isLocalPlayer || component == null || component.CanReleaseOrBindStudent) && component != null && component.catchedUnitUID != 0L)
		{
			if (base.owner.isLocalPlayer)
			{
				component.LocalDropRequested = true;
			}
			StudentReleaseMessageRequest_C2S studentReleaseMessageRequest_C2S = new StudentReleaseMessageRequest_C2S
			{
				teacherRequestedDrop = base.owner.isLocalPlayer,
				teacherUID = base.owner.UID,
				studentUID = component.catchedUnitUID,
				pillarUID = 0uL
			};
			if (MonoSingletonT<NetManager>.Instance.IsHost())
			{
				NetworkConnectionToClient connectByPlayerUID = MonoSingletonT<RoomManager>.Instance.GetConnectByPlayerUID(MonoSingletonT<UnitManager>.Instance.localPlayerUID);
				MonoSingletonT<RoomManager>.Instance.GetSkillMessageHandler().OnStudentReleaseMessageRequest(connectByPlayerUID, studentReleaseMessageRequest_C2S);
			}
			else
			{
				MonoSingletonT<RoomManager>.Instance.SendToServer(studentReleaseMessageRequest_C2S);
			}
		}
	}
}
