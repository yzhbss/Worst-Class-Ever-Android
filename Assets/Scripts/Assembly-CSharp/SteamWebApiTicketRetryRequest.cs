using System;
using System.Threading;

internal sealed class SteamWebApiTicketRetryRequest : IDisposable
{
	private readonly ISteamWebApiTicketApi mApi;

	private readonly string mIdentity;

	private readonly float mTimeoutSeconds;

	private readonly int mMaxRetryCount;

	private readonly ulong mSteamId;

	private readonly uint mAppId;

	private SteamWebApiTicketRequest mRequest;

	private double mNextAttemptTime;

	private double mNextDelaySeconds = 0.5;

	private bool mDisposed;

	private bool mCompleted;

	internal int RetryCount { get; private set; }

	internal double RetryDelaySeconds { get; private set; }

	internal string LastFailureMessage { get; private set; }

	internal SteamWebApiTicketRetryRequest(ISteamWebApiTicketApi api, string identity, float timeoutSeconds, int maxRetryCount, CancellationToken cancellationToken = default(CancellationToken))
	{
		mApi = api ?? throw new ArgumentNullException("api");
		SteamWebApiTicketRequest.EnsureMainThread(api);
		cancellationToken.ThrowIfCancellationRequested();
		SteamWebApiTicketRequest.ValidateArguments(identity, timeoutSeconds);
		if (maxRetryCount < 0)
		{
			throw new ArgumentOutOfRangeException("maxRetryCount");
		}
		if (!api.IsInitialized)
		{
			throw new InvalidOperationException("Steam 尚未初始化。");
		}
		mIdentity = identity;
		mTimeoutSeconds = timeoutSeconds;
		mMaxRetryCount = maxRetryCount;
		mSteamId = api.SteamId;
		mAppId = api.AppId;
	}

	internal bool TryGetTicket(CancellationToken cancellationToken, out SteamWebApiTicket ticket)
	{
		SteamWebApiTicketRequest.EnsureMainThread(mApi);
		ticket = null;
		if (mDisposed || mCompleted)
		{
			throw new ObjectDisposedException("SteamWebApiTicketRetryRequest");
		}
		cancellationToken.ThrowIfCancellationRequested();
		if (!mApi.IsInitialized || mApi.SteamId != mSteamId || mApi.AppId != mAppId)
		{
			throw new InvalidOperationException("重试取票期间 Steam 会话发生变化。");
		}
		if (mRequest == null && mApi.RealtimeSeconds < mNextAttemptTime)
		{
			return false;
		}
		try
		{
			if (mRequest == null)
			{
				mRequest = new SteamWebApiTicketRequest(mApi, mIdentity, mTimeoutSeconds, cancellationToken);
			}
			if (!mRequest.TryGetTicket(cancellationToken, out ticket))
			{
				return false;
			}
			mCompleted = true;
			return true;
		}
		catch (Exception ex) when (ex is TimeoutException || (ex is SteamWebApiTicketException ex2 && ex2.IsTransient))
		{
			mRequest?.Dispose();
			mRequest = null;
			if (RetryCount >= mMaxRetryCount)
			{
				throw;
			}
			RetryCount++;
			LastFailureMessage = ex.Message;
			RetryDelaySeconds = mNextDelaySeconds;
			mNextDelaySeconds = Math.Min(mNextDelaySeconds * 2.0, 2.0);
			mNextAttemptTime = mApi.RealtimeSeconds + RetryDelaySeconds;
			return false;
		}
	}

	public void Dispose()
	{
		if (!mDisposed)
		{
			SteamWebApiTicketRequest.EnsureMainThread(mApi);
			mDisposed = true;
			mRequest?.Dispose();
			mRequest = null;
		}
	}
}
