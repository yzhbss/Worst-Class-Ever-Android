using System;
using System.Diagnostics;
using System.Threading;
using Cysharp.Threading.Tasks;

internal sealed class UOSRoomAdminSession : IDisposable
{
	private UniTaskCompletionSource<UOSRoomAdminCredentials> mRenewal;

	private UOSRoomAdminCredentials mCredentials;

	private readonly CancellationTokenSource mLifetime = new CancellationTokenSource();

	private readonly Func<string, CancellationToken, UniTask<UOSRoomAdminCredentials>> mRenew;

	private readonly Func<double> mNow;

	private double mRenewAt;

	private double mRetryAfter;

	private bool mDisposed;

	private SteamLobbyRoomException mFailure;

	internal string RoomUuid { get; }

	internal ulong OwnerId { get; }

	internal string Endpoint { get; }

	internal UOSRoomAdminSession(string endpoint, string roomUuid, ulong ownerId, UOSRoomAdminCredentials credentials, Func<string, CancellationToken, UniTask<UOSRoomAdminCredentials>> renew, Func<double> now = null)
	{
		Endpoint = endpoint;
		RoomUuid = roomUuid;
		OwnerId = ownerId;
		mRenew = renew;
		mNow = now ?? new Func<double>(GetMonotonicSeconds);
		SetCredentials(credentials);
	}

	internal static double GetMonotonicSeconds()
	{
		return (double)Stopwatch.GetTimestamp() / (double)Stopwatch.Frequency;
	}

	internal async UniTask<string> GetTokenAsync(CancellationToken cancellationToken)
	{
		cancellationToken.ThrowIfCancellationRequested();
		ThrowIfUnavailable();
		double num = mNow();
		if (num >= mRenewAt && num >= mRetryAfter)
		{
			UniTaskCompletionSource<UOSRoomAdminCredentials> uniTaskCompletionSource = mRenewal;
			if (uniTaskCompletionSource == null || uniTaskCompletionSource.Task.Status.IsCompleted())
			{
				uniTaskCompletionSource = (mRenewal = new UniTaskCompletionSource<UOSRoomAdminCredentials>());
				CompleteRenewalAsync(uniTaskCompletionSource).Forget();
			}
			await uniTaskCompletionSource.Task.AttachExternalCancellation(cancellationToken);
		}
		cancellationToken.ThrowIfCancellationRequested();
		ThrowIfUnavailable();
		return mCredentials.Token;
	}

	internal async UniTask MaintainAsync()
	{
		CancellationToken token = mLifetime.Token;
		try
		{
			while (!mDisposed)
			{
				await UniTask.Delay(TimeSpan.FromSeconds(30.0), DelayType.Realtime, PlayerLoopTiming.Update, token);
				await GetTokenAsync(token);
			}
		}
		catch (OperationCanceledException)
		{
		}
		catch (SteamLobbyRoomException ex2)
		{
			mFailure = ex2;
		}
	}

	private async UniTask CompleteRenewalAsync(UniTaskCompletionSource<UOSRoomAdminCredentials> completion)
	{
		try
		{
			completion.TrySetResult(await RenewAsync());
		}
		catch (OperationCanceledException)
		{
			completion.TrySetCanceled();
		}
		catch (Exception exception)
		{
			completion.TrySetException(exception);
		}
	}

	private async UniTask<UOSRoomAdminCredentials> RenewAsync()
	{
		try
		{
			UOSRoomAdminCredentials uOSRoomAdminCredentials = await mRenew(mCredentials.Token, mLifetime.Token);
			if (mDisposed)
			{
				throw new OperationCanceledException();
			}
			SetCredentials(uOSRoomAdminCredentials);
			return uOSRoomAdminCredentials;
		}
		catch (SteamLobbyRoomException exception) when (IsTransient(exception) && !mDisposed && mCredentials != null && mNow() < mCredentials.DeadlineSeconds)
		{
			mRetryAfter = mNow() + 30.0;
			return mCredentials;
		}
		catch (SteamLobbyRoomException ex)
		{
			mFailure = ex;
			throw;
		}
	}

	private static bool IsTransient(SteamLobbyRoomException exception)
	{
		if (!(exception.Code == "FUNCTION_TIMEOUT") && !(exception.Code == "FUNCTION_UNREACHABLE") && exception.HttpStatusCode != 408 && exception.HttpStatusCode != 429)
		{
			return exception.HttpStatusCode >= 500;
		}
		return true;
	}

	private void SetCredentials(UOSRoomAdminCredentials credentials)
	{
		double num = mNow();
		if (credentials == null || double.IsNaN(credentials.DeadlineSeconds) || double.IsInfinity(credentials.DeadlineSeconds) || credentials.DeadlineSeconds <= num)
		{
			throw SteamLobbyRoomClient.RoomAdminTokenExpired();
		}
		mCredentials = credentials;
		mRenewAt = credentials.DeadlineSeconds - Math.Min(300.0, Math.Max(1.0, (credentials.DeadlineSeconds - num) / 5.0));
		mRetryAfter = 0.0;
	}

	private void ThrowIfUnavailable()
	{
		if (mDisposed)
		{
			throw new OperationCanceledException();
		}
		if (mFailure != null)
		{
			throw mFailure;
		}
		if (mCredentials == null || mNow() >= mCredentials.DeadlineSeconds)
		{
			throw SteamLobbyRoomClient.RoomAdminTokenExpired();
		}
	}

	public void Dispose()
	{
		if (!mDisposed)
		{
			mDisposed = true;
			mCredentials = null;
			mRenewal = null;
			mLifetime.Cancel();
			mLifetime.Dispose();
		}
	}
}
