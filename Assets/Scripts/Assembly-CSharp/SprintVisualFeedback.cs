using System;
using UnityEngine;

[DefaultExecutionOrder(30000)]
public sealed class SprintVisualFeedback : MonoBehaviour
{
	private Unit unit;

	private InputComponent input;

	private ForceComponent force;

	private PlayerSpeedBoostComponent speedBoost;

	private Camera renderCamera;

	private bool wasTeacherSprinting;

	private bool wasOnRunway;

	private float screenAlpha;

	private float cameraMotionAlpha;

	private float clock;

	private float bobPhase;

	private float pulseStartedAt = float.NegativeInfinity;

	private float entryPulseMultiplier = 1f;

	private bool colaEntryPulse;

	private double lastSpeedBoostEndsAt;

	private Vector3 motionOffset;

	private Vector3 motionAngles;

	[SerializeField]
	private bool movingSprint;

	[SerializeField]
	private float actualHorizontalSpeed;

	[SerializeField]
	private float currentEntryPulse;

	private SprintSettings Settings => ConfigManager.PlayerSetting.sprint;

	public void Initialize(Unit owner, InputComponent inputComponent)
	{
		unit = owner;
		input = inputComponent;
		force = owner.GetComponent<ForceComponent>();
		speedBoost = owner.GetComponent<PlayerSpeedBoostComponent>();
	}

	private void OnEnable()
	{
		CameraCtr.CollectRenderMotion += CollectMotion;
	}

	private void CollectMotion(Camera camera, ref Vector3 offset, ref Vector3 angles)
	{
		if (!(camera != renderCamera))
		{
			offset += motionOffset;
			angles += motionAngles;
		}
	}

	private void LateUpdate()
	{
		motionOffset = (motionAngles = Vector3.zero);
		if (unit == null || input == null)
		{
			return;
		}
		SprintSettings settings = Settings;
		CameraComponent component = unit.GetComponent<CameraComponent>();
		Camera camera = component?.MainCamera;
		Vector3 vector = ((force != null) ? force.Velocity : Vector3.zero);
		vector.y = 0f;
		actualHorizontalSpeed = vector.magnitude;
		bool flag = (movingSprint = input.IsActivelySprinting);
		int num = unit.CurState();
		bool flag2 = num == 0 || num == 1;
		bool flag3 = unit.GetComponent<StudentCrawlComponent>()?.IsCrawling ?? false;
		int num2;
		if (unit.isLocalPlayer && settings.enabled)
		{
			PlayerSpeedBoostComponent playerSpeedBoostComponent = speedBoost;
			num2 = ((playerSpeedBoostComponent != null && playerSpeedBoostComponent.ActiveBonus > 0f) ? 1 : 0);
		}
		else
		{
			num2 = 0;
		}
		int num3;
		int num4;
		if (((uint)num2 & (flag2 ? 1u : 0u)) != 0 && !unit.IsDead && !unit.IsStun && !input.IsControlLocked && component != null && !component.isSpectatorView && input.inputDir.sqrMagnitude > 0.001f)
		{
			num3 = ((actualHorizontalSpeed > Mathf.Max(0.01f, ConfigManager.SprintSetting.visualMinSpeed)) ? 1 : 0);
			if (num3 != 0)
			{
				num4 = ((!flag3) ? 1 : 0);
				goto IL_0171;
			}
		}
		else
		{
			num3 = 0;
		}
		num4 = 0;
		goto IL_0171;
		IL_0171:
		bool flag4 = (byte)num4 != 0;
		bool num5 = (num3 != 0 && unit.IsStudent) & flag3;
		movingSprint |= flag4;
		bool flag5 = unit.GetComponent<PlayerRunwayComponent>()?.IsOnRunway ?? false;
		bool flag6 = unit.GetComponent<SkillComponent>()?.IsPlaygroundTeacher ?? false;
		bool flag7 = ((((settings.enabled && (unit.IsStudent | flag6)) & flag2) && !unit.IsDead && !unit.IsStun && component != null && !component.isSpectatorView) & flag5) && !flag3 && actualHorizontalSpeed > Mathf.Max(0.01f, ConfigManager.SprintSetting.visualMinSpeed);
		if (renderCamera != camera)
		{
			SprintScreenEffect.Clear(renderCamera);
			renderCamera = camera;
			cameraMotionAlpha = 0f;
			wasTeacherSprinting = false;
		}
		float unscaledDeltaTime = Time.unscaledDeltaTime;
		bool flag8 = unit.isLocalPlayer && !unit.IsDead && component != null && !component.isSpectatorView;
		double num6 = speedBoost?.EndsAt ?? 0.0;
		int num7;
		if ((num6 != lastSpeedBoostEndsAt) & flag8)
		{
			PlayerSpeedBoostComponent playerSpeedBoostComponent2 = speedBoost;
			num7 = ((playerSpeedBoostComponent2 != null && playerSpeedBoostComponent2.ActiveBonus > 0f) ? 1 : 0);
		}
		else
		{
			num7 = 0;
		}
		lastSpeedBoostEndsAt = num6;
		if (flag8)
		{
			PlayerSpeedBoostComponent playerSpeedBoostComponent3 = speedBoost;
			if (playerSpeedBoostComponent3 != null && playerSpeedBoostComponent3.ActiveBonus > 0f)
			{
				goto IL_0314;
			}
		}
		colaEntryPulse = false;
		goto IL_0314;
		IL_0314:
		if (num7 != 0 && settings.entryPulse)
		{
			pulseStartedAt = clock;
			entryPulseMultiplier = Mathf.Max(1f, ConfigManager.PlayerEffectSetting.colaScreenStrengthMultiplier);
			colaEntryPulse = true;
		}
		else if (flag && !wasTeacherSprinting && settings.entryPulse && clock - pulseStartedAt >= Mathf.Max(ConfigManager.SprintSetting.entryPulseDuration, ConfigManager.SprintSetting.entryPulseCooldown))
		{
			pulseStartedAt = clock;
			entryPulseMultiplier = 1f;
			colaEntryPulse = false;
		}
		wasTeacherSprinting = flag;
		float num8 = clock - pulseStartedAt;
		currentEntryPulse = (((flag || colaEntryPulse) && settings.entryPulse && num8 >= 0f && num8 < ConfigManager.SprintSetting.entryPulseDuration) ? (Mathf.Clamp01((settings.entryPulseCurve != null && settings.entryPulseCurve.length > 0) ? settings.entryPulseCurve.Evaluate(num8 / Mathf.Max(0.05f, ConfigManager.SprintSetting.entryPulseDuration)) : Mathf.Sin(num8 / Mathf.Max(0.05f, ConfigManager.SprintSetting.entryPulseDuration) * MathF.PI)) * entryPulseMultiplier) : 0f);
		float b = (movingSprint ? 1f : 0f);
		float t = 1f - Mathf.Exp((0f - Mathf.Max(0.01f, ConfigManager.SprintSetting.lineBlendSpeed)) * unscaledDeltaTime);
		screenAlpha = Mathf.Lerp(screenAlpha, b, t);
		float num9 = ((movingSprint | flag7) ? 1f : 0f) * (flag5 ? ConfigManager.SprintSetting.runwayCameraMotionScale : 1f);
		if (num5)
		{
			num9 = Mathf.Clamp01(ConfigManager.SprintSetting.colaCrawlCameraMotionScale);
		}
		cameraMotionAlpha = ((wasOnRunway && !flag5 && num9 == 0f) ? 0f : Mathf.Lerp(cameraMotionAlpha, num9, t));
		wasOnRunway = flag5;
		clock += unscaledDeltaTime;
		float num10 = Mathf.Clamp01(ConfigManager.SprintSetting.visualIntensity);
		SprintScreenEffect.Set(camera, settings, screenAlpha * num10, currentEntryPulse * num10);
		bobPhase += unscaledDeltaTime * Mathf.Max(0.1f, ConfigManager.SprintSetting.bobFrequency) * MathF.PI * 2f;
		SampleCameraMotion(flag5 && !flag3);
	}

