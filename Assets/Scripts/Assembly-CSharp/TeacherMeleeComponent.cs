using UnityEngine;
using cfg;

public sealed class TeacherMeleeComponent : UnitComponent
{
	private Unit teacher;

	private SkillComponent skill;

	private TeacherMeleeConfig config;

	private Transform sword;

	private Vector3 swordPosition;

	private Vector3 swordScale;

	private Quaternion swordRotation;

	private bool swordActive;

	private GameObject feedbackObject;

	private TeacherSwordFeedback feedback;

	private bool attacking;

	private bool vertical;

	private bool launched;

	private bool swingFeedbackPlayed;

	private float elapsed;

	private float windup;

	private float swing;

	private float recovery;

	private float releaseTime;

	private float hitPauseRemaining;

	private float attackCooldownRemaining;

	private uint lastServerSequence;

	private TeacherSwordTiming attackTiming;

	private TeacherSwordSettings Settings => config?.settings;

	public bool CanAttack
	{
		get
		{
			TeacherSwordSettings settings = Settings;
			if (settings != null && settings.enabled && sword != null)
			{
				return feedback != null;
			}
			return false;
		}
	}

	private bool ControlBlocked
	{
		get
		{
			if (teacher != null && !teacher.IsDead && !teacher.IsStun && teacher.CurrentCatchUnit == null)
			{
				return teacher.GetComponent<InputComponent>()?.IsControlLocked ?? false;
			}
			return true;
		}
	}

	public override void OnActive()
	{
		base.OnActive();
		teacher = base.owner;
		skill = base.owner.GetComponent<SkillComponent>();
		if (base.owner.isLocalPlayer)
		{
			MsgCenter.Register<eCmdType, eClickType, float>(100, OnInput);
		}
	}

	public override void OnBindObj(ObjectModel obj)
	{
		base.OnBindObj(obj);
		ClearModel();
		config = obj.GetComponent<TeacherMeleeConfig>();
		sword = base.owner.GetPartRoot(EUnitPartType.Sword);
		if (!(sword == null) && base.owner.isLocalPlayer)
		{
			swordPosition = sword.localPosition;
			swordRotation = sword.localRotation;
			swordScale = sword.localScale;
			swordActive = sword.gameObject.activeSelf;
			if (Settings != null)
			{
				feedbackObject = new GameObject("Teacher Slash Feedback");
				feedbackObject.transform.SetParent(base.owner.transform, worldPositionStays: false);
				feedback = feedbackObject.AddComponent<TeacherSwordFeedback>();
			}
		}
	}

	private void OnInput(eCmdType command, eClickType click, float holdTime)
	{
		if (click == eClickType.Down && (command == eCmdType.UseItem || command == eCmdType.UseItem2) && base.owner.GetComponent<StudentItemUseComponent>()?.currentHoldUnit?.GetComponent<ExamAnswerItemComponent>() == null)
		{
			if (base.owner.CurrentCatchUnit != null)
			{
				MonoSingletonT<GameNotifyManager>.Instance.ShowRejected("Tips_PutStudentDown");
			}
			else
			{
				TryAttack(command == eCmdType.UseItem2);
			}
		}
	}

