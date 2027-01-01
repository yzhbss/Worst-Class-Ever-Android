using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using Edgegap;
using Mirror;
using Mirror.FizzySteam;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Steamworks;
using Unity.Sync.Relay;
using Unity.Sync.Relay.Lobby;
using Unity.Sync.Relay.Model;
using Unity.Sync.Relay.Transport;
using Unity.Sync.Relay.Transport.Mirror;
using Unity.UOS.Common;
using UnityEngine;
using UnityEngine.Networking;
using kcp2k;

public class NetManager : MonoSingletonT<NetManager>
{
	private sealed class EdgegapSession
	{
		private JSONObject mVerifiedAdmission;

		private TimeSpan mAdmissionReceivedAt;

		internal EdgegapApiClient Api { get; set; }

		internal EdgegapConnectionKey Key { get; set; }

		internal EdgegapProofVerifier Verifier { get; set; }

		internal CancellationTokenSource Lifetime { get; set; }

		internal CancellationToken Token { get; set; }

		internal bool IsHost { get; set; }

		internal bool Ready { get; set; }

		internal bool ClientAdmitted { get; set; }

		internal bool AdmissionSent { get; set; }

		internal bool CleanupStarted { get; set; }

		internal bool InitializationFinished { get; set; }

		internal string RoomId { get; set; }

		internal string Generation { get; set; }

		internal string AdmissionId { get; set; }

		internal string ShareCode { get; set; }

		internal Task ShareCodeRequest { get; set; }

		internal string HostThumbprint { get; set; }

		internal string SteamId { get; set; }

		internal ulong AccountSteamId { get; set; }

		internal EdgegapGrant Grant { get; set; }

		internal Func<TimeSpan> ReadElapsed { get; }

		internal long Version { get; set; }

		internal long HeartbeatSequence { get; set; }

		internal int HeartbeatAfterMs { get; set; }

		internal System.Random HeartbeatJitter { get; } = new System.Random(Guid.NewGuid().GetHashCode());

		internal long AcceptedHeartbeatSequence { get; set; }

		internal long LeaseExpiresAt { get; set; }

		internal string DesiredState { get; set; } = "Ready";

		internal string ObservedState { get; set; }

		internal bool SettingsNeedReconcile { get; set; }

		internal bool HeartbeatReconcileInProgress { get; set; }

		internal Exception DisconnectError { get; set; }

		internal Enum ClientTransportError { get; set; }

		internal EdgegapDtlsTransport Transport { get; set; }

		internal EdgegapKcpTransport Relay { get; set; }

		internal ConnectionState? RelayFailure
		{
			get
			{
				ConnectionState? connectionState = ((!IsHost) ? Relay?.ClientRelayState : Relay?.ServerRelayState);
				if (connectionState != ConnectionState.Invalid && connectionState != ConnectionState.SessionTimeout && connectionState != ConnectionState.Error)
				{
					return null;
				}
				return connectionState;
			}
		}

		internal SemaphoreSlim Mutation { get; } = new SemaphoreSlim(1, 1);

		internal Dictionary<NetworkConnectionToClient, JSONObject> Members { get; } = new Dictionary<NetworkConnectionToClient, JSONObject>();

		internal HashSet<NetworkConnectionToClient> Verifying { get; } = new HashSet<NetworkConnectionToClient>();

		internal HashSet<string> PendingCommits { get; } = new HashSet<string>(StringComparer.Ordinal);

		internal HashSet<string> DeniedAdmissions { get; } = new HashSet<string>(StringComparer.Ordinal);

		internal EdgegapSession(Func<TimeSpan> readElapsed = null)
		{
			if (readElapsed == null)
			{
				Stopwatch clock = Stopwatch.StartNew();
				readElapsed = () => clock.Elapsed;
			}
			ReadElapsed = readElapsed;
		}

		internal void SetVerifiedAdmission(JSONObject claims, TimeSpan receivedAt)
		{
			mVerifiedAdmission = claims;
			mAdmissionReceivedAt = receivedAt;
		}

		internal string SignConfirmation(string purpose)
		{
			if (mVerifiedAdmission == null)
			{
				throw new EdgegapApiException("INVALID_CONFIRMATION", 0L);
			}
			return Key.SignConfirmation(mVerifiedAdmission, purpose, ReadElapsed() - mAdmissionReceivedAt);
		}

		internal string ClientDisconnectMessage(string key)
		{
			if (DisconnectError == null)
			{
				return EdgegapPopupText.FormatCode(key, (Enum)(((object)RelayFailure) ?? ClientTransportError));
			}
			return EdgegapPopupText.Format(key, DisconnectError);
		}
	}

	private sealed class UOSRoomStatusUpdate
	{
		internal string RoomUuid { get; }

		internal string RoomCode { get; }

		internal int Session { get; }

		internal UOSRoomStatusQueue Queue { get; } = new UOSRoomStatusQueue();

		internal UniTaskCompletionSource<bool> Completion { get; } = new UniTaskCompletionSource<bool>();

		internal CancellationTokenSource Cancellation { get; }

		internal UOSRoomStatusUpdate(string roomUuid, string roomCode, int session, CancellationToken lifetime)
		{
			RoomUuid = roomUuid;
			RoomCode = roomCode;
			Session = session;
			Cancellation = CancellationTokenSource.CreateLinkedTokenSource(lifetime);
		}
	}

	private enum ERoomListBackgroundQuery
	{
		Steam = 0,
		Edgegap = 1,
		RegionPing = 2
	}

	[Serializable]
	private sealed class UOSPingEndpoint
	{
		public string regionId;

		public string udpEndpoint;

		public int udpPort;

		public string regionName;
	}

	internal enum EClientLoginFailure
	{
		None = 0,
		Timeout = 1,
		ConnectionLost = 2,
		StateInvalid = 3
	}

	[SerializeField]
	[Tooltip("UOS 云函数 HTTPS 地址，用于创建房间、管理令牌及读取公开探测节点，服务密钥只保留在云端。")]
	private string mLobbyFunctionUrl = "https://stateless.unity.cn/release/7b970285-09fd-44e7-8309-2daac5fd35e4/lobbyFunc";

	private UOSRoomAdminSession mUOSRoomAdminSession;

	private CancellationTokenRegistration mUOSRoomAdminDestroyRegistration;

	private const float mCloudCreateRoomTimeoutSeconds = 50f;

	private bool mStartingHost;

	private CancellationTokenSource mUOSHostCreationCancellation;

	private bool mRoomKickTipShown;

	private int mUOSJoinRevision;

	private CancellationTokenSource mUOSJoinCancellation;

	private const string DEFAULTADDRESS = "localhost";

	[SerializeField]
	[Tooltip("海外大厅 HTTPS 地址。留空时优先使用 EDGEGAP_LOBBY_URL 环境变量，再使用正式大厅。编辑器允许本机 HTTP。")]
	private string mEdgegapBackendUrl = string.Empty;

	[SerializeField]
	[Tooltip("海外大厅凭据缓存命名空间；保留序列化字段名，不再用于 Steam 取票。")]
	private string mEdgegapTicketIdentity = "school-edgegap";

	private EdgegapSession mEdgegapSession;

	private EdgegapApiClient mEdgegapListApi;

	private CancellationTokenSource mEdgegapErrorViewLoad;

	private UICommonPopupView mEdgegapErrorPopup;

	private const string EdgegapLobbyProtocolVersion = "9";

	private bool mSteamFallbackHostCreation;

	private readonly EdgegapLatencyCache mEdgegapLatency = new EdgegapLatencyCache();

	private List<string> mEdgegapBeaconIps = new List<string>();

	private bool mRefreshingEdgegapBeacons;

	private double mNextEdgegapBeaconRefresh;

	private const int BeaconRefreshSeconds = 60;

	private const int InitialBeaconRetrySeconds = 5;

	private const int BeaconMaxStaleSeconds = 300;

	private int mBeaconRetrySeconds = 5;

	private double mBeaconListExpiresAt;

	private bool mRefreshingEdgegapLatency;

	private bool mEdgegapLatencyRequested;

	private CancellationToken mNextEdgegapLatencyToken;

	private const string EdgegapListGeneration = "edgegapRoomGeneration";

	private const string EdgegapRecoverableActor = "edgegapRecoverableActor";

	private const int UOS_ROOM_LIST_PAGE_SIZE = 100;

	private UOSRoomStatusUpdate mUOSRoomStatusUpdate;

	private List<LobbyRoom> mRoomList;

	private List<LobbyRoom> mUOSRoomList;

	private List<LobbyRoom> mSteamRoomList;

	private List<LobbyRoom> mEdgegapRoomList;

	private readonly HashSet<ERoomListBackgroundQuery> mRoomListBackgroundQueries = new HashSet<ERoomListBackgroundQuery>();

	private CancellationToken mRoomListCancellationToken;

	private string mRoomListPreferredRegion = "US";

	private readonly Dictionary<(ENetworkType Provider, string RoomUuid), int> mRoomListRandomOrder = new Dictionary<(ENetworkType, string), int>();

	private readonly System.Random mRoomListRandom = new System.Random();

	private readonly HashSet<(ENetworkType Provider, string RoomUuid)> mPreferredRegionRoomKeys = new HashSet<(ENetworkType, string)>();

	private readonly HashSet<(ENetworkType Provider, string RoomUuid)> mFallbackRegionRoomKeys = new HashSet<(ENetworkType, string)>();

	private const float mPingEndpointCacheSeconds = 300f;

	private const int mMaxPingResponseBytes = 65536;

	private const int UOS_PING_TIMEOUT_MS = 1000;

	private List<UOSPingEndpoint> mPingEndpoints;

	private float mNextPingEndpointRefreshTime;

	private readonly Dictionary<string, int> mRegionLatencyById = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

	private readonly Dictionary<string, string> mRegionIdByName = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

	private bool mRefreshingRegionPing;

	private float mNextRegionPingRefreshTime;

	private bool mHasRegionPingSnapshot;

	private const double mLoginTimeoutSeconds = 45.0;

	private const double mEdgegapClientLoginTimeoutSeconds = 60.0;

	[SerializeField]
	[Tooltip("登录成功后等待客户端正式入房的最长秒数；心跳和重复请求不会续期。")]
	private float mRoomJoinTimeoutSeconds = 120f;

	private bool mCheckNetTimeOut;

	private double mClientJoinStartedAt;

	private double mClientJoinTimeoutSeconds = 45.0;

	private int mClientJoinVersion;

	private NetworkConnectionToServer mClientLoginConnection;

	private bool mClientJoinEnded = true;

	private bool mJoinFailureHandled;

	private bool mClientConnectionTimedOut;

	private readonly Dictionary<NetworkConnectionToClient, double> mPendingServerLogins = new Dictionary<NetworkConnectionToClient, double>();

	private readonly Dictionary<NetworkConnectionToClient, double> mPendingServerRoomJoins = new Dictionary<NetworkConnectionToClient, double>();

	private readonly List<NetworkConnectionToClient> mExpiredServerLogins = new List<NetworkConnectionToClient>();

	private double mNextServerLoginCheckAt;

	private int mUOSSettingsUpdateSession = -1;

	public string UOSUID;

	private const ushort PORT = 6565;

	private ENetworkManagerMode mCurNetWorkMode;

	private RelayCallbacks mUOSRelayCallbacks;

	private const int mUOSHostRelayTimeoutSeconds = 30;

	private SteamNetworkStat mNetworkHostFailure;

	private SteamNetworkRegion mNetworkHostRegion;

	private SteamNetworkRegion mNetworkJoinRegion;

	private bool mJoinUsesSimplifiedChinese;

	private JoinFailureDetail mPendingJoinFailureDetail;

	private SteamNetworkRegion mNetworkRoomRegion;

	private bool mNetworkHostCanceled;

	private bool mNetworkHostEnteringRoom;

	private bool mNetworkAwaitingHostReply;

	private bool mNetworkTransportError;

	private bool mNetworkTransportTimedOut;

	private string EdgegapBaseUrl
	{
		get
		{
			if (!string.IsNullOrWhiteSpace(mEdgegapBackendUrl))
			{
				return mEdgegapBackendUrl;
			}
			string environmentVariable = Environment.GetEnvironmentVariable("EDGEGAP_LOBBY_URL");
			if (!string.IsNullOrWhiteSpace(environmentVariable))
			{
				return environmentVariable;
			}
			return "https://139.162.35.97";
		}
	}

	public string EdgegapRoomId => mEdgegapSession?.RoomId ?? string.Empty;

	public string EdgegapJoinCode
	{
		get
		{
			if (!CanShareEdgegapRoom || !EdgegapRoomInvite.IsValidShareCode(mEdgegapSession.ShareCode))
			{
				return string.Empty;
			}
			return mEdgegapSession.ShareCode;
		}
	}

	public bool IsEdgegapConfigured => !string.IsNullOrWhiteSpace(EdgegapBaseUrl);

	public bool EdgegapVoiceReady
	{
		get
		{
			if (mEdgegapSession != null && mEdgegapSession.Ready && mEdgegapSession.ClientAdmitted && !mEdgegapSession.Token.IsCancellationRequested)
			{
				if (!IsHost())
				{
					if (MonoSingletonT<RoomManager>.IsSingletonActive() && MonoSingletonT<RoomManager>.Instance.GetLoginMessageHandler().IsLogined && MonoSingletonT<UnitManager>.IsSingletonActive() && MonoSingletonT<UnitManager>.Instance.localPlayer != null)
					{
						return MonoSingletonT<UnitManager>.Instance.localPlayerUID != 0;
					}
					return false;
				}
				return true;
			}
			return false;
		}
	}

	internal CancellationToken EdgegapShareSessionToken => mEdgegapSession?.Token ?? default(CancellationToken);

	internal bool CanShareEdgegapRoom
	{
		get
		{
			if (mEdgegapSession != null && mEdgegapSession.Ready && mEdgegapSession.ClientAdmitted && !mEdgegapSession.Token.IsCancellationRequested && GameRoot.Inst != null && GameRoot.Inst.NetworkType == ENetworkType.Edgegap && SteamManager.Initialized && mEdgegapSession.Api.ExpectedActorId(SteamUser.GetSteamID().m_SteamID) == mEdgegapSession.SteamId)
			{
				if (!mEdgegapSession.IsHost)
				{
					return NetworkClient.isConnected;
				}
				return NetworkServer.active;
			}
			return false;
		}
	}

	public bool IsRefreshingRoomList { get; private set; }

	public IReadOnlyList<LobbyRoom> RoomList
	{
		get
		{
			IReadOnlyList<LobbyRoom> readOnlyList = mRoomList;
			return readOnlyList ?? Array.Empty<LobbyRoom>();
		}
	}

	internal int ClientJoinVersion => mClientJoinVersion;

	public string UOSRoomUUID { get; set; }

	public string UOSRoomCode { get; private set; } = string.Empty;

	public static int MAX_CONNECTIONS => 18;

	private static string UOS_ROOMSPACE_NAME => Application.productName;

	private static string UOSRoomProfileUUID => Settings.RoomProfileUUID;

	public string RoomName { get; private set; }

	public string HostRegionId { get; private set; } = string.Empty;

	public bool IsPrivateRoom { get; private set; }

	internal bool IsLanSession => Transport.active is KcpTransport;

	internal static bool UsesSimplifiedChinese
	{
		get
		{
			try
			{
				return LocalizationMgr.ReadCurrentLanguage() == ELanguage.zh;
			}
			catch (Exception)
			{
				return true;
			}
		}
	}

	private SteamNetworkStat NetworkJoinTimeoutReason
	{
		get
		{
			if (!mNetworkAwaitingHostReply)
			{
				return SteamNetworkStat.JoinTimeout;
			}
			return SteamNetworkStat.JoinHostReplyTimeout;
		}
	}

	internal string UOSJoinCode { get; private set; } = string.Empty;

	internal bool UOSSettingsUpdating { get; private set; }

	public event Action<IReadOnlyList<LobbyRoom>> RoomListUpdated;

	public event Action RegionLatencyUpdated;

	internal UniTask<string> VerifyUOSRoomPlayerAsync(string claimedSteamId, CancellationToken cancellationToken)
	{
		return SteamLobbyRoomClient.VerifyRoomPlayerAsync(mLobbyFunctionUrl, claimedSteamId, cancellationToken);
	}

	private async UniTask<(CreateRoomResponse room, string failureReason)> CreateAuthenticatedUOSRoomAsync(string regionId, CancellationToken cancellationToken)
	{
		UOSRoomAdminSession pendingAdminSession = null;
		try
		{
			cancellationToken.ThrowIfCancellationRequested();
			if (!SteamManager.CallbackPumpActive)
			{
				return (null, SingletonT<LocalizationMgr>.Instance.GetText("RoomTips_CallbackPumpActive"));
			}
			ulong steamId = SteamUser.GetSteamID().m_SteamID;
			if (steamId == 0L)
			{
				return (null, string.Format(SingletonT<LocalizationMgr>.Instance.GetText("RoomTips_SteamIdError"), steamId));
			}
			string ownerId = steamId.ToString(CultureInfo.InvariantCulture);
			CreateRoomRequest request = new CreateRoomRequest
			{
				Name = RoomName,
				Namespace = UOS_ROOMSPACE_NAME,
				MaxPlayers = 8,
				Visibility = ((!IsPrivateRoom) ? LobbyRoomVisibility.Public : LobbyRoomVisibility.Private),
				JoinCode = (IsPrivateRoom ? UOSRoomInvite.CreateJoinCode() : string.Empty),
				CustomProperties = new Dictionary<string, string>
				{
					["roomName"] = RoomName,
					["playerLimit"] = 8.ToString(),
					["regionId"] = regionId,
					["hostSteamId"] = ownerId
				}
			};
			CreateRoomResponse createRoomResponse;
			(createRoomResponse, pendingAdminSession) = await SteamLobbyRoomClient.CreateRoomAsync(mLobbyFunctionUrl, request, cancellationToken);
			if (cancellationToken.IsCancellationRequested || this == null || GameRoot.Inst.NetworkType != ENetworkType.UOS || NetworkClient.active || NetworkServer.active)
			{
				if (DebugUtil.IsLogEnabled)
				{
					DebugUtil.LogI("[UOS]放弃已失效的建房结果，等待后台自动回收，room:" + createRoomResponse.RoomUuid);
				}
				throw new OperationCanceledException(cancellationToken);
			}
			if (!SteamManager.CallbackPumpActive || SteamUser.GetSteamID().m_SteamID != steamId || createRoomResponse.OwnerId != ownerId)
			{
				UnityEngine.Debug.Log("[UOS]建房期间房主身份变化，等待后台自动回收，room:" + createRoomResponse.RoomUuid);
				return (null, SingletonT<LocalizationMgr>.Instance.GetText("RoomTips_SteamIdChanged"));
			}
			if (!SteamLobbyRoomClient.TryBindCreatedRoomCredentials(createRoomResponse, request.Visibility, request.JoinCode))
			{
				UnityEngine.Debug.Log("[UOS]建房凭据无效，等待后台自动回收，room:" + createRoomResponse.RoomUuid);
				return (null, SingletonT<LocalizationMgr>.Instance.GetText("RoomError_InvalidCode"));
			}
			ClearUOSRoomAdminSession();
			mUOSRoomAdminSession = pendingAdminSession;
			pendingAdminSession = null;
			mUOSRoomAdminDestroyRegistration = this.GetCancellationTokenOnDestroy().Register(mUOSRoomAdminSession.Dispose);
			mUOSRoomAdminSession.MaintainAsync().Forget();
			return (createRoomResponse, null);
		}
		catch (Exception ex) when (!(ex is OperationCanceledException))
		{
			cancellationToken.ThrowIfCancellationRequested();
			SetNetworkHostFailure(ex);
			if (ex is SteamLobbyRoomException ex2)
			{
				DebugUtil.LogE($"[UOS]创建房间失败：Code={ex2.Code}, HTTP={ex2.HttpStatusCode}, room:{ex2.RoomUuid}");
			}
			else
			{
				DebugUtil.LogE("[UOS]创建房间失败：" + ex.GetType().Name);
			}
			return (null, ex.Message);
		}
		finally
		{
			pendingAdminSession?.Dispose();
		}
	}

	private void ClearUOSRoomAdminSession()
	{
		mUOSRoomAdminDestroyRegistration.Dispose();
		mUOSRoomAdminSession?.Dispose();
		mUOSRoomAdminSession = null;
	}

	private void CancelPendingUOSRoomCreation()
	{
		mUOSHostCreationCancellation?.Cancel();
	}

	public UniTask StartClient(string address, bool resolveUOSCredentials = false)
	{
		return StartClient(address, resolveUOSCredentials, UsesSimplifiedChinese);
	}

	internal async UniTask StartClient(string address, bool resolveUOSCredentials, bool simplifiedChinese)
	{
		if (string.IsNullOrEmpty(address))
		{
			GameRoot inst = GameRoot.Inst;
			if (inst != null)
			{
				RecordNetworkJoinPrecheck(inst.NetworkType, SteamNetworkStat.JoinRejected, JoinFailureDetail.InvalidCode, simplifiedChinese);
			}
			ShowLobbyErrorTip(SingletonT<LocalizationMgr>.Instance.GetText("RoomError_InvalidCode"));
		}
		else
		{
			if (NetworkClient.active || NetworkServer.active)
			{
				return;
			}
			CancelNetworkJoin();
			CancelPendingSteamRoomCreation();
			CancelPendingSteamJoin();
			EndCheckTimeOut();
			CancelPendingUOSRoomCreation();
			CancelPendingUOSJoin();
			CancelPendingEdgegapSession();
			if (GameRoot.Inst.NetworkType == ENetworkType.Local)
			{
				StartCheckTimeOut();
				InitTransportPort();
				StartLocalClient(address);
			}
			else if (GameRoot.Inst.NetworkType == ENetworkType.Edgegap)
			{
				await JoinEdgegapRoomAsync(address, default, simplifiedChinese);
			}
			else if (GameRoot.Inst.NetworkType == ENetworkType.UOS)
			{
				await StartUOSClientAsync(address, null, null, resolveUOSCredentials, quickJoin: false, simplifiedChinese);
			}
			else if (GameRoot.Inst.NetworkType == ENetworkType.Steam)
			{
				if (!SteamRoomInvite.TryParse(address, out var _, out var _))
				{
					RecordNetworkJoinPrecheck(ENetworkType.Steam, SteamNetworkStat.JoinRejected, JoinFailureDetail.InvalidCode, simplifiedChinese);
					ShowLobbyErrorTip(SingletonT<LocalizationMgr>.Instance.GetText("RoomError_InvalidCode"));
				}
				else if (!MonoSingletonT<SteamLobbyManager>.Instance.JoinLobbyByCode(address, simplifiedChinese))
				{
					EndCheckTimeOut();
					ShowLobbyErrorTip(SingletonT<LocalizationMgr>.Instance.GetText("RoomError_NotFoundOrClosed"));
				}
			}
		}
	}

	public UniTask StartUOSClient(string roomUuid, string joinCode = null, string expectedRoomUuid = null, bool resolveCredentials = false)
	{
		return StartUOSClientAsync(roomUuid, joinCode, expectedRoomUuid, resolveCredentials, quickJoin: false);
	}

	internal UniTask StartQuickJoinUOSClientAsync(string roomUuid, bool simplifiedChinese)
	{
		return StartUOSClientAsync(roomUuid, null, roomUuid, resolveCredentials: false, quickJoin: true, simplifiedChinese);
	}

	internal async UniTask StartUOSClientAsync(string roomUuid, string joinCode, string expectedRoomUuid, bool resolveCredentials, bool quickJoin, bool? simplifiedChinese = null)
	{
		if (GameRoot.Inst.NetworkType != ENetworkType.UOS || NetworkClient.active || NetworkServer.active || string.IsNullOrWhiteSpace(roomUuid))
		{
			return;
		}
		CancelPendingEdgegapSession();
		CancelPendingSteamRoomCreation();
		CancelPendingSteamJoin();
		CancelPendingUOSRoomCreation();
		CancelPendingUOSJoin();
		BeginNetworkJoin(ENetworkType.UOS, simplifiedChinese);
		int revision = mUOSJoinRevision;
		using CancellationTokenSource cancellation = CancellationTokenSource.CreateLinkedTokenSource(this.GetCancellationTokenOnDestroy());
		mUOSJoinCancellation = cancellation;
		UOSJoinCode = string.Empty;
		ClearUOSRoomAdminSession();
		try
		{
			ulong steamId = SteamLobbyRoomClient.GetCurrentSteamId();
			EndCheckTimeOut();
			StartCheckTimeOut();
			roomUuid = roomUuid.Trim();
			if (resolveCredentials)
			{
				if (!UOSRoomInvite.TryParseShareCode(roomUuid, out var roomCode, out joinCode))
				{
					RecordNetworkJoinResult(SteamNetworkStat.JoinRejected, JoinFailureDetail.InvalidCode);
					EndCheckTimeOut();
					ShowLobbyErrorTip(SingletonT<LocalizationMgr>.Instance.GetText("RoomError_InvalidCode"));
					return;
				}
				UOSRoomAdmission uOSRoomAdmission = await SteamLobbyRoomClient.GetRoomCredentialsAsync(mLobbyFunctionUrl, roomCode, steamId, cancellation.Token);
				cancellation.Token.ThrowIfCancellationRequested();
				if (uOSRoomAdmission.IsPrivate && !UOSRoomInvite.IsValidJoinCode(joinCode))
				{
					RecordNetworkJoinResult(SteamNetworkStat.JoinRejected, JoinFailureDetail.InvalidCode);
					EndCheckTimeOut();
					ShowLobbyErrorTip(SingletonT<LocalizationMgr>.Instance.GetText("RoomError_InvalidCode"));
					return;
				}
				roomUuid = uOSRoomAdmission.RoomUuid;
				expectedRoomUuid = uOSRoomAdmission.RoomUuid;
			}
			QueryRoomResponse queryRoomResponse = ((!Guid.TryParse(roomUuid, out var _)) ? (await LobbyServiceHelper.QueryRoomByRoomCodeAsync(roomUuid, cancellation.Token)) : (await LobbyServiceHelper.QueryRoomAsync(roomUuid, cancellation.Token)));
			QueryRoomResponse queryRoomResponse2 = queryRoomResponse;
			if (!mCheckNetTimeOut || revision != mUOSJoinRevision || GameRoot.Inst.NetworkType != ENetworkType.UOS || NetworkClient.active || NetworkServer.active)
			{
				return;
			}
			if (queryRoomResponse2 == null || queryRoomResponse2.Code != 0)
			{
				RecordNetworkJoinResult((queryRoomResponse2 == null) ? SteamNetworkStat.JoinOtherFailed : GetUOSNetworkJoinFailure((RelayCode)queryRoomResponse2.Code), (queryRoomResponse2 != null) ? GetUOSQueryDetail(queryRoomResponse2.Code, queryRoomResponse2.ServerErrorCode) : JoinFailureDetail.Unknown);
				DebugUtil.LogE($"Query Room Fail By Lobby Service,code:{queryRoomResponse2?.Code},room:{roomUuid}");
				EndCheckTimeOut();
				ShowLobbyErrorTip(string.Format(SingletonT<LocalizationMgr>.Instance.GetText("RoomError_JoinFailed"), queryRoomResponse2?.Code));
				return;
			}
			if (queryRoomResponse2.Status != LobbyRoomStatus.Ready && queryRoomResponse2.Status != LobbyRoomStatus.Running)
			{
				RecordNetworkJoinResult(SteamNetworkStat.JoinRejected, (queryRoomResponse2.Status == LobbyRoomStatus.Closed) ? JoinFailureDetail.RoomClosed : JoinFailureDetail.RoomUnavailable);
				DebugUtil.LogE($"UOS 房间当前不可加入，status:{queryRoomResponse2.Status},room:{roomUuid}");
				EndCheckTimeOut();
				ShowLobbyErrorTip(SingletonT<LocalizationMgr>.Instance.GetText("RoomError_NotFoundOrClosed"));
				return;
			}
			if (quickJoin && (queryRoomResponse2.Visibility != LobbyRoomVisibility.Public || queryRoomResponse2.Status == LobbyRoomStatus.Running))
			{
				RecordNetworkJoinResult(SteamNetworkStat.JoinRejected, JoinFailureDetail.RoomUnavailable);
				EndCheckTimeOut();
				ShowLobbyErrorTip(SingletonT<LocalizationMgr>.Instance.GetText((queryRoomResponse2.Visibility != LobbyRoomVisibility.Public) ? "RoomError_NotFoundOrClosed" : "RoomError_GameStarted"));
				return;
			}
			if ((!string.IsNullOrEmpty(expectedRoomUuid) && !string.Equals(expectedRoomUuid, queryRoomResponse2.RoomUuid, StringComparison.OrdinalIgnoreCase)) || (queryRoomResponse2.Visibility != LobbyRoomVisibility.Public && queryRoomResponse2.Visibility != LobbyRoomVisibility.Private) || (queryRoomResponse2.Visibility == LobbyRoomVisibility.Private && !UOSRoomInvite.IsValidJoinCode(joinCode)))
			{
				RecordNetworkJoinResult(SteamNetworkStat.JoinRejected, (queryRoomResponse2.Visibility == LobbyRoomVisibility.Private && !UOSRoomInvite.IsValidJoinCode(joinCode)) ? JoinFailureDetail.InvalidCode : JoinFailureDetail.ClientStateFailed);
				EndCheckTimeOut();
				ShowLobbyErrorTip(SingletonT<LocalizationMgr>.Instance.GetText("RoomError_InvalidCode"));
				return;
			}
			if (quickJoin)
			{
				uint playerLimit = UOSRoomUtility.GetPlayerLimit(queryRoomResponse2.CustomProperties, (uint)Math.Max(0, queryRoomResponse2.MaxPlayers));
				if (playerLimit != 0 && queryRoomResponse2.PlayerCount >= playerLimit)
				{
					RecordNetworkJoinResult(SteamNetworkStat.JoinRejected, JoinFailureDetail.RoomFull);
					EndCheckTimeOut();
					ShowLobbyErrorTip(SingletonT<LocalizationMgr>.Instance.GetText("RoomError_Full"));
					return;
				}
			}
			UOSRoomUUID = queryRoomResponse2.RoomUuid;
			UOSRoomCode = queryRoomResponse2.RoomCode?.Trim() ?? string.Empty;
			UOSJoinCode = ((queryRoomResponse2.Visibility == LobbyRoomVisibility.Private) ? joinCode : string.Empty);
			SetPrivateRoom(queryRoomResponse2.Visibility == LobbyRoomVisibility.Private);
			SteamLobbyRoomClient.ValidateCurrentSteamId(steamId);
			UOSUID = steamId.ToString(CultureInfo.InvariantCulture);
			DebugUtil.LogI("Query Room succeed");
			RelayTransportMirror obj = InitTransportPort() as RelayTransportMirror;
			BindUOSClientNetworkTelemetry(revision);
			obj.SetRoomData(queryRoomResponse2);
			obj.SetJoinCode(UOSJoinCode);
			StartLocalClient("localhost");
		}
		catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
		{
		}
		catch (Exception ex2)
		{
			if (!cancellation.IsCancellationRequested && revision == mUOSJoinRevision && GameRoot.Inst.NetworkType == ENetworkType.UOS)
			{
				UOSJoinCode = string.Empty;
				RecordNetworkJoinResult(GetNetworkJoinFailure(ex2), GetJoinExceptionDetail(ex2));
				if (ex2 is SteamLobbyRoomException ex3)
				{
					DebugUtil.LogE($"UOS客户端启动失败: Code={ex3.Code}, HTTP={ex3.HttpStatusCode}");
				}
				else
				{
					DebugUtil.LogE($"UOS客户端启动失败: {ex2}");
				}
				EndCheckTimeOut();
				ShowLobbyErrorTip((ex2 is SteamLobbyRoomException) ? ex2.Message : SingletonT<LocalizationMgr>.Instance.GetText((ex2 is TimeoutException) ? "RoomError_ConnectionTimeout" : "RoomError_ConnectionFailed"));
			}
		}
		finally
		{
			if (mUOSJoinCancellation == cancellation)
			{
				mUOSJoinCancellation = null;
			}
		}
	}

