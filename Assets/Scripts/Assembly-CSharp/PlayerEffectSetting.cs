using UnityEngine;
using UnityEngine.Serialization;
using cfg;

[CreateAssetMenu(fileName = "PlayerEffectSetting", menuName = "Settings/PlayerEffectSetting")]
public sealed class PlayerEffectSetting : ScriptableObject
{
	[Header("隐身药水 · 角色模型")]
	[InspectorName("静止时最大隐身度")]
	[Range(0f, 1f)]
	[Tooltip("1 为完全隐身，0 为完整显示隐身轮廓与折射。")]
	public float stationaryInvisibility = 1f;

	[InspectorName("活动时最小隐身度")]
	[Range(0f, 1f)]
	[Tooltip("发生位移、救援读条或隐身药效期间做广播操导弹动作时立即使用，上限为静止时的隐身度。")]
	public float activeInvisibility;

	public float invisibilityEdgeOpacity = 0.22f;

	public float invisibilityEdgeWidth = 3f;

	public float invisibilityDistortion = 9f;

	public float invisibilityRefraction = 0.85f;

	public float invisibilityRippleContrast = 0.15f;

	public float invisibilityRippleSpeed = 1f;

	[Header("可乐原有奔跑滤镜强化")]
	[Min(1f)]
	public float colaScreenStrengthMultiplier = 2.5f;

	[Header("隐身第一视角滤镜")]
	public bool invisibilityScreenEnabled = true;

	public Color invisibilityScreenTint = new Color(0.35f, 0.8f, 1f, 1f);

	[Range(0f, 1f)]
	public float invisibilityScreenOpacity = 0.98f;

	[Range(0f, 32f)]
	public float invisibilityScreenDistortionPixels = 16f;

	public float invisibilityScreenRippleSpeed = 0.7f;

	public float invisibilityScreenClearRadius = 0.18f;

	public float invisibilityScreenOuterRadius = 0.65f;

	public float invisibilityScreenEnterDuration = 0.4f;

	public float invisibilityScreenExitDuration = 0.3f;

	public float invisibilityScreenWarningSeconds = 3f;

	[Header("气球与口香糖")]
	public float balloonDeflateSpeed = 0.1f;

	public float bubbleBaseScale = 1f;

	public float bubbleGrowSpeed = 0.5f;

	[Header("闪光")]
	public float flashbangBloomDuration = 0.3f;

	[FormerlySerializedAs("flashbangScreenBloomDuration")]
	[Range(0.03f, 0.3f)]
	[Tooltip("第一视角从显示爆点光球到切全白的时间（秒）。")]
	public float flashbangScreenCueDuration = 0.1f;

	[Header("电脑游戏")]
	public float computerGameFov = 35f;

	public float computerGameZoomInSpeed = 200f;

	public float computerGameZoomOutSpeed = 250f;

	public float computerGameLookYaw = 12f;

	public float computerGameLookPitch = 8f;

	public float computerGameLookSoftBoundary = 0.3f;

	public float computerGameLookReturnSpeed = 360f;

	public float balloonFlightSpeed => ConfigManager.GameSetting.PlayerEffectBalloonFlightSpeed;

	public float balloonBaseFlightDuration => ConfigManager.GameSetting.PlayerEffectBalloonBaseFlightDuration;

	public float balloonFlightDurationPerRound => ConfigManager.GameSetting.PlayerEffectBalloonFlightDurationPerRound;

	public float balloonMaxFlightDuration => ConfigManager.GameSetting.PlayerEffectBalloonMaxFlightDuration;

	public Vector2 balloonTurnInterval
	{
		get
		{
			vector2 playerEffectBalloonTurnInterval = ConfigManager.GameSetting.PlayerEffectBalloonTurnInterval;
			return new Vector2(playerEffectBalloonTurnInterval.X, playerEffectBalloonTurnInterval.Y);
		}
	}

	public float balloonMinTurnAngle => ConfigManager.GameSetting.PlayerEffectBalloonMinTurnAngle;

