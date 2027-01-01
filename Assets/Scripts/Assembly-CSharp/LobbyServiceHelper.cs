using System;
using System.Collections;
using System.Threading;
using Cysharp.Threading.Tasks;
using Unity.Sync.Relay.Lobby;

public static class LobbyServiceHelper
{
	public static UniTask<CreateRoomResponse> CreateRoomAsync(CreateRoomRequest request, CancellationToken cancellationToken = default(CancellationToken))
	{
		return RunLobbyCoroutine((Action<CreateRoomResponse> callback) => LobbyService.AsyncCreateRoom(request, callback), cancellationToken);
	}

	public static UniTask<ListRoomResponse> ListRoomAsync(ListRoomRequest request, CancellationToken cancellationToken = default(CancellationToken))
	{
		return RunLobbyCoroutine((Action<ListRoomResponse> callback) => LobbyService.AsyncListRoom(request, callback), cancellationToken);
	}

	public static UniTask<QueryRoomResponse> QueryRoomAsync(string roomId, CancellationToken cancellationToken = default(CancellationToken))
	{
		return RunLobbyCoroutine((Action<QueryRoomResponse> callback) => LobbyService.AsyncQueryRoom(roomId, callback), cancellationToken);
	}

	public static UniTask<QueryRoomResponse> QueryRoomByRoomCodeAsync(string roomCode, CancellationToken cancellationToken = default(CancellationToken))
	{
		return RunLobbyCoroutine((Action<QueryRoomResponse> callback) => LobbyService.AsyncQueryRoomByRoomCode(Uri.EscapeDataString(roomCode), callback), cancellationToken);
	}

	public static UniTask<UpdateRoomResponse> UpdateRoomAsync(string roomId, UpdateRoomRequest request, CancellationToken cancellationToken = default(CancellationToken))
	{
		return RunLobbyCoroutine((Action<UpdateRoomResponse> callback) => LobbyService.AsyncUpdateRoom(roomId, request, callback), cancellationToken);
	}

	public static UniTask<ChangeRoomStatusResponse> ChangeRoomStatusAsync(string roomId, LobbyRoomStatus status, CancellationToken cancellationToken = default(CancellationToken))
	{
		return RunLobbyCoroutine((Action<ChangeRoomStatusResponse> callback) => LobbyService.ChangeRoomStatus(roomId, status, callback), cancellationToken);
	}

	private static async UniTask<T> RunLobbyCoroutine<T>(Func<Action<T>, IEnumerator> coroutineFactory, CancellationToken cancellationToken)
	{
		cancellationToken.ThrowIfCancellationRequested();
		bool receivedResult = false;
		T response = default;
		IEnumerator routine = coroutineFactory((T result) =>
		{
			if (!receivedResult)
			{
				response = result;
				receivedResult = true;
			}
		});
		try
		{
			await routine.ToUniTask(PlayerLoopTiming.Update, cancellationToken);
		}
		finally
		{
			IDisposable disposable = routine as IDisposable;
			if (disposable != null)
			{
				disposable.Dispose();
			}
		}
		cancellationToken.ThrowIfCancellationRequested();
		if (!receivedResult)
		{
			throw new InvalidOperationException("UOS 大厅请求结束但未返回结果");
		}
		return response;
	}
}
