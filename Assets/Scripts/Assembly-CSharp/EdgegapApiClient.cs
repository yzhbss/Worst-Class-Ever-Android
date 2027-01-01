using System;
using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using Cysharp.Threading.Tasks;
using Steamworks;
using UnityEngine.Networking;

public sealed class EdgegapApiClient : IDisposable
{
	internal const string ProductionLobbyUrl = "https://139.162.35.97";

	internal const string ProductionTicketIdentity = "school-edgegap";

	private const int mMaxResponseBytes = 1048576;

	private const int mRequestTimeoutSeconds = 15;

	private const int mAuthenticationTimeoutSeconds = 30;

	private readonly Uri mBaseUri;

	private readonly string mTicketIdentity;

	private readonly SemaphoreSlim mSessionLock = new SemaphoreSlim(1, 1);

	private readonly CancellationTokenSource mLifetime = new CancellationTokenSource();

	private EdgegapApiSessionCache.Entry mSharedSession;

	private string mAccessToken;

	private double mSessionDeadline;

	private double mPreferredRegionUnsupportedUntil;

	private double? mServerUnixOffsetMs;

	private bool mDisposed;

	private bool mRoomIdentityBound;

	private string mAccountSteamId;

	internal long ServerUnixMilliseconds => (long)((mServerUnixOffsetMs ?? throw new EdgegapApiException("API_SESSION_REQUIRED", 0L)) + MonotonicSeconds() * 1000.0);

	public string SteamId { get; private set; }

	internal static bool CanAuthenticate
	{
		get
		{
			if (SteamManager.CallbackPumpActive)
			{
				return SteamUser.GetSteamID().m_SteamID != 0;
			}
			return false;
		}
	}

	internal static EdgegapApiClient CreateForGame(string baseUrl, string ticketIdentity)
	{
		return new EdgegapApiClient(baseUrl, ticketIdentity);
	}

	internal string ExpectedActorId(ulong steamAccount)
	{
		EdgegapApiSessionCache.Entry entry = mSharedSession;
		if (entry == null || !entry.IsCurrent || steamAccount == 0L || !(mAccountSteamId == steamAccount.ToString(CultureInfo.InvariantCulture)))
		{
			return null;
		}
		return SteamId;
	}

	public EdgegapApiClient(string baseUrl, string steamTicketIdentity = "school-edgegap")
	{
		if (!Uri.TryCreate(baseUrl, UriKind.Absolute, out var result) || !string.IsNullOrEmpty(result.UserInfo) || !string.IsNullOrEmpty(result.Query) || !string.IsNullOrEmpty(result.Fragment) || result.AbsolutePath != "/")
		{
			throw new ArgumentException("Edgegap 后台地址必须是不带路径、参数或账号的 HTTPS 根地址。");
		}
		if (!(result.Scheme == Uri.UriSchemeHttps) || string.IsNullOrWhiteSpace(steamTicketIdentity) || steamTicketIdentity.Length > 256)
		{
			throw new ArgumentException("Edgegap 后台地址或会话缓存命名空间无效。");
		}
		mBaseUri = result;
		mTicketIdentity = steamTicketIdentity;
	}

	public UniTask<JSONObject> GetJwksAsync(CancellationToken ct = default(CancellationToken))
	{
		return SendAsync("GET", "/.well-known/jwks.json", null, null, null, envelope: false, ct);
	}

	public async UniTask<JSONObject> ListRoomsAsync(string clientVersion, string search = "", int offset = 0, CancellationToken ct = default(CancellationToken), bool readyOnly = false, string after = null, string preferredRegion = null)
	{
		if (offset < 0 || offset > 10000 || search == null || search.Length > 80)
		{
			throw new ArgumentException("房间列表筛选参数无效。");
		}
		if (preferredRegion != null && (preferredRegion.Length != 2 || preferredRegion[0] < 'A' || preferredRegion[0] > 'Z' || preferredRegion[1] < 'A' || preferredRegion[1] > 'Z'))
		{
			throw new ArgumentException("房间列表地区必须是两位大写国家码。", "preferredRegion");
		}
		string path = "/v1/rooms?limit=50&offset=" + offset + "&clientVersion=" + Uri.EscapeDataString(clientVersion) + "&search=" + Uri.EscapeDataString(search);
		if (readyOnly)
		{
			path += "&state=Ready";
		}
		if (after != null)
		{
			if (offset != 0 || after.Length == 0 || after.Length > 64)
			{
				throw new ArgumentException("房间列表游标无效。");
			}
			path = path + "&after=" + Uri.EscapeDataString(after);
		}
		bool usePreferredRegion = preferredRegion != null && MonotonicSeconds() >= mPreferredRegionUnsupportedUntil;
		try
		{
			return await RequestAsync("GET", usePreferredRegion ? (path + "&preferredRegion=" + preferredRegion) : path, null, null, ct, null, allowIdentityRecovery: true);
		}
		catch (EdgegapApiException ex) when (usePreferredRegion && ex.StatusCode == 400 && ex.Code == "INVALID_QUERY")
		{
			ct.ThrowIfCancellationRequested();
			JSONObject result = await RequestAsync("GET", path, null, null, ct, null, allowIdentityRecovery: true);
			mPreferredRegionUnsupportedUntil = MonotonicSeconds() + 300.0;
			return result;
		}
	}

