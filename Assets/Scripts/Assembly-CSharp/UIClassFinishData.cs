using System.Collections.Generic;

public class UIClassFinishData : IUIParam
{
	public bool isTeacherWin;

	public bool isRadioExercise;

	public float studentScore;

	public float studentTargetScore;

	public int teacherScore;

	public int studentCount;

	public List<ClassFinishPlayerScore> playerScores;

	public UIClassFinishData(ClassEndMessageResponse_S2C result)
	{
		isTeacherWin = result.isTeacherWin;
		isRadioExercise = result.isRadioExercise;
		studentScore = result.studentScore;
		studentTargetScore = result.studentTargetScore;
		teacherScore = result.teacherScore;
		studentCount = result.studentCount;
		playerScores = ((result.playerScores == null) ? new List<ClassFinishPlayerScore>() : new List<ClassFinishPlayerScore>(result.playerScores));
	}
}
