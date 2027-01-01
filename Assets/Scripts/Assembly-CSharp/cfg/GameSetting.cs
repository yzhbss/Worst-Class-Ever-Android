using System.Collections.Generic;
using Luban;

namespace cfg
{
	public sealed class GameSetting : BeanBase
	{
		public readonly float LevelMaxPrepareTimeCount;

		public readonly float LevelMaxFinishTimeCount;

		public readonly float LevelScoreFormulaK;

		public readonly float LevelScoreFormulaMmax;

		public readonly float MechanismSecondGrantProgressMultiplier;

		public readonly float MechanismThirdGrantProgressMultiplier;

		public readonly int MechanismUsesGrantedPerNode;

		public readonly int NpcDefaultSpawnCount;

		public readonly float InteractionRayDistance;

		public readonly float InteractionTeacherDistance;

		public readonly float InteractionStudentDistance;

		public readonly float InteractionItemUseDistance;

		public readonly float InteractionSkillTargetDistance;

		public readonly float MovementRunningFactor;

		public readonly float MovementBackwardFactor;

		public readonly float MovementVelocitySmoothTime;

		public readonly float MovementTeacherRunwayFactor;

		public readonly float MovementStudentRunwayFactor;

		public readonly float SprintEnergyCostPerTick;

		public readonly int SprintEnergyTicksPerSecond;

		public readonly float MovementAirAcceleration;

		public readonly float MovementFallGravityMultiplier;

		public readonly float MovementMaxWalkableSlopeAngle;

		public readonly float MovementGroundProbeDistance;

		public readonly float MovementMaxGroundRiseSpeed;

		public readonly float MovementGroundSlopeSampleDistance;

		public readonly float MovementGroundSlopeNormalTolerance;

		public readonly float MovementMaxStepHeight;

		public readonly float MovementCrawlMaxStepHeight;

		public readonly float MovementStepMinHeight;

		public readonly float MovementStepProbeDistance;

		public readonly float MovementStepSkin;

		public readonly float MovementStepUpSpeed;

		public readonly float MovementWallSpeedRetention;

		public readonly float MovementWallMinSlideIntent;

		public readonly float MovementWallQuerySkin;

		public readonly float MovementWallCornerAssistAngle;

		public readonly float MovementWallMaxCornerCorrection;

		public readonly float MovementCrawlStandSearchRadius;

		public readonly float MovementCrawlStandSampleSpacing;

		public readonly float MovementCrawlStandMaxHeightDifference;

		public readonly float TeacherMaxSkillEnergy;

		public readonly float TeacherCallEnergyCost;

		public readonly float TeacherArrestDistance;

		public readonly float TeacherEnergyPunish;

		public readonly float TeacherCatchInputDelay;

		public readonly float TeacherMeleeEnergyCost;

		public readonly float TeacherVoiceSenseMemoryDuration;

		public readonly float TeacherStudentStunDuration;

		public readonly float TeacherTeacherStunDuration;

		public readonly float TeacherChalkAimRayDistance;

		public readonly float ProjectileChalkCollisionRadius;

		public readonly float ProjectileChalkMaxFlightDuration;

		public readonly float TeacherSlashHorizontalWindup;

		public readonly float TeacherSlashHorizontalSwing;

		public readonly float TeacherSlashHorizontalReleaseFrame;

		public readonly float TeacherSlashHorizontalRecovery;

		public readonly float TeacherSlashVerticalSpeed;

		public readonly float TeacherSlashVerticalRange;

		public readonly vector3 TeacherSlashVerticalBoxSize;

		public readonly float TeacherSlashVerticalLaunchSideOffset;

		public readonly float TeacherSlashVerticalWindup;

		public readonly float TeacherSlashVerticalSwing;

		public readonly float TeacherSlashVerticalReleaseFrame;

		public readonly float TeacherSlashVerticalRecovery;

		public readonly float TeacherMeleeHitContactTolerance;

		public readonly float TeacherMeleeRadius;

		public readonly float TeacherMeleeAngle;

		public readonly float TeacherMeleeThickness;

		public readonly float TeacherMeleeLength;

		public readonly float TeacherMeleeWidth;

		public readonly float InteractionStudentGrabExtraDistance;

		public readonly float TeacherTakeShieldExtraDistance;

		public readonly float CombatShieldBodyHitboxRadius;

		public readonly float CombatShieldBodyHitboxHeight;

		public readonly float CombatShieldHeadHitboxRadius;

		public readonly float InteractionBlackboardHoldTime;

		public readonly float InteractionBlackboardCooldown;

		public readonly float InteractionBlackboardReduceSpeed;

		public readonly float InteractionExamWriteSeconds;

		public readonly float InteractionExamPeekSeconds;

		public readonly float InteractionExamPeekInspirationSeconds;

		public readonly float ExamPaperFoldDuration;

		public readonly int ExamQuestion01Score;

		public readonly int ExamQuestion02Score;

		public readonly int ExamQuestion03Score;

		public readonly int ExamQuestion04Score;

		public readonly int ExamQuestion05Score;

		public readonly int ExamQuestion06Score;

		public readonly int ExamQuestion07Score;

		public readonly int ExamQuestion08Score;

		public readonly int ExamQuestion09Score;

		public readonly int ExamQuestion10Score;

		public readonly int ExamQuestion11Score;

		public readonly int ExamQuestion12Score;

		public readonly float LevelConveyorBeltSpeed;

		public readonly float LevelConveyorSpawnInterval;

		public readonly float LevelConveyorInitialSpawnChancePercent;

		public readonly float LevelConveyorRefillSpawnChancePercent;

		public readonly int LevelConveyorSingleCapacity;

		public readonly int LevelConveyorSingleRefillLimit;

		public readonly int LevelConveyorThreeCapacity;

		public readonly int LevelConveyorThreeRefillLimit;

		public readonly int LevelConveyorFourCapacity;

		public readonly int LevelConveyorFourRefillLimit;

		public readonly float InteractionSeatedConveyorExtraDistance;

		public readonly bool PlayerHotPotInterecct;

		public readonly float InteractionHotPotDistance;

		public readonly float InteractionHotPotIngredientPickupDistance;

		public readonly float InteractionHotPotPlateDistance;

		public readonly float HotPotCookingAreaRadius;

		public readonly float InteractionBackDoorHoldDuration;

		public readonly float NpcDoorInteractionDistance;

		public readonly float InteractionVendingHoldDuration;

		public readonly float InteractionVendingServerDistance;

		public readonly float InteractionBroadcastHoldDuration;

		public readonly float InteractionPlaygroundBroadcastDistance;

		public readonly float PlaygroundMusicScorePerTick;

		public readonly float PlaygroundMusicScoreTickInterval;

		public readonly float InteractionSportsEquipmentDistance;

		public readonly float NpcSportsReservationDuration;

		public readonly float InteractionBedDistance;

		public readonly float InteractionLightSwitchHoldDuration;

		public readonly bool DormitoryRoom1InitialLightOn;

		public readonly bool DormitoryRoom2InitialLightOn;

		public readonly bool DormitoryRoom3InitialLightOn;

		public readonly bool DormitoryRoom4InitialLightOn;

		public readonly float LevelClogProbability;

		public readonly float LevelUnclogDuration;

		public readonly float LevelNpcCloseDoorDelay;

		public readonly float ToiletInsertFlushDuration;

		public readonly float SurveillanceModelInitialYaw;

		public readonly float SurveillanceModelMinYaw;

		public readonly float SurveillanceModelMaxYaw;

		public readonly float LevelSurveillanceYawSpeed;

		public readonly float LevelSurveillanceYawLimitStayTime;

		public readonly float LevelSurveillanceFieldOfView;

		public readonly float LevelSurveillanceDetectionDistance;

		public readonly float LevelSurveillanceDetectionInterval;

		public readonly float LevelSurveillanceAlarmDuration;

		public readonly float ThrowForwardImpulse;

		public readonly float ThrowUpwardImpulse;

		public readonly float ThrowMaxSpeed;

		public readonly float ThrowIgnoreThrowerCollisionDuration;

		public readonly bool PlayerBalloonTestAllowFreeUse;

		public readonly int PlayerEffectBubbleMaxBlowCount;

		public readonly float PlayerEffectBalloonFlightSpeed;

		public readonly float PlayerEffectBalloonBaseFlightDuration;

		public readonly float PlayerEffectBalloonFlightDurationPerRound;

		public readonly float PlayerEffectBalloonMaxFlightDuration;

		public readonly vector2 PlayerEffectBalloonTurnInterval;

		public readonly float PlayerEffectBalloonMinTurnAngle;

		public readonly float PlayerEffectBalloonMaxTurnAngle;

		public readonly float PlayerEffectBalloonTurnSpeed;

		public readonly float PlayerEffectBalloonCollisionRadius;

		public readonly vector2 PlayerEffectBalloonHitEffectDurationRange;

		public readonly float PlayerEffectBalloonHitTeacherTrickCount;

		public readonly float PlayerEffectBalloonScreenFadeStartRatio;

		public readonly int SnakeBoardWidth;

		public readonly int SnakeBoardHeight;

		public readonly float PlayerEffectSnakeStepInterval;

		public readonly int PlayerEffectSnakeGameFoodCount;

		public readonly int PlayerEffectSnakeGameTrickCount;

		public readonly int PlayerEffectTetrisLineTrickCount;

		public readonly float PlayerEffectTetrisStepInterval;

		public readonly float PlayerEffectTetrisSoftDropMultiplier;

		public readonly float PlayerEffectTetrisItemSpawnChance;

		public readonly float PlayerEffectBreakoutBrickTrickCount;

		public readonly float PlayerEffectBreakoutItemSpawnChance;

		public readonly float PlayerEffectBreakoutBallSpeed;

		public readonly float PlayerEffectBreakoutPaddleSpeed;

		public readonly float PlayerEffectGoldMinerSmallGoldTrickCount;

		public readonly float PlayerEffectGoldMinerMediumGoldTrickCount;

		public readonly float PlayerEffectGoldMinerLargeGoldTrickCount;

		public readonly float PlayerEffectGoldMinerSmallReturnSpeed;

		public readonly float PlayerEffectGoldMinerMediumReturnSpeed;

		public readonly float PlayerEffectGoldMinerLargeReturnSpeed;

		public readonly float PlayerEffectGoldMinerItemSpawnChance;

		public readonly float PlayerEffectGoldMinerSwingSpeed;

		public readonly float PlayerEffectGoldMinerLaunchSpeed;

		public readonly int TeacherEnergyDrainTicksPerSecond;

		public readonly int InteractionBlackboardEnergyTicksPerSecond;

		public readonly List<int> ItemWeightNormalItemIds;

		public readonly List<int> ItemWeightPowerfulItemIds;

		public readonly float ItemWeightNormalProgressFactor;

		public readonly float ItemWeightNormalMinMultiplier;

		public readonly float ItemWeightNormalMaxMultiplier;

		public readonly float ItemWeightPowerfulProgressFactor;

		public readonly float ItemWeightPowerfulMinMultiplier;

		public readonly float ItemWeightPowerfulMaxMultiplier;

		public readonly float InteractionIceBoxOpenHoldDuration;

		public readonly float TeacherRightSkillCooldown;

		public readonly float TeacherEraserRange;

		public readonly float TeacherEraserExplosionRadius;

		public readonly float TeacherSuperWaveShakeRadius;

		public readonly float? InteractionDormitoryDoorHoldDuration;

		public readonly float PlayerEffectSnakeItemSpawnChance;

		public readonly float ItemWeightCaptureTimeConstant;

		public readonly List<float> ItemWeightProgressGapPoints;

		public readonly List<float> ItemWeightProgressMultipliers;

		public readonly float? ItemWeightRefillCooldownSeconds;

		public readonly int CleaningInitialLeftoversCount;

		public readonly float CleaningInitialLeftoversSpacing;

		public readonly int CleaningNpcSpawnCount;

		public readonly int CleaningExteriorLeftoversCount;

		public readonly int CleaningFoodDrawerCount;

		public readonly int ArtPrankPicturePercent;

		public readonly float ArtPrankPictureTrickCount;

		public readonly int ArtPrankCompletionPercent;

		public readonly int BackroomsEntranceChancePercent;

		public const int __ID__ = -774697506;