	public UniTask<JSONObject> GetNetworkBeaconsAsync(CancellationToken ct = default(CancellationToken))
	{
		return RequestAsync("GET", "/v1/network/beacons", null, null, ct, null, allowIdentityRecovery: true);
	}

	public UniTask<JSONObject> GetMyAdmissionAsync(CancellationToken ct, string roomId = null, string generation = null)
	{
		string text = "/v1/me/admission";
		if (roomId != null || generation != null)
		{
			text = text + "?roomId=" + Segment(roomId) + "&generation=" + Segment(generation);
		}
		return RequestAsync("GET", text, null, null, ct);
	}

	public UniTask<JSONObject> ReleaseMyAdmissionAsync(string roomId, string generation, string admissionId, CancellationToken ct)
	{
		JSONObject jSONObject = Generation(generation);
		jSONObject["roomId"] = Segment(roomId);
		jSONObject["admissionId"] = Segment(admissionId);
		return MutateAsync("POST", "/v1/me/admission/release", jSONObject, null, ct);
	}

	public async UniTask AuthenticateAsync(CancellationToken ct = default(CancellationToken))
	{
		await EnsureSessionAsync(ct, null, allowIdentityRecovery: false, mSharedSession);
	}

	internal async UniTask AuthenticateForNewRoomAsync(CancellationToken ct = default(CancellationToken))
	{
		bool flag = !mRoomIdentityBound && mSharedSession == null;
		mRoomIdentityBound = true;
		await EnsureSessionAsync(ct, null, flag, flag ? null : mSharedSession);
	}

	public UniTask<JSONObject> CreateRoomAsync(string name, string visibility, int playerLimit, string clientVersion, EdgegapConnectionKey key, CancellationToken ct = default(CancellationToken))
	{
		return MutateAsync("POST", "/v1/rooms", new JSONObject
		{
			["name"] = name,
			["visibility"] = visibility,
			["playerLimit"] = playerLimit,
			["clientVersion"] = clientVersion,
			["connectionKey"] = key.PublicJwk
		}, null, ct);
	}

	public UniTask<JSONObject> GetOperationAsync(string operationId, CancellationToken ct = default(CancellationToken))
	{
		return RequestAsync("GET", "/v1/operations/" + Segment(operationId), null, null, ct);
	}

	public UniTask<JSONObject> GetRoomAsync(string roomId, CancellationToken ct = default(CancellationToken))
	{
		return RequestAsync("GET", RoomPath(roomId), null, null, ct);
	}

	public UniTask<JSONObject> ResolveAsync(string shareCode, string inviteProof = null, CancellationToken ct = default(CancellationToken))
	{
		JSONObject body = new JSONObject();
		AddShare(body, shareCode, inviteProof, required: true);
		return RequestAsync("POST", "/v1/rooms:resolve", body, null, ct);
	}

	public UniTask<JSONObject> ReadyAsync(string roomId, string generation, long expectedVersion, string confirmation, CancellationToken ct = default(CancellationToken))
	{
		JSONObject jSONObject = Generation(generation);
		jSONObject["expectedVersion"] = expectedVersion;
		jSONObject["confirmation"] = confirmation;
		return MutateAsync("POST", RoomPath(roomId) + "/ready", jSONObject, null, ct);
	}

