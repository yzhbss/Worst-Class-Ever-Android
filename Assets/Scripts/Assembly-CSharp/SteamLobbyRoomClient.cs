using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using Cysharp.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Steamworks;
using Unity.Sync.Relay;
using Unity.Sync.Relay.Lobby;
using UnityEngine.Networking;

public static class SteamLobbyRoomClient
{
	private const int mMaxResponseBytes = 1048576;

	private const string mRelayPortName = "utp";

	private const float mCloudRoomUpdateTimeoutSeconds = 50f;

	private const int mMaxRoomPlayerResponseCharacters = 16384;

	private static async UniTask<UOSRoomAdminCredentials> RenewRoomAdminTokenAsync(string endpoint, string roomUuid, ulong ownerId, string token, CancellationToken cancellationToken)
	{
		ValidateCurrentSteamId(ownerId);
		JSONObject jSONObject = new JSONObject
		{
			["action"] = "renewRoomAdminToken",
			["protocolVersion"] = 2,
			["roomUuid"] = roomUuid,
			["roomAdminToken"] = token
		};
		double requestStartedAt = UOSRoomAdminSession.GetMonotonicSeconds();
		(string, long) tuple = await SendRequestAsync(ValidateEndpoint(endpoint), jSONObject.ToString(), 16f, GetCloudErrorText("RoomTips_CloudTimeout", 0L), cancellationToken);
		ValidateCurrentSteamId(ownerId);
		return ParseRoomAdminRenewal(tuple.Item1, tuple.Item2, roomUuid, ownerId, requestStartedAt);
	}

	internal static UOSRoomAdminCredentials ParseRoomAdminRenewal(string json, long statusCode, string roomUuid, ulong ownerId, double requestStartedAt)
	{
		JToken jToken = ReadResponseEnvelope(json, statusCode)["data"];
		if (jToken == null || jToken.Type != JTokenType.Object || StringValue(jToken["roomUuid"]) != roomUuid || StringValue(jToken["ownerId"]) != ownerId.ToString(CultureInfo.InvariantCulture))
		{
			throw InvalidResponse(statusCode);
		}
		return ParseRoomAdminCredentials(jToken, statusCode, requestStartedAt);
	}

	private static UOSRoomAdminCredentials ParseRoomAdminCredentials(JToken data, long statusCode, double requestStartedAt)
	{
		string text = StringValue(data["roomAdminToken"]);
		JToken jToken = data["roomAdminTokenExpiresAt"];
		JToken jToken2 = data["roomAdminTokenExpiresInSeconds"];
		if (string.IsNullOrEmpty(text) || text.Length > 8192 || jToken == null || jToken.Type != JTokenType.Integer || jToken2 == null || jToken2.Type != JTokenType.Integer)
		{
			throw InvalidResponse(statusCode);
		}
		string text2 = text;
		foreach (char c in text2)
		{
			if (c < '!' || c > '~')
			{
				throw InvalidResponse(statusCode);
			}
		}
		if (!long.TryParse(jToken.ToString(), NumberStyles.None, CultureInfo.InvariantCulture, out var result) || !long.TryParse(jToken2.ToString(), NumberStyles.None, CultureInfo.InvariantCulture, out var result2) || result2 < 600 || result2 > 604800 || result <= result2 || result > 253402300799L || double.IsNaN(requestStartedAt) || double.IsInfinity(requestStartedAt) || requestStartedAt < 0.0)
		{
			throw InvalidResponse(statusCode);
		}
		double num = requestStartedAt + (double)result2 - 1.0;
		if (double.IsInfinity(num))
		{
			throw InvalidResponse(statusCode);
		}
		return new UOSRoomAdminCredentials(text, result, num);
	}

	internal static SteamLobbyRoomException RoomAdminTokenExpired()
	{
		return new SteamLobbyRoomException("ROOM_ADMIN_TOKEN_EXPIRED", 401L, GetCloudErrorText("RoomTips_RoomAdminTokenExpired", 0L));
	}

	internal static async UniTask<(CreateRoomResponse room, UOSRoomAdminSession adminSession)> CreateRoomAsync(string endpoint, CreateRoomRequest request, CancellationToken cancellationToken = default(CancellationToken), float timeoutSeconds = 50f)
	{
		cancellationToken.ThrowIfCancellationRequested();
		Uri uri = ValidateEndpoint(endpoint);
		ValidateTimeout(timeoutSeconds);
		ulong steamId = GetCurrentSteamId();
		JSONObject jSONObject = BuildRoomPayload(request);
		jSONObject["steamId"] = steamId.ToString(CultureInfo.InvariantCulture);
		double requestStartedAt = UOSRoomAdminSession.GetMonotonicSeconds();
		(string, long) tuple = await SendRequestAsync(uri, jSONObject.ToString(), timeoutSeconds, GetCloudErrorText("RoomTips_CloudTimeout", 0L), cancellationToken);
		ValidateCurrentSteamId(steamId);
		CreateRoomResponse room = ParseResponse(tuple.Item1, tuple.Item2, steamId, requestStartedAt, out var credentials);
		UOSRoomAdminSession item = new UOSRoomAdminSession(endpoint, room.RoomUuid, steamId, credentials, (string token, CancellationToken lifetime) => RenewRoomAdminTokenAsync(endpoint, room.RoomUuid, steamId, token, lifetime));
		return (room, item);
	}

	internal static ulong GetCurrentSteamId()
	{
		if (!PlayerLoopHelper.IsMainThread || !SteamManager.CallbackPumpActive)
		{
			throw RoomUpdateSteamIdentityChanged();
		}
		ulong steamID = SteamUser.GetSteamID().m_SteamID;
		if (!IsValidRoomPlayerId(steamID.ToString(CultureInfo.InvariantCulture)))
		{
			throw RoomUpdateSteamIdentityChanged();
		}
		return steamID;
	}