		public GameSetting(JSONNode _buf)
		{
			if (!_buf["level_maxPrepareTimeCount"].IsNumber)
			{
				throw new SerializationException();
			}
			LevelMaxPrepareTimeCount = _buf["level_maxPrepareTimeCount"];
			if (!_buf["level_maxFinishTimeCount"].IsNumber)
			{
				throw new SerializationException();
			}
			LevelMaxFinishTimeCount = _buf["level_maxFinishTimeCount"];
			if (!_buf["level_scoreFormulaK"].IsNumber)
			{
				throw new SerializationException();
			}
			LevelScoreFormulaK = _buf["level_scoreFormulaK"];
			if (!_buf["level_scoreFormulaMmax"].IsNumber)
			{
				throw new SerializationException();
			}
			LevelScoreFormulaMmax = _buf["level_scoreFormulaMmax"];
			if (!_buf["mechanism_secondGrantProgressMultiplier"].IsNumber)
			{
				throw new SerializationException();
			}
			MechanismSecondGrantProgressMultiplier = _buf["mechanism_secondGrantProgressMultiplier"];
			if (!_buf["mechanism_thirdGrantProgressMultiplier"].IsNumber)
			{
				throw new SerializationException();
			}
			MechanismThirdGrantProgressMultiplier = _buf["mechanism_thirdGrantProgressMultiplier"];
			if (!_buf["mechanism_usesGrantedPerNode"].IsNumber)
			{
				throw new SerializationException();
			}
			MechanismUsesGrantedPerNode = _buf["mechanism_usesGrantedPerNode"];
			if (!_buf["npc_default_spawnCount"].IsNumber)
			{
				throw new SerializationException();
			}
			NpcDefaultSpawnCount = _buf["npc_default_spawnCount"];
			if (!_buf["interaction_rayDistance"].IsNumber)
			{
				throw new SerializationException();
			}
			InteractionRayDistance = _buf["interaction_rayDistance"];
			if (!_buf["interaction_teacherDistance"].IsNumber)
			{
				throw new SerializationException();
			}
			InteractionTeacherDistance = _buf["interaction_teacherDistance"];
			if (!_buf["interaction_studentDistance"].IsNumber)
			{
				throw new SerializationException();
			}
			InteractionStudentDistance = _buf["interaction_studentDistance"];
			if (!_buf["interaction_itemUseDistance"].IsNumber)
			{
				throw new SerializationException();
			}
			InteractionItemUseDistance = _buf["interaction_itemUseDistance"];
			if (!_buf["interaction_skillTargetDistance"].IsNumber)
			{
				throw new SerializationException();
			}
			InteractionSkillTargetDistance = _buf["interaction_skillTargetDistance"];
			if (!_buf["movement_runningFactor"].IsNumber)
			{
				throw new SerializationException();
			}
			MovementRunningFactor = _buf["movement_runningFactor"];
			if (!_buf["movement_backwardFactor"].IsNumber)
			{
				throw new SerializationException();
			}
			MovementBackwardFactor = _buf["movement_backwardFactor"];
			if (!_buf["movement_velocitySmoothTime"].IsNumber)
			{
				throw new SerializationException();
			}
			MovementVelocitySmoothTime = _buf["movement_velocitySmoothTime"];
			if (!_buf["movement_teacherRunwayFactor"].IsNumber)
			{
				throw new SerializationException();
			}
			MovementTeacherRunwayFactor = _buf["movement_teacherRunwayFactor"];
			if (!_buf["movement_studentRunwayFactor"].IsNumber)
			{
				throw new SerializationException();
			}
			MovementStudentRunwayFactor = _buf["movement_studentRunwayFactor"];
			if (!_buf["sprint_energyCostPerTick"].IsNumber)
			{
				throw new SerializationException();
			}
			SprintEnergyCostPerTick = _buf["sprint_energyCostPerTick"];
			if (!_buf["sprint_energyTicksPerSecond"].IsNumber)
			{
				throw new SerializationException();
			}
			SprintEnergyTicksPerSecond = _buf["sprint_energyTicksPerSecond"];
			if (!_buf["movement_airAcceleration"].IsNumber)
			{
				throw new SerializationException();
			}
			MovementAirAcceleration = _buf["movement_airAcceleration"];
			if (!_buf["movement_fallGravityMultiplier"].IsNumber)
			{
				throw new SerializationException();
			}
			MovementFallGravityMultiplier = _buf["movement_fallGravityMultiplier"];
			if (!_buf["movement_maxWalkableSlopeAngle"].IsNumber)
			{
				throw new SerializationException();
			}
			MovementMaxWalkableSlopeAngle = _buf["movement_maxWalkableSlopeAngle"];
			if (!_buf["movement_groundProbeDistance"].IsNumber)
			{
				throw new SerializationException();
			}
			MovementGroundProbeDistance = _buf["movement_groundProbeDistance"];
			if (!_buf["movement_maxGroundRiseSpeed"].IsNumber)
			{
				throw new SerializationException();
			}
			MovementMaxGroundRiseSpeed = _buf["movement_maxGroundRiseSpeed"];
			if (!_buf["movement_groundSlopeSampleDistance"].IsNumber)
			{
				throw new SerializationException();
			}
			MovementGroundSlopeSampleDistance = _buf["movement_groundSlopeSampleDistance"];
			if (!_buf["movement_groundSlopeNormalTolerance"].IsNumber)
			{
				throw new SerializationException();
			}
			MovementGroundSlopeNormalTolerance = _buf["movement_groundSlopeNormalTolerance"];
			if (!_buf["movement_maxStepHeight"].IsNumber)
			{
				throw new SerializationException();
			}
			MovementMaxStepHeight = _buf["movement_maxStepHeight"];
			if (!_buf["movement_crawlMaxStepHeight"].IsNumber)
			{
				throw new SerializationException();
			}
			MovementCrawlMaxStepHeight = _buf["movement_crawlMaxStepHeight"];
			if (!_buf["movement_stepMinHeight"].IsNumber)
			{
				throw new SerializationException();
			}
			MovementStepMinHeight = _buf["movement_stepMinHeight"];
			if (!_buf["movement_stepProbeDistance"].IsNumber)
			{
				throw new SerializationException();
			}
			MovementStepProbeDistance = _buf["movement_stepProbeDistance"];
			if (!_buf["movement_stepSkin"].IsNumber)
			{
				throw new SerializationException();
			}
			MovementStepSkin = _buf["movement_stepSkin"];
			if (!_buf["movement_stepUpSpeed"].IsNumber)
			{
				throw new SerializationException();
			}
			MovementStepUpSpeed = _buf["movement_stepUpSpeed"];
			if (!_buf["movement_wallSpeedRetention"].IsNumber)
			{
				throw new SerializationException();
			}
			MovementWallSpeedRetention = _buf["movement_wallSpeedRetention"];
			if (!_buf["movement_wallMinSlideIntent"].IsNumber)
			{
				throw new SerializationException();
			}
			MovementWallMinSlideIntent = _buf["movement_wallMinSlideIntent"];
			if (!_buf["movement_wallQuerySkin"].IsNumber)
			{
				throw new SerializationException();
			}
			MovementWallQuerySkin = _buf["movement_wallQuerySkin"];
			if (!_buf["movement_wallCornerAssistAngle"].IsNumber)
			{
				throw new SerializationException();
			}
			MovementWallCornerAssistAngle = _buf["movement_wallCornerAssistAngle"];
			if (!_buf["movement_wallMaxCornerCorrection"].IsNumber)
			{
				throw new SerializationException();
			}
			MovementWallMaxCornerCorrection = _buf["movement_wallMaxCornerCorrection"];
			if (!_buf["movement_crawlStandSearchRadius"].IsNumber)
			{
				throw new SerializationException();
			}
			MovementCrawlStandSearchRadius = _buf["movement_crawlStandSearchRadius"];
			if (!_buf["movement_crawlStandSampleSpacing"].IsNumber)
			{
				throw new SerializationException();
			}
			MovementCrawlStandSampleSpacing = _buf["movement_crawlStandSampleSpacing"];
			if (!_buf["movement_crawlStandMaxHeightDifference"].IsNumber)
			{
				throw new SerializationException();
			}
			MovementCrawlStandMaxHeightDifference = _buf["movement_crawlStandMaxHeightDifference"];
			if (!_buf["teacher_maxSkillEnergy"].IsNumber)
			{
				throw new SerializationException();
			}
			TeacherMaxSkillEnergy = _buf["teacher_maxSkillEnergy"];
			if (!_buf["teacher_callEnergyCost"].IsNumber)
			{
				throw new SerializationException();
			}
			TeacherCallEnergyCost = _buf["teacher_callEnergyCost"];
			if (!_buf["teacher_arrestDistance"].IsNumber)
			{
				throw new SerializationException();
			}
			TeacherArrestDistance = _buf["teacher_arrestDistance"];
			if (!_buf["teacher_energyPunish"].IsNumber)
			{
				throw new SerializationException();
			}
			TeacherEnergyPunish = _buf["teacher_energyPunish"];
			if (!_buf["teacher_catchInputDelay"].IsNumber)
			{
				throw new SerializationException();
			}
			TeacherCatchInputDelay = _buf["teacher_catchInputDelay"];
			if (!_buf["teacher_meleeEnergyCost"].IsNumber)
			{
				throw new SerializationException();
			}
			TeacherMeleeEnergyCost = _buf["teacher_meleeEnergyCost"];
			if (!_buf["teacher_voiceSenseMemoryDuration"].IsNumber)
			{
				throw new SerializationException();
			}
			TeacherVoiceSenseMemoryDuration = _buf["teacher_voiceSenseMemoryDuration"];
			if (!_buf["teacher_studentStunDuration"].IsNumber)
			{
				throw new SerializationException();
			}
			TeacherStudentStunDuration = _buf["teacher_studentStunDuration"];
			if (!_buf["teacher_teacherStunDuration"].IsNumber)
			{
				throw new SerializationException();
			}
			TeacherTeacherStunDuration = _buf["teacher_teacherStunDuration"];
			if (!_buf["teacher_chalkAimRayDistance"].IsNumber)
			{
				throw new SerializationException();
			}
			TeacherChalkAimRayDistance = _buf["teacher_chalkAimRayDistance"];
			if (!_buf["projectile_chalkCollisionRadius"].IsNumber)
			{
				throw new SerializationException();
			}
			ProjectileChalkCollisionRadius = _buf["projectile_chalkCollisionRadius"];
			if (!_buf["projectile_chalkMaxFlightDuration"].IsNumber)
			{
				throw new SerializationException();
			}
			ProjectileChalkMaxFlightDuration = _buf["projectile_chalkMaxFlightDuration"];
			if (!_buf["teacher_slashHorizontalWindup"].IsNumber)
			{
				throw new SerializationException();
			}
			TeacherSlashHorizontalWindup = _buf["teacher_slashHorizontalWindup"];
			if (!_buf["teacher_slashHorizontalSwing"].IsNumber)
			{
				throw new SerializationException();
			}
			TeacherSlashHorizontalSwing = _buf["teacher_slashHorizontalSwing"];
			if (!_buf["teacher_slashHorizontalReleaseFrame"].IsNumber)
			{
				throw new SerializationException();
			}
			TeacherSlashHorizontalReleaseFrame = _buf["teacher_slashHorizontalReleaseFrame"];
			if (!_buf["teacher_slashHorizontalRecovery"].IsNumber)
			{
				throw new SerializationException();
			}
			TeacherSlashHorizontalRecovery = _buf["teacher_slashHorizontalRecovery"];
			if (!_buf["teacher_slashVerticalSpeed"].IsNumber)
			{
				throw new SerializationException();
			}
			TeacherSlashVerticalSpeed = _buf["teacher_slashVerticalSpeed"];
			if (!_buf["teacher_slashVerticalRange"].IsNumber)
			{
				throw new SerializationException();
			}
			TeacherSlashVerticalRange = _buf["teacher_slashVerticalRange"];
			if (!_buf["teacher_slashVerticalBoxSize"].IsObject)
			{
				throw new SerializationException();
			}
			TeacherSlashVerticalBoxSize = vector3.Deserializevector3(_buf["teacher_slashVerticalBoxSize"]);
			if (!_buf["teacher_slashVerticalLaunchSideOffset"].IsNumber)
			{
				throw new SerializationException();
			}
			TeacherSlashVerticalLaunchSideOffset = _buf["teacher_slashVerticalLaunchSideOffset"];
			if (!_buf["teacher_slashVerticalWindup"].IsNumber)
			{
				throw new SerializationException();
			}
			TeacherSlashVerticalWindup = _buf["teacher_slashVerticalWindup"];
			if (!_buf["teacher_slashVerticalSwing"].IsNumber)
			{
				throw new SerializationException();
			}
			TeacherSlashVerticalSwing = _buf["teacher_slashVerticalSwing"];
			if (!_buf["teacher_slashVerticalReleaseFrame"].IsNumber)
			{
				throw new SerializationException();
			}
			TeacherSlashVerticalReleaseFrame = _buf["teacher_slashVerticalReleaseFrame"];
			if (!_buf["teacher_slashVerticalRecovery"].IsNumber)
			{
				throw new SerializationException();
			}
			TeacherSlashVerticalRecovery = _buf["teacher_slashVerticalRecovery"];
			if (!_buf["teacher_meleeHitContactTolerance"].IsNumber)
			{
				throw new SerializationException();
			}
			TeacherMeleeHitContactTolerance = _buf["teacher_meleeHitContactTolerance"];
			if (!_buf["teacher_meleeRadius"].IsNumber)
			{
				throw new SerializationException();
			}
			TeacherMeleeRadius = _buf["teacher_meleeRadius"];
			if (!_buf["teacher_meleeAngle"].IsNumber)
			{
				throw new SerializationException();
			}
			TeacherMeleeAngle = _buf["teacher_meleeAngle"];
			if (!_buf["teacher_meleeThickness"].IsNumber)
			{
				throw new SerializationException();
			}
			TeacherMeleeThickness = _buf["teacher_meleeThickness"];
			if (!_buf["teacher_meleeLength"].IsNumber)
			{
				throw new SerializationException();
			}
			TeacherMeleeLength = _buf["teacher_meleeLength"];
			if (!_buf["teacher_meleeWidth"].IsNumber)
			{
				throw new SerializationException();
			}
			TeacherMeleeWidth = _buf["teacher_meleeWidth"];
			if (!_buf["interaction_studentGrabExtraDistance"].IsNumber)
			{
				throw new SerializationException();
			}
			InteractionStudentGrabExtraDistance = _buf["interaction_studentGrabExtraDistance"];
			if (!_buf["teacher_takeShieldExtraDistance"].IsNumber)
			{
				throw new SerializationException();
			}
			TeacherTakeShieldExtraDistance = _buf["teacher_takeShieldExtraDistance"];
			if (!_buf["combat_shieldBodyHitboxRadius"].IsNumber)
			{
				throw new SerializationException();
			}
			CombatShieldBodyHitboxRadius = _buf["combat_shieldBodyHitboxRadius"];
			if (!_buf["combat_shieldBodyHitboxHeight"].IsNumber)
			{
				throw new SerializationException();
			}
			CombatShieldBodyHitboxHeight = _buf["combat_shieldBodyHitboxHeight"];
			if (!_buf["combat_shieldHeadHitboxRadius"].IsNumber)
			{
				throw new SerializationException();
			}
			CombatShieldHeadHitboxRadius = _buf["combat_shieldHeadHitboxRadius"];
			if (!_buf["interaction_blackboardHoldTime"].IsNumber)
			{
				throw new SerializationException();
			}
			InteractionBlackboardHoldTime = _buf["interaction_blackboardHoldTime"];
			if (!_buf["interaction_blackboardCooldown"].IsNumber)
			{
				throw new SerializationException();
			}
			InteractionBlackboardCooldown = _buf["interaction_blackboardCooldown"];
			if (!_buf["interaction_blackboardReduceSpeed"].IsNumber)
			{
				throw new SerializationException();
			}
			InteractionBlackboardReduceSpeed = _buf["interaction_blackboardReduceSpeed"];
			if (!_buf["interaction_examWriteSeconds"].IsNumber)
			{
				throw new SerializationException();
			}
			InteractionExamWriteSeconds = _buf["interaction_examWriteSeconds"];
			if (!_buf["interaction_examPeekSeconds"].IsNumber)
			{
				throw new SerializationException();
			}
			InteractionExamPeekSeconds = _buf["interaction_examPeekSeconds"];
			if (!_buf["interaction_examPeekInspirationSeconds"].IsNumber)
			{
				throw new SerializationException();
			}
			InteractionExamPeekInspirationSeconds = _buf["interaction_examPeekInspirationSeconds"];
			if (!_buf["exam_paperFoldDuration"].IsNumber)
			{
				throw new SerializationException();
			}
			ExamPaperFoldDuration = _buf["exam_paperFoldDuration"];
			if (!_buf["exam_question01_score"].IsNumber)
			{
				throw new SerializationException();
			}
			ExamQuestion01Score = _buf["exam_question01_score"];
			if (!_buf["exam_question02_score"].IsNumber)
			{
				throw new SerializationException();
			}
			ExamQuestion02Score = _buf["exam_question02_score"];
			if (!_buf["exam_question03_score"].IsNumber)
			{
				throw new SerializationException();
			}
			ExamQuestion03Score = _buf["exam_question03_score"];
			if (!_buf["exam_question04_score"].IsNumber)
			{
				throw new SerializationException();
			}
			ExamQuestion04Score = _buf["exam_question04_score"];
			if (!_buf["exam_question05_score"].IsNumber)
			{
				throw new SerializationException();
			}
			ExamQuestion05Score = _buf["exam_question05_score"];
			if (!_buf["exam_question06_score"].IsNumber)
			{
				throw new SerializationException();
			}
			ExamQuestion06Score = _buf["exam_question06_score"];
			if (!_buf["exam_question07_score"].IsNumber)
			{
				throw new SerializationException();
			}
			ExamQuestion07Score = _buf["exam_question07_score"];
			if (!_buf["exam_question08_score"].IsNumber)
			{
				throw new SerializationException();
			}
			ExamQuestion08Score = _buf["exam_question08_score"];
			if (!_buf["exam_question09_score"].IsNumber)
			{
				throw new SerializationException();
			}
			ExamQuestion09Score = _buf["exam_question09_score"];
			if (!_buf["exam_question10_score"].IsNumber)
			{
				throw new SerializationException();
			}
			ExamQuestion10Score = _buf["exam_question10_score"];
			if (!_buf["exam_question11_score"].IsNumber)
			{
				throw new SerializationException();
			}
			ExamQuestion11Score = _buf["exam_question11_score"];
			if (!_buf["exam_question12_score"].IsNumber)
			{
				throw new SerializationException();
			}
			ExamQuestion12Score = _buf["exam_question12_score"];
			if (!_buf["level_conveyorBeltSpeed"].IsNumber)
			{
				throw new SerializationException();
			}
			LevelConveyorBeltSpeed = _buf["level_conveyorBeltSpeed"];
			if (!_buf["level_conveyorSpawnInterval"].IsNumber)
			{
				throw new SerializationException();
			}
			LevelConveyorSpawnInterval = _buf["level_conveyorSpawnInterval"];
			if (!_buf["level_conveyorInitialSpawnChancePercent"].IsNumber)
			{
				throw new SerializationException();
			}
			LevelConveyorInitialSpawnChancePercent = _buf["level_conveyorInitialSpawnChancePercent"];
			if (!_buf["level_conveyorRefillSpawnChancePercent"].IsNumber)
			{
				throw new SerializationException();
			}
			LevelConveyorRefillSpawnChancePercent = _buf["level_conveyorRefillSpawnChancePercent"];
			if (!_buf["level_conveyorSingleCapacity"].IsNumber)
			{
				throw new SerializationException();
			}
			LevelConveyorSingleCapacity = _buf["level_conveyorSingleCapacity"];
			if (!_buf["level_conveyorSingleRefillLimit"].IsNumber)
			{
				throw new SerializationException();
			}
			LevelConveyorSingleRefillLimit = _buf["level_conveyorSingleRefillLimit"];
			if (!_buf["level_conveyorThreeCapacity"].IsNumber)
			{
				throw new SerializationException();
			}
			LevelConveyorThreeCapacity = _buf["level_conveyorThreeCapacity"];
			if (!_buf["level_conveyorThreeRefillLimit"].IsNumber)
			{
				throw new SerializationException();
			}
			LevelConveyorThreeRefillLimit = _buf["level_conveyorThreeRefillLimit"];
			if (!_buf["level_conveyorFourCapacity"].IsNumber)
			{
				throw new SerializationException();
			}
			LevelConveyorFourCapacity = _buf["level_conveyorFourCapacity"];
			if (!_buf["level_conveyorFourRefillLimit"].IsNumber)
			{
				throw new SerializationException();
			}
			LevelConveyorFourRefillLimit = _buf["level_conveyorFourRefillLimit"];
			if (!_buf["interaction_seatedConveyorExtraDistance"].IsNumber)
			{
				throw new SerializationException();
			}
			InteractionSeatedConveyorExtraDistance = _buf["interaction_seatedConveyorExtraDistance"];
			if (!_buf["player_HotPotInterecct"].IsBoolean)
			{
				throw new SerializationException();
			}
			PlayerHotPotInterecct = _buf["player_HotPotInterecct"];
			if (!_buf["interaction_hotPotDistance"].IsNumber)
			{
				throw new SerializationException();
			}
			InteractionHotPotDistance = _buf["interaction_hotPotDistance"];
			if (!_buf["interaction_hotPotIngredientPickupDistance"].IsNumber)
			{
				throw new SerializationException();
			}
			InteractionHotPotIngredientPickupDistance = _buf["interaction_hotPotIngredientPickupDistance"];
			if (!_buf["interaction_hotPotPlateDistance"].IsNumber)
			{
				throw new SerializationException();
			}
			InteractionHotPotPlateDistance = _buf["interaction_hotPotPlateDistance"];
			if (!_buf["hotPot_cookingAreaRadius"].IsNumber)
			{
				throw new SerializationException();
			}
			HotPotCookingAreaRadius = _buf["hotPot_cookingAreaRadius"];
			if (!_buf["interaction_backDoorHoldDuration"].IsNumber)
			{
				throw new SerializationException();
			}
			InteractionBackDoorHoldDuration = _buf["interaction_backDoorHoldDuration"];
			if (!_buf["npc_doorInteractionDistance"].IsNumber)
			{
				throw new SerializationException();
			}
			NpcDoorInteractionDistance = _buf["npc_doorInteractionDistance"];
			if (!_buf["interaction_vendingHoldDuration"].IsNumber)
			{
				throw new SerializationException();
			}
			InteractionVendingHoldDuration = _buf["interaction_vendingHoldDuration"];
			if (!_buf["interaction_vendingServerDistance"].IsNumber)
			{
				throw new SerializationException();
			}
			InteractionVendingServerDistance = _buf["interaction_vendingServerDistance"];
			if (!_buf["interaction_broadcastHoldDuration"].IsNumber)
			{
				throw new SerializationException();
			}
			InteractionBroadcastHoldDuration = _buf["interaction_broadcastHoldDuration"];
			if (!_buf["interaction_playgroundBroadcastDistance"].IsNumber)
			{
				throw new SerializationException();
			}
			InteractionPlaygroundBroadcastDistance = _buf["interaction_playgroundBroadcastDistance"];
			if (!_buf["playground_musicScorePerTick"].IsNumber)
			{
				throw new SerializationException();
			}
			PlaygroundMusicScorePerTick = _buf["playground_musicScorePerTick"];
			if (!_buf["playground_musicScoreTickInterval"].IsNumber)
			{
				throw new SerializationException();
			}
			PlaygroundMusicScoreTickInterval = _buf["playground_musicScoreTickInterval"];
			if (!_buf["interaction_sportsEquipmentDistance"].IsNumber)
			{
				throw new SerializationException();
			}
			InteractionSportsEquipmentDistance = _buf["interaction_sportsEquipmentDistance"];
			if (!_buf["npc_sportsReservationDuration"].IsNumber)
			{
				throw new SerializationException();
			}
			NpcSportsReservationDuration = _buf["npc_sportsReservationDuration"];
			if (!_buf["interaction_bedDistance"].IsNumber)
			{
				throw new SerializationException();
			}
			InteractionBedDistance = _buf["interaction_bedDistance"];
			if (!_buf["interaction_lightSwitchHoldDuration"].IsNumber)
			{
				throw new SerializationException();
			}
			InteractionLightSwitchHoldDuration = _buf["interaction_lightSwitchHoldDuration"];
			if (!_buf["dormitory_room1_initialLightOn"].IsBoolean)
			{
				throw new SerializationException();
			}
			DormitoryRoom1InitialLightOn = _buf["dormitory_room1_initialLightOn"];
			if (!_buf["dormitory_room2_initialLightOn"].IsBoolean)
			{
				throw new SerializationException();
			}
			DormitoryRoom2InitialLightOn = _buf["dormitory_room2_initialLightOn"];
			if (!_buf["dormitory_room3_initialLightOn"].IsBoolean)
			{
				throw new SerializationException();
			}
			DormitoryRoom3InitialLightOn = _buf["dormitory_room3_initialLightOn"];
			if (!_buf["dormitory_room4_initialLightOn"].IsBoolean)
			{
				throw new SerializationException();
			}
			DormitoryRoom4InitialLightOn = _buf["dormitory_room4_initialLightOn"];
			if (!_buf["level_clogProbability"].IsNumber)
			{
				throw new SerializationException();
			}
			LevelClogProbability = _buf["level_clogProbability"];
			if (!_buf["level_unclogDuration"].IsNumber)
			{
				throw new SerializationException();
			}
			LevelUnclogDuration = _buf["level_unclogDuration"];
			if (!_buf["level_npcCloseDoorDelay"].IsNumber)
			{
				throw new SerializationException();
			}
			LevelNpcCloseDoorDelay = _buf["level_npcCloseDoorDelay"];
			if (!_buf["toilet_insertFlushDuration"].IsNumber)
			{
				throw new SerializationException();
			}
			ToiletInsertFlushDuration = _buf["toilet_insertFlushDuration"];
			if (!_buf["surveillance_model_initialYaw"].IsNumber)
			{
				throw new SerializationException();
			}
			SurveillanceModelInitialYaw = _buf["surveillance_model_initialYaw"];
			if (!_buf["surveillance_model_minYaw"].IsNumber)
			{
				throw new SerializationException();
			}
			SurveillanceModelMinYaw = _buf["surveillance_model_minYaw"];
			if (!_buf["surveillance_model_maxYaw"].IsNumber)
			{
				throw new SerializationException();
			}
			SurveillanceModelMaxYaw = _buf["surveillance_model_maxYaw"];
			if (!_buf["level_surveillanceYawSpeed"].IsNumber)
			{
				throw new SerializationException();
			}
			LevelSurveillanceYawSpeed = _buf["level_surveillanceYawSpeed"];
			if (!_buf["level_surveillanceYawLimitStayTime"].IsNumber)
			{
				throw new SerializationException();
			}
			LevelSurveillanceYawLimitStayTime = _buf["level_surveillanceYawLimitStayTime"];
			if (!_buf["level_surveillanceFieldOfView"].IsNumber)
			{
				throw new SerializationException();
			}
			LevelSurveillanceFieldOfView = _buf["level_surveillanceFieldOfView"];
			if (!_buf["level_surveillanceDetectionDistance"].IsNumber)
			{
				throw new SerializationException();
			}
			LevelSurveillanceDetectionDistance = _buf["level_surveillanceDetectionDistance"];
			if (!_buf["level_surveillanceDetectionInterval"].IsNumber)
			{
				throw new SerializationException();
			}
			LevelSurveillanceDetectionInterval = _buf["level_surveillanceDetectionInterval"];
			if (!_buf["level_surveillanceAlarmDuration"].IsNumber)
			{
				throw new SerializationException();
			}
			LevelSurveillanceAlarmDuration = _buf["level_surveillanceAlarmDuration"];
			if (!_buf["throw_forwardImpulse"].IsNumber)
			{
				throw new SerializationException();
			}
			ThrowForwardImpulse = _buf["throw_forwardImpulse"];
			if (!_buf["throw_upwardImpulse"].IsNumber)
			{
				throw new SerializationException();
			}
			ThrowUpwardImpulse = _buf["throw_upwardImpulse"];
			if (!_buf["throw_maxSpeed"].IsNumber)
			{
				throw new SerializationException();
			}
			ThrowMaxSpeed = _buf["throw_maxSpeed"];
			if (!_buf["throw_ignoreThrowerCollisionDuration"].IsNumber)
			{
				throw new SerializationException();
			}
			ThrowIgnoreThrowerCollisionDuration = _buf["throw_ignoreThrowerCollisionDuration"];
			if (!_buf["player_balloon_testAllowFreeUse"].IsBoolean)
			{
				throw new SerializationException();
			}
			PlayerBalloonTestAllowFreeUse = _buf["player_balloon_testAllowFreeUse"];
			if (!_buf["playerEffect_bubbleMaxBlowCount"].IsNumber)
			{
				throw new SerializationException();
			}
			PlayerEffectBubbleMaxBlowCount = _buf["playerEffect_bubbleMaxBlowCount"];
			if (!_buf["playerEffect_balloonFlightSpeed"].IsNumber)
			{
				throw new SerializationException();
			}
			PlayerEffectBalloonFlightSpeed = _buf["playerEffect_balloonFlightSpeed"];
			if (!_buf["playerEffect_balloonBaseFlightDuration"].IsNumber)
			{
				throw new SerializationException();
			}
			PlayerEffectBalloonBaseFlightDuration = _buf["playerEffect_balloonBaseFlightDuration"];
			if (!_buf["playerEffect_balloonFlightDurationPerRound"].IsNumber)
			{
				throw new SerializationException();
			}
			PlayerEffectBalloonFlightDurationPerRound = _buf["playerEffect_balloonFlightDurationPerRound"];
			if (!_buf["playerEffect_balloonMaxFlightDuration"].IsNumber)
			{
				throw new SerializationException();
			}
			PlayerEffectBalloonMaxFlightDuration = _buf["playerEffect_balloonMaxFlightDuration"];
			if (!_buf["playerEffect_balloonTurnInterval"].IsObject)
			{
				throw new SerializationException();
			}
			PlayerEffectBalloonTurnInterval = vector2.Deserializevector2(_buf["playerEffect_balloonTurnInterval"]);
			if (!_buf["playerEffect_balloonMinTurnAngle"].IsNumber)
			{
				throw new SerializationException();
			}
			PlayerEffectBalloonMinTurnAngle = _buf["playerEffect_balloonMinTurnAngle"];
			if (!_buf["playerEffect_balloonMaxTurnAngle"].IsNumber)
			{
				throw new SerializationException();
			}
			PlayerEffectBalloonMaxTurnAngle = _buf["playerEffect_balloonMaxTurnAngle"];
			if (!_buf["playerEffect_balloonTurnSpeed"].IsNumber)
			{
				throw new SerializationException();
			}
			PlayerEffectBalloonTurnSpeed = _buf["playerEffect_balloonTurnSpeed"];
			if (!_buf["playerEffect_balloonCollisionRadius"].IsNumber)
			{
				throw new SerializationException();
			}
			PlayerEffectBalloonCollisionRadius = _buf["playerEffect_balloonCollisionRadius"];
			if (!_buf["playerEffect_balloonHitEffectDurationRange"].IsObject)
			{
				throw new SerializationException();
			}
			PlayerEffectBalloonHitEffectDurationRange = vector2.Deserializevector2(_buf["playerEffect_balloonHitEffectDurationRange"]);
			if (!_buf["playerEffect_balloonHitTeacherTrickCount"].IsNumber)
			{
				throw new SerializationException();
			}
			PlayerEffectBalloonHitTeacherTrickCount = _buf["playerEffect_balloonHitTeacherTrickCount"];
			if (!_buf["playerEffect_balloonScreenFadeStartRatio"].IsNumber)
			{
				throw new SerializationException();
			}
			PlayerEffectBalloonScreenFadeStartRatio = _buf["playerEffect_balloonScreenFadeStartRatio"];
			if (!_buf["snake_boardWidth"].IsNumber)
			{
				throw new SerializationException();
			}
			SnakeBoardWidth = _buf["snake_boardWidth"];
			if (!_buf["snake_boardHeight"].IsNumber)
			{
				throw new SerializationException();
			}
			SnakeBoardHeight = _buf["snake_boardHeight"];
			if (!_buf["playerEffect_snakeStepInterval"].IsNumber)
			{
				throw new SerializationException();
			}
			PlayerEffectSnakeStepInterval = _buf["playerEffect_snakeStepInterval"];
			if (!_buf["playerEffect_snakeGameFoodCount"].IsNumber)
			{
				throw new SerializationException();
			}
			PlayerEffectSnakeGameFoodCount = _buf["playerEffect_snakeGameFoodCount"];
			if (!_buf["playerEffect_snakeGameTrickCount"].IsNumber)
			{
				throw new SerializationException();
			}
			PlayerEffectSnakeGameTrickCount = _buf["playerEffect_snakeGameTrickCount"];
			if (!_buf["playerEffect_tetrisLineTrickCount"].IsNumber)
			{
				throw new SerializationException();
			}
			PlayerEffectTetrisLineTrickCount = _buf["playerEffect_tetrisLineTrickCount"];
			if (!_buf["playerEffect_tetrisStepInterval"].IsNumber)
			{
				throw new SerializationException();
			}
			PlayerEffectTetrisStepInterval = _buf["playerEffect_tetrisStepInterval"];
			if (!_buf["playerEffect_tetrisSoftDropMultiplier"].IsNumber)
			{
				throw new SerializationException();
			}
			PlayerEffectTetrisSoftDropMultiplier = _buf["playerEffect_tetrisSoftDropMultiplier"];
			if (!_buf["playerEffect_tetrisItemSpawnChance"].IsNumber)
			{
				throw new SerializationException();
			}
			PlayerEffectTetrisItemSpawnChance = _buf["playerEffect_tetrisItemSpawnChance"];
			if (!_buf["playerEffect_breakoutBrickTrickCount"].IsNumber)
			{
				throw new SerializationException();
			}
			PlayerEffectBreakoutBrickTrickCount = _buf["playerEffect_breakoutBrickTrickCount"];
			if (!_buf["playerEffect_breakoutItemSpawnChance"].IsNumber)
			{
				throw new SerializationException();
			}
			PlayerEffectBreakoutItemSpawnChance = _buf["playerEffect_breakoutItemSpawnChance"];
			if (!_buf["playerEffect_breakoutBallSpeed"].IsNumber)
			{
				throw new SerializationException();
			}
			PlayerEffectBreakoutBallSpeed = _buf["playerEffect_breakoutBallSpeed"];
			if (!_buf["playerEffect_breakoutPaddleSpeed"].IsNumber)
			{
				throw new SerializationException();
			}
			PlayerEffectBreakoutPaddleSpeed = _buf["playerEffect_breakoutPaddleSpeed"];
			if (!_buf["playerEffect_goldMinerSmallGoldTrickCount"].IsNumber)
			{
				throw new SerializationException();
			}
			PlayerEffectGoldMinerSmallGoldTrickCount = _buf["playerEffect_goldMinerSmallGoldTrickCount"];
			if (!_buf["playerEffect_goldMinerMediumGoldTrickCount"].IsNumber)
			{
				throw new SerializationException();
			}
			PlayerEffectGoldMinerMediumGoldTrickCount = _buf["playerEffect_goldMinerMediumGoldTrickCount"];
			if (!_buf["playerEffect_goldMinerLargeGoldTrickCount"].IsNumber)
			{
				throw new SerializationException();
			}
			PlayerEffectGoldMinerLargeGoldTrickCount = _buf["playerEffect_goldMinerLargeGoldTrickCount"];
			if (!_buf["playerEffect_goldMinerSmallReturnSpeed"].IsNumber)
			{
				throw new SerializationException();
			}
			PlayerEffectGoldMinerSmallReturnSpeed = _buf["playerEffect_goldMinerSmallReturnSpeed"];
			if (!_buf["playerEffect_goldMinerMediumReturnSpeed"].IsNumber)
			{
				throw new SerializationException();
			}
			PlayerEffectGoldMinerMediumReturnSpeed = _buf["playerEffect_goldMinerMediumReturnSpeed"];
			if (!_buf["playerEffect_goldMinerLargeReturnSpeed"].IsNumber)
			{
				throw new SerializationException();
			}
			PlayerEffectGoldMinerLargeReturnSpeed = _buf["playerEffect_goldMinerLargeReturnSpeed"];
			if (!_buf["playerEffect_goldMinerItemSpawnChance"].IsNumber)
			{
				throw new SerializationException();
			}
			PlayerEffectGoldMinerItemSpawnChance = _buf["playerEffect_goldMinerItemSpawnChance"];
			if (!_buf["playerEffect_goldMinerSwingSpeed"].IsNumber)
			{
				throw new SerializationException();
			}
			PlayerEffectGoldMinerSwingSpeed = _buf["playerEffect_goldMinerSwingSpeed"];
			if (!_buf["playerEffect_goldMinerLaunchSpeed"].IsNumber)
			{
				throw new SerializationException();
			}
			PlayerEffectGoldMinerLaunchSpeed = _buf["playerEffect_goldMinerLaunchSpeed"];
			if (!_buf["teacher_energyDrainTicksPerSecond"].IsNumber)
			{
				throw new SerializationException();
			}
			TeacherEnergyDrainTicksPerSecond = _buf["teacher_energyDrainTicksPerSecond"];
			if (!_buf["interaction_blackboardEnergyTicksPerSecond"].IsNumber)
			{
				throw new SerializationException();
			}
			InteractionBlackboardEnergyTicksPerSecond = _buf["interaction_blackboardEnergyTicksPerSecond"];
			JSONNode jSONNode = _buf["itemWeight_normalItemIds"];
			if (!jSONNode.IsArray)
			{
				throw new SerializationException();
			}
			ItemWeightNormalItemIds = new List<int>(jSONNode.Count);
			foreach (JSONNode child in jSONNode.Children)
			{
				if (!child.IsNumber)
				{
					throw new SerializationException();
				}
				int item = child;
				ItemWeightNormalItemIds.Add(item);
			}
			JSONNode jSONNode2 = _buf["itemWeight_powerfulItemIds"];
			if (!jSONNode2.IsArray)
			{
				throw new SerializationException();
			}
			ItemWeightPowerfulItemIds = new List<int>(jSONNode2.Count);
			foreach (JSONNode child2 in jSONNode2.Children)
			{
				if (!child2.IsNumber)
				{
					throw new SerializationException();
				}
				int item2 = child2;
				ItemWeightPowerfulItemIds.Add(item2);
			}
			if (!_buf["itemWeight_normalProgressFactor"].IsNumber)
			{
				throw new SerializationException();
			}
			ItemWeightNormalProgressFactor = _buf["itemWeight_normalProgressFactor"];
			if (!_buf["itemWeight_normalMinMultiplier"].IsNumber)
			{
				throw new SerializationException();
			}
			ItemWeightNormalMinMultiplier = _buf["itemWeight_normalMinMultiplier"];
			if (!_buf["itemWeight_normalMaxMultiplier"].IsNumber)
			{
				throw new SerializationException();
			}
			ItemWeightNormalMaxMultiplier = _buf["itemWeight_normalMaxMultiplier"];
			if (!_buf["itemWeight_powerfulProgressFactor"].IsNumber)
			{
				throw new SerializationException();
			}
			ItemWeightPowerfulProgressFactor = _buf["itemWeight_powerfulProgressFactor"];
			if (!_buf["itemWeight_powerfulMinMultiplier"].IsNumber)
			{
				throw new SerializationException();
			}
			ItemWeightPowerfulMinMultiplier = _buf["itemWeight_powerfulMinMultiplier"];
			if (!_buf["itemWeight_powerfulMaxMultiplier"].IsNumber)
			{
				throw new SerializationException();
			}
			ItemWeightPowerfulMaxMultiplier = _buf["itemWeight_powerfulMaxMultiplier"];
			if (!_buf["interaction_iceBoxOpenHoldDuration"].IsNumber)
			{
				throw new SerializationException();
			}
			InteractionIceBoxOpenHoldDuration = _buf["interaction_iceBoxOpenHoldDuration"];
			if (!_buf["teacher_rightSkillCooldown"].IsNumber)
			{
				throw new SerializationException();
			}
			TeacherRightSkillCooldown = _buf["teacher_rightSkillCooldown"];
			if (!_buf["teacher_eraserRange"].IsNumber)
			{
				throw new SerializationException();
			}
			TeacherEraserRange = _buf["teacher_eraserRange"];
			if (!_buf["teacher_eraserExplosionRadius"].IsNumber)
			{
				throw new SerializationException();
			}
			TeacherEraserExplosionRadius = _buf["teacher_eraserExplosionRadius"];
			if (!_buf["teacher_superWaveShakeRadius"].IsNumber)
			{
				throw new SerializationException();
			}
			TeacherSuperWaveShakeRadius = _buf["teacher_superWaveShakeRadius"];
			JSONNode jSONNode3 = _buf["interaction_dormitoryDoorHoldDuration"];
			if (jSONNode3.Tag != JSONNodeType.None && jSONNode3.Tag != JSONNodeType.NullValue)
			{
				if (!jSONNode3.IsNumber)
				{
					throw new SerializationException();
				}
				InteractionDormitoryDoorHoldDuration = jSONNode3;
			}
			else
			{
				InteractionDormitoryDoorHoldDuration = null;
			}
			if (!_buf["playerEffect_snakeItemSpawnChance"].IsNumber)
			{
				throw new SerializationException();
			}
			PlayerEffectSnakeItemSpawnChance = _buf["playerEffect_snakeItemSpawnChance"];
			if (!_buf["itemWeight_captureTimeConstant"].IsNumber)
			{
				throw new SerializationException();
			}
			ItemWeightCaptureTimeConstant = _buf["itemWeight_captureTimeConstant"];
			JSONNode jSONNode4 = _buf["itemWeight_progressGapPoints"];
			if (!jSONNode4.IsArray)
			{
				throw new SerializationException();
			}
			ItemWeightProgressGapPoints = new List<float>(jSONNode4.Count);
			foreach (JSONNode child3 in jSONNode4.Children)
			{
				if (!child3.IsNumber)
				{
					throw new SerializationException();
				}
				float item3 = child3;
				ItemWeightProgressGapPoints.Add(item3);
			}
			JSONNode jSONNode5 = _buf["itemWeight_progressMultipliers"];
			if (!jSONNode5.IsArray)
			{
				throw new SerializationException();
			}
			ItemWeightProgressMultipliers = new List<float>(jSONNode5.Count);
			foreach (JSONNode child4 in jSONNode5.Children)
			{
				if (!child4.IsNumber)
				{
					throw new SerializationException();
				}
				float item4 = child4;
				ItemWeightProgressMultipliers.Add(item4);
			}
			JSONNode jSONNode6 = _buf["itemWeight_refillCooldownSeconds"];
			if (jSONNode6.Tag != JSONNodeType.None && jSONNode6.Tag != JSONNodeType.NullValue)
			{
				if (!jSONNode6.IsNumber)
				{
					throw new SerializationException();
				}
				ItemWeightRefillCooldownSeconds = jSONNode6;
			}
			else
			{
				ItemWeightRefillCooldownSeconds = null;
			}
			if (!_buf["cleaning_initialLeftoversCount"].IsNumber)
			{
				throw new SerializationException();
			}
			CleaningInitialLeftoversCount = _buf["cleaning_initialLeftoversCount"];
			if (!_buf["cleaning_initialLeftoversSpacing"].IsNumber)
			{
				throw new SerializationException();
			}
			CleaningInitialLeftoversSpacing = _buf["cleaning_initialLeftoversSpacing"];
			if (!_buf["cleaning_npcSpawnCount"].IsNumber)
			{
				throw new SerializationException();
			}
			CleaningNpcSpawnCount = _buf["cleaning_npcSpawnCount"];
			if (!_buf["cleaning_exteriorLeftoversCount"].IsNumber)
			{
				throw new SerializationException();
			}
			CleaningExteriorLeftoversCount = _buf["cleaning_exteriorLeftoversCount"];
			if (!_buf["cleaning_foodDrawerCount"].IsNumber)
			{
				throw new SerializationException();
			}
			CleaningFoodDrawerCount = _buf["cleaning_foodDrawerCount"];
			if (!_buf["art_prankPicturePercent"].IsNumber)
			{
				throw new SerializationException();
			}
			ArtPrankPicturePercent = _buf["art_prankPicturePercent"];
			if (!_buf["art_prankPictureTrickCount"].IsNumber)
			{
				throw new SerializationException();
			}
			ArtPrankPictureTrickCount = _buf["art_prankPictureTrickCount"];
			if (!_buf["art_prankCompletionPercent"].IsNumber)
			{
				throw new SerializationException();
			}
			ArtPrankCompletionPercent = _buf["art_prankCompletionPercent"];
			if (!_buf["backrooms_entranceChancePercent"].IsNumber)
			{
				throw new SerializationException();
			}
			BackroomsEntranceChancePercent = _buf["backrooms_entranceChancePercent"];
		}

