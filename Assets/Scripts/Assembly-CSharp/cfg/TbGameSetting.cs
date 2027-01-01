using System.Collections.Generic;
using Luban;

namespace cfg
{
	public class TbGameSetting
	{
		private readonly GameSetting _data;

		public GameSetting Data => _data;

		public float LevelMaxPrepareTimeCount => _data.LevelMaxPrepareTimeCount;

		public float LevelMaxFinishTimeCount => _data.LevelMaxFinishTimeCount;

		public float LevelScoreFormulaK => _data.LevelScoreFormulaK;

		public float LevelScoreFormulaMmax => _data.LevelScoreFormulaMmax;

		public float MechanismSecondGrantProgressMultiplier => _data.MechanismSecondGrantProgressMultiplier;

		public float MechanismThirdGrantProgressMultiplier => _data.MechanismThirdGrantProgressMultiplier;

		public int MechanismUsesGrantedPerNode => _data.MechanismUsesGrantedPerNode;

		public int NpcDefaultSpawnCount => _data.NpcDefaultSpawnCount;

		public float InteractionRayDistance => _data.InteractionRayDistance;

		public float InteractionTeacherDistance => _data.InteractionTeacherDistance;

		public float InteractionStudentDistance => _data.InteractionStudentDistance;

		public float InteractionItemUseDistance => _data.InteractionItemUseDistance;

		public float InteractionSkillTargetDistance => _data.InteractionSkillTargetDistance;

		public float MovementRunningFactor => _data.MovementRunningFactor;

		public float MovementBackwardFactor => _data.MovementBackwardFactor;

		public float MovementVelocitySmoothTime => _data.MovementVelocitySmoothTime;

		public float MovementTeacherRunwayFactor => _data.MovementTeacherRunwayFactor;

		public float MovementStudentRunwayFactor => _data.MovementStudentRunwayFactor;

		public float SprintEnergyCostPerTick => _data.SprintEnergyCostPerTick;

		public int SprintEnergyTicksPerSecond => _data.SprintEnergyTicksPerSecond;

		public float MovementAirAcceleration => _data.MovementAirAcceleration;

		public float MovementFallGravityMultiplier => _data.MovementFallGravityMultiplier;

		public float MovementMaxWalkableSlopeAngle => _data.MovementMaxWalkableSlopeAngle;

		public float MovementGroundProbeDistance => _data.MovementGroundProbeDistance;

		public float MovementMaxGroundRiseSpeed => _data.MovementMaxGroundRiseSpeed;

		public float MovementGroundSlopeSampleDistance => _data.MovementGroundSlopeSampleDistance;

		public float MovementGroundSlopeNormalTolerance => _data.MovementGroundSlopeNormalTolerance;

		public float MovementMaxStepHeight => _data.MovementMaxStepHeight;

		public float MovementCrawlMaxStepHeight => _data.MovementCrawlMaxStepHeight;

		public float MovementStepMinHeight => _data.MovementStepMinHeight;

		public float MovementStepProbeDistance => _data.MovementStepProbeDistance;

		public float MovementStepSkin => _data.MovementStepSkin;

		public float MovementStepUpSpeed => _data.MovementStepUpSpeed;

		public float MovementWallSpeedRetention => _data.MovementWallSpeedRetention;

		public float MovementWallMinSlideIntent => _data.MovementWallMinSlideIntent;

		public float MovementWallQuerySkin => _data.MovementWallQuerySkin;

		public float MovementWallCornerAssistAngle => _data.MovementWallCornerAssistAngle;

		public float MovementWallMaxCornerCorrection => _data.MovementWallMaxCornerCorrection;

		public float MovementCrawlStandSearchRadius => _data.MovementCrawlStandSearchRadius;

		public float MovementCrawlStandSampleSpacing => _data.MovementCrawlStandSampleSpacing;

		public float MovementCrawlStandMaxHeightDifference => _data.MovementCrawlStandMaxHeightDifference;

		public float TeacherMaxSkillEnergy => _data.TeacherMaxSkillEnergy;

		public float TeacherCallEnergyCost => _data.TeacherCallEnergyCost;

		public float TeacherArrestDistance => _data.TeacherArrestDistance;

		public float TeacherEnergyPunish => _data.TeacherEnergyPunish;