	public void TryAttack(bool isVertical)
	{
		if ((!ControlBlocked && teacher.isLocalPlayer) & isVertical)
		{
			SkillComponent skillComponent = skill;
			if (skillComponent != null && skillComponent.RightSkillRemaining > 0f)
			{
				MonoSingletonT<GameNotifyManager>.Instance.ShowRejected("Tips_SkillCooldown");
				return;
			}
		}
		if (ControlBlocked || !teacher.isLocalPlayer || attacking || (!isVertical && attackCooldownRemaining > 0f) || !CanAttack || skill == null || ConfigManager.WeaponEffectSetting.slashProjectilePrefab == null)
		{
			return;
		}
		ERoomRuleId costRule = (isVertical ? ERoomRuleId.TeacherVerticalEnergyCost : ERoomRuleId.TeacherHorizontalEnergyCost);
		if (!skill.TryUseAttackEnergy(costRule))
		{
			return;
		}
		if (isVertical)
		{
			if (!skill.TryStartRightSkill())
			{
				return;
			}
		}
		else
		{
			attackCooldownRemaining = Mathf.Max(0f, SingletonT<RoomRuleDataManager>.Instance.GetCurrentFloatValue(ERoomRuleId.UseSwordCD));
		}
		vertical = isVertical;
		attackTiming = (vertical ? Settings.vertical : Settings.horizontal);
		GameSetting gameSetting = ConfigManager.GameSetting;
		windup = Mathf.Max(0f, vertical ? gameSetting.TeacherSlashVerticalWindup : gameSetting.TeacherSlashHorizontalWindup);
		swing = Mathf.Max(0.01f, vertical ? gameSetting.TeacherSlashVerticalSwing : gameSetting.TeacherSlashHorizontalSwing);
		recovery = Mathf.Max(0f, vertical ? gameSetting.TeacherSlashVerticalRecovery : gameSetting.TeacherSlashHorizontalRecovery);
		releaseTime = windup + swing * Mathf.Clamp01(vertical ? gameSetting.TeacherSlashVerticalReleaseFrame : gameSetting.TeacherSlashHorizontalReleaseFrame);
		elapsed = (hitPauseRemaining = 0f);
		launched = (swingFeedbackPlayed = false);
		attacking = true;
		teacher.GetComponent<AnimationComponent>()?.PlayAnimSync(vertical ? "Throw2" : "Throw1");
	}

	public override void OnUpdate(float deltaTime)
	{
		attackCooldownRemaining = Mathf.Max(0f, attackCooldownRemaining - deltaTime);
		if (teacher == null || !teacher.isLocalPlayer || !CanAttack)
		{
			return;
		}
		if (ControlBlocked || skill == null)
		{
			attacking = false;
			hitPauseRemaining = 0f;
			feedback.Clear();
			sword.gameObject.SetActive(value: false);
			return;
		}
		sword.gameObject.SetActive(value: true);
		if (hitPauseRemaining > 0f)
		{
			hitPauseRemaining = Mathf.Max(0f, hitPauseRemaining - Time.unscaledDeltaTime);
			return;
		}
		if (attacking)
		{
			elapsed += deltaTime;
			if (!swingFeedbackPlayed && elapsed >= releaseTime)
			{
				swingFeedbackPlayed = true;
				PlayShake(vertical, isHit: false);
			}
			if (!launched && elapsed >= releaseTime)
			{
				launched = true;
				Launch();
			}
			if (elapsed >= windup + swing + recovery)
			{
				attacking = false;
			}
		}
		PoseSword();
	}

	private void Launch()
	{
		Camera camera = teacher.GetComponent<CameraComponent>()?.MainCamera;
		Vector3 origin = ((camera != null) ? camera.transform.position : (teacher.Position + Vector3.up * ConfigManager.TeacherSetting.meleeHeight));
		Vector3 vector5 = ((camera != null) ? camera.transform.forward : teacher.transform.forward);
		GameSetting gameSetting = ConfigManager.GameSetting;
		WeaponEffectSetting weaponEffectSetting = ConfigManager.WeaponEffectSetting;
		float b = (vertical ? weaponEffectSetting.verticalSlashLaunchForwardOffset : weaponEffectSetting.horizontalSlashLaunchForwardOffset);
		origin += vector5 * Mathf.Max(0f, b);
		if (!vertical)
		{
			Vector3 vector6 = ((camera != null) ? camera.transform.up : Vector3.up);
			origin -= vector6 * Mathf.Max(0f, weaponEffectSetting.horizontalSlashLaunchDrop);
		}
		else
		{
			Vector3 vector7 = ((camera != null) ? camera.transform.right : teacher.transform.right);
			origin += vector7 * Mathf.Max(0f, gameSetting.TeacherSlashVerticalLaunchSideOffset);
		}
		TeacherSlashFire_C2S teacherSlashFire_C2S = new TeacherSlashFire_C2S
		{
			sequence = TeacherSlashProjectile.NextSequence(),
			vertical = vertical,
			origin = origin,
			direction = vector5
		};
		if (NetRuntime.IsServer)
		{
			MonoSingletonT<RoomManager>.Instance.GetUnitMessageHandler().OnTeacherSlashFire(null, teacherSlashFire_C2S);
			return;
		}
		TeacherSlashProjectile.ApplyFire(CreateShot(teacherSlashFire_C2S));
		MonoSingletonT<RoomManager>.Instance.SendToServer(teacherSlashFire_C2S);
	}

