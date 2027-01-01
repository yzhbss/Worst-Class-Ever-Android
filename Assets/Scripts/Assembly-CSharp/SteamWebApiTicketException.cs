using System;
using Steamworks;

public sealed class SteamWebApiTicketException : InvalidOperationException
{
	public EResult SteamResult { get; }

	public bool IsTransient
	{
		get
		{
			if (SteamResult != EResult.k_EResultFail && SteamResult != EResult.k_EResultNoConnection && SteamResult != EResult.k_EResultTimeout && SteamResult != EResult.k_EResultBusy && SteamResult != EResult.k_EResultServiceUnavailable && SteamResult != EResult.k_EResultConnectFailed && SteamResult != EResult.k_EResultIOFailure && SteamResult != EResult.k_EResultRemoteDisconnect)
			{
				return SteamResult == EResult.k_EResultTryAnotherCM;
			}
			return true;
		}
	}

	internal SteamWebApiTicketException(EResult steamResult, string message)
		: base(message)
	{
		SteamResult = steamResult;
	}
}
