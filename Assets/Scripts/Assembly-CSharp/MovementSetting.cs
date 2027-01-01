using UnityEngine;

[CreateAssetMenu(fileName = "MovementSetting", menuName = "Settings/MovementSetting")]
public sealed class MovementSetting : ScriptableObject
{
	[Header("普通视角")]
	public float minPitch = -80f;

	public float maxPitch = 85f;

	public float followMinDistance = 2f;

	public float followMaxDistance = 10f;

	[Header("床铺视角")]
	public float bedSideLimit = 12f;

	public float bedSoftEdge = 0.45f;

	public float bedMinPitch = -85f;

	public float bedMaxPitch;

	public float bedInitialPitch = -65f;

	public float bedTransitionDuration = 0.45f;

	public float bedArcHeightFactor = 0.25f;

	public float bedMaxArcHeight = 0.16f;

	public float bedRotationLead = 0.16f;

	[Header("攀爬体力（点/秒）")]
	[Min(0f)]
	public float climbHangCostPerSecond = 4f;

	[Min(0f)]
	public float climbMoveCostPerSecond = 12f;

	[Min(0f)]
	public float climbGroundRecoveryPerSecond = 20f;

	public float runningFactor
	{
		get
		{
			if (!SingletonT<RoomRuleDataManager>.Instance.TryGetRuleData(ERoomRuleId.TeacherSprintSpeedMultiplier, out var _))
			{
				return ConfigManager.GameSetting.MovementRunningFactor;
			}
			return SingletonT<RoomRuleDataManager>.Instance.GetCurrentFloatValue(ERoomRuleId.TeacherSprintSpeedMultiplier);
		}
	}

	public float backwardFactor => ConfigManager.GameSetting.MovementBackwardFactor;

	public float airAcceleration => ConfigManager.GameSetting.MovementAirAcceleration;

	public float fallGravityMultiplier => ConfigManager.GameSetting.MovementFallGravityMultiplier;

	public float maxWalkableSlopeAngle => ConfigManager.GameSetting.MovementMaxWalkableSlopeAngle;

	public float groundProbeDistance => ConfigManager.GameSetting.MovementGroundProbeDistance;

	public float velocitySmoothTime => ConfigManager.GameSetting.MovementVelocitySmoothTime;

	public float teacherRunwayFactor => ConfigManager.GameSetting.MovementTeacherRunwayFactor;

	public float studentRunwayFactor => ConfigManager.GameSetting.MovementStudentRunwayFactor;

	public float maxStepHeight => ConfigManager.GameSetting.MovementMaxStepHeight;

	public float crawlMaxStepHeight => ConfigManager.GameSetting.MovementCrawlMaxStepHeight;

	public float stepProbeDistance => ConfigManager.GameSetting.MovementStepProbeDistance;

	public float stepMinHeight => ConfigManager.GameSetting.MovementStepMinHeight;

	public float stepSkin => ConfigManager.GameSetting.MovementStepSkin;

	public float groundSlopeSampleDistance => ConfigManager.GameSetting.MovementGroundSlopeSampleDistance;

	public float groundSlopeNormalTolerance => ConfigManager.GameSetting.MovementGroundSlopeNormalTolerance;

	public float stepUpSpeed => ConfigManager.GameSetting.MovementStepUpSpeed;

	public float maxGroundRiseSpeed => ConfigManager.GameSetting.MovementMaxGroundRiseSpeed;

	public float wallSpeedRetention => ConfigManager.GameSetting.MovementWallSpeedRetention;

	public float wallMinSlideIntent => ConfigManager.GameSetting.MovementWallMinSlideIntent;

	public float wallCornerAssistAngle => ConfigManager.GameSetting.MovementWallCornerAssistAngle;

	public float wallMaxCornerCorrection => ConfigManager.GameSetting.MovementWallMaxCornerCorrection;

	public float wallQuerySkin => ConfigManager.GameSetting.MovementWallQuerySkin;

	public float crawlStandSearchRadius => ConfigManager.GameSetting.MovementCrawlStandSearchRadius;

	public float crawlStandSampleSpacing => ConfigManager.GameSetting.MovementCrawlStandSampleSpacing;

	public float crawlStandMaxHeightDifference => ConfigManager.GameSetting.MovementCrawlStandMaxHeightDifference;
}
