using System;
using UnityEngine;

public sealed class TeacherSwordFeedback : MonoBehaviour
{
	private Camera targetCamera;

	private TeacherSwordShakeSettings active;

	private SwordShakeKind activeKind;

	private float elapsed;

	private float sustainPhase;

	private Vector3 sustainDirection;

	private float sustainTarget;

	private float sustainStrength;

	private float sustainVelocity;

	private float sustainMotorTarget;

	private float sustainMotor;

	private float sustainMotorVelocity;

	private int sustainFrame = -1;

	private float amplitudeMultiplier = 1f;

	private float frequencyMultiplier = 1f;

	private Vector2 positionOffset;

	private Vector2 rotationOffset;

	private static bool IsHit(SwordShakeKind kind)
	{
		if (kind != SwordShakeKind.HorizontalHit)
		{
			return kind == SwordShakeKind.VerticalHit;
		}
		return true;
	}

	private static TeacherSlashShake Shake(SwordShakeKind kind)
	{
		if (!IsHit(kind))
		{
			return ConfigManager.CombatFeedbackSetting.swingShake;
		}
		return ConfigManager.CombatFeedbackSetting.hitShake;
	}

	private static float Duration(SwordShakeKind kind)
	{
		return Shake(kind).duration;
	}

	public void SustainWave(Camera camera, Vector3 direction, float amplitudeScale, float motorLevel)
	{
		if (!(camera == null))
		{
			targetCamera = camera;
			if (sustainFrame != Time.frameCount)
			{
				sustainFrame = Time.frameCount;
				sustainTarget = (sustainMotorTarget = 0f);
			}
			if (amplitudeScale > sustainTarget)
			{
				sustainTarget = amplitudeScale;
				sustainDirection = direction;
			}
			sustainMotorTarget = Mathf.Max(sustainMotorTarget, Mathf.Clamp01(motorLevel));
		}
	}

	public void Play(Camera camera, TeacherSwordShakeSettings settings, SwordShakeKind kind, float amplitudeScale = 1f, float frequencyScale = 1f)
	{
		if (!(camera == null) && settings != null && settings.enabled && !(Duration(kind) <= 0f))
		{
			targetCamera = camera;
			active = settings;
			activeKind = kind;
			amplitudeMultiplier = Mathf.Max(0f, amplitudeScale);
			frequencyMultiplier = Mathf.Max(0.1f, frequencyScale);
			elapsed = 0f;
			CalculateOffsets();
		}
	}

	public void Clear()
	{
		active = null;
		sustainTarget = (sustainStrength = (sustainVelocity = 0f));
		sustainMotorTarget = (sustainMotor = (sustainMotorVelocity = 0f));
		sustainFrame = -1;
		positionOffset = (rotationOffset = Vector2.zero);
	}

	private void OnEnable()
	{
		CameraCtr.CollectRenderMotion += CollectMotion;
	}

	private void LateUpdate()
	{
		AdvanceFeedback(Time.unscaledDeltaTime);
		if ((active == null || !IsHit(activeKind)) && sustainMotor > 0.005f && MonoSingletonT<InputManager>.IsSingletonActive())
		{
			MonoSingletonT<InputManager>.Instance.PlayGamepadPulse(sustainMotor, 0.15f, continuous: true);
		}
	}

	private void AdvanceFeedback(float dt)
	{
		if (active != null)
		{
			elapsed += dt;
			if (!active.enabled || elapsed >= Duration(activeKind))
			{
				active = null;
			}
		}
		bool num = sustainFrame == Time.frameCount;
		float num2 = (num ? sustainTarget : 0f);
		float num3 = (num ? sustainMotorTarget : 0f);
		sustainStrength = Mathf.SmoothDamp(sustainStrength, num2, ref sustainVelocity, (num2 > sustainStrength) ? 0.035f : 0.085f, float.PositiveInfinity, dt);
		sustainMotor = Mathf.SmoothDamp(sustainMotor, num3, ref sustainMotorVelocity, (num3 > sustainMotor) ? 0.07f : 0.18f, float.PositiveInfinity, dt);
		if (sustainStrength > 0.0001f)
		{
			sustainPhase += dt * Mathf.Max(0f, ConfigManager.WeaponEffectSetting.verticalWaveShake.frequency);
		}
		CalculateOffsets();
	}

	private static float ShakeNoise(float phase, float channel)
	{
		return Mathf.Clamp(Mathf.PerlinNoise(phase, channel) * 2f - 1f, -1f, 1f);
	}

	internal static Vector2 SampleImpactWave(float elapsed, float frequency, float verticalFrequencyRatio = 1.37f)
	{
		float num = elapsed * Mathf.Max(1f, frequency) * MathF.PI * 2f;
		return new Vector2(Mathf.Sin(num), Mathf.Cos(num * verticalFrequencyRatio));
	}

	private void CalculateOffsets()
	{
		positionOffset = (rotationOffset = Vector2.zero);
		if (active != null)
		{
			float num = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, Duration(activeKind)));
			float num2 = ((active.envelope != null && active.envelope.length > 0) ? Mathf.Clamp01(active.envelope.Evaluate(num)) : ((1f - num) * (1f - num)));
			TeacherSlashShake teacherSlashShake = Shake(activeKind);
			Vector2 vector = SampleImpactWave(elapsed, teacherSlashShake.frequency * frequencyMultiplier);
			positionOffset = vector * (Mathf.Max(0f, teacherSlashShake.position) * amplitudeMultiplier * num2);
			rotationOffset = vector * (Mathf.Max(0f, teacherSlashShake.rotation) * amplitudeMultiplier * num2);
		}
		if (sustainStrength > 0.0001f)
		{
			TeacherSlashWaveShake verticalWaveShake = ConfigManager.WeaponEffectSetting.verticalWaveShake;
			Vector3 direction = Vector3.Cross(Vector3.up, sustainDirection) * (0.65f * ShakeNoise(sustainPhase, 13.7f)) + Vector3.up * (0.4f * ShakeNoise(sustainPhase * 1.13f, 31.2f));
			Vector2 vector2 = targetCamera.transform.InverseTransformDirection(direction);
			float num3 = Mathf.Max(0f, verticalWaveShake.positionAmplitude);
			positionOffset += vector2 * (num3 * sustainStrength);
			rotationOffset.y += Mathf.Max(0f, verticalWaveShake.yawAmplitude) * sustainStrength * ShakeNoise(sustainPhase * 0.92f, 54.8f);
		}
	}

	private void CollectMotion(Camera camera, ref Vector3 offset, ref Vector3 angles)
	{
		if (!(camera != targetCamera))
		{
			offset += new Vector3(positionOffset.x, positionOffset.y, 0f);
			angles += new Vector3(rotationOffset.x, rotationOffset.y, 0f);
		}
	}

	private void OnDisable()
	{
		CameraCtr.CollectRenderMotion -= CollectMotion;
		Clear();
	}
}
