using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Threading;

internal sealed class EdgegapDtlsQueue
{
	private const int mMaxCount = 256;

	private const int mMaxBytes = 2097152;

	private const int mTimeoutMs = 10000;

	private readonly Queue<KeyValuePair<long, byte[]>> mQueue = new Queue<KeyValuePair<long, byte[]>>();

	private readonly bool mDropOldest;

	private readonly int mMaximumAgeMs;

	private int mBytes;

	private bool mClosed;

	internal static long NowMs => Stopwatch.GetTimestamp() * 1000 / Stopwatch.Frequency;

	internal EdgegapDtlsQueue(bool dropOldest = false, int maximumAgeMs = 250)
	{
		mDropOldest = dropOldest;
		mMaximumAgeMs = (dropOldest ? maximumAgeMs : 10000);
	}

	internal bool Put(byte[] data, int maximumAgeMs = 0)
	{
		lock (mQueue)
		{
			if (mClosed || data == null || data.Length > 2097152)
			{
				return false;
			}
			if (mDropOldest)
			{
				while (mQueue.Count > 0 && (mQueue.Count >= 256 || data.Length > 2097152 - mBytes || NowMs > mQueue.Peek().Key))
				{
					mBytes -= mQueue.Dequeue().Value.Length;
				}
			}
			else if (mQueue.Count >= 256 || data.Length > 2097152 - mBytes)
			{
				return false;
			}
			long key = NowMs + ((maximumAgeMs > 0) ? maximumAgeMs : mMaximumAgeMs);
			mQueue.Enqueue(new KeyValuePair<long, byte[]>(key, data));
			mBytes += data.Length;
			Monitor.PulseAll(mQueue);
			return true;
		}
	}

	internal bool PutWait(byte[] data, int maximumAgeMs = 0)
	{
		if (mDropOldest)
		{
			return Put(data, maximumAgeMs);
		}
		long num = NowMs + 10000;
		lock (mQueue)
		{
			while (!mClosed && (mQueue.Count >= 256 || data.Length > 2097152 - mBytes))
			{
				long num2 = num - NowMs;
				if (num2 <= 0)
				{
					return false;
				}
				Monitor.Wait(mQueue, (int)num2);
			}
			return Put(data, maximumAgeMs);
		}
	}

	internal byte[] Take(int waitMs = 0)
	{
		lock (mQueue)
		{
			if (mQueue.Count == 0 && !mClosed && waitMs > 0)
			{
				Monitor.Wait(mQueue, waitMs);
			}
			while (mQueue.Count > 0)
			{
				KeyValuePair<long, byte[]> keyValuePair = mQueue.Dequeue();
				mBytes -= keyValuePair.Value.Length;
				Monitor.PulseAll(mQueue);
				if (NowMs <= keyValuePair.Key)
				{
					return keyValuePair.Value;
				}
				if (!mDropOldest)
				{
					throw new IOException("DTLS queue expired.");
				}
			}
			return null;
		}
	}

	internal void Close()
	{
		lock (mQueue)
		{
			mClosed = true;
			mQueue.Clear();
			mBytes = 0;
			Monitor.PulseAll(mQueue);
		}
	}
}
