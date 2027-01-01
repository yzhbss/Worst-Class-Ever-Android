using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net;
using System.Net.NetworkInformation;
using System.Threading;
using System.Threading.Tasks;

public sealed class EdgegapLatencyCache
{
	private readonly struct Sample
	{
		internal int Milliseconds { get; }

		internal double ExpiresAt { get; }

		internal Sample(int milliseconds, double expiresAt)
		{
			Milliseconds = milliseconds;
			ExpiresAt = expiresAt;
		}
	}

	private const int mMaxTargets = 128;

	private const int mParallelProbes = 4;

	private const double mCacheSeconds = 30.0;

	private readonly SemaphoreSlim mRefreshLock = new SemaphoreSlim(1, 1);

	private readonly Dictionary<string, Sample> mSamples = new Dictionary<string, Sample>(StringComparer.Ordinal);

	private readonly Func<string, CancellationToken, Task<int>> mProbe;

	private readonly Func<double> mClock;

	public EdgegapLatencyCache(Func<string, CancellationToken, Task<int>> probe = null, Func<double> clock = null)
	{
		mProbe = probe ?? new Func<string, CancellationToken, Task<int>>(ProbeIcmpAsync);
		mClock = clock ?? ((Func<double>)(() => (double)Stopwatch.GetTimestamp() / (double)Stopwatch.Frequency));
	}

	public int GetLatencyMs(string ip)
	{
		int validForMs;
		return GetLatencyMs(ip, out validForMs);
	}

	public int GetLatencyMs(string ip, out int validForMs)
	{
		validForMs = 0;
		if (string.IsNullOrEmpty(ip))
		{
			return -1;
		}
		lock (mSamples)
		{
			if (mSamples.TryGetValue(ip, out var value) && value.Milliseconds >= 0)
			{
				double num = value.ExpiresAt - mClock();
				if (num > 0.0)
				{
					validForMs = (int)Math.Ceiling(num * 1000.0);
					return value.Milliseconds;
				}
			}
			return -1;
		}
	}

	public async Task RefreshAsync(IEnumerable<string> addresses, CancellationToken cancellationToken)
	{
		await mRefreshLock.WaitAsync(cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
		try
		{
			List<string> targets = new List<string>();
			HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
			foreach (string address in addresses)
			{
				cancellationToken.ThrowIfCancellationRequested();
				if (!EdgegapNetworkInfo.IsPublicIpv4(address) || seen.Contains(address))
				{
					continue;
				}
				if (seen.Count >= 128)
				{
					break;
				}
				seen.Add(address);
				lock (mSamples)
				{
					if (!mSamples.TryGetValue(address, out var value) || value.ExpiresAt <= mClock())
					{
						targets.Add(address);
					}
				}
			}
			Dictionary<string, int> results = new Dictionary<string, int>(targets.Count, StringComparer.Ordinal);
			for (int offset = 0; offset < targets.Count; offset += 4)
			{
				cancellationToken.ThrowIfCancellationRequested();
				int count = Math.Min(4, targets.Count - offset);
				Task<int>[] array = new Task<int>[count];
				for (int i = 0; i < count; i++)
				{
					array[i] = ProbeSafeAsync(targets[offset + i], cancellationToken);
				}
				int[] array2 = await Task.WhenAll(array).ConfigureAwait(continueOnCapturedContext: false);
				cancellationToken.ThrowIfCancellationRequested();
				for (int j = 0; j < count; j++)
				{
					results[targets[offset + j]] = array2[j];
				}
			}
			cancellationToken.ThrowIfCancellationRequested();
			lock (mSamples)
			{
				double num = mClock();
				List<string> list = new List<string>();
				foreach (KeyValuePair<string, Sample> mSample in mSamples)
				{
					if (mSample.Value.ExpiresAt <= num)
					{
						list.Add(mSample.Key);
					}
				}
				foreach (string item in list)
				{
					mSamples.Remove(item);
				}
				if (mSamples.Count + results.Count > 128)
				{
					list.Clear();
					foreach (KeyValuePair<string, Sample> mSample2 in mSamples)
					{
						if (!seen.Contains(mSample2.Key))
						{
							list.Add(mSample2.Key);
						}
					}
					foreach (string item2 in list)
					{
						mSamples.Remove(item2);
					}
				}
				foreach (KeyValuePair<string, int> item3 in results)
				{
					mSamples[item3.Key] = new Sample(item3.Value, num + 30.0);
				}
			}
		}
		finally
		{
			mRefreshLock.Release();
		}
	}

	private async Task<int> ProbeSafeAsync(string ip, CancellationToken cancellationToken)
	{
		try
		{
			int num = await mProbe(ip, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
			return (num >= 0 && num <= 60000) ? num : (-1);
		}
		catch (OperationCanceledException)
		{
			throw;
		}
		catch (Exception)
		{
			return -1;
		}
	}

	private static async Task<int> ProbeIcmpAsync(string ip, CancellationToken cancellationToken)
	{
		cancellationToken.ThrowIfCancellationRequested();
		using Ping ping = new Ping();
		PingReply pingReply = await ping.SendPingAsync(IPAddress.Parse(ip), 1000).ConfigureAwait(continueOnCapturedContext: false);
		cancellationToken.ThrowIfCancellationRequested();
		return (pingReply.Status == IPStatus.Success) ? checked((int)pingReply.RoundtripTime) : (-1);
	}
}
