using System;
using System.Threading;
using Steamworks;

internal sealed class SteamWebApiTicketRequest : IDisposable
{
	private readonly ISteamWebApiTicketApi mApi;

	private readonly string mIdentity;

	private readonly ulong mSteamId;

	private readonly uint mAppId;

	private readonly double mDeadline;

	private IDisposable mSubscription;

	private HAuthTicket mHandle;

	private GetTicketForWebApiResponse_t mResponse;

	private bool mHasResponse;

	private bool mDisposed;

	private bool mTaken;

	internal SteamWebApiTicketRequest(ISteamWebApiTicketApi api, string identity, float timeoutSeconds, CancellationToken cancellationToken = default(CancellationToken))
	{
		mApi = api ?? throw new ArgumentNullException("api");
		EnsureMainThread(api);
		cancellationToken.ThrowIfCancellationRequested();
		ValidateArguments(identity, timeoutSeconds);
		if (!api.IsInitialized)
		{
			throw new InvalidOperationException("Steam 尚未初始化。");
		}
		if (!api.IsLoggedOn)
		{
			throw new SteamWebApiTicketException(EResult.k_EResultNoConnection, "Steam 暂时未连接服务器。");
		}
		mIdentity = identity;
		mSteamId = api.SteamId;
		mAppId = api.AppId;
		mDeadline = api.RealtimeSeconds + (double)timeoutSeconds;
		try
		{
			mSubscription = api.Subscribe(OnTicketResponse);
			mHandle = api.RequestTicket(identity);
			if (mHandle == HAuthTicket.Invalid)
			{
				throw new SteamWebApiTicketException(EResult.k_EResultFail, "Steam 未能创建 Web API 票据。");
			}
		}
		catch
		{
			Dispose();
			throw;
		}
	}

	internal bool TryGetTicket(CancellationToken cancellationToken, out SteamWebApiTicket ticket)
	{
		EnsureMainThread(mApi);
		ticket = null;
		if (mDisposed || mTaken)
		{
			throw new ObjectDisposedException("SteamWebApiTicketRequest");
		}
		cancellationToken.ThrowIfCancellationRequested();
		if (!mApi.IsInitialized || mApi.SteamId != mSteamId || mApi.AppId != mAppId)
		{
			throw new InvalidOperationException("获取票据期间 Steam 会话发生变化。");
		}
		if (!mApi.IsLoggedOn)
		{
			throw new SteamWebApiTicketException(EResult.k_EResultNoConnection, "Steam 暂时未连接服务器。");
		}
		if (mApi.RealtimeSeconds >= mDeadline)
		{
			throw new TimeoutException("等待 Steam Web API 票据超时。");
		}
		if (!mHasResponse)
		{
			return false;
		}
		if (mResponse.m_eResult != EResult.k_EResultOK)
		{
			throw new SteamWebApiTicketException(mResponse.m_eResult, $"Steam 获取 Web API 票据失败：{mResponse.m_eResult}。");
		}
		int cubTicket = mResponse.m_cubTicket;
		byte[] rgubTicket = mResponse.m_rgubTicket;
		if (rgubTicket == null || cubTicket <= 0 || cubTicket > rgubTicket.Length || cubTicket > 2560)
		{
			throw new InvalidOperationException("Steam 返回的票据长度不合法。");
		}
		char[] array = new char[cubTicket * 2];
		for (int i = 0; i < cubTicket; i++)
		{
			array[i * 2] = "0123456789abcdef"[rgubTicket[i] >> 4];
			array[i * 2 + 1] = "0123456789abcdef"[rgubTicket[i] & 0xF];
		}
		ticket = new SteamWebApiTicket(mApi, mHandle, new string(array), mIdentity, mSteamId, mAppId);
		mHandle = HAuthTicket.Invalid;
		mTaken = true;
		return true;
	}

	private void OnTicketResponse(GetTicketForWebApiResponse_t response)
	{
		if (!mDisposed && !mTaken && !mHasResponse && !(response.m_hAuthTicket != mHandle))
		{
			mResponse = response;
			mHasResponse = true;
		}
	}

	public void Dispose()
	{
		if (mDisposed)
		{
			return;
		}
		EnsureMainThread(mApi);
		mDisposed = true;
		try
		{
			mSubscription?.Dispose();
		}
		finally
		{
			mSubscription = null;
			mResponse = default;
			HAuthTicket hAuthTicket = mHandle;
			mHandle = HAuthTicket.Invalid;
			if (hAuthTicket != HAuthTicket.Invalid)
			{
				mApi.CancelTicket(hAuthTicket, mSteamId, mAppId);
			}
		}
	}

	internal static void EnsureMainThread(ISteamWebApiTicketApi api)
	{
		if (!api.IsMainThread)
		{
			throw new InvalidOperationException("Steam 票据接口必须在 Unity 主线程调用。");
		}
	}

	internal static void ValidateArguments(string identity, float timeoutSeconds)
	{
		if (string.IsNullOrWhiteSpace(identity))
		{
			throw new ArgumentException("Steam 验票服务 identity 不能为空。", "identity");
		}
		if (timeoutSeconds <= 0f || float.IsNaN(timeoutSeconds) || float.IsInfinity(timeoutSeconds))
		{
			throw new ArgumentOutOfRangeException("timeoutSeconds");
		}
	}
}