	public void HandleSlashFire(TeacherSlashFire_C2S request)
	{
		if (NetRuntime.IsServer && !ControlBlocked)
		{
			TeacherSwordSettings settings = Settings;
			if (settings != null && settings.enabled && !(sword == null) && !request.eraser && request.sequence != 0 && request.sequence > lastServerSequence && SphereSweep.IsFinite(request.origin) && SphereSweep.IsFinite(request.direction) && !((request.origin - teacher.Position).sqrMagnitude > 25f) && !(request.direction.sqrMagnitude < 0.01f) && !(request.direction.sqrMagnitude > 4f) && !(ConfigManager.WeaponEffectSetting.slashProjectilePrefab == null) && (!request.vertical || skill != null))
			{
				lastServerSequence = request.sequence;
				TeacherSlashFired_S2C teacherSlashFired_S2C = CreateShot(request);
				MonoSingletonT<RoomManager>.Instance.GetUnitMessageHandler().RememberTeacherSlashShot(teacherSlashFired_S2C);
				TeacherSlashProjectile.ApplyFire(teacherSlashFired_S2C);
				MonoSingletonT<RoomManager>.Instance.BroadcastToAllExceptHost(teacherSlashFired_S2C);
			}
		}
	}

	private TeacherSlashFired_S2C CreateShot(TeacherSlashFire_C2S request)
	{
		GameSetting gameSetting = ConfigManager.GameSetting;
		WeaponEffectSetting weaponEffectSetting = ConfigManager.WeaponEffectSetting;
		vector3 teacherSlashVerticalBoxSize = gameSetting.TeacherSlashVerticalBoxSize;
		Vector3 rhs = (request.vertical ? new Vector3(teacherSlashVerticalBoxSize.X, teacherSlashVerticalBoxSize.Y, teacherSlashVerticalBoxSize.Z) : weaponEffectSetting.horizontalSlashBoxSize);
		return new TeacherSlashFired_S2C
		{
			teacherUID = teacher.UID,
			sequence = request.sequence,
			vertical = request.vertical,
			origin = request.origin,
			direction = TeacherSlashProjectile.Aim(request.direction, teacher.transform.forward, request.vertical, weaponEffectSetting.horizontalSlashMaxPitch),
			speed = Mathf.Max(0.1f, request.vertical ? gameSetting.TeacherSlashVerticalSpeed : weaponEffectSetting.horizontalSlashSpeed),
			range = Mathf.Max(0.1f, request.vertical ? gameSetting.TeacherSlashVerticalRange : weaponEffectSetting.horizontalSlashRange),
			boxSize = Vector3.Max(Vector3.one * 0.01f, rhs)
		};
	}

	public void OnSlashHit(bool isVertical)
	{
		if (teacher != null && teacher.isLocalPlayer && CanAttack && !ControlBlocked)
		{
			PlayShake(isVertical, isHit: true);
			if ((isVertical ? Settings.verticalFeedback : Settings.horizontalFeedback).hitPauseEnabled)
			{
				hitPauseRemaining = Mathf.Clamp(ConfigManager.CombatFeedbackSetting.hitPause, 0f, 0.2f);
			}
		}
	}

	private void PlayShake(bool isVertical, bool isHit)
	{
		TeacherSwordFeedbackSettings teacherSwordFeedbackSettings = (isVertical ? Settings.verticalFeedback : Settings.horizontalFeedback);
		SwordShakeKind kind = ((!isVertical) ? (isHit ? SwordShakeKind.HorizontalHit : SwordShakeKind.HorizontalSwing) : (isHit ? SwordShakeKind.VerticalHit : SwordShakeKind.VerticalSwing));
		if (isVertical)
		{
			skill.PlayRightFeedback(isHit);
			return;
		}
		feedback.Play(teacher.GetComponent<CameraComponent>()?.MainCamera, isHit ? teacherSwordFeedbackSettings.hitShake : teacherSwordFeedbackSettings.swingShake, kind);
		CombatFeedbackSetting combatFeedbackSetting = ConfigManager.CombatFeedbackSetting;
		(isHit ? combatFeedbackSetting.horizontalHit : combatFeedbackSetting.horizontalSwing).Play();
	}

