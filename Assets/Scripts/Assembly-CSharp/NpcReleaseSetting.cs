using UnityEngine;

[CreateAssetMenu(fileName = "NpcReleaseSetting", menuName = "Settings/NpcReleaseSetting")]
public sealed class NpcReleaseSetting : ScriptableObject
{
	[Header("释放准备")]
	public Vector2 reactionDuration = new Vector2(0.35f, 1.2f);

	[Tooltip("体育课学生被释放后，到选择下一个动作前的随机等待秒数。")]
	public Vector2 playgroundReleaseDelay = new Vector2(0f, 2f);

	public float releaseTeacherLookChance = 0.65f;

	public Vector2 releaseSeatLookDuration = new Vector2(0.15f, 0.4f);

	public float releaseStepChance = 0.6f;

	public Vector2 preparationInputStartDelay = new Vector2(0f, 0.18f);

	public Vector2 preparationInputInterval = new Vector2(0.15f, 0.4f);

	public int maxPreparationMoves = 2;

	public float preparationMoveHalfAngle = 180f;

	public Vector2 releaseStepDuration = new Vector2(0.15f, 0.35f);

	public Vector2 driftStep = new Vector2(0.25f, 0.6f);

	public float maxPreparationDuration = 1.5f;

	[Header("短步方向")]
	public float teacherBackWeight = 45f;

	public float teacherSideWeight = 20f;

	public float teacherDiagonalWeight = 35f;

	public float inputYawError = 5f;

	[Header("途中松键")]
	public Vector2 travelPauseInterval = new Vector2(1.5f, 3.5f);

	public float travelPauseChance = 0.2f;

	public Vector2 travelPauseDuration = new Vector2(0.08f, 0.2f);

	public int maxTravelPauses = 2;

	[Header("到座位")]
	public float arrivalHesitationChance = 0.45f;

	public Vector2 arrivalHesitationDuration = new Vector2(0.08f, 0.3f);

	public float arrivalDirectSitChance = 0.3f;

	public float arrivalTeacherLookChance = 0.6f;

	public Vector2 arrivalTeacherDuration = new Vector2(0.35f, 0.85f);

	public float arrivalOtherLookDistance = 8f;

	public float arrivalStepChance = 0.25f;

	public Vector2 arrivalStepDuration = new Vector2(0.12f, 0.25f);

	public Vector2 arrivalStepDistance = new Vector2(0.15f, 0.35f);

	public float maxArrivalDuration = 4f;
}
