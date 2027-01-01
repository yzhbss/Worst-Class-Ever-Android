using Cinemachine;
using UnityEngine;

public sealed class TeacherSprintComponent : UnitComponent
{
	private static readonly int SprintHash = Animator.StringToHash("Sprint");

	private static readonly int FirstPersonSprintHash = Animator.StringToHash("FirstPersonSprint");

	private static readonly int FirstPersonSprintEmptyHash = Animator.StringToHash("FirstPersonSprintLayer.Empty");

	private SkillComponent skill;

	private PlayerClimbComponent climb;

	private CameraComponent camera;

	private CharacterObject character;

	private bool sprintHeld;

	private bool sprintToggled;

	private bool wasSprinting;

	private bool energyRejectedForHold;

	private Animator sprintAnimator;

	private bool sprintAnimation;

	private int firstPersonSprintLayer = -1;

	private readonly SprintEnergyAccumulator sprintEnergy = new SprintEnergyAccumulator();

	private float SprintEnergyCostPerSecond => LevelBalanceConfig.GetSprintDrainPerSecond(base.owner);

	private bool ShouldDrainSprintEnergy
	{
		get
		{
			SprintSettings sprint = ConfigManager.PlayerSetting.sprint;
			if (skill != null && sprint.enabled && sprint.energyDrainEnabled && SprintEnergyCostPerSecond > 0f)
			{
				if (sprint.energyDrainOnlyDuringClass)
				{
					return MonoSingletonT<ClassroomManager>.Instance.curState == EClassroomState.Classing;
				}
				return true;
			}
			return false;
		}
	}

	private bool SprintControlAllowed
	{
		get
		{
			InputComponent component = base.owner.GetComponent<InputComponent>();
			int num = base.owner.CurState();
			bool flag = num == 0 || num == 1 || num == 202;
			int num2;
			if (base.owner.isLocalPlayer && skill != null && MonoSingletonT<InputManager>.Instance.CanReadSprint && (sprintToggled || (sprintHeld && MonoSingletonT<InputManager>.Instance.IsSprintHeld)) && ConfigManager.PlayerSetting.sprint.enabled && component != null && component.inputDir.z >= 0f && !component.IsControlLocked)
			{
				PlayerClimbComponent playerClimbComponent = climb;
				if (playerClimbComponent == null || !playerClimbComponent.IsClimbing)
				{
					num2 = ((!base.owner.IsStun) ? 1 : 0);
					goto IL_00c1;
				}
			}
			num2 = 0;
			goto IL_00c1;
			IL_00c1:
			return (byte)((uint)num2 & (flag ? 1u : 0u)) != 0;
		}
	}

	private bool EnergyBlocksSprint
	{
		get
		{
			if (ShouldDrainSprintEnergy && !skill.DebugInfiniteEnergy)
			{
				return skill.currentSkillEnergy <= 0f;
			}
			return false;
		}
	}

	public bool CanSprint
	{
		get
		{
			if (SprintControlAllowed)
			{
				return !EnergyBlocksSprint;
			}
			return false;
		}
	}

	private void ShowInsufficientEnergy()
	{
		if (!energyRejectedForHold)
		{
			energyRejectedForHold = true;
			MonoSingletonT<GameNotifyManager>.Instance.ShowRejected("Unit_Skill_InsufficientEnergy");
		}
	}

	public override void OnActive()
	{
		base.OnActive();
		skill = base.owner.GetComponent<SkillComponent>();
		climb = base.owner.GetComponent<PlayerClimbComponent>();
		camera = base.owner.GetComponent<CameraComponent>();
		if (base.owner.isLocalPlayer)
		{
			MonoSingletonT<InputManager>.Instance.UseInputSuspended += ClearSprintInput;
			MsgCenter.Register<eCmdType, eClickType, float>(100, OnInput);
		}
	}

