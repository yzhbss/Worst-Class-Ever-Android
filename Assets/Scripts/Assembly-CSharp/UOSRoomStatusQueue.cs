internal sealed class UOSRoomStatusQueue
{
	private bool mLatestStarted;

	private bool mHasPending;

	private bool mInFlight;

	private bool mInFlightStarted;

	private bool mInvalidated;

	internal void Request(bool started)
	{
		if (!mInvalidated)
		{
			mLatestStarted = started;
			mHasPending = !mInFlight || mInFlightStarted != started;
		}
	}

	internal bool TryTake(out bool started)
	{
		started = false;
		if (mInvalidated || mInFlight || !mHasPending)
		{
			return false;
		}
		started = mLatestStarted;
		mInFlightStarted = started;
		mHasPending = false;
		mInFlight = true;
		return true;
	}

	internal void Complete()
	{
		mInFlight = false;
	}

	internal void Invalidate()
	{
		mInvalidated = true;
		mHasPending = false;
	}
}
