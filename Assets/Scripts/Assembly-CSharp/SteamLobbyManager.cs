using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using Cysharp.Threading.Tasks;
using Mirror;
using Steamworks;
using Unity.Sync.Relay.Lobby;
using UnityEngine;

public class SteamLobbyManager : MonoSingletonT<SteamLobbyManager>
{
	public enum LobbyExistenceState
	{
		None = 0,
		Pending = 1,
		Exists = 2,
		NotExists = 3
	}

	public enum ELobbyState
	{
		None = 0,
		NoCreate = 1,
		Creating = 2,
		Created = 3
	}

	private sealed class LobbyCreateAttempt
	{
		public CallResult<LobbyCreated_t> Result;

		public UniTaskCompletionSource<bool> Completion;

		public bool Abandoned;

		public SteamAPICall_t Request { get; set; }

		public float SubmittedAt { get; set; }

		public ulong CallbackPumpCountAtSubmit { get; set; }

		public bool CallbackReceived { get; set; }

		public bool IsPrivate { get; set; }
	}

	private sealed class LobbyJoinAttempt
	{
		public CallResult<LobbyEnter_t> Result { get; set; }

		public CSteamID LobbyId { get; set; }

		public bool SuppressConnect { get; set; }

		public bool ValidateRoom { get; set; }

		public bool Abandoned { get; set; }

		public int JoinVersion { get; set; }
	}

	private const string LOBBY_NAME_KEY = "roomName";

	private const string LOBBY_STATUS_KEY = "roomStatus";

	private const string LOBBY_MAX_PLAYERS_KEY = "roomMaxPlayers";

	private const string LOBBY_PRIVATE_KEY = "roomIsPrivate";

	private const string LOBBY_PING_LOCATION_KEY = "steamPingLocation";

	private Callback<GameLobbyJoinRequested_t> mJoinRequest;

	private Callback<LobbyDataUpdate_t> mLobbyDataUpdate;

	private bool mLobbyListQueryActive;

	private UniTaskCompletionSource<List<LobbyRoom>> mLobbyListCompletion;

	private readonly List<LobbyCreateAttempt> mLobbyCreateAttempts = new List<LobbyCreateAttempt>();

	private LobbyCreateAttempt mActiveLobbyCreateAttempt;

	private const int LOBBY_CREATE_TIMEOUT_SECONDS = 30;

	private bool mHasPublishedPingLocation;

	private float mNextPingLocationPublishTime;

	private CSteamID mPendingLobbyDataRequest = CSteamID.Nil;

	private LobbyExistenceState mLobbyExistenceState;

	private ELobbyState mLobbyState = ELobbyState.NoCreate;

	private bool mLobbyJoinedForInvite;

	private readonly List<LobbyJoinAttempt> mLobbyJoinAttempts = new List<LobbyJoinAttempt>();

	private LobbyJoinAttempt mActiveLobbyJoinAttempt;

	private ulong mInviteLobbyId;

	private string mInviteSecret = string.Empty;

	private bool mInviteIsPrivate;

	private readonly SteamInviteAttemptLimiter mInviteAttempts = new SteamInviteAttemptLimiter();

	public CSteamID LobbyID { get; set; } = CSteamID.Nil;

	public ELobbyState LobbyState => mLobbyState;

	public bool IsPrivateSteamRoom
	{
		get
		{
			if (mInviteLobbyId == LobbyID.m_SteamID)
			{
				return mInviteIsPrivate;
			}
			return false;
		}
	}

	public string PendingInviteSecret
	{
		get
		{
			if (mInviteLobbyId != LobbyID.m_SteamID)
			{
				return string.Empty;
			}
			return mInviteSecret;
		}
	}

	public bool UpdateCurrentRoomSettings(string roomName, int playerLimit, bool isPrivate)
	{
		if (GameRoot.Inst.NetworkType != ENetworkType.Steam || !SteamManager.Initialized || !MonoSingletonT<NetManager>.Instance.IsHost() || !LobbyID.IsValid() || SteamMatchmaking.GetLobbyOwner(LobbyID) != SteamUser.GetSteamID())
		{
			return false;
		}
		string preparedSecret = ((!isPrivate) ? string.Empty : (IsPrivateSteamRoom ? mInviteSecret : SteamRoomInvite.CreateSecret()));
		string lobbyData = SteamMatchmaking.GetLobbyData(LobbyID, "roomName");
		string lobbyData2 = SteamMatchmaking.GetLobbyData(LobbyID, "roomIsPrivate");
		string lobbyData3 = SteamMatchmaking.GetLobbyData(LobbyID, "roomMaxPlayers");
		int lobbyMemberLimit = SteamMatchmaking.GetLobbyMemberLimit(LobbyID);
		bool num = SteamMatchmaking.SetLobbyData(LobbyID, "roomName", roomName);
		bool flag = SteamMatchmaking.SetLobbyData(LobbyID, "roomIsPrivate", isPrivate ? "1" : "0");
		bool flag2 = SteamMatchmaking.SetLobbyData(LobbyID, "roomMaxPlayers", playerLimit.ToString());
		bool flag3 = SteamMatchmaking.SetLobbyMemberLimit(LobbyID, Math.Max(playerLimit, SteamMatchmaking.GetNumLobbyMembers(LobbyID)));
		if (num & flag & flag2 & flag3)
		{
			CommitHostInvite(isPrivate, preparedSecret);
			SyncAuthenticatedInvites();
			RefreshLobbyRichPresence();
			return true;
		}
		SteamMatchmaking.SetLobbyData(LobbyID, "roomName", lobbyData);
		SteamMatchmaking.SetLobbyData(LobbyID, "roomIsPrivate", lobbyData2);
		SteamMatchmaking.SetLobbyData(LobbyID, "roomMaxPlayers", lobbyData3);
		SteamMatchmaking.SetLobbyMemberLimit(LobbyID, lobbyMemberLimit);
		DebugUtil.LogE("[RoomSettings] Steam Lobby 属性更新失败，已尝试恢复原设置。");
		return false;
	}

	protected override void OnInit()
	{
		base.OnInit();
		if (!SteamManager.Initialized)
		{
			DebugUtil.LogE("[SteamLobbyManager][OnInit] SteamManager 未初始化");
			return;
		}
		DebugUtil.LogI("[SteamLobbyManager][OnInit] Success");
		SteamNetworkingUtils.InitRelayNetworkAccess();
		mJoinRequest = Callback<GameLobbyJoinRequested_t>.Create(OnGameLobbyJoinRequested);
		mLobbyDataUpdate = Callback<LobbyDataUpdate_t>.Create(OnLobbyDataUpdate);
	}

	protected override void OnUpdate(float deltaTime)
	{
		if (!mHasPublishedPingLocation && !(Time.unscaledTime < mNextPingLocationPublishTime) && mLobbyState == ELobbyState.Created && LobbyID.IsValid() && SteamManager.Initialized && MonoSingletonT<NetManager>.IsSingletonActive() && MonoSingletonT<NetManager>.Instance.IsHost())
		{
			mNextPingLocationPublishTime = Time.unscaledTime + 1f;
			TryPublishPingLocation();
		}
	}

	public bool TryCreateLobby()
	{
		return BeginLobbyCreation() != null;
	}

