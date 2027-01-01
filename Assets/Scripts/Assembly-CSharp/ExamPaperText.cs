using System.Text;

public static class ExamPaperText
{
	public struct Content
	{
		public string Prompt;

		public string Answer;
	}

	public const int FontSize = 30;

	public const string AnswerColor = "#168A32";

	public static string ResolveTitle(string languageKey)
	{
		if (!string.IsNullOrWhiteSpace(languageKey))
		{
			return SingletonT<LocalizationMgr>.Instance.GetText(languageKey.Trim());
		}
		return "";
	}

	public static bool HasLocalizedPrompt(ExamQuestion question)
	{
		if (question != null)
		{
			return !string.IsNullOrWhiteSpace(question.promptLanguageKey);
		}
		return false;
	}

	public static bool HasLocalizedAnswer(ExamQuestion question)
	{
		if (question != null)
		{
			return !string.IsNullOrWhiteSpace(question.answerLanguageKey);
		}
		return false;
	}

	public static bool HasLocalizedContent(ExamQuestion question)
	{
		if (!HasLocalizedPrompt(question))
		{
			return HasLocalizedAnswer(question);
		}
		return true;
	}

	public static Content Build(ExamQuestion question, bool completed, int displayNumber)
	{
		bool flag = completed && HasLocalizedAnswer(question);
		string text = (flag ? SingletonT<LocalizationMgr>.Instance.GetText(question.answerLanguageKey.Trim()) : "");
		uint seed = (uint)(question.number * 747796405 + -1403630843);
		string[] array = new string[4];
		for (int i = 0; i < array.Length; i++)
		{
			array[i] = Word(ref seed);
		}
		if (question.type == ExamQuestionType.FillInBlank)
		{
			int num = (int)(1 + Next(ref seed) % 2);
			array[num] = ((completed && !flag) ? ("<color=#168A32>" + UnderlinedAnswer(ref seed) + "</color>") : "______");
		}
		Content result = new Content
		{
			Prompt = displayNumber + ".<color=#77736A>" + string.Join("", array) + "</color>?",
			Answer = ""
		};
		if (HasLocalizedPrompt(question))
		{
			string text2 = SingletonT<LocalizationMgr>.Instance.GetText(question.promptLanguageKey.Trim());
			string newValue = (completed ? "<color=#168A32>___✓___</color>" : "______");
			if (flag && question.type == ExamQuestionType.FillInBlank)
			{
				newValue = "<color=#168A32>___" + text + "___</color>";
				if (!text2.Contains("{blank}") && !text2.Contains("______"))
				{
					text2 += " {blank}";
				}
				text2 = text2.Replace("______", "{blank}");
			}
			result.Prompt = displayNumber + "." + text2.Replace("{blank}", newValue);
		}
		if (question.type == ExamQuestionType.MultipleChoice)
		{
			int num2 = -1;
			if (completed)
			{
				num2 = (int)((uint)question.number % 4u);
			}
			StringBuilder stringBuilder = new StringBuilder();
			for (int j = 0; j < 4; j++)
			{
				if (j > 0)
				{
					stringBuilder.Append("   ");
				}
				char c = (char)(65 + j);
				if (j == num2)
				{
					stringBuilder.Append("<b><color=").Append("#168A32").Append('>');
				}
				stringBuilder.Append((j == num2) ? ("[" + c + "]") : c.ToString());
				stringBuilder.Append('.').Append(Word(ref seed, 4));
				if (j == num2)
				{
					stringBuilder.Append("</color></b>");
				}
			}
			result.Answer = stringBuilder.ToString();
		}
		else if ((question.type == ExamQuestionType.LongAnswer || question.type == ExamQuestionType.ShortAnswer) & completed)
		{
			StringBuilder stringBuilder2 = new StringBuilder("<color=#168A32>");
			int num3 = ((question.type == ExamQuestionType.ShortAnswer) ? 1 : 3);
			for (int k = 0; k < num3; k++)
			{
				if (k > 0)
				{
					stringBuilder2.Append('\n');
				}
				for (int l = 0; l < 4; l++)
				{
					stringBuilder2.Append(Word(ref seed)).Append(' ');
				}
			}
			result.Answer = stringBuilder2.Append("</color>").ToString();
		}
		if (flag)
		{
			result.Answer = ((question.type == ExamQuestionType.FillInBlank && HasLocalizedPrompt(question)) ? "" : ("<color=#168A32>" + text + "</color>"));
		}
		return result;
	}

	private static uint Next(ref uint seed)
	{
		seed = seed * 1664525 + 1013904223;
		return seed;
	}

	private static string UnderlinedAnswer(ref uint seed)
	{
		char[] array = Word(ref seed, 6).ToCharArray();
		for (int i = 0; i < array.Length; i++)
		{
			array[i] = (char)(array[i] + 256);
		}
		return new string(array);
	}

	private static string Word(ref uint seed, int length = 0)
	{
		int num = ((length > 0) ? length : ((int)(3 + Next(ref seed) % 5)));
		StringBuilder stringBuilder = new StringBuilder(num);
		int num2 = -1;
		int num3 = -1;
		for (int i = 0; i < num; i++)
		{
			int num4 = (int)((Next(ref seed) >> 16) % 3);
			if (num4 == num2)
			{
				num4 = (num4 + 1 + (int)((Next(ref seed) >> 16) % 2)) % 3;
			}
			int num5 = (int)((Next(ref seed) >> 16) % 26);
			if (num5 == num3)
			{
				num5 = (num5 + 1 + (int)((Next(ref seed) >> 16) % 25)) % 26;
			}
			stringBuilder.Append((char)(57344 + num4 * 26 + num5));
			num2 = num4;
			num3 = num5;
		}
		return stringBuilder.ToString();
	}
}