	public UniTask<JSONObject> AdmitAsync(string roomId, string generation, string clientVersion, EdgegapConnectionKey key, string shareCode = null, string inviteProof = null, CancellationToken ct = default(CancellationToken))
	{
		JSONObject jSONObject = Generation(generation);
		jSONObject["clientVersion"] = clientVersion;
		jSONObject["connectionKey"] = key.PublicJwk;
		AddShare(jSONObject, shareCode, inviteProof, required: false);
		return MutateAsync("POST", RoomPath(roomId) + "/admissions", jSONObject, null, ct);
	}

	public UniTask<JSONObject> CommitAsync(string roomId, string generation, string admissionId, string confirmation, CancellationToken ct = default(CancellationToken), string idempotencyKey = null)
	{
		JSONObject jSONObject = Generation(generation);
		jSONObject["confirmation"] = confirmation;
		return MutateAsync("POST", AdmissionPath(roomId, admissionId) + "/commit", jSONObject, idempotencyKey, ct);
	}

	public UniTask<JSONObject> UpdateSettingsAsync(string roomId, string generation, long expectedVersion, string name, string visibility, int playerLimit, CancellationToken ct = default(CancellationToken))
	{
		JSONObject jSONObject = Generation(generation);
		jSONObject["expectedVersion"] = expectedVersion;
		jSONObject["patch"] = new JSONObject
		{
			["name"] = name,
			["visibility"] = visibility,
			["playerLimit"] = playerLimit
		};
		return MutateAsync("PATCH", RoomPath(roomId) + "/settings", jSONObject, null, ct);
	}

	public UniTask<JSONObject> SetStateAsync(string roomId, string generation, long expectedVersion, string targetState, CancellationToken ct = default(CancellationToken))
	{
		JSONObject jSONObject = Generation(generation);
		jSONObject["expectedVersion"] = expectedVersion;
		jSONObject["targetState"] = targetState;
		return MutateAsync("POST", RoomPath(roomId) + "/state", jSONObject, null, ct);
	}

	public UniTask<JSONObject> HeartbeatAsync(string roomId, string generation, long sequence, CancellationToken ct = default(CancellationToken))
	{
		JSONObject jSONObject = Generation(generation);
		jSONObject["sequence"] = sequence;
		return MutateAsync("POST", RoomPath(roomId) + "/heartbeat", jSONObject, null, ct);
	}

	public UniTask<JSONObject> ReleaseAsync(string roomId, string generation, string admissionId, string reason, CancellationToken ct = default(CancellationToken))
	{
		JSONObject jSONObject = Generation(generation);
		jSONObject["reason"] = reason;
		return MutateAsync("DELETE", AdmissionPath(roomId, admissionId), jSONObject, null, ct);
	}

	public UniTask<JSONObject> CloseAsync(string roomId, string generation, CancellationToken ct = default(CancellationToken))
	{
		return MutateAsync("DELETE", RoomPath(roomId), Generation(generation), null, ct);
	}

	internal async UniTask<bool> EndRoomSessionAsync(string expectedActor, string roomId, string generation, string admissionId, CancellationToken ct)
	{
		if (string.IsNullOrEmpty(expectedActor))
		{
			throw new ArgumentException("缺少原大厅玩家身份。", "expectedActor");
		}
		JSONObject jSONObject = Generation(generation);
		string path = RoomPath(roomId);
		if (admissionId != null)
		{
			path = AdmissionPath(roomId, admissionId);
			jSONObject["reason"] = "Leave";
		}
		return await RequestAsync("DELETE", path, jSONObject, Guid.NewGuid().ToString("N"), ct, expectedActor) != null;
	}

	public UniTask<JSONObject> InviteAsync(string roomId, string generation, CancellationToken ct = default(CancellationToken))
	{
		return MutateAsync("POST", RoomPath(roomId) + "/invite-proof", Generation(generation), null, ct);
	}

	public UniTask<JSONObject> MutateAsync(string method, string path, JSONObject body, string idempotencyKey = null, CancellationToken ct = default(CancellationToken))
	{
		string text = idempotencyKey ?? Guid.NewGuid().ToString("N");
		if (!Regex.IsMatch(text, "^[A-Za-z0-9_-]{16,128}$"))
		{
			throw new ArgumentException("无效幂等键。");
		}
		return RequestAsync(method, path, body, text, ct);
	}