	public async UniTask<bool> TryCreateLobbyAsync()
	{
		if (!SteamManager.Initialized || mLobbyState != ELobbyState.NoCreate)
		{
			return false;
		}
		UniTaskCompletionSource<bool> uniTaskCompletionSource = new UniTaskCompletionSource<bool>();
		LobbyCreateAttempt attempt = BeginLobbyCreation(uniTaskCompletionSource);
		if (attempt == null)
		{
			return false;
		}
		try
		{
			return await uniTaskCompletionSource.Task.Timeout(TimeSpan.FromSeconds(30.0), DelayType.Realtime);
		}
		catch (TimeoutException)
		{
			if (!IsCurrentLobbyCreation(attempt))
			{
				CancelLobbyCreation(attempt);
				throw new OperationCanceledException();
			}
			LogLobbyCreationDiagnostics("Timeout", attempt);
			if (MonoSingletonT<NetManager>.IsSingletonActive())
			{
				MonoSingletonT<NetManager>.Instance.SetNetworkHostTimeout();
			}
			CancelLobbyCreation(attempt);
			MonoSingletonT<NetManager>.Instance.ShowLobbyErrorTip(string.Format(SingletonT<LocalizationMgr>.Instance.GetText("RoomError_CreateFailed"), "TimeOut"));
			DebugUtil.LogE("[SteamLobbyManager]创建 Lobby 超时");
			return false;
		}
	}

	public void CancelPendingCreation()
	{
		if (mActiveLobbyCreateAttempt != null)
		{
			CancelLobbyCreation(mActiveLobbyCreateAttempt);
		}
	}

	private void CancelLobbyCreation(LobbyCreateAttempt attempt)
	{
		attempt.Abandoned = true;
		if (mActiveLobbyCreateAttempt == attempt)
		{
			mActiveLobbyCreateAttempt = null;
			if (mLobbyState == ELobbyState.Creating)
			{
				mLobbyState = ELobbyState.NoCreate;
			}
		}
		attempt.Completion?.TrySetCanceled();
	}

	private bool IsCurrentLobbyCreation(LobbyCreateAttempt attempt)
	{
		if (!attempt.Abandoned && mActiveLobbyCreateAttempt == attempt && GameRoot.Inst.NetworkType == ENetworkType.Steam && !NetworkClient.active)
		{
			return !NetworkServer.active;
		}
		return false;
	}

	private void LeaveAbandonedCreatedLobby(CSteamID lobbyId)
	{
		if (SteamManager.Initialized && lobbyId.IsValid() && !(lobbyId == LobbyID) && (mActiveLobbyJoinAttempt == null || mActiveLobbyJoinAttempt.Abandoned || !(mActiveLobbyJoinAttempt.LobbyId == lobbyId)))
		{
			SteamMatchmaking.LeaveLobby(lobbyId);
		}
	}

	private LobbyCreateAttempt BeginLobbyCreation(UniTaskCompletionSource<bool> completion = null)
	{
		if (DebugUtil.IsLogEnabled)
		{
			DebugUtil.LogI($"[SteamLobbyManager][TryCreateLobby] SteamManager.Initialized:{SteamManager.Initialized},mLobbyState：{mLobbyState}");
		}
		if (GameRoot.Inst.NetworkType != ENetworkType.Steam || !SteamManager.Initialized || mLobbyState != ELobbyState.NoCreate)
		{
			return null;
		}
		SteamAPICall_t steamAPICall_t = SteamMatchmaking.CreateLobby(ELobbyType.k_ELobbyTypePublic, 16);
		if (steamAPICall_t == SteamAPICall_t.Invalid)
		{
			LogLobbyCreationDiagnostics("InvalidRequest", null);
			return null;
		}
		LobbyCreateAttempt attempt = new LobbyCreateAttempt
		{
			Request = steamAPICall_t,
			SubmittedAt = Time.realtimeSinceStartup,
			CallbackPumpCountAtSubmit = SteamManager.CallbackPumpCount,
			Completion = completion,
			IsPrivate = MonoSingletonT<NetManager>.Instance.IsPrivateRoom
		};
		attempt.Result = CallResult<LobbyCreated_t>.Create((LobbyCreated_t result, bool ioFailure) =>
		{
			OnLobbyCreated(attempt, result, ioFailure);
		});
		attempt.Result.Set(steamAPICall_t);
		mLobbyCreateAttempts.Add(attempt);
		mActiveLobbyCreateAttempt = attempt;
		mLobbyState = ELobbyState.Creating;
		if (DebugUtil.IsLogEnabled)
		{
			DebugUtil.LogI($"[SteamLobbyManager][TryCreateLobby] attempt.Result：{attempt.Result},mLobbyState：{mLobbyState}");
		}
		LogLobbyCreationDiagnostics("Submitted", attempt);
		return attempt;
	}

	private void LogLobbyCreationDiagnostics(string stage, LobbyCreateAttempt attempt)
	{
		if (!DebugUtil.IsLogEnabled)
		{
			return;
		}
		try
		{
			bool initialized = SteamManager.Initialized;
			string text = "NotSubmitted";
			if (attempt != null)
			{
				if (attempt.CallbackReceived)
				{
					text = "CallbackReceived";
				}
				else if (initialized)
				{
					bool flag = SteamUtils.IsAPICallCompleted(attempt.Request, out var pbFailed);
					text = $"Completed={flag}, Failed={pbFailed}";
					if (pbFailed)
					{
						text += $", FailureReason={SteamUtils.GetAPICallFailureReason(attempt.Request)}";
					}
				}
				else
				{
					text = "SteamNotInitialized";
				}
			}
			float num = ((attempt != null) ? (Time.realtimeSinceStartup - attempt.SubmittedAt) : 0f);
			DebugUtil.LogI($"[SteamLobbyManager][CreateLobbyDiagnostics][{stage}] Utc={DateTime.UtcNow:O}, " + $"Request={attempt?.Request.m_SteamAPICall ?? 0}, ElapsedSeconds={num:F2}, " + $"Initialized={initialized}, SteamRunning={SteamAPI.IsSteamRunning()}, " + $"AppId={(initialized ? SteamUtils.GetAppID().m_AppId : 0u)}, " + $"LoggedOn={initialized && SteamUser.BLoggedOn()}, State={mLobbyState}, " + $"Abandoned={attempt?.Abandoned ?? false}, RequestStatus=({text}), " + $"PumpActive={SteamManager.CallbackPumpActive}, PumpAgeSeconds={SteamManager.CallbackPumpAgeSeconds:F2}, " + $"PumpCount={SteamManager.CallbackPumpCount}, " + $"PumpCountAtSubmit={attempt?.CallbackPumpCountAtSubmit ?? 0}, " + $"Frame={Time.frameCount}, TimeScale={Time.timeScale}");
		}
		catch (Exception arg)
		{
			Debug.LogWarning($"[SteamLobbyManager][CreateLobbyDiagnostics][{stage}] 诊断失败: {arg}");
		}
	}

	public async UniTask<List<LobbyRoom>> FetchPublicLobbyRoomsAsync(CancellationToken cancellationToken, bool readyOnly = false, string preferredRegion = null)
	{
		double deadline = Time.realtimeSinceStartupAsDouble + 10.0;
		while (mLobbyListQueryActive)
		{
			if (Time.realtimeSinceStartupAsDouble >= deadline)
			{
				throw new TimeoutException("Steam 房间列表查询排队超时");
			}
			await UniTask.Yield(cancellationToken);
		}
		cancellationToken.ThrowIfCancellationRequested();
		if (!SteamManager.Initialized)
		{
			return new List<LobbyRoom>();
		}
		mLobbyListQueryActive = true;
		try
		{
			return await CollectRegionalLobbyRoomsAsync(preferredRegion, readyOnly, (string country, bool exclude) => FetchLobbyListBatchAsync(country, exclude, readyOnly, deadline, cancellationToken), cancellationToken);
		}
		finally
		{
			mLobbyListQueryActive = false;
		}
	}