	internal static void ValidateCurrentSteamId(ulong steamId)
	{
		if (GetCurrentSteamId() != steamId)
		{
			throw RoomUpdateSteamIdentityChanged();
		}
	}

	internal static Uri ValidateEndpoint(string endpoint)
	{
		if (!Uri.TryCreate(endpoint, UriKind.Absolute, out var result) || result.Scheme != Uri.UriSchemeHttps || string.IsNullOrEmpty(result.Host) || !string.IsNullOrEmpty(result.UserInfo) || !string.IsNullOrEmpty(result.Query) || !string.IsNullOrEmpty(result.Fragment))
		{
			throw new ArgumentException("请输入不带查询参数、账号或片段的 UOS HTTPS 函数地址。", "endpoint");
		}
		return result;
	}

	internal static void ValidateTimeout(float timeoutSeconds)
	{
		if (float.IsNaN(timeoutSeconds) || float.IsInfinity(timeoutSeconds) || timeoutSeconds < 50f || timeoutSeconds > 300f)
		{
			throw new ArgumentOutOfRangeException("timeoutSeconds", "建房请求超时应为 50 至 300 秒。");
		}
	}

	internal static JSONObject BuildRoomPayload(CreateRoomRequest request)
	{
		if (request == null)
		{
			throw new ArgumentNullException("request");
		}
		if (request.MaxPlayers <= 0)
		{
			throw new ArgumentOutOfRangeException("MaxPlayers", "最大玩家数必须大于零。");
		}
		if (request.Visibility != LobbyRoomVisibility.Public && request.Visibility != LobbyRoomVisibility.Private)
		{
			throw new ArgumentException("房间可见性必须为 Public 或 Private。", "request");
		}
		if ((request.Visibility == LobbyRoomVisibility.Private && string.IsNullOrEmpty(request.JoinCode)) || (request.Visibility == LobbyRoomVisibility.Public && !string.IsNullOrEmpty(request.JoinCode)))
		{
			throw new ArgumentException("私人房间必须设置 JoinCode，公开房间应留空。", "request");
		}
		JSONObject jSONObject = new JSONObject();
		if (request.CustomProperties != null)
		{
			foreach (KeyValuePair<string, string> customProperty in request.CustomProperties)
			{
				jSONObject[customProperty.Key] = customProperty.Value;
			}
		}
		jSONObject[RelayUtils.FeatureRtt] = RelayUtils.FeatureEnabled;
		JSONObject jSONObject2 = new JSONObject
		{
			["action"] = "createRoom",
			["protocolVersion"] = 2,
			["relayPortName"] = "utp",
			["maxPlayers"] = request.MaxPlayers,
			["visibility"] = LobbyRoomVisibilityHelper.ValueOf(request.Visibility),
			["customProperties"] = jSONObject
		};
		if (request.Name != null)
		{
			jSONObject2["name"] = request.Name;
		}
		if (request.Namespace != null)
		{
			jSONObject2["namespace"] = request.Namespace;
		}
		if (request.Region != null)
		{
			jSONObject2["region"] = request.Region;
		}
		if (request.Visibility == LobbyRoomVisibility.Private)
		{
			jSONObject2["joinCode"] = request.JoinCode;
		}
		return jSONObject2;
	}