	private void OnInput(eCmdType command, eClickType click, float holdTime)
	{
		if (command != eCmdType.Sprint)
		{
			return;
		}
		InputManager instance = MonoSingletonT<InputManager>.Instance;
		if (click == eClickType.Down)
		{
			energyRejectedForHold = false;
			if (!SettingManager.HoldGamepadSprint && instance.SprintPressedOnGamepad)
			{
				sprintHeld = false;
				sprintToggled = !sprintToggled && instance.GamepadMovingForward;
				if (sprintToggled && EnergyBlocksSprint)
				{
					ShowInsufficientEnergy();
					sprintToggled = false;
				}
				return;
			}
			sprintToggled = false;
		}
		sprintHeld = (click == eClickType.Down || click == eClickType.Hold) && (SettingManager.HoldGamepadSprint || !instance.SprintPressedOnGamepad);
		if (click == eClickType.Down && SprintControlAllowed && EnergyBlocksSprint)
		{
			ShowInsufficientEnergy();
		}
	}

	private void ClearSprintInput()
	{
		sprintHeld = false;
		sprintToggled = false;
	}

	public override void OnUpdate(float deltaTime)
	{
		base.OnUpdate(deltaTime);
		if (!MonoSingletonT<InputManager>.Instance.IsSprintHeld)
		{
			sprintHeld = false;
			energyRejectedForHold = false;
		}
		if (skill != null && skill.currentSkillEnergy > 0f)
		{
			energyRejectedForHold = false;
		}
		if (wasSprinting && SprintControlAllowed && EnergyBlocksSprint)
		{
			ShowInsufficientEnergy();
		}
		if (sprintToggled && (SettingManager.HoldGamepadSprint || !SprintControlAllowed || !MonoSingletonT<InputManager>.Instance.GamepadMoving || EnergyBlocksSprint))
		{
			sprintToggled = false;
		}
		UpdateSprintEnergy(deltaTime);
		wasSprinting = base.owner.GetComponent<InputComponent>()?.IsActivelySprinting ?? false;
		SetSprintAnimation(wasSprinting);
		UpdateFirstPersonSprintAnimation();
	}

	public override void OnBindObj(ObjectModel obj)
	{
		base.OnBindObj(obj);
		ResetSprintAnimation();
		Animator animator = base.owner.GetComponent<AnimationComponent>()?.animator;
		sprintAnimator = null;
		firstPersonSprintLayer = -1;
		character = obj as CharacterObject;
		if (animator != null && animator.runtimeAnimatorController != null)
		{
			AnimatorControllerParameter[] parameters = animator.parameters;
			foreach (AnimatorControllerParameter animatorControllerParameter in parameters)
			{
				if (animatorControllerParameter.nameHash == SprintHash && animatorControllerParameter.type == AnimatorControllerParameterType.Bool)
				{
					sprintAnimator = animator;
				}
				else if (base.owner.IsTeacher && animatorControllerParameter.nameHash == FirstPersonSprintHash && animatorControllerParameter.type == AnimatorControllerParameterType.Bool)
				{
					firstPersonSprintLayer = animator.GetLayerIndex("FirstPersonSprintLayer");
				}
			}
		}
		ResetSprintAnimation();
	}

	private void SetSprintAnimation(bool running)
	{
		if (!(sprintAnimator == null) && sprintAnimation != running)
		{
			base.owner.GetComponent<AnimationComponent>()?.PlayAnimSync("Sprint", ESyncAnimType.Bool, running ? "true" : "false");
			sprintAnimation = running;
		}
	}

	private void UpdateFirstPersonSprintAnimation()
	{
		if (!(sprintAnimator == null) && firstPersonSprintLayer >= 0)
		{
			bool flag = IsFirstPersonView();
			sprintAnimator.SetLayerWeight(firstPersonSprintLayer, flag ? 1f : 0f);
			sprintAnimator.SetBool(FirstPersonSprintHash, flag && wasSprinting);
		}
	}