	private async UniTask<List<LobbyRoom>> FetchLobbyListBatchAsync(string country, bool exclude, bool readyOnly, double deadline, CancellationToken cancellationToken)
	{
		cancellationToken.ThrowIfCancellationRequested();
		double num = deadline - Time.realtimeSinceStartupAsDouble;
		if (num <= 0.0)
		{
			throw new TimeoutException("Steam 房间列表查询超时");
		}
		if (!SteamManager.Initialized)
		{
			throw new InvalidOperationException("Steam 已停止，无法继续查询房间列表");
		}
		UniTaskCompletionSource<List<LobbyRoom>> completion = new UniTaskCompletionSource<List<LobbyRoom>>();
		using CallResult<LobbyMatchList_t> callback = CallResult<LobbyMatchList_t>.Create((LobbyMatchList_t result2, bool failed) =>
		{
			OnLobbyMatchList(completion, result2, failed);
		});
		mLobbyListCompletion = completion;
		try
		{
			SteamMatchmaking.AddRequestLobbyListStringFilter("roomIsPrivate", "1", ELobbyComparison.k_ELobbyComparisonNotEqual);
			if (readyOnly)
			{
				SteamMatchmaking.AddRequestLobbyListStringFilter("roomStatus", "Ready", ELobbyComparison.k_ELobbyComparisonEqual);
			}
			if (country != null)
			{
				SteamMatchmaking.AddRequestLobbyListStringFilter("hostCountry", country, exclude ? ELobbyComparison.k_ELobbyComparisonNotEqual : ELobbyComparison.k_ELobbyComparisonEqual);
			}
			SteamMatchmaking.AddRequestLobbyListDistanceFilter(ELobbyDistanceFilter.k_ELobbyDistanceFilterWorldwide);
			SteamMatchmaking.AddRequestLobbyListResultCountFilter(50);
			SteamAPICall_t steamAPICall_t = SteamMatchmaking.RequestLobbyList();
			if (steamAPICall_t == SteamAPICall_t.Invalid)
			{
				throw new InvalidOperationException("Steam 房间列表请求未成功提交");
			}
			callback.Set(steamAPICall_t);
			List<LobbyRoom> result = await completion.Task.AttachExternalCancellation(cancellationToken).Timeout(TimeSpan.FromSeconds(num), DelayType.Realtime);
			cancellationToken.ThrowIfCancellationRequested();
			if (Time.realtimeSinceStartupAsDouble >= deadline)
			{
				throw new TimeoutException("Steam 房间列表查询超时");
			}
			return result;
		}
		finally
		{
			if (mLobbyListCompletion == completion)
			{
				mLobbyListCompletion = null;
			}
			completion.TrySetCanceled();
		}
	}

	internal static async UniTask<List<LobbyRoom>> CollectRegionalLobbyRoomsAsync(string preferredRegion, bool readyOnly, Func<string, bool, UniTask<List<LobbyRoom>>> query, CancellationToken cancellationToken)
	{
		string region = UOSRoomUtility.NormalizeCountryCode(preferredRegion);
		if (string.IsNullOrEmpty(region))
		{
			region = "US";
		}
		List<LobbyRoom> candidates = new List<LobbyRoom>(150);
		Dictionary<string, int> indices = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
		cancellationToken.ThrowIfCancellationRequested();
		List<LobbyRoom> candidates2 = candidates;
		Dictionary<string, int> indices2 = indices;
		AddLobbyListCandidates(candidates2, indices2, await query(region, arg2: false), readyOnly);
		cancellationToken.ThrowIfCancellationRequested();
		if (CountLobbyListRegion(candidates, region) == 0 && region != "US")
		{
			region = "US";
			candidates2 = candidates;
			indices2 = indices;
			AddLobbyListCandidates(candidates2, indices2, await query(region, arg2: false), readyOnly);
			cancellationToken.ThrowIfCancellationRequested();
		}
		candidates2 = candidates;
		indices2 = indices;
		AddLobbyListCandidates(candidates2, indices2, await query(region, arg2: true), readyOnly);
		cancellationToken.ThrowIfCancellationRequested();
		int num = candidates.Count - CountLobbyListRegion(candidates, region);
		if (candidates.Count < 50 || num < 17)
		{
			candidates2 = null;
			bool receivedSupplement = false;
			try
			{
				candidates2 = await query(null, arg2: false);
				receivedSupplement = true;
			}
			catch (OperationCanceledException)
			{
				throw;
			}
			catch (Exception ex2)
			{
				cancellationToken.ThrowIfCancellationRequested();
				if (candidates.Count == 0)
				{
					throw;
				}
				Debug.LogWarning("[Steam]全球兼容补查失败，保留已取得的房间：" + ex2.Message);
			}
			cancellationToken.ThrowIfCancellationRequested();
			if (receivedSupplement)
			{
				AddLobbyListCandidates(candidates, indices, candidates2, readyOnly);
			}
		}
		int num2 = CountLobbyListRegion(candidates, region);
		int val = candidates.Count - num2;
		int num3 = Math.Min(num2, 33);
		int num4 = Math.Min(val, 17);
		num3 += Math.Min(num2 - num3, 50 - num3 - num4);
		num4 = Math.Min(val, 50 - num3);
		List<LobbyRoom> list = new List<LobbyRoom>(num3 + num4);
		for (int i = 0; i < 2; i++)
		{
			int num5 = ((i == 0) ? num3 : num4);
			for (int j = 0; j < candidates.Count; j++)
			{
				if (num5 <= 0)
				{
					break;
				}
				if (string.Equals(UOSRoomUtility.GetSteamCountryCode(candidates[j]), region, StringComparison.OrdinalIgnoreCase) == (i == 0))
				{
					list.Add(candidates[j]);
					num5--;
				}
			}
		}
		return list;
	}

	private static void AddLobbyListCandidates(List<LobbyRoom> candidates, Dictionary<string, int> indices, List<LobbyRoom> batch, bool readyOnly)
	{
		if (batch == null || batch.Count > 50)
		{
			throw new InvalidOperationException("Steam 房间列表返回无效候选");
		}
		bool flag = false;
		foreach (LobbyRoom item in batch)
		{
			if (item != null && !string.IsNullOrEmpty(item.RoomUuid))
			{
				bool flag2 = UOSRoomUtility.IsActivePublicRoom(item) && UOSRoomUtility.IsSteamRoom(item) && !UOSRoomUtility.IsFull(item) && (!readyOnly || item.Status == LobbyRoomStatus.Ready);
				if (indices.TryGetValue(item.RoomUuid, out var value))
				{
					candidates[value] = (flag2 ? item : null);
					flag |= !flag2;
				}
				else if (flag2)
				{
					indices.Add(item.RoomUuid, candidates.Count);
					candidates.Add(item);
				}
			}
		}
		if (!flag)
		{
			return;
		}
		int num = 0;
		indices.Clear();
		for (int i = 0; i < candidates.Count; i++)
		{
			LobbyRoom lobbyRoom = candidates[i];
			if (lobbyRoom != null)
			{
				indices.Add(lobbyRoom.RoomUuid, num);
				candidates[num++] = lobbyRoom;
			}
		}
		candidates.RemoveRange(num, candidates.Count - num);
	}

	private static int CountLobbyListRegion(List<LobbyRoom> candidates, string region)
	{
		int num = 0;
		foreach (LobbyRoom candidate in candidates)
		{
			if (string.Equals(UOSRoomUtility.GetSteamCountryCode(candidate), region, StringComparison.OrdinalIgnoreCase))
			{
				num++;
			}
		}
		return num;
	}

	public async UniTask<LobbyRoom> FetchPublicLobbyRoomAsync(string lobbyId, CancellationToken cancellationToken)
	{
		return (await FetchPublicLobbyRoomForJoinAsync(lobbyId, cancellationToken)).Item1;
	}