		public float TeacherCatchInputDelay => _data.TeacherCatchInputDelay;

		public float TeacherMeleeEnergyCost => _data.TeacherMeleeEnergyCost;

		public float TeacherVoiceSenseMemoryDuration => _data.TeacherVoiceSenseMemoryDuration;

		public float TeacherStudentStunDuration => _data.TeacherStudentStunDuration;

		public float TeacherTeacherStunDuration => _data.TeacherTeacherStunDuration;

		public float TeacherChalkAimRayDistance => _data.TeacherChalkAimRayDistance;

		public float ProjectileChalkCollisionRadius => _data.ProjectileChalkCollisionRadius;

		public float ProjectileChalkMaxFlightDuration => _data.ProjectileChalkMaxFlightDuration;

		public float TeacherSlashHorizontalWindup => _data.TeacherSlashHorizontalWindup;

		public float TeacherSlashHorizontalSwing => _data.TeacherSlashHorizontalSwing;

		public float TeacherSlashHorizontalReleaseFrame => _data.TeacherSlashHorizontalReleaseFrame;

		public float TeacherSlashHorizontalRecovery => _data.TeacherSlashHorizontalRecovery;

		public float TeacherSlashVerticalSpeed => _data.TeacherSlashVerticalSpeed;

		public float TeacherSlashVerticalRange => _data.TeacherSlashVerticalRange;

		public vector3 TeacherSlashVerticalBoxSize => _data.TeacherSlashVerticalBoxSize;

		public float TeacherSlashVerticalLaunchSideOffset => _data.TeacherSlashVerticalLaunchSideOffset;

		public float TeacherSlashVerticalWindup => _data.TeacherSlashVerticalWindup;

		public float TeacherSlashVerticalSwing => _data.TeacherSlashVerticalSwing;

		public float TeacherSlashVerticalReleaseFrame => _data.TeacherSlashVerticalReleaseFrame;

		public float TeacherSlashVerticalRecovery => _data.TeacherSlashVerticalRecovery;

		public float TeacherMeleeHitContactTolerance => _data.TeacherMeleeHitContactTolerance;

		public float TeacherMeleeRadius => _data.TeacherMeleeRadius;

		public float TeacherMeleeAngle => _data.TeacherMeleeAngle;

		public float TeacherMeleeThickness => _data.TeacherMeleeThickness;

		public float TeacherMeleeLength => _data.TeacherMeleeLength;

		public float TeacherMeleeWidth => _data.TeacherMeleeWidth;

		public float InteractionStudentGrabExtraDistance => _data.InteractionStudentGrabExtraDistance;

		public float TeacherTakeShieldExtraDistance => _data.TeacherTakeShieldExtraDistance;

		public float CombatShieldBodyHitboxRadius => _data.CombatShieldBodyHitboxRadius;

		public float CombatShieldBodyHitboxHeight => _data.CombatShieldBodyHitboxHeight;

		public float CombatShieldHeadHitboxRadius => _data.CombatShieldHeadHitboxRadius;

		public float InteractionBlackboardHoldTime => _data.InteractionBlackboardHoldTime;

		public float InteractionBlackboardCooldown => _data.InteractionBlackboardCooldown;

		public float InteractionBlackboardReduceSpeed => _data.InteractionBlackboardReduceSpeed;

		public float InteractionExamWriteSeconds => _data.InteractionExamWriteSeconds;

		public float InteractionExamPeekSeconds => _data.InteractionExamPeekSeconds;

		public float InteractionExamPeekInspirationSeconds => _data.InteractionExamPeekInspirationSeconds;

		public float ExamPaperFoldDuration => _data.ExamPaperFoldDuration;

		public int ExamQuestion01Score => _data.ExamQuestion01Score;

		public int ExamQuestion02Score => _data.ExamQuestion02Score;

		public int ExamQuestion03Score => _data.ExamQuestion03Score;

		public int ExamQuestion04Score => _data.ExamQuestion04Score;

		public int ExamQuestion05Score => _data.ExamQuestion05Score;

		public int ExamQuestion06Score => _data.ExamQuestion06Score;

		public int ExamQuestion07Score => _data.ExamQuestion07Score;

		public int ExamQuestion08Score => _data.ExamQuestion08Score;

