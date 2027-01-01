using UnityEngine;

[CreateAssetMenu(fileName = "LevelInteractionSetting", menuName = "Settings/LevelInteractionSetting")]
public sealed class LevelInteractionSetting : ScriptableObject
{
	[Tooltip("学生在厕所教室楼层的额外交互距离。")]
	[Min(0f)]
	public float toiletStudentExtraDistance = 0.5f;

	[Tooltip("坐在马桶上放下垃圾袋时向马桶前方施加的冲量，设为 0 时原地放下。")]
	[Min(0f)]
	public float toiletLeftoverDropImpulse = 1.5f;

	[Tooltip("放下扫帚时优先尝试的水平距离（米），从角色左侧开始寻找空位。")]
	[Min(0f)]
	public float broomDropDistance = 0.5f;

	[Header("交互时长与进度")]
	public float bedEnterDuration = 0.35f;

	[Header("按钮与门")]
	public float vendingButtonPressDistance = 0.03f;

	public float vendingButtonMoveDuration = 0.1f;

	public float broadcastButtonPressDistance = 0.03f;

	public float broadcastButtonMoveDuration = 0.1f;

	public float backDoorRotationSpeed = 360f;

	public float toiletDoorRotationSpeed = 180f;

	[Header("考试交互与视角")]
	public float examCameraFieldOfView = 40f;

	public float examCameraFramingMargin = 1.2f;

	public float examCameraTiltAngle = 25f;

	public float examLookYawLimit = 12f;

	public float examLookPitchLimit = 8f;

	public float examLookSoftBoundary = 0.3f;

	public float examLookSensitivity = 0.5f;

	public float examLookSmoothSpeed = 16f;

	public float rayDistance => ConfigManager.GameSetting.InteractionRayDistance;

	public float teacherDistance => ConfigManager.GameSetting.InteractionTeacherDistance;

	public float studentDistance => ConfigManager.GameSetting.InteractionStudentDistance;

	public float seatedConveyorExtraDistance => ConfigManager.GameSetting.InteractionSeatedConveyorExtraDistance;

	public float studentGrabExtraDistance => ConfigManager.GameSetting.InteractionStudentGrabExtraDistance;

	public float itemUseDistance => ConfigManager.GameSetting.InteractionItemUseDistance;

	public float skillTargetDistance => ConfigManager.GameSetting.InteractionSkillTargetDistance;

	public float hotPotDistance => ConfigManager.GameSetting.InteractionHotPotDistance;

	public float bedDistance => ConfigManager.GameSetting.InteractionBedDistance;

	public float backDoorHoldDuration => ConfigManager.GameSetting.InteractionBackDoorHoldDuration;

	public float dormitoryDoorHoldDuration => ConfigManager.GameSetting.InteractionDormitoryDoorHoldDuration ?? backDoorHoldDuration;

	public float vendingHoldDuration => ConfigManager.GameSetting.InteractionVendingHoldDuration;

	public float broadcastHoldDuration => ConfigManager.GameSetting.InteractionBroadcastHoldDuration;

	public float lightSwitchHoldDuration => ConfigManager.GameSetting.InteractionLightSwitchHoldDuration;

	public float blackboardHoldTime => ConfigManager.GameSetting.InteractionBlackboardHoldTime;

	public int blackboardEnergyTicksPerSecond => ConfigManager.GameSetting.InteractionBlackboardEnergyTicksPerSecond;

	public double blackboardEnergyTickInterval => 1.0 / (double)Mathf.Clamp(blackboardEnergyTicksPerSecond, 1, 60);

	public float blackboardCooldown => ConfigManager.GameSetting.InteractionBlackboardCooldown;

	public float blackboardReduceSpeed => ConfigManager.GameSetting.InteractionBlackboardReduceSpeed;

	public float examWriteSeconds => ConfigManager.GameSetting.InteractionExamWriteSeconds;

	public float examPeekSeconds => ConfigManager.GameSetting.InteractionExamPeekSeconds;

	public float examPeekInspirationSeconds => ConfigManager.GameSetting.InteractionExamPeekInspirationSeconds;

	public float GetInteractionDistance(Unit player)
	{
		if (player.IsTeacher)
		{
			return teacherDistance;
		}
		if (player.IsStudent && player.LastArrivedFloor == 6)
		{
			return studentDistance + toiletStudentExtraDistance;
		}
		return studentDistance;
	}
}