	public async UniTask LogoutAsync(CancellationToken ct = default(CancellationToken))
	{
		await mSessionLock.WaitAsync(ct);
		EdgegapApiSessionCache.Entry shared = mSharedSession;
		bool sharedLocked = false;
		try
		{
			if (shared != null)
			{
				await shared.Gate.WaitAsync(ct);
				sharedLocked = true;
			}
			string text = ((shared != null) ? shared.AccessToken : mAccessToken);
			shared?.Invalidate(text);
			mAccessToken = null;
			mSessionDeadline = 0.0;
			SteamId = null;
			if (!string.IsNullOrEmpty(text) && !mDisposed)
			{
				await SendAsync("DELETE", "/v1/auth/session", new JSONObject(), "Bearer " + text, null, envelope: true, ct);
			}
		}
		catch (EdgegapApiException ex) when (ex.StatusCode == 401 && ex.Code == "INVALID_API_SESSION")
		{
		}
		finally
		{
			if (sharedLocked)
			{
				shared.Gate.Release();
			}
			mSessionLock.Release();
		}
	}

	private async UniTask<JSONObject> RequestAsync(string method, string path, JSONObject body, string idempotencyKey, CancellationToken ct, string cleanupActor = null, bool allowIdentityRecovery = false)
	{
		allowIdentityRecovery &= !mRoomIdentityBound;
		EdgegapApiSessionCache.Entry requiredSession = (allowIdentityRecovery ? null : mSharedSession);
		string token = await EnsureSessionAsync(ct, cleanupActor, allowIdentityRecovery, requiredSession);
		if (token == null)
		{
			return null;
		}
		EdgegapApiSessionCache.Entry requestSession = mSharedSession;
		try
		{
			JSONObject result = await SendAsync(method, path, body, "Bearer " + token, idempotencyKey, envelope: true, ct);
			RequireRequestSession(requestSession);
			return result;
		}
		catch (EdgegapApiException ex) when (ex.StatusCode == 401 && ex.Code == "INVALID_API_SESSION")
		{
			if (mAccessToken == token)
			{
				mAccessToken = null;
				mSessionDeadline = 0.0;
			}
			requestSession.Invalidate(token);
			token = await EnsureSessionAsync(ct, cleanupActor, allowIdentityRecovery, allowIdentityRecovery ? null : requestSession);
			if (token == null)
			{
				return null;
			}
			requestSession = mSharedSession;
			JSONObject result2 = await SendAsync(method, path, body, "Bearer " + token, idempotencyKey, envelope: true, ct);
			RequireRequestSession(requestSession);
			return result2;
		}
	}

	private void RequireRequestSession(EdgegapApiSessionCache.Entry entry)
	{
		ThrowIfDisposed();
		if (mSharedSession != entry || !entry.IsCurrent)
		{
			throw new EdgegapApiException("INVALID_API_CREDENTIAL", 401L);
		}
	}

	private async UniTask<string> EnsureSessionAsync(CancellationToken ct, string cleanupActor = null, bool allowIdentityRecovery = false, EdgegapApiSessionCache.Entry requiredSession = null)
	{
		string result = default;
		int num;
		try
		{
			result = await EnsureSessionCoreAsync(ct, cleanupActor, requiredSession);
			return result;
		}
		catch (EdgegapApiException ex) when (allowIdentityRecovery && cleanupActor == null && ex.StatusCode == 401 && ex.Code == "INVALID_API_CREDENTIAL" && (mSharedSession?.CredentialRejected ?? false))
		{
			num = 1;
		}
		if (num != 1)
		{
			return result;
		}
		await mSessionLock.WaitAsync(ct);
		try
		{
			ThrowIfDisposed();
			if (mSharedSession?.CredentialRejected ?? false)
			{
				EdgegapApiSessionCache.Release(mSharedSession);
				mSharedSession = null;
				mAccessToken = null;
				mSessionDeadline = 0.0;
				mServerUnixOffsetMs = null;
				SteamId = null;
			}
		}
		finally
		{
			mSessionLock.Release();
		}
		return await EnsureSessionCoreAsync(ct);
	}

