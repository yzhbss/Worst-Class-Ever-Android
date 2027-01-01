using System;
using System.Diagnostics;
using Cysharp.Threading.Tasks;
using Steamworks;

internal sealed class SteamWebApiTicketApi : ISteamWebApiTicketApi
{
	public bool IsMainThread => PlayerLoopHelper.IsMainThread;

	public bool IsInitialized => SteamManager.CallbackPumpActive;

	public bool IsLoggedOn => SteamUser.BLoggedOn();

	public ulong SteamId => SteamUser.GetSteamID().m_SteamID;

	public uint AppId => SteamUtils.GetAppID().m_AppId;

	public double RealtimeSeconds => (double)Stopwatch.GetTimestamp() / (double)Stopwatch.Frequency;

	public IDisposable Subscribe(Action<GetTicketForWebApiResponse_t> callback)
	{
		return Callback<GetTicketForWebApiResponse_t>.Create(callback.Invoke);
	}

	public HAuthTicket RequestTicket(string identity)
	{
		return SteamUser.GetAuthTicketForWebApi(identity);
	}

	public void CancelTicket(HAuthTicket handle, ulong steamId, uint appId)
	{
		if (IsInitialized && SteamId == steamId && AppId == appId)
		{
			SteamUser.CancelAuthTicket(handle);
		}
	}
}