		public int ExamQuestion09Score => _data.ExamQuestion09Score;

		public int ExamQuestion10Score => _data.ExamQuestion10Score;

		public int ExamQuestion11Score => _data.ExamQuestion11Score;

		public int ExamQuestion12Score => _data.ExamQuestion12Score;

		public float LevelConveyorBeltSpeed => _data.LevelConveyorBeltSpeed;

		public float LevelConveyorSpawnInterval => _data.LevelConveyorSpawnInterval;

		public float LevelConveyorInitialSpawnChancePercent => _data.LevelConveyorInitialSpawnChancePercent;

		public float LevelConveyorRefillSpawnChancePercent => _data.LevelConveyorRefillSpawnChancePercent;

		public int LevelConveyorSingleCapacity => _data.LevelConveyorSingleCapacity;

		public int LevelConveyorSingleRefillLimit => _data.LevelConveyorSingleRefillLimit;

		public int LevelConveyorThreeCapacity => _data.LevelConveyorThreeCapacity;

		public int LevelConveyorThreeRefillLimit => _data.LevelConveyorThreeRefillLimit;

		public int LevelConveyorFourCapacity => _data.LevelConveyorFourCapacity;

		public int LevelConveyorFourRefillLimit => _data.LevelConveyorFourRefillLimit;

		public float InteractionSeatedConveyorExtraDistance => _data.InteractionSeatedConveyorExtraDistance;

		public bool PlayerHotPotInterecct => _data.PlayerHotPotInterecct;

		public float InteractionHotPotDistance => _data.InteractionHotPotDistance;

		public float InteractionHotPotIngredientPickupDistance => _data.InteractionHotPotIngredientPickupDistance;

		public float InteractionHotPotPlateDistance => _data.InteractionHotPotPlateDistance;

		public float HotPotCookingAreaRadius => _data.HotPotCookingAreaRadius;

		public float InteractionBackDoorHoldDuration => _data.InteractionBackDoorHoldDuration;

		public float NpcDoorInteractionDistance => _data.NpcDoorInteractionDistance;

		public float InteractionVendingHoldDuration => _data.InteractionVendingHoldDuration;

		public float InteractionVendingServerDistance => _data.InteractionVendingServerDistance;

		public float InteractionBroadcastHoldDuration => _data.InteractionBroadcastHoldDuration;

		public float InteractionPlaygroundBroadcastDistance => _data.InteractionPlaygroundBroadcastDistance;

		public float PlaygroundMusicScorePerTick => _data.PlaygroundMusicScorePerTick;

		public float PlaygroundMusicScoreTickInterval => _data.PlaygroundMusicScoreTickInterval;

		public float InteractionSportsEquipmentDistance => _data.InteractionSportsEquipmentDistance;

		public float NpcSportsReservationDuration => _data.NpcSportsReservationDuration;

		public float InteractionBedDistance => _data.InteractionBedDistance;

		public float InteractionLightSwitchHoldDuration => _data.InteractionLightSwitchHoldDuration;

		public bool DormitoryRoom1InitialLightOn => _data.DormitoryRoom1InitialLightOn;

		public bool DormitoryRoom2InitialLightOn => _data.DormitoryRoom2InitialLightOn;

		public bool DormitoryRoom3InitialLightOn => _data.DormitoryRoom3InitialLightOn;

		public bool DormitoryRoom4InitialLightOn => _data.DormitoryRoom4InitialLightOn;

		public float LevelClogProbability => _data.LevelClogProbability;

		public float LevelUnclogDuration => _data.LevelUnclogDuration;

		public float LevelNpcCloseDoorDelay => _data.LevelNpcCloseDoorDelay;

		public float ToiletInsertFlushDuration => _data.ToiletInsertFlushDuration;

		public float SurveillanceModelInitialYaw => _data.SurveillanceModelInitialYaw;

		public float SurveillanceModelMinYaw => _data.SurveillanceModelMinYaw;

		public float SurveillanceModelMaxYaw => _data.SurveillanceModelMaxYaw;

		public float LevelSurveillanceYawSpeed => _data.LevelSurveillanceYawSpeed;

		public float LevelSurveillanceYawLimitStayTime => _data.LevelSurveillanceYawLimitStayTime;

		public float LevelSurveillanceFieldOfView => _data.LevelSurveillanceFieldOfView;