	internal async UniTask<(LobbyRoom room, JoinFailureDetail failure)> FetchPublicLobbyRoomForJoinAsync(string lobbyId, CancellationToken cancellationToken)
	{
		cancellationToken.ThrowIfCancellationRequested();
		if (!SteamManager.Initialized)
		{
			return (null, JoinFailureDetail.AuthFailed);
		}
		if (!ulong.TryParse(lobbyId, out var parsedLobbyId))
		{
			return (null, JoinFailureDetail.ClientStateFailed);
		}
		CSteamID targetLobbyId = new CSteamID(parsedLobbyId);
		if (!targetLobbyId.IsValid())
		{
			return (null, JoinFailureDetail.ClientStateFailed);
		}
		UniTaskCompletionSource<bool> completion = new UniTaskCompletionSource<bool>();
		using (Callback<LobbyDataUpdate_t>.Create((LobbyDataUpdate_t data) =>
		{
			if (data.m_ulSteamIDLobby == parsedLobbyId && (data.m_bSuccess != 1 || data.m_ulSteamIDMember == parsedLobbyId))
			{
				completion.TrySetResult(data.m_bSuccess == 1);
			}
		}))
		{
			try
			{
				if (!SteamMatchmaking.RequestLobbyData(targetLobbyId))
				{
					throw new InvalidOperationException("Steam 大厅数据请求未成功提交");
				}
				bool num = await completion.Task.AttachExternalCancellation(cancellationToken).Timeout(TimeSpan.FromSeconds(10.0), DelayType.Realtime);
				cancellationToken.ThrowIfCancellationRequested();
				if (!num)
				{
					return (null, JoinFailureDetail.ServiceError);
				}
				if (!SteamManager.Initialized)
				{
					return (null, JoinFailureDetail.AuthFailed);
				}
				bool hasLocalPingLocation = SteamNetworkingUtils.GetLocalPingLocation(out var _) >= 0f;
				LobbyRoom item = ReadPublicLobbyRoom(targetLobbyId, hasLocalPingLocation, out var failure);
				return (item, failure);
			}
			finally
			{
				completion.TrySetCanceled();
			}
		}
	}

	private void OnLobbyMatchList(UniTaskCompletionSource<List<LobbyRoom>> completion, LobbyMatchList_t result, bool ioFailure)
	{
		if (DebugUtil.IsLogEnabled)
		{
			DebugUtil.LogI($"开始收到steam 房间列表消息，result：{result}，ioFailure：{ioFailure}，SteamManager.Initialized：{SteamManager.Initialized}");
		}
		if (mLobbyListCompletion != completion)
		{
			return;
		}
		List<LobbyRoom> list = new List<LobbyRoom>();
		if (ioFailure || !SteamManager.Initialized || result.m_nLobbiesMatching > 50)
		{
			completion.TrySetException(new InvalidOperationException("Steam 房间列表查询网络失败"));
			return;
		}
		try
		{
			bool hasLocalPingLocation = SteamNetworkingUtils.GetLocalPingLocation(out var _) >= 0f;
			for (int i = 0; i < result.m_nLobbiesMatching; i++)
			{
				LobbyRoom lobbyRoom = ReadPublicLobbyRoom(SteamMatchmaking.GetLobbyByIndex(i), hasLocalPingLocation, out var _);
				if (lobbyRoom != null)
				{
					list.Add(lobbyRoom);
				}
			}
		}
		catch (Exception exception)
		{
			completion.TrySetException(exception);
			return;
		}
		completion.TrySetResult(list);
	}

	private static LobbyRoom ReadPublicLobbyRoom(CSteamID lobbyId, bool hasLocalPingLocation, out JoinFailureDetail failure)
	{
		failure = JoinFailureDetail.ClientStateFailed;
		if (!lobbyId.IsValid())
		{
			return null;
		}
		if (SteamMatchmaking.GetLobbyData(lobbyId, "roomIsPrivate") == "1")
		{
			failure = JoinFailureDetail.RoomUnavailable;
			return null;
		}
		string lobbyData = SteamMatchmaking.GetLobbyData(lobbyId, "Steam_Lobby_Data_Key_JoinCode");
		if (string.IsNullOrWhiteSpace(lobbyData) || !lobbyData.StartsWith("ST_", StringComparison.OrdinalIgnoreCase))
		{
			failure = JoinFailureDetail.InvalidCode;
			return null;
		}
		failure = JoinFailureDetail.Unknown;
		string lobbyData2 = SteamMatchmaking.GetLobbyData(lobbyId, "roomName");
		string lobbyData3 = SteamMatchmaking.GetLobbyData(lobbyId, "roomStatus");
		string lobbyData4 = SteamMatchmaking.GetLobbyData(lobbyId, "roomMaxPlayers");
		int num = EstimateLobbyPingMs(lobbyId, hasLocalPingLocation);
		LobbyRoomStatus status = (string.Equals(lobbyData3, "Running", StringComparison.OrdinalIgnoreCase) ? LobbyRoomStatus.Running : LobbyRoomStatus.Ready);
		uint maxPlayers = (uint.TryParse(lobbyData4, out var result) ? result : ((uint)Math.Max(0, SteamMatchmaking.GetLobbyMemberLimit(lobbyId))));
		string lobbyData5 = SteamMatchmaking.GetLobbyData(lobbyId, "hostSteamId");
		string value = UOSRoomUtility.NormalizeCountryCode(SteamMatchmaking.GetLobbyData(lobbyId, "hostCountry"));
		Dictionary<string, string> dictionary = new Dictionary<string, string>
		{
			["roomName"] = lobbyData2,
			["hostSteamId"] = lobbyData5,
			["hostCountry"] = value
		};
		if (num >= 0)
		{
			dictionary["steamPingMs"] = num.ToString(CultureInfo.InvariantCulture);
		}
		return new LobbyRoom
		{
			RoomUuid = lobbyId.m_SteamID.ToString(),
			OwnerId = lobbyData5,
			Status = status,
			Name = lobbyData2,
			JoinCode = "ST_" + lobbyId.m_SteamID,
			MaxPlayers = maxPlayers,
			Visibility = LobbyRoomVisibility.Public,
			PlayerCount = (uint)Math.Max(0, SteamMatchmaking.GetNumLobbyMembers(lobbyId)),
			CustomProperties = dictionary
		};
	}

	public bool JoinLobbyByCode(string lobbyCode)
	{
		return JoinLobbyByCode(lobbyCode, NetManager.UsesSimplifiedChinese);
	}

	internal bool JoinLobbyByCode(string lobbyCode, bool simplifiedChinese)
	{
		if (!SteamManager.Initialized)
		{
			NetManager.RecordNetworkJoinPrecheck(ENetworkType.Steam, SteamNetworkStat.JoinOtherFailed, JoinFailureDetail.AuthFailed, simplifiedChinese);
			DebugUtil.LogE("[SteamLobbyManager][JoinLobbyByCode] SteamManager 未初始化");
			return false;
		}
		if (string.IsNullOrWhiteSpace(lobbyCode))
		{
			NetManager.RecordNetworkJoinPrecheck(ENetworkType.Steam, SteamNetworkStat.JoinRejected, JoinFailureDetail.InvalidCode, simplifiedChinese);
			DebugUtil.LogE("[SteamLobbyManager][JoinLobbyByCode] lobbyCode 为空");
			return false;
		}
		if (!SteamRoomInvite.TryParse(lobbyCode, out var lobbyId, out var secret) || !new CSteamID(lobbyId).IsLobby())
		{
			NetManager.RecordNetworkJoinPrecheck(ENetworkType.Steam, SteamNetworkStat.JoinRejected, JoinFailureDetail.InvalidCode, simplifiedChinese);
			DebugUtil.LogE("[SteamLobbyManager][JoinLobbyByCode] 邀请码格式非法");
			return false;
		}
		if (MonoSingletonT<NetManager>.Instance.IsHost() || NetworkClient.active || NetworkServer.active)
		{
			DebugUtil.LogE("[SteamLobbyManager][JoinLobbyByCode] 已有活动会话，忽略新的大厅加入");
			return false;
		}
		MonoSingletonT<NetManager>.Instance.BeginSteamLobbyJoin(simplifiedChinese);
		LobbyID = new CSteamID(lobbyId);
		mInviteLobbyId = lobbyId;
		mInviteSecret = secret;
		mInviteIsPrivate = secret.Length != 0;
		ResetLobbyExistenceCheck();
		bool num = BeginLobbyJoin(LobbyID, suppressConnect: false);
		if (!num)
		{
			MonoSingletonT<NetManager>.Instance.RecordNetworkJoinResult(SteamNetworkStat.JoinOtherFailed, JoinFailureDetail.ClientStateFailed);
		}
		return num;
	}

