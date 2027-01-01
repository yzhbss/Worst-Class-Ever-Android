using System;
using cfg;

[Serializable]
public class ExamQuestion
{
	public int number;

	public ExamQuestionType type;

	public string promptLanguageKey;

	public string answerLanguageKey;

	public int score
	{
		get
		{
			GameSetting gameSetting = ConfigManager.GameSetting;
			return number switch
			{
				1 => gameSetting.ExamQuestion01Score, 
				2 => gameSetting.ExamQuestion02Score, 
				3 => gameSetting.ExamQuestion03Score, 
				4 => gameSetting.ExamQuestion04Score, 
				5 => gameSetting.ExamQuestion05Score, 
				6 => gameSetting.ExamQuestion06Score, 
				7 => gameSetting.ExamQuestion07Score, 
				8 => gameSetting.ExamQuestion08Score, 
				9 => gameSetting.ExamQuestion09Score, 
				10 => gameSetting.ExamQuestion10Score, 
				11 => gameSetting.ExamQuestion11Score, 
				12 => gameSetting.ExamQuestion12Score, 
				_ => 1, 
			};
		}
	}
}