		public float LevelSurveillanceDetectionDistance => _data.LevelSurveillanceDetectionDistance;

		public float LevelSurveillanceDetectionInterval => _data.LevelSurveillanceDetectionInterval;

		public float LevelSurveillanceAlarmDuration => _data.LevelSurveillanceAlarmDuration;

		public float ThrowForwardImpulse => _data.ThrowForwardImpulse;

		public float ThrowUpwardImpulse => _data.ThrowUpwardImpulse;

		public float ThrowMaxSpeed => _data.ThrowMaxSpeed;

		public float ThrowIgnoreThrowerCollisionDuration => _data.ThrowIgnoreThrowerCollisionDuration;

		public bool PlayerBalloonTestAllowFreeUse => _data.PlayerBalloonTestAllowFreeUse;

		public int PlayerEffectBubbleMaxBlowCount => _data.PlayerEffectBubbleMaxBlowCount;

		public float PlayerEffectBalloonFlightSpeed => _data.PlayerEffectBalloonFlightSpeed;

		public float PlayerEffectBalloonBaseFlightDuration => _data.PlayerEffectBalloonBaseFlightDuration;

		public float PlayerEffectBalloonFlightDurationPerRound => _data.PlayerEffectBalloonFlightDurationPerRound;

		public float PlayerEffectBalloonMaxFlightDuration => _data.PlayerEffectBalloonMaxFlightDuration;

		public vector2 PlayerEffectBalloonTurnInterval => _data.PlayerEffectBalloonTurnInterval;

		public float PlayerEffectBalloonMinTurnAngle => _data.PlayerEffectBalloonMinTurnAngle;

		public float PlayerEffectBalloonMaxTurnAngle => _data.PlayerEffectBalloonMaxTurnAngle;

		public float PlayerEffectBalloonTurnSpeed => _data.PlayerEffectBalloonTurnSpeed;

		public float PlayerEffectBalloonCollisionRadius => _data.PlayerEffectBalloonCollisionRadius;

		public vector2 PlayerEffectBalloonHitEffectDurationRange => _data.PlayerEffectBalloonHitEffectDurationRange;

		public float PlayerEffectBalloonHitTeacherTrickCount => _data.PlayerEffectBalloonHitTeacherTrickCount;

		public float PlayerEffectBalloonScreenFadeStartRatio => _data.PlayerEffectBalloonScreenFadeStartRatio;

		public int SnakeBoardWidth => _data.SnakeBoardWidth;

		public int SnakeBoardHeight => _data.SnakeBoardHeight;

		public float PlayerEffectSnakeStepInterval => _data.PlayerEffectSnakeStepInterval;

		public int PlayerEffectSnakeGameFoodCount => _data.PlayerEffectSnakeGameFoodCount;

		public int PlayerEffectSnakeGameTrickCount => _data.PlayerEffectSnakeGameTrickCount;

		public int PlayerEffectTetrisLineTrickCount => _data.PlayerEffectTetrisLineTrickCount;

		public float PlayerEffectTetrisStepInterval => _data.PlayerEffectTetrisStepInterval;

		public float PlayerEffectTetrisSoftDropMultiplier => _data.PlayerEffectTetrisSoftDropMultiplier;

		public float PlayerEffectTetrisItemSpawnChance => _data.PlayerEffectTetrisItemSpawnChance;

		public float PlayerEffectBreakoutBrickTrickCount => _data.PlayerEffectBreakoutBrickTrickCount;

		public float PlayerEffectBreakoutItemSpawnChance => _data.PlayerEffectBreakoutItemSpawnChance;

		public float PlayerEffectBreakoutBallSpeed => _data.PlayerEffectBreakoutBallSpeed;

		public float PlayerEffectBreakoutPaddleSpeed => _data.PlayerEffectBreakoutPaddleSpeed;

		public float PlayerEffectGoldMinerSmallGoldTrickCount => _data.PlayerEffectGoldMinerSmallGoldTrickCount;

		public float PlayerEffectGoldMinerMediumGoldTrickCount => _data.PlayerEffectGoldMinerMediumGoldTrickCount;

		public float PlayerEffectGoldMinerLargeGoldTrickCount => _data.PlayerEffectGoldMinerLargeGoldTrickCount;

