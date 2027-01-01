using System;
using System.Collections.Generic;

public static class ExamPaperLayout
{
	public struct Slot
	{
		public int DisplayNumber;

		public int Column;

		public float Top;

		public float Height;
	}

	internal static List<int> GetQuestionOrder(ExamQuestion[] questions)
	{
		List<int> list = new List<int>(questions.Length);
		for (int i = 0; i < 3; i++)
		{
			for (int j = 0; j < questions.Length; j++)
			{
				if (questions[j] != null && ((questions[j].type == ExamQuestionType.LongAnswer) ? 2 : ((questions[j].type == ExamQuestionType.ShortAnswer) ? 1 : 0)) == i)
				{
					list.Add(j);
				}
			}
		}
		return list;
	}

	public static Slot[] Build(ExamQuestion[] questions, float[] minimumHeights = null)
	{
		List<int> questionOrder = GetQuestionOrder(questions);
		if (minimumHeights != null)
		{
			return BuildMeasured(questions, questionOrder, minimumHeights);
		}
		Slot[] array = new Slot[questions.Length];
		if (questionOrder.Count == 0)
		{
			return array;
		}
		float num = 0f;
		foreach (int item in questionOrder)
		{
			num += Weight(questions[item]);
		}
		float num2 = Math.Min(1f, 1760f / num);
		int num3 = questionOrder.Count;
		float num4 = num;
		float num5 = 0f;
		for (int i = 0; i < questionOrder.Count; i++)
		{
			float num6 = Weight(questions[questionOrder[i]]);
			if (i > 0 && (num5 + num6) * num2 > 880f)
			{
				num3 = i;
				num4 = num5;
				break;
			}
			num5 += num6;
		}
		num2 = Math.Min(num2, 880f / Math.Max(num4, num - num4));
		float[] array2 = new float[2];
		int[] array3 = new int[2];
		for (int j = 0; j < questionOrder.Count; j++)
		{
			int num7 = ((j >= num3) ? 1 : 0);
			ExamQuestion examQuestion = questions[questionOrder[j]];
			if (examQuestion.type == ExamQuestionType.LongAnswer)
			{
				array3[num7]++;
			}
			else
			{
				array2[num7] += Weight(examQuestion) * num2;
			}
		}
		float num8 = 0f;
		for (int k = 0; k < questionOrder.Count; k++)
		{
			if (k == num3)
			{
				num8 = 0f;
			}
			int num9 = ((k >= num3) ? 1 : 0);
			ExamQuestion examQuestion2 = questions[questionOrder[k]];
			float num10 = ((examQuestion2.type == ExamQuestionType.LongAnswer) ? ((880f - array2[num9]) / (float)array3[num9]) : (Weight(examQuestion2) * num2)) / 880f;
			array[questionOrder[k]] = new Slot
			{
				DisplayNumber = k + 1,
				Column = num9,
				Top = num8,
				Height = num10
			};
			num8 += num10;
		}
		return array;
	}

	private static float Weight(ExamQuestion question)
	{
		return question.type switch
		{
			ExamQuestionType.FillInBlank => 56f, 
			ExamQuestionType.LongAnswer => 216f, 
			ExamQuestionType.ShortAnswer => 144f, 
			_ => 92f, 
		};
	}

	internal static Slot[] BuildMeasured(ExamQuestion[] questions, List<int> order, float[] minimum)
	{
		float num = 0f;
		float num2 = 1f;
		for (int i = 0; i < 20; i++)
		{
			float num3 = (num + num2) * 0.5f;
			int num4 = 0;
			float num5 = 0f;
			foreach (int item in order)
			{
				float num6 = Math.Max(minimum[item], Weight(questions[item]) * num3);
				if (num5 > 0f && num5 + num6 > 880f)
				{
					num4++;
					num5 = 0f;
				}
				num5 += num6;
				if (num6 > 880f)
				{
					num4 = 2;
				}
			}
			if (num4 < 2)
			{
				num = num3;
			}
			else
			{
				num2 = num3;
			}
		}
		Slot[] array = new Slot[questions.Length];
		int num7 = 0;
		float num8 = 0f;
		for (int j = 0; j < order.Count; j++)
		{
			int num9 = order[j];
			float num10 = Math.Max(minimum[num9], Weight(questions[num9]) * num);
			if (num8 > 0f && num8 + num10 > 880f)
			{
				num7++;
				num8 = 0f;
			}
			array[num9] = new Slot
			{
				DisplayNumber = j + 1,
				Column = num7,
				Top = num8 / 880f,
				Height = num10 / 880f
			};
			num8 += num10;
		}
		for (int k = 0; k < 2; k++)
		{
			float num11 = 0f;
			int num12 = 0;
			foreach (int item2 in order)
			{
				if (array[item2].Column == k)
				{
					num11 += array[item2].Height;
					if (questions[item2].type == ExamQuestionType.LongAnswer)
					{
						num12++;
					}
				}
			}
			float num13 = ((num12 > 0) ? (Math.Max(0f, 1f - num11) / (float)num12) : 0f);
			float num14 = 0f;
			foreach (int item3 in order)
			{
				if (array[item3].Column == k)
				{
					Slot slot = array[item3];
					slot.Top += num14;
					if (questions[item3].type == ExamQuestionType.LongAnswer)
					{
						slot.Height += num13;
						num14 += num13;
					}
					array[item3] = slot;
				}
			}
		}
		return array;
	}
}