	private async UniTask<string> EnsureSessionCoreAsync(CancellationToken ct, string cleanupActor = null, EdgegapApiSessionCache.Entry requiredSession = null)
	{
		RequireMainThread();
		await mSessionLock.WaitAsync(ct);
		EdgegapApiSessionCache.Entry shared = null;
		bool sharedLocked = false;
		try
		{
			ThrowIfDisposed();
			if (requiredSession != null)
			{
				RequireRequestSession(requiredSession);
			}
			if (mSharedSession?.CredentialRejected ?? false)
			{
				throw new EdgegapApiException("INVALID_API_CREDENTIAL", 401L);
			}
			ulong num = (SteamManager.CallbackPumpActive ? SteamUser.GetSteamID().m_SteamID : 0);
			string text = ((num == 0L) ? null : num.ToString(CultureInfo.InvariantCulture));
			if (cleanupActor == null && (!CanAuthenticate || text == null))
			{
				throw new EdgegapApiException("STEAM_UNAVAILABLE", 0L);
			}
			if (mAccountSteamId != null && text != null && mAccountSteamId != text)
			{
				if (cleanupActor != null)
				{
					return null;
				}
				throw new EdgegapApiException("STEAM_SESSION_CHANGED", 0L);
			}
			string boundAccount = mAccountSteamId ?? text;
			if (cleanupActor != null && (SteamId != cleanupActor || boundAccount == null || mSharedSession == null))
			{
				return null;
			}
			shared = BindSharedSession(boundAccount);
			await shared.Gate.WaitAsync(ct);
			sharedLocked = true;
			ThrowIfDisposed();
			RestoreSharedSession(shared);
			mAccountSteamId = boundAccount;
			ulong num2 = (SteamManager.CallbackPumpActive ? SteamUser.GetSteamID().m_SteamID : 0);
			if ((num2 != 0L && num2.ToString(CultureInfo.InvariantCulture) != boundAccount) || (cleanupActor == null && (!CanAuthenticate || num2 == 0L)))
			{
				if (cleanupActor != null)
				{
					return null;
				}
				throw new EdgegapApiException("STEAM_SESSION_CHANGED", 0L);
			}
			if (cleanupActor != null && SteamId != cleanupActor)
			{
				return null;
			}
			double num3 = ((cleanupActor == null) ? Math.Min(shared.RenewAheadSeconds, shared.LifetimeSeconds / 5.0) : 0.0);
			if (mAccessToken != null && MonotonicSeconds() + num3 < mSessionDeadline)
			{
				return mAccessToken;
			}
			if (shared.Actor != null && string.IsNullOrEmpty(shared.Credential))
			{
				throw new EdgegapApiException("API_CREDENTIAL_REQUIRED", 401L);
			}
			double started = MonotonicSeconds();
			JSONObject authBody = new JSONObject
			{
				["protocolVersion"] = 2,
				["steamId"] = boundAccount
			};
			if (shared.Credential != null)
			{
				authBody["credential"] = shared.Credential;
			}
			JSONObject jSONObject;
			try
			{
				jSONObject = await SendAsync("POST", "/v1/auth/session", authBody, null, null, envelope: true, ct, 30);
			}
			catch (EdgegapApiException ex) when (authBody.HasKey("credential") && ex.StatusCode == 401 && ex.Code == "INVALID_API_CREDENTIAL")
			{
				EdgegapApiSessionCache.RejectCredential(shared);
				throw;
			}
			ulong num4 = (SteamManager.CallbackPumpActive ? SteamUser.GetSteamID().m_SteamID : 0);
			if ((num4 != 0L && num4.ToString(CultureInfo.InvariantCulture) != boundAccount) || (cleanupActor == null && (!CanAuthenticate || num4 == 0L)))
			{
				throw new EdgegapApiException("STEAM_SESSION_CHANGED", 0L);
			}
			string text2 = EdgegapJson.String(jSONObject, "steamId", 20);
			string text3 = EdgegapJson.String(jSONObject, "accessToken", 128);
			string credential = EdgegapJson.String(jSONObject, "credential", 4096);
			if (!shared.IsCurrent || shared.Account != boundAccount || !ulong.TryParse(text2, NumberStyles.None, CultureInfo.InvariantCulture, out var result) || result < 9223372036854775808uL || text2 != result.ToString(CultureInfo.InvariantCulture) || (shared.Actor != null && shared.Actor != text2) || (SteamId != null && SteamId != text2) || EdgegapJson.Integer(jSONObject, "protocolVersion", 2L, 2L) != 2 || jSONObject["steamVerified"] == null || !jSONObject["steamVerified"].IsBoolean || jSONObject["steamVerified"].AsBool || EdgegapJson.String(jSONObject, "claimedSteamId", 20) != boundAccount || EdgegapJson.String(jSONObject, "tokenType") != "Bearer" || !Regex.IsMatch(text3, "^egs_[A-Za-z0-9_-]{43}$"))
			{
				throw new EdgegapApiException("AUTH_IDENTITY_MISMATCH", 0L);
			}
			EdgegapJson.Integer(jSONObject, "credentialExpiresIn", 1L, 86400L);
			SynchronizeSessionClock(jSONObject, started);
			SteamId = text2;
			mAccessToken = text3;
			shared.Actor = text2;
			shared.Credential = credential;
			shared.AccessToken = text3;
			shared.Deadline = mSessionDeadline;
			shared.ServerOffsetMs = mServerUnixOffsetMs;
			shared.LifetimeSeconds = EdgegapJson.Integer(jSONObject, "expiresIn", 15L, 300L);
			return (cleanupActor != null && MonotonicSeconds() >= mSessionDeadline) ? null : mAccessToken;
		}
		finally
		{
			if (sharedLocked)
			{
				shared.Gate.Release();
			}
			mSessionLock.Release();
		}
	}