		public float PlayerEffectGoldMinerSmallReturnSpeed => _data.PlayerEffectGoldMinerSmallReturnSpeed;

		public float PlayerEffectGoldMinerMediumReturnSpeed => _data.PlayerEffectGoldMinerMediumReturnSpeed;

		public float PlayerEffectGoldMinerLargeReturnSpeed => _data.PlayerEffectGoldMinerLargeReturnSpeed;

		public float PlayerEffectGoldMinerItemSpawnChance => _data.PlayerEffectGoldMinerItemSpawnChance;

		public float PlayerEffectGoldMinerSwingSpeed => _data.PlayerEffectGoldMinerSwingSpeed;

		public float PlayerEffectGoldMinerLaunchSpeed => _data.PlayerEffectGoldMinerLaunchSpeed;

		public int TeacherEnergyDrainTicksPerSecond => _data.TeacherEnergyDrainTicksPerSecond;

		public int InteractionBlackboardEnergyTicksPerSecond => _data.InteractionBlackboardEnergyTicksPerSecond;

		public List<int> ItemWeightNormalItemIds => _data.ItemWeightNormalItemIds;

		public List<int> ItemWeightPowerfulItemIds => _data.ItemWeightPowerfulItemIds;

		public float ItemWeightNormalProgressFactor => _data.ItemWeightNormalProgressFactor;

		public float ItemWeightNormalMinMultiplier => _data.ItemWeightNormalMinMultiplier;

		public float ItemWeightNormalMaxMultiplier => _data.ItemWeightNormalMaxMultiplier;

		public float ItemWeightPowerfulProgressFactor => _data.ItemWeightPowerfulProgressFactor;

		public float ItemWeightPowerfulMinMultiplier => _data.ItemWeightPowerfulMinMultiplier;

		public float ItemWeightPowerfulMaxMultiplier => _data.ItemWeightPowerfulMaxMultiplier;

		public float InteractionIceBoxOpenHoldDuration => _data.InteractionIceBoxOpenHoldDuration;

		public float TeacherRightSkillCooldown => _data.TeacherRightSkillCooldown;

		public float TeacherEraserRange => _data.TeacherEraserRange;

		public float TeacherEraserExplosionRadius => _data.TeacherEraserExplosionRadius;

		public float TeacherSuperWaveShakeRadius => _data.TeacherSuperWaveShakeRadius;

		public float? InteractionDormitoryDoorHoldDuration => _data.InteractionDormitoryDoorHoldDuration;

		public float PlayerEffectSnakeItemSpawnChance => _data.PlayerEffectSnakeItemSpawnChance;

		public float ItemWeightCaptureTimeConstant => _data.ItemWeightCaptureTimeConstant;

		public List<float> ItemWeightProgressGapPoints => _data.ItemWeightProgressGapPoints;

		public List<float> ItemWeightProgressMultipliers => _data.ItemWeightProgressMultipliers;

		public float? ItemWeightRefillCooldownSeconds => _data.ItemWeightRefillCooldownSeconds;

		public int CleaningInitialLeftoversCount => _data.CleaningInitialLeftoversCount;

		public float CleaningInitialLeftoversSpacing => _data.CleaningInitialLeftoversSpacing;

		public int CleaningNpcSpawnCount => _data.CleaningNpcSpawnCount;

		public int CleaningExteriorLeftoversCount => _data.CleaningExteriorLeftoversCount;

		public int CleaningFoodDrawerCount => _data.CleaningFoodDrawerCount;

		public int ArtPrankPicturePercent => _data.ArtPrankPicturePercent;

		public float ArtPrankPictureTrickCount => _data.ArtPrankPictureTrickCount;

		public int ArtPrankCompletionPercent => _data.ArtPrankCompletionPercent;

		public int BackroomsEntranceChancePercent => _data.BackroomsEntranceChancePercent;

		public TbGameSetting(JSONNode _buf)
		{
			if (_buf.Count != 1)
			{
				throw new SerializationException("table mode=one, but size != 1");
			}
			if (!_buf[0].IsObject)
			{
				throw new SerializationException();
			}
			_data = GameSetting.DeserializeGameSetting(_buf[0]);
		}

		public void ResolveRef(Tables tables)
		{
			_data.ResolveRef(tables);
		}
	}
}