	private void CancelPendingUOSJoin()
	{
		mUOSJoinRevision++;
		CancellationTokenSource cancellationTokenSource = mUOSJoinCancellation;
		mUOSJoinCancellation = null;
		cancellationTokenSource?.Cancel();
	}

	internal void BeginSteamLobbyJoin(bool simplifiedChinese)
	{
		CancelPendingEdgegapSession();
		CancelPendingSteamRoomCreation();
		CancelPendingSteamJoin();
		CancelPendingUOSRoomCreation();
		CancelPendingUOSJoin();
		EndCheckTimeOut();
		GameRoot.Inst.NetworkType = ENetworkType.Steam;
		BeginNetworkJoin(ENetworkType.Steam, simplifiedChinese);
		StartCheckTimeOut();
	}

	private void CancelPendingSteamRoomCreation()
	{
		mSteamFallbackHostCreation = false;
		if (MonoSingletonT<SteamLobbyManager>.IsSingletonActive())
		{
			MonoSingletonT<SteamLobbyManager>.Instance.CancelPendingCreation();
		}
	}

	private void CancelPendingSteamJoin()
	{
		if (MonoSingletonT<SteamLobbyManager>.IsSingletonActive())
		{
			MonoSingletonT<SteamLobbyManager>.Instance.CancelPendingJoin();
		}
	}

	public void StartSteamClient(string hostSteamId, int joinVersion)
	{
		if (!IsClientJoinPending(joinVersion) || GameRoot.Inst.NetworkType != ENetworkType.Steam || NetworkClient.active || NetworkServer.active)
		{
			return;
		}
		CancelPendingSteamRoomCreation();
		CancelPendingUOSRoomCreation();
		CancelPendingUOSJoin();
		try
		{
			if (DebugUtil.IsLogEnabled)
			{
				DebugUtil.LogI("[Steam]启动Steam客户端，目标地址: " + hostSteamId);
			}
			InitTransportPort();
			StartLocalClient(hostSteamId);
			GameRoot.Inst.LoadingUI.SafeSetActive(active: true);
		}
		catch (Exception ex)
		{
			DebugUtil.LogE("[Steam]Steam客户端启动失败: " + ex.Message);
			RecordNetworkJoinResult(GetNetworkJoinFailure(ex), GetJoinExceptionDetail(ex));
			EndCheckTimeOut();
			ShowLobbyErrorTip(SingletonT<LocalizationMgr>.Instance.GetText((ex is TimeoutException) ? "RoomError_ConnectionTimeout" : "RoomError_ConnectionFailed"));
		}
	}

	private void StartLocalClient(string address)
	{
		if (NetworkClient.active || NetworkServer.active)
		{
			UnityEngine.Debug.LogError($"[NetManager][StartLocalClient]失败 NetworkClient.isConnected：{NetworkClient.isConnected}");
			return;
		}
		NetRuntime.ApplyNetworkTickRate();
		StartCheckTimeOut(GameRoot.Inst.NetworkType == ENetworkType.Edgegap);
		mRoomKickTipShown = false;
		MonoSingletonT<RoomManager>.Instance.InitClient();
		RegisterClientMessages();
		string text = (string.IsNullOrEmpty(address) ? "localhost" : address);
		NetworkClient.Connect(text);
		if (!NetworkClient.active)
		{
			RecordNetworkJoinResult(SteamNetworkStat.JoinOtherFailed, JoinFailureDetail.ClientStateFailed);
			return;
		}
		mCurNetWorkMode = ENetworkManagerMode.Client;
		if (DebugUtil.IsLogEnabled)
		{
			DebugUtil.LogI("初始化客户端..address:" + address + ",networkAddress:" + text, DebugUtil.Green);
		}
	}

	private void RegisterClientMessages()
	{
		NetworkClient.OnConnectedEvent = OnClientConnectInternal;
		NetworkClient.OnDisconnectedEvent = OnClientDisconnectInternal;
		NetworkClient.OnErrorEvent = OnClientError;
		NetworkClient.OnTransportExceptionEvent = OnClientTransportException;
	}

	private void UnRegisterClientMessages()
	{
		NetworkClient.OnConnectedEvent = null;
		NetworkClient.OnDisconnectedEvent = null;
		NetworkClient.OnErrorEvent = null;
		NetworkClient.OnTransportExceptionEvent = null;
	}

	private void OnClientConnectInternal()
	{
		if (GameRoot.Inst.NetworkType == ENetworkType.Edgegap && !IsHost())
		{
			SendEdgegapAdmission();
		}
		else
		{
			CompleteAuthenticatedClientConnect();
		}
	}

	private void CompleteAuthenticatedClientConnect()
	{
		if (!BeginClientLogin(NetworkClient.connection))
		{
			NetworkClient.Disconnect();
			return;
		}
		NetworkClient.connection.isAuthenticated = true;
		if (GameRoot.Inst.NetworkType != ENetworkType.Steam && !NetworkClient.ready)
		{
			NetworkClient.Ready();
		}
		if (MonoSingletonT<RoomManager>.Instance.GetLoginMessageHandler().IsLogined)
		{
			DebugUtil.LogE("客户端已经登录");
			return;
		}
		mNetworkAwaitingHostReply = !IsHost();
		MonoSingletonT<RoomManager>.Instance.GetLoginMessageHandler().SendLoginRequest();
		DebugUtil.LogI("客户端连接成功");
	}

	private void OnClientDisconnectInternal()
	{
		EdgegapSession edgegapSession = mEdgegapSession;
		ConnectionState? connectionState = edgegapSession?.RelayFailure;
		bool timedOut = mClientConnectionTimedOut || connectionState == ConnectionState.SessionTimeout;
		SteamNetworkStat networkDisconnectReason = GetNetworkDisconnectReason(connectionState);
		Exception ex = edgegapSession?.DisconnectError;
		CloseEdgegapSession();
		MonoSingletonT<RoomManager>.Instance.GetLoginMessageHandler()?.CancelClientRoomAuthentication();
		if (MonoSingletonT<VoiceManager>.IsSingletonActive())
		{
			MonoSingletonT<VoiceManager>.Instance.LeaveRoom();
		}
		EndCheckTimeOut();
		UOSJoinCode = string.Empty;
		DebugUtil.LogI("OnClientDisconnectInternal");
		bool flag = MonoSingletonT<RoomManager>.IsSingletonActive() && (MonoSingletonT<RoomManager>.Instance.GetRoomMessageHandler()?.IsLeavingRoom ?? false);
		if ((mRoomKickTipShown || mJoinFailureHandled) | flag)
		{
			return;
		}
		if (ex != null)
		{
			RecordNetworkJoinResult(GetNetworkJoinFailure(ex), GetJoinExceptionDetail(ex));
		}
		RecordNetworkDisconnectResult(networkDisconnectReason);
		bool num = SceneHelper.CurSceneIsLogin();
		string clientDisconnectTipKey = GetClientDisconnectTipKey(num, timedOut);
		string text = ((edgegapSession != null && !edgegapSession.IsHost) ? edgegapSession.ClientDisconnectMessage(clientDisconnectTipKey) : SingletonT<LocalizationMgr>.Instance.GetText(clientDisconnectTipKey));
		if (num)
		{
			if (!MonoSingletonT<SceneManager>.Instance.IsHandlingLoadFailure)
			{
				ShowLobbyErrorTip(text);
			}
		}
		else
		{
			ShowDisconnectPopup(text);
		}
	}

	internal static string GetClientDisconnectTipKey(bool atLogin, bool timedOut)
	{
		if (!atLogin)
		{
			return "ClientDisconnect_Tip";
		}
		if (!timedOut)
		{
			return "RoomError_ConnectionFailed";
		}
		return "RoomError_ConnectionTimeout";
	}

	public async UniTask ShowRoomKickTipAsync(bool isRejoin)
	{
		if (IsHost() || mRoomKickTipShown)
		{
			return;
		}
		if (isRejoin)
		{
			RecordNetworkJoinResult(SteamNetworkStat.JoinRejected, JoinFailureDetail.AccessDenied);
		}
		else
		{
			mNetworkRoomRegion = SteamNetworkRegion.None;
		}
		mRoomKickTipShown = true;
		EndCheckTimeOut();
		bool recovering = MonoSingletonT<SceneManager>.Instance.IsHandlingLoadFailure;
		if (!recovering)
		{
			GameRoot.Inst.LoadingUI.SafeSetActive(active: false);
		}
		await ShutDownClient();
		mCurNetWorkMode = ENetworkManagerMode.Offline;
		if (recovering || MonoSingletonT<SceneManager>.Instance.IsHandlingLoadFailure)
		{
			return;
		}
		if (SceneHelper.CurSceneIsLogin())
		{
			await SingletonT<UIManager>.Instance.ShowUI(EUIWindowType.Login);
			if (MonoSingletonT<SceneManager>.Instance.IsHandlingLoadFailure)
			{
				return;
			}
		}
		UIWindow uIWindow = await SingletonT<UIManager>.Instance.ShowUI(EUIWindowType.CommonPopup);
		if (!MonoSingletonT<SceneManager>.Instance.IsHandlingLoadFailure && uIWindow is UICommonPopupView uICommonPopupView)
		{
			string text = (isRejoin ? "UI_RoomSettting_P_KickTip2" : "UI_RoomSettting_P_KickTip");
			uICommonPopupView.SetInfo(SingletonT<LocalizationMgr>.Instance.GetText(text), SingletonT<LocalizationMgr>.Instance.GetText(text + "_Sure1"), SingletonT<LocalizationMgr>.Instance.GetText(text + "_Sure2"), OnRoomKickConfirmed, OnRoomKickConfirmed);
		}
	}

	private async void OnRoomKickConfirmed()
	{
		SingletonT<UIManager>.Instance.CloseUI(EUIWindowType.CommonPopup);
		if (SceneHelper.CurSceneIsLogin())
		{
			await SingletonT<UIManager>.Instance.ShowUI(EUIWindowType.Login);
			GameRoot.Inst.LoadingUI.SafeSetActive(active: false);
		}
		else
		{
			MonoSingletonT<SceneManager>.Instance.ChangeScene(1001);
		}
	}

	public void ShowClientQuiteTip()
	{
		if (!mRoomKickTipShown && !mJoinFailureHandled)
		{
			RecordNetworkRoomEnd(SteamNetworkStat.DropNormalEnd);
			RecordNetworkJoinResult(SteamNetworkStat.JoinRejected, JoinFailureDetail.RoomUnavailable);
			mJoinFailureHandled = true;
			ShowDisconnectPopup(SingletonT<LocalizationMgr>.Instance.GetText("RoomError_HostLeft"));
		}
	}

	private void ShowDisconnectPopup(string message)
	{
		if (!MonoSingletonT<SceneManager>.Instance.IsHandlingLoadFailure)
		{
			GameUtility.ShowCommonConfirmPop(message, SingletonT<LocalizationMgr>.Instance.GetText("CanNotConnectTipsConfirmButton1"), SingletonT<LocalizationMgr>.Instance.GetText("CanNotConnectTipsConfirmButton2"), OnSureCallBackToLogin, OnSureCallBackToLogin);
		}
	}

	private void OnSureCallBackToLogin()
	{
		MonoSingletonT<SceneManager>.Instance.ChangeScene(1001);
	}

	private void OnClientTransportException(Exception obj)
	{
		mNetworkTransportError = true;
		mNetworkTransportTimedOut |= obj is TimeoutException;
		mClientConnectionTimedOut |= obj is TimeoutException;
		DebugUtil.LogE($"[Server]OnClientTransportException TransportError :{obj}");
	}

	private void OnClientError(TransportError arg1, string arg2)
	{
		mNetworkTransportError |= arg1 != TransportError.ConnectionClosed;
		mNetworkTransportTimedOut |= arg1 == TransportError.Timeout;
		mClientConnectionTimedOut |= arg1 == TransportError.Timeout;
		EdgegapSession edgegapSession = mEdgegapSession;
		if (edgegapSession != null && !edgegapSession.IsHost && edgegapSession.Transport != null && edgegapSession.Transport == Transport.active)
		{
			edgegapSession.ClientTransportError = (Enum)(((object)edgegapSession.RelayFailure) ?? ((object)arg1));
		}
		DebugUtil.LogE($"[Server]OnClientError TransportError :{arg1},{arg2}");
	}

	protected override void OnUpdate(float iDt)
	{
		base.OnUpdate(iDt);
		CheckNetTimeOut();
		CheckServerLoginTimeouts();
	}

	public void OnSteamLobbyJoinFailed(string content, int joinVersion)
	{
		OnSteamLobbyJoinFailed(content, joinVersion, rejected: false);
	}

	internal void OnSteamLobbyJoinFailed(string content, int joinVersion, bool rejected, JoinFailureDetail detail = JoinFailureDetail.Unknown)
	{
		if (GameRoot.Inst.NetworkType == ENetworkType.Steam && TryEndClientJoin(joinVersion))
		{
			RecordNetworkJoinResult(rejected ? SteamNetworkStat.JoinRejected : SteamNetworkStat.JoinOtherFailed, detail);
			ShowLobbyErrorTip(content);
		}
	}

	private void HandleClientJoinTimeout()
	{
		UnityEngine.Debug.LogWarning($"[NetManager]建连和等待登录结果合计超过 {mClientJoinTimeoutSeconds:0} 秒，退出当前加入流程。");
		UOSJoinCode = string.Empty;
		CancelPendingUOSJoin();
		mCurNetWorkMode = ENetworkManagerMode.Offline;
		EdgegapSession edgegapSession = mEdgegapSession;
		string content = ((edgegapSession != null && !edgegapSession.IsHost) ? mEdgegapSession.ClientDisconnectMessage("RoomError_ConnectionTimeout") : SingletonT<LocalizationMgr>.Instance.GetText("RoomError_ConnectionTimeout"));
		ShutDownClient().Forget();
		ShowLobbyErrorTip(content);
	}

	public void ShowLobbyErrorTip(string content)
	{
		if (!TryShowSteamFallbackHostError(content))
		{
			GameRoot.Inst.LoadingUI.SafeSetActive(active: false);
			GameUtility.ShowCommonConfirmPop(content, SingletonT<LocalizationMgr>.Instance.GetText("CanNotConnectTipsConfirmButton1"), SingletonT<LocalizationMgr>.Instance.GetText("CanNotConnectTipsConfirmButton2"), OnSureCallBack, OnSureCallBack);
		}
	}

	private async void OnSureCallBack()
	{
		SingletonT<UIManager>.Instance.CloseUI(EUIWindowType.CommonPopup);
		await SingletonT<UIManager>.Instance.ShowUI(EUIWindowType.Login);
		GameRoot.Inst.LoadingUI.SafeSetActive(active: false);
	}

	public double GetLocalRttMs()
	{
		return NetworkTime.GetClientProbeStats().RttMs;
	}

	private void SendEdgegapAdmission()
	{
		EdgegapSession edgegapSession = mEdgegapSession;
		try
		{
			if (edgegapSession == null || edgegapSession.IsHost || edgegapSession.ClientAdmitted || edgegapSession.Transport == null || !edgegapSession.Transport.ClientAuthenticated)
			{
				throw new InvalidOperationException();
			}
			RequireEdgegapSession(edgegapSession);
			NetworkClient.connection.isAuthenticated = false;
			edgegapSession.AdmissionSent = true;
			NetworkClient.Send(new EdgegapAdmissionMessage
			{
				Proof = edgegapSession.Grant.AdmissionProof,
				Confirmation = edgegapSession.SignConfirmation("commitAdmission")
			});
		}
		catch (Exception ex)
		{
			LogEdgegapFailure("提交准入", ex);
			if (edgegapSession != null && ex is EdgegapApiException disconnectError)
			{
				edgegapSession.DisconnectError = disconnectError;
			}
			else if (edgegapSession != null && !edgegapSession.IsHost && !edgegapSession.Token.IsCancellationRequested)
			{
				RememberJoinFailureDetail(GetJoinExceptionDetail(ex));
			}
			NetworkClient.Disconnect();
		}
	}

	private void OnEdgegapAdmission(NetworkConnectionToClient connection, EdgegapAdmissionMessage message)
	{
		EdgegapSession edgegapSession = mEdgegapSession;
		if (edgegapSession == null || !edgegapSession.IsHost || connection.isAuthenticated || string.IsNullOrEmpty(message.Proof) || message.Proof.Length > 8192 || string.IsNullOrEmpty(message.Confirmation) || message.Confirmation.Length > 4096 || !edgegapSession.Verifying.Add(connection))
		{
			connection.Disconnect();
		}
		else
		{
			CommitEdgegapConnectionAsync(edgegapSession, connection, message).Forget();
		}
	}

	private async UniTask CommitEdgegapConnectionAsync(EdgegapSession session, NetworkConnectionToClient connection, EdgegapAdmissionMessage message)
	{
		string admissionId = null;
		bool committed = false;
		bool ownsPendingCommit = false;
		try
		{
			RequireEdgegapSession(session);
			using (CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(session.Token))
			{
				using (timeout.CancelAfterSlim(TimeSpan.FromSeconds(15.0), DelayType.Realtime))
				{
					await UniTask.WaitUntil(() => session.Ready, PlayerLoopTiming.Update, timeout.Token);
				}
			}
			RequireEdgegapSession(session);
			if (!NetworkServer.connections.TryGetValue(connection.connectionId, out var value) || value != connection || !session.Verifying.Contains(connection) || !session.Transport.TryGetPeerKeyThumbprint(connection.connectionId, out var thumbprint))
			{
				throw new InvalidOperationException();
			}
			JSONObject claims = session.Verifier.VerifyAdmission(message.Proof, session.RoomId, session.Generation, "Player", thumbprint, session.HostThumbprint);
			admissionId = EdgegapJson.String(claims, "admissionId");
			if (session.DeniedAdmissions.Contains(admissionId) || MonoSingletonT<RoomManager>.Instance.IsPlayerKicked(EdgegapJson.String(claims, "steamId")))
			{
				throw new InvalidOperationException();
			}
			if (session.PendingCommits.Count >= 8 || !session.PendingCommits.Add(admissionId))
			{
				throw new InvalidOperationException();
			}
			ownsPendingCommit = true;
			string steamId = EdgegapJson.String(claims, "steamId");
			await WriteEdgegapMembershipAsync(session, GetReceipt);
			committed = true;
			RequireEdgegapSession(session);
			if (!NetworkServer.connections.TryGetValue(connection.connectionId, out var value2) || value2 != connection || !session.Verifying.Contains(connection) || session.DeniedAdmissions.Contains(admissionId))
			{
				throw new InvalidOperationException();
			}
			session.Members.Add(connection, claims);
			connection.isAuthenticated = true;
			connection.Send(new EdgegapAdmissionAccepted
			{
				RoomId = session.RoomId,
				Generation = session.Generation,
				AdmissionId = admissionId
			});
			async UniTask<JSONObject> GetReceipt(string key)
			{
				JSONObject jSONObject = await session.Api.CommitAsync(session.RoomId, session.Generation, admissionId, message.Confirmation, session.Token, key);
				if (EdgegapJson.String(jSONObject, "steamId") != steamId || EdgegapJson.String(jSONObject, "admissionId") != admissionId || EdgegapJson.String(jSONObject, "state") != "Connected")
				{
					throw new EdgegapApiException("INVALID_RESPONSE", 0L);
				}
				return jSONObject;
			}
		}
		catch (Exception exception)
		{
			LogEdgegapFailure("验证玩家", exception);
			connection.isAuthenticated = false;
			if (committed)
			{
				session.Members.Remove(connection);
			}
			if (mEdgegapSession == session && NetworkServer.connections.TryGetValue(connection.connectionId, out var value3) && value3 == connection)
			{
				connection.Disconnect();
			}
			if (committed && mEdgegapSession == session && !session.Token.IsCancellationRequested)
			{
				ReleaseEdgegapMemberAsync(session, admissionId, "Disconnect").Forget();
			}
		}
		finally
		{
			if (ownsPendingCommit)
			{
				session.PendingCommits.Remove(admissionId);
			}
			session.Verifying.Remove(connection);
		}
	}

	private async UniTask<JSONObject> WriteEdgegapMembershipAsync(EdgegapSession session, Func<string, UniTask<JSONObject>> write)
	{
		string key = Guid.NewGuid().ToString("N");
		int delayMs = 1000;
		while (true)
		{
			RequireEdgegapSession(session);
			try
			{
				return await write(key);
			}
			catch (Exception ex) when (CanRetryEdgegapMembership(ex))
			{
				await UniTask.Delay(delayMs, DelayType.Realtime, PlayerLoopTiming.Update, session.Token);
				delayMs = Math.Min(delayMs * 2, 15000);
			}
		}
	}

	private static bool CanRetryEdgegapMembership(Exception error)
	{
		if (error is SteamWebApiTicketException ex)
		{
			return ex.IsTransient;
		}
		if (error is TimeoutException)
		{
			return true;
		}
		if (error is EdgegapApiException ex2)
		{
			if (ex2.StatusCode < 500 && ex2.StatusCode != 408 && ex2.StatusCode != 429)
			{
				string code = ex2.Code;
				int num;
				switch (code)
				{
				default:
					num = ((!(code == "STEAM_TICKET_REJECTED")) ? 1 : 0);
					break;
				case "BACKEND_UNREACHABLE":
				case "REQUEST_TIMEOUT":
				case "INVALID_RESPONSE":
				case "RESPONSE_TOO_LARGE":
				case "INVALID_API_SESSION":
				case "STEAM_UNAVAILABLE":
					num = 0;
					break;
				}
				return num == 0;
			}
			return true;
		}
		return false;
	}

	private void OnEdgegapAdmissionAccepted(EdgegapAdmissionAccepted message)
	{
		EdgegapSession edgegapSession = mEdgegapSession;
		if (edgegapSession == null || edgegapSession.IsHost || !edgegapSession.AdmissionSent || edgegapSession.ClientAdmitted || edgegapSession.Token.IsCancellationRequested || message.RoomId != edgegapSession.RoomId || message.Generation != edgegapSession.Generation || message.AdmissionId != edgegapSession.AdmissionId || edgegapSession.Transport == null || !edgegapSession.Transport.ClientAuthenticated)
		{
			if (edgegapSession != null && !edgegapSession.IsHost && !edgegapSession.Token.IsCancellationRequested)
			{
				RememberJoinFailureDetail(JoinFailureDetail.ClientStateFailed);
			}
			NetworkClient.Disconnect();
			return;
		}
		try
		{
			RequireEdgegapSession(edgegapSession);
		}
		catch (OperationCanceledException)
		{
			NetworkClient.Disconnect();
			return;
		}
		edgegapSession.ClientAdmitted = true;
		edgegapSession.Ready = true;
		CompleteAuthenticatedClientConnect();
		RefreshEdgegapInviteAsync(edgegapSession).Forget();
	}

	public bool TryGetEdgegapIdentity(NetworkConnectionToClient connection, out string steamId)
	{
		steamId = null;
		EdgegapSession edgegapSession = mEdgegapSession;
		if (edgegapSession == null || !edgegapSession.Ready || edgegapSession.Token.IsCancellationRequested || connection == null)
		{
			return false;
		}
		if (edgegapSession.IsHost && connection == NetworkServer.localConnection)
		{
			steamId = edgegapSession.SteamId;
			return true;
		}
		if (connection.isAuthenticated && edgegapSession.Members.TryGetValue(connection, out var value) && !edgegapSession.DeniedAdmissions.Contains(EdgegapJson.String(value, "admissionId")))
		{
			steamId = EdgegapJson.String(value, "steamId");
			return true;
		}
		return false;
	}

	public bool CanUseEdgegapVoice(NetworkConnection connection)
	{
		if (GameRoot.Inst == null || GameRoot.Inst.NetworkType != ENetworkType.Edgegap)
		{
			return true;
		}
		if (!EdgegapVoiceReady || connection == null)
		{
			return false;
		}
		if (!IsHost())
		{
			return connection == NetworkClient.connection;
		}
		NetworkConnectionToClient networkConnectionToClient = ((connection == NetworkClient.connection) ? NetworkServer.localConnection : (connection as NetworkConnectionToClient));
		if (TryGetEdgegapIdentity(networkConnectionToClient, out var _) && MonoSingletonT<RoomManager>.Instance.CurrentRoom != null)
		{
			return MonoSingletonT<RoomManager>.Instance.CurrentRoom.GetPlayerUIDByConnection(networkConnectionToClient) != 0;
		}
		return false;
	}

	public void KickEdgegapConnection(NetworkConnectionToClient connection)
	{
		EdgegapSession edgegapSession = mEdgegapSession;
		if (edgegapSession != null && edgegapSession.IsHost && connection != null && edgegapSession.Members.TryGetValue(connection, out var value))
		{
			string text = EdgegapJson.String(value, "admissionId");
			edgegapSession.DeniedAdmissions.Add(text);
			edgegapSession.Members.Remove(connection);
			connection.isAuthenticated = false;
			connection.isReady = false;
			MonoSingletonT<RoomManager>.Instance.ForgetRoomVoiceConnection(connection);
			edgegapSession.Transport.SuppressServerApplicationReceive(connection.connectionId);
			DisconnectDeniedEdgegapConnectionAsync(edgegapSession, connection).Forget();
			ReleaseEdgegapMemberAsync(edgegapSession, text, "Kick").Forget();
		}
	}

	private async UniTask DisconnectDeniedEdgegapConnectionAsync(EdgegapSession session, NetworkConnectionToClient connection)
	{
		try
		{
			await UniTask.Delay(3000, DelayType.Realtime, PlayerLoopTiming.Update, session.Token);
			if (mEdgegapSession == session && NetworkServer.connections.TryGetValue(connection.connectionId, out var value) && value == connection)
			{
				connection.Disconnect();
			}
		}
		catch (OperationCanceledException)
		{
		}
	}

