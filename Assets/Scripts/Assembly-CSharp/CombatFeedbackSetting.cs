using UnityEngine;

[CreateAssetMenu(fileName = "CombatFeedbackSetting", menuName = "Settings/CombatFeedbackSetting")]
public sealed class CombatFeedbackSetting : ScriptableObject
{
	[Header("刀光反馈（左右键共用）")]
	[InspectorName("发射震屏")]
	public TeacherSlashShake swingShake = new TeacherSlashShake
	{
		duration = 0.09f,
		position = 0.03f,
		rotation = 1.35f
	};

	[InspectorName("命中震屏")]
	public TeacherSlashShake hitShake = new TeacherSlashShake
	{
		duration = 0.16f,
		position = 0.135f,
		rotation = 4.05f
	};

	[InspectorName("命中顿帧（秒，0关闭）")]
	[Range(0f, 0.2f)]
	public float hitPause = 0.09f;

	[Header("手柄震动")]
	[InspectorName("交互轻震")]
	public GamepadPulse itemInteraction = new GamepadPulse(0.35f, 0.09f);

	[InspectorName("粉笔／吹箭出手")]
	public GamepadPulse lightThrow = new GamepadPulse(0.22f, 0.06f);

	[InspectorName("粉笔／吹箭命中")]
	public GamepadPulse lightHit = new GamepadPulse(0.45f, 0.1f);

	[InspectorName("横挥出手")]
	public GamepadPulse horizontalSwing = new GamepadPulse(0.35f, 0.09f);

	[InspectorName("横砍命中")]
	public GamepadPulse horizontalHit = new GamepadPulse(0.65f, 0.14f);

	[InspectorName("竖劈／板擦出手")]
	public GamepadPulse heavySwing = new GamepadPulse(0.55f, 0.12f);

	[InspectorName("竖劈／板擦命中")]
	public GamepadPulse heavyHit = new GamepadPulse(0.8f, 0.18f);

	[InspectorName("自身受击眩晕")]
	public GamepadPulse stunHit = new GamepadPulse(0.75f, 0.16f);

	[InspectorName("附近重击")]
	public GamepadPulse nearbyImpact = new GamepadPulse(0.5f, 0.16f);
}