	private void SampleCameraMotion(bool onRunway)
	{
		if (SettingManager.CameraMotionEnabled && !(renderCamera == null) && Settings.cameraMotion && !(cameraMotionAlpha < 0.005f) && !(ConfigManager.SprintSetting.visualIntensity <= 0f))
		{
			int num = unit.CurState();
			if (!unit.IsStun && !unit.IsDead && (num == 0 || num == 1))
			{
				SprintSetting sprintSetting = ConfigManager.SprintSetting;
				float num2 = Mathf.Clamp01(sprintSetting.visualIntensity);
				float num3 = (input.CheckIsOnGround() ? 1f : 0f);
				float num4 = cameraMotionAlpha * num3 * num2;
				float num5 = (onRunway ? sprintSetting.runwaySideSwayAmplitude : sprintSetting.bobSideAmplitude);
				float num6 = (onRunway ? sprintSetting.runwayPitchAmplitude : sprintSetting.bobPitchAmplitude);
				float num7 = (onRunway ? sprintSetting.runwayRollAmplitude : sprintSetting.bobRollAmplitude);
				motionOffset = new Vector3(Mathf.Sin(bobPhase * 0.5f) * num5, Mathf.Sin(bobPhase) * sprintSetting.bobVerticalAmplitude, 0f) * num4;
				float num8 = (onRunway ? 0f : (sprintSetting.forwardLean * cameraMotionAlpha * num2));
				motionAngles = new Vector3(num8 + Mathf.Sin(bobPhase) * num6 * num4, 0f, Mathf.Sin(bobPhase * 0.5f) * num7 * num4);
			}
		}
	}

	private void OnDisable()
	{
		CameraCtr.CollectRenderMotion -= CollectMotion;
		motionOffset = (motionAngles = Vector3.zero);
		SprintScreenEffect.Clear(renderCamera);
		screenAlpha = (cameraMotionAlpha = (currentEntryPulse = 0f));
		pulseStartedAt = float.NegativeInfinity;
		entryPulseMultiplier = 1f;
		colaEntryPulse = false;
		lastSpeedBoostEndsAt = 0.0;
		movingSprint = (wasTeacherSprinting = false);
		wasOnRunway = false;
	}
}
