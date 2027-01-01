using System;
using UnityEngine;

public sealed class RadioExerciseTimeline
{
	private const float BadPoints = 0.5f;

	private const float CoolPoints = 0.625f;

	private const float GreatPoints = 0.75f;

	private const float PerfectPoints = 1f;

	internal const float ShowtimeTickPoints = 0.12f;

	internal const int ShowtimeCombo = 5;

	internal const float SubmitPhase = 0.75f;

	private readonly double mSweepSeconds;

	private readonly Vector4 mHalfWidths;

	private long mConsumedSweep = -1L;

	private readonly double mFirstBeatTime;

	private readonly double mEndTime;

	private readonly System.Random mDirections;

	private readonly int[] mArrows = new int[7];

	private readonly Action<float, int> mScore;

	private int mLastSubmitQuestion;

	private double mEarlyReturnEnd = double.PositiveInfinity;

	public int Revision { get; private set; }

	public int Progress { get; private set; }

	public int ArrowCount { get; private set; }

	public int QuestionNumber { get; private set; }

	public int RewardItemId { get; private set; }

	internal bool RewardKnown { get; private set; }

	public bool HasItemReward => RewardItemId > 0;

	public bool IsPreviewing { get; private set; }

	public bool CanSubmit { get; private set; }

	internal bool IsSweeping
	{
		get
		{
			if (CanSubmit)
			{
				return !IsShowtime;
			}
			return false;
		}
	}

	internal int ArrowGroupBeat => QuestionNumber;

	public ERadioExerciseGrade LastGrade { get; private set; }

	internal float ConfirmedActionPoints { get; private set; }

	public int SuccessStreak { get; private set; }

	public int ComboTier => Math.Min(SuccessStreak, 5);

	public double LastSubmitTime { get; private set; } = double.NegativeInfinity;

	internal int LastSubmitTier { get; private set; }

	public double ShowtimeStart { get; private set; }

	public double ShowtimeMusicStart { get; private set; }

	public double ShowtimeEnd { get; private set; }

	internal double ShowtimeReturnAt { get; private set; } = double.PositiveInfinity;

	public bool IsShowtime => ShowtimeEnd > ShowtimeStart;

	internal float WindowHalfWidth => mHalfWidths.w;

	internal event Action<int, bool> ArrowPressed;

	internal event Action<double> SubmitPressed;

	public RadioExerciseTimeline(RadioExerciseSetting setting, double firstBeatTime, double endTime, int seed, ulong layoutUID, ulong studentUID, Action<float, int> score, RadioExerciseComponent layout = null)
	{
		mFirstBeatTime = firstBeatTime;
		mSweepSeconds = 4.0 * setting.BeatSeconds;
		mHalfWidths = setting.JudgementHalfWidths;
		mEndTime = endTime;
		mScore = score;
		int seed2 = seed ^ (studentUID.GetHashCode() * 397);
		mDirections = new System.Random(seed2);
		NextQuestion();
	}

	private void NextQuestion()
	{
		QuestionNumber++;
		RewardKnown = false;
		RewardItemId = 0;
		Progress = 0;
		int num = mDirections.Next(100);
		int arrowCount = ((num < 50) ? ((num >= 15) ? 5 : 4) : ((num >= 85) ? 7 : 6));
		ArrowCount = arrowCount;
		for (int i = 0; i < ArrowCount; i++)
		{
			mArrows[i] = mDirections.Next(4);
		}
		Revision++;
	}

	public int GetArrow(int index)
	{
		return mArrows[index];
	}

	internal void ApplyReward(RadioExerciseRewardOffer_S2C offer)
	{
		if (offer.requestedQuestion == QuestionNumber && (!RewardKnown || offer.question != QuestionNumber || RewardItemId != offer.itemID))
		{
			QuestionNumber = offer.question;
			RewardKnown = true;
			RewardItemId = offer.itemID;
			Revision++;
		}
	}

	internal static float PointsForGrade(ERadioExerciseGrade grade)
	{
		return grade switch
		{
			ERadioExerciseGrade.Perfect => 1f, 
			ERadioExerciseGrade.Great => 0.75f, 
			ERadioExerciseGrade.Cool => 0.625f, 
			ERadioExerciseGrade.Bad => 0.5f, 
			_ => 0f, 
		};
	}

	internal static int CountShowtimeTicks(double previousBeat, double currentBeat)
	{
		return Math.Max(0, (int)Math.Floor(currentBeat * 2.0 + 1E-09) - (int)Math.Floor(previousBeat * 2.0 + 1E-09));
	}

	private double SweepPosition(double now)
	{
		return (now - mFirstBeatTime) / mSweepSeconds;
	}