		public static GameSetting DeserializeGameSetting(JSONNode _buf)
		{
			return new GameSetting(_buf);
		}

		public override int GetTypeId()
		{
			return -774697506;
		}

		public void ResolveRef(Tables tables)
		{
		}

		public override string ToString()
		{
			string[] array = new string[421];
			array[0] = "{ levelMaxPrepareTimeCount:";
			float levelMaxPrepareTimeCount = LevelMaxPrepareTimeCount;
			array[1] = levelMaxPrepareTimeCount.ToString();
			array[2] = ",levelMaxFinishTimeCount:";
			levelMaxPrepareTimeCount = LevelMaxFinishTimeCount;
			array[3] = levelMaxPrepareTimeCount.ToString();
			array[4] = ",levelScoreFormulaK:";
			levelMaxPrepareTimeCount = LevelScoreFormulaK;
			array[5] = levelMaxPrepareTimeCount.ToString();
			array[6] = ",levelScoreFormulaMmax:";
			levelMaxPrepareTimeCount = LevelScoreFormulaMmax;
			array[7] = levelMaxPrepareTimeCount.ToString();
			array[8] = ",mechanismSecondGrantProgressMultiplier:";
			levelMaxPrepareTimeCount = MechanismSecondGrantProgressMultiplier;
			array[9] = levelMaxPrepareTimeCount.ToString();
			array[10] = ",mechanismThirdGrantProgressMultiplier:";
			levelMaxPrepareTimeCount = MechanismThirdGrantProgressMultiplier;
			array[11] = levelMaxPrepareTimeCount.ToString();
			array[12] = ",mechanismUsesGrantedPerNode:";
			int mechanismUsesGrantedPerNode = MechanismUsesGrantedPerNode;
			array[13] = mechanismUsesGrantedPerNode.ToString();
			array[14] = ",npcDefaultSpawnCount:";
			mechanismUsesGrantedPerNode = NpcDefaultSpawnCount;
			array[15] = mechanismUsesGrantedPerNode.ToString();
			array[16] = ",interactionRayDistance:";
			levelMaxPrepareTimeCount = InteractionRayDistance;
			array[17] = levelMaxPrepareTimeCount.ToString();
			array[18] = ",interactionTeacherDistance:";
			levelMaxPrepareTimeCount = InteractionTeacherDistance;
			array[19] = levelMaxPrepareTimeCount.ToString();
			array[20] = ",interactionStudentDistance:";
			levelMaxPrepareTimeCount = InteractionStudentDistance;
			array[21] = levelMaxPrepareTimeCount.ToString();
			array[22] = ",interactionItemUseDistance:";
			levelMaxPrepareTimeCount = InteractionItemUseDistance;
			array[23] = levelMaxPrepareTimeCount.ToString();
			array[24] = ",interactionSkillTargetDistance:";
			levelMaxPrepareTimeCount = InteractionSkillTargetDistance;
			array[25] = levelMaxPrepareTimeCount.ToString();
			array[26] = ",movementRunningFactor:";
			levelMaxPrepareTimeCount = MovementRunningFactor;
			array[27] = levelMaxPrepareTimeCount.ToString();
			array[28] = ",movementBackwardFactor:";
			levelMaxPrepareTimeCount = MovementBackwardFactor;
			array[29] = levelMaxPrepareTimeCount.ToString();
			array[30] = ",movementVelocitySmoothTime:";
			levelMaxPrepareTimeCount = MovementVelocitySmoothTime;
			array[31] = levelMaxPrepareTimeCount.ToString();
			array[32] = ",movementTeacherRunwayFactor:";
			levelMaxPrepareTimeCount = MovementTeacherRunwayFactor;
			array[33] = levelMaxPrepareTimeCount.ToString();
			array[34] = ",movementStudentRunwayFactor:";
			levelMaxPrepareTimeCount = MovementStudentRunwayFactor;
			array[35] = levelMaxPrepareTimeCount.ToString();
			array[36] = ",sprintEnergyCostPerTick:";
			levelMaxPrepareTimeCount = SprintEnergyCostPerTick;
			array[37] = levelMaxPrepareTimeCount.ToString();
			array[38] = ",sprintEnergyTicksPerSecond:";
			mechanismUsesGrantedPerNode = SprintEnergyTicksPerSecond;
			array[39] = mechanismUsesGrantedPerNode.ToString();
			array[40] = ",movementAirAcceleration:";
			levelMaxPrepareTimeCount = MovementAirAcceleration;
			array[41] = levelMaxPrepareTimeCount.ToString();
			array[42] = ",movementFallGravityMultiplier:";
			levelMaxPrepareTimeCount = MovementFallGravityMultiplier;
			array[43] = levelMaxPrepareTimeCount.ToString();
			array[44] = ",movementMaxWalkableSlopeAngle:";
			levelMaxPrepareTimeCount = MovementMaxWalkableSlopeAngle;
			array[45] = levelMaxPrepareTimeCount.ToString();
			array[46] = ",movementGroundProbeDistance:";
			levelMaxPrepareTimeCount = MovementGroundProbeDistance;
			array[47] = levelMaxPrepareTimeCount.ToString();
			array[48] = ",movementMaxGroundRiseSpeed:";
			levelMaxPrepareTimeCount = MovementMaxGroundRiseSpeed;
			array[49] = levelMaxPrepareTimeCount.ToString();
			array[50] = ",movementGroundSlopeSampleDistance:";
			levelMaxPrepareTimeCount = MovementGroundSlopeSampleDistance;
			array[51] = levelMaxPrepareTimeCount.ToString();
			array[52] = ",movementGroundSlopeNormalTolerance:";
			levelMaxPrepareTimeCount = MovementGroundSlopeNormalTolerance;
			array[53] = levelMaxPrepareTimeCount.ToString();
			array[54] = ",movementMaxStepHeight:";
			levelMaxPrepareTimeCount = MovementMaxStepHeight;
			array[55] = levelMaxPrepareTimeCount.ToString();
			array[56] = ",movementCrawlMaxStepHeight:";
			levelMaxPrepareTimeCount = MovementCrawlMaxStepHeight;
			array[57] = levelMaxPrepareTimeCount.ToString();
			array[58] = ",movementStepMinHeight:";
			levelMaxPrepareTimeCount = MovementStepMinHeight;
			array[59] = levelMaxPrepareTimeCount.ToString();
			array[60] = ",movementStepProbeDistance:";
			levelMaxPrepareTimeCount = MovementStepProbeDistance;
			array[61] = levelMaxPrepareTimeCount.ToString();
			array[62] = ",movementStepSkin:";
			levelMaxPrepareTimeCount = MovementStepSkin;
			array[63] = levelMaxPrepareTimeCount.ToString();
			array[64] = ",movementStepUpSpeed:";
			levelMaxPrepareTimeCount = MovementStepUpSpeed;
			array[65] = levelMaxPrepareTimeCount.ToString();
			array[66] = ",movementWallSpeedRetention:";
			levelMaxPrepareTimeCount = MovementWallSpeedRetention;
			array[67] = levelMaxPrepareTimeCount.ToString();
			array[68] = ",movementWallMinSlideIntent:";
			levelMaxPrepareTimeCount = MovementWallMinSlideIntent;
			array[69] = levelMaxPrepareTimeCount.ToString();
			array[70] = ",movementWallQuerySkin:";
			levelMaxPrepareTimeCount = MovementWallQuerySkin;
			array[71] = levelMaxPrepareTimeCount.ToString();
			array[72] = ",movementWallCornerAssistAngle:";
			levelMaxPrepareTimeCount = MovementWallCornerAssistAngle;
			array[73] = levelMaxPrepareTimeCount.ToString();
			array[74] = ",movementWallMaxCornerCorrection:";
			levelMaxPrepareTimeCount = MovementWallMaxCornerCorrection;
			array[75] = levelMaxPrepareTimeCount.ToString();
			array[76] = ",movementCrawlStandSearchRadius:";
			levelMaxPrepareTimeCount = MovementCrawlStandSearchRadius;
			array[77] = levelMaxPrepareTimeCount.ToString();
			array[78] = ",movementCrawlStandSampleSpacing:";
			levelMaxPrepareTimeCount = MovementCrawlStandSampleSpacing;
			array[79] = levelMaxPrepareTimeCount.ToString();
			array[80] = ",movementCrawlStandMaxHeightDifference:";
			levelMaxPrepareTimeCount = MovementCrawlStandMaxHeightDifference;
			array[81] = levelMaxPrepareTimeCount.ToString();
			array[82] = ",teacherMaxSkillEnergy:";
			levelMaxPrepareTimeCount = TeacherMaxSkillEnergy;
			array[83] = levelMaxPrepareTimeCount.ToString();
			array[84] = ",teacherCallEnergyCost:";
			levelMaxPrepareTimeCount = TeacherCallEnergyCost;
			array[85] = levelMaxPrepareTimeCount.ToString();
			array[86] = ",teacherArrestDistance:";
			levelMaxPrepareTimeCount = TeacherArrestDistance;
			array[87] = levelMaxPrepareTimeCount.ToString();
			array[88] = ",teacherEnergyPunish:";
			levelMaxPrepareTimeCount = TeacherEnergyPunish;
			array[89] = levelMaxPrepareTimeCount.ToString();
			array[90] = ",teacherCatchInputDelay:";
			levelMaxPrepareTimeCount = TeacherCatchInputDelay;
			array[91] = levelMaxPrepareTimeCount.ToString();
			array[92] = ",teacherMeleeEnergyCost:";
			levelMaxPrepareTimeCount = TeacherMeleeEnergyCost;
			array[93] = levelMaxPrepareTimeCount.ToString();
			array[94] = ",teacherVoiceSenseMemoryDuration:";
			levelMaxPrepareTimeCount = TeacherVoiceSenseMemoryDuration;
			array[95] = levelMaxPrepareTimeCount.ToString();
			array[96] = ",teacherStudentStunDuration:";
			levelMaxPrepareTimeCount = TeacherStudentStunDuration;
			array[97] = levelMaxPrepareTimeCount.ToString();
			array[98] = ",teacherTeacherStunDuration:";
			levelMaxPrepareTimeCount = TeacherTeacherStunDuration;
			array[99] = levelMaxPrepareTimeCount.ToString();
			array[100] = ",teacherChalkAimRayDistance:";
			levelMaxPrepareTimeCount = TeacherChalkAimRayDistance;
			array[101] = levelMaxPrepareTimeCount.ToString();
			array[102] = ",projectileChalkCollisionRadius:";
			levelMaxPrepareTimeCount = ProjectileChalkCollisionRadius;
			array[103] = levelMaxPrepareTimeCount.ToString();
			array[104] = ",projectileChalkMaxFlightDuration:";
			levelMaxPrepareTimeCount = ProjectileChalkMaxFlightDuration;
			array[105] = levelMaxPrepareTimeCount.ToString();
			array[106] = ",teacherSlashHorizontalWindup:";
			levelMaxPrepareTimeCount = TeacherSlashHorizontalWindup;
			array[107] = levelMaxPrepareTimeCount.ToString();
			array[108] = ",teacherSlashHorizontalSwing:";
			levelMaxPrepareTimeCount = TeacherSlashHorizontalSwing;
			array[109] = levelMaxPrepareTimeCount.ToString();
			array[110] = ",teacherSlashHorizontalReleaseFrame:";
			levelMaxPrepareTimeCount = TeacherSlashHorizontalReleaseFrame;
			array[111] = levelMaxPrepareTimeCount.ToString();
			array[112] = ",teacherSlashHorizontalRecovery:";
			levelMaxPrepareTimeCount = TeacherSlashHorizontalRecovery;
			array[113] = levelMaxPrepareTimeCount.ToString();
			array[114] = ",teacherSlashVerticalSpeed:";
			levelMaxPrepareTimeCount = TeacherSlashVerticalSpeed;
			array[115] = levelMaxPrepareTimeCount.ToString();
			array[116] = ",teacherSlashVerticalRange:";
			levelMaxPrepareTimeCount = TeacherSlashVerticalRange;
			array[117] = levelMaxPrepareTimeCount.ToString();
			array[118] = ",teacherSlashVerticalBoxSize:";
			array[119] = TeacherSlashVerticalBoxSize.ToString();
			array[120] = ",teacherSlashVerticalLaunchSideOffset:";
			levelMaxPrepareTimeCount = TeacherSlashVerticalLaunchSideOffset;
			array[121] = levelMaxPrepareTimeCount.ToString();
			array[122] = ",teacherSlashVerticalWindup:";
			levelMaxPrepareTimeCount = TeacherSlashVerticalWindup;
			array[123] = levelMaxPrepareTimeCount.ToString();
			array[124] = ",teacherSlashVerticalSwing:";
			levelMaxPrepareTimeCount = TeacherSlashVerticalSwing;
			array[125] = levelMaxPrepareTimeCount.ToString();
			array[126] = ",teacherSlashVerticalReleaseFrame:";
			levelMaxPrepareTimeCount = TeacherSlashVerticalReleaseFrame;
			array[127] = levelMaxPrepareTimeCount.ToString();
			array[128] = ",teacherSlashVerticalRecovery:";
			levelMaxPrepareTimeCount = TeacherSlashVerticalRecovery;
			array[129] = levelMaxPrepareTimeCount.ToString();
			array[130] = ",teacherMeleeHitContactTolerance:";
			levelMaxPrepareTimeCount = TeacherMeleeHitContactTolerance;
			array[131] = levelMaxPrepareTimeCount.ToString();
			array[132] = ",teacherMeleeRadius:";
			levelMaxPrepareTimeCount = TeacherMeleeRadius;
			array[133] = levelMaxPrepareTimeCount.ToString();
			array[134] = ",teacherMeleeAngle:";
			levelMaxPrepareTimeCount = TeacherMeleeAngle;
			array[135] = levelMaxPrepareTimeCount.ToString();
			array[136] = ",teacherMeleeThickness:";
			levelMaxPrepareTimeCount = TeacherMeleeThickness;
			array[137] = levelMaxPrepareTimeCount.ToString();
			array[138] = ",teacherMeleeLength:";
			levelMaxPrepareTimeCount = TeacherMeleeLength;
			array[139] = levelMaxPrepareTimeCount.ToString();
			array[140] = ",teacherMeleeWidth:";
			levelMaxPrepareTimeCount = TeacherMeleeWidth;
			array[141] = levelMaxPrepareTimeCount.ToString();
			array[142] = ",interactionStudentGrabExtraDistance:";
			levelMaxPrepareTimeCount = InteractionStudentGrabExtraDistance;
			array[143] = levelMaxPrepareTimeCount.ToString();
			array[144] = ",teacherTakeShieldExtraDistance:";
			levelMaxPrepareTimeCount = TeacherTakeShieldExtraDistance;
			array[145] = levelMaxPrepareTimeCount.ToString();
			array[146] = ",combatShieldBodyHitboxRadius:";
			levelMaxPrepareTimeCount = CombatShieldBodyHitboxRadius;
			array[147] = levelMaxPrepareTimeCount.ToString();
			array[148] = ",combatShieldBodyHitboxHeight:";
			levelMaxPrepareTimeCount = CombatShieldBodyHitboxHeight;
			array[149] = levelMaxPrepareTimeCount.ToString();
			array[150] = ",combatShieldHeadHitboxRadius:";
			levelMaxPrepareTimeCount = CombatShieldHeadHitboxRadius;
			array[151] = levelMaxPrepareTimeCount.ToString();
			array[152] = ",interactionBlackboardHoldTime:";
			levelMaxPrepareTimeCount = InteractionBlackboardHoldTime;
			array[153] = levelMaxPrepareTimeCount.ToString();
			array[154] = ",interactionBlackboardCooldown:";
			levelMaxPrepareTimeCount = InteractionBlackboardCooldown;
			array[155] = levelMaxPrepareTimeCount.ToString();
			array[156] = ",interactionBlackboardReduceSpeed:";
			levelMaxPrepareTimeCount = InteractionBlackboardReduceSpeed;
			array[157] = levelMaxPrepareTimeCount.ToString();
			array[158] = ",interactionExamWriteSeconds:";
			levelMaxPrepareTimeCount = InteractionExamWriteSeconds;
			array[159] = levelMaxPrepareTimeCount.ToString();
			array[160] = ",interactionExamPeekSeconds:";
			levelMaxPrepareTimeCount = InteractionExamPeekSeconds;
			array[161] = levelMaxPrepareTimeCount.ToString();
			array[162] = ",interactionExamPeekInspirationSeconds:";
			levelMaxPrepareTimeCount = InteractionExamPeekInspirationSeconds;
			array[163] = levelMaxPrepareTimeCount.ToString();
			array[164] = ",examPaperFoldDuration:";
			levelMaxPrepareTimeCount = ExamPaperFoldDuration;
			array[165] = levelMaxPrepareTimeCount.ToString();
			array[166] = ",examQuestion01Score:";
			mechanismUsesGrantedPerNode = ExamQuestion01Score;
			array[167] = mechanismUsesGrantedPerNode.ToString();
			array[168] = ",examQuestion02Score:";
			mechanismUsesGrantedPerNode = ExamQuestion02Score;
			array[169] = mechanismUsesGrantedPerNode.ToString();
			array[170] = ",examQuestion03Score:";
			mechanismUsesGrantedPerNode = ExamQuestion03Score;
			array[171] = mechanismUsesGrantedPerNode.ToString();
			array[172] = ",examQuestion04Score:";
			mechanismUsesGrantedPerNode = ExamQuestion04Score;
			array[173] = mechanismUsesGrantedPerNode.ToString();
			array[174] = ",examQuestion05Score:";
			mechanismUsesGrantedPerNode = ExamQuestion05Score;
			array[175] = mechanismUsesGrantedPerNode.ToString();
			array[176] = ",examQuestion06Score:";
			mechanismUsesGrantedPerNode = ExamQuestion06Score;
			array[177] = mechanismUsesGrantedPerNode.ToString();
			array[178] = ",examQuestion07Score:";
			mechanismUsesGrantedPerNode = ExamQuestion07Score;
			array[179] = mechanismUsesGrantedPerNode.ToString();
			array[180] = ",examQuestion08Score:";
			mechanismUsesGrantedPerNode = ExamQuestion08Score;
			array[181] = mechanismUsesGrantedPerNode.ToString();
			array[182] = ",examQuestion09Score:";
			mechanismUsesGrantedPerNode = ExamQuestion09Score;
			array[183] = mechanismUsesGrantedPerNode.ToString();
			array[184] = ",examQuestion10Score:";
			mechanismUsesGrantedPerNode = ExamQuestion10Score;
			array[185] = mechanismUsesGrantedPerNode.ToString();
			array[186] = ",examQuestion11Score:";
			mechanismUsesGrantedPerNode = ExamQuestion11Score;
			array[187] = mechanismUsesGrantedPerNode.ToString();
			array[188] = ",examQuestion12Score:";
			mechanismUsesGrantedPerNode = ExamQuestion12Score;
			array[189] = mechanismUsesGrantedPerNode.ToString();
			array[190] = ",levelConveyorBeltSpeed:";
			levelMaxPrepareTimeCount = LevelConveyorBeltSpeed;
			array[191] = levelMaxPrepareTimeCount.ToString();
			array[192] = ",levelConveyorSpawnInterval:";
			levelMaxPrepareTimeCount = LevelConveyorSpawnInterval;
			array[193] = levelMaxPrepareTimeCount.ToString();
			array[194] = ",levelConveyorInitialSpawnChancePercent:";
			levelMaxPrepareTimeCount = LevelConveyorInitialSpawnChancePercent;
			array[195] = levelMaxPrepareTimeCount.ToString();
			array[196] = ",levelConveyorRefillSpawnChancePercent:";
			levelMaxPrepareTimeCount = LevelConveyorRefillSpawnChancePercent;
			array[197] = levelMaxPrepareTimeCount.ToString();
			array[198] = ",levelConveyorSingleCapacity:";
			mechanismUsesGrantedPerNode = LevelConveyorSingleCapacity;
			array[199] = mechanismUsesGrantedPerNode.ToString();
			array[200] = ",levelConveyorSingleRefillLimit:";
			mechanismUsesGrantedPerNode = LevelConveyorSingleRefillLimit;
			array[201] = mechanismUsesGrantedPerNode.ToString();
			array[202] = ",levelConveyorThreeCapacity:";
			mechanismUsesGrantedPerNode = LevelConveyorThreeCapacity;
			array[203] = mechanismUsesGrantedPerNode.ToString();
			array[204] = ",levelConveyorThreeRefillLimit:";
			mechanismUsesGrantedPerNode = LevelConveyorThreeRefillLimit;
			array[205] = mechanismUsesGrantedPerNode.ToString();
			array[206] = ",levelConveyorFourCapacity:";
			mechanismUsesGrantedPerNode = LevelConveyorFourCapacity;
			array[207] = mechanismUsesGrantedPerNode.ToString();
			array[208] = ",levelConveyorFourRefillLimit:";
			mechanismUsesGrantedPerNode = LevelConveyorFourRefillLimit;
			array[209] = mechanismUsesGrantedPerNode.ToString();
			array[210] = ",interactionSeatedConveyorExtraDistance:";
			levelMaxPrepareTimeCount = InteractionSeatedConveyorExtraDistance;
			array[211] = levelMaxPrepareTimeCount.ToString();
			array[212] = ",playerHotPotInterecct:";
			bool playerHotPotInterecct = PlayerHotPotInterecct;
			array[213] = playerHotPotInterecct.ToString();
			array[214] = ",interactionHotPotDistance:";
			levelMaxPrepareTimeCount = InteractionHotPotDistance;
			array[215] = levelMaxPrepareTimeCount.ToString();
			array[216] = ",interactionHotPotIngredientPickupDistance:";
			levelMaxPrepareTimeCount = InteractionHotPotIngredientPickupDistance;
			array[217] = levelMaxPrepareTimeCount.ToString();
			array[218] = ",interactionHotPotPlateDistance:";
			levelMaxPrepareTimeCount = InteractionHotPotPlateDistance;
			array[219] = levelMaxPrepareTimeCount.ToString();
			array[220] = ",hotPotCookingAreaRadius:";
			levelMaxPrepareTimeCount = HotPotCookingAreaRadius;
			array[221] = levelMaxPrepareTimeCount.ToString();
			array[222] = ",interactionBackDoorHoldDuration:";
			levelMaxPrepareTimeCount = InteractionBackDoorHoldDuration;
			array[223] = levelMaxPrepareTimeCount.ToString();
			array[224] = ",npcDoorInteractionDistance:";
			levelMaxPrepareTimeCount = NpcDoorInteractionDistance;
			array[225] = levelMaxPrepareTimeCount.ToString();
			array[226] = ",interactionVendingHoldDuration:";
			levelMaxPrepareTimeCount = InteractionVendingHoldDuration;
			array[227] = levelMaxPrepareTimeCount.ToString();
			array[228] = ",interactionVendingServerDistance:";
			levelMaxPrepareTimeCount = InteractionVendingServerDistance;
			array[229] = levelMaxPrepareTimeCount.ToString();
			array[230] = ",interactionBroadcastHoldDuration:";
			levelMaxPrepareTimeCount = InteractionBroadcastHoldDuration;
			array[231] = levelMaxPrepareTimeCount.ToString();
			array[232] = ",interactionPlaygroundBroadcastDistance:";
			levelMaxPrepareTimeCount = InteractionPlaygroundBroadcastDistance;
			array[233] = levelMaxPrepareTimeCount.ToString();
			array[234] = ",playgroundMusicScorePerTick:";
			levelMaxPrepareTimeCount = PlaygroundMusicScorePerTick;
			array[235] = levelMaxPrepareTimeCount.ToString();
			array[236] = ",playgroundMusicScoreTickInterval:";
			levelMaxPrepareTimeCount = PlaygroundMusicScoreTickInterval;
			array[237] = levelMaxPrepareTimeCount.ToString();
			array[238] = ",interactionSportsEquipmentDistance:";
			levelMaxPrepareTimeCount = InteractionSportsEquipmentDistance;
			array[239] = levelMaxPrepareTimeCount.ToString();
			array[240] = ",npcSportsReservationDuration:";
			levelMaxPrepareTimeCount = NpcSportsReservationDuration;
			array[241] = levelMaxPrepareTimeCount.ToString();
			array[242] = ",interactionBedDistance:";
			levelMaxPrepareTimeCount = InteractionBedDistance;
			array[243] = levelMaxPrepareTimeCount.ToString();
			array[244] = ",interactionLightSwitchHoldDuration:";
			levelMaxPrepareTimeCount = InteractionLightSwitchHoldDuration;
			array[245] = levelMaxPrepareTimeCount.ToString();
			array[246] = ",dormitoryRoom1InitialLightOn:";
			playerHotPotInterecct = DormitoryRoom1InitialLightOn;
			array[247] = playerHotPotInterecct.ToString();
			array[248] = ",dormitoryRoom2InitialLightOn:";
			playerHotPotInterecct = DormitoryRoom2InitialLightOn;
			array[249] = playerHotPotInterecct.ToString();
			array[250] = ",dormitoryRoom3InitialLightOn:";
			playerHotPotInterecct = DormitoryRoom3InitialLightOn;
			array[251] = playerHotPotInterecct.ToString();
			array[252] = ",dormitoryRoom4InitialLightOn:";
			playerHotPotInterecct = DormitoryRoom4InitialLightOn;
			array[253] = playerHotPotInterecct.ToString();
			array[254] = ",levelClogProbability:";
			levelMaxPrepareTimeCount = LevelClogProbability;
			array[255] = levelMaxPrepareTimeCount.ToString();
			array[256] = ",levelUnclogDuration:";
			levelMaxPrepareTimeCount = LevelUnclogDuration;
			array[257] = levelMaxPrepareTimeCount.ToString();
			array[258] = ",levelNpcCloseDoorDelay:";
			levelMaxPrepareTimeCount = LevelNpcCloseDoorDelay;
			array[259] = levelMaxPrepareTimeCount.ToString();
			array[260] = ",toiletInsertFlushDuration:";
			levelMaxPrepareTimeCount = ToiletInsertFlushDuration;
			array[261] = levelMaxPrepareTimeCount.ToString();
			array[262] = ",surveillanceModelInitialYaw:";
			levelMaxPrepareTimeCount = SurveillanceModelInitialYaw;
			array[263] = levelMaxPrepareTimeCount.ToString();
			array[264] = ",surveillanceModelMinYaw:";
			levelMaxPrepareTimeCount = SurveillanceModelMinYaw;
			array[265] = levelMaxPrepareTimeCount.ToString();
			array[266] = ",surveillanceModelMaxYaw:";
			levelMaxPrepareTimeCount = SurveillanceModelMaxYaw;
			array[267] = levelMaxPrepareTimeCount.ToString();
			array[268] = ",levelSurveillanceYawSpeed:";
			levelMaxPrepareTimeCount = LevelSurveillanceYawSpeed;
			array[269] = levelMaxPrepareTimeCount.ToString();
			array[270] = ",levelSurveillanceYawLimitStayTime:";
			levelMaxPrepareTimeCount = LevelSurveillanceYawLimitStayTime;
			array[271] = levelMaxPrepareTimeCount.ToString();
			array[272] = ",levelSurveillanceFieldOfView:";
			levelMaxPrepareTimeCount = LevelSurveillanceFieldOfView;
			array[273] = levelMaxPrepareTimeCount.ToString();
			array[274] = ",levelSurveillanceDetectionDistance:";
			levelMaxPrepareTimeCount = LevelSurveillanceDetectionDistance;
			array[275] = levelMaxPrepareTimeCount.ToString();
			array[276] = ",levelSurveillanceDetectionInterval:";
			levelMaxPrepareTimeCount = LevelSurveillanceDetectionInterval;
			array[277] = levelMaxPrepareTimeCount.ToString();
			array[278] = ",levelSurveillanceAlarmDuration:";
			levelMaxPrepareTimeCount = LevelSurveillanceAlarmDuration;
			array[279] = levelMaxPrepareTimeCount.ToString();
			array[280] = ",throwForwardImpulse:";
			levelMaxPrepareTimeCount = ThrowForwardImpulse;
			array[281] = levelMaxPrepareTimeCount.ToString();
			array[282] = ",throwUpwardImpulse:";
			levelMaxPrepareTimeCount = ThrowUpwardImpulse;
			array[283] = levelMaxPrepareTimeCount.ToString();
			array[284] = ",throwMaxSpeed:";
			levelMaxPrepareTimeCount = ThrowMaxSpeed;
			array[285] = levelMaxPrepareTimeCount.ToString();
			array[286] = ",throwIgnoreThrowerCollisionDuration:";
			levelMaxPrepareTimeCount = ThrowIgnoreThrowerCollisionDuration;
			array[287] = levelMaxPrepareTimeCount.ToString();
			array[288] = ",playerBalloonTestAllowFreeUse:";
			playerHotPotInterecct = PlayerBalloonTestAllowFreeUse;
			array[289] = playerHotPotInterecct.ToString();
			array[290] = ",playerEffectBubbleMaxBlowCount:";
			mechanismUsesGrantedPerNode = PlayerEffectBubbleMaxBlowCount;
			array[291] = mechanismUsesGrantedPerNode.ToString();
			array[292] = ",playerEffectBalloonFlightSpeed:";
			levelMaxPrepareTimeCount = PlayerEffectBalloonFlightSpeed;
			array[293] = levelMaxPrepareTimeCount.ToString();
			array[294] = ",playerEffectBalloonBaseFlightDuration:";
			levelMaxPrepareTimeCount = PlayerEffectBalloonBaseFlightDuration;
			array[295] = levelMaxPrepareTimeCount.ToString();
			array[296] = ",playerEffectBalloonFlightDurationPerRound:";
			levelMaxPrepareTimeCount = PlayerEffectBalloonFlightDurationPerRound;
			array[297] = levelMaxPrepareTimeCount.ToString();
			array[298] = ",playerEffectBalloonMaxFlightDuration:";
			levelMaxPrepareTimeCount = PlayerEffectBalloonMaxFlightDuration;
			array[299] = levelMaxPrepareTimeCount.ToString();
			array[300] = ",playerEffectBalloonTurnInterval:";
			array[301] = PlayerEffectBalloonTurnInterval.ToString();
			array[302] = ",playerEffectBalloonMinTurnAngle:";
			levelMaxPrepareTimeCount = PlayerEffectBalloonMinTurnAngle;
			array[303] = levelMaxPrepareTimeCount.ToString();
			array[304] = ",playerEffectBalloonMaxTurnAngle:";
			levelMaxPrepareTimeCount = PlayerEffectBalloonMaxTurnAngle;
			array[305] = levelMaxPrepareTimeCount.ToString();
			array[306] = ",playerEffectBalloonTurnSpeed:";
			levelMaxPrepareTimeCount = PlayerEffectBalloonTurnSpeed;
			array[307] = levelMaxPrepareTimeCount.ToString();
			array[308] = ",playerEffectBalloonCollisionRadius:";
			levelMaxPrepareTimeCount = PlayerEffectBalloonCollisionRadius;
			array[309] = levelMaxPrepareTimeCount.ToString();
			array[310] = ",playerEffectBalloonHitEffectDurationRange:";
			array[311] = PlayerEffectBalloonHitEffectDurationRange.ToString();
			array[312] = ",playerEffectBalloonHitTeacherTrickCount:";
			levelMaxPrepareTimeCount = PlayerEffectBalloonHitTeacherTrickCount;
			array[313] = levelMaxPrepareTimeCount.ToString();
			array[314] = ",playerEffectBalloonScreenFadeStartRatio:";
			levelMaxPrepareTimeCount = PlayerEffectBalloonScreenFadeStartRatio;
			array[315] = levelMaxPrepareTimeCount.ToString();
			array[316] = ",snakeBoardWidth:";
			mechanismUsesGrantedPerNode = SnakeBoardWidth;
			array[317] = mechanismUsesGrantedPerNode.ToString();
			array[318] = ",snakeBoardHeight:";
			mechanismUsesGrantedPerNode = SnakeBoardHeight;
			array[319] = mechanismUsesGrantedPerNode.ToString();
			array[320] = ",playerEffectSnakeStepInterval:";
			levelMaxPrepareTimeCount = PlayerEffectSnakeStepInterval;
			array[321] = levelMaxPrepareTimeCount.ToString();
			array[322] = ",playerEffectSnakeGameFoodCount:";
			mechanismUsesGrantedPerNode = PlayerEffectSnakeGameFoodCount;
			array[323] = mechanismUsesGrantedPerNode.ToString();
			array[324] = ",playerEffectSnakeGameTrickCount:";
			mechanismUsesGrantedPerNode = PlayerEffectSnakeGameTrickCount;
			array[325] = mechanismUsesGrantedPerNode.ToString();
			array[326] = ",playerEffectTetrisLineTrickCount:";
			mechanismUsesGrantedPerNode = PlayerEffectTetrisLineTrickCount;
			array[327] = mechanismUsesGrantedPerNode.ToString();
			array[328] = ",playerEffectTetrisStepInterval:";
			levelMaxPrepareTimeCount = PlayerEffectTetrisStepInterval;
			array[329] = levelMaxPrepareTimeCount.ToString();
			array[330] = ",playerEffectTetrisSoftDropMultiplier:";
			levelMaxPrepareTimeCount = PlayerEffectTetrisSoftDropMultiplier;
			array[331] = levelMaxPrepareTimeCount.ToString();
			array[332] = ",playerEffectTetrisItemSpawnChance:";
			levelMaxPrepareTimeCount = PlayerEffectTetrisItemSpawnChance;
			array[333] = levelMaxPrepareTimeCount.ToString();
			array[334] = ",playerEffectBreakoutBrickTrickCount:";
			levelMaxPrepareTimeCount = PlayerEffectBreakoutBrickTrickCount;
			array[335] = levelMaxPrepareTimeCount.ToString();
			array[336] = ",playerEffectBreakoutItemSpawnChance:";
			levelMaxPrepareTimeCount = PlayerEffectBreakoutItemSpawnChance;
			array[337] = levelMaxPrepareTimeCount.ToString();
			array[338] = ",playerEffectBreakoutBallSpeed:";
			levelMaxPrepareTimeCount = PlayerEffectBreakoutBallSpeed;
			array[339] = levelMaxPrepareTimeCount.ToString();
			array[340] = ",playerEffectBreakoutPaddleSpeed:";
			levelMaxPrepareTimeCount = PlayerEffectBreakoutPaddleSpeed;
			array[341] = levelMaxPrepareTimeCount.ToString();
			array[342] = ",playerEffectGoldMinerSmallGoldTrickCount:";
			levelMaxPrepareTimeCount = PlayerEffectGoldMinerSmallGoldTrickCount;
			array[343] = levelMaxPrepareTimeCount.ToString();
			array[344] = ",playerEffectGoldMinerMediumGoldTrickCount:";
			levelMaxPrepareTimeCount = PlayerEffectGoldMinerMediumGoldTrickCount;
			array[345] = levelMaxPrepareTimeCount.ToString();
			array[346] = ",playerEffectGoldMinerLargeGoldTrickCount:";
			levelMaxPrepareTimeCount = PlayerEffectGoldMinerLargeGoldTrickCount;
			array[347] = levelMaxPrepareTimeCount.ToString();
			array[348] = ",playerEffectGoldMinerSmallReturnSpeed:";
			levelMaxPrepareTimeCount = PlayerEffectGoldMinerSmallReturnSpeed;
			array[349] = levelMaxPrepareTimeCount.ToString();
			array[350] = ",playerEffectGoldMinerMediumReturnSpeed:";
			levelMaxPrepareTimeCount = PlayerEffectGoldMinerMediumReturnSpeed;
			array[351] = levelMaxPrepareTimeCount.ToString();
			array[352] = ",playerEffectGoldMinerLargeReturnSpeed:";
			levelMaxPrepareTimeCount = PlayerEffectGoldMinerLargeReturnSpeed;
			array[353] = levelMaxPrepareTimeCount.ToString();
			array[354] = ",playerEffectGoldMinerItemSpawnChance:";
			levelMaxPrepareTimeCount = PlayerEffectGoldMinerItemSpawnChance;
			array[355] = levelMaxPrepareTimeCount.ToString();
			array[356] = ",playerEffectGoldMinerSwingSpeed:";
			levelMaxPrepareTimeCount = PlayerEffectGoldMinerSwingSpeed;
			array[357] = levelMaxPrepareTimeCount.ToString();
			array[358] = ",playerEffectGoldMinerLaunchSpeed:";
			levelMaxPrepareTimeCount = PlayerEffectGoldMinerLaunchSpeed;
			array[359] = levelMaxPrepareTimeCount.ToString();
			array[360] = ",teacherEnergyDrainTicksPerSecond:";
			mechanismUsesGrantedPerNode = TeacherEnergyDrainTicksPerSecond;
			array[361] = mechanismUsesGrantedPerNode.ToString();
			array[362] = ",interactionBlackboardEnergyTicksPerSecond:";
			mechanismUsesGrantedPerNode = InteractionBlackboardEnergyTicksPerSecond;
			array[363] = mechanismUsesGrantedPerNode.ToString();
			array[364] = ",itemWeightNormalItemIds:";
			array[365] = StringUtil.CollectionToString(ItemWeightNormalItemIds);
			array[366] = ",itemWeightPowerfulItemIds:";
			array[367] = StringUtil.CollectionToString(ItemWeightPowerfulItemIds);
			array[368] = ",itemWeightNormalProgressFactor:";
			levelMaxPrepareTimeCount = ItemWeightNormalProgressFactor;
			array[369] = levelMaxPrepareTimeCount.ToString();
			array[370] = ",itemWeightNormalMinMultiplier:";
			levelMaxPrepareTimeCount = ItemWeightNormalMinMultiplier;
			array[371] = levelMaxPrepareTimeCount.ToString();
			array[372] = ",itemWeightNormalMaxMultiplier:";
			levelMaxPrepareTimeCount = ItemWeightNormalMaxMultiplier;
			array[373] = levelMaxPrepareTimeCount.ToString();
			array[374] = ",itemWeightPowerfulProgressFactor:";
			levelMaxPrepareTimeCount = ItemWeightPowerfulProgressFactor;
			array[375] = levelMaxPrepareTimeCount.ToString();
			array[376] = ",itemWeightPowerfulMinMultiplier:";
			levelMaxPrepareTimeCount = ItemWeightPowerfulMinMultiplier;
			array[377] = levelMaxPrepareTimeCount.ToString();
			array[378] = ",itemWeightPowerfulMaxMultiplier:";
			levelMaxPrepareTimeCount = ItemWeightPowerfulMaxMultiplier;
			array[379] = levelMaxPrepareTimeCount.ToString();
			array[380] = ",interactionIceBoxOpenHoldDuration:";
			levelMaxPrepareTimeCount = InteractionIceBoxOpenHoldDuration;
			array[381] = levelMaxPrepareTimeCount.ToString();
			array[382] = ",teacherRightSkillCooldown:";
			levelMaxPrepareTimeCount = TeacherRightSkillCooldown;
			array[383] = levelMaxPrepareTimeCount.ToString();
			array[384] = ",teacherEraserRange:";
			levelMaxPrepareTimeCount = TeacherEraserRange;
			array[385] = levelMaxPrepareTimeCount.ToString();
			array[386] = ",teacherEraserExplosionRadius:";
			levelMaxPrepareTimeCount = TeacherEraserExplosionRadius;
			array[387] = levelMaxPrepareTimeCount.ToString();
			array[388] = ",teacherSuperWaveShakeRadius:";
			levelMaxPrepareTimeCount = TeacherSuperWaveShakeRadius;
			array[389] = levelMaxPrepareTimeCount.ToString();
			array[390] = ",interactionDormitoryDoorHoldDuration:";
			array[391] = InteractionDormitoryDoorHoldDuration.ToString();
			array[392] = ",playerEffectSnakeItemSpawnChance:";
			levelMaxPrepareTimeCount = PlayerEffectSnakeItemSpawnChance;
			array[393] = levelMaxPrepareTimeCount.ToString();
			array[394] = ",itemWeightCaptureTimeConstant:";
			levelMaxPrepareTimeCount = ItemWeightCaptureTimeConstant;
			array[395] = levelMaxPrepareTimeCount.ToString();
			array[396] = ",itemWeightProgressGapPoints:";
			array[397] = StringUtil.CollectionToString(ItemWeightProgressGapPoints);
			array[398] = ",itemWeightProgressMultipliers:";
			array[399] = StringUtil.CollectionToString(ItemWeightProgressMultipliers);
			array[400] = ",itemWeightRefillCooldownSeconds:";
			array[401] = ItemWeightRefillCooldownSeconds.ToString();
			array[402] = ",cleaningInitialLeftoversCount:";
			mechanismUsesGrantedPerNode = CleaningInitialLeftoversCount;
			array[403] = mechanismUsesGrantedPerNode.ToString();
			array[404] = ",cleaningInitialLeftoversSpacing:";
			levelMaxPrepareTimeCount = CleaningInitialLeftoversSpacing;
			array[405] = levelMaxPrepareTimeCount.ToString();
			array[406] = ",cleaningNpcSpawnCount:";
			mechanismUsesGrantedPerNode = CleaningNpcSpawnCount;
			array[407] = mechanismUsesGrantedPerNode.ToString();
			array[408] = ",cleaningExteriorLeftoversCount:";
			mechanismUsesGrantedPerNode = CleaningExteriorLeftoversCount;
			array[409] = mechanismUsesGrantedPerNode.ToString();
			array[410] = ",cleaningFoodDrawerCount:";
			mechanismUsesGrantedPerNode = CleaningFoodDrawerCount;
			array[411] = mechanismUsesGrantedPerNode.ToString();
			array[412] = ",artPrankPicturePercent:";
			mechanismUsesGrantedPerNode = ArtPrankPicturePercent;
			array[413] = mechanismUsesGrantedPerNode.ToString();
			array[414] = ",artPrankPictureTrickCount:";
			levelMaxPrepareTimeCount = ArtPrankPictureTrickCount;
			array[415] = levelMaxPrepareTimeCount.ToString();
			array[416] = ",artPrankCompletionPercent:";
			mechanismUsesGrantedPerNode = ArtPrankCompletionPercent;
			array[417] = mechanismUsesGrantedPerNode.ToString();
			array[418] = ",backroomsEntranceChancePercent:";
			mechanismUsesGrantedPerNode = BackroomsEntranceChancePercent;
			array[419] = mechanismUsesGrantedPerNode.ToString();
			array[420] = ",}";
			return string.Concat(array);
		}
	}
}
