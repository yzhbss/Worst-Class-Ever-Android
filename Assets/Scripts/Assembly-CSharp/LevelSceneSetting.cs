using UnityEngine;

[CreateAssetMenu(fileName = "LevelSceneSetting", menuName = "Settings/LevelSceneSetting")]
public sealed class LevelSceneSetting : ScriptableObject
{
	[Header("火锅与菜盘")]
	public float hotPotDriftDistance = 0.15f;

	public float hotPotDriftSpeed = 0.4f;

	public float hotPotBobHeight = 0.01f;

	public int cabbagePortions = 3;

	public int beefPortions = 3;

	public int meatballPortions = 2;

	public int lotusPortions = 3;

	public int luncheonMeatPortions = 1;

	public int mushroomPortions = 3;

	[Header("储物容量")]
	public int drawerCapacity = 3;

	public int bedDrawerCapacity = 1;

	public int toiletDrawerCapacity = 1;

	[Min(0f)]
	[Tooltip("画室画架抽屉最多可放入的道具数量。")]
	public int artDrawerCapacity = 3;

	public int iceBoxCapacity = 3;

	[Header("电梯")]
	public float elevatorDoorDuration = 0.5f;

	public float elevatorStartDuration = 0.6f;

	public float elevatorRunningDuration = 1.7f;

	public float elevatorStopDuration = 0.7f;

	public float elevatorCameraHeight = 0.02f;

	public float elevatorShakeDistance = 0.003f;

	public float elevatorShakeAngle = 0.2f;

	[Header("监控摄像头")]
	public float surveillanceAlarmSoundDuration = 3f;

	[Range(0.01f, 1f)]
	[Tooltip("渐隐段占整条光柱的比例。0.25 表示只在末端 25% 渐隐。")]
	public float surveillanceBeamFadeFraction = 0.25f;

	[Range(0f, 1f)]
	[Tooltip("光柱主体的不透明度。")]
	public float surveillanceBeamOpacity = 0.24f;

	public float maxPrepareTimeCount => ConfigManager.GameSetting.LevelMaxPrepareTimeCount;

	public float maxFinishTimeCount => ConfigManager.GameSetting.LevelMaxFinishTimeCount;

	public float scoreFormulaK => ConfigManager.GameSetting.LevelScoreFormulaK;

	public float scoreFormulaMmax => ConfigManager.GameSetting.LevelScoreFormulaMmax;

	public float conveyorBeltSpeed => ConfigManager.GameSetting.LevelConveyorBeltSpeed;

	public float conveyorInitialSpawnChancePercent => ConfigManager.GameSetting.LevelConveyorInitialSpawnChancePercent;

	public float conveyorRefillSpawnChancePercent => ConfigManager.GameSetting.LevelConveyorRefillSpawnChancePercent;

	public float conveyorSpawnInterval => Mathf.Max(0.05f, ConfigManager.GameSetting.LevelConveyorSpawnInterval);

	public int conveyorSingleCapacity => Mathf.Max(1, ConfigManager.GameSetting.LevelConveyorSingleCapacity);

	public int conveyorSingleRefillLimit => Mathf.Max(0, ConfigManager.GameSetting.LevelConveyorSingleRefillLimit);

	public int conveyorFourCapacity => Mathf.Max(1, ConfigManager.GameSetting.LevelConveyorFourCapacity);

	public int conveyorFourRefillLimit => Mathf.Max(0, ConfigManager.GameSetting.LevelConveyorFourRefillLimit);

	public int conveyorThreeCapacity => Mathf.Max(1, ConfigManager.GameSetting.LevelConveyorThreeCapacity);

	public int conveyorThreeRefillLimit => Mathf.Max(0, ConfigManager.GameSetting.LevelConveyorThreeRefillLimit);

	public float clogProbability => ConfigManager.GameSetting.LevelClogProbability;

	public float unclogDuration => ConfigManager.GameSetting.LevelUnclogDuration;

	public float npcCloseDoorDelay => ConfigManager.GameSetting.LevelNpcCloseDoorDelay;

	public float surveillanceYawSpeed => Mathf.Max(0f, ConfigManager.GameSetting.LevelSurveillanceYawSpeed);

	public float surveillanceYawLimitStayTime => Mathf.Max(0f, ConfigManager.GameSetting.LevelSurveillanceYawLimitStayTime);

	public float surveillanceFieldOfView => Mathf.Clamp(ConfigManager.GameSetting.LevelSurveillanceFieldOfView, 1f, 179f);

	public float surveillanceDetectionDistance => Mathf.Max(0.01f, ConfigManager.GameSetting.LevelSurveillanceDetectionDistance);

	public float surveillanceDetectionInterval => Mathf.Max(0.02f, ConfigManager.GameSetting.LevelSurveillanceDetectionInterval);

	public float surveillanceAlarmDuration => ConfigManager.GameSetting.LevelSurveillanceAlarmDuration;
}