	private EdgegapApiSessionCache.Entry BindSharedSession(string actor)
	{
		if (mSharedSession != null && mSharedSession.IsCurrent && mSharedSession.Account == actor)
		{
			return mSharedSession;
		}
		EdgegapApiSessionCache.Release(mSharedSession);
		string slot = null;
		mSharedSession = EdgegapApiSessionCache.Acquire(mBaseUri.AbsoluteUri, mTicketIdentity, slot, actor);
		return mSharedSession;
	}

	private void RestoreSharedSession(EdgegapApiSessionCache.Entry shared)
	{
		if (!shared.IsCurrent)
		{
			throw shared.CredentialRejected ? new EdgegapApiException("INVALID_API_CREDENTIAL", 401L) : new EdgegapApiException("STEAM_SESSION_CHANGED", 0L);
		}
		mAccessToken = shared.AccessToken;
		mSessionDeadline = shared.Deadline;
		if (shared.ServerOffsetMs.HasValue)
		{
			mServerUnixOffsetMs = Math.Max(mServerUnixOffsetMs ?? shared.ServerOffsetMs.Value, shared.ServerOffsetMs.Value);
			mSessionDeadline -= Math.Max(0.0, mServerUnixOffsetMs.Value - shared.ServerOffsetMs.Value) / 1000.0;
		}
		if (SteamId != null && SteamId != shared.Actor)
		{
			throw new EdgegapApiException("AUTH_IDENTITY_MISMATCH", 0L);
		}
		SteamId = shared.Actor;
	}

	private void SynchronizeSessionClock(JSONObject data, double started)
	{
		long num = EdgegapJson.Integer(data, "expiresIn", 15L, 300L);
		long num2 = EdgegapJson.Integer(data, "expiresAt", num * 1000, 253402300799999L);
		long num3 = num2 - num * 1000;
		bool flag = data.HasKey("requestReceivedAt");
		double num4 = (double)(flag ? EdgegapJson.Integer(data, "requestReceivedAt", Math.Max(0L, num3 - 30000), num3) : num3) - started * 1000.0;
		mServerUnixOffsetMs = Math.Max(mServerUnixOffsetMs ?? num4, num4);
		mSessionDeadline = (flag ? (((double)num2 - mServerUnixOffsetMs.Value) / 1000.0) : (started + (double)num));
	}

