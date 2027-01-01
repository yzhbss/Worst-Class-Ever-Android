using UnityEngine;

[CreateAssetMenu(fileName = "TeacherSetting", menuName = "Settings/TeacherSetting")]
public sealed class TeacherSetting : ScriptableObject
{
	[Header("体力耗尽表现")]
	public GameObject exhaustionEffectPrefab;

	[Header("眩晕")]
	public float chalkStunRecoveryTime = 1f;

	[Header("技能与抓捕")]
	public float chalkLifetime = 2f;

	public float focusEnergyCost;

	public float focusDistance = 5f;

	public float arrestLimitTime = 99999f;

	public float watchYawLimit = 30f;

	[Header("近战判定")]
	public float meleeHeight = 1.25f;

	public float meleeHeightOffset = -0.25f;

	[Header("横砍时序")]
	public float horizontalWindup = 0.4f;

	public float horizontalSwing = 0.25f;

	public float horizontalRecovery = 0.3f;

	public float horizontalHitFrame = 0.5f;

	[Header("竖劈时序")]
	public float verticalWindup = 0.4f;

	public float verticalSwing = 0.25f;

	public float verticalRecovery = 0.3f;

	public float verticalHitFrame = 0.5f;

	public float studentStunDuration => ConfigManager.GameSetting.TeacherStudentStunDuration;

	public float teacherStunDuration => ConfigManager.GameSetting.TeacherTeacherStunDuration;

	public float callEnergyCost => ConfigManager.GameSetting.TeacherCallEnergyCost;

	public float arrestDistance => ConfigManager.GameSetting.TeacherArrestDistance;

	public float energyPunish => ConfigManager.GameSetting.TeacherEnergyPunish;

	public float maxSkillEnergy => ConfigManager.GameSetting.TeacherMaxSkillEnergy;

	public int energyDrainTicksPerSecond => ConfigManager.GameSetting.TeacherEnergyDrainTicksPerSecond;

	public double energyDrainTickInterval => 1.0 / (double)Mathf.Clamp(energyDrainTicksPerSecond, 1, 60);

	public float catchInputDelay => ConfigManager.GameSetting.TeacherCatchInputDelay;

	public float meleeEnergyCost => ConfigManager.GameSetting.TeacherMeleeEnergyCost;

	public float meleeHitContactTolerance => ConfigManager.GameSetting.TeacherMeleeHitContactTolerance;

	public float meleeRadius => ConfigManager.GameSetting.TeacherMeleeRadius;

	public float meleeAngle => ConfigManager.GameSetting.TeacherMeleeAngle;

	public float meleeThickness => ConfigManager.GameSetting.TeacherMeleeThickness;

	public float meleeLength => ConfigManager.GameSetting.TeacherMeleeLength;

	public float meleeWidth => ConfigManager.GameSetting.TeacherMeleeWidth;
}