	private bool BeginLobbyJoin(CSteamID lobbyId, bool suppressConnect)
	{
		if (mActiveLobbyJoinAttempt != null)
		{
			if (mActiveLobbyJoinAttempt.LobbyId == lobbyId && mActiveLobbyJoinAttempt.SuppressConnect == suppressConnect && mActiveLobbyJoinAttempt.JoinVersion == MonoSingletonT<NetManager>.Instance.ClientJoinVersion)
			{
				return true;
			}
			mActiveLobbyJoinAttempt.Abandoned = true;
			mActiveLobbyJoinAttempt = null;
		}
		SteamAPICall_t steamAPICall_t = SteamMatchmaking.JoinLobby(lobbyId);
		if (steamAPICall_t == SteamAPICall_t.Invalid)
		{
			return false;
		}
		LobbyJoinAttempt attempt = new LobbyJoinAttempt
		{
			LobbyId = lobbyId,
			SuppressConnect = suppressConnect,
			ValidateRoom = !suppressConnect,
			JoinVersion = MonoSingletonT<NetManager>.Instance.ClientJoinVersion
		};
		attempt.Result = CallResult<LobbyEnter_t>.Create((LobbyEnter_t result, bool ioFailure) =>
		{
			OnLobbyJoinResult(attempt, result, ioFailure);
		});
		mLobbyJoinAttempts.Add(attempt);
		mActiveLobbyJoinAttempt = attempt;
		attempt.Result.Set(steamAPICall_t);
		return true;
	}

	public void CancelPendingJoin()
	{
		if (mActiveLobbyJoinAttempt != null)
		{
			mActiveLobbyJoinAttempt.Abandoned = true;
			mActiveLobbyJoinAttempt = null;
		}
		if (LobbyID.IsValid() && !MonoSingletonT<NetManager>.Instance.IsHost())
		{
			LeaveLobby(LobbyID, resetState: true);
		}
	}

	public void LeaveLobby(CSteamID lobbyID, bool resetState = false)
	{
		if (resetState)
		{
			ClearInvite();
		}
		if (SteamManager.Initialized && !(lobbyID == CSteamID.Nil))
		{
			if (mActiveLobbyJoinAttempt != null && mActiveLobbyJoinAttempt.LobbyId == lobbyID)
			{
				mActiveLobbyJoinAttempt.Abandoned = true;
				mActiveLobbyJoinAttempt = null;
			}
			SteamMatchmaking.LeaveLobby(lobbyID);
			if (mPendingLobbyDataRequest == lobbyID)
			{
				ResetLobbyExistenceCheck();
			}
			if (resetState)
			{
				mLobbyState = ELobbyState.NoCreate;
				LobbyID = CSteamID.Nil;
				mLobbyJoinedForInvite = false;
				ClearLobbyRichPresence();
			}
		}
	}

	public void SetLobbyIdForInvite(CSteamID lobbyId)
	{
		if (GameRoot.Inst.NetworkType == ENetworkType.Steam && !MonoSingletonT<NetManager>.Instance.IsHost() && LobbyID != lobbyId)
		{
			if (LobbyID != CSteamID.Nil && mLobbyJoinedForInvite)
			{
				LeaveLobby(LobbyID);
			}
			LobbyID = lobbyId;
			mLobbyJoinedForInvite = false;
		}
	}

	public async UniTask<bool> EnsureLobbyReadyForInvite(int timeoutMs = 5000)
	{
		if (GameRoot.Inst.NetworkType != ENetworkType.Steam || !SteamManager.Initialized || !LobbyID.IsValid())
		{
			return false;
		}
		if (MonoSingletonT<NetManager>.Instance.IsHost())
		{
			if (mLobbyState != ELobbyState.Created)
			{
				return false;
			}
			if (!PrepareHostLobbyForInvite())
			{
				return false;
			}
		}
		else
		{
			if (!mLobbyJoinedForInvite && !BeginLobbyJoin(LobbyID, suppressConnect: true))
			{
				return false;
			}
			int elapsed = 0;
			while (!mLobbyJoinedForInvite && elapsed < timeoutMs)
			{
				await UniTask.Delay(100);
				elapsed += 100;
			}
			if (!mLobbyJoinedForInvite)
			{
				if (DebugUtil.IsLogEnabled)
				{
					DebugUtil.LogW($"[SteamLobbyManager][EnsureLobbyReadyForInvite] client join lobby timeout, lobbyId:{LobbyID.m_SteamID}");
				}
				return false;
			}
		}
		for (int elapsed = 0; elapsed < 3; elapsed++)
		{
			RefreshLobbyRichPresence();
			await UniTask.Delay(200);
		}
		return true;
	}

	private bool PrepareHostLobbyForInvite()
	{
		if (GameRoot.Inst.NetworkType != ENetworkType.Steam)
		{
			return false;
		}
		CSteamID lobbyOwner = SteamMatchmaking.GetLobbyOwner(LobbyID);
		if (lobbyOwner != SteamUser.GetSteamID())
		{
			DebugUtil.LogE($"[SteamLobbyManager][PrepareHostLobbyForInvite] not lobby owner, lobbyId:{LobbyID.m_SteamID}, owner:{lobbyOwner.m_SteamID}");
			return false;
		}
		int numLobbyMembers = SteamMatchmaking.GetNumLobbyMembers(LobbyID);
		int lobbyMemberLimit = SteamMatchmaking.GetLobbyMemberLimit(LobbyID);
		if (numLobbyMembers >= lobbyMemberLimit)
		{
			DebugUtil.LogE($"[SteamLobbyManager][PrepareHostLobbyForInvite] lobby full {numLobbyMembers}/{lobbyMemberLimit}, lobbyId:{LobbyID.m_SteamID}");
			return false;
		}
		string text = "ST_" + LobbyID.m_SteamID;
		SteamMatchmaking.SetLobbyData(LobbyID, "Steam_Lobby_Data_Key_JoinCode", text);
		SteamMatchmaking.SetLobbyJoinable(LobbyID, bLobbyJoinable: true);
		if (DebugUtil.IsLogEnabled)
		{
			DebugUtil.LogI($"[SteamLobbyManager][PrepareHostLobbyForInvite] lobbyId:{LobbyID.m_SteamID}, members:{numLobbyMembers}/{lobbyMemberLimit}, joinCode:{text}");
		}
		return true;
	}

	public void RefreshLobbyRichPresence()
	{
		if (GameRoot.Inst.NetworkType != ENetworkType.Steam)
		{
			ClearLobbyRichPresence();
		}
		else
		{
			if (!SteamManager.Initialized || !LobbyID.IsValid())
			{
				return;
			}
			if (MonoSingletonT<NetManager>.Instance.IsHost())
			{
				if (mLobbyState != ELobbyState.Created)
				{
					return;
				}
				SteamMatchmaking.SetLobbyJoinable(LobbyID, bLobbyJoinable: true);
			}
			else if (!mLobbyJoinedForInvite)
			{
				return;
			}
			bool flag = SteamFriends.SetRichPresence("connect", IsPrivateSteamRoom ? null : ("+connect_lobby " + LobbyID.m_SteamID));
			bool flag2 = SteamFriends.SetRichPresence("status", "In Game");
			bool flag3 = SteamFriends.SetRichPresence("steam_player_group", LobbyID.m_SteamID.ToString());
			int numLobbyMembers = SteamMatchmaking.GetNumLobbyMembers(LobbyID);
			bool flag4 = SteamFriends.SetRichPresence("steam_player_group_size", numLobbyMembers.ToString());
			if (DebugUtil.IsLogEnabled)
			{
				DebugUtil.LogI($"[SteamLobbyManager][RefreshLobbyRichPresence] lobbyId:{LobbyID.m_SteamID}, connect:{flag}, status:{flag2}, group:{flag3}, groupSize:{flag4}, members:{numLobbyMembers}, isHost:{MonoSingletonT<NetManager>.Instance.IsHost()}");
			}
		}
	}

