using System;
using System.Collections.Generic;

public sealed class ExamPaperState
{
	private readonly HashSet<int> completed = new HashSet<int>();

	private readonly Dictionary<int, float> expires = new Dictionary<int, float>();

	private readonly List<int> order = new List<int>();

	public int WritingQuestion { get; private set; } = -1;

	public float Progress { get; private set; }

	internal int SelectionVersion { get; private set; }

	public int CompletedCount => completed.Count;

	public event Action<int> AnswerCompleted;

	internal float GetInspirationEnd(int number)
	{
		if (!expires.TryGetValue(number, out var value))
		{
			return float.PositiveInfinity;
		}
		return value;
	}

	public bool IsCompleted(int number)
	{
		return completed.Contains(number);
	}

	public bool AreAllCompleted(ExamQuestion[] questions)
	{
		bool result = false;
		if (questions == null)
		{
			return false;
		}
		foreach (ExamQuestion examQuestion in questions)
		{
			if (examQuestion != null)
			{
				result = true;
				if (!IsCompleted(examQuestion.number))
				{
					return false;
				}
			}
		}
		return result;
	}

	public int[] GetCompletedQuestions()
	{
		int[] array = new int[completed.Count];
		completed.CopyTo(array);
		return array;
	}

	public bool ReplaceCompleted(IReadOnlyList<int> numbers)
	{
		if (numbers == null)
		{
			numbers = Array.Empty<int>();
		}
		if (completed.SetEquals(numbers))
		{
			return false;
		}
		SelectionVersion++;
		completed.Clear();
		foreach (int number in numbers)
		{
			if (number >= 0)
			{
				completed.Add(number);
				expires.Remove(number);
				order.Remove(number);
			}
		}
		if (completed.Contains(WritingQuestion))
		{
			Interrupt();
		}
		return true;
	}

	public void ClearInspiration()
	{
		if (expires.Count > 0)
		{
			SelectionVersion++;
		}
		expires.Clear();
		order.Clear();
	}

	public void RemoveInspiration(int number)
	{
		if (expires.Remove(number))
		{
			SelectionVersion++;
		}
		order.Remove(number);
	}

	public void SetPredictedProgress(float progress)
	{
		Progress = Math.Max(0f, Math.Min(1f, progress));
	}

	public float Remaining(int number, float now)
	{
		if (!expires.TryGetValue(number, out var value))
		{
			return 0f;
		}
		return Math.Max(0f, value - now);
	}

	public bool Grant(int number, float now, float duration)
	{
		if (IsCompleted(number) || duration <= 0f)
		{
			return false;
		}
		order.Remove(number);
		order.Add(number);
		expires[number] = now + duration;
		SelectionVersion++;
		return true;
	}

	public void GrantAllForTesting(ExamQuestion[] questions, float now)
	{
		for (int num = 2; num >= 0; num--)
		{
			for (int num2 = questions.Length - 1; num2 >= 0; num2--)
			{
				ExamQuestion examQuestion = questions[num2];
				if (examQuestion != null && ((examQuestion.type == ExamQuestionType.LongAnswer) ? 2 : ((examQuestion.type == ExamQuestionType.ShortAnswer) ? 1 : 0)) == num)
				{
					Grant(examQuestion.number, now, float.PositiveInfinity);
				}
			}
		}
	}

	public int Earliest(float now)
	{
		foreach (int item in order)
		{
			if (!IsCompleted(item) && Remaining(item, now) > 0f)
			{
				return item;
			}
		}
		return -1;
	}

	public int Latest(float now)
	{
		for (int num = order.Count - 1; num >= 0; num--)
		{
			if (!IsCompleted(order[num]) && Remaining(order[num], now) > 0f)
			{
				return order[num];
			}
		}
		return -1;
	}

	public int SoonestExpiring(ExamQuestion[] questions, float now)
	{
		int num = -1;
		float num2 = float.PositiveInfinity;
		if (questions == null)
		{
			return num;
		}
		foreach (ExamQuestion examQuestion in questions)
		{
			if (examQuestion != null && !IsCompleted(examQuestion.number))
			{
				float num3 = Remaining(examQuestion.number, now);
				if (num3 > 0f && (num < 0 || num3 < num2 || (num3 == num2 && examQuestion.number < num)))
				{
					num = examQuestion.number;
					num2 = num3;
				}
			}
		}
		return num;
	}

	public bool Begin(int number, float now)
	{
		if (IsCompleted(number) || Remaining(number, now) <= 0f)
		{
			return false;
		}
		WritingQuestion = number;
		Progress = 0f;
		return true;
	}

	public bool Advance(float delta, float duration)
	{
		if (WritingQuestion < 0)
		{
			return false;
		}
		Progress += Math.Max(0f, delta) / Math.Max(0.01f, duration);
		if (Progress < 1f)
		{
			return false;
		}
		return Complete(WritingQuestion);
	}

	public bool Complete(int number)
	{
		if (number < 0 || !completed.Add(number))
		{
			return false;
		}
		SelectionVersion++;
		expires.Remove(number);
		order.Remove(number);
		if (WritingQuestion == number)
		{
			Interrupt();
		}
		AnswerCompleted?.Invoke(number);
		return true;
	}

	public void Interrupt()
	{
		WritingQuestion = -1;
		Progress = 0f;
	}
}