	private bool IsFirstPersonView()
	{
		if (!base.IsActive || !base.owner.isLocalPlayer || !base.owner.IsTeacher || base.owner.IsDead || camera == null || camera.isSpectatorView || character == null || character.TargetObj == null)
		{
			return false;
		}
		CinemachineVirtualCamera virtualCamera = camera.VirtualCamera;
		Camera mainCamera = camera.MainCamera;
		if (mainCamera != null && mainCamera.isActiveAndEnabled && virtualCamera != null && virtualCamera.isActiveAndEnabled && virtualCamera.Follow == character.TargetObj.transform && virtualCamera.GetCinemachineComponent<CinemachineHardLockToTarget>() != null)
		{
			return CinemachineCore.Instance.IsLive(virtualCamera);
		}
		return false;
	}

	private void ResetFirstPersonSprintAnimation()
	{
		if (!(sprintAnimator == null) && firstPersonSprintLayer >= 0)
		{
			sprintAnimator.SetBool(FirstPersonSprintHash, value: false);
			sprintAnimator.SetLayerWeight(firstPersonSprintLayer, 0f);
			if (sprintAnimator.isInitialized)
			{
				sprintAnimator.Play(FirstPersonSprintEmptyHash, firstPersonSprintLayer, 0f);
			}
		}
	}

	private void ResetSprintAnimation()
	{
		ResetFirstPersonSprintAnimation();
		if (sprintAnimator != null)
		{
			sprintAnimator.SetBool(SprintHash, value: false);
		}
		sprintAnimation = false;
	}

	public override void OnDisBindObj(ObjectModel obj)
	{
		ResetSprintAnimation();
		sprintAnimator = null;
		firstPersonSprintLayer = -1;
		character = null;
		base.OnDisBindObj(obj);
	}

	private void UpdateSprintEnergy(float deltaTime)
	{
		if (!base.owner.isLocalPlayer || skill == null)
		{
			sprintEnergy.Reset();
			return;
		}
		InputComponent component = base.owner.GetComponent<InputComponent>();
		if (!ShouldDrainSprintEnergy || component == null || !component.IsActivelySprinting)
		{
			float num = sprintEnergy.TakeRemainder();
			if (num > 0f)
			{
				skill.UseSkillEnergy(num);
				if (wasSprinting && EnergyBlocksSprint)
				{
					ShowInsufficientEnergy();
				}
			}
			return;
		}
		sprintEnergy.Accumulate(Mathf.Max(0f, deltaTime), SprintEnergyCostPerSecond);
		double energyTickInterval = ConfigManager.SprintSetting.energyTickInterval;
		float amount;
		while (sprintEnergy.TryTakeTick(energyTickInterval, out amount))
		{
			skill.UseSkillEnergy(amount);
			if (skill.currentSkillEnergy <= 0f && !skill.DebugInfiniteEnergy)
			{
				sprintEnergy.Reset();
				sprintToggled = false;
				component.ChangeRunningState(isRunning: false);
				ShowInsufficientEnergy();
				break;
			}
		}
	}

	public override void OnResetData()
	{
		ClearSprintInput();
		wasSprinting = false;
		energyRejectedForHold = false;
		sprintEnergy.Reset();
		base.owner.GetComponent<InputComponent>()?.ChangeRunningState(isRunning: false);
		SetSprintAnimation(running: false);
		ResetFirstPersonSprintAnimation();
	}

	public override void OnPassive()
	{
		if (MonoSingletonT<InputManager>.IsSingletonActive())
		{
			MonoSingletonT<InputManager>.Instance.UseInputSuspended -= ClearSprintInput;
		}
		MsgCenter.UnRegister(100, this);
		ResetSprintAnimation();
		OnResetData();
		base.OnPassive();
	}

	public override void OnRecycle()
	{
		if (MonoSingletonT<InputManager>.IsSingletonActive())
		{
			MonoSingletonT<InputManager>.Instance.UseInputSuspended -= ClearSprintInput;
		}
		MsgCenter.UnRegister(100, this);
		ClearSprintInput();
		wasSprinting = false;
		energyRejectedForHold = false;
		sprintEnergy.Reset();
		ResetSprintAnimation();
		sprintAnimator = null;
		firstPersonSprintLayer = -1;
		character = null;
		camera = null;
		skill = null;
		climb = null;
		base.owner = null;
		base.OnRecycle();
	}
}
