using Mirror;

public struct ClassEndMessageResponse_S2C : NetworkMessage
{
	public bool isTeacherWin;

	public bool isRadioExercise;

	public float studentScore;

	public float studentTargetScore;

	public int teacherScore;

	public int studentCount;

	public ClassFinishPlayerScore[] playerScores;
}