	private void ForgetEdgegapConnection(NetworkConnectionToClient connection)
	{
		EdgegapSession edgegapSession = mEdgegapSession;
		edgegapSession?.Verifying.Remove(connection);
		if (edgegapSession != null && edgegapSession.Members.TryGetValue(connection, out var value))
		{
			edgegapSession.Members.Remove(connection);
			edgegapSession.DeniedAdmissions.Add(EdgegapJson.String(value, "admissionId"));
			ReleaseEdgegapMemberAsync(edgegapSession, EdgegapJson.String(value, "admissionId"), "Disconnect").Forget();
		}
	}

	private async UniTask RefreshEdgegapInviteAsync(EdgegapSession session)
	{
		try
		{
			if (mEdgegapSession == session)
			{
				await GetEdgegapShareCodeAsync();
			}
		}
		catch (OperationCanceledException)
		{
		}
		catch (Exception exception)
		{
			LogEdgegapFailure("预取邀请", exception);
		}
	}

	private EdgegapSession BeginEdgegapSession(bool isHost, CancellationToken cancellationToken)
	{
		if (!IsEdgegapConfigured)
		{
			throw new InvalidOperationException("请先配置海外大厅地址 EDGEGAP_LOBBY_URL。");
		}
		if (!SteamManager.Initialized)
		{
			throw new EdgegapApiException("STEAM_NOT_INITIALIZED", 0L);
		}
		CancelPendingEdgegapSession();
		EdgegapApiClient api = EdgegapApiClient.CreateForGame(EdgegapBaseUrl, mEdgegapTicketIdentity);
		CancellationTokenSource cancellationTokenSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, this.GetCancellationTokenOnDestroy());
		return mEdgegapSession = new EdgegapSession
		{
			Api = api,
			Key = EdgegapConnectionKey.Create(),
			Lifetime = cancellationTokenSource,
			Token = cancellationTokenSource.Token,
			IsHost = isHost,
			AccountSteamId = SteamUser.GetSteamID().m_SteamID
		};
	}

	private void RequireEdgegapSession(EdgegapSession session)
	{
		session.Token.ThrowIfCancellationRequested();
		if (mEdgegapSession == session && GameRoot.Inst.NetworkType == ENetworkType.Edgegap)
		{
			if (SteamManager.Initialized && SteamUser.GetSteamID().m_SteamID == session.AccountSteamId && (session.SteamId == null || session.Api.ExpectedActorId(session.AccountSteamId) == session.SteamId))
			{
				return;
			}
			if (!session.IsHost && !session.InitializationFinished)
			{
				throw new EdgegapApiException("STEAM_SESSION_CHANGED", 0L);
			}
		}
		StopInvalidEdgegapSession(session);
		throw new OperationCanceledException();
	}

	private void StopInvalidEdgegapSession(EdgegapSession session)
	{
		if (mEdgegapSession != session)
		{
			return;
		}
		CloseEdgegapSession();
		if (!session.InitializationFinished)
		{
			StopEdgegapStartupTransport(session);
		}
		else if (session.Transport != null && Transport.active == session.Transport)
		{
			NetworkClient.Disconnect();
			if (NetworkServer.active)
			{
				NetworkServer.DisconnectAll();
				NetworkServer.Shutdown();
			}
		}
	}

	private async UniTask<bool> StartEdgegapHostAsync()
	{
		EdgegapSession session = null;
		try
		{
			session = BeginEdgegapSession(isHost: true, default);
			await session.Api.AuthenticateForNewRoomAsync(session.Token);
			RequireEdgegapSession(session);
			session.SteamId = session.Api.SteamId;
			EdgegapSession edgegapSession = session;
			edgegapSession.Verifier = new EdgegapProofVerifier(await session.Api.GetJwksAsync(session.Token), "school-edgegap", "school-edgegap-game", () => session.Api.ServerUnixMilliseconds / 1000);
			JSONObject node = await session.Api.CreateRoomAsync(RoomName, IsPrivateRoom ? "Private" : "Public", MonoSingletonT<RoomManager>.Instance.PlayerLimit, "9", session.Key, session.Token);
			session.RoomId = EdgegapJson.String(node, "roomId");
			session.Generation = EdgegapJson.String(node, "generation");
			RequireEdgegapSession(session);
			await ReadEdgegapGrantAsync(session, EdgegapJson.String(node, "operationId"));
			ConfigureEdgegapTransport(session);
			NetworkServer.RegisterHandler<EdgegapAdmissionMessage>(OnEdgegapAdmission, requireAuthentication: false);
			mCurNetWorkMode = ENetworkManagerMode.Host;
			StartServer();
			await WaitForEdgegapRelayAsync(session);
			JSONObject jSONObject = await session.Api.GetRoomAsync(session.RoomId, session.Token);
			RequireEdgegapSession(session);
			if (!StartLocalHost())
			{
				throw new InvalidOperationException("无法启动本地房间。");
			}
			JSONObject jSONObject2 = await session.Api.ReadyAsync(session.RoomId, session.Generation, EdgegapJson.Integer(jSONObject["room"], "version", 0L), session.SignConfirmation("hostReady"), session.Token);
			RequireEdgegapSession(session);
			session.Version = EdgegapJson.Integer(jSONObject2["room"], "version", 0L);
			session.ShareCode = EdgegapJson.String(jSONObject2, "shareCode");
			session.Ready = true;
			session.ClientAdmitted = true;
			InitializeEdgegapHeartbeat(session, jSONObject2);
			RunEdgegapHeartbeatAsync(session).Forget();
			WatchEdgegapLeaseAsync(session).Forget();
			session.InitializationFinished = true;
			return true;
		}
		catch (Exception ex)
		{
			SetNetworkHostFailure(ex);
			if (session != null)
			{
				session.InitializationFinished = true;
			}
			if (CanFallbackEdgegapHostToSteam(session, ex))
			{
				return await StartSteamHostAfterEdgegapFailureAsync(session, ex);
			}
			FailEdgegapStartup(session, ex, restoreGlobalHostSelection: true);
			return false;
		}
	}

	public UniTask<bool> JoinEdgegapRoomAsync(string locator, CancellationToken cancellationToken = default(CancellationToken))
	{
		return JoinEdgegapRoomAsync(locator, cancellationToken, UsesSimplifiedChinese);
	}

	internal async UniTask<bool> JoinEdgegapRoomAsync(string locator, CancellationToken cancellationToken, bool simplifiedChinese)
	{
		if (cancellationToken.IsCancellationRequested || NetworkServer.active || NetworkClient.active || GameRoot.Inst.NetworkType != ENetworkType.Edgegap)
		{
			return false;
		}
		EdgegapSession session = null;
		try
		{
			CancelPendingSteamRoomCreation();
			CancelPendingSteamJoin();
			CancelPendingUOSRoomCreation();
			CancelPendingUOSJoin();
			EndCheckTimeOut();
			BeginNetworkJoin(ENetworkType.Edgegap, simplifiedChinese);
			session = BeginEdgegapSession(isHost: false, cancellationToken);
			await session.Api.AuthenticateForNewRoomAsync(session.Token);
			RequireEdgegapSession(session);
			session.SteamId = session.Api.SteamId;
			EdgegapSession edgegapSession = session;
			edgegapSession.Verifier = new EdgegapProofVerifier(await session.Api.GetJwksAsync(session.Token), "school-edgegap", "school-edgegap-game", () => session.Api.ServerUnixMilliseconds / 1000);
			string shareCode = (EdgegapRoomInvite.IsValidShareCode(locator) ? locator : null);
			JSONObject jSONObject = ((shareCode == null) ? (await session.Api.GetRoomAsync(locator, session.Token)) : (await session.Api.ResolveAsync(shareCode, null, session.Token)));
			JSONObject jSONObject2 = jSONObject;
			JSONNode node = ((shareCode != null) ? jSONObject2 : jSONObject2["room"]);
			session.RoomId = EdgegapJson.String(node, "roomId");
			session.Generation = EdgegapJson.String(node, "generation");
			session.Verifier.VerifyDescriptor(EdgegapJson.String(jSONObject2, "roomDescriptor"), session.RoomId, session.Generation, "9");
			RequireEdgegapSession(session);
			JSONObject node2 = await AdmitOrRecoverEdgegapSeatAsync(session, shareCode);
			session.AdmissionId = EdgegapJson.String(node2, "admissionId");
			RequireEdgegapSession(session);
			await ReadEdgegapGrantAsync(session, EdgegapJson.String(node2, "operationId"));
			ConfigureEdgegapTransport(session);
			NetworkClient.RegisterHandler<EdgegapAdmissionAccepted>(OnEdgegapAdmissionAccepted, requireAuthentication: false);
			StartEdgegapClient(session);
			return true;
		}
		catch (Exception ex)
		{
			if (mEdgegapSession == session)
			{
				if (cancellationToken.IsCancellationRequested || (session?.Token.IsCancellationRequested ?? false) || ex is OperationCanceledException)
				{
					CancelNetworkJoin();
				}
				else
				{
					RecordNetworkJoinResult(GetNetworkJoinFailure(ex), GetJoinExceptionDetail(ex));
				}
			}
			if (session != null)
			{
				session.InitializationFinished = true;
			}
			FailEdgegapStartup(session, ex);
			return false;
		}
	}

	private async UniTask<JSONObject> AdmitOrRecoverEdgegapSeatAsync(EdgegapSession session, string shareCode)
	{
		HashSet<(string RoomId, string Generation, string AdmissionId)> handled = null;
		System.Runtime.CompilerServices.Unsafe.SkipInit(out int num);
		string code = default;
		while (true)
		{
			RequireEdgegapSession(session);
			try
			{
				return await session.Api.AdmitAsync(session.RoomId, session.Generation, "9", session.Key, shareCode, null, session.Token);
			}
			catch (EdgegapApiException ex) when (((Func<bool>)delegate
			{
				// Could not convert BlockContainer to single expression
				if (ex.StatusCode == 409)
				{
					code = ex.Code;
					num = ((code == "PLAYER_ROOM_EXISTS" || code == "ALREADY_CONNECTED" || code == "ADMISSION_EXISTS") ? 1 : 0);
				}
				else
				{
					num = 0;
				}
				return num != 0;
			}).Invoke())
			{
				if (handled == null)
				{
					handled = new HashSet<(string, string, string)>();
				}
				if (handled.Count >= 8)
				{
					throw;
				}
				(string RoomId, string Generation, string AdmissionId) seat = await FindBlockingEdgegapSeatAsync(session, ex);
				RequireEdgegapSession(session);
				if (!handled.Add(seat))
				{
					throw;
				}
				await ConfirmEdgegapSeatReleaseAsync(session, ex, seat.RoomId);
				JSONObject node = await session.Api.ReleaseMyAdmissionAsync(seat.RoomId, seat.Generation, seat.AdmissionId, session.Token);
				RequireEdgegapSession(session);
				code = EdgegapJson.String(node, "outcome", 16);
				if (!(code == "Released") && !(code == "Inactive"))
				{
					throw new EdgegapApiException("INVALID_RESPONSE", 0L);
				}
			}
		}
	}

	private async UniTask<(string RoomId, string Generation, string AdmissionId)> FindBlockingEdgegapSeatAsync(EdgegapSession session, EdgegapApiException conflict)
	{
		JSONObject jSONObject;
		try
		{
			jSONObject = await session.Api.GetMyAdmissionAsync(session.Token);
		}
		catch (EdgegapApiException ex) when (ex.StatusCode == 404)
		{
			throw conflict;
		}
		RequireEdgegapSession(session);
		JSONObject seat = jSONObject["admission"] as JSONObject;
		bool flag = conflict.Code != "PLAYER_ROOM_EXISTS";
		string selectedRoom = null;
		string selectedGeneration = null;
		if (jSONObject["recoverableRooms"] is JSONArray jSONArray)
		{
			bool flag2 = false;
			foreach (JSONNode value in jSONArray.Values)
			{
				string text = EdgegapJson.String(value, "roomId", 64);
				string text2 = EdgegapJson.String(value, "generation", 64);
				if (text == session.RoomId && text2 == session.Generation)
				{
					flag2 = true;
				}
				else if (text != session.RoomId && selectedRoom == null)
				{
					selectedRoom = text;
					selectedGeneration = text2;
				}
			}
			if (flag && !flag2)
			{
				throw conflict;
			}
		}
		if ((selectedRoom == null) & flag)
		{
			selectedRoom = session.RoomId;
			selectedGeneration = session.Generation;
		}
		bool flag3 = selectedRoom != null && seat != null && seat["roomId"].Value == selectedRoom && seat["generation"].Value == selectedGeneration;
		if (selectedRoom != null && (flag || !flag3))
		{
			try
			{
				seat = (await session.Api.GetMyAdmissionAsync(session.Token, selectedRoom, selectedGeneration))["admission"] as JSONObject;
			}
			catch (EdgegapApiException ex2) when (ex2.StatusCode == 400 && ex2.Code == "QUERY_NOT_ALLOWED")
			{
			}
			if (seat == null || EdgegapJson.String(seat, "roomId", 64) != selectedRoom || EdgegapJson.String(seat, "generation", 64) != selectedGeneration)
			{
				throw conflict;
			}
		}
		if (seat == null)
		{
			throw conflict;
		}
		string text3 = EdgegapJson.String(seat, "roomId", 64);
		if (conflict.Code == "PLAYER_ROOM_EXISTS" && text3 == session.RoomId)
		{
			throw conflict;
		}
		return (text3, EdgegapJson.String(seat, "generation", 64), EdgegapJson.String(seat, "admissionId", 64));
	}

	private async UniTask ConfirmEdgegapSeatReleaseAsync(EdgegapSession session, EdgegapApiException conflict, string roomId)
	{
		GameRoot.Inst.LoadingUI.SafeSetActive(active: false);
		UICommonPopupView popup = (await SingletonT<UIManager>.Instance.ShowUI(EUIWindowType.CommonPopup, null, session.Token)) as UICommonPopupView;
		RequireEdgegapSession(session);
		if (popup == null)
		{
			throw conflict;
		}
		bool confirmed = false;
		bool closed = false;
		mEdgegapErrorPopup = popup;
		popup.Closed += OnClosed;
		try
		{
			string text = EdgegapPopupText.Format("RoomError_EdgegapRecoverSeat", conflict);
			string text2 = Uri.EscapeDataString(roomId);
			text = (text.Contains("{0}") ? text.Replace("{0}", text2) : (text + "\n" + text2));
			popup.SetInfo(text, SingletonT<LocalizationMgr>.Instance.GetText("UI_Mod_NetworkLeave"), SingletonT<LocalizationMgr>.Instance.GetText("UI_Mod_Cancel"), () =>
			{
				confirmed = true;
			}, null);
			await UniTask.WaitUntil(() => closed, PlayerLoopTiming.Update, session.Token);
		}
		finally
		{
			popup.Closed -= OnClosed;
			if (!closed && (object)mEdgegapErrorPopup == popup)
			{
				mEdgegapErrorPopup = null;
				popup.CloseWindow();
			}
		}
		RequireEdgegapSession(session);
		if (!confirmed)
		{
			using (UILoginView.GlobalHostRetryParam global = new UILoginView.GlobalHostRetryParam())
			{
				await SingletonT<UIManager>.Instance.ShowUI(EUIWindowType.Login, global, session.Token);
			}
			throw new OperationCanceledException();
		}
		SingletonT<UIManager>.Instance.CloseUI(EUIWindowType.Login);
		GameRoot.Inst.LoadingUI.SafeSetActive(active: true);
		void OnClosed()
		{
			closed = true;
			if ((object)mEdgegapErrorPopup == popup)
			{
				mEdgegapErrorPopup = null;
			}
		}
	}

	private void StartEdgegapClient(EdgegapSession session)
	{
		StartLocalClient(session.Grant.RelayAddress);
		RequireEdgegapSession(session);
		if (!NetworkClient.active)
		{
			throw new EdgegapApiException("CLIENT_TRANSPORT_INACTIVE", 0L);
		}
		GameRoot.Inst.LoadingUI.SafeSetActive(active: true);
		session.InitializationFinished = true;
		WatchEdgegapClientSessionAsync(session).Forget();
	}

	private UniTask ReadEdgegapGrantAsync(EdgegapSession session, string operationId)
	{
		return RunEdgegapStartupStageAsync(session, 40, (TimeSpan deadline, CancellationToken token) => PollEdgegapGrantAsync(session, operationId, deadline, token));
	}

	private UniTask WaitForEdgegapRelayAsync(EdgegapSession session)
	{
		return RunEdgegapStartupStageAsync(session, 30, async (TimeSpan deadline, CancellationToken token) =>
		{
			while (true)
			{
				token.ThrowIfCancellationRequested();
				RequireEdgegapSession(session);
				if (session.ReadElapsed() >= deadline)
				{
					break;
				}
				switch (session.Relay.ServerRelayState)
				{
				case ConnectionState.Valid:
					return;
				case ConnectionState.Invalid:
					throw new EdgegapApiException("RELAY_INVALID", 0L);
				case ConnectionState.SessionTimeout:
					throw new EdgegapApiException("RELAY_SESSION_TIMEOUT", 0L);
				case ConnectionState.Error:
					throw new EdgegapApiException("RELAY_ERROR", 0L);
				default:
					await UniTask.Delay(100, DelayType.Realtime, PlayerLoopTiming.Update, token);
					break;
				}
			}
			throw new TimeoutException();
		});
	}

	private async UniTask RunEdgegapStartupStageAsync(EdgegapSession session, int seconds, Func<TimeSpan, CancellationToken, UniTask> stage)
	{
		TimeSpan expiresAt = session.ReadElapsed() + TimeSpan.FromSeconds(seconds);
		using CancellationTokenSource deadline = CancellationTokenSource.CreateLinkedTokenSource(session.Token);
		using (deadline.CancelAfterSlim(TimeSpan.FromSeconds(seconds), DelayType.Realtime))
		{
			try
			{
				await stage(expiresAt, deadline.Token);
				deadline.Token.ThrowIfCancellationRequested();
				RequireEdgegapSession(session);
				if (session.ReadElapsed() >= expiresAt)
				{
					throw new TimeoutException();
				}
			}
			catch (OperationCanceledException) when (deadline.IsCancellationRequested && !session.Token.IsCancellationRequested)
			{
				throw new TimeoutException();
			}
		}
	}

	private async UniTask PollEdgegapGrantAsync(EdgegapSession session, string operationId, TimeSpan deadline, CancellationToken token)
	{
		HashSet<string> discardedProofs = null;
		JSONObject jSONObject;
		string text;
		while (true)
		{
			token.ThrowIfCancellationRequested();
			TimeSpan requestedAt = session.ReadElapsed();
			if (requestedAt >= deadline)
			{
				throw new TimeoutException();
			}
			jSONObject = await session.Api.GetOperationAsync(operationId, token);
			TimeSpan timeSpan = session.ReadElapsed();
			RequireEdgegapSession(session);
			if (timeSpan >= deadline)
			{
				throw new TimeoutException();
			}
			text = EdgegapJson.String(jSONObject, "status");
			if (text == "Succeeded")
			{
				EdgegapGrant edgegapGrant = EdgegapGrant.Parse(jSONObject["grant"]);
				HashSet<string> hashSet = discardedProofs;
				if ((hashSet == null || !hashSet.Contains(edgegapGrant.AdmissionProof)) && TryBindFreshEdgegapGrant(session, edgegapGrant, requestedAt, timeSpan))
				{
					return;
				}
				if (discardedProofs == null)
				{
					discardedProofs = new HashSet<string>(StringComparer.Ordinal);
				}
				discardedProofs.Add(edgegapGrant.AdmissionProof);
			}
			else if (text != "Pending")
			{
				break;
			}
			await UniTask.Delay(1000, DelayType.Realtime, PlayerLoopTiming.Update, token);
		}
		string text2 = ((text == "Failed") ? "ALLOCATION_FAILED" : ((!(text == "OutcomeUnknown")) ? "INVALID_RESPONSE" : "ALLOCATION_OUTCOME_UNKNOWN"));
		string text3 = text2;
		string text4 = (jSONObject["errorCode"].IsString ? jSONObject["errorCode"].Value : null);
		throw new EdgegapApiException(EdgegapApiException.IsValidCode(text4) ? text4 : text3, 0L);
	}

	private bool TryBindFreshEdgegapGrant(EdgegapSession session, EdgegapGrant grant, TimeSpan requestedAt, TimeSpan receivedAt)
	{
		TimeSpan timeSpan = requestedAt + TimeSpan.FromSeconds(10.0);
		if (receivedAt >= timeSpan)
		{
			return false;
		}
		if (grant.RoomId != session.RoomId || grant.Generation != session.Generation || grant.SteamId != session.SteamId || grant.Role != (session.IsHost ? "Host" : "Player"))
		{
			throw new EdgegapApiException("GRANT_BINDING_FAILED", 0L);
		}
		try
		{
			JSONObject jSONObject = session.Verifier.VerifyDescriptor(grant.RoomDescriptor, session.RoomId, session.Generation, "9");
			string thumbprint = EdgegapConnectionKey.GetThumbprint(jSONObject["hostConnectionKey"]);
			JSONObject jSONObject2 = session.Verifier.VerifyAdmission(grant.AdmissionProof, session.RoomId, session.Generation, grant.Role, session.Key.Thumbprint, thumbprint, session.SteamId);
			if (EdgegapJson.String(jSONObject2, "admissionId") != grant.AdmissionId || (session.IsHost && (thumbprint != session.Key.Thumbprint || EdgegapJson.String(jSONObject, "ownerSteamId") != session.SteamId)))
			{
				throw new EdgegapApiException("GRANT_BINDING_FAILED", 0L);
			}
			if (session.ReadElapsed() >= timeSpan)
			{
				return false;
			}
			session.Grant = grant;
			session.AdmissionId = grant.AdmissionId;
			session.HostThumbprint = thumbprint;
			session.SetVerifiedAdmission(jSONObject2, receivedAt);
			return true;
		}
		catch (EdgegapApiException ex) when (ex.Code == "INVALID_PROOF" && session.ReadElapsed() >= timeSpan)
		{
			return false;
		}
	}

	private void ConfigureEdgegapTransport(EdgegapSession session)
	{
		RequireEdgegapSession(session);
		EdgegapKcpTransport edgegapKcpTransport = base.gameObject.GetComponent<EdgegapKcpTransport>() ?? base.gameObject.AddComponent<EdgegapKcpTransport>();
		edgegapKcpTransport.relayGUI = false;
		edgegapKcpTransport.relayAddress = session.Grant.RelayAddress;
		edgegapKcpTransport.relayGameServerPort = session.Grant.RelayPort;
		edgegapKcpTransport.relayGameClientPort = session.Grant.RelayPort;
		edgegapKcpTransport.sessionId = session.Grant.SessionAuthorizationToken;
		edgegapKcpTransport.userId = session.Grant.UserAuthorizationToken;
		EdgegapDtlsTransport edgegapDtlsTransport = (session.Transport = base.gameObject.GetComponent<EdgegapDtlsTransport>() ?? base.gameObject.AddComponent<EdgegapDtlsTransport>());
		session.Relay = edgegapKcpTransport;
		Transport.active = edgegapDtlsTransport;
		edgegapDtlsTransport.Inner = edgegapKcpTransport;
		byte[] privateKeyDer = session.Key.PrivateKeyDer;
		try
		{
			edgegapDtlsTransport.ConfigureIdentity(privateKeyDer, session.Key.PublicKeyDer);
		}
		finally
		{
			Array.Clear(privateKeyDer, 0, privateKeyDer.Length);
		}
		edgegapDtlsTransport.ExpectedServerKeyThumbprint = session.HostThumbprint;
		MonoSingletonT<VoiceManager>.Instance.PrepareSession(ENetworkType.Edgegap, session.RoomId, session.SteamId);
	}

	private void CancelPendingEdgegapSession()
	{
		mSteamFallbackHostCreation = false;
		DismissEdgegapStartupError();
		EdgegapSession edgegapSession = mEdgegapSession;
		if (edgegapSession != null && !edgegapSession.Ready)
		{
			CloseEdgegapSession();
			StopEdgegapStartupTransport(edgegapSession);
		}
	}

	private void CloseEdgegapSession()
	{
		EdgegapSession edgegapSession = mEdgegapSession;
		if (edgegapSession != null)
		{
			mEdgegapSession = null;
			edgegapSession.Ready = false;
			edgegapSession.ClientAdmitted = false;
			edgegapSession.Lifetime.Cancel();
			edgegapSession.Lifetime.Dispose();
			edgegapSession.Members.Clear();
			NetworkClient.UnregisterHandler<EdgegapAdmissionAccepted>();
			NetworkServer.UnregisterHandler<EdgegapAdmissionMessage>();
			CleanupEdgegapBackendAsync(edgegapSession).Forget();
		}
	}

	private async UniTask CleanupEdgegapBackendAsync(EdgegapSession session)
	{
		if (session.CleanupStarted)
		{
			return;
		}
		session.CleanupStarted = true;
		using CancellationTokenSource timeout = new CancellationTokenSource();
		using (timeout.CancelAfterSlim(TimeSpan.FromSeconds(12.0), DelayType.Realtime))
		{
			try
			{
				if (!session.InitializationFinished)
				{
					await UniTask.WaitUntil(() => session.InitializationFinished, PlayerLoopTiming.Update, timeout.Token);
				}
				if (!string.IsNullOrEmpty(session.RoomId) && !string.IsNullOrEmpty(session.Generation) && (session.IsHost || !string.IsNullOrEmpty(session.AdmissionId)) && !(await session.Api.EndRoomSessionAsync(session.SteamId, session.RoomId, session.Generation, session.IsHost ? null : session.AdmissionId, timeout.Token)))
				{
					DebugUtil.LogW(session.IsHost ? "[Edgegap] 退房时原账号的大厅凭据已不可用，房间将在租约到期后关闭。" : "[Edgegap] 退房时原账号的大厅凭据已不可用，席位需由房主断线处理或下次登录时释放。");
				}
			}
			catch (Exception exception)
			{
				LogEdgegapFailure("清理会话", exception);
			}
			try
			{
				if (!timeout.IsCancellationRequested)
				{
					await session.Api.LogoutAsync(timeout.Token);
				}
			}
			catch (Exception exception2)
			{
				LogEdgegapFailure("注销大厅凭据", exception2);
			}
			finally
			{
				session.Api.Dispose();
				session.Key.Dispose();
			}
		}
	}

	private void FailEdgegapStartup(EdgegapSession session, Exception exception, bool restoreGlobalHostSelection = false)
	{
		if (mEdgegapSession == session)
		{
			bool num = !(exception is OperationCanceledException) && (session == null || !session.Token.IsCancellationRequested) && GameRoot.Inst != null && GameRoot.Inst.NetworkType == ENetworkType.Edgegap;
			ConnectionState? relayFailure = ((exception is TimeoutException && session != null && session.IsHost && session.Transport != null && Transport.active == session.Transport) ? session.RelayFailure : ((ConnectionState?)null));
			if (session != null)
			{
				CloseEdgegapSession();
				StopEdgegapStartupTransport(session);
			}
			if (num)
			{
				EndCheckTimeOut();
				LogEdgegapFailure("建立会话", exception);
				ShowEdgegapStartupErrorAsync(exception, restoreGlobalHostSelection, relayFailure).Forget();
			}
		}
	}

	private string GetEdgegapStartupErrorMessage(Exception exception)
	{
		return EdgegapPopupText.Format(IsEdgegapConfigured ? EdgegapPopupText.StartupKey(exception) : "RoomError_EdgegapNotConfigured", exception);
	}

	private async UniTask ShowEdgegapStartupErrorAsync(Exception error, bool restoreGlobalHostSelection = false, ConnectionState? relayFailure = null, string messageOverride = null)
	{
		DismissEdgegapStartupError();
		using CancellationTokenSource load = CancellationTokenSource.CreateLinkedTokenSource(this.GetCancellationTokenOnDestroy());
		mEdgegapErrorViewLoad = load;
		GameRoot.Inst.LoadingUI.SafeSetActive(active: false);
		try
		{
			using (UILoginView.GlobalHostRetryParam retry = (restoreGlobalHostSelection ? new UILoginView.GlobalHostRetryParam() : null))
			{
				await SingletonT<UIManager>.Instance.ShowUI(EUIWindowType.Login, retry, load.Token);
			}
			UICommonPopupView uICommonPopupView = (await SingletonT<UIManager>.Instance.ShowUI(EUIWindowType.CommonPopup, null, load.Token)) as UICommonPopupView;
			load.Token.ThrowIfCancellationRequested();
			if (uICommonPopupView != null)
			{
				mEdgegapErrorPopup = uICommonPopupView;
				uICommonPopupView.Closed += OnEdgegapStartupErrorClosed;
				string content = messageOverride ?? (relayFailure.HasValue ? EdgegapPopupText.FormatCode("RoomError_ConnectionTimeout", relayFailure.Value) : GetEdgegapStartupErrorMessage(error));
				uICommonPopupView.SetInfo(content, SingletonT<LocalizationMgr>.Instance.GetText("CanNotConnectTipsConfirmButton1"), SingletonT<LocalizationMgr>.Instance.GetText("CanNotConnectTipsConfirmButton2"), null, null);
			}
		}
		catch (OperationCanceledException) when (load.IsCancellationRequested)
		{
		}
		finally
		{
			if (mEdgegapErrorViewLoad == load)
			{
				mEdgegapErrorViewLoad = null;
			}
		}
	}

	private void DismissEdgegapStartupError()
	{
		mEdgegapErrorViewLoad?.Cancel();
		if (mEdgegapErrorPopup != null)
		{
			UICommonPopupView uICommonPopupView = mEdgegapErrorPopup;
			mEdgegapErrorPopup = null;
			uICommonPopupView.Closed -= OnEdgegapStartupErrorClosed;
			uICommonPopupView.CloseWindow();
		}
	}

	private void OnEdgegapStartupErrorClosed()
	{
		mEdgegapErrorPopup = null;
	}

	private void StopEdgegapStartupTransport(EdgegapSession session)
	{
		if (!(session.Transport == null) && !(Transport.active != session.Transport))
		{
			UnRegisterClientMessages();
			UnRegisterServerMessages();
			EndCheckTimeOut();
			ClearServerLoginTimeouts();
			if (MonoSingletonT<VoiceManager>.IsSingletonActive())
			{
				MonoSingletonT<VoiceManager>.Instance.LeaveRoom();
			}
			if (NetworkClient.active)
			{
				MonoSingletonT<RoomManager>.Instance.UnInitClient();
				NetworkClient.Disconnect();
			}
			if (NetworkServer.active)
			{
				MonoSingletonT<RoomManager>.Instance.UnInitServer();
				NetworkServer.Shutdown();
			}
			NetworkClient.Shutdown();
			session.Transport.Shutdown();
			Transport.active = null;
			UnityEngine.Object.DestroyImmediate(session.Transport);
			UnityEngine.Object.DestroyImmediate(session.Relay);
			mCurNetWorkMode = ENetworkManagerMode.Offline;
		}
	}

	protected override void OnSingletonDestroy()
	{
		DismissEdgegapStartupError();
		CloseEdgegapSession();
		mEdgegapListApi?.Dispose();
		mEdgegapListApi = null;
		base.OnSingletonDestroy();
	}

	private static void LogEdgegapFailure(string action, Exception exception)
	{
		if (exception is EdgegapApiException ex)
		{
			string text = ((ex.StatusCode > 0) ? $" (HTTP {ex.StatusCode})" : string.Empty);
			DebugUtil.LogE("[Edgegap] " + action + "失败：" + ex.Code + text);
		}
		else
		{
			DebugUtil.LogE("[Edgegap] " + action + "失败：" + exception.GetType().Name);
		}
	}

	private bool CanFallbackEdgegapHostToSteam(EdgegapSession session, Exception error)
	{
		if (!mStartingHost || mEdgegapSession != session || GameRoot.Inst == null || GameRoot.Inst.NetworkType != ENetworkType.Edgegap || !EdgegapApiClient.CanAuthenticate || !SteamUser.BLoggedOn() || !MonoSingletonT<SteamLobbyManager>.IsSingletonActive() || !IsEdgegapHostServiceFailure(error))
		{
			return false;
		}
		if (session != null)
		{
			if (session.IsHost && !session.Ready && !session.Token.IsCancellationRequested)
			{
				return session.AccountSteamId == SteamUser.GetSteamID().m_SteamID;
			}
			return false;
		}
		return true;
	}

	private static bool IsEdgegapHostServiceFailure(Exception error)
	{
		if (error is TimeoutException)
		{
			return true;
		}
		if (!(error is EdgegapApiException ex) || ex.StatusCode == 401 || ex.StatusCode == 403)
		{
			return false;
		}
		switch (ex.Code)
		{
		case "EDGEGAP_CCU_LIMIT":
		case "CAPACITY_LIMIT":
		case "SESSION_CAPACITY":
		case "REQUEST_CAPACITY":
		case "AUTH_QUEUE_FULL":
		case "AUTH_QUEUE_TIMEOUT":
		case "AUTH_CAPACITY":
		case "SERVICE_NOT_READY":
		case "BACKEND_UNREACHABLE":
		case "REQUEST_TIMEOUT":
		case "STEAM_UNAVAILABLE":
		case "ROOM_DIRECTORY_UNAVAILABLE":
		case "EDITOR_STOPPING":
		case "INVALID_RESPONSE":
		case "ALLOCATION_FAILED":
		case "ALLOCATION_TIMEOUT":
		case "ALLOCATION_OUTCOME_UNKNOWN":
		case "PROVIDER_REJECTED":
		case "PROVIDER_HTTP_ERROR":
		case "PROVIDER_NETWORK_ERROR":
		case "PROVIDER_INVALID_RESPONSE":
		case "RELAY_INVALID":
		case "RELAY_SESSION_TIMEOUT":
		case "RELAY_ERROR":
			return true;
		case "STEAM_TIMEOUT":
		case "STEAM_RESPONSE_INVALID":
		case "STEAM_RESPONSE_TOO_LARGE":
		case "REQUEST_REJECTED":
		case "INTERNAL_ERROR":
			return ex.StatusCode >= 500 && ex.StatusCode <= 599;
		default:
			return false;
		}
	}

	private async UniTask<bool> StartSteamHostAfterEdgegapFailureAsync(EdgegapSession session, Exception error)
	{
		if (session != null)
		{
			CloseEdgegapSession();
			StopEdgegapStartupTransport(session);
		}
		EndCheckTimeOut();
		if (NetworkServer.active || NetworkClient.active)
		{
			ShowEdgegapStartupErrorAsync(error, restoreGlobalHostSelection: true).Forget();
			return false;
		}
		string text = ((error is EdgegapApiException ex) ? ex.Code : "REQUEST_TIMEOUT");
		DebugUtil.LogE("[Edgegap] 创房失败，自动改用 Steam Relay：" + text);
		GameRoot.Inst.NetworkType = ENetworkType.Steam;
		mSteamFallbackHostCreation = true;
		try
		{
			return await StartHostInternalAsync(ENetworkType.Steam, this.GetCancellationTokenOnDestroy());
		}
		finally
		{
			mSteamFallbackHostCreation = false;
		}
	}

	private bool TryShowSteamFallbackHostError(string content)
	{
		if (!mSteamFallbackHostCreation)
		{
			return false;
		}
		ShowEdgegapStartupErrorAsync(null, restoreGlobalHostSelection: true, null, content).Forget();
		return true;
	}

	public int GetEdgegapGlobalLatencyMs()
	{
		int validForMs;
		return GetEdgegapGlobalLatencyMs(out validForMs);
	}

	public int GetEdgegapGlobalLatencyMs(out int validForMs)
	{
		int num = -1;
		validForMs = 0;
		for (int i = 0; i < mEdgegapBeaconIps.Count; i++)
		{
			int latencyMs = mEdgegapLatency.GetLatencyMs(mEdgegapBeaconIps[i], out var validForMs2);
			if (latencyMs >= 0 && (num < 0 || latencyMs < num || (latencyMs == num && validForMs2 > validForMs)))
			{
				num = latencyMs;
				validForMs = validForMs2;
			}
		}
		return num;
	}

	public int GetEdgegapRoomLatencyMs(LobbyRoom room)
	{
		return mEdgegapLatency.GetLatencyMs(GetEdgegapRelayIp(room));
	}

	public string GetEdgegapRoomRegionDisplayName(LobbyRoom room)
	{
		if (UOSRoomUtility.GetNetworkType(room) == ENetworkType.Edgegap && room.CustomProperties != null && room.CustomProperties.TryGetValue("edgegapRelayCountry", out var value))
		{
			string text = EdgegapNetworkInfo.CountryCode(value);
			if (text.Length != 0)
			{
				return text;
			}
		}
		return "--";
	}

	private static string GetEdgegapRelayIp(LobbyRoom room)
	{
		if (UOSRoomUtility.GetNetworkType(room) == ENetworkType.Edgegap && room.CustomProperties != null && room.CustomProperties.TryGetValue("edgegapRelayIp", out var value))
		{
			return value;
		}
		return string.Empty;
	}

	public async UniTask RefreshEdgegapLatencyAsync(CancellationToken cancellationToken = default(CancellationToken))
	{
		if (cancellationToken.IsCancellationRequested)
		{
			return;
		}
		mNextEdgegapLatencyToken = cancellationToken;
		mEdgegapLatencyRequested = true;
		if (mRefreshingEdgegapLatency)
		{
			return;
		}
		mRefreshingEdgegapLatency = true;
		try
		{
			while (mEdgegapLatencyRequested)
			{
				mEdgegapLatencyRequested = false;
				CancellationToken cancellationToken2 = mNextEdgegapLatencyToken;
				if (!cancellationToken2.IsCancellationRequested)
				{
					await RefreshEdgegapLatencyCoreAsync(cancellationToken2);
				}
			}
		}
		finally
		{
			mRefreshingEdgegapLatency = false;
		}
	}

	private async UniTask RefreshEdgegapLatencyCoreAsync(CancellationToken cancellationToken)
	{
		if (cancellationToken.IsCancellationRequested || this == null || !IsEdgegapConfigured || !SteamManager.Initialized)
		{
			return;
		}
		using CancellationTokenSource lifetime = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, this.GetCancellationTokenOnDestroy());
		CancellationToken token = lifetime.Token;
		try
		{
			await RefreshEdgegapBeaconListAsync(token);
			token.ThrowIfCancellationRequested();
			List<string> list = new List<string>(128);
			if (mEdgegapRoomList != null)
			{
				for (int i = 0; i < mEdgegapRoomList.Count; i++)
				{
					if (list.Count >= 64)
					{
						break;
					}
					string edgegapRelayIp = GetEdgegapRelayIp(mEdgegapRoomList[i]);
					if (!string.IsNullOrEmpty(edgegapRelayIp))
					{
						list.Add(edgegapRelayIp);
					}
				}
			}
			list.AddRange(mEdgegapBeaconIps);
			await mEdgegapLatency.RefreshAsync(list, token);
			await UniTask.SwitchToMainThread(token);
			token.ThrowIfCancellationRequested();
			NotifyRegionLatencyUpdated();
			NotifyRoomListUpdated();
		}
		catch (OperationCanceledException)
		{
		}
		catch (Exception exception)
		{
			await UniTask.SwitchToMainThread();
			if (!token.IsCancellationRequested)
			{
				LogEdgegapFailure("刷新节点延迟", exception);
			}
		}
	}

	private async UniTask RefreshEdgegapBeaconListAsync(CancellationToken cancellationToken)
	{
		while (mRefreshingEdgegapBeacons)
		{
			await UniTask.Yield(cancellationToken);
		}
		cancellationToken.ThrowIfCancellationRequested();
		double realtimeSinceStartupAsDouble = Time.realtimeSinceStartupAsDouble;
		if (realtimeSinceStartupAsDouble >= mBeaconListExpiresAt && mEdgegapBeaconIps.Count > 0)
		{
			mEdgegapBeaconIps.Clear();
		}
		if (realtimeSinceStartupAsDouble < mNextEdgegapBeaconRefresh || !EdgegapApiClient.CanAuthenticate)
		{
			return;
		}
		mRefreshingEdgegapBeacons = true;
		try
		{
			if (mEdgegapListApi == null)
			{
				mEdgegapListApi = EdgegapApiClient.CreateForGame(EdgegapBaseUrl, mEdgegapTicketIdentity);
			}
			JSONObject response = await mEdgegapListApi.GetNetworkBeaconsAsync(cancellationToken);
			cancellationToken.ThrowIfCancellationRequested();
			List<string> list = EdgegapNetworkInfo.ReadBeaconIps(response);
			if (list.Count > 0)
			{
				mEdgegapBeaconIps = list;
				double realtimeSinceStartupAsDouble2 = Time.realtimeSinceStartupAsDouble;
				mNextEdgegapBeaconRefresh = realtimeSinceStartupAsDouble2 + 60.0;
				mBeaconListExpiresAt = realtimeSinceStartupAsDouble2 + 300.0;
				mBeaconRetrySeconds = 5;
				return;
			}
		}
		catch (OperationCanceledException)
		{
			throw;
		}
		catch (Exception exception)
		{
			LogEdgegapFailure("读取测速节点", exception);
		}
		finally
		{
			mRefreshingEdgegapBeacons = false;
		}
		mNextEdgegapBeaconRefresh = Time.realtimeSinceStartupAsDouble + (double)mBeaconRetrySeconds;
		mBeaconRetrySeconds = Math.Min(mBeaconRetrySeconds * 2, 60);
	}

	private async UniTask WatchEdgegapLeaseAsync(EdgegapSession session)
	{
		try
		{
			while (!session.Token.IsCancellationRequested)
			{
				await UniTask.Delay(500, DelayType.Realtime, PlayerLoopTiming.Update, session.Token);
				RequireEdgegapSession(session);
				if (session.Api.ServerUnixMilliseconds >= session.LeaseExpiresAt || session.Relay.ServerRelayState != ConnectionState.Valid || session.Relay.ServerRelayLastPingAge > 20.0)
				{
					DisconnectEdgegapHost(session);
					break;
				}
			}
		}
		catch (OperationCanceledException)
		{
			StopInvalidEdgegapSession(session);
		}
	}

	private static void InitializeEdgegapHeartbeat(EdgegapSession session, JSONObject ready)
	{
		long num = EdgegapJson.Integer(ready, "leaseExpiresAt", 1L);
		int heartbeatAfterMs = (int)EdgegapJson.Integer(ready, "heartbeatAfterMs", 1L, 300000L);
		if (session.Api.ServerUnixMilliseconds >= num)
		{
			throw new EdgegapApiException("LEASE_EXPIRED", 409L);
		}
		session.LeaseExpiresAt = num;
		session.HeartbeatAfterMs = heartbeatAfterMs;
	}

	private async UniTask WatchEdgegapClientSessionAsync(EdgegapSession session)
	{
		try
		{
			while (mEdgegapSession == session)
			{
				await UniTask.Delay(1000, DelayType.Realtime, PlayerLoopTiming.Update, session.Token);
				RequireEdgegapSession(session);
			}
		}
		catch (OperationCanceledException)
		{
			StopInvalidEdgegapSession(session);
		}
	}

	private async UniTask RunEdgegapHeartbeatAsync(EdgegapSession session)
	{
		_ = 1;
		try
		{
			while (!session.Token.IsCancellationRequested)
			{
				RequireEdgegapSession(session);
				long num = session.LeaseExpiresAt - session.Api.ServerUnixMilliseconds;
				if (num <= 0)
				{
					DisconnectEdgegapHost(session);
					break;
				}
				await UniTask.Delay(GetEdgegapHeartbeatDelay(session.HeartbeatAfterMs, session.DisconnectError != null, num, session.HeartbeatJitter.NextDouble()), DelayType.Realtime, PlayerLoopTiming.Update, session.Token);
				RequireEdgegapSession(session);
				if (session.Api.ServerUnixMilliseconds >= session.LeaseExpiresAt)
				{
					DisconnectEdgegapHost(session);
					break;
				}
				try
				{
					await HeartbeatEdgegapOnceAsync(session);
					session.DisconnectError = null;
					if (!session.HeartbeatReconcileInProgress && (session.SettingsNeedReconcile || session.ObservedState != session.DesiredState))
					{
						ReconcileEdgegapAfterHeartbeatAsync(session).Forget();
					}
				}
				catch (Exception ex) when (!(ex is OperationCanceledException))
				{
					if (session.DisconnectError == null)
					{
						LogEdgegapFailure("房间心跳", ex);
					}
					session.DisconnectError = ex;
				}
				RequireEdgegapSession(session);
				if (session.Api.ServerUnixMilliseconds >= session.LeaseExpiresAt || session.Relay.ServerRelayState != ConnectionState.Valid)
				{
					DisconnectEdgegapHost(session);
					break;
				}
			}
		}
		catch (OperationCanceledException)
		{
			StopInvalidEdgegapSession(session);
		}
		catch (Exception exception)
		{
			LogEdgegapFailure("维持房间", exception);
			if (mEdgegapSession == session)
			{
				DisconnectEdgegapHost(session, exception);
			}
		}
	}

	private static int GetEdgegapHeartbeatDelay(int heartbeatAfterMs, bool retry, long remainingMs, double sample)
	{
		double num = Math.Max(0.0, Math.Min(1.0, sample));
		double val = (retry ? (5000.0 + num * 5000.0) : ((double)heartbeatAfterMs * (0.9 + num * 0.2)));
		return (int)Math.Max(1.0, Math.Min(val, Math.Max(1L, remainingMs / 2)));
	}

	private async UniTask ReconcileEdgegapAfterHeartbeatAsync(EdgegapSession session)
	{
		session.HeartbeatReconcileInProgress = true;
		try
		{
			if (session.SettingsNeedReconcile)
			{
				await ReconcileEdgegapSettingsAsync(session);
			}
			RequireEdgegapSession(session);
			if (session.ObservedState != session.DesiredState)
			{
				await ReconcileEdgegapStateAsync(session);
			}
		}
		catch (OperationCanceledException)
		{
		}
		catch (Exception exception)
		{
			LogEdgegapFailure("校正房间", exception);
		}
		finally
		{
			session.HeartbeatReconcileInProgress = false;
		}
	}

	private void DisconnectEdgegapHost(EdgegapSession session, Exception exception = null)
	{
		if (mEdgegapSession == session)
		{
			ConnectionState? relayFailure = session.RelayFailure;
			bool flag = session.Api.ServerUnixMilliseconds >= session.LeaseExpiresAt;
			string message = (relayFailure.HasValue ? EdgegapPopupText.FormatCode("RoomTioS_HostRoomDisconnect", relayFailure.Value) : EdgegapPopupText.Format("RoomTioS_HostRoomDisconnect", exception ?? (flag ? session.DisconnectError : null)));
			RecordNetworkDisconnect(relayFailure, connectionError: true);
			CloseEdgegapSession();
			NetworkServer.DisconnectAll();
			NetworkServer.Shutdown();
			ShowHostDisconnectedPopup(message);
		}
	}

	private async UniTask HeartbeatEdgegapOnceAsync(EdgegapSession session)
	{
		RequireEdgegapSession(session);
		long previousLease = session.LeaseExpiresAt;
		long remaining = previousLease - session.Api.ServerUnixMilliseconds;
		if (remaining <= 0)
		{
			throw new EdgegapApiException("LEASE_EXPIRED", 409L);
		}
		long sequence = ++session.HeartbeatSequence;
		TimeSpan started = session.ReadElapsed();
		using CancellationTokenSource request = CancellationTokenSource.CreateLinkedTokenSource(session.Token);
		using (request.CancelAfterSlim(TimeSpan.FromMilliseconds(remaining), DelayType.Realtime))
		{
			JSONObject jSONObject;
			try
			{
				jSONObject = await session.Api.HeartbeatAsync(session.RoomId, session.Generation, sequence, request.Token);
			}
			catch (OperationCanceledException) when (!session.Token.IsCancellationRequested && request.IsCancellationRequested)
			{
				throw new EdgegapApiException("LEASE_EXPIRED", 409L);
			}
			RequireEdgegapSession(session);
			if (sequence <= session.AcceptedHeartbeatSequence)
			{
				return;
			}
			if (request.IsCancellationRequested || session.Api.ServerUnixMilliseconds >= previousLease || (session.ReadElapsed() - started).TotalMilliseconds >= (double)remaining)
			{
				throw new EdgegapApiException("LEASE_EXPIRED", 409L);
			}
			long num = EdgegapJson.Integer(jSONObject, "leaseExpiresAt", 1L);
			long num2 = EdgegapJson.Integer(jSONObject, "roomVersion", 0L);
			string observedState = EdgegapJson.String(jSONObject, "state");
			int heartbeatAfterMs = (int)EdgegapJson.Integer(jSONObject, "heartbeatAfterMs", 1L, 300000L);
			if (num <= session.Api.ServerUnixMilliseconds)
			{
				throw new EdgegapApiException("LEASE_EXPIRED", 409L);
			}
			session.AcceptedHeartbeatSequence = sequence;
			session.HeartbeatAfterMs = heartbeatAfterMs;
			session.LeaseExpiresAt = Math.Max(session.LeaseExpiresAt, num);
			if (num2 >= session.Version)
			{
				session.Version = num2;
				session.ObservedState = observedState;
			}
			if (jSONObject["deniedAdmissionIds"] is JSONArray { Values: var values })
			{
				foreach (JSONNode item in values)
				{
					session.DeniedAdmissions.Add(item.Value);
				}
			}
			if (session.DeniedAdmissions.Count <= 0)
			{
				return;
			}
			List<NetworkConnectionToClient> list = new List<NetworkConnectionToClient>();
			foreach (KeyValuePair<NetworkConnectionToClient, JSONObject> member in session.Members)
			{
				if (session.DeniedAdmissions.Contains(EdgegapJson.String(member.Value, "admissionId")))
				{
					list.Add(member.Key);
				}
			}
			foreach (NetworkConnectionToClient item2 in list)
			{
				session.Members.Remove(item2);
				item2.isAuthenticated = false;
				MonoSingletonT<RoomManager>.Instance.ForgetRoomVoiceConnection(item2);
				item2.Disconnect();
			}
		}
	}

	private async UniTask<(bool Saved, Exception Error)> UpdateEdgegapSettingsAsync(string roomName, int playerLimit, bool isPrivate)
	{
		EdgegapSession session = mEdgegapSession;
		if (session == null || !session.IsHost || !session.Ready)
		{
			return (false, null);
		}
		await session.Mutation.WaitAsync(session.Token);
		try
		{
			JSONObject jSONObject = await session.Api.GetRoomAsync(session.RoomId, session.Token);
			RequireEdgegapSession(session);
			JSONObject jSONObject2 = await session.Api.UpdateSettingsAsync(session.RoomId, session.Generation, EdgegapJson.Integer(jSONObject["room"], "version", 0L), roomName, isPrivate ? "Private" : "Public", playerLimit, session.Token);
			RequireEdgegapSession(session);
			session.Version = EdgegapJson.Integer(jSONObject2["room"], "version", 0L);
			session.SettingsNeedReconcile = false;
			return (true, null);
		}
		catch (Exception ex)
		{
			LogEdgegapFailure("更新属性", ex);
			session.SettingsNeedReconcile = true;
			await ReconcileEdgegapSettingsCoreAsync(session);
			return (false, ex);
		}
		finally
		{
			session.Mutation.Release();
		}
	}

	private async UniTask ReconcileEdgegapSettingsAsync(EdgegapSession session)
	{
		await session.Mutation.WaitAsync(session.Token);
		try
		{
			if (session.SettingsNeedReconcile)
			{
				await ReconcileEdgegapSettingsCoreAsync(session);
			}
		}
		finally
		{
			session.Mutation.Release();
		}
	}

	private async UniTask ReconcileEdgegapSettingsCoreAsync(EdgegapSession session)
	{
		try
		{
			RequireEdgegapSession(session);
			JSONObject obj = await session.Api.GetRoomAsync(session.RoomId, session.Token);
			RequireEdgegapSession(session);
			JSONNode node = obj["room"];
			if (EdgegapJson.String(node, "roomId") != session.RoomId || EdgegapJson.String(node, "generation") != session.Generation || EdgegapJson.String(node, "ownerSteamId") != session.SteamId || EdgegapJson.String(node, "provider") != "edgegap" || MonoSingletonT<RoomManager>.Instance.CurrentRoom == null || !session.IsHost)
			{
				throw new EdgegapApiException("ROOM_SNAPSHOT_MISMATCH", 0L);
			}
			string roomName = EdgegapJson.String(node, "name");
			string text = EdgegapJson.String(node, "visibility");
			int playerLimit = checked((int)EdgegapJson.Integer(node, "playerLimit", 1L, 8L));
			if (text != "Public" && text != "Private")
			{
				throw new EdgegapApiException("ROOM_SNAPSHOT_MISMATCH", 0L);
			}
			SetRoomName(roomName);
			SetPrivateRoom(text == "Private");
			MonoSingletonT<RoomManager>.Instance.CurrentRoom.SetPlayerLimit(playerLimit);
			MonoSingletonT<RoomManager>.Instance.PublishRoomSettings();
			session.Version = Math.Max(session.Version, EdgegapJson.Integer(node, "version", 0L));
			session.SettingsNeedReconcile = false;
		}
		catch (Exception exception)
		{
			LogEdgegapFailure("校正房间属性", exception);
		}
	}

	private async UniTask SetEdgegapRoomStartedAsync(bool started)
	{
		EdgegapSession edgegapSession = mEdgegapSession;
		if (edgegapSession != null && edgegapSession.IsHost && edgegapSession.Ready)
		{
			edgegapSession.DesiredState = (started ? "Running" : "Ready");
			await ReconcileEdgegapStateAsync(edgegapSession);
		}
	}

	private async UniTask ReconcileEdgegapStateAsync(EdgegapSession session)
	{
		_ = 2;
		try
		{
			await session.Mutation.WaitAsync(session.Token);
			try
			{
				RequireEdgegapSession(session);
				JSONObject jSONObject = await session.Api.GetRoomAsync(session.RoomId, session.Token);
				RequireEdgegapSession(session);
				string target = session.DesiredState;
				if (EdgegapJson.String(jSONObject["room"], "state") != target)
				{
					await session.Api.SetStateAsync(session.RoomId, session.Generation, EdgegapJson.Integer(jSONObject["room"], "version", 0L), target, session.Token);
					RequireEdgegapSession(session);
				}
				session.ObservedState = target;
			}
			finally
			{
				session.Mutation.Release();
			}
		}
		catch (Exception exception)
		{
			LogEdgegapFailure("同步课堂状态", exception);
		}
	}

	private async UniTask ReleaseEdgegapMemberAsync(EdgegapSession session, string admissionId, string reason)
	{
		JSONObject body = new JSONObject
		{
			["generation"] = session.Generation,
			["reason"] = reason
		};
		string path = "/v1/rooms/" + Uri.EscapeDataString(session.RoomId) + "/admissions/" + Uri.EscapeDataString(admissionId);
		try
		{
			await WriteEdgegapMembershipAsync(session, (string key) => session.Api.MutateAsync("DELETE", path, body, key, session.Token));
		}
		catch (OperationCanceledException)
		{
		}
		catch (Exception exception)
		{
			LogEdgegapFailure("释放成员", exception);
		}
	}

	private async UniTask<List<LobbyRoom>> FetchEdgegapRoomListAsync(CancellationToken cancellationToken, bool readyOnly, string preferredRegion)
	{
		List<LobbyRoom> rooms = new List<LobbyRoom>();
		if (!IsEdgegapConfigured)
		{
			return rooms;
		}
		if (!SteamManager.Initialized)
		{
			return null;
		}
		try
		{
			if (mEdgegapListApi == null)
			{
				mEdgegapListApi = EdgegapApiClient.CreateForGame(EdgegapBaseUrl, mEdgegapTicketIdentity);
			}
			int offset = 0;
			string cursor = null;
			HashSet<string> cursors = null;
			while (true)
			{
				cancellationToken.ThrowIfCancellationRequested();
				JSONObject jSONObject = await mEdgegapListApi.ListRoomsAsync("9", "", offset, cancellationToken, readyOnly, cursor, preferredRegion);
				if (!(jSONObject["rooms"] is JSONArray { Count: <=50, Values: var values } jSONArray))
				{
					throw new EdgegapApiException("INVALID_ROOM_LIST", 0L);
				}
				foreach (JSONNode item in values)
				{
					LobbyRoom lobbyRoom = ReadEdgegapListRoom(item, readyOnly);
					if (lobbyRoom != null)
					{
						rooms.Add(lobbyRoom);
					}
				}
				if (jSONObject["nextCursor"] != null)
				{
					cursor = EdgegapJson.String(jSONObject, "nextCursor", 64);
					if (cursors == null)
					{
						cursors = new HashSet<string>(StringComparer.Ordinal);
					}
					if (jSONArray.Count == 0 || cursors.Count >= 200 || !cursors.Add(cursor))
					{
						throw new EdgegapApiException("INVALID_ROOM_LIST", 0L);
					}
					offset = 0;
					continue;
				}
				if (jSONObject["nextOffset"] == null)
				{
					await MarkRecoverableEdgegapRoomAsync(rooms, cancellationToken);
					return rooms;
				}
				if (cursor != null)
				{
					throw new EdgegapApiException("INVALID_ROOM_LIST", 0L);
				}
				int num = (int)EdgegapJson.Integer(jSONObject, "nextOffset", offset + 1, 10000L);
				if (num != offset + jSONArray.Count)
				{
					break;
				}
				offset = num;
			}
			throw new EdgegapApiException("INVALID_ROOM_LIST", 0L);
		}
		catch (OperationCanceledException)
		{
			throw;
		}
		catch (Exception exception)
		{
			LogEdgegapFailure("查询房间列表", exception);
			return null;
		}
	}

	private async UniTask MarkRecoverableEdgegapRoomAsync(List<LobbyRoom> rooms, CancellationToken token)
	{
		if (!rooms.Exists((LobbyRoom room) => room.Status == LobbyRoomStatus.Ready && UOSRoomUtility.IsFull(room)))
		{
			return;
		}
		EdgegapApiClient api = mEdgegapListApi;
		string actor = api.SteamId;
		try
		{
			JSONObject jSONObject = await api.GetMyAdmissionAsync(token);
			token.ThrowIfCancellationRequested();
			if (string.IsNullOrEmpty(actor) || actor != api.SteamId)
			{
				return;
			}
			HashSet<(string, string)> hashSet = new HashSet<(string, string)>();
			if (jSONObject["recoverableRooms"] is JSONArray { Values: var values })
			{
				foreach (JSONNode item in values)
				{
					hashSet.Add((EdgegapJson.String(item, "roomId", 64), EdgegapJson.String(item, "generation", 64)));
				}
			}
			else if (jSONObject["admission"] is JSONObject node)
			{
				hashSet.Add((EdgegapJson.String(node, "roomId", 64), EdgegapJson.String(node, "generation", 64)));
			}
			foreach (LobbyRoom room in rooms)
			{
				if (room.Status == LobbyRoomStatus.Ready && room.CustomProperties.TryGetValue("edgegapRoomGeneration", out var value) && hashSet.Contains((room.RoomUuid, value)) && UOSRoomUtility.IsFull(room))
				{
					room.CustomProperties["edgegapRecoverableActor"] = actor;
				}
			}
		}
		catch (EdgegapApiException ex) when (ex.StatusCode == 404)
		{
		}
		catch (Exception ex2) when (!(ex2 is OperationCanceledException))
		{
			LogEdgegapFailure("查询可恢复的席位", ex2);
		}
	}

	internal bool CanRecoverEdgegapSeat(LobbyRoom room)
	{
		if (UOSRoomUtility.IsEdgegapRoom(room) && room.Status == LobbyRoomStatus.Ready && room.CustomProperties.TryGetValue("edgegapRecoverableActor", out var value) && mEdgegapListApi != null && SteamManager.Initialized && mEdgegapListApi.SteamId == value)
		{
			return mEdgegapListApi.ExpectedActorId(SteamUser.GetSteamID().m_SteamID) == value;
		}
		return false;
	}

	private static LobbyRoom ReadEdgegapListRoom(JSONNode value, bool readyOnly)
	{
		string text = EdgegapJson.String(value, "state");
		if (EdgegapJson.String(value, "provider") != "edgegap" || EdgegapJson.String(value, "visibility") != "Public" || (text != "Ready" && text != "Running") || (readyOnly && text != "Ready"))
		{
			return null;
		}
		LobbyRoom lobbyRoom = checked(new LobbyRoom
		{
			RoomUuid = EdgegapJson.String(value, "roomId"),
			OwnerId = EdgegapJson.String(value, "displaySteamId"),
			Name = EdgegapJson.String(value, "name"),
			JoinCode = string.Empty,
			Status = ((text == "Ready") ? LobbyRoomStatus.Ready : LobbyRoomStatus.Running),
			Visibility = LobbyRoomVisibility.Public,
			MaxPlayers = (uint)EdgegapJson.Integer(value, "playerLimit", 0L),
			PlayerCount = (uint)EdgegapJson.Integer(value, "playerCount", 0L),
			CustomProperties = new Dictionary<string, string> { ["networkProvider"] = "edgegap" }
		});
		lobbyRoom.CustomProperties["roomName"] = lobbyRoom.Name;
		lobbyRoom.CustomProperties["hostSteamId"] = lobbyRoom.OwnerId;
		if (value["generation"].IsString)
		{
			lobbyRoom.CustomProperties["edgegapRoomGeneration"] = EdgegapJson.String(value, "generation", 64);
		}
		if (value["availableSlots"] != null)
		{
			uint num = (uint)EdgegapJson.Integer(value, "availableSlots", 0L, lobbyRoom.MaxPlayers);
			lobbyRoom.CustomProperties["edgegapAvailableSlots"] = num.ToString(CultureInfo.InvariantCulture);
		}
		if (value["joinable"].IsBoolean && !value["joinable"].AsBool)
		{
			lobbyRoom.CustomProperties["edgegapUnjoinable"] = "1";
		}
		EdgegapNetworkInfo.CopyRoomProperties(value, lobbyRoom.CustomProperties);
		return lobbyRoom;
	}

	internal async UniTask<string> GetEdgegapShareCodeAsync()
	{
		EdgegapSession session = mEdgegapSession;
		if (!CanShareEdgegapRoom)
		{
			return string.Empty;
		}
		if (!EdgegapRoomInvite.IsValidShareCode(session.ShareCode))
		{
			EdgegapSession edgegapSession = session;
			Task request = edgegapSession.ShareCodeRequest ?? (edgegapSession.ShareCodeRequest = FetchEdgegapShareCodeAsync(session).AsTask());
			try
			{
				await request;
			}
			catch (Exception) when (mEdgegapSession != session || !CanShareEdgegapRoom)
			{
				throw new OperationCanceledException();
			}
			finally
			{
				if (session.ShareCodeRequest == request)
				{
					session.ShareCodeRequest = null;
				}
			}
		}
		if (mEdgegapSession != session || !CanShareEdgegapRoom)
		{
			throw new OperationCanceledException();
		}
		return EdgegapJoinCode;
	}

	private async UniTask FetchEdgegapShareCodeAsync(EdgegapSession session)
	{
		JSONObject node = await session.Api.InviteAsync(session.RoomId, session.Generation, session.Token);
		if (mEdgegapSession != session || !CanShareEdgegapRoom)
		{
			throw new OperationCanceledException();
		}
		string shareCode = EdgegapJson.String(node, "shareCode", 8);
		if (!EdgegapRoomInvite.IsValidShareCode(shareCode))
		{
			throw new EdgegapApiException("INVALID_RESPONSE", 0L);
		}
		session.ShareCode = shareCode;
		if (MonoSingletonT<RoomManager>.IsSingletonActive())
		{
			MonoSingletonT<RoomManager>.Instance.NotifyRoomSettingsChanged();
		}
	}

	public bool TryBuildEdgegapInvite(out string invitation)
	{
		return EdgegapRoomInvite.TryEncode(EdgegapJoinCode, out invitation);
	}

	internal LobbyRoom PickQuickJoinRoom(IReadOnlyList<LobbyRoom> rooms)
	{
		string roomListPreferredRegion = GetRoomListPreferredRegion(SingletonT<LocalizationMgr>.Instance.GetCurrentLanguage());
		LobbyRoom result = null;
		bool flag = false;
		int num = 0;
		for (int i = 0; i < rooms.Count; i++)
		{
			LobbyRoom lobbyRoom = rooms[i];
			if (!UOSRoomUtility.IsVisibleInRoomList(lobbyRoom) || lobbyRoom.Status != LobbyRoomStatus.Ready || lobbyRoom.PlayerCount == 0 || UOSRoomUtility.IsFull(lobbyRoom))
			{
				continue;
			}
			ENetworkType networkType = UOSRoomUtility.GetNetworkType(lobbyRoom);
			if (networkType == ENetworkType.Edgegap && !IsEdgegapConfigured)
			{
				continue;
			}
			bool flag2 = string.Equals(networkType switch
			{
				ENetworkType.Steam => UOSRoomUtility.GetSteamCountryCode(lobbyRoom), 
				ENetworkType.Edgegap => GetEdgegapRoomRegionDisplayName(lobbyRoom), 
				_ => GetRegionDisplayName(UOSRoomUtility.GetRegionId(lobbyRoom)), 
			}, roomListPreferredRegion, StringComparison.OrdinalIgnoreCase);
			if (!flag || flag2)
			{
				if (!flag & flag2)
				{
					flag = true;
					num = 0;
				}
				int num2;
				switch (GetPublicRoomLatencyMs(lobbyRoom))
				{
				case 0:
				case 1:
				case 2:
				case 3:
				case 4:
				case 5:
				case 6:
				case 7:
				case 8:
				case 9:
				case 10:
				case 11:
				case 12:
				case 13:
				case 14:
				case 15:
				case 16:
				case 17:
				case 18:
				case 19:
				case 20:
				case 21:
				case 22:
				case 23:
				case 24:
				case 25:
				case 26:
				case 27:
				case 28:
				case 29:
				case 30:
				case 31:
				case 32:
				case 33:
				case 34:
				case 35:
				case 36:
				case 37:
				case 38:
				case 39:
				case 40:
				case 41:
				case 42:
				case 43:
				case 44:
				case 45:
				case 46:
				case 47:
				case 48:
				case 49:
				case 50:
					num2 = 4;
					break;
				case 51:
				case 52:
				case 53:
				case 54:
				case 55:
				case 56:
				case 57:
				case 58:
				case 59:
				case 60:
				case 61:
				case 62:
				case 63:
				case 64:
				case 65:
				case 66:
				case 67:
				case 68:
				case 69:
				case 70:
				case 71:
				case 72:
				case 73:
				case 74:
				case 75:
				case 76:
				case 77:
				case 78:
				case 79:
				case 80:
				case 81:
				case 82:
				case 83:
				case 84:
				case 85:
				case 86:
				case 87:
				case 88:
				case 89:
				case 90:
				case 91:
				case 92:
				case 93:
				case 94:
				case 95:
				case 96:
				case 97:
				case 98:
				case 99:
				case 100:
					num2 = 3;
					break;
				case 101:
				case 102:
				case 103:
				case 104:
				case 105:
				case 106:
				case 107:
				case 108:
				case 109:
				case 110:
				case 111:
				case 112:
				case 113:
				case 114:
				case 115:
				case 116:
				case 117:
				case 118:
				case 119:
				case 120:
				case 121:
				case 122:
				case 123:
				case 124:
				case 125:
				case 126:
				case 127:
				case 128:
				case 129:
				case 130:
				case 131:
				case 132:
				case 133:
				case 134:
				case 135:
				case 136:
				case 137:
				case 138:
				case 139:
				case 140:
				case 141:
				case 142:
				case 143:
				case 144:
				case 145:
				case 146:
				case 147:
				case 148:
				case 149:
				case 150:
				case 151:
				case 152:
				case 153:
				case 154:
				case 155:
				case 156:
				case 157:
				case 158:
				case 159:
				case 160:
				case 161:
				case 162:
				case 163:
				case 164:
				case 165:
				case 166:
				case 167:
				case 168:
				case 169:
				case 170:
				case 171:
				case 172:
				case 173:
				case 174:
				case 175:
				case 176:
				case 177:
				case 178:
				case 179:
				case 180:
				case 181:
				case 182:
				case 183:
				case 184:
				case 185:
				case 186:
				case 187:
				case 188:
				case 189:
				case 190:
				case 191:
				case 192:
				case 193:
				case 194:
				case 195:
				case 196:
				case 197:
				case 198:
				case 199:
				case 200:
					num2 = 2;
					break;
				default:
					num2 = 1;
					break;
				}
				int num3 = num2;
				num += num3;
				if (mRoomListRandom.Next(num) < num3)
				{
					result = lobbyRoom;
				}
			}
		}
		return result;
	}

	internal int GetPublicRoomLatencyMs(LobbyRoom room)
	{
		return UOSRoomUtility.GetNetworkType(room) switch
		{
			ENetworkType.Steam => LobbyRoomLatencyUtility.GetSteamPingMs(room), 
			ENetworkType.Edgegap => GetEdgegapRoomLatencyMs(room), 
			ENetworkType.UOS => GetRegionLatencyMs(UOSRoomUtility.GetRegionId(room)), 
			_ => -1, 
		};
	}

	public async UniTask<IReadOnlyList<LobbyRoom>> RefreshRoomListAsync(CancellationToken cancellationToken = default(CancellationToken))
	{
		cancellationToken.ThrowIfCancellationRequested();
		if (IsRefreshingRoomList)
		{
			while (IsRefreshingRoomList)
			{
				await UniTask.Yield(cancellationToken);
			}
			return RoomList;
		}
		IsRefreshingRoomList = true;
		mRoomListCancellationToken = cancellationToken;
		mRoomListPreferredRegion = GetRoomListPreferredRegion(SingletonT<LocalizationMgr>.Instance.GetCurrentLanguage());
		mRoomListRandomOrder.Clear();
		try
		{
			if (GameRoot.Inst != null && GameRoot.Inst.NetworkType == ENetworkType.Local)
			{
				// Android 移植：局域网模式只显示局域网房间（UDP 广播发现），不查询 UOS/Steam/Edgegap
				mUOSRoomList = null;
				mSteamRoomList = null;
				mEdgegapRoomList = null;
				mRoomList = PortLanDiscovery.BuildRoomList();
				return RoomList;
			}
			mUOSRoomList = null;
			mSteamRoomList = null;
			mEdgegapRoomList = null;
			mRoomList = null;
			NotifyRoomListUpdated();
			UniTask uniTask = FetchAndPublishRoomListAsync(FetchRoomListSafeAsync(cancellationToken, readyOnly: true), ENetworkType.UOS, cancellationToken);
			RefreshBackgroundRoomListAsync(ERoomListBackgroundQuery.Steam).Forget();
			RefreshBackgroundRoomListAsync(ERoomListBackgroundQuery.Edgegap).Forget();
			RefreshBackgroundRoomListAsync(ERoomListBackgroundQuery.RegionPing).Forget();
			await uniTask;
			cancellationToken.ThrowIfCancellationRequested();
		}
		catch (OperationCanceledException)
		{
			DebugUtil.LogW("[Lobby]房间列表查询已取消");
		}
		catch (Exception ex2)
		{
			DebugUtil.LogE("[Lobby]查询房间列表异常：" + ex2.Message);
		}
		finally
		{
			if (mRoomList == null)
			{
				mRoomList = new List<LobbyRoom>();
			}
			IsRefreshingRoomList = false;
			NotifyRoomListUpdated();
		}
		return RoomList;
	}

	private async UniTask RefreshBackgroundRoomListAsync(ERoomListBackgroundQuery query)
	{
		if (!mRoomListBackgroundQueries.Add(query))
		{
			return;
		}
		try
		{
			CancellationToken cancellationToken;
			string preferredRegion;
			do
			{
				cancellationToken = mRoomListCancellationToken;
				preferredRegion = mRoomListPreferredRegion;
				if (cancellationToken.IsCancellationRequested)
				{
					break;
				}
				switch (query)
				{
				case ERoomListBackgroundQuery.Steam:
					await FetchAndPublishRoomListAsync(FetchSteamRoomListSafeAsync(cancellationToken, readyOnly: true, preferredRegion), ENetworkType.Steam, cancellationToken, preferredRegion);
					break;
				case ERoomListBackgroundQuery.Edgegap:
					await FetchAndPublishRoomListAsync(FetchEdgegapRoomListAsync(cancellationToken, readyOnly: true, preferredRegion), ENetworkType.Edgegap, cancellationToken, preferredRegion);
					break;
				case ERoomListBackgroundQuery.RegionPing:
					await RefreshAndPublishRoomPingAsync(cancellationToken);
					break;
				}
			}
			while (cancellationToken != mRoomListCancellationToken || ((query == ERoomListBackgroundQuery.Steam || query == ERoomListBackgroundQuery.Edgegap) && preferredRegion != mRoomListPreferredRegion));
		}
		finally
		{
			mRoomListBackgroundQueries.Remove(query);
		}
	}

	private async UniTask FetchAndPublishRoomListAsync(UniTask<List<LobbyRoom>> fetchTask, ENetworkType provider, CancellationToken cancellationToken, string preferredRegion = null)
	{
		try
		{
			List<LobbyRoom> list = await fetchTask;
			cancellationToken.ThrowIfCancellationRequested();
			if (list == null || cancellationToken != mRoomListCancellationToken || ((provider == ENetworkType.Steam || provider == ENetworkType.Edgegap) && (preferredRegion != mRoomListPreferredRegion || preferredRegion != GetRoomListPreferredRegion(SingletonT<LocalizationMgr>.Instance.GetCurrentLanguage()))))
			{
				return;
			}
			List<LobbyRoom> list2 = new List<LobbyRoom>(list.Count);
			HashSet<string> hashSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
			string text = provider.ToString() + ":";
			for (int i = 0; i < list.Count; i++)
			{
				LobbyRoom lobbyRoom = list[i];
				if (lobbyRoom != null && lobbyRoom.Status == LobbyRoomStatus.Ready && !string.IsNullOrWhiteSpace(lobbyRoom.RoomUuid) && hashSet.Add(text + lobbyRoom.RoomUuid))
				{
					list2.Add(lobbyRoom);
				}
			}
			switch (provider)
			{
			case ENetworkType.Steam:
				mSteamRoomList = list2;
				break;
			case ENetworkType.Edgegap:
				mEdgegapRoomList = list2;
				break;
			default:
				mUOSRoomList = list2;
				break;
			}
			PublishRoomListSnapshot();
			if (provider == ENetworkType.Edgegap)
			{
				RefreshEdgegapLatencyAsync(cancellationToken).Forget();
			}
		}
		catch (OperationCanceledException)
		{
		}
		catch (Exception ex2)
		{
			DebugUtil.LogE("[Lobby]分批更新房间列表异常：" + ex2.Message);
		}
	}

	private void PublishRoomListSnapshot()
	{
		List<LobbyRoom> list = new List<LobbyRoom>((mUOSRoomList?.Count ?? 0) + (mSteamRoomList?.Count ?? 0) + (mEdgegapRoomList?.Count ?? 0));
		if (mUOSRoomList != null)
		{
			list.AddRange(mUOSRoomList);
		}
		if (mSteamRoomList != null)
		{
			list.AddRange(mSteamRoomList);
		}
		if (mEdgegapRoomList != null)
		{
			list.AddRange(mEdgegapRoomList);
		}
		SortLobbyRooms(list);
		mRoomList = list;
		NotifyRoomListUpdated();
	}

	private async UniTask RefreshAndPublishRoomPingAsync(CancellationToken cancellationToken)
	{
		try
		{
			await RefreshRegionPingAsync(cancellationToken);
			cancellationToken.ThrowIfCancellationRequested();
			if (!(cancellationToken != mRoomListCancellationToken))
			{
				NotifyRoomListUpdated();
			}
		}
		catch (OperationCanceledException)
		{
		}
		catch (Exception ex2)
		{
			DebugUtil.LogE("[Lobby]更新房间延迟异常：" + ex2.Message);
		}
	}

	private static string GetRoomListPreferredRegion(ELanguage language)
	{
		return language switch
		{
			ELanguage.zh => "CN", 
			ELanguage.en => "US", 
			ELanguage.ja => "JP", 
			ELanguage.ko => "KR", 
			ELanguage.ru => "RU", 
			ELanguage.fr => "FR", 
			ELanguage.de => "DE", 
			ELanguage.zht => "TW", 
			ELanguage.vi => "VN", 
			ELanguage.id => "ID", 
			ELanguage.th => "TH", 
			ELanguage.ms => "MY", 
			ELanguage.fil => "PH", 
			ELanguage.hi => "IN", 
			ELanguage.es => "ES", 
			ELanguage.ptBR => "BR", 
			ELanguage.pl => "PL", 
			ELanguage.it => "IT", 
			ELanguage.es419 => "MX", 
			ELanguage.uk => "UA", 
			_ => "US", 
		};
	}

	public void ResortRoomListForLanguage()
	{
		if (mRoomList != null && mRoomList.Count >= 2)
		{
			PublishRoomListSnapshot();
		}
	}

	private void SortLobbyRooms(List<LobbyRoom> rooms)
	{
		string roomListPreferredRegion = GetRoomListPreferredRegion(SingletonT<LocalizationMgr>.Instance.GetCurrentLanguage());
		mPreferredRegionRoomKeys.Clear();
		mFallbackRegionRoomKeys.Clear();
		for (int i = 0; i < rooms.Count; i++)
		{
			LobbyRoom lobbyRoom = rooms[i];
			ENetworkType networkType = UOSRoomUtility.GetNetworkType(lobbyRoom);
			(ENetworkType, string) tuple = (networkType, lobbyRoom.RoomUuid);
			string a = networkType switch
			{
				ENetworkType.Steam => UOSRoomUtility.GetSteamCountryCode(lobbyRoom), 
				ENetworkType.Edgegap => GetEdgegapRoomRegionDisplayName(lobbyRoom), 
				_ => GetRegionDisplayName(UOSRoomUtility.GetRegionId(lobbyRoom)), 
			};
			if (string.Equals(a, roomListPreferredRegion, StringComparison.OrdinalIgnoreCase))
			{
				mPreferredRegionRoomKeys.Add(tuple);
			}
			else if (string.Equals(a, "US", StringComparison.OrdinalIgnoreCase))
			{
				mFallbackRegionRoomKeys.Add(tuple);
			}
			if (!mRoomListRandomOrder.ContainsKey(tuple))
			{
				mRoomListRandomOrder.Add(tuple, mRoomListRandom.Next());
			}
		}
		if (mPreferredRegionRoomKeys.Count == 0)
		{
			mPreferredRegionRoomKeys.UnionWith(mFallbackRegionRoomKeys);
		}
		rooms.Sort(CompareLobbyRooms);
	}

	private int CompareLobbyRooms(LobbyRoom left, LobbyRoom right)
	{
		ENetworkType networkType = UOSRoomUtility.GetNetworkType(left);
		ENetworkType networkType2 = UOSRoomUtility.GetNetworkType(right);
		(ENetworkType, string) tuple = (networkType, left.RoomUuid);
		(ENetworkType, string) tuple2 = (networkType2, right.RoomUuid);
		bool flag = mPreferredRegionRoomKeys.Contains(tuple);
		bool flag2 = mPreferredRegionRoomKeys.Contains(tuple2);
		if (flag != flag2)
		{
			if (!flag)
			{
				return 1;
			}
			return -1;
		}
		string displayName = UOSRoomUtility.GetDisplayName(left);
		string displayName2 = UOSRoomUtility.GetDisplayName(right);
		bool flag3 = IsNumericRoomName(displayName);
		bool flag4 = IsNumericRoomName(displayName2);
		if (flag3 != flag4)
		{
			if (!flag3)
			{
				return -1;
			}
			return 1;
		}
		int num = mRoomListRandomOrder[tuple].CompareTo(mRoomListRandomOrder[tuple2]);
		if (num != 0)
		{
			return num;
		}
		int num2 = string.CompareOrdinal(left.RoomUuid, right.RoomUuid);
		if (num2 == 0)
		{
			return networkType.CompareTo(networkType2);
		}
		return num2;
	}

	private static bool IsNumericRoomName(string roomName)
	{
		if (string.IsNullOrEmpty(roomName))
		{
			return false;
		}
		for (int i = 0; i < roomName.Length; i++)
		{
			if (!char.IsDigit(roomName[i]))
			{
				return false;
			}
		}
		return true;
	}

	private void NotifyRoomListUpdated()
	{
		try
		{
			RoomListUpdated?.Invoke(RoomList);
		}
		catch (Exception ex)
		{
			DebugUtil.LogE("[Lobby]房间列表回调异常：" + ex.Message);
		}
	}

	private void NotifyRegionLatencyUpdated()
	{
		try
		{
			RegionLatencyUpdated?.Invoke();
		}
		catch (Exception ex)
		{
			DebugUtil.LogE("[Lobby]大区延迟回调异常：" + ex.Message);
		}
	}

	private async UniTask<List<LobbyRoom>> FetchSteamRoomListSafeAsync(CancellationToken cancellationToken, bool readyOnly, string preferredRegion)
	{
		try
		{
			if (!SteamManager.Initialized || !MonoSingletonT<SteamLobbyManager>.IsSingletonActive())
			{
				return null;
			}
			return await MonoSingletonT<SteamLobbyManager>.Instance.FetchPublicLobbyRoomsAsync(cancellationToken, readyOnly, preferredRegion);
		}
		catch (OperationCanceledException)
		{
			throw;
		}
		catch (Exception ex2)
		{
			DebugUtil.LogE("[Steam]查询公共房间异常：" + ex2.Message);
			return null;
		}
	}

	private async UniTask<List<LobbyRoom>> FetchRoomListSafeAsync(CancellationToken cancellationToken, bool readyOnly)
	{
		try
		{
			return await FetchRoomListAsync(cancellationToken, readyOnly);
		}
		catch (OperationCanceledException)
		{
			throw;
		}
		catch (Exception ex2)
		{
			DebugUtil.LogE("[UOS]查询房间列表异常：" + ex2.Message);
			return null;
		}
	}

	private async UniTask<List<LobbyRoom>> FetchRoomListAsync(CancellationToken cancellationToken, bool readyOnly)
	{
		List<LobbyRoom> rooms = new List<LobbyRoom>();
		cancellationToken.ThrowIfCancellationRequested();
		ListRoomResponse listRoomResponse = await LobbyServiceHelper.ListRoomAsync(new ListRoomRequest
		{
			Namespace = UOS_ROOMSPACE_NAME,
			Visibility = LobbyRoomVisibility.Public,
			Statuses = (readyOnly ? new List<LobbyRoomStatus> { LobbyRoomStatus.Ready } : new List<LobbyRoomStatus>
			{
				LobbyRoomStatus.Ready,
				LobbyRoomStatus.Running
			}),
			Start = 0,
			Count = 100
		}, cancellationToken);
		if (listRoomResponse == null || listRoomResponse.Code != 0)
		{
			DebugUtil.LogE($"[UOS]查询房间列表失败，code:{listRoomResponse?.Code}");
			return null;
		}
		if (listRoomResponse.Items != null)
		{
			for (int i = 0; i < listRoomResponse.Items.Count; i++)
			{
				LobbyRoom lobbyRoom = listRoomResponse.Items[i];
				if (UOSRoomUtility.IsVisibleInRoomList(lobbyRoom))
				{
					rooms.Add(lobbyRoom);
				}
			}
		}
		return rooms;
	}

	public async UniTask<bool> ChangeUOSRoomStatusAsync(LobbyRoomStatus status, CancellationToken cancellationToken = default(CancellationToken))
	{
		cancellationToken.ThrowIfCancellationRequested();
		if (!IsHost() || GameRoot.Inst == null || GameRoot.Inst.NetworkType != ENetworkType.UOS || !MonoSingletonT<RoomManager>.IsSingletonActive() || string.IsNullOrEmpty(UOSRoomUUID) || !GameUtility.IsSixCharacterRoomCode(UOSRoomCode))
		{
			return false;
		}
		if (status != LobbyRoomStatus.Ready && status != LobbyRoomStatus.Running)
		{
			DebugUtil.LogE($"[UOS]不支持的房间目标状态，status:{status}");
			return false;
		}
		UOSRoomStatusUpdate uOSRoomStatusUpdate = mUOSRoomStatusUpdate;
		if (uOSRoomStatusUpdate != null && !IsCurrentUOSRoomStatusUpdate(uOSRoomStatusUpdate))
		{
			uOSRoomStatusUpdate.Queue.Invalidate();
			CancelUOSRoomStatusUpdate(uOSRoomStatusUpdate);
			uOSRoomStatusUpdate = null;
		}
		bool num = uOSRoomStatusUpdate == null;
		if (num)
		{
			uOSRoomStatusUpdate = (mUOSRoomStatusUpdate = new UOSRoomStatusUpdate(UOSRoomUUID, UOSRoomCode, MonoSingletonT<RoomManager>.Instance.SettingsSession, this.GetCancellationTokenOnDestroy()));
		}
		uOSRoomStatusUpdate.Queue.Request(status == LobbyRoomStatus.Running);
		if (num)
		{
			ProcessUOSRoomStatusUpdatesAsync(uOSRoomStatusUpdate).Forget(LogUOSRoomStatusFailure);
		}
		return await uOSRoomStatusUpdate.Completion.Task.AttachExternalCancellation(cancellationToken);
	}

	private bool IsCurrentUOSRoomStatusUpdate(UOSRoomStatusUpdate update)
	{
		if (mUOSRoomStatusUpdate == update && !update.Cancellation.IsCancellationRequested)
		{
			return MatchesUOSRoomStatusSession(update);
		}
		return false;
	}

	private bool MatchesUOSRoomStatusSession(UOSRoomStatusUpdate update)
	{
		if (GameRoot.Inst != null && GameRoot.Inst.NetworkType == ENetworkType.UOS && IsHost() && MonoSingletonT<RoomManager>.IsSingletonActive() && MonoSingletonT<RoomManager>.Instance.SettingsSession == update.Session && UOSRoomUUID == update.RoomUuid)
		{
			return UOSRoomCode == update.RoomCode;
		}
		return false;
	}

	private async UniTask WatchUOSRoomStatusSessionAsync(UOSRoomStatusUpdate update)
	{
		try
		{
			await UniTask.WaitUntil(() => !IsCurrentUOSRoomStatusUpdate(update), PlayerLoopTiming.Update, update.Cancellation.Token);
			update.Queue.Invalidate();
			CancelUOSRoomStatusUpdate(update);
		}
		catch (OperationCanceledException)
		{
		}
		catch (Exception exception)
		{
			LogUOSRoomStatusFailure(exception);
			update.Queue.Invalidate();
			CancelUOSRoomStatusUpdate(update);
		}
	}

	private async UniTask ProcessUOSRoomStatusUpdatesAsync(UOSRoomStatusUpdate update)
	{
		bool success = false;
		UOSRoomAdminSession adminSession = mUOSRoomAdminSession;
		UniTask monitor = WatchUOSRoomStatusSessionAsync(update);
		try
		{
			bool started;
			while (IsCurrentUOSRoomStatusUpdate(update) && update.Queue.TryTake(out started))
			{
				LobbyRoomStatus target = (started ? LobbyRoomStatus.Running : LobbyRoomStatus.Ready);
				try
				{
					QueryRoomResponse queryRoomResponse = await SteamLobbyRoomClient.ChangeRoomStatusAsync(mLobbyFunctionUrl, update.RoomUuid, update.RoomCode, target, adminSession, update.Cancellation.Token);
					if (!IsCurrentUOSRoomStatusUpdate(update))
					{
						return;
					}
					success = queryRoomResponse != null && queryRoomResponse.Code == 0 && queryRoomResponse.RoomUuid == update.RoomUuid && queryRoomResponse.Status == target;
					if (!success)
					{
						DebugUtil.LogE($"[UOS][RoomStatus] 响应未确认目标状态，Code={queryRoomResponse?.Code}");
					}
					continue;
				}
				catch (OperationCanceledException) when (update.Cancellation.IsCancellationRequested)
				{
				}
				catch (Exception exception)
				{
					success = false;
					LogUOSRoomStatusFailure(exception);
					continue;
				}
				finally
				{
					update.Queue.Complete();
				}
				return;
			}
			if (!success && IsCurrentUOSRoomStatusUpdate(update))
			{
				MonoSingletonT<GameNotifyManager>.Instance.ShowCommonNotify(SingletonT<LocalizationMgr>.Instance.GetText("RoomTips_UpdateRoomInfoFail"), null, 3f);
			}
		}
		catch (OperationCanceledException)
		{
			success = false;
		}
		catch (Exception exception2)
		{
			success = false;
			LogUOSRoomStatusFailure(exception2);
		}
		finally
		{
			bool current = IsCurrentUOSRoomStatusUpdate(update);
			update.Queue.Invalidate();
			if (mUOSRoomStatusUpdate == update)
			{
				mUOSRoomStatusUpdate = null;
			}
			CancelUOSRoomStatusUpdate(update);
			try
			{
				await monitor;
			}
			finally
			{
				update.Cancellation.Dispose();
				update.Completion.TrySetResult((current & success) && MatchesUOSRoomStatusSession(update));
			}
		}
	}

	private static void CancelUOSRoomStatusUpdate(UOSRoomStatusUpdate update)
	{
		try
		{
			update.Cancellation.Cancel();
		}
		catch (Exception exception)
		{
			LogUOSRoomStatusFailure(exception);
		}
	}

	private static void LogUOSRoomStatusFailure(Exception exception)
	{
		if (exception is SteamLobbyRoomException ex)
		{
			DebugUtil.LogE($"[UOS][RoomStatus] Code={ex.Code}, HTTP={ex.HttpStatusCode}");
		}
		else
		{
			DebugUtil.LogE("[UOS][RoomStatus] Type=" + exception.GetType().Name);
		}
	}

	public void SetRoomStarted(bool started)
	{
		if (IsHost())
		{
			if (GameRoot.Inst != null && GameRoot.Inst.NetworkType == ENetworkType.Edgegap)
			{
				SetEdgegapRoomStartedAsync(started).Forget();
			}
			else if (GameRoot.Inst != null && GameRoot.Inst.NetworkType == ENetworkType.UOS)
			{
				ChangeUOSRoomStatusAsync(started ? LobbyRoomStatus.Running : LobbyRoomStatus.Ready).Forget(LogUOSRoomStatusFailure);
			}
			else if (GameRoot.Inst != null && GameRoot.Inst.NetworkType == ENetworkType.Steam && MonoSingletonT<SteamLobbyManager>.IsSingletonActive())
			{
				MonoSingletonT<SteamLobbyManager>.Instance.SetLobbyRoomStarted(started);
			}
			else if (GameRoot.Inst != null && GameRoot.Inst.NetworkType == ENetworkType.Local)
			{
				PortLanDiscovery.SetHostInGame(started);
			}
		}
	}

	public int GetRegionLatencyMs(string regionNameOrId)
	{
		if (string.IsNullOrWhiteSpace(regionNameOrId))
		{
			return -1;
		}
		string text = ResolveRegionId(regionNameOrId);
		if (!string.IsNullOrWhiteSpace(text) && mRegionLatencyById.TryGetValue(text, out var value))
		{
			return value;
		}
		return -1;
	}

	private string ResolveRegionId(string regionNameOrId)
	{
		if (mRegionIdByName.TryGetValue(regionNameOrId, out var value))
		{
			return value;
		}
		if (string.Equals(regionNameOrId, "Shanghai", StringComparison.OrdinalIgnoreCase))
		{
			return "cn-shanghai";
		}
		return regionNameOrId;
	}

	public string GetRegionLatencyText(string regionId)
	{
		int regionLatencyMs = GetRegionLatencyMs(regionId);
		if (regionLatencyMs < 0)
		{
			return "--";
		}
		return $"{regionLatencyMs} ms";
	}

	public string GetRegionDisplayName(string regionId)
	{
		if (!string.IsNullOrWhiteSpace(regionId))
		{
			return GetUOSRegionDisplayCode(regionId);
		}
		return "--";
	}

	public async UniTask RefreshRegionPingAsync(CancellationToken cancellationToken = default(CancellationToken))
	{
		cancellationToken.ThrowIfCancellationRequested();
		if (mHasRegionPingSnapshot && Time.unscaledTime < mNextRegionPingRefreshTime)
		{
			return;
		}
		if (mRefreshingRegionPing)
		{
			while (mRefreshingRegionPing)
			{
				cancellationToken.ThrowIfCancellationRequested();
				await UniTask.Yield(cancellationToken);
			}
			cancellationToken.ThrowIfCancellationRequested();
			if (mHasRegionPingSnapshot && Time.unscaledTime < mNextRegionPingRefreshTime)
			{
				return;
			}
		}
		mRefreshingRegionPing = true;
		bool cancelled = false;
		try
		{
			if (mPingEndpoints == null || mPingEndpoints.Count == 0 || Time.unscaledTime >= mNextPingEndpointRefreshTime)
			{
				List<UOSPingEndpoint> list = await FetchPingEndpointsAsync(cancellationToken);
				cancellationToken.ThrowIfCancellationRequested();
				if (list != null && list.Count > 0)
				{
					mPingEndpoints = list;
					mNextPingEndpointRefreshTime = Time.unscaledTime + 300f;
				}
			}
			if (mPingEndpoints == null || mPingEndpoints.Count == 0)
			{
				return;
			}
			Dictionary<string, int> regionLatencyById = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
			Dictionary<string, string> regionIdByName = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
			for (int i = 0; i < mPingEndpoints.Count; i++)
			{
				UOSPingEndpoint endpoint = mPingEndpoints[i];
				if (endpoint != null && !string.IsNullOrWhiteSpace(endpoint.regionId))
				{
					regionIdByName[endpoint.regionId] = endpoint.regionId;
					if (!string.IsNullOrWhiteSpace(endpoint.regionName))
					{
						regionIdByName[endpoint.regionName] = endpoint.regionId;
					}
					int num = await PingUdpAsync(endpoint.udpEndpoint, endpoint.udpPort, cancellationToken);
					cancellationToken.ThrowIfCancellationRequested();
					if (num >= 0)
					{
						regionLatencyById[endpoint.regionId] = num;
					}
				}
			}
			cancellationToken.ThrowIfCancellationRequested();
			mRegionLatencyById.Clear();
			foreach (KeyValuePair<string, int> item in regionLatencyById)
			{
				mRegionLatencyById.Add(item.Key, item.Value);
			}
			mRegionIdByName.Clear();
			foreach (KeyValuePair<string, string> item2 in regionIdByName)
			{
				mRegionIdByName.Add(item2.Key, item2.Value);
			}
		}
		catch (OperationCanceledException)
		{
			cancelled = true;
		}
		catch (Exception ex2)
		{
			DebugUtil.LogE("[UOS]刷新大区延迟异常：" + ex2.Message);
		}
		finally
		{
			mRefreshingRegionPing = false;
			if (!cancelled && !cancellationToken.IsCancellationRequested)
			{
				mHasRegionPingSnapshot = true;
				mNextRegionPingRefreshTime = Time.unscaledTime + 30f;
				NotifyRegionLatencyUpdated();
			}
		}
	}

	private async UniTask<List<UOSPingEndpoint>> FetchPingEndpointsAsync(CancellationToken cancellationToken)
	{
		cancellationToken.ThrowIfCancellationRequested();
		if (!Uri.TryCreate(mLobbyFunctionUrl, UriKind.Absolute, out var result) || result.Scheme != Uri.UriSchemeHttps || string.IsNullOrEmpty(result.Host) || !string.IsNullOrEmpty(result.UserInfo) || !string.IsNullOrEmpty(result.Query) || !string.IsNullOrEmpty(result.Fragment))
		{
			DebugUtil.LogE("[UOS]获取探测节点需要有效的云函数 HTTPS 地址。");
			return null;
		}
		UriBuilder uriBuilder = new UriBuilder(result)
		{
			Query = "action=getPingEndpoints"
		};
		using UnityWebRequest request = UnityWebRequest.Get(uriBuilder.Uri);
		request.timeout = 10;
		request.redirectLimit = 0;
		Stopwatch stopwatch = Stopwatch.StartNew();
		try
		{
			UnityWebRequestAsyncOperation operation = request.SendWebRequest();
			while (!operation.isDone)
			{
				cancellationToken.ThrowIfCancellationRequested();
				if (stopwatch.Elapsed.TotalSeconds >= 10.0 || request.downloadedBytes > 65536)
				{
					throw new InvalidOperationException("云函数探测节点请求超时或响应过大。");
				}
				await UniTask.Yield(PlayerLoopTiming.Update);
			}
			cancellationToken.ThrowIfCancellationRequested();
			if (request.result != UnityWebRequest.Result.Success || request.responseCode != 200 || request.downloadedBytes > 65536)
			{
				DebugUtil.LogE($"[UOS]获取云函数探测节点失败，HTTP:{request.responseCode}");
				return null;
			}
			return ParseUOSPingEndpointsResponse(request.downloadHandler.text);
		}
		catch (OperationCanceledException)
		{
			throw;
		}
		catch (Exception)
		{
			DebugUtil.LogE("[UOS]获取云函数探测节点失败，将保留已有节点。");
			return null;
		}
		finally
		{
			if (!request.isDone)
			{
				request.Abort();
			}
		}
	}

	private static List<UOSPingEndpoint> ParseUOSPingEndpointsResponse(string json)
	{
		try
		{
			if (string.IsNullOrWhiteSpace(json) || json.Length > 65536)
			{
				throw new InvalidOperationException();
			}
			using StringReader reader = new StringReader(json);
			using JsonTextReader jsonTextReader = new JsonTextReader(reader)
			{
				DateParseHandling = DateParseHandling.None,
				MaxDepth = 8
			};
			JToken jToken = JToken.ReadFrom(jsonTextReader, new JsonLoadSettings
			{
				DuplicatePropertyNameHandling = DuplicatePropertyNameHandling.Error
			});
			if (!jsonTextReader.Read() && jToken.Type == JTokenType.Object)
			{
				JToken? jToken2 = jToken["ok"];
				if (jToken2 != null && jToken2.Type == JTokenType.Boolean && jToken["ok"].Value<bool>())
				{
					JToken? jToken3 = jToken["data"];
					if (jToken3 != null && jToken3.Type == JTokenType.Object)
					{
						JToken jToken4 = jToken["data"]["pingServiceEndpoints"];
						if (jToken4 == null || jToken4.Type != JTokenType.Array || ((JContainer)jToken4).Count == 0 || ((JContainer)jToken4).Count > 64)
						{
							throw new InvalidOperationException();
						}
						HashSet<string> hashSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
						List<UOSPingEndpoint> list = new List<UOSPingEndpoint>();
						foreach (JToken item in (IEnumerable<JToken>)jToken4)
						{
							if (item.Type == JTokenType.Object)
							{
								JToken? jToken5 = item["regionId"];
								if (jToken5 != null && jToken5.Type == JTokenType.String)
								{
									JToken? jToken6 = item["udpEndpoint"];
									if (jToken6 != null && jToken6.Type == JTokenType.String)
									{
										JToken? jToken7 = item["udpPort"];
										if (jToken7 != null && jToken7.Type == JTokenType.Integer)
										{
											string text = item["regionId"].Value<string>();
											string text2 = item["udpEndpoint"].Value<string>();
											long num = item["udpPort"].Value<long>();
											if (!Regex.IsMatch(text, "\\A[a-zA-Z0-9][a-zA-Z0-9_-]{0,127}\\z") || !hashSet.Add(text) || text2.Length > 253 || Uri.CheckHostName(text2) == UriHostNameType.Unknown || num < 1 || num > 65535)
											{
												throw new InvalidOperationException();
											}
											JToken jToken8 = item["regionName"];
											if (jToken8 != null && jToken8.Type != JTokenType.Null && jToken8.Type != JTokenType.String)
											{
												throw new InvalidOperationException();
											}
											string text3 = ((jToken8 != null && jToken8.Type == JTokenType.String) ? jToken8.Value<string>() : text);
											if (text3.Length > 128)
											{
												throw new InvalidOperationException();
											}
											string text4 = text3;
											foreach (char c in text4)
											{
												if (c < ' ' || c == '\u007f')
												{
													throw new InvalidOperationException();
												}
											}
											list.Add(new UOSPingEndpoint
											{
												regionId = text,
												regionName = text3,
												udpEndpoint = text2,
												udpPort = (int)num
											});
											continue;
										}
									}
								}
							}
							throw new InvalidOperationException();
						}
						return list;
					}
				}
			}
			throw new InvalidOperationException();
		}
		catch (Exception)
		{
			throw new InvalidOperationException("云函数探测节点响应格式不正确。");
		}
	}

	private static async UniTask<int> PingUdpAsync(string host, int port, CancellationToken cancellationToken)
	{
		if (string.IsNullOrEmpty(host) || port <= 0)
		{
			return -1;
		}
		return await UniTask.RunOnThreadPool(() =>
		{
			try
			{
				using UdpClient udpClient = new UdpClient();
				udpClient.Client.ReceiveTimeout = 1000;
				udpClient.Connect(host, port);
				byte[] bytes = Encoding.ASCII.GetBytes(DateTimeOffset.UtcNow.ToUnixTimeMilliseconds().ToString());
				udpClient.Send(bytes, bytes.Length);
				IPEndPoint remoteEP = new IPEndPoint(IPAddress.Any, 0);
				byte[] bytes2 = udpClient.Receive(ref remoteEP);
				if (!long.TryParse(Encoding.ASCII.GetString(bytes2), out var result))
				{
					return -1;
				}
				long num = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() - result;
				return (int)((num >= 0) ? num : (-1));
			}
			catch (Exception)
			{
				return -1;
			}
		}, configureAwait: true, cancellationToken);
	}

	private static string GetUOSRegionDisplayCode(string regionId)
	{
		if (string.Equals(regionId, "shanghai", StringComparison.OrdinalIgnoreCase) || string.Equals(regionId, "cn-shanghai", StringComparison.OrdinalIgnoreCase))
		{
			return "CN";
		}
		return regionId.ToUpperInvariant();
	}

	internal bool IsClientJoinPending(int version)
	{
		if (mCheckNetTimeOut)
		{
			return version == mClientJoinVersion;
		}
		return false;
	}

	internal bool TryEndClientJoin(int version)
	{
		if (!IsClientJoinPending(version))
		{
			return false;
		}
		EndCheckTimeOut();
		return true;
	}

	private void StartCheckTimeOut(bool edgegap = false)
	{
		if (!mCheckNetTimeOut)
		{
			mClientJoinVersion++;
			mClientJoinEnded = false;
			mCheckNetTimeOut = true;
			mClientJoinStartedAt = Time.realtimeSinceStartupAsDouble;
			mClientJoinTimeoutSeconds = (edgegap ? 60.0 : 45.0);
			mClientLoginConnection = null;
			mJoinFailureHandled = false;
			mClientConnectionTimedOut = false;
		}
	}

	private void EndCheckTimeOut()
	{
		mClientJoinEnded = true;
		mCheckNetTimeOut = false;
		mClientJoinStartedAt = 0.0;
		mClientLoginConnection = null;
	}

	private bool BeginClientLogin(NetworkConnectionToServer connection)
	{
		if (IsHost())
		{
			return true;
		}
		if (!mCheckNetTimeOut || connection == null || !NetworkClient.isConnected)
		{
			return false;
		}
		mClientLoginConnection = connection;
		CheckNetTimeOut();
		return mCheckNetTimeOut;
	}

	internal bool IsClientLoginPending(NetworkConnectionToServer connection, int version)
	{
		if (version != mClientJoinVersion || connection == null || !NetworkClient.isConnected || connection != NetworkClient.connection)
		{
			return false;
		}
		if (IsHost())
		{
			return true;
		}
		if (!mClientJoinEnded && mCheckNetTimeOut && connection == mClientLoginConnection)
		{
			return Time.realtimeSinceStartupAsDouble - mClientJoinStartedAt < mClientJoinTimeoutSeconds;
		}
		return false;
	}

	internal bool TryCompleteClientLogin(NetworkConnectionToServer connection, int version)
	{
		if (!IsClientLoginPending(connection, version))
		{
			return false;
		}
		EndCheckTimeOut();
		return true;
	}

	internal bool TryFailClientLogin(NetworkConnectionToServer connection, int version, out EClientLoginFailure failure)
	{
		failure = EClientLoginFailure.None;
		if (version != mClientJoinVersion || mClientJoinEnded || IsHost() || (NetworkClient.connection != null && connection != NetworkClient.connection) || IsClientLoginPending(connection, version))
		{
			return false;
		}
		if (mCheckNetTimeOut && Time.realtimeSinceStartupAsDouble - mClientJoinStartedAt >= mClientJoinTimeoutSeconds)
		{
			failure = EClientLoginFailure.Timeout;
		}
		else if (connection == null || !NetworkClient.isConnected)
		{
			failure = EClientLoginFailure.ConnectionLost;
		}
		else
		{
			failure = EClientLoginFailure.StateInvalid;
		}
		UnityEngine.Debug.LogWarning($"[NetManager]登录状态检查失败，等待用户确认返回登录。reason={failure}, connected={NetworkClient.isConnected}, timerActive={mCheckNetTimeOut}");
		SteamNetworkStat result = ((failure == EClientLoginFailure.Timeout) ? NetworkJoinTimeoutReason : SteamNetworkStat.JoinOtherFailed);
		RecordNetworkJoinResult(result, failure switch
		{
			EClientLoginFailure.ConnectionLost => JoinFailureDetail.ConnectionFailed, 
			EClientLoginFailure.StateInvalid => JoinFailureDetail.ClientStateFailed, 
			_ => JoinFailureDetail.Timeout, 
		});
		mJoinFailureHandled = true;
		EndCheckTimeOut();
		return true;
	}

	private void CheckNetTimeOut()
	{
		if (mCheckNetTimeOut && !(Time.realtimeSinceStartupAsDouble - mClientJoinStartedAt < mClientJoinTimeoutSeconds))
		{
			RecordNetworkJoinResult(NetworkJoinTimeoutReason);
			mJoinFailureHandled = true;
			EndCheckTimeOut();
			HandleClientJoinTimeout();
		}
	}

	private void TrackServerLogin(NetworkConnectionToClient connection)
	{
		if (connection != null && !(connection is LocalConnectionToClient) && connection != NetworkServer.localConnection && !mPendingServerLogins.ContainsKey(connection) && !mPendingServerRoomJoins.ContainsKey(connection))
		{
			mPendingServerLogins.Add(connection, Time.realtimeSinceStartupAsDouble + 45.0);
		}
	}

	internal bool CanProcessServerLogin(NetworkConnectionToClient connection)
	{
		if (connection == null || !NetworkServer.active)
		{
			return false;
		}
		if (connection == NetworkServer.localConnection)
		{
			return true;
		}
		if (!NetworkServer.connections.TryGetValue(connection.connectionId, out var value) || value != connection)
		{
			return false;
		}
		if (mPendingServerLogins.TryGetValue(connection, out var value2) && Time.realtimeSinceStartupAsDouble < value2)
		{
			return true;
		}
		mPendingServerLogins.Remove(connection);
		connection.Disconnect();
		return false;
	}

	internal bool BeginServerRoomJoin(NetworkConnectionToClient connection)
	{
		if (connection != null && mPendingServerRoomJoins.ContainsKey(connection))
		{
			return CanProcessServerRoomJoin(connection);
		}
		if (!CanProcessServerLogin(connection))
		{
			return false;
		}
		if (connection == NetworkServer.localConnection)
		{
			return true;
		}
		double num = ((mRoomJoinTimeoutSeconds > 0f && !float.IsInfinity(mRoomJoinTimeoutSeconds)) ? ((double)mRoomJoinTimeoutSeconds) : 120.0);
		mPendingServerLogins.Remove(connection);
		mPendingServerRoomJoins.Add(connection, Time.realtimeSinceStartupAsDouble + num);
		return true;
	}

	internal bool CanProcessServerRoomJoin(NetworkConnectionToClient connection)
	{
		if (connection == null || !NetworkServer.active)
		{
			return false;
		}
		if (connection == NetworkServer.localConnection)
		{
			return true;
		}
		if (NetworkServer.connections.TryGetValue(connection.connectionId, out var value) && value == connection && mPendingServerRoomJoins.TryGetValue(connection, out var value2) && Time.realtimeSinceStartupAsDouble < value2)
		{
			return true;
		}
		ExpireServerRoomJoin(connection);
		return false;
	}

	internal void CompleteServerRoomJoin(NetworkConnectionToClient connection)
	{
		if (connection != null)
		{
			mPendingServerRoomJoins.Remove(connection);
		}
	}

	private void ExpireServerRoomJoin(NetworkConnectionToClient connection)
	{
		CompleteServerLogin(connection);
		MonoSingletonT<RoomManager>.Instance.GetLoginMessageHandler()?.RejectPendingRoomJoin(connection);
		if (NetworkServer.active && NetworkServer.connections.TryGetValue(connection.connectionId, out var value) && value == connection)
		{
			UnityEngine.Debug.LogWarning($"[NetManager]连接 {connection.connectionId} 未在期限内完成正式入房，断开连接。");
			connection.Disconnect();
		}
	}

	internal void CompleteServerLogin(NetworkConnectionToClient connection)
	{
		if (connection != null)
		{
			mPendingServerLogins.Remove(connection);
			mPendingServerRoomJoins.Remove(connection);
		}
	}

	private void CheckServerLoginTimeouts()
	{
		if (!NetworkServer.active || (mPendingServerLogins.Count == 0 && mPendingServerRoomJoins.Count == 0))
		{
			return;
		}
		double realtimeSinceStartupAsDouble = Time.realtimeSinceStartupAsDouble;
		if (realtimeSinceStartupAsDouble < mNextServerLoginCheckAt)
		{
			return;
		}
		mNextServerLoginCheckAt = realtimeSinceStartupAsDouble + 0.5;
		mExpiredServerLogins.Clear();
		foreach (KeyValuePair<NetworkConnectionToClient, double> mPendingServerRoomJoin in mPendingServerRoomJoins)
		{
			if (realtimeSinceStartupAsDouble >= mPendingServerRoomJoin.Value || !NetworkServer.connections.TryGetValue(mPendingServerRoomJoin.Key.connectionId, out var value) || value != mPendingServerRoomJoin.Key)
			{
				mExpiredServerLogins.Add(mPendingServerRoomJoin.Key);
			}
		}
		for (int i = 0; i < mExpiredServerLogins.Count; i++)
		{
			ExpireServerRoomJoin(mExpiredServerLogins[i]);
		}
		mExpiredServerLogins.Clear();
		foreach (KeyValuePair<NetworkConnectionToClient, double> mPendingServerLogin in mPendingServerLogins)
		{
			if (realtimeSinceStartupAsDouble >= mPendingServerLogin.Value || !NetworkServer.connections.TryGetValue(mPendingServerLogin.Key.connectionId, out var value2) || value2 != mPendingServerLogin.Key)
			{
				mExpiredServerLogins.Add(mPendingServerLogin.Key);
			}
		}
		for (int j = 0; j < mExpiredServerLogins.Count; j++)
		{
			NetworkConnectionToClient networkConnectionToClient = mExpiredServerLogins[j];
			mPendingServerLogins.Remove(networkConnectionToClient);
			if (NetworkServer.active && NetworkServer.connections.TryGetValue(networkConnectionToClient.connectionId, out var value3) && value3 == networkConnectionToClient)
			{
				UnityEngine.Debug.LogWarning($"[NetManager]连接 {networkConnectionToClient.connectionId} 在 45 秒内未完成登录，断开连接。");
				networkConnectionToClient.Disconnect();
			}
		}
		mExpiredServerLogins.Clear();
	}

	private void ClearServerLoginTimeouts()
	{
		mPendingServerLogins.Clear();
		mPendingServerRoomJoins.Clear();
		mExpiredServerLogins.Clear();
		mNextServerLoginCheckAt = 0.0;
	}

	public async UniTask<bool> UpdateCurrentRoomSettingsAsync(string roomName, int playerLimit, bool isPrivate)
	{
		return (await SaveRoomSettingsAsync(roomName, playerLimit, isPrivate)).Item1;
	}

	internal async UniTask<(bool Saved, Exception Error)> SaveRoomSettingsAsync(string roomName, int playerLimit, bool isPrivate)
	{
		if (!IsHost())
		{
			return (false, null);
		}
		bool updatingUOS = GameRoot.Inst.NetworkType == ENetworkType.UOS;
		int session = MonoSingletonT<RoomManager>.Instance.SettingsSession;
		if (updatingUOS && UOSSettingsUpdating && mUOSSettingsUpdateSession == session)
		{
			return (false, null);
		}
		if (updatingUOS)
		{
			mUOSSettingsUpdateSession = session;
			UOSSettingsUpdating = true;
		}
		try
		{
			if (updatingUOS)
			{
				return (await UpdateUOSRoomSettingsViaCloudAsync(roomName, playerLimit, isPrivate, session), null);
			}
			if (GameRoot.Inst.NetworkType == ENetworkType.Steam)
			{
				bool item = SteamManager.Initialized && MonoSingletonT<SteamLobbyManager>.IsSingletonActive() && MonoSingletonT<SteamLobbyManager>.Instance.UpdateCurrentRoomSettings(roomName, playerLimit, isPrivate);
				return (item, null);
			}
			if (GameRoot.Inst.NetworkType == ENetworkType.Edgegap)
			{
				return await UpdateEdgegapSettingsAsync(roomName, playerLimit, isPrivate);
			}
			return (true, null);
		}
		catch (OperationCanceledException)
		{
			return (false, null);
		}
		catch (Exception exception)
		{
			LogUOSRoomSettingsError("更新房间设置失败", exception);
			return (false, null);
		}
		finally
		{
			if (updatingUOS && mUOSSettingsUpdateSession == session)
			{
				UOSSettingsUpdating = false;
			}
		}
	}

	private async UniTask<bool> UpdateUOSRoomSettingsViaCloudAsync(string roomName, int playerLimit, bool isPrivate, int session)
	{
		UOSRoomAdminSession adminSession = mUOSRoomAdminSession;
		string roomUuid = UOSRoomUUID;
		string roomCode = UOSRoomCode;
		RelayTransportMirror relay = Transport.active as RelayTransportMirror;
		if (!IsCurrentUOSSettingsSession(roomUuid, session, relay) || string.IsNullOrWhiteSpace(roomName) || playerLimit < 1 || playerLimit > MonoSingletonT<RoomManager>.Instance.CurrentRoom.MaxPlayers)
		{
			return false;
		}
		roomName = roomName.Trim();
		using CancellationTokenSource cancellation = CancellationTokenSource.CreateLinkedTokenSource(this.GetCancellationTokenOnDestroy());
		UniTask sessionMonitor = CancelUOSSettingsOnSessionEndAsync(roomUuid, session, relay, cancellation);
		CancellationToken token = cancellation.Token;
		bool result;
		try
		{
			QueryRoomResponse current;
			using (CancellationTokenSource queryTimeout = CancellationTokenSource.CreateLinkedTokenSource(token))
			{
				using (queryTimeout.CancelAfterSlim(TimeSpan.FromSeconds(10.0), DelayType.Realtime))
				{
					current = await LobbyServiceHelper.QueryRoomAsync(roomUuid, queryTimeout.Token);
				}
			}
			if (!IsCurrentUOSSettingsSession(roomUuid, session, relay) || !CanApplyUOSSettingsSnapshot(current, roomUuid, roomCode) || playerLimit > current.MaxPlayers)
			{
				result = false;
			}
			else
			{
				string previousJoinCode = ((current.Visibility == LobbyRoomVisibility.Private) ? UOSJoinCode : string.Empty);
				if (current.Visibility == LobbyRoomVisibility.Private && !UOSRoomInvite.IsValidJoinCode(previousJoinCode))
				{
					result = false;
				}
				else
				{
					int previousPlayerLimit = (int)Math.Min((uint)MonoSingletonT<RoomManager>.Instance.CurrentRoom.MaxPlayers, UOSRoomUtility.GetPlayerLimit(current.CustomProperties, (uint)current.MaxPlayers));
					LobbyRoomVisibility visibility = ((!isPrivate) ? LobbyRoomVisibility.Public : LobbyRoomVisibility.Private);
					string nextJoinCode = ((!isPrivate) ? string.Empty : ((current.Visibility == LobbyRoomVisibility.Private) ? previousJoinCode : UOSRoomInvite.CreateJoinCode()));
					string privateJoinCode = ((current.Visibility == LobbyRoomVisibility.Private) ? previousJoinCode : nextJoinCode);
					bool committed = false;
					bool rollbackNeeded = true;
					bool flag;
					try
					{
						_ = 1;
						try
						{
							QueryRoomResponse queryRoomResponse = await SteamLobbyRoomClient.UpdateRoomAsync(mLobbyFunctionUrl, roomUuid, roomCode, roomName, playerLimit, visibility, nextJoinCode, adminSession, token);
							if (!IsCurrentUOSSettingsSession(roomUuid, session, relay))
							{
								flag = false;
							}
							else
							{
								relay.Room.UpdateCustomProperties(UOSRoomSettingsProperties.Copy(queryRoomResponse.CustomProperties));
								UOSJoinCode = nextJoinCode;
								relay.SetJoinCode(nextJoinCode);
								committed = true;
								flag = true;
							}
						}
						catch (SteamLobbyRoomException ex)
						{
							rollbackNeeded = !ex.Code.StartsWith("STEAM_", StringComparison.Ordinal) && (ex.HttpStatusCode < 400 || ex.HttpStatusCode >= 500);
							throw;
						}
					}
					finally
					{
						if (!committed && !token.IsCancellationRequested && IsCurrentUOSSettingsSession(roomUuid, session, relay))
						{
							if (rollbackNeeded)
							{
								try
								{
									QueryRoomResponse queryRoomResponse2 = await SteamLobbyRoomClient.UpdateRoomAsync(mLobbyFunctionUrl, roomUuid, roomCode, current.Name, previousPlayerLimit, current.Visibility, previousJoinCode, adminSession, token);
									if (IsCurrentUOSSettingsSession(roomUuid, session, relay))
									{
										relay.Room.UpdateCustomProperties(UOSRoomSettingsProperties.Copy(queryRoomResponse2.CustomProperties));
										UOSJoinCode = previousJoinCode;
										relay.SetJoinCode(previousJoinCode);
									}
								}
								catch (Exception exception)
								{
									LogUOSRoomSettingsError("恢复旧房间设置失败", exception);
								}
							}
							await ReconcileUOSRoomAfterRollbackAsync(roomUuid, roomCode, session, relay, privateJoinCode, token);
						}
					}
					result = flag;
				}
			}
		}
		finally
		{
			cancellation.Cancel();
			await sessionMonitor;
		}
		return result;
	}

	private bool IsCurrentUOSSettingsSession(string roomUuid, int session, RelayTransportMirror relay)
	{
		if (this != null && GameRoot.Inst != null && GameRoot.Inst.NetworkType == ENetworkType.UOS && IsHost() && !string.IsNullOrEmpty(roomUuid) && UOSRoomUUID == roomUuid && MonoSingletonT<RoomManager>.IsSingletonActive() && GameUtility.IsSixCharacterRoomCode(UOSRoomCode) && MonoSingletonT<RoomManager>.Instance.SettingsSession == session && MonoSingletonT<RoomManager>.Instance.CurrentRoom != null && relay != null && Transport.active == relay && relay.IsConnected() && relay.Room != null)
		{
			return relay.Room.ID == roomUuid;
		}
		return false;
	}

	private async UniTask CancelUOSSettingsOnSessionEndAsync(string roomUuid, int session, RelayTransportMirror relay, CancellationTokenSource cancellation)
	{
		try
		{
			await UniTask.WaitUntil(() => !IsCurrentUOSSettingsSession(roomUuid, session, relay), PlayerLoopTiming.Update, cancellation.Token);
			cancellation.Cancel();
		}
		catch (OperationCanceledException)
		{
		}
	}

	private bool CanApplyUOSSettingsSnapshot(QueryRoomResponse response, string roomUuid, string roomCode)
	{
		if (UOSRoomSettingsRecovery.TryRead(response, roomUuid, UOSUID, out var _, out var _) && string.Equals(response.RoomCode, roomCode, StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(response.Name) && response.MaxPlayers > 0)
		{
			return response.CustomProperties != null;
		}
		return false;
	}

	private async UniTask ReconcileUOSRoomAfterRollbackAsync(string roomUuid, string roomCode, int settingsSession, RelayTransportMirror relay, string privateJoinCode, CancellationToken cancellationToken)
	{
		QueryRoomResponse actual = null;
		try
		{
			using CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
			using (timeout.CancelAfterSlim(TimeSpan.FromSeconds(10.0), DelayType.Realtime))
			{
				actual = await LobbyServiceHelper.QueryRoomAsync(roomUuid, timeout.Token);
			}
		}
		catch (Exception exception)
		{
			LogUOSRoomSettingsError("读取最新房间设置失败", exception);
		}
		if (!IsCurrentUOSSettingsSession(roomUuid, settingsSession, relay))
		{
			return;
		}
		if (CanApplyUOSSettingsSnapshot(actual, roomUuid, roomCode))
		{
			bool flag = actual.Visibility == LobbyRoomVisibility.Private;
			if (!flag || UOSRoomInvite.IsValidJoinCode(privateJoinCode))
			{
				UOSJoinCode = (flag ? privateJoinCode : string.Empty);
				relay.SetJoinCode(UOSJoinCode);
			}
			relay.Room.UpdateCustomProperties(UOSRoomSettingsProperties.Copy(actual.CustomProperties));
			SetPrivateRoom(flag);
			string roomName = ((actual.CustomProperties.TryGetValue("roomName", out var value) && !string.IsNullOrWhiteSpace(value)) ? value : actual.Name);
			SetRoomName(roomName);
			RoomManager instance = MonoSingletonT<RoomManager>.Instance;
			int playerLimit = (int)Math.Min((uint)instance.CurrentRoom.MaxPlayers, UOSRoomUtility.GetPlayerLimit(actual.CustomProperties, (uint)actual.MaxPlayers));
			instance.CurrentRoom.SetPlayerLimit(playerLimit);
			instance.PublishRoomSettings();
			DebugUtil.LogE("[RoomSettings] 保存未完成，已按云端实际状态同步房间设置。");
		}
		else
		{
			DebugUtil.LogE("[RoomSettings] 未能读取最新房间设置，保留当前连接和上次设置。");
		}
	}

	private static void LogUOSRoomSettingsError(string operation, Exception exception)
	{
		if (exception is SteamLobbyRoomException ex)
		{
			DebugUtil.LogE($"[RoomSettings] {operation}：Code={ex.Code}, HTTP={ex.HttpStatusCode}");
		}
		else
		{
			DebugUtil.LogE("[RoomSettings] " + operation + "：" + exception.GetType().Name);
		}
	}

	public void SetPrivateRoom(bool isPrivate)
	{
		IsPrivateRoom = isPrivate;
	}

	public void SetRoomName(string rooName)
	{
		RoomName = rooName;
	}

	public void SetHostRegion(string regionId)
	{
		HostRegionId = (string.IsNullOrWhiteSpace(regionId) ? string.Empty : regionId.Trim());
	}

	public async UniTask<bool> StartHost()
	{
		if (mStartingHost || NetworkServer.active || NetworkClient.active)
		{
			return false;
		}
		mStartingHost = true;
		CancelNetworkJoin();
		CancelPendingSteamJoin();
		CancelPendingUOSJoin();
		CancelPendingEdgegapSession();
		EndCheckTimeOut();
		CancellationTokenSource creation = null;
		try
		{
			ENetworkType networkType = GameRoot.Inst.NetworkType;
			BeginNetworkHost(networkType);
			if (networkType == ENetworkType.UOS)
			{
				creation = (mUOSHostCreationCancellation = CancellationTokenSource.CreateLinkedTokenSource(this.GetCancellationTokenOnDestroy()));
			}
			bool flag = await StartHostInternalAsync(networkType, creation?.Token ?? default(CancellationToken));
			if (flag)
			{
				SteamTelemetry.RecordHostRoomCreated(IsPrivateRoom, IsLanSession);
			}
			FinishNetworkHost(flag, creation?.IsCancellationRequested ?? false);
			return flag;
		}
		finally
		{
			if (mUOSHostCreationCancellation == creation)
			{
				mUOSHostCreationCancellation = null;
			}
			creation?.Dispose();
			mStartingHost = false;
		}
	}

	private async UniTask<bool> StartHostInternalAsync(ENetworkType networkType, CancellationToken cancellationToken)
	{
		string errorContent = null;
		try
		{
			switch (networkType)
			{
			case ENetworkType.Local:
				InitTransportPort();
				return StartLocalHost();
			case ENetworkType.Edgegap:
				return await StartEdgegapHostAsync();
			case ENetworkType.UOS:
				if (await StartUOSHost(cancellationToken))
				{
					return true;
				}
				break;
			}
			bool flag = networkType == ENetworkType.Steam;
			if (flag)
			{
				flag = await MonoSingletonT<SteamLobbyManager>.Instance.TryCreateLobbyAsync();
			}
			if (flag)
			{
				return true;
			}
			if (networkType == ENetworkType.Steam)
			{
				ShowLobbyErrorTip(string.Format(SingletonT<LocalizationMgr>.Instance.GetText("RoomError_CreateFailed"), "CreateLobby Fail"));
			}
		}
		catch (OperationCanceledException) when (networkType == ENetworkType.UOS || networkType == ENetworkType.Steam)
		{
			mNetworkHostCanceled = true;
			return false;
		}
		catch (Exception ex2)
		{
			if (networkType == ENetworkType.UOS && cancellationToken.IsCancellationRequested)
			{
				return false;
			}
			SetNetworkHostFailure(ex2);
			DebugUtil.LogE("[NetManager]创建主机失败：" + ex2.Message);
			if (networkType == ENetworkType.UOS)
			{
				errorContent = ex2.Message;
			}
		}
		if (networkType == ENetworkType.UOS)
		{
			if (cancellationToken.IsCancellationRequested)
			{
				return false;
			}
		}
		else
		{
			mCurNetWorkMode = ENetworkManagerMode.Offline;
		}
		EndCheckTimeOut();
		if (!string.IsNullOrEmpty(errorContent))
		{
			ShowLobbyErrorTip(errorContent);
		}
		return false;
	}

	private async UniTask<bool> StartUOSHost(CancellationToken cancellationToken)
	{
		ClearUOSRoomAdminSession();
		UOSRoomUUID = string.Empty;
		UOSRoomCode = string.Empty;
		UOSJoinCode = string.Empty;
		UOSUID = string.Empty;
		string roomUuid = null;
		RelayTransportMirror relay = null;
		RelayCallbacks callbacks = null;
		bool succeeded = false;
		try
		{
			(CreateRoomResponse, string) obj = await CreateAuthenticatedUOSRoomAsync(HostRegionId, cancellationToken);
			CreateRoomResponse item = obj.Item1;
			string item2 = obj.Item2;
			roomUuid = item?.RoomUuid;
			cancellationToken.ThrowIfCancellationRequested();
			if (item == null)
			{
				throw new InvalidOperationException(item2);
			}
			if (item.Code != 0)
			{
				throw new InvalidOperationException(string.Format(SingletonT<LocalizationMgr>.Instance.GetText("RoomError_CreateFailed"), item.Code));
			}
			if (item.Status != LobbyRoomStatus.ServerAllocated)
			{
				throw new InvalidOperationException(string.Format(SingletonT<LocalizationMgr>.Instance.GetText("RoomError_CreateFailed"), item.Status));
			}
			UOSUID = item.OwnerId;
			UOSRoomUUID = roomUuid;
			UOSRoomCode = item.RoomCode?.Trim() ?? string.Empty;
			UOSJoinCode = ((item.Visibility == LobbyRoomVisibility.Private) ? item.JoinCode : string.Empty);
			SetPrivateRoom(item.Visibility == LobbyRoomVisibility.Private);
			if (DebugUtil.IsLogEnabled)
			{
				DebugUtil.LogI($"[UOS][RoomCode] UUID:{UOSRoomUUID}, nativeCode:'{UOSRoomCode}', length:{UOSRoomCode.Length}");
			}
			if (!GameUtility.IsSixCharacterRoomCode(UOSRoomCode))
			{
				UnityEngine.Debug.LogError("[UOS][RoomCode] 服务端未返回六位字母数字房间码，无法提供六位分享码；不会回退到 UUID。请检查 UOS 原生码配置或使用短码映射服务。");
			}
			relay = InitTransportPort() as RelayTransportMirror;
			callbacks = mUOSRelayCallbacks;
			if (relay == null || callbacks == null)
			{
				throw new InvalidOperationException(SingletonT<LocalizationMgr>.Instance.GetText("RoomError_HostTransportInitFailed"));
			}
			relay.SetRoomData(item);
			relay.SetJoinCode(UOSJoinCode);
			await StartAndWaitForUOSHostRelayAsync(relay, callbacks, roomUuid, cancellationToken);
			succeeded = true;
			if (DebugUtil.IsLogEnabled)
			{
				DebugUtil.LogI("[NetManager][StartUOSHost]房主已加入 Relay，建房成功。roomUID:" + roomUuid);
			}
			return true;
		}
		finally
		{
			if (!succeeded)
			{
				CleanupFailedUOSHost(roomUuid, relay, callbacks);
			}
		}
	}

	private async UniTask StartAndWaitForUOSHostRelayAsync(RelayTransportMirror relay, RelayCallbacks callbacks, string roomUuid, CancellationToken cancellationToken)
	{
		uint? joinResult = null;
		RelayRoom joinedRoom = null;
		string disconnectReason = null;
		bool succeeded = false;
		callbacks.UnregisterHostDisconnected(OnUOSHostDisconnected);
		callbacks.RegisterHostDisconnected(OnDisconnected);
		callbacks.RegisterConnectToRelayServer(OnJoined);
		try
		{
			cancellationToken.ThrowIfCancellationRequested();
			using CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
			using (timeout.CancelAfterSlim(TimeSpan.FromSeconds(30.0), DelayType.Realtime))
			{
				if (!StartLocalHost())
				{
					throw new InvalidOperationException(SingletonT<LocalizationMgr>.Instance.GetText("RoomError_HostLocalStartFailed"));
				}
				try
				{
					await UniTask.WaitUntil(() => joinResult.HasValue || disconnectReason != null, PlayerLoopTiming.Update, timeout.Token);
				}
				catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
				{
					throw new TimeoutException(string.Format(SingletonT<LocalizationMgr>.Instance.GetText("RoomError_HostRelayTimeout"), 30));
				}
				cancellationToken.ThrowIfCancellationRequested();
				if ((object)Transport.active != relay || mUOSRelayCallbacks != callbacks || UOSRoomUUID != roomUuid || GameRoot.Inst.NetworkType != ENetworkType.UOS)
				{
					throw new OperationCanceledException(cancellationToken);
				}
				if (disconnectReason != null)
				{
					DebugUtil.LogE("[UOS]建房期间 Relay 断线：" + disconnectReason);
					throw new InvalidOperationException(SingletonT<LocalizationMgr>.Instance.GetText("RoomError_HostRelayDisconnected"));
				}
				if (joinResult != 0)
				{
					throw new InvalidOperationException(string.Format(SingletonT<LocalizationMgr>.Instance.GetText("RoomError_HostRelayRejected"), joinResult));
				}
				if (joinedRoom == null || joinedRoom.ID != roomUuid || !NetworkServer.active || !NetworkClient.isConnected || !relay.IsConnected())
				{
					throw new InvalidOperationException(SingletonT<LocalizationMgr>.Instance.GetText("RoomError_HostRelayStateInvalid"));
				}
				if (relay.Player == null || joinedRoom.MasterClientID != relay.Player.TransportId)
				{
					throw new InvalidOperationException(SingletonT<LocalizationMgr>.Instance.GetText("RoomError_HostRelayIdentityInvalid"));
				}
				succeeded = true;
			}
		}
		finally
		{
			callbacks.UnregisterConnectToRelayServer(OnJoined);
			callbacks.UnregisterHostDisconnected(OnDisconnected);
			if (succeeded)
			{
				callbacks.RegisterHostDisconnected(OnUOSHostDisconnected);
			}
		}
		void OnDisconnected(string reason)
		{
			disconnectReason = reason ?? string.Empty;
		}
		void OnJoined(uint code, RelayRoom room)
		{
			if (!joinResult.HasValue)
			{
				joinResult = code;
				joinedRoom = room;
			}
		}
	}

	private void CleanupFailedUOSHost(string roomUuid, RelayTransportMirror relay, RelayCallbacks callbacks)
	{
		int num;
		if (relay != null && (object)Transport.active == relay)
		{
			num = ((mUOSRelayCallbacks == callbacks) ? 1 : 0);
			if (num != 0)
			{
				goto IL_003f;
			}
		}
		else
		{
			num = 0;
		}
		if (relay == null && !string.IsNullOrEmpty(roomUuid) && UOSRoomUUID == roomUuid)
		{
			goto IL_003f;
		}
		goto IL_0089;
		IL_003f:
		ClearUOSRoomAdminSession();
		if (MonoSingletonT<VoiceManager>.IsSingletonActive())
		{
			MonoSingletonT<VoiceManager>.Instance.LeaveRoom();
		}
		UOSRoomUUID = string.Empty;
		UOSRoomCode = string.Empty;
		UOSJoinCode = string.Empty;
		UOSUID = string.Empty;
		mCurNetWorkMode = ENetworkManagerMode.Offline;
		goto IL_0089;
		IL_0089:
		if (num != 0)
		{
			UnregisterUOSHostDisconnected();
			ClearServerLoginTimeouts();
			UnRegisterServerMessages();
			UnRegisterClientMessages();
			TryCleanupUOSHostStep("服务端房间", () =>
			{
				MonoSingletonT<RoomManager>.Instance.UnInitServer();
			});
			TryCleanupUOSHostStep("客户端房间", () =>
			{
				MonoSingletonT<RoomManager>.Instance.UnInitClient();
			});
			TryCleanupUOSHostStep("房间实体及 UID", () =>
			{
				MonoSingletonT<UnitManager>.Instance.ClearRoomState();
			});
			TryCleanupUOSHostStep("本机连接", NetworkClient.Disconnect);
			TryCleanupUOSHostStep("Mirror 服务端", NetworkServer.Shutdown);
			TryCleanupUOSHostStep("Mirror 客户端", NetworkClient.Shutdown);
			TryCleanupUOSHostStep("Relay 传输", relay.Shutdown);
			Transport.active = null;
			UnityEngine.Object.DestroyImmediate(relay);
		}
	}

	private static void TryCleanupUOSHostStep(string step, Action cleanup)
	{
		try
		{
			cleanup();
		}
		catch (Exception arg)
		{
			DebugUtil.LogE($"[UOS]建房失败后清理{step}异常：{arg}");
		}
	}

	public bool StartSteamHost()
	{
		DebugUtil.LogI("[StartSteamHost] 启动steam host");
		InitTransportPort();
		return StartLocalHost();
	}

	private Transport InitTransportPort()
	{
		UnregisterUOSHostDisconnected();
		MonoSingletonT<VoiceManager>.Instance.PrepareSession(GameRoot.Inst.NetworkType, UOSRoomUUID, UOSUID);
		Transport transport = null;
		if (GameRoot.Inst.NetworkType == ENetworkType.Local)
		{
			KcpTransport kcpTransport = base.gameObject.GetComponent<KcpTransport>();
			if (kcpTransport == null)
			{
				kcpTransport = base.gameObject.AddComponent<KcpTransport>();
			}
			// Android 移植：局域网延迟尖峰修复
			// 1) 只用 IPv4（KCP 默认双栈绑定 IPv6Any，部分路由器/ROM 下 IPv6 UDP 路由差，会大量重传导致偶发高延迟）
			// 2) KCP 内部 flush 间隔 10ms → 5ms，快速重传保持开启，降低手感延迟
			kcpTransport.DualMode = false;
			kcpTransport.port = 6565;
			kcpTransport.Timeout = 15000;
			kcpTransport.NoDelay = true;
			kcpTransport.Interval = 5u;
			kcpTransport.FastResend = 2;
			kcpTransport.OnAwake();
			transport = kcpTransport;
			DebugUtil.LogI("[InitTransportPort]初始化Local传输层..");
		}
		else if (GameRoot.Inst.NetworkType == ENetworkType.UOS)
		{
			RelayTransportMirror relayTransportMirror = base.gameObject.GetComponent<RelayTransportMirror>();
			if (relayTransportMirror == null)
			{
				relayTransportMirror = base.gameObject.AddComponent<RelayTransportMirror>();
			}
			relayTransportMirror.RoomProfileUUID = UOSRoomProfileUUID;
			relayTransportMirror.ConfigureTransport(RelayTransportType.UTP);
			relayTransportMirror.HeartbeatTimeout = 15u;
			relayTransportMirror.SetPlayerData(UOSUID, "Player-" + UOSUID);
			mUOSRelayCallbacks = new RelayCallbacks();
			mUOSRelayCallbacks.RegisterHostDisconnected(OnUOSHostDisconnected);
			relayTransportMirror.SetCallbacks(mUOSRelayCallbacks);
			transport = relayTransportMirror;
			DebugUtil.LogI("[InitTransportPort]初始化UOS传输层..");
		}
		else if (GameRoot.Inst.NetworkType == ENetworkType.Steam)
		{
			FizzySteamworks fizzySteamworks = base.gameObject.GetComponent<FizzySteamworks>();
			if (fizzySteamworks == null)
			{
				fizzySteamworks = base.gameObject.AddComponent<FizzySteamworks>();
			}
			fizzySteamworks.Timeout = 15;
			fizzySteamworks.AllowSteamRelay = true;
			fizzySteamworks.UseNextGenSteamNetworking = true;
			fizzySteamworks.Channels = new EP2PSend[2]
			{
				EP2PSend.k_EP2PSendReliable,
				EP2PSend.k_EP2PSendUnreliableNoDelay
			};
			transport = fizzySteamworks;
			DebugUtil.LogI("[Steam]初始化Steam传输层..");
		}
		Transport.active = transport;
		return transport;
	}

	private void OnUOSHostDisconnected(string reason)
	{
		RecordNetworkDisconnect(null, connectionError: true);
		ShowHostDisconnectedPopup(SingletonT<LocalizationMgr>.Instance.GetText("RoomTioS_HostRoomDisconnect"));
		DebugUtil.LogE("[UOS][HostDisconnected]房主与 Relay 的连接已断开：" + reason);
	}

	private void ShowHostDisconnectedPopup(string message)
	{
		if (MonoSingletonT<VoiceManager>.IsSingletonActive())
		{
			MonoSingletonT<VoiceManager>.Instance.LeaveRoom();
		}
		if (!MonoSingletonT<SceneManager>.Instance.IsHandlingLoadFailure)
		{
			GameUtility.ShowCommonConfirmPop(message, SingletonT<LocalizationMgr>.Instance.GetText("RoomTioS_HostRoomDisconnect_OK1"), SingletonT<LocalizationMgr>.Instance.GetText("RoomTioS_HostRoomDisconnect_OK2"), OnHostDisconnectSure, OnHostDisconnectSure);
		}
	}

	private void OnHostDisconnectSure()
	{
		SingletonT<UIManager>.Instance.CloseUI(EUIWindowType.CommonPopup);
		MonoSingletonT<SceneManager>.Instance.ChangeScene(1001);
	}

	private void UnregisterUOSHostDisconnected()
	{
		mUOSRelayCallbacks?.UnregisterHostDisconnected(OnUOSHostDisconnected);
		mUOSRelayCallbacks = null;
	}

	private bool StartLocalHost()
	{
		if (NetworkClient.isConnected)
		{
			UnityEngine.Debug.Log($"[StartLocalHost]启动主机失败，NetworkClient.isConnected：{NetworkClient.isConnected}");
			return false;
		}
		mCurNetWorkMode = ENetworkManagerMode.Host;
		StartServer();
		NetworkClient.ConnectHost();
		if (NetworkServer.active && NetworkServer.localConnection != null)
		{
			NetworkServer.localConnection.isAuthenticated = true;
			NetworkServer.localConnection.isReady = true;
		}
		NetworkClient.connection.isAuthenticated = true;
		if (!NetworkClient.ready)
		{
			NetworkClient.Ready();
		}
		MonoSingletonT<RoomManager>.Instance.InitServer();
		MonoSingletonT<RoomManager>.Instance.InitClient();
		DebugUtil.LogI("[server]初始化Host..");
		return true;
	}

	private void StartServer()
	{
		if (!NetworkServer.active && !NetworkClient.isConnected)
		{
			NetRuntime.ApplyNetworkTickRate();
			ClearServerLoginTimeouts();
			RegisterServerMessages();
			NetworkServer.disconnectInactiveConnections = true;
			NetworkServer.disconnectInactiveTimeout = 60f;
			NetworkServer.exceptionsDisconnect = false;
			NetworkServer.Listen(MAX_CONNECTIONS);
			DebugUtil.LogI("[server]初始化服务器..", DebugUtil.Green);
		}
	}

	private void RegisterServerMessages()
	{
		NetworkServer.OnConnectedEvent = OnServerConnectInternal;
		NetworkServer.OnDisconnectedEvent = OnServerDisconnect;
		NetworkServer.OnErrorEvent = OnServerError;
		NetworkServer.OnTransportExceptionEvent = OnServerTransportException;
	}

	private void UnRegisterServerMessages()
	{
		NetworkServer.OnConnectedEvent = null;
		NetworkServer.OnDisconnectedEvent = null;
		NetworkServer.OnErrorEvent = null;
		NetworkServer.OnTransportExceptionEvent = null;
	}

	private void OnServerConnectInternal(NetworkConnectionToClient connectionToClient)
	{
		TrackServerLogin(connectionToClient);
		if ((GameRoot.Inst.NetworkType == ENetworkType.Edgegap || GameRoot.Inst.NetworkType == ENetworkType.Steam) && !(connectionToClient is LocalConnectionToClient))
		{
			connectionToClient.isAuthenticated = false;
			return;
		}
		connectionToClient.isAuthenticated = true;
		if (DebugUtil.IsLogEnabled)
		{
			DebugUtil.LogI($"[server]其他玩家连接成功,connectionToClient:{connectionToClient}", DebugUtil.Green);
		}
	}

	private void OnServerDisconnect(NetworkConnectionToClient connectionToClient)
	{
		ForgetEdgegapConnection(connectionToClient);
		CompleteServerLogin(connectionToClient);
		MonoSingletonT<RoomManager>.Instance.ForgetRoomVoiceConnection(connectionToClient);
		MonoSingletonT<RoomManager>.Instance.GetUnitMessageHandler()?.ForgetUnitPoseCatchup(connectionToClient);
		MonoSingletonT<RoomManager>.Instance.GetLoginMessageHandler().ForgetPlayerID(connectionToClient);
		DebugUtil.LogE($"[server]OnServerDisconnect connectionToClient:{connectionToClient}");
		if (GameRoot.Inst.NetworkType == ENetworkType.Edgegap && NetworkServer.localConnection == null)
		{
			NetworkServer.DestroyPlayerForConnection(connectionToClient);
			return;
		}
		if (NetworkServer.localConnection == null || connectionToClient.connectionId == NetworkServer.localConnection.connectionId)
		{
			RecordNetworkDisconnect(mEdgegapSession?.RelayFailure);
			if (MonoSingletonT<VoiceManager>.IsSingletonActive())
			{
				MonoSingletonT<VoiceManager>.Instance.LeaveRoom();
			}
			DebugUtil.LogE("[server]主机断线");
			MonoSingletonT<SceneManager>.Instance.ChangeScene(1001);
		}
		else
		{
			DebugUtil.LogE("[server]非主机断线");
			MonoSingletonT<RoomManager>.Instance.RemoverPlayer(connectionToClient);
		}
		NetworkServer.DestroyPlayerForConnection(connectionToClient);
	}

	private void OnServerTransportException(NetworkConnectionToClient arg1, Exception arg2)
	{
		DebugUtil.LogE($"[server]OnServerTransportException:{arg1},{arg2}");
	}

	private void OnServerError(NetworkConnectionToClient arg1, TransportError arg2, string arg3)
	{
		DebugUtil.LogE($"[server]NetworkConnectionToClient :{arg1},{arg2}.{arg3}");
	}

	public bool IsHost()
	{
		return mCurNetWorkMode == ENetworkManagerMode.Host;
	}

	public bool IsClientOnly()
	{
		return mCurNetWorkMode == ENetworkManagerMode.Client;
	}

	public async UniTask Clear(CancellationToken cancellationToken = default(CancellationToken))
	{
		cancellationToken.ThrowIfCancellationRequested();
		mNetworkHostCanceled = true;
		mNetworkHostEnteringRoom = false;
		mNetworkRoomRegion = SteamNetworkRegion.None;
		CancelNetworkJoin();
		CancelPendingSteamRoomCreation();
		if (MonoSingletonT<VoiceManager>.IsSingletonActive())
		{
			MonoSingletonT<VoiceManager>.Instance.LeaveRoom();
		}
		EndCheckTimeOut();
		ClearServerLoginTimeouts();
		CloseEdgegapSession();
		CancelPendingSteamJoin();
		UnregisterUOSHostDisconnected();
		CancelPendingUOSRoomCreation();
		ClearUOSRoomAdminSession();
		UOSRoomUUID = string.Empty;
		UOSRoomCode = string.Empty;
		UOSJoinCode = string.Empty;
		CancelPendingUOSJoin();
		UOSUID = string.Empty;
		mCurNetWorkMode = ENetworkManagerMode.Offline;
		if (NetworkServer.active)
		{
			DebugUtil.LogI("[Server][游戏主动退出]服务器断开链接...");
			if (SteamManager.Initialized && MonoSingletonT<SteamLobbyManager>.Instance.LobbyID.IsValid())
			{
				MonoSingletonT<SteamLobbyManager>.Instance.LeaveLobby(MonoSingletonT<SteamLobbyManager>.Instance.LobbyID, resetState: true);
			}
			UnRegisterServerMessages();
			MonoSingletonT<RoomManager>.Instance.UnInitServer();
			await UniTask.NextFrame(cancellationToken);
			NetworkServer.DisconnectAll();
			await UniTask.NextFrame(cancellationToken);
			NetworkServer.Shutdown();
		}
		await ShutDownClient(cancellationToken);
		cancellationToken.ThrowIfCancellationRequested();
		Transport[] components = base.gameObject.GetComponents<Transport>();
		foreach (Transport obj in components)
		{
			obj.Shutdown();
			UnityEngine.Object.DestroyImmediate(obj);
		}
		DebugUtil.LogI("[游戏主动退出]清理 NetManager");
	}

	public async UniTask ShutDownClient(CancellationToken cancellationToken = default(CancellationToken))
	{
		cancellationToken.ThrowIfCancellationRequested();
		CancelNetworkJoin();
		CloseEdgegapSession();
		CancelPendingSteamRoomCreation();
		if (MonoSingletonT<VoiceManager>.IsSingletonActive())
		{
			MonoSingletonT<VoiceManager>.Instance.LeaveRoom();
		}
		EndCheckTimeOut();
		int joinVersion = mClientJoinVersion;
		NetworkConnectionToServer closingConnection = NetworkClient.connection;
		UOSJoinCode = string.Empty;
		CancelPendingUOSJoin();
		CancelPendingSteamJoin();
		UnRegisterClientMessages();
		MonoSingletonT<RoomManager>.Instance.UnInitClient();
		await UniTask.NextFrame(cancellationToken);
		if (joinVersion == mClientJoinVersion && (NetworkClient.connection == null || closingConnection == NetworkClient.connection))
		{
			NetworkClient.Disconnect();
			await UniTask.NextFrame(cancellationToken);
			if (joinVersion == mClientJoinVersion && (NetworkClient.connection == null || closingConnection == NetworkClient.connection))
			{
				NetworkClient.Shutdown();
				Transport.active = null;
				DebugUtil.LogI("[游戏主动退出]客户端断开链接...", "green");
			}
		}
	}

	private void OnApplicationQuit()
	{
		RecordNetworkRoomEnd(SteamNetworkStat.DropNormalEnd);
		Clear().Forget();
	}

	internal void RecordNetworkHostReplyReceived()
	{
		mNetworkAwaitingHostReply = false;
	}

	private static SteamNetworkRegion GetNetworkTelemetryRegion(ENetworkType networkType)
	{
		switch (networkType)
		{
		case ENetworkType.UOS:
			return SteamNetworkRegion.China;
		case ENetworkType.Steam:
		case ENetworkType.Edgegap:
			return SteamNetworkRegion.Global;
		default:
			return SteamNetworkRegion.None;
		}
	}

	private void BeginNetworkHost(ENetworkType networkType)
	{
		mNetworkHostRegion = GetNetworkTelemetryRegion(networkType);
		mNetworkHostEnteringRoom = false;
		mNetworkHostCanceled = false;
		mNetworkHostFailure = SteamNetworkStat.HostOtherFailed;
		mNetworkTransportError = false;
		mNetworkTransportTimedOut = false;
	}

	private void FinishNetworkHost(bool created, bool canceled)
	{
		if (!canceled && !mNetworkHostCanceled)
		{
			if (created)
			{
				mNetworkHostEnteringRoom = true;
			}
			else
			{
				SteamTelemetry.RecordNetworkResult(mNetworkHostRegion, mNetworkHostFailure);
			}
		}
	}

	private void BeginNetworkJoin(ENetworkType networkType, bool? simplifiedChinese = null)
	{
		mNetworkJoinRegion = GetNetworkTelemetryRegion(networkType);
		mJoinUsesSimplifiedChinese = simplifiedChinese ?? UsesSimplifiedChinese;
		mPendingJoinFailureDetail = JoinFailureDetail.Unknown;
		mNetworkAwaitingHostReply = false;
		mNetworkTransportError = false;
		mNetworkTransportTimedOut = false;
	}

	private void CancelNetworkJoin()
	{
		mNetworkJoinRegion = SteamNetworkRegion.None;
		mPendingJoinFailureDetail = JoinFailureDetail.Unknown;
		mNetworkAwaitingHostReply = false;
	}

	internal void RememberJoinFailureDetail(JoinFailureDetail detail)
	{
		if (mNetworkJoinRegion != SteamNetworkRegion.None && detail != JoinFailureDetail.Unknown)
		{
			JoinFailureDetail joinFailureDetail = mPendingJoinFailureDetail;
			if (joinFailureDetail == JoinFailureDetail.Unknown || joinFailureDetail == JoinFailureDetail.UnmappedCode)
			{
				mPendingJoinFailureDetail = detail;
			}
		}
	}

	internal void RecordNetworkJoinResult(SteamNetworkStat result, JoinFailureDetail detail = JoinFailureDetail.Unknown)
	{
		SteamNetworkRegion region = mNetworkJoinRegion;
		if (mPendingJoinFailureDetail != JoinFailureDetail.Unknown && (mPendingJoinFailureDetail != JoinFailureDetail.UnmappedCode || detail == JoinFailureDetail.Unknown || detail == JoinFailureDetail.ConnectionFailed || detail == JoinFailureDetail.Timeout))
		{
			detail = mPendingJoinFailureDetail;
		}
		CancelNetworkJoin();
		SteamTelemetry.RecordNetworkResult(region, result, mJoinUsesSimplifiedChinese, detail);
	}

	internal static void RecordNetworkJoinPrecheck(ENetworkType networkType, SteamNetworkStat result, JoinFailureDetail detail, bool? simplifiedChinese = null)
	{
		SteamTelemetry.RecordNetworkResult(GetNetworkTelemetryRegion(networkType), result, simplifiedChinese ?? UsesSimplifiedChinese, detail);
	}

	internal void RecordNetworkRoomReady()
	{
		if (mNetworkHostEnteringRoom && IsHost())
		{
			mNetworkHostEnteringRoom = false;
			mNetworkRoomRegion = mNetworkHostRegion;
			SteamTelemetry.RecordNetworkResult(mNetworkRoomRegion, SteamNetworkStat.HostSuccess);
		}
		else
		{
			if (mNetworkJoinRegion == SteamNetworkRegion.None || !NetworkClient.isConnected)
			{
				return;
			}
			mNetworkRoomRegion = mNetworkJoinRegion;
			RecordNetworkJoinResult(SteamNetworkStat.JoinSuccess);
		}
		mNetworkTransportError = false;
		mNetworkTransportTimedOut = false;
	}

	internal void RecordNetworkRoomLoadFailure(bool timedOut, JoinFailureDetail detail = JoinFailureDetail.ClientStateFailed)
	{
		if (mNetworkHostEnteringRoom)
		{
			mNetworkHostEnteringRoom = false;
			SteamTelemetry.RecordNetworkResult(mNetworkHostRegion, timedOut ? SteamNetworkStat.HostTimeout : SteamNetworkStat.HostOtherFailed);
		}
		RecordNetworkJoinResult(timedOut ? SteamNetworkStat.JoinTimeout : SteamNetworkStat.JoinOtherFailed, timedOut ? JoinFailureDetail.Timeout : detail);
	}

	internal void RecordNetworkRoomEnd(SteamNetworkStat result)
	{
		SteamNetworkRegion region = mNetworkRoomRegion;
		mNetworkRoomRegion = SteamNetworkRegion.None;
		SteamTelemetry.RecordNetworkResult(region, result);
	}

	private void RecordNetworkDisconnect(ConnectionState? relayFailure, bool connectionError = false)
	{
		RecordNetworkDisconnectResult(GetNetworkDisconnectReason(relayFailure, connectionError));
	}

	private SteamNetworkStat GetNetworkDisconnectReason(ConnectionState? relayFailure, bool connectionError = false)
	{
		if (relayFailure == ConnectionState.SessionTimeout)
		{
			return SteamNetworkStat.DropEdgegapRelayTimeout;
		}
		if (mNetworkTransportTimedOut)
		{
			return SteamNetworkStat.DropTimeout;
		}
		if (!(relayFailure.HasValue | connectionError) && !mNetworkTransportError)
		{
			return SteamNetworkStat.DropUnknown;
		}
		return SteamNetworkStat.DropConnectionError;
	}

	private void RecordNetworkDisconnectResult(SteamNetworkStat result)
	{
		RecordNetworkRoomLoadFailure(result == SteamNetworkStat.DropTimeout || result == SteamNetworkStat.DropEdgegapRelayTimeout, JoinFailureDetail.ConnectionFailed);
		RecordNetworkRoomEnd(result);
	}

	private void BindUOSClientNetworkTelemetry(int revision)
	{
		RelayCallbacks callbacks = mUOSRelayCallbacks;
		if (callbacks == null)
		{
			return;
		}
		callbacks.RegisterConnectToRelayServer((uint code, RelayRoom _) =>
		{
			if (code != 0 && IsCurrent())
			{
				RecordNetworkJoinResult(GetUOSNetworkJoinFailure((RelayCode)code), GetUOSJoinDetail((RelayCode)code));
			}
		});
		callbacks.RegisterPlayerKicked((uint code, string _) =>
		{
			if (IsCurrent())
			{
				switch (code)
				{
				case 20105u:
					mNetworkRoomRegion = SteamNetworkRegion.None;
					RecordNetworkJoinResult(SteamNetworkStat.JoinRejected, JoinFailureDetail.AccessDenied);
					break;
				case 20104u:
					mNetworkTransportTimedOut = true;
					RecordNetworkDisconnect(null);
					break;
				default:
					if (mNetworkJoinRegion == SteamNetworkRegion.China && code != 0)
					{
						RememberJoinFailureDetail(GetUOSJoinDetail((RelayCode)code));
					}
					break;
				}
			}
		});
		bool IsCurrent()
		{
			if (revision == mUOSJoinRevision)
			{
				return callbacks == mUOSRelayCallbacks;
			}
			return false;
		}
	}

	private static SteamNetworkStat GetUOSNetworkJoinFailure(RelayCode code)
	{
		switch (code)
		{
		case RelayCode.LobbyAccessDenied:
		case RelayCode.LobbyRoomClosed:
		case RelayCode.MaxPlayersExceeded:
		case RelayCode.InvalidJoinCode:
		case RelayCode.PlayerJoinedAnotherRoom:
		case RelayCode.RoomNotFound:
		case RelayCode.InvalidRoomStatus:
		case RelayCode.RoomClosed:
		case RelayCode.KickPlayerByMasterClient:
			return SteamNetworkStat.JoinRejected;
		case RelayCode.LobbyAuthenticationFailed:
			return SteamNetworkStat.JoinAuthFailed;
		case RelayCode.ClientTimedOut:
			return SteamNetworkStat.JoinTimeout;
		default:
			return SteamNetworkStat.JoinOtherFailed;
		}
	}

	internal static JoinFailureDetail GetUOSJoinDetail(RelayCode code)
	{
		switch (code)
		{
		case RelayCode.OK:
			return JoinFailureDetail.Unknown;
		case RelayCode.MaxPlayersExceeded:
			return JoinFailureDetail.RoomFull;
		case RelayCode.RoomNotFound:
			return JoinFailureDetail.RoomNotFound;
		case RelayCode.LobbyRoomClosed:
		case RelayCode.RoomClosed:
			return JoinFailureDetail.RoomClosed;
		case RelayCode.InvalidRoomStatus:
			return JoinFailureDetail.RoomUnavailable;
		case RelayCode.MissingJoinCode:
		case RelayCode.RedundantJoinCode:
		case RelayCode.InvalidJoinCode:
			return JoinFailureDetail.InvalidCode;
		case RelayCode.PlayerJoinedAnotherRoom:
		case RelayCode.UserReLoggedIn:
			return JoinFailureDetail.SessionConflict;
		case RelayCode.LobbyAccessDenied:
		case RelayCode.KickPlayerByMasterClient:
			return JoinFailureDetail.AccessDenied;
		case RelayCode.LobbyAuthenticationFailed:
		case RelayCode.LobbyMissingAuthToken:
			return JoinFailureDetail.AuthFailed;
		case RelayCode.ClientTimedOut:
			return JoinFailureDetail.Timeout;
		case RelayCode.ConnectionFailed:
			return JoinFailureDetail.ConnectionFailed;
		case RelayCode.InvalidClientAppId:
		case RelayCode.InvalidClientAppSecret:
		case RelayCode.InvalidClientPlayerId:
		case RelayCode.InvalidParam:
		case RelayCode.MismatchedAppId:
			return JoinFailureDetail.ClientStateFailed;
		case RelayCode.LobbyQueryRoomFailed:
		case RelayCode.LobbyJoinRoomFailed:
		case RelayCode.LobbyQueryRoomByRoomCodeFailed:
		case RelayCode.InternalServerError:
		case RelayCode.OperationFailed:
		case RelayCode.UnexpectedRoomError:
			return JoinFailureDetail.ServiceError;
		default:
		{
			int num = (int)code;
			return UnmappedJoinCode("UOS", num.ToString(CultureInfo.InvariantCulture));
		}
		}
	}

	internal static JoinFailureDetail GetUOSQueryDetail(uint code, int serverCode)
	{
		return GetUOSJoinDetail((serverCode != 0) ? ((RelayCode)serverCode) : ((RelayCode)code));
	}

	internal static JoinFailureDetail UnmappedJoinCode(string provider, string code)
	{
		DebugUtil.LogW("[入房统计] 未归类的错误码：" + provider + " " + code);
		return JoinFailureDetail.UnmappedCode;
	}

	internal static JoinFailureDetail GetJoinExceptionDetail(Exception error)
	{
		if (error is TimeoutException)
		{
			return JoinFailureDetail.Timeout;
		}
		string text;
		long status;
		string provider;
		if (error is SteamLobbyRoomException ex)
		{
			text = ex.TelemetryCode;
			status = ex.HttpStatusCode;
			provider = "UOS";
		}
		else
		{
			if (!(error is EdgegapApiException ex2))
			{
				if (!(error is IOException) && !(error is SocketException))
				{
					if (!(error is InvalidOperationException) && !(error is ArgumentException))
					{
						return JoinFailureDetail.Unknown;
					}
					return JoinFailureDetail.ClientStateFailed;
				}
				return JoinFailureDetail.ConnectionFailed;
			}
			text = ex2.Code;
			status = ex2.StatusCode;
			provider = "Edgegap";
		}
		string text2 = text;
		switch (text2)
		{
		default:
			if (text2 == null || text2.Length != 0)
			{
				switch (text2)
				{
				case "UNKNOWN_ERROR":
				case "REQUEST_REJECTED":
				case "JOIN_REJECTED":
				case "LOBBY_REJECTED":
				case "LOBBY_UPSTREAM_REJECTED":
					break;
				default:
					goto end_IL_008a;
				}
			}
			goto case null;
		case "ROOM_FULL":
			return JoinFailureDetail.RoomFull;
		case "ROOM_NOT_FOUND":
			return JoinFailureDetail.RoomNotFound;
		case "ROOM_CLOSED":
			return JoinFailureDetail.RoomClosed;
		case "ROOM_UNAVAILABLE":
		case "ROOM_STATE_CONFLICT":
		case "DIRECTORY_EXPIRED":
		case "LEASE_EXPIRED":
		case "GENERATION_CONFLICT":
			return JoinFailureDetail.RoomUnavailable;
		case "INVALID_ROOM_CODE":
		case "INVALID_SHARE_CODE":
			return JoinFailureDetail.InvalidCode;
		case "CLIENT_UPGRADE_REQUIRED":
		case "PROTOCOL_VERSION_UNSUPPORTED":
			return JoinFailureDetail.VersionMismatch;
		case "UNAUTHORIZED":
		case "INVALID_STEAM_ID":
		case "AUTH_IDENTITY_MISMATCH":
		case "STEAM_TICKET_REJECTED":
		case "INVALID_API_CREDENTIAL":
		case "API_CREDENTIAL_REQUIRED":
		case "INVALID_API_SESSION":
		case "API_SESSION_REQUIRED":
		case "STEAM_SESSION_CHANGED":
		case "STEAM_ID_CHANGED":
		case "STEAM_NOT_INITIALIZED":
		case "STEAM_UNAVAILABLE":
			return JoinFailureDetail.AuthFailed;
		case "FORBIDDEN":
		case "STEAM_USER_BANNED":
			return JoinFailureDetail.AccessDenied;
		case "PLAYER_ROOM_EXISTS":
		case "ALREADY_CONNECTED":
		case "ADMISSION_EXISTS":
			return JoinFailureDetail.SessionConflict;
		case "JOIN_RATE_LIMITED":
		case "ACTOR_RATE_LIMITED":
		case "RATE_LIMITED":
			return JoinFailureDetail.RateLimited;
		case "ADMISSION_EXPIRED":
		case "ADMISSION_UNAVAILABLE":
		case "GRANT_BINDING_FAILED":
		case "CONNECTION_CONFIRMATION_INVALID":
		case "INVALID_CONFIRMATION":
			if (error is EdgegapApiException)
			{
				return JoinFailureDetail.AdmissionFailed;
			}
			break;
		case "FUNCTION_TIMEOUT":
		case "LOBBY_TIMEOUT":
		case "JOIN_TIMEOUT":
		case "REQUEST_TIMEOUT":
		case "AUTH_QUEUE_TIMEOUT":
		case "ALLOCATION_TIMEOUT":
		case "RELAY_SESSION_TIMEOUT":
		case "STEAM_TIMEOUT":
		case "LOBBY_ALLOCATION_TIMEOUT":
			return JoinFailureDetail.Timeout;
		case "FUNCTION_UNREACHABLE":
		case "LOBBY_UNREACHABLE":
		case "JOIN_UNREACHABLE":
		case "BACKEND_UNREACHABLE":
		case "STEAM_UNREACHABLE":
		case "RELAY_ERROR":
			return JoinFailureDetail.ConnectionFailed;
		case "INVALID_REQUEST":
		case "INVALID_PARAM":
		case "INVALID_JSON":
		case "METHOD_NOT_ALLOWED":
		case "UNKNOWN_ACTION":
		case "CLIENT_TRANSPORT_INACTIVE":
			return JoinFailureDetail.ClientStateFailed;
		case "AUTH_QUEUE_FULL":
		case "AUTH_CAPACITY":
		case "CAPACITY_LIMIT":
		case "SESSION_CAPACITY":
		case "REQUEST_CAPACITY":
		case "ROOM_ADMISSION_LIMIT":
		case "ACTOR_ADMISSION_HISTORY_LIMIT":
		case "API_SESSION_LIMIT":
		case "ROOM_DIRECTORY_UNAVAILABLE":
		case "LOBBY_ERROR":
		case "STEAM_INVALID_RESPONSE":
		case "STEAM_API_REJECTED":
		case "BLACKLIST_UNAVAILABLE":
		case "STEAM_CONFIG_NOT_READY":
		case "BLACKLIST_CONFIG_NOT_READY":
		case "BLACKLIST_CONFIG_INVALID":
		case "BLACKLIST_SWITCH_INVALID":
		case "AUTHORIZATION_OUTCOME_UNKNOWN":
		case "ALLOCATION_OUTCOME_UNKNOWN":
		case "INVALID_RESPONSE":
		case "FUNCTION_INVALID_RESPONSE":
		case "LOBBY_INVALID_RESPONSE":
		case "JOIN_INVALID_RESPONSE":
		case "RESPONSE_TOO_LARGE":
		case "CONFIG_NOT_READY":
		case "INTERNAL_ERROR":
		case "FUNCTION_ERROR":
		case "INVALID_JWKS":
		case "INVALID_PROOF":
		case "RELAY_INVALID":
		case "ALLOCATION_FAILED":
			return JoinFailureDetail.ServiceError;
		case null:
			{
				return GetJoinHttpDetail(status);
			}
			end_IL_008a:
			break;
		}
		if (text.StartsWith("HTTP_", StringComparison.Ordinal))
		{
			return GetJoinHttpDetail(status);
		}
		return UnmappedJoinCode(provider, text);
	}

	private static JoinFailureDetail GetJoinHttpDetail(long status)
	{
		if (status > 0)
		{
			switch (status)
			{
			case 401L:
				return JoinFailureDetail.AuthFailed;
			case 403L:
				return JoinFailureDetail.AccessDenied;
			case 408L:
			case 504L:
				return JoinFailureDetail.Timeout;
			case 429L:
				return JoinFailureDetail.RateLimited;
			default:
				return JoinFailureDetail.ServiceError;
			}
		}
		return JoinFailureDetail.Unknown;
	}

	internal void SetNetworkHostTimeout()
	{
		if (mStartingHost && !mNetworkHostCanceled)
		{
			mNetworkHostFailure = SteamNetworkStat.HostTimeout;
		}
	}

	private static bool IsNetworkTelemetryTimeout(Exception error)
	{
		bool flag = error is TimeoutException;
		if (!flag)
		{
			bool flag2;
			if (!(error is SteamLobbyRoomException { HttpStatusCode: var httpStatusCode } ex))
			{
				if (error is EdgegapApiException { StatusCode: var statusCode } ex2)
				{
					int num2;
					if (statusCode != 408 && statusCode != 504)
					{
						string code = ex2.Code;
						int num;
						switch (code)
						{
						default:
							num = ((!(code == "STEAM_TIMEOUT")) ? 1 : 0);
							break;
						case "REQUEST_TIMEOUT":
						case "ALLOCATION_TIMEOUT":
						case "AUTH_QUEUE_TIMEOUT":
						case "RELAY_SESSION_TIMEOUT":
							num = 0;
							break;
						}
						num2 = ((num == 0) ? 1 : 0);
					}
					else
					{
						num2 = 1;
					}
					flag2 = (byte)num2 != 0;
				}
				else
				{
					flag2 = false;
				}
			}
			else
			{
				int num4;
				if (httpStatusCode != 408 && httpStatusCode != 504)
				{
					string code = ex.Code;
					int num3;
					switch (code)
					{
					default:
						num3 = ((!(code == "STEAM_TIMEOUT")) ? 1 : 0);
						break;
					case "FUNCTION_TIMEOUT":
					case "LOBBY_TIMEOUT":
					case "JOIN_TIMEOUT":
					case "LOBBY_ALLOCATION_TIMEOUT":
						num3 = 0;
						break;
					}
					num4 = ((num3 == 0) ? 1 : 0);
				}
				else
				{
					num4 = 1;
				}
				flag2 = (byte)num4 != 0;
			}
			flag = flag2;
		}
		return flag;
	}

	private void SetNetworkHostFailure(Exception error)
	{
		if (error is OperationCanceledException)
		{
			mNetworkHostCanceled = true;
		}
		else if (error is EdgegapApiException { Code: "EDGEGAP_CCU_LIMIT" })
		{
			mNetworkHostFailure = SteamNetworkStat.HostEdgegapCapacity;
		}
		else if (error is SteamLobbyRoomException { Code: "LOBBY_ALLOCATION_FAILED" })
		{
			mNetworkHostFailure = SteamNetworkStat.HostUosAllocationFailed;
		}
		else if (error is SteamLobbyRoomException { Code: "FUNCTION_UNREACHABLE" })
		{
			mNetworkHostFailure = SteamNetworkStat.HostUosServiceUnreachable;
		}
		else if (IsNetworkTelemetryTimeout(error))
		{
			SetNetworkHostTimeout();
		}
	}

	internal static SteamNetworkStat GetNetworkJoinFailure(Exception error)
	{
		if (IsNetworkTelemetryTimeout(error))
		{
			return SteamNetworkStat.JoinTimeout;
		}
		SteamNetworkStat result;
		if (!(error is SteamLobbyRoomException ex))
		{
			if (error is EdgegapApiException ex2)
			{
				switch (ex2.Code)
				{
				case "AUTH_IDENTITY_MISMATCH":
				case "STEAM_TICKET_REJECTED":
				case "INVALID_API_CREDENTIAL":
				case "INVALID_API_SESSION":
					result = SteamNetworkStat.JoinAuthFailed;
					break;
				case "ROOM_FULL":
				case "ROOM_CLOSED":
				case "ROOM_UNAVAILABLE":
				case "ROOM_STATE_CONFLICT":
				case "INVALID_SHARE_CODE":
				case "ROOM_NOT_FOUND":
				case "PLAYER_ROOM_EXISTS":
				case "ALREADY_CONNECTED":
				case "ADMISSION_EXISTS":
					result = SteamNetworkStat.JoinRejected;
					break;
				default:
					result = SteamNetworkStat.JoinOtherFailed;
					break;
				}
				return result;
			}
			return SteamNetworkStat.JoinOtherFailed;
		}
		switch (ex.Code)
		{
		case "UNAUTHORIZED":
		case "INVALID_STEAM_ID":
			result = SteamNetworkStat.JoinAuthFailed;
			break;
		case "INVALID_ROOM_CODE":
		case "ROOM_UNAVAILABLE":
		case "FORBIDDEN":
		case "STEAM_USER_BANNED":
		case "CLIENT_UPGRADE_REQUIRED":
		case "PROTOCOL_VERSION_UNSUPPORTED":
		case "JOIN_RATE_LIMITED":
			result = SteamNetworkStat.JoinRejected;
			break;
		default:
			result = SteamNetworkStat.JoinOtherFailed;
			break;
		}
		return result;
	}

	internal bool TryBuildUOSInvite(out string invitation)
	{
		invitation = null;
		if (GameRoot.Inst.NetworkType != ENetworkType.UOS || !NetworkClient.isConnected || UOSSettingsUpdating || (IsPrivateRoom && !UOSRoomInvite.IsValidJoinCode(UOSJoinCode)))
		{
			return false;
		}
		return UOSRoomInvite.TryEncode(UOSRoomUUID, UOSRoomCode, IsPrivateRoom ? UOSJoinCode : string.Empty, out invitation);
	}

	internal void ApplyUOSInviteCredentials(UOSInviteCredentials_S2C message)
	{
		if (GameRoot.Inst.NetworkType == ENetworkType.UOS && !IsHost() && !(message.RoomUuid != UOSRoomUUID) && GameUtility.IsSixCharacterRoomCode(message.RoomCode) && UOSRoomInvite.IsValidJoinCode(message.JoinCode, allowEmpty: true))
		{
			UOSRoomCode = message.RoomCode;
			UOSJoinCode = message.JoinCode ?? string.Empty;
			MonoSingletonT<RoomManager>.Instance.NotifyRoomSettingsChanged();
		}
	}
}
