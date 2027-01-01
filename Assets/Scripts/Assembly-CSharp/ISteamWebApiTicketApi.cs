using System;
using Steamworks;

internal interface ISteamWebApiTicketApi
{
	bool IsMainThread { get; }

	bool IsInitialized { get; }

	bool IsLoggedOn { get; }

	ulong SteamId { get; }

	uint AppId { get; }

	double RealtimeSeconds { get; }

	IDisposable Subscribe(Action<GetTicketForWebApiResponse_t> callback);

	HAuthTicket RequestTicket(string identity);

	void CancelTicket(HAuthTicket handle, ulong steamId, uint appId);
}