	public float balloonMaxTurnAngle => ConfigManager.GameSetting.PlayerEffectBalloonMaxTurnAngle;

	public float balloonTurnSpeed => ConfigManager.GameSetting.PlayerEffectBalloonTurnSpeed;

	public float balloonCollisionRadius => ConfigManager.GameSetting.PlayerEffectBalloonCollisionRadius;

	public Vector2 balloonHitEffectDurationRange
	{
		get
		{
			vector2 playerEffectBalloonHitEffectDurationRange = ConfigManager.GameSetting.PlayerEffectBalloonHitEffectDurationRange;
			return new Vector2(playerEffectBalloonHitEffectDurationRange.X, playerEffectBalloonHitEffectDurationRange.Y);
		}
	}

	public float balloonScreenFadeStartRatio => ConfigManager.GameSetting.PlayerEffectBalloonScreenFadeStartRatio;

	public float balloonHitTeacherTrickCount => ConfigManager.GameSetting.PlayerEffectBalloonHitTeacherTrickCount;

	public int bubbleMaxBlowCount => ConfigManager.GameSetting.PlayerEffectBubbleMaxBlowCount;

	public int snakeGameFoodCount => ConfigManager.GameSetting.PlayerEffectSnakeGameFoodCount;

	public int snakeGameTrickCount => ConfigManager.GameSetting.PlayerEffectSnakeGameTrickCount;

	public float snakeStepInterval => ConfigManager.GameSetting.PlayerEffectSnakeStepInterval;

	public float snakeItemSpawnChance => ConfigManager.GameSetting.PlayerEffectSnakeItemSpawnChance;

	public float goldMinerSmallGoldTrickCount => ConfigManager.GameSetting.PlayerEffectGoldMinerSmallGoldTrickCount;

	public float goldMinerMediumGoldTrickCount => ConfigManager.GameSetting.PlayerEffectGoldMinerMediumGoldTrickCount;

	public float goldMinerLargeGoldTrickCount => ConfigManager.GameSetting.PlayerEffectGoldMinerLargeGoldTrickCount;

	public float goldMinerItemSpawnChance => ConfigManager.GameSetting.PlayerEffectGoldMinerItemSpawnChance;

	public float goldMinerSwingSpeed => ConfigManager.GameSetting.PlayerEffectGoldMinerSwingSpeed;

	public float goldMinerLaunchSpeed => ConfigManager.GameSetting.PlayerEffectGoldMinerLaunchSpeed;

	public float goldMinerSmallReturnSpeed => ConfigManager.GameSetting.PlayerEffectGoldMinerSmallReturnSpeed;

	public float goldMinerMediumReturnSpeed => ConfigManager.GameSetting.PlayerEffectGoldMinerMediumReturnSpeed;

	public float goldMinerLargeReturnSpeed => ConfigManager.GameSetting.PlayerEffectGoldMinerLargeReturnSpeed;

	public float breakoutBrickTrickCount => ConfigManager.GameSetting.PlayerEffectBreakoutBrickTrickCount;

	public float breakoutItemSpawnChance => ConfigManager.GameSetting.PlayerEffectBreakoutItemSpawnChance;

	public float breakoutBallSpeed => ConfigManager.GameSetting.PlayerEffectBreakoutBallSpeed;

	public float breakoutPaddleSpeed => ConfigManager.GameSetting.PlayerEffectBreakoutPaddleSpeed;

	public float tetrisItemSpawnChance => ConfigManager.GameSetting.PlayerEffectTetrisItemSpawnChance;

	public int tetrisLineTrickCount => ConfigManager.GameSetting.PlayerEffectTetrisLineTrickCount;

	public float tetrisStepInterval => ConfigManager.GameSetting.PlayerEffectTetrisStepInterval;

	public float tetrisSoftDropMultiplier => ConfigManager.GameSetting.PlayerEffectTetrisSoftDropMultiplier;
}
