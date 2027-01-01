using System.Collections.Generic;
using UnityEngine;

public static class ExamPaperFonts
{
	public struct QuestionText
	{
		public ExamPaperText.Content Blank;

		public ExamPaperText.Content Completed;

		public float BlankPromptHeight;

		public float CompletedPromptHeight;
	}

	private static readonly TextGenerator measurement = new TextGenerator();

	private static Font symbols;

	public static Font Symbols
	{
		get
		{
			if (symbols == null)
			{
				symbols = Resources.Load<Font>("Exam/AlienScript");
			}
			return symbols;
		}
	}

	public static ExamPaperLayout.Slot[] BuildLayout(ExamQuestion[] questions, Font font, int questionSize, int answerSize, float answerSpacing = 16f, QuestionText[] textCache = null)
	{
		List<int> questionOrder = ExamPaperLayout.GetQuestionOrder(questions);
		float[] array = new float[questions.Length];
		for (int i = 0; i < questionOrder.Count; i++)
		{
			int num = questionOrder[i];
			ExamQuestion obj = questions[num];
			Font font2 = (ExamPaperText.HasLocalizedPrompt(obj) ? font : (Symbols ?? font));
			ExamPaperText.Content blank = ExamPaperText.Build(obj, completed: false, i + 1);
			ExamPaperText.Content completed = ExamPaperText.Build(obj, completed: true, i + 1);
			if (textCache != null)
			{
				textCache[num] = new QuestionText
				{
					Blank = blank,
					Completed = completed
				};
			}
			float num2 = Mathf.Max(Measure(blank.Prompt, font2, questionSize), Measure(completed.Prompt, font2, questionSize));
			float num3 = Mathf.Max(b: Measure(font: ExamPaperText.HasLocalizedAnswer(obj) ? font : (Symbols ?? font), text: completed.Answer, size: answerSize), a: Measure(blank.Answer, Symbols ?? font, answerSize));
			if (obj.type == ExamQuestionType.ShortAnswer)
			{
				num3 = Mathf.Max(num3, (float)answerSize * 1.2f);
			}
			if (obj.type == ExamQuestionType.LongAnswer)
			{
				num3 = Mathf.Max(num3, (float)answerSize * 3.6f);
			}
			array[num] = num2 + num3 + 16f + ((num3 > 0f) ? Mathf.Max(0f, answerSpacing) : 0f);
		}
		return ExamPaperLayout.BuildMeasured(questions, questionOrder, array);
	}

	private static float Measure(string text, Font font, int size)
	{
		if (string.IsNullOrEmpty(text))
		{
			return 0f;
		}
		return measurement.GetPreferredHeight(text, new TextGenerationSettings
		{
			font = font,
			fontSize = Mathf.Max(1, size),
			fontStyle = FontStyle.Normal,
			color = Color.white,
			lineSpacing = 1f,
			scaleFactor = 1f,
			richText = true,
			textAnchor = TextAnchor.UpperLeft,
			horizontalOverflow = HorizontalWrapMode.Wrap,
			verticalOverflow = VerticalWrapMode.Overflow,
			generationExtents = new Vector2(688f, 0f)
		}) + 2f;
	}
}