	private static float Progress(AnimationCurve curve, float time)
	{
		time = Mathf.Clamp01(time);
		if (time <= 0f || time >= 1f)
		{
			return time;
		}
		if (curve != null && curve.length != 0)
		{
			return Mathf.Clamp01(curve.Evaluate(time));
		}
		return time;
	}

	private void PoseSword()
	{
		Camera camera = teacher.GetComponent<CameraComponent>()?.MainCamera;
		Quaternion quaternion = Quaternion.LookRotation(TeacherSlashProjectile.Aim((camera != null) ? camera.transform.forward : teacher.transform.forward, maxPitch: ConfigManager.WeaponEffectSetting.horizontalSlashMaxPitch, fallback: teacher.transform.forward, vertical: vertical), Vector3.up);
		Quaternion quaternion2 = ((camera != null) ? camera.transform.rotation : quaternion) * Quaternion.Euler(-25f, 35f, 0f);
		Vector3 vector5 = teacher.Position + Vector3.up * (ConfigManager.TeacherSetting.meleeHeight + ConfigManager.TeacherSetting.meleeHeightOffset);
		Vector3 a = ((camera != null) ? camera.transform.TransformPoint(Settings.idleCameraOffset) : vector5);
		Quaternion rotation = quaternion2;
		float t = 0f;
		if (attacking)
		{
			Quaternion b = quaternion * (vertical ? Quaternion.Euler(-100f, 0f, 0f) : Quaternion.Euler(0f, -75f, 0f));
			Quaternion a2 = quaternion * (vertical ? Quaternion.Euler(80f, 0f, 0f) : Quaternion.Euler(0f, 75f, 0f));
			if (elapsed < windup)
			{
				t = Progress(attackTiming.windupCurve, elapsed / windup);
				rotation = Quaternion.Slerp(quaternion2, b, t);
			}
			else if (elapsed < windup + swing)
			{
				t = 1f;
				float t2 = Progress(attackTiming.swingCurve, (elapsed - windup) / swing);
				rotation = quaternion * (vertical ? Quaternion.Euler(Mathf.Lerp(-100f, 80f, t2), 0f, 0f) : Quaternion.Euler(0f, Mathf.Lerp(-75f, 75f, t2), 0f));
			}
			else
			{
				float num = Progress(attackTiming.recoveryCurve, (recovery > 0f) ? ((elapsed - windup - swing) / recovery) : 1f);
				t = 1f - num;
				rotation = Quaternion.Slerp(a2, quaternion2, num);
			}
		}
		sword.SetPositionAndRotation(Vector3.Lerp(a, vector5, t), rotation);
		sword.localScale = swordScale;
	}

	public override void OnResetData()
	{
		attacking = (launched = (swingFeedbackPlayed = false));
		elapsed = (hitPauseRemaining = (attackCooldownRemaining = 0f));
		lastServerSequence = 0u;
		feedback?.Clear();
		if (sword != null && base.owner.isLocalPlayer)
		{
			sword.localPosition = swordPosition;
			sword.localRotation = swordRotation;
			sword.localScale = swordScale;
			sword.gameObject.SetActive(swordActive);
		}
	}

	public override void OnPassive()
	{
		MsgCenter.UnRegister(100, this);
		OnResetData();
		base.OnPassive();
	}

	private void ClearModel()
	{
		OnResetData();
		if (feedbackObject != null)
		{
			feedbackObject.SetActive(value: false);
			Object.Destroy(feedbackObject);
		}
		feedbackObject = null;
		feedback = null;
		sword = null;
		config = null;
	}

	public override void OnDisBindObj(ObjectModel obj)
	{
		ClearModel();
		base.OnDisBindObj(obj);
	}

	public override void OnRecycle()
	{
		MsgCenter.UnRegister(100, this);
		ClearModel();
		teacher = null;
		skill = null;
		base.owner = null;
		base.OnRecycle();
	}
}