	private void ClearLobbyRichPresence()
	{
		if (SteamManager.Initialized)
		{
			SteamFriends.ClearRichPresence();
		}
	}

	public void JoinLobbyForInvite(CSteamID lobbyId)
	{
		if (GameRoot.Inst.NetworkType != ENetworkType.Steam || !SteamManager.Initialized || !lobbyId.IsValid() || MonoSingletonT<NetManager>.Instance.IsHost())
		{
			return;
		}
		if (LobbyID == lobbyId)
		{
			if (!mLobbyJoinedForInvite)
			{
				BeginLobbyJoin(lobbyId, suppressConnect: true);
				if (DebugUtil.IsLogEnabled)
				{
					DebugUtil.LogI($"[SteamLobbyManager][JoinLobbyForInvite] re-join pending lobbyId:{lobbyId.m_SteamID}");
				}
			}
			return;
		}
		if (LobbyID != CSteamID.Nil)
		{
			LeaveLobby(LobbyID);
		}
		LobbyID = lobbyId;
		mLobbyJoinedForInvite = false;
		BeginLobbyJoin(lobbyId, suppressConnect: true);
		if (DebugUtil.IsLogEnabled)
		{
			DebugUtil.LogI($"[SteamLobbyManager][JoinLobbyForInvite] lobbyId:{lobbyId.m_SteamID}");
		}
	}

	private void OnLobbyCreated(LobbyCreateAttempt attempt, LobbyCreated_t result, bool ioFailure)
	{
		if (attempt.CallbackReceived)
		{
			return;
		}
		attempt.CallbackReceived = true;
		if (DebugUtil.IsLogEnabled)
		{
			DebugUtil.LogI($"[SteamLobbyManager][OnLobbyCreated] Request={attempt.Request.m_SteamAPICall}, " + $"Result={result.m_eResult}, IOFailure={ioFailure}, LobbyId={result.m_ulSteamIDLobby}");
		}
		LogLobbyCreationDiagnostics("Callback", attempt);
		mLobbyCreateAttempts.Remove(attempt);
		attempt.Result.Dispose();
		if (DebugUtil.IsLogEnabled)
		{
			DebugUtil.LogI($"[SteamLobbyManager][OnLobbyCreated] result:{result.m_eResult}, ioFailure:{ioFailure}, GameRoot.Inst.NetworkType:{GameRoot.Inst.NetworkType}");
		}
		if (!IsCurrentLobbyCreation(attempt))
		{
			CancelLobbyCreation(attempt);
			if (!ioFailure && result.m_eResult == EResult.k_EResultOK)
			{
				LeaveAbandonedCreatedLobby(new CSteamID(result.m_ulSteamIDLobby));
			}
			return;
		}
		mActiveLobbyCreateAttempt = null;
		if (ioFailure || result.m_eResult != EResult.k_EResultOK)
		{
			if (!ioFailure && result.m_eResult == EResult.k_EResultTimeout && MonoSingletonT<NetManager>.IsSingletonActive())
			{
				MonoSingletonT<NetManager>.Instance.SetNetworkHostTimeout();
			}
			mLobbyState = ELobbyState.NoCreate;
			DebugUtil.LogE($"[SteamLobbyManager][OnLobbyCreated] fail,result.m_eResult：{result.m_eResult}, ioFailure:{ioFailure}");
			attempt.Completion?.TrySetResult(result: false);
			return;
		}
		LobbyID = new CSteamID(result.m_ulSteamIDLobby);
		ClearInvite();
		CommitHostInvite(attempt.IsPrivate, attempt.IsPrivate ? SteamRoomInvite.CreateSecret() : string.Empty);
		mHasPublishedPingLocation = false;
		mNextPingLocationPublishTime = 0f;
		if (DebugUtil.IsLogEnabled)
		{
			DebugUtil.LogI($"[SteamLobbyManager][OnLobbyCreated] LobbyID assigned:{LobbyID.m_SteamID}, IsValid:{LobbyID.IsValid()}");
		}
		if (!SteamMatchmaking.SetLobbyData(LobbyID, "roomIsPrivate", attempt.IsPrivate ? "1" : "0"))
		{
			DebugUtil.LogE("[SteamLobbyManager]发布房间列表可见性失败");
			LeaveLobby(LobbyID, resetState: true);
			mLobbyState = ELobbyState.NoCreate;
			attempt.Completion?.TrySetResult(result: false);
			return;
		}
		SteamMatchmaking.SetLobbyJoinable(LobbyID, bLobbyJoinable: true);
		SteamMatchmaking.SetLobbyData(LobbyID, "Steam_Lobby_Data_Key_JoinCode", "ST_" + LobbyID.m_SteamID);
		SteamMatchmaking.SetLobbyData(LobbyID, "roomName", MonoSingletonT<NetManager>.Instance.RoomName ?? string.Empty);
		SteamMatchmaking.SetLobbyData(LobbyID, "roomStatus", "Ready");
		int num = ((NetRuntime.IsServer && MonoSingletonT<RoomManager>.Instance.CurrentRoom != null) ? MonoSingletonT<RoomManager>.Instance.CurrentRoom.PlayerLimit : 8);
		SteamMatchmaking.SetLobbyData(LobbyID, "roomMaxPlayers", num.ToString());
		SteamMatchmaking.SetLobbyData(LobbyID, "hostSteamId", SteamUser.GetSteamID().m_SteamID.ToString());
		SteamMatchmaking.SetLobbyData(LobbyID, "hostCountry", UOSRoomUtility.NormalizeCountryCode(SteamUtils.GetIPCountry()));
		mLobbyState = ELobbyState.Created;
		TryPublishPingLocation();
		RefreshLobbyRichPresence();
		if (GameRoot.Inst.NetworkType == ENetworkType.Steam && !MonoSingletonT<NetManager>.Instance.StartSteamHost())
		{
			LeaveLobby(LobbyID, resetState: true);
			mLobbyState = ELobbyState.NoCreate;
			attempt.Completion?.TrySetResult(result: false);
		}
		else
		{
			SyncSteamLobbyCodeToClients();
			attempt.Completion?.TrySetResult(result: true);
		}
	}

	private bool TryPublishPingLocation()
	{
		if (!SteamManager.Initialized || !LobbyID.IsValid())
		{
			return false;
		}
		if (SteamNetworkingUtils.GetLocalPingLocation(out var result) < 0f)
		{
			return false;
		}
		SteamNetworkingUtils.ConvertPingLocationToString(ref result, out var pszBuf, 1024);
		if (string.IsNullOrWhiteSpace(pszBuf))
		{
			return false;
		}
		mHasPublishedPingLocation = SteamMatchmaking.SetLobbyData(LobbyID, "steamPingLocation", pszBuf);
		return mHasPublishedPingLocation;
	}

	private static int EstimateLobbyPingMs(CSteamID lobbyId, bool hasLocalPingLocation)
	{
		if (!hasLocalPingLocation)
		{
			return -1;
		}
		string lobbyData = SteamMatchmaking.GetLobbyData(lobbyId, "steamPingLocation");
		if (string.IsNullOrWhiteSpace(lobbyData) || !SteamNetworkingUtils.ParsePingLocationString(lobbyData, out var remoteLocation))
		{
			return -1;
		}
		int num = SteamNetworkingUtils.EstimatePingTimeFromLocalHost(ref remoteLocation);
		if (num < 0)
		{
			return -1;
		}
		return num;
	}

	public void SetLobbyRoomStarted(bool started)
	{
		if (SteamManager.Initialized && LobbyID.IsValid() && mLobbyState == ELobbyState.Created)
		{
			SteamMatchmaking.SetLobbyData(LobbyID, "roomStatus", started ? "Running" : "Ready");
		}
	}

