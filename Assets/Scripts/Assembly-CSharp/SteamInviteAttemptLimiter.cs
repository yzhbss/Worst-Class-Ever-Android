using System.Collections.Generic;

public sealed class SteamInviteAttemptLimiter
{
	private struct AttemptWindow
	{
		public double StartedAt { get; set; }

		public int Count { get; set; }
	}

	private readonly Dictionary<string, AttemptWindow> mAttempts = new Dictionary<string, AttemptWindow>();

	private readonly List<string> mExpired = new List<string>();

	private double mGlobalWindow;

	private int mGlobalCount;

	public bool TryConsume(string steamIdentity, double now)
	{
		if (string.IsNullOrEmpty(steamIdentity))
		{
			return false;
		}
		if (now - mGlobalWindow >= 1.0 || now < mGlobalWindow)
		{
			mGlobalWindow = now;
			mGlobalCount = 0;
		}
		if (mGlobalCount >= 20)
		{
			return false;
		}
		mGlobalCount++;
		if (!mAttempts.TryGetValue(steamIdentity, out var value))
		{
			if (mAttempts.Count >= 256)
			{
				mExpired.Clear();
				foreach (KeyValuePair<string, AttemptWindow> mAttempt in mAttempts)
				{
					if (now - mAttempt.Value.StartedAt >= 60.0)
					{
						mExpired.Add(mAttempt.Key);
					}
				}
				foreach (string item in mExpired)
				{
					mAttempts.Remove(item);
				}
				if (mAttempts.Count >= 256)
				{
					return false;
				}
			}
			value.StartedAt = now;
		}
		if (now - value.StartedAt >= 60.0 || now < value.StartedAt)
		{
			value.StartedAt = now;
			value.Count = 0;
		}
		if (value.Count >= 5)
		{
			return false;
		}
		value.Count++;
		mAttempts[steamIdentity] = value;
		return true;
	}

	public void OnAccepted(string steamIdentity)
	{
		mAttempts.Remove(steamIdentity);
	}

	public void Clear()
	{
		mAttempts.Clear();
		mExpired.Clear();
		mGlobalWindow = 0.0;
		mGlobalCount = 0;
	}
}