	private async UniTask<JSONObject> SendAsync(string method, string path, JSONObject body, string authorization, string idempotencyKey, bool envelope, CancellationToken ct, int timeoutSeconds = 15)
	{
		RequireMainThread();
		ThrowIfDisposed();
		if (string.IsNullOrEmpty(path) || !path.StartsWith("/", StringComparison.Ordinal) || path.StartsWith("//", StringComparison.Ordinal))
		{
			throw new ArgumentException("后台路径无效。");
		}
		Uri uri = new Uri(mBaseUri, path);
		if (uri.Scheme != mBaseUri.Scheme || uri.Authority != mBaseUri.Authority || !string.IsNullOrEmpty(uri.Fragment))
		{
			throw new ArgumentException("后台请求不可离开可信源。");
		}
		using CancellationTokenSource linked = CancellationTokenSource.CreateLinkedTokenSource(ct, mLifetime.Token);
		linked.Token.ThrowIfCancellationRequested();
		using UnityWebRequest request = new UnityWebRequest(uri, method);
		request.redirectLimit = 0;
		request.timeout = timeoutSeconds;
		request.downloadHandler = new DownloadHandlerBuffer();
		request.SetRequestHeader("Accept", "application/json");
		if (body != null)
		{
			request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(body.ToString()));
			request.SetRequestHeader("Content-Type", "application/json");
		}
		if (authorization != null)
		{
			request.SetRequestHeader("Authorization", authorization);
		}
		if (idempotencyKey != null)
		{
			request.SetRequestHeader("Idempotency-Key", idempotencyKey);
		}
		Stopwatch stopwatch = Stopwatch.StartNew();
		try
		{
			UnityWebRequestAsyncOperation operation = request.SendWebRequest();
			while (!operation.isDone)
			{
				linked.Token.ThrowIfCancellationRequested();
				if (stopwatch.Elapsed.TotalSeconds >= (double)timeoutSeconds)
				{
					throw new EdgegapApiException("REQUEST_TIMEOUT", 0L);
				}
				if (request.downloadedBytes > 1048576)
				{
					throw new EdgegapApiException("RESPONSE_TOO_LARGE", request.responseCode);
				}
				await UniTask.Yield(PlayerLoopTiming.Update);
			}
			linked.Token.ThrowIfCancellationRequested();
			if (request.downloadedBytes > 1048576)
			{
				throw new EdgegapApiException("RESPONSE_TOO_LARGE", request.responseCode);
			}
			if (request.result == UnityWebRequest.Result.ConnectionError || request.result == UnityWebRequest.Result.DataProcessingError)
			{
				throw new EdgegapApiException("BACKEND_UNREACHABLE", request.responseCode);
			}
			JSONObject jSONObject;
			try
			{
				jSONObject = EdgegapJson.Parse(request.downloadHandler.text);
			}
			catch (EdgegapApiException)
			{
				throw new EdgegapApiException("INVALID_RESPONSE", request.responseCode);
			}
			if (request.responseCode < 200 || request.responseCode >= 300)
			{
				string code = jSONObject["error"]["code"].Value;
				if (!EdgegapApiException.IsValidCode(code))
				{
					code = "REQUEST_REJECTED";
				}
				throw new EdgegapApiException(code, request.responseCode);
			}
			return envelope ? EdgegapJson.Object(jSONObject["data"]) : jSONObject;
		}
		finally
		{
			request.Abort();
		}
	}

	private static string Segment(string value)
	{
		if (!Guid.TryParseExact(value, "D", out var _))
		{
			throw new ArgumentException("房间或操作 ID 无效。");
		}
		return value;
	}

	private static string RoomPath(string roomId)
	{
		return "/v1/rooms/" + Segment(roomId);
	}

	private static string AdmissionPath(string roomId, string admissionId)
	{
		return RoomPath(roomId) + "/admissions/" + Segment(admissionId);
	}

	private static JSONObject Generation(string generation)
	{
		return new JSONObject { ["generation"] = Segment(generation) };
	}

	private static void AddShare(JSONObject body, string shareCode, string inviteProof, bool required)
	{
		if ((!string.IsNullOrEmpty(shareCode) && !string.IsNullOrEmpty(inviteProof)) || (required && string.IsNullOrEmpty(shareCode) && string.IsNullOrEmpty(inviteProof)))
		{
			throw new ArgumentException("请选择一种有效的房间分享资格。");
		}
		if (!string.IsNullOrEmpty(shareCode))
		{
			body["shareCode"] = shareCode;
		}
		if (!string.IsNullOrEmpty(inviteProof))
		{
			body["inviteProof"] = inviteProof;
		}
	}

	private static double MonotonicSeconds()
	{
		return (double)Stopwatch.GetTimestamp() / (double)Stopwatch.Frequency;
	}

	private static void RequireMainThread()
	{
		if (!PlayerLoopHelper.IsMainThread)
		{
			throw new InvalidOperationException("Edgegap API 必须在 Unity 主线程调用。");
		}
	}

	private void ThrowIfDisposed()
	{
		if (mDisposed)
		{
			throw new ObjectDisposedException("EdgegapApiClient");
		}
	}

	public void Dispose()
	{
		if (!mDisposed)
		{
			mDisposed = true;
			mAccessToken = null;
			SteamId = null;
			EdgegapApiSessionCache.Release(mSharedSession);
			mSharedSession = null;
			mLifetime.Cancel();
			mLifetime.Dispose();
		}
	}
}
