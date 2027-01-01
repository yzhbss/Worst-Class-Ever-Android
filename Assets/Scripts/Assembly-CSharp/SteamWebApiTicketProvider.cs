using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

public static class SteamWebApiTicketProvider
{
	private static readonly ISteamWebApiTicketApi mApi = new SteamWebApiTicketApi();

	public static async UniTask<SteamWebApiTicket> GetTicketAsync(string identity, float timeoutSeconds = 10f, CancellationToken cancellationToken = default(CancellationToken), int maxRetryCount = 3)
	{
		using SteamWebApiTicketRetryRequest request = new SteamWebApiTicketRetryRequest(mApi, identity, timeoutSeconds, maxRetryCount, cancellationToken);
		int loggedRetryCount = 0;
		SteamWebApiTicket ticket;
		while (!request.TryGetTicket(cancellationToken, out ticket))
		{
			if (request.RetryCount != loggedRetryCount)
			{
				loggedRetryCount = request.RetryCount;
				Debug.LogWarning($"[Steam票据] 取票暂时失败，{request.RetryDelaySeconds:F1}秒后" + $"进行第{loggedRetryCount}/{maxRetryCount}次重试。原因：{request.LastFailureMessage}");
			}
			await UniTask.Yield(PlayerLoopTiming.Update);
		}
		return ticket;
	}
}