	private static async UniTask<(string json, long statusCode)> SendRequestAsync(Uri uri, string body, float timeoutSeconds, string timeoutMessage, CancellationToken cancellationToken)
	{
		using UnityWebRequest request = new UnityWebRequest(uri, "POST");
		request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(body));
		request.downloadHandler = new DownloadHandlerBuffer();
		request.SetRequestHeader("Content-Type", "application/json");
		request.timeout = (int)Math.Ceiling(timeoutSeconds);
		request.redirectLimit = 0;
		Stopwatch stopwatch = Stopwatch.StartNew();
		try
		{
			UnityWebRequestAsyncOperation operation = request.SendWebRequest();
			while (!operation.isDone)
			{
				cancellationToken.ThrowIfCancellationRequested();
				if (stopwatch.Elapsed.TotalSeconds >= (double)timeoutSeconds)
				{
					throw new SteamLobbyRoomException("FUNCTION_TIMEOUT", request.responseCode, timeoutMessage);
				}
				if (request.downloadedBytes > 1048576)
				{
					throw (request.responseCode > 0 && request.responseCode != 200) ? ReadError(null, request.responseCode) : InvalidResponse(request.responseCode);
				}
				await UniTask.Yield(PlayerLoopTiming.Update);
			}
			cancellationToken.ThrowIfCancellationRequested();
			if (request.downloadedBytes > 1048576)
			{
				throw (request.responseCode > 0 && request.responseCode != 200) ? ReadError(null, request.responseCode) : InvalidResponse(request.responseCode);
			}
			if (request.result == UnityWebRequest.Result.ConnectionError || request.result == UnityWebRequest.Result.DataProcessingError)
			{
				if (request.responseCode > 0 && request.responseCode != 200)
				{
					ReadResponseEnvelope(request.downloadHandler.text, request.responseCode);
				}
				throw new SteamLobbyRoomException("FUNCTION_UNREACHABLE", request.responseCode, GetCloudErrorText("RoomTips_CloudUnreachable", 0L));
			}
			return (request.downloadHandler.text, request.responseCode);
		}
		catch (OperationCanceledException)
		{
			throw;
		}
		catch (SteamLobbyRoomException)
		{
			throw;
		}
		catch (Exception)
		{
			throw new SteamLobbyRoomException("FUNCTION_UNREACHABLE", request.responseCode, GetCloudErrorText("RoomTips_CloudUnreachable", 0L));
		}
		finally
		{
			if (!request.isDone)
			{
				request.Abort();
			}
		}
	}

	internal static CreateRoomResponse ParseResponse(string json, long statusCode, ulong expectedSteamId)
	{
		UOSRoomAdminCredentials credentials;
		return ParseResponse(json, statusCode, expectedSteamId, UOSRoomAdminSession.GetMonotonicSeconds(), out credentials);
	}

	private static CreateRoomResponse ParseResponse(string json, long statusCode, ulong expectedSteamId, double requestStartedAt, out UOSRoomAdminCredentials credentials)
	{
		credentials = null;
		try
		{
			JToken jToken = ReadResponseEnvelope(json, statusCode);
			if (expectedSteamId == 0L)
			{
				throw InvalidResponse(statusCode);
			}
			JToken jToken2 = jToken["data"];
			if (jToken2 != null && jToken2.Type == JTokenType.Object && Guid.TryParseExact(StringValue(jToken2["RoomUuid"]), "D", out var _) && !(StringValue(jToken2["OwnerId"]) != expectedSteamId.ToString(CultureInfo.InvariantCulture)) && !(StringValue(jToken2["Status"]) != "SERVER_ALLOCATED") && (!(StringValue(jToken2["Visibility"]) != "PUBLIC") || !(StringValue(jToken2["Visibility"]) != "PRIVATE")))
			{
				JToken? jToken3 = jToken2["MaxPlayers"];
				if (jToken3 != null && jToken3.Type == JTokenType.Integer && jToken2["MaxPlayers"].Value<long>() > 0 && jToken2["MaxPlayers"].Value<long>() <= int.MaxValue)
				{
					JToken jToken4 = jToken2["ServerInfo"];
					if (jToken4 != null && jToken4.Type == JTokenType.Object && IPAddress.TryParse(StringValue(jToken4["Ip"]), out var _))
					{
						JToken? jToken5 = jToken4["ServerPorts"];
						if (jToken5 != null && jToken5.Type == JTokenType.Array)
						{
							bool flag = false;
							foreach (JToken item in (IEnumerable<JToken>)jToken4["ServerPorts"])
							{
								if (item.Type == JTokenType.Object && string.Equals(StringValue(item["Protocol"]), "UDP", StringComparison.OrdinalIgnoreCase) && string.Equals(StringValue(item["Name"]), "utp", StringComparison.OrdinalIgnoreCase))
								{
									JToken? jToken6 = item["Port"];
									flag = jToken6 != null && jToken6.Type == JTokenType.Integer && item["Port"].Value<long>() > 0 && item["Port"].Value<long>() <= 65535;
									break;
								}
							}
							if (!flag)
							{
								throw InvalidResponse(statusCode);
							}
							string[] array = new string[4] { "RoomCode", "JoinCode", "Name", "Namespace" };
							foreach (string key in array)
							{
								JToken jToken7 = jToken2[key];
								if (jToken7 != null && jToken7.Type != JTokenType.Null && jToken7.Type != JTokenType.String)
								{
									throw InvalidResponse(statusCode);
								}
							}
							JToken jToken8 = jToken2["CustomProperties"];
							if (jToken8 != null && jToken8.Type != JTokenType.Null)
							{
								if (jToken8.Type != JTokenType.Object)
								{
									throw InvalidResponse(statusCode);
								}
								foreach (JToken item2 in (IEnumerable<JToken>)jToken8)
								{
									JToken first = item2.First;
									if (first.Type != JTokenType.String && first.Type != JTokenType.Null)
									{
										throw InvalidResponse(statusCode);
									}
								}
							}
							JsonSerializer jsonSerializer = JsonSerializer.Create(new JsonSerializerSettings
							{
								TypeNameHandling = TypeNameHandling.None,
								MetadataPropertyHandling = MetadataPropertyHandling.Ignore
							});
							credentials = ParseRoomAdminCredentials(jToken2, statusCode, requestStartedAt);
							return CreateRoomResponseDto.Create(jToken2.ToObject<CreateRoomResponseDto>(jsonSerializer));
						}
					}
					throw InvalidResponse(statusCode);
				}
			}
			throw InvalidResponse(statusCode);
		}
		catch (SteamLobbyRoomException)
		{
			throw;
		}
		catch (Exception)
		{
			throw InvalidResponse(statusCode);
		}
	}

	internal static bool TryBindCreatedRoomCredentials(CreateRoomResponse response, LobbyRoomVisibility visibility, string submittedJoinCode)
	{
		if (response == null || response.Visibility != visibility || (visibility != LobbyRoomVisibility.Public && visibility != LobbyRoomVisibility.Private) || (visibility == LobbyRoomVisibility.Private && !UOSRoomInvite.IsValidJoinCode(submittedJoinCode)) || (visibility == LobbyRoomVisibility.Public && !string.IsNullOrEmpty(submittedJoinCode)) || (!string.IsNullOrEmpty(response.JoinCode) && response.JoinCode != submittedJoinCode))
		{
			return false;
		}
		response.JoinCode = submittedJoinCode ?? string.Empty;
		return true;
	}

	private static string StringValue(JToken token)
	{
		if (token == null || token.Type != JTokenType.String)
		{
			return null;
		}
		return token.Value<string>();
	}

	private static SteamLobbyRoomException InvalidResponse(long statusCode)
	{
		return new SteamLobbyRoomException("FUNCTION_INVALID_RESPONSE", statusCode, GetCloudErrorText("RoomTips_CloudInvalidResponse", 0L));
	}

	private static JToken ReadResponseEnvelope(string json, long statusCode, bool joining = false)
	{
		JToken jToken = null;
		try
		{
			if (!string.IsNullOrWhiteSpace(json) && json.Length <= 1048576)
			{
				using StringReader reader = new StringReader(json);
				using JsonTextReader jsonTextReader = new JsonTextReader(reader)
				{
					DateParseHandling = DateParseHandling.None,
					MaxDepth = 64
				};
				jToken = JToken.ReadFrom(jsonTextReader, new JsonLoadSettings
				{
					DuplicatePropertyNameHandling = DuplicatePropertyNameHandling.Error
				});
				if (jsonTextReader.Read() || jToken.Type != JTokenType.Object)
				{
					goto IL_0083;
				}
				JToken? jToken2 = jToken["ok"];
				if (jToken2 == null || jToken2.Type != JTokenType.Boolean)
				{
					goto IL_0083;
				}
				goto end_IL_003f;
				IL_0083:
				jToken = null;
				end_IL_003f:;
			}
		}
		catch (JsonException)
		{
			jToken = null;
		}
		if (jToken == null)
		{
			if (statusCode != 200)
			{
				throw ReadError(null, statusCode);
			}
			throw joining ? InvalidJoinResponse(statusCode) : InvalidResponse(statusCode);
		}
		if (statusCode != 200 || !jToken["ok"].Value<bool>())
		{
			throw ReadError(jToken["error"], statusCode);
		}
		return jToken;
	}

	private static SteamLobbyRoomException ReadError(JToken error, long statusCode)
	{
		string text = ((error != null && error.Type == JTokenType.Object) ? StringValue(error["code"]) : null);
		string text2 = text;
		string key;
		switch (text)
		{
		case "CLIENT_UPGRADE_REQUIRED":
		case "PROTOCOL_VERSION_UNSUPPORTED":
			key = "RoomTips_ClientUpgradeRequired";
			break;
		case "ROOM_ADMIN_TOKEN_REQUIRED":
		case "ROOM_ADMIN_TOKEN_INVALID":
		case "ROOM_ADMIN_TOKEN_EXPIRED":
		case "ROOM_ADMIN_TOKEN_FORBIDDEN":
		case "ROOM_ADMIN_FORBIDDEN":
			key = "RoomTips_RoomAdminTokenExpired";
			break;
		case "UNAUTHORIZED":
			key = "RoomTips_CloudUnauthorized";
			break;
		case "FORBIDDEN":
			key = "RoomTips_CloudForbidden";
			break;
		case "STEAM_USER_BANNED":
			key = "RoomTips_CloudAccountBlocked";
			break;
		case "CONFIG_NOT_READY":
		case "STEAM_CONFIG_NOT_READY":
		case "BLACKLIST_SWITCH_INVALID":
		case "BLACKLIST_CONFIG_NOT_READY":
		case "BLACKLIST_CONFIG_INVALID":
			key = "RoomTips_CloudConfiguration";
			break;
		case "STEAM_TIMEOUT":
		case "STEAM_UNAVAILABLE":
		case "STEAM_UNREACHABLE":
			key = "RoomTips_CloudSteamUnavailable";
			break;
		case "STEAM_API_REJECTED":
		case "STEAM_INVALID_RESPONSE":
			key = "RoomTips_CloudSteamInvalidResponse";
			break;
		case "BLACKLIST_UNAVAILABLE":
			key = "RoomTips_CloudPermissionCheck";
			break;
		case "INVALID_ROOM_CODE":
			key = "RoomError_InvalidCode";
			break;
		case "ROOM_UNAVAILABLE":
			key = "RoomError_NotFoundOrClosed";
			break;
		case "ROOM_PLAYER_LIMIT_EXCEEDED":
			key = "RoomTips_RoomPlayerLimitExceeded";
			break;
		case "INVALID_JSON":
		case "INVALID_PARAM":
		case "ROOM_PROFILE_NOT_ALLOWED":
			key = "RoomTips_CloudBadRequest";
			break;
		case "UNKNOWN_ACTION":
		case "METHOD_NOT_ALLOWED":
			key = "RoomTips_CloudConfiguration";
			break;
		case "JOIN_RATE_LIMITED":
			key = "RoomTips_CloudRateLimited";
			break;
		case "LOBBY_ALLOCATION_FAILED":
			key = "RoomTips_CloudAllocationFailed";
			break;
		case "LOBBY_ALLOCATION_TIMEOUT":
			key = "RoomTips_CloudAllocationTimeout";
			break;
		case "LOBBY_TIMEOUT":
		case "JOIN_TIMEOUT":
			key = "RoomTips_CloudTimeout";
			break;
		case "LOBBY_UNREACHABLE":
		case "JOIN_UNREACHABLE":
			key = "RoomTips_CloudUnavailable";
			break;
		case "LOBBY_INVALID_RESPONSE":
		case "JOIN_INVALID_RESPONSE":
			key = "RoomTips_CloudInvalidResponse";
			break;
		case "LOBBY_ERROR":
		case "LOBBY_UPSTREAM_REJECTED":
		case "LOBBY_REJECTED":
		case "JOIN_REJECTED":
		case "INTERNAL_ERROR":
			key = GetHttpErrorTextKey(statusCode);
			break;
		default:
			text = ((statusCode <= 0) ? "FUNCTION_UNREACHABLE" : ((statusCode == 200) ? "FUNCTION_ERROR" : ("HTTP_" + statusCode.ToString(CultureInfo.InvariantCulture))));
			key = GetHttpErrorTextKey(statusCode);
			break;
		}
		JToken jToken = ((error != null && error.Type == JTokenType.Object) ? error["upstream"] : null);
		string text3 = ((jToken != null && jToken.Type == JTokenType.Object) ? StringValue(jToken["RoomUuid"]) : null);
		if (!Guid.TryParseExact(text3, "D", out var result) || result == Guid.Empty)
		{
			text3 = null;
		}
		int num;
		if (jToken != null && jToken.Type == JTokenType.Object)
		{
			JToken? jToken2 = jToken["CleanupFailed"];
			if (jToken2 != null && jToken2.Type == JTokenType.Boolean)
			{
				num = (jToken["CleanupFailed"].Value<bool>() ? 1 : 0);
				goto IL_0832;
			}
		}
		num = 0;
		goto IL_0832;
		IL_0832:
		bool cleanupFailed = (byte)num != 0;
		string telemetryCode = ((text2 != null && text2.Length <= 64 && Regex.IsMatch(text2, "\\A[A-Z][A-Z0-9_]*\\z")) ? text2 : text);
		return new SteamLobbyRoomException(text, statusCode, GetCloudErrorText(key, statusCode), text3, cleanupFailed, telemetryCode);
	}

	private static string GetHttpErrorTextKey(long statusCode)
	{
		if (statusCode <= 422)
		{
			long num = statusCode - 400;
			if ((ulong)num <= 9uL)
			{
				switch ((int)num)
				{
				case 0:
					goto IL_0088;
				case 1:
					return "RoomTips_CloudUnauthorized";
				case 3:
					return "RoomTips_CloudForbidden";
				case 4:
					return "RoomTips_CloudNotFound";
				case 8:
					goto IL_00a0;
				case 9:
					return "RoomTips_CloudConflict";
				case 2:
				case 5:
				case 6:
				case 7:
					goto IL_00c4;
				}
			}
			if (statusCode == 422)
			{
				goto IL_0088;
			}
		}
		else
		{
			if (statusCode == 429)
			{
				return "RoomTips_CloudRateLimited";
			}
			long num2 = statusCode - 500;
			if ((ulong)num2 <= 4uL)
			{
				switch ((int)num2)
				{
				case 4:
					break;
				case 0:
					return "RoomTips_CloudServerError";
				case 2:
					return "RoomTips_CloudBadGateway";
				case 3:
					return "RoomTips_CloudUnavailable";
				default:
					goto IL_00c4;
				}
				goto IL_00a0;
			}
		}
		goto IL_00c4;
		IL_00c4:
		if (statusCode > 0)
		{
			return "RoomTips_CloudFailed";
		}
		return "RoomTips_CloudUnreachable";
		IL_0088:
		return "RoomTips_CloudBadRequest";
		IL_00a0:
		return "RoomTips_CloudTimeout";
	}

	private static string GetCloudErrorText(string key, long statusCode = 0L)
	{
		string text = key switch
		{
			"RoomTips_ClientUpgradeRequired" => "房间服务已升级，请更新游戏客户端后重试。", 
			"RoomTips_RoomAdminTokenExpired" => "房间管理凭据已失效，请退出并重新创建房间。", 
			"RoomTips_CloudBadRequest" => "请求参数无效，请检查输入后重试。", 
			"RoomTips_RoomPlayerLimitExceeded" => "房间人数超过限制", 
			"RoomTips_CloudUnauthorized" => "身份验证失败，请确认登录状态后重试。", 
			"RoomTips_CloudForbidden" => "当前账号没有执行此操作的权限。", 
			"RoomTips_CloudNotFound" => "请求的服务或资源不存在，请稍后重试。", 
			"RoomTips_CloudConflict" => "房间当前状态不允许此操作，请刷新后重试。", 
			"RoomTips_CloudRateLimited" => "请求过于频繁，请稍后再试。", 
			"RoomTips_CloudTimeout" => "服务请求超时，操作结果尚未确认，请检查后再试。", 
			"RoomTips_CloudServerError" => "服务处理异常，请稍后检查操作结果。", 
			"RoomTips_CloudBadGateway" => "上游服务响应异常，请稍后再试。", 
			"RoomTips_CloudUnavailable" => "服务暂时不可用，请稍后再试。", 
			"RoomTips_CloudFailed" => "服务请求失败，请稍后检查操作结果。（错误码：{0}）", 
			"RoomTips_CloudInvalidResponse" => "服务返回的数据无效，操作结果尚未确认，请检查后再试。", 
			"RoomTips_CloudUnreachable" => "服务连接中断或超时，操作结果尚未确认，请检查网络后再试。", 
			"RoomTips_CloudAccountBlocked" => "该账号暂时无法使用房间服务。", 
			"RoomTips_CloudConfiguration" => "房间服务配置异常，请稍后再试。", 
			"RoomTips_CloudSteamUnavailable" => "Steam 验票服务暂时不可用，请稍后再试。", 
			"RoomTips_CloudSteamInvalidResponse" => "Steam 验票服务返回异常，请稍后再试。", 
			"RoomTips_CloudPermissionCheck" => "账号权限检查暂时不可用，请稍后再试。", 
			"RoomTips_CloudAllocationFailed" => "房间分配失败，请稍后再试。", 
			"RoomTips_CloudAllocationTimeout" => "等待房间分配超时，服务端已尝试清理房间。", 
			"RoomTips_CloudSteamChanged" => "Steam 登录状态已改变，请重新加入。", 
			"RoomError_InvalidCode" => "房间码无效，请检查后重新输入。", 
			"RoomError_NotFoundOrClosed" => "房间不存在或已关闭。", 
			_ => "服务请求失败，请稍后再试。", 
		};
		string text2 = (LocalizationMgr.IsInitialized ? SingletonT<LocalizationMgr>.Instance.GetText(key) : null);
		if (string.IsNullOrWhiteSpace(text2) || text2 == key)
		{
			text2 = text;
		}
		try
		{
			return string.Format(CultureInfo.CurrentCulture, text2, statusCode);
		}
		catch (FormatException)
		{
			return string.Format(CultureInfo.CurrentCulture, text, statusCode);
		}
	}

	internal static async UniTask<UOSRoomAdmission> GetRoomCredentialsAsync(string endpoint, string roomCode, ulong steamId, CancellationToken cancellationToken)
	{
		if (!PlayerLoopHelper.IsMainThread)
		{
			throw new InvalidOperationException("获取加入凭据必须在 Unity 主线程调用。");
		}
		cancellationToken.ThrowIfCancellationRequested();
		Uri uri = ValidateEndpoint(endpoint);
		if (!IsRoomCode(roomCode))
		{
			throw new SteamLobbyRoomException("INVALID_ROOM_CODE", 0L, GetCloudErrorText("RoomError_InvalidCode", 0L));
		}
		ValidateCurrentSteamId(steamId);
		JSONObject jSONObject = new JSONObject
		{
			["action"] = "getRoomCredentials",
			["roomCode"] = roomCode,
			["protocolVersion"] = 2,
			["steamId"] = steamId.ToString(CultureInfo.InvariantCulture)
		};
		(string, long) tuple = await SendRequestAsync(uri, jSONObject.ToString(), 16f, GetCloudErrorText("RoomTips_CloudTimeout", 0L), cancellationToken);
		cancellationToken.ThrowIfCancellationRequested();
		ValidateCurrentSteamId(steamId);
		return ParseJoinResponse(tuple.Item1, tuple.Item2, steamId, roomCode);
	}

	internal static UOSRoomAdmission ParseJoinResponse(string json, long statusCode, ulong steamId, string roomCode)
	{
		try
		{
			JToken jToken = ReadResponseEnvelope(json, statusCode, joining: true);
			if (steamId == 0L || !IsRoomCode(roomCode))
			{
				throw InvalidJoinResponse(statusCode);
			}
			JToken jToken2 = jToken["data"];
			if (jToken2 == null || jToken2.Type != JTokenType.Object || StringValue(jToken2["RequesterId"]) != steamId.ToString(CultureInfo.InvariantCulture) || !string.Equals(StringValue(jToken2["RoomCode"]), roomCode, StringComparison.OrdinalIgnoreCase) || !Guid.TryParseExact(StringValue(jToken2["RoomUuid"]), "D", out var result) || result == Guid.Empty)
			{
				throw InvalidJoinResponse(statusCode);
			}
			string text = StringValue(jToken2["Visibility"]);
			if (text != "PUBLIC" && text != "PRIVATE")
			{
				throw InvalidJoinResponse(statusCode);
			}
			return new UOSRoomAdmission(result.ToString("D"), text == "PRIVATE");
		}
		catch (SteamLobbyRoomException)
		{
			throw;
		}
		catch (Exception)
		{
			throw InvalidJoinResponse(statusCode);
		}
	}

	private static bool IsRoomCode(string code)
	{
		if (code == null || code.Length != 6)
		{
			return false;
		}
		foreach (char c in code)
		{
			if ((c < '0' || c > '9') && (c < 'A' || c > 'Z') && (c < 'a' || c > 'z'))
			{
				return false;
			}
		}
		return true;
	}

	private static SteamLobbyRoomException InvalidJoinResponse(long statusCode)
	{
		return new SteamLobbyRoomException("JOIN_INVALID_RESPONSE", statusCode, GetCloudErrorText("RoomTips_CloudInvalidResponse", 0L));
	}

	internal static async UniTask<QueryRoomResponse> UpdateRoomAsync(string endpoint, string roomUuid, string roomCode, string roomName, int playerLimit, LobbyRoomVisibility visibility, string joinCode, UOSRoomAdminSession adminSession, CancellationToken cancellationToken)
	{
		JSONObject payload = BuildUpdateRoomPayload(roomUuid, roomCode, roomName, playerLimit, visibility, joinCode);
		(string, long, ulong) tuple = await SendAuthenticatedRoomUpdateAsync(endpoint, roomUuid, payload, adminSession, cancellationToken);
		return ParseUpdateRoomResponse(tuple.Item1, tuple.Item2, tuple.Item3, roomUuid, roomCode, roomName, playerLimit, visibility);
	}

	internal static async UniTask<QueryRoomResponse> ChangeRoomStatusAsync(string endpoint, string roomUuid, string roomCode, LobbyRoomStatus status, UOSRoomAdminSession adminSession, CancellationToken cancellationToken)
	{
		JSONObject payload = BuildChangeRoomStatusPayload(roomUuid, roomCode, status);
		(string, long, ulong) tuple = await SendAuthenticatedRoomUpdateAsync(endpoint, roomUuid, payload, adminSession, cancellationToken);
		return ParseChangeRoomStatusResponse(tuple.Item1, tuple.Item2, tuple.Item3, roomUuid, roomCode, status);
	}

	private static async UniTask<(string json, long statusCode, ulong steamId)> SendAuthenticatedRoomUpdateAsync(string endpoint, string roomUuid, JSONObject payload, UOSRoomAdminSession adminSession, CancellationToken cancellationToken)
	{
		cancellationToken.ThrowIfCancellationRequested();
		Uri uri = ValidateEndpoint(endpoint);
		if (adminSession == null || adminSession.RoomUuid != roomUuid || adminSession.Endpoint != endpoint)
		{
			throw RoomAdminTokenExpired();
		}
		ulong steamId = adminSession.OwnerId;
		ValidateCurrentSteamId(steamId);
		string text = await adminSession.GetTokenAsync(cancellationToken);
		ValidateCurrentSteamId(steamId);
		payload["roomAdminToken"] = text;
		(string, long) tuple = await SendRequestAsync(uri, payload.ToString(), 50f, GetCloudErrorText("RoomTips_CloudTimeout", 0L), cancellationToken);
		cancellationToken.ThrowIfCancellationRequested();
		ValidateCurrentSteamId(steamId);
		return (tuple.Item1, tuple.Item2, steamId);
	}

	private static SteamLobbyRoomException RoomUpdateSteamIdentityChanged()
	{
		return new SteamLobbyRoomException("STEAM_ID_CHANGED", 0L, GetCloudErrorText("RoomTips_CloudSteamChanged", 0L));
	}

	internal static JSONObject BuildUpdateRoomPayload(string roomUuid, string roomCode, string roomName, int playerLimit, LobbyRoomVisibility visibility, string joinCode)
	{
		ValidateRoomUpdateBinding(roomUuid, roomCode);
		if (string.IsNullOrWhiteSpace(roomName))
		{
			throw new ArgumentException("房间名称不能为空。", "roomName");
		}
		if (playerLimit <= 0)
		{
			throw new ArgumentOutOfRangeException("playerLimit", "房间人数必须为正整数。");
		}
		if (visibility != LobbyRoomVisibility.Public && visibility != LobbyRoomVisibility.Private)
		{
			throw new ArgumentException("房间可见性必须为 Public 或 Private。", "visibility");
		}
		if ((visibility == LobbyRoomVisibility.Private && !UOSRoomInvite.IsValidJoinCode(joinCode)) || (visibility == LobbyRoomVisibility.Public && !string.IsNullOrEmpty(joinCode)))
		{
			throw new ArgumentException("房间密码与可见性不匹配。", "joinCode");
		}
		string text = roomName.Trim();
		JSONObject value = new JSONObject
		{
			["roomName"] = text,
			["playerLimit"] = playerLimit.ToString(CultureInfo.InvariantCulture)
		};
		JSONObject jSONObject = new JSONObject
		{
			["RoomName"] = text,
			["Visibility"] = ((visibility == LobbyRoomVisibility.Private) ? "PRIVATE" : "PUBLIC"),
			["CustomProperties"] = value
		};
		if (visibility == LobbyRoomVisibility.Private)
		{
			jSONObject["JoinCode"] = joinCode;
		}
		return new JSONObject
		{
			["action"] = "updateRoom",
			["protocolVersion"] = 2,
			["roomUuid"] = roomUuid,
			["fields"] = jSONObject
		};
	}

	internal static JSONObject BuildChangeRoomStatusPayload(string roomUuid, string roomCode, LobbyRoomStatus status)
	{
		ValidateRoomUpdateBinding(roomUuid, roomCode);
		if (status != LobbyRoomStatus.Ready && status != LobbyRoomStatus.Running)
		{
			throw new ArgumentException("房间目标状态必须为 Ready 或 Running。", "status");
		}
		return new JSONObject
		{
			["action"] = "changeRoomStatus",
			["protocolVersion"] = 2,
			["roomUuid"] = roomUuid,
			["status"] = ((status == LobbyRoomStatus.Running) ? "RUNNING" : "READY")
		};
	}

	private static void ValidateRoomUpdateBinding(string roomUuid, string roomCode)
	{
		if (roomUuid == null || roomUuid.Length != 36 || !Guid.TryParseExact(roomUuid, "D", out var result) || result == Guid.Empty || !IsRoomCode(roomCode))
		{
			throw new ArgumentException("房间标识无效。");
		}
	}

	internal static QueryRoomResponse ParseUpdateRoomResponse(string json, long statusCode, ulong steamId, string roomUuid, string roomCode, string roomName, int playerLimit, LobbyRoomVisibility visibility)
	{
		QueryRoomResponse queryRoomResponse = ParseRoomUpdateSnapshot(json, statusCode, steamId, roomUuid, roomCode);
		string text = roomName?.Trim();
		if (string.IsNullOrEmpty(text) || playerLimit <= 0 || playerLimit > queryRoomResponse.MaxPlayers || queryRoomResponse.Name != text || queryRoomResponse.Visibility != visibility || !queryRoomResponse.CustomProperties.TryGetValue("roomName", out var value) || value != text || !queryRoomResponse.CustomProperties.TryGetValue("playerLimit", out var value2) || value2 != playerLimit.ToString(CultureInfo.InvariantCulture) || !queryRoomResponse.CustomProperties.TryGetValue("hostSteamId", out var value3) || value3 != steamId.ToString(CultureInfo.InvariantCulture))
		{
			throw InvalidResponse(statusCode);
		}
		return queryRoomResponse;
	}

	internal static QueryRoomResponse ParseChangeRoomStatusResponse(string json, long statusCode, ulong steamId, string roomUuid, string roomCode, LobbyRoomStatus status)
	{
		QueryRoomResponse queryRoomResponse = ParseRoomUpdateSnapshot(json, statusCode, steamId, roomUuid, roomCode);
		if ((status != LobbyRoomStatus.Ready && status != LobbyRoomStatus.Running) || queryRoomResponse.Status != status)
		{
			throw InvalidResponse(statusCode);
		}
		return queryRoomResponse;
	}

	private static QueryRoomResponse ParseRoomUpdateSnapshot(string json, long statusCode, ulong steamId, string roomUuid, string roomCode)
	{
		try
		{
			JToken jToken = ReadResponseEnvelope(json, statusCode);
			string text = steamId.ToString(CultureInfo.InvariantCulture);
			JToken jToken2 = jToken["data"];
			if (steamId != 0L && roomUuid != null && roomUuid.Length == 36 && Guid.TryParseExact(roomUuid, "D", out var result) && !(result == Guid.Empty) && IsRoomCode(roomCode) && jToken2 != null && jToken2.Type == JTokenType.Object && !(StringValue(jToken2["RequesterId"]) != text) && !(StringValue(jToken2["OwnerId"]) != text))
			{
				string text2 = StringValue(jToken2["RoomUuid"]);
				if (text2 != null && text2.Length == 36 && Guid.TryParseExact(StringValue(jToken2["RoomUuid"]), "D", out var result2) && !(result2 != result) && IsRoomCode(StringValue(jToken2["RoomCode"])) && string.Equals(StringValue(jToken2["RoomCode"]), roomCode, StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(StringValue(jToken2["Name"])))
				{
					JToken? jToken3 = jToken2["MaxPlayers"];
					if (jToken3 != null && jToken3.Type == JTokenType.Integer && jToken2["MaxPlayers"].Value<long>() > 0 && jToken2["MaxPlayers"].Value<long>() <= int.MaxValue)
					{
						JToken? jToken4 = jToken2["CustomProperties"];
						if (jToken4 != null && jToken4.Type == JTokenType.Object)
						{
							string text3 = StringValue(jToken2["Status"]);
							string text4 = StringValue(jToken2["Visibility"]);
							if ((text3 != "READY" && text3 != "RUNNING") || (text4 != "PUBLIC" && text4 != "PRIVATE"))
							{
								throw InvalidResponse(statusCode);
							}
							Dictionary<string, string> dictionary = new Dictionary<string, string>(StringComparer.Ordinal);
							foreach (JToken item in (IEnumerable<JToken>)jToken2["CustomProperties"])
							{
								JToken first = item.First;
								if (!(item is JProperty jProperty) || first == null || first.Type != JTokenType.String)
								{
									throw InvalidResponse(statusCode);
								}
								dictionary.Add(jProperty.Name, first.Value<string>());
							}
							return new QueryRoomResponse
							{
								RoomUuid = result2.ToString("D"),
								RoomCode = StringValue(jToken2["RoomCode"]),
								OwnerId = text,
								Name = StringValue(jToken2["Name"]),
								MaxPlayers = jToken2["MaxPlayers"].Value<int>(),
								Visibility = ((!(text4 == "PRIVATE")) ? LobbyRoomVisibility.Public : LobbyRoomVisibility.Private),
								Status = ((text3 == "RUNNING") ? LobbyRoomStatus.Running : LobbyRoomStatus.Ready),
								CustomProperties = dictionary
							};
						}
					}
				}
			}
			throw InvalidResponse(statusCode);
		}
		catch (SteamLobbyRoomException)
		{
			throw;
		}
		catch (Exception)
		{
			throw InvalidResponse(statusCode);
		}
	}

	internal static async UniTask<string> VerifyRoomPlayerAsync(string endpoint, string claimedSteamId, CancellationToken cancellationToken)
	{
		if (!PlayerLoopHelper.IsMainThread)
		{
			throw new InvalidOperationException("玩家入房检查必须在 Unity 主线程调用。");
		}
		cancellationToken.ThrowIfCancellationRequested();
		Uri uri = ValidateEndpoint(endpoint);
		if (!IsValidRoomPlayerId(claimedSteamId))
		{
			throw new SteamLobbyRoomException("INVALID_STEAM_ID", 0L, GetCloudErrorText("RoomTips_CloudUnauthorized", 0L));
		}
		JSONObject jSONObject = new JSONObject
		{
			["action"] = "verifyRoomPlayer",
			["protocolVersion"] = 2,
			["steamId"] = claimedSteamId
		};
		(string, long) tuple = await SendRequestAsync(uri, jSONObject.ToString(), 16f, GetCloudErrorText("RoomTips_CloudTimeout", 0L), cancellationToken);
		cancellationToken.ThrowIfCancellationRequested();
		return ParseRoomPlayerResponse(tuple.Item1, tuple.Item2, claimedSteamId);
	}

	internal static bool IsValidRoomPlayerId(string userId)
	{
		if (userId == null || userId.Length != 17 || !ulong.TryParse(userId, NumberStyles.None, CultureInfo.InvariantCulture, out var result) || userId != result.ToString(CultureInfo.InvariantCulture))
		{
			return false;
		}
		CSteamID cSteamID = new CSteamID(result);
		if (cSteamID.IsValid() && cSteamID.BIndividualAccount() && cSteamID.GetEUniverse() == EUniverse.k_EUniversePublic)
		{
			return cSteamID.GetUnAccountInstance() == 1;
		}
		return false;
	}

	internal static string ParseRoomPlayerResponse(string json, long statusCode, string expectedSteamId)
	{
		try
		{
			if (json != null && json.Length > 16384)
			{
				throw (statusCode != 200) ? ReadError(null, statusCode) : InvalidResponse(statusCode);
			}
			JToken jToken = ReadResponseEnvelope(json, statusCode)["data"];
			if (jToken != null && jToken.Type == JTokenType.Object)
			{
				JToken? jToken2 = jToken["accepted"];
				if (jToken2 != null && jToken2.Type == JTokenType.Boolean && jToken["accepted"].Value<bool>())
				{
					JToken? jToken3 = jToken["protocolVersion"];
					if (jToken3 != null && jToken3.Type == JTokenType.Integer && jToken["protocolVersion"].Value<int>() == 2)
					{
						JToken? jToken4 = jToken["steamVerified"];
						if (jToken4 != null && jToken4.Type == JTokenType.Boolean && !jToken["steamVerified"].Value<bool>())
						{
							string text = StringValue(jToken["userId"]);
							if (!IsValidRoomPlayerId(text) || text != expectedSteamId)
							{
								throw InvalidResponse(statusCode);
							}
							return text;
						}
					}
				}
			}
			throw InvalidResponse(statusCode);
		}
		catch (SteamLobbyRoomException)
		{
			throw;
		}
		catch (Exception)
		{
			throw InvalidResponse(statusCode);
		}
	}
}
