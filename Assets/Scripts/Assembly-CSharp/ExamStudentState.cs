using System;
using System.Collections.Generic;

public sealed class ExamStudentState
{
	public readonly HashSet<int> Completed = new HashSet<int>();

	public bool CompletionBonusAwarded;

	public readonly Dictionary<int, double> Expires = new Dictionary<int, double>();

	public readonly Dictionary<int, double> Durations = new Dictionary<int, double>();

	public uint Revision;

	public ulong UserUID;

	public ulong DisplayPaperUID;

	public ulong DisplayPaperStudentUID;

	public ulong DisplaySeatUID;

	public uint LastRequestID;

	public uint LastPeekRequestID;

	internal readonly HashSet<ulong> AssignedPapers = new HashSet<ulong>();

	internal readonly Dictionary<uint, (ulong PaperUID, int Question, bool Bonus, uint Revision)> AnswerReceipts = new Dictionary<uint, (ulong, int, bool, uint)>();

	public bool Grant(int number, double now, double duration)
	{
		if (number <= 0 || !(duration > 0.0) || Completed.Contains(number))
		{
			return false;
		}
		Expires[number] = now + duration;
		Durations[number] = duration;
		Revision++;
		return true;
	}

	public double Remaining(int number, double now)
	{
		if (Completed.Contains(number))
		{
			return 0.0;
		}
		if (!Expires.TryGetValue(number, out var value))
		{
			return 0.0;
		}
		return Math.Max(0.0, value - now);
	}

	public bool TryRecordAnswer(uint request, ulong paper, int number)
	{
		if (request == 0 || !AssignedPapers.Contains(paper) || AnswerReceipts.ContainsKey(request) || !Expires.ContainsKey(number) || !CompleteQuestion(number))
		{
			return false;
		}
		LastRequestID = Math.Max(request, LastRequestID);
		return true;
	}

	internal bool CompleteQuestion(int number)
	{
		if (number <= 0 || !Completed.Add(number))
		{
			return false;
		}
		Expires.Remove(number);
		Durations.Remove(number);
		Revision++;
		return true;
	}
}
