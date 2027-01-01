using System;
using Steamworks;

public sealed class SteamWebApiTicket : IDisposable
{
	private readonly ISteamWebApiTicketApi mApi;

	private readonly uint mAppId;

	private HAuthTicket mHandle;

	public string HexTicket { get; private set; }

	public string Identity { get; }

	public ulong SteamId { get; }

	public bool IsDisposed => mHandle == HAuthTicket.Invalid;

	internal SteamWebApiTicket(ISteamWebApiTicketApi api, HAuthTicket handle, string hexTicket, string identity, ulong steamId, uint appId)
	{
		mApi = api;
		mHandle = handle;
		mAppId = appId;
		HexTicket = hexTicket;
		Identity = identity;
		SteamId = steamId;
	}

	public void Dispose()
	{
		if (!IsDisposed)
		{
			SteamWebApiTicketRequest.EnsureMainThread(mApi);
			HAuthTicket handle = mHandle;
			mHandle = HAuthTicket.Invalid;
			HexTicket = string.Empty;
			mApi.CancelTicket(handle, SteamId, mAppId);
		}
	}
}