	public void SyncSteamLobbyCodeToClients()
	{
		if (GameRoot.Inst.NetworkType != ENetworkType.Steam || !NetworkServer.active || mLobbyState != ELobbyState.Created || !LobbyID.IsValid())
		{
			return;
		}
		if (MonoSingletonT<RoomManager>.Instance == null || MonoSingletonT<RoomManager>.Instance.CurrentRoom == null)
		{
			if (DebugUtil.IsLogEnabled)
			{
				DebugUtil.LogW($"[SteamLobbyManager][SyncSteamLobbyCodeToClients] room not ready, lobbyId:{LobbyID.m_SteamID}");
			}
			return;
		}
		MonoSingletonT<RoomManager>.Instance.BroadcastToAllExceptHost(new SyncSteamLobbyCode_S2C
		{
			LobbyCode = LobbyID.m_SteamID
		});
		SyncAuthenticatedInvites();
		if (DebugUtil.IsLogEnabled)
		{
			DebugUtil.LogI($"[SteamLobbyManager][SyncSteamLobbyCodeToClients] LobbyCode:{LobbyID.m_SteamID}");
		}
	}

	private void OnGameLobbyJoinRequested(GameLobbyJoinRequested_t request)
	{
		if (MonoSingletonT<NetManager>.Instance.IsHost() || NetworkClient.active || NetworkServer.active)
		{
			DebugUtil.LogE("[SteamLobbyManager][OnGameLobbyJoinRequested] 已有活动会话，忽略大厅邀请");
			return;
		}
		if (DebugUtil.IsLogEnabled)
		{
			DebugUtil.LogI($"[SteamLobbyManager][OnGameLobbyJoinRequested] request.m_steamIDLobby:{request.m_steamIDLobby}");
		}
		GameRoot.Inst.GameMode = EGameMode.Invite;
		if (!JoinLobbyByCode(request.m_steamIDLobby.m_SteamID.ToString()))
		{
			RejectLobbyJoin(string.Format(SingletonT<LocalizationMgr>.Instance.GetText("RoomError_JoinFailed"), "JoinLobbyByCode Error"), MonoSingletonT<NetManager>.Instance.ClientJoinVersion);
		}
	}

	private void OnLobbyJoinResult(LobbyJoinAttempt attempt, LobbyEnter_t data, bool ioFailure)
	{
		mLobbyJoinAttempts.Remove(attempt);
		attempt.Result.Dispose();
		CSteamID cSteamID = new CSteamID(data.m_ulSteamIDLobby);
		bool flag = MonoSingletonT<NetManager>.IsSingletonActive() && attempt.JoinVersion == MonoSingletonT<NetManager>.Instance.ClientJoinVersion && (attempt.SuppressConnect || MonoSingletonT<NetManager>.Instance.IsClientJoinPending(attempt.JoinVersion));
		if (attempt.Abandoned || mActiveLobbyJoinAttempt != attempt || !flag)
		{
			if (mActiveLobbyJoinAttempt == attempt)
			{
				mActiveLobbyJoinAttempt = null;
			}
			if (!ioFailure && data.m_EChatRoomEnterResponse == 1 && cSteamID != LobbyID)
			{
				SteamMatchmaking.LeaveLobby(cSteamID);
			}
		}
		else
		{
			mActiveLobbyJoinAttempt = null;
			if (ioFailure || cSteamID != attempt.LobbyId)
			{
				LeaveLobby(attempt.LobbyId, resetState: true);
				RejectLobbyJoin(ioFailure ? SingletonT<LocalizationMgr>.Instance.GetText("RoomError_ConnectionFailed") : string.Format(SingletonT<LocalizationMgr>.Instance.GetText("RoomError_JoinFailed"), "LobbyId Error"), attempt.JoinVersion, rejected: false, ioFailure ? JoinFailureDetail.ConnectionFailed : JoinFailureDetail.ClientStateFailed);
			}
			else
			{
				OnLobbyEnter(data, attempt.ValidateRoom, attempt.SuppressConnect, attempt.JoinVersion);
			}
		}
	}

	internal static string GetLobbyEnterFailureKey(uint response)
	{
		switch ((EChatRoomEnterResponse)response)
		{
		case EChatRoomEnterResponse.k_EChatRoomEnterResponseDoesntExist:
			return "RoomError_NotFoundOrClosed";
		case EChatRoomEnterResponse.k_EChatRoomEnterResponseFull:
			return "RoomError_Full";
		case EChatRoomEnterResponse.k_EChatRoomEnterResponseRatelimitExceeded:
			return "RoomError_RateLimited";
		case EChatRoomEnterResponse.k_EChatRoomEnterResponseNotAllowed:
		case EChatRoomEnterResponse.k_EChatRoomEnterResponseBanned:
		case EChatRoomEnterResponse.k_EChatRoomEnterResponseLimited:
		case EChatRoomEnterResponse.k_EChatRoomEnterResponseClanDisabled:
		case EChatRoomEnterResponse.k_EChatRoomEnterResponseCommunityBan:
		case EChatRoomEnterResponse.k_EChatRoomEnterResponseMemberBlockedYou:
		case EChatRoomEnterResponse.k_EChatRoomEnterResponseYouBlockedMember:
			return "RoomError_SteamRestricted";
		default:
			return "RoomError_ConnectionFailed";
		}
	}

	internal static string GetLobbyStatusFailureKey(string status)
	{
		if (string.Equals(status, "Running", StringComparison.OrdinalIgnoreCase))
		{
			return "RoomError_GameStarted";
		}
		if (string.Equals(status, "Closed", StringComparison.OrdinalIgnoreCase))
		{
			return "RoomError_NotFoundOrClosed";
		}
		return "RoomTips_Unavailable";
	}

