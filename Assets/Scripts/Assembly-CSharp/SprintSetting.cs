using UnityEngine;

[CreateAssetMenu(fileName = "SprintSetting", menuName = "Settings/SprintSetting")]
public sealed class SprintSetting : ScriptableObject
{
	[Header("消耗与整体强度")]
	public float visualIntensity = 0.5f;

	public float visualMinSpeed = 0.15f;

	[Header("起跑脉冲")]
	public float entryPulseDuration = 0.45f;

	public float entryPulseCooldown = 0.8f;

	public float entryPulseIntensity = 0.85f;

	public float entryPulseExposure = 0.65f;

	public float entryPulseTint = 0.6f;

	public float entryPulseCenterVisibility = 0.2f;

	[Header("边缘模糊")]
	public float edgeBlurIntensity = 1f;

	public float edgeBlurPixels = 32f;

	public float edgeBlurClearRadius = 0.17f;

	public float edgeBlurOuterRadius = 0.42f;

	[Header("速度线")]
	public int lineCount = 42;

	public float innerRadius = 0.52f;

	public float outerRadius = 1.05f;

	public Vector2 lineLength = new Vector2(0.2f, 0.4f);

	public float lineWidth = 0.0045f;

	public float lineSpeed = 2.7f;

	public float lineOutlineWidth = 2f;

	public int speedLinesSortingOrder = 25000;

	public float lineBlendSpeed = 18f;

	[Header("镜头律动")]
	public float forwardLean = 2.2f;

	public float bobFrequency = 3.6f;

	public float bobVerticalAmplitude = 0.045f;

	public float bobSideAmplitude = 0.028f;

	public float bobRollAmplitude = 1.4f;

	public float bobPitchAmplitude = 0.85f;

	public float runwayCameraMotionScale = 0.4f;

	[Header("操场持续跑步（轻微摇晃）")]
	[Range(0f, 0.05f)]
	public float runwaySideSwayAmplitude = 0.018f;

	[Range(0f, 1f)]
	public float runwayPitchAmplitude = 0.5f;

	[Range(0f, 1f)]
	public float runwayRollAmplitude = 0.6f;

	[Range(0f, 1f)]
	public float colaCrawlCameraMotionScale = 0.25f;

	public float energyCostPerSecond
	{
		get
		{
			if (!SingletonT<RoomRuleDataManager>.Instance.TryGetRuleData(ERoomRuleId.TeacherSprintEnergyPerSecond, out var _))
			{
				return Mathf.Max(0f, ConfigManager.GameSetting.SprintEnergyCostPerTick) * (float)Mathf.Clamp(energyTicksPerSecond, 1, 60);
			}
			return SingletonT<RoomRuleDataManager>.Instance.GetCurrentFloatValue(ERoomRuleId.TeacherSprintEnergyPerSecond);
		}
	}

	public int energyTicksPerSecond => ConfigManager.GameSetting.SprintEnergyTicksPerSecond;

	public double energyTickInterval => 1.0 / (double)Mathf.Clamp(energyTicksPerSecond, 1, 60);
}