	private long SweepNumber(double now)
	{
		return (long)Math.Floor(SweepPosition(now) + 1E-09);
	}

	internal bool CanSubmitOnCurrentSweep(double now)
	{
		long num = SweepNumber(now);
		if (IsSweeping && Progress == ArrowCount && num != mConsumedSweep)
		{
			return mFirstBeatTime + (double)((float)num + 0.75f) * mSweepSeconds < mEndTime;
		}
		return false;
	}

	internal float GetCursorPhase(double now)
	{
		return (float)Math.Max(0.0, SweepPosition(now) - (double)SweepNumber(now));
	}

	public void Advance(double now)
	{
		bool flag = now < mFirstBeatTime;
		bool flag2 = !flag && now < mEndTime;
		if (flag != IsPreviewing || flag2 != CanSubmit)
		{
			IsPreviewing = flag;
			CanSubmit = flag2;
			Revision++;
		}
		if (IsShowtime && now >= Math.Min(ShowtimeEnd, mEarlyReturnEnd))
		{
			EndShowtime();
		}
	}

	public bool? PressArrow(int direction)
	{
		if (IsShowtime || !CanSubmit || Progress >= ArrowCount)
		{
			return null;
		}
		int progress = Progress;
		bool flag = mArrows[progress] == direction;
		Progress = (flag ? (progress + 1) : 0);
		Revision++;
		ArrowPressed?.Invoke(progress, flag);
		return flag;
	}

	public bool Submit(double now)
	{
		if (IsShowtime || !CanSubmit || now >= mEndTime || now == LastSubmitTime)
		{
			return false;
		}
		SubmitPressed?.Invoke(now);
		if (!CanSubmitOnCurrentSweep(now))
		{
			return false;
		}
		mConsumedSweep = SweepNumber(now);
		double num = Math.Abs(SweepPosition(now) - (double)mConsumedSweep - 0.75);
		ERadioExerciseGrade eRadioExerciseGrade = ERadioExerciseGrade.Miss;
		for (int i = 0; i < 4; i++)
		{
			if (!(num > (double)mHalfWidths[i] + 1E-08))
			{
				eRadioExerciseGrade = (ERadioExerciseGrade)(i + 1);
				break;
			}
		}
		mLastSubmitQuestion = QuestionNumber;
		ConfirmedActionPoints = 0f;
		LastGrade = eRadioExerciseGrade;
		LastSubmitTime = now;
		SuccessStreak = ((eRadioExerciseGrade != ERadioExerciseGrade.Miss) ? (SuccessStreak + 1) : 0);
		LastSubmitTier = ComboTier;
		Progress = 0;
		Revision++;
		if (eRadioExerciseGrade != ERadioExerciseGrade.Miss)
		{
			int questionNumber = QuestionNumber;
			NextQuestion();
			mScore(PointsForGrade(eRadioExerciseGrade), questionNumber);
		}
		return true;
	}

	internal void ConfirmActionScore(int question, float amount)
	{
		if (question == mLastSubmitQuestion)
		{
			ERadioExerciseGrade lastGrade = LastGrade;
			if (lastGrade != ERadioExerciseGrade.None && lastGrade != ERadioExerciseGrade.Miss)
			{
				ConfirmedActionPoints = amount;
				Revision++;
			}
		}
	}

	internal void BeginShowtime(double now, double introDuration, double musicDuration)
	{
		ShowtimeStart = now;
		ShowtimeMusicStart = now + introDuration;
		ShowtimeEnd = Math.Min(mEndTime, ShowtimeMusicStart + musicDuration);
		Revision++;
	}

	internal void RequestShowtimeReturn(double now, float duration)
	{
		if (IsShowtime && double.IsPositiveInfinity(ShowtimeReturnAt))
		{
			ShowtimeReturnAt = now;
			mEarlyReturnEnd = now + (double)duration;
		}
	}

	internal void EndShowtime()
	{
		if (IsShowtime)
		{
			double num = (ShowtimeEnd = 0.0);
			double showtimeStart = (ShowtimeMusicStart = num);
			ShowtimeStart = showtimeStart;
			ShowtimeReturnAt = (mEarlyReturnEnd = double.PositiveInfinity);
			mConsumedSweep = -1L;
			SuccessStreak = 0;
			Revision++;
		}
	}

	internal void ResetAfterCapture()
	{
		EndShowtime();
		mConsumedSweep = -1L;
		int num = (LastSubmitTier = 0);
		int progress = (SuccessStreak = num);
		Progress = progress;
		LastGrade = ERadioExerciseGrade.None;
		ConfirmedActionPoints = 0f;
		LastSubmitTime = double.NegativeInfinity;
		Revision++;
	}
}