	private void OnLobbyEnter(LobbyEnter_t data, bool validateRoom, bool suppressConnect, int joinVersion)
	{
		if (data.m_EChatRoomEnterResponse != 1)
		{
			LeaveLobby(LobbyID, resetState: true);
			DebugUtil.LogE($"[SteamLobbyManager][OnLobbyEnter] 加入 Lobby 失败，response:{data.m_EChatRoomEnterResponse}");
			string lobbyEnterFailureKey = GetLobbyEnterFailureKey(data.m_EChatRoomEnterResponse);
			string text = SingletonT<LocalizationMgr>.Instance.GetText(lobbyEnterFailureKey);
			bool rejected = lobbyEnterFailureKey != "RoomError_ConnectionFailed";
			RejectLobbyJoin(text, joinVersion, rejected, lobbyEnterFailureKey switch
			{
				"RoomError_NotFoundOrClosed" => JoinFailureDetail.RoomNotFound, 
				"RoomError_Full" => JoinFailureDetail.RoomFull, 
				"RoomError_SteamRestricted" => JoinFailureDetail.AccessDenied, 
				"RoomError_RateLimited" => JoinFailureDetail.RateLimited, 
				_ => (data.m_EChatRoomEnterResponse != 5) ? NetManager.UnmappedJoinCode("Steam", data.m_EChatRoomEnterResponse.ToString()) : JoinFailureDetail.ServiceError, 
			});
			return;
		}
		if (MonoSingletonT<NetManager>.Instance.IsHost())
		{
			DebugUtil.LogE("[SteamLobbyManager][OnLobbyEnter] 当前是host不能进入房间");
			return;
		}
		LobbyID = new CSteamID(data.m_ulSteamIDLobby);
		string lobbyData = SteamMatchmaking.GetLobbyData(LobbyID, "Steam_Lobby_Data_Key_JoinCode");
		ENetworkType networkTypeByCode = GameUtility.GetNetworkTypeByCode(lobbyData, out var joinCode);
		if (networkTypeByCode != ENetworkType.Steam || string.IsNullOrWhiteSpace(joinCode))
		{
			LeaveLobby(LobbyID, resetState: true);
			RejectLobbyJoin(SingletonT<LocalizationMgr>.Instance.GetText("RoomError_InvalidCode"), joinVersion, rejected: true, JoinFailureDetail.InvalidCode);
			return;
		}
		if (validateRoom)
		{
			string lobbyData2 = SteamMatchmaking.GetLobbyData(LobbyID, "roomStatus");
			int numLobbyMembers = SteamMatchmaking.GetNumLobbyMembers(LobbyID);
			int lobbyMemberLimit = SteamMatchmaking.GetLobbyMemberLimit(LobbyID);
			if (!string.Equals(lobbyData2, "Ready", StringComparison.OrdinalIgnoreCase))
			{
				LeaveLobby(LobbyID, resetState: true);
				RejectLobbyJoin(SingletonT<LocalizationMgr>.Instance.GetText(GetLobbyStatusFailureKey(lobbyData2)), joinVersion, rejected: true, string.Equals(lobbyData2, "Closed", StringComparison.OrdinalIgnoreCase) ? JoinFailureDetail.RoomClosed : JoinFailureDetail.RoomUnavailable);
				return;
			}
			if (lobbyMemberLimit > 0 && numLobbyMembers > lobbyMemberLimit)
			{
				LeaveLobby(LobbyID, resetState: true);
				RejectLobbyJoin(SingletonT<LocalizationMgr>.Instance.GetText("RoomError_Full"), joinVersion, rejected: true, JoinFailureDetail.RoomFull);
				return;
			}
		}
		if (suppressConnect)
		{
			mLobbyJoinedForInvite = true;
			RefreshLobbyRichPresence();
			if (DebugUtil.IsLogEnabled)
			{
				DebugUtil.LogI($"[SteamLobbyManager][OnLobbyEnter] invite-only join, lobbyId:{LobbyID.m_SteamID}");
			}
			return;
		}
		mLobbyJoinedForInvite = true;
		GameRoot.Inst.NetworkType = networkTypeByCode;
		RefreshLobbyRichPresence();
		if (DebugUtil.IsLogEnabled)
		{
			DebugUtil.LogI($"[SteamLobbyManager][OnLobbyEnter] LobbyID:{LobbyID}, lobbyData:{lobbyData}, joinCode:{joinCode}, networkType:{networkTypeByCode}");
		}
		string text2 = SteamMatchmaking.GetLobbyOwner(LobbyID).ToString();
		MonoSingletonT<NetManager>.Instance.StartSteamClient(text2, joinVersion);
		if (DebugUtil.IsLogEnabled)
		{
			DebugUtil.LogI("[SteamLobbyManager][OnLobbyEnter] hostSteamId:" + text2);
		}
	}

	private static void RejectLobbyJoin(string message, int joinVersion, bool rejected = false, JoinFailureDetail detail = JoinFailureDetail.Unknown)
	{
		DebugUtil.LogE("[SteamLobbyManager][RejectLobbyJoin] " + message);
		if (MonoSingletonT<NetManager>.IsSingletonActive())
		{
			MonoSingletonT<NetManager>.Instance.OnSteamLobbyJoinFailed(message, joinVersion, rejected, detail);
		}
	}

	public void RequestLobbyExistenceCheck()
	{
		if (SteamManager.Initialized && !(LobbyID == CSteamID.Nil) && (!(mPendingLobbyDataRequest == LobbyID) || mLobbyExistenceState != LobbyExistenceState.Pending))
		{
			mPendingLobbyDataRequest = LobbyID;
			mLobbyExistenceState = LobbyExistenceState.Pending;
			if (!SteamMatchmaking.RequestLobbyData(LobbyID))
			{
				mLobbyExistenceState = LobbyExistenceState.NotExists;
				DebugUtil.LogE($"[SteamLobbyManager][RequestLobbyExistenceCheck] RequestLobbyData failed, lobbyId:{LobbyID}");
			}
		}
	}

	public LobbyExistenceState GetLobbyExistenceState()
	{
		return mLobbyExistenceState;
	}

	private void ResetLobbyExistenceCheck()
	{
		mPendingLobbyDataRequest = CSteamID.Nil;
		mLobbyExistenceState = LobbyExistenceState.None;
	}

	private void OnLobbyDataUpdate(LobbyDataUpdate_t data)
	{
		CSteamID cSteamID = new CSteamID(data.m_ulSteamIDLobby);
		if (!(mPendingLobbyDataRequest != cSteamID))
		{
			mLobbyExistenceState = ((data.m_bSuccess == 1) ? LobbyExistenceState.Exists : LobbyExistenceState.NotExists);
		}
	}

	public string GetShareCode()
	{
		if (GameRoot.Inst.NetworkType != ENetworkType.Steam || mInviteLobbyId != LobbyID.m_SteamID)
		{
			return string.Empty;
		}
		return SteamRoomInvite.GetShareCode(mInviteLobbyId, mInviteIsPrivate, mInviteSecret);
	}

	private void CommitHostInvite(bool isPrivate, string preparedSecret)
	{
		mInviteLobbyId = LobbyID.m_SteamID;
		mInviteIsPrivate = isPrivate;
		mInviteSecret = (isPrivate ? preparedSecret : string.Empty);
	}

	public bool IsCurrentInvite(ulong lobbyId, string secret)
	{
		if (lobbyId != 0L && lobbyId == LobbyID.m_SteamID && lobbyId == mInviteLobbyId && (string.IsNullOrEmpty(secret) || SteamRoomInvite.IsValidSecret(secret)))
		{
			if (mInviteIsPrivate)
			{
				return SteamRoomInvite.Matches(mInviteSecret, secret);
			}
			return true;
		}
		return false;
	}

	public bool TryValidateInvite(ulong lobbyId, string secret, string steamIdentity, double now)
	{
		if (mInviteIsPrivate && !mInviteAttempts.TryConsume(steamIdentity, now))
		{
			return false;
		}
		bool num = IsCurrentInvite(lobbyId, secret);
		if (num && mInviteIsPrivate)
		{
			mInviteAttempts.OnAccepted(steamIdentity);
		}
		return num;
	}

	public void SendInviteToAuthenticatedClient(NetworkConnectionToClient connection)
	{
		if (GameRoot.Inst.NetworkType == ENetworkType.Steam && NetworkServer.active && connection != null && connection.isAuthenticated && connection != NetworkServer.localConnection)
		{
			connection.Send(new SteamRoomInvite_S2C
			{
				LobbyId = mInviteLobbyId,
				IsPrivate = mInviteIsPrivate,
				Secret = mInviteSecret
			});
		}
	}

	private void SyncAuthenticatedInvites()
	{
		if (GameRoot.Inst.NetworkType != ENetworkType.Steam || !NetworkServer.active)
		{
			return;
		}
		LoginMessageHandler loginMessageHandler = MonoSingletonT<RoomManager>.Instance.GetLoginMessageHandler();
		foreach (KeyValuePair<int, NetworkConnectionToClient> connection in NetworkServer.connections)
		{
			if (loginMessageHandler.GetPlayerID(connection.Value) != null)
			{
				SendInviteToAuthenticatedClient(connection.Value);
			}
		}
	}

	public void ApplyAuthenticatedInvite(SteamRoomInvite_S2C message)
	{
		if (GameRoot.Inst.NetworkType == ENetworkType.Steam && !MonoSingletonT<NetManager>.Instance.IsHost() && message.LobbyId != 0L && message.LobbyId == LobbyID.m_SteamID && (!message.IsPrivate || SteamRoomInvite.IsValidSecret(message.Secret)) && (message.IsPrivate || string.IsNullOrEmpty(message.Secret)))
		{
			mInviteLobbyId = message.LobbyId;
			mInviteIsPrivate = message.IsPrivate;
			mInviteSecret = message.Secret ?? string.Empty;
			RefreshLobbyRichPresence();
		}
	}

	private void ClearInvite()
	{
		mInviteLobbyId = 0uL;
		mInviteSecret = string.Empty;
		mInviteIsPrivate = false;
		mInviteAttempts.Clear();
	}
}
