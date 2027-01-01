using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using Cysharp.Threading.Tasks;
using Mirror;
using Mirror.FizzySteam;
using Steamworks;
using UnityEngine;

[NetMessageHandler(ENetMessageHandlerType.Login)]
public class LoginMessageHandler : INetMessageHandler
{
	private sealed class ServerLoginState
	{
		public string PlayerID { get; }

		public Room Room { get; }

		public ELoginErrorCode ErrorCode { get; set; }

		public string KickIdentity { get; set; }

		public bool IsVerifying { get; set; }

		public ulong SteamLobbyId { get; set; }

		public string SteamInviteSecret { get; set; }

		public CancellationTokenSource VerificationCancellation { get; set; }

		public ServerLoginState(string playerID, Room room, ELoginErrorCode errorCode, string kickIdentity = null)
		{
			PlayerID = playerID;
			Room = room;
			ErrorCode = errorCode;
			KickIdentity = kickIdentity;
		}
	}

	private bool mClientUOSLoginSent;

	private readonly Dictionary<NetworkConnectionToClient, ServerLoginState> mServerLoginStates = new Dictionary<NetworkConnectionToClient, ServerLoginState>();

	public bool IsLogined { get; private set; }

	private void SendUOSLogin(Login_C2S request)
	{
		NetManager instance = MonoSingletonT<NetManager>.Instance;
		NetworkConnectionToServer connection = NetworkClient.connection;
		int clientJoinVersion = instance.ClientJoinVersion;
		if (mClientUOSLoginSent || GameRoot.Inst.NetworkType != ENetworkType.UOS || !instance.IsClientLoginPending(connection, clientJoinVersion))
		{
			return;
		}
		try
		{
			string uOSUID = instance.UOSUID;
			if (!SteamManager.CallbackPumpActive || !SteamLobbyRoomClient.IsValidRoomPlayerId(uOSUID) || uOSUID != SteamUser.GetSteamID().m_SteamID.ToString(CultureInfo.InvariantCulture))
			{
				throw new InvalidOperationException("当前账号与 Relay 入房账号不一致。");
			}
			request.RoomAuthVersion = 2u;
			request.ClaimedSteamId = uOSUID;
			mClientUOSLoginSent = true;
			connection.Send(request);
		}
		catch (Exception)
		{
			if ((object)instance == MonoSingletonT<NetManager>.Instance && GameRoot.Inst.NetworkType == ENetworkType.UOS && instance.IsClientLoginPending(connection, clientJoinVersion))
			{
				OnLoginResponse(new Login_S2C
				{
					ErrorCode = ELoginErrorCode.AuthenticationFailed
				}, clientJoinVersion);
			}
		}
	}

	internal void CancelClientRoomAuthentication()
	{
		mClientUOSLoginSent = false;
	}

	public void RegisterClientMessageHandlers()
	{
		CancelClientRoomAuthentication();
		IsLogined = false;
		int joinVersion = MonoSingletonT<NetManager>.Instance.ClientJoinVersion;
		NetworkClient.RegisterHandler((Login_S2C response) =>
		{
			OnLoginResponse(response, joinVersion);
		});
		NetworkClient.RegisterHandler((RoomJoinRejected_S2C response) =>
		{
			OnRoomJoinRejected(response, joinVersion);
		});
		NetworkClient.RegisterHandler<SyncSteamLobbyCode_S2C>(OnSyncSteamLobbyCodeResponse);
		if (GameRoot.Inst.NetworkType != ENetworkType.Steam)
		{
			return;
		}
		NetworkClient.RegisterHandler((SteamRoomInvite_S2C response) =>
		{
			if (joinVersion == MonoSingletonT<NetManager>.Instance.ClientJoinVersion && NetworkClient.isConnected)
			{
				MonoSingletonT<SteamLobbyManager>.Instance.ApplyAuthenticatedInvite(response);
			}
		});
	}

	public void UnRegisterClientMessageHandlers()
	{
		CancelClientRoomAuthentication();
		NetworkClient.UnregisterHandler<Login_S2C>();
		NetworkClient.UnregisterHandler<RoomJoinRejected_S2C>();
		NetworkClient.UnregisterHandler<SyncSteamLobbyCode_S2C>();
		NetworkClient.UnregisterHandler<SteamRoomInvite_S2C>();
		IsLogined = false;
	}

	public void SendLoginRequest()
	{
		if (!NetworkClient.isConnected)
		{
			DebugUtil.LogE("[LoginMessageHandler.Client] 客户端未连接，无法发送登录请求");
			return;
		}
		Login_C2S login_C2S = new Login_C2S
		{
			UID = 1u,
			PlayerID = PlayerIdentityManager.PlayerID,
			VersionIndex = GameRoot.Inst.VersionIndex,
			UIDProtocolVersion = 3149u
		};
		if (GameRoot.Inst.NetworkType == ENetworkType.UOS && !MonoSingletonT<NetManager>.Instance.IsHost())
		{
			SendUOSLogin(login_C2S);
			return;
		}
		if (GameRoot.Inst.NetworkType == ENetworkType.Steam && !MonoSingletonT<NetManager>.Instance.IsHost())
		{
			login_C2S.RoomAuthVersion = 3u;
			login_C2S.SteamLobbyId = MonoSingletonT<SteamLobbyManager>.Instance.LobbyID.m_SteamID;
			login_C2S.SteamInviteSecret = MonoSingletonT<SteamLobbyManager>.Instance.PendingInviteSecret;
		}
		NetworkClient.Send(login_C2S);
	}

	private void OnSyncSteamLobbyCodeResponse(SyncSteamLobbyCode_S2C response)
	{
		ApplySteamLobbyCode(response.LobbyCode);
	}

	private async void OnLoginResponse(Login_S2C response, int joinVersion)
	{
		NetManager netManager = MonoSingletonT<NetManager>.Instance;
		NetworkConnectionToServer connection = NetworkClient.connection;
		if (!netManager.IsClientLoginPending(connection, joinVersion))
		{
			HandleLoginCheckFailure(netManager, connection, joinVersion);
			return;
		}
		netManager.RecordNetworkHostReplyReceived();
		CancelClientRoomAuthentication();
		int versionIndex = GameRoot.Inst.VersionIndex;
		if (DebugUtil.IsLogEnabled)
		{
			int num = (SteamManager.Initialized ? SteamApps.GetAppBuildId() : 0);
			DebugUtil.LogI("Server Build ID:::" + response.HostBuildId + "-------------Local BuildID:::" + num);
			DebugUtil.LogI("VersionIndex:::" + response.VersionIndex + "-------------Local VersionIndex:::" + versionIndex);
		}
		if (response.ErrorCode == ELoginErrorCode.None && (response.UIDProtocolVersion != 3149 || (GameRoot.Inst.NetworkType == ENetworkType.UOS && !netManager.IsHost() && response.RoomAuthVersion != 2) || (GameRoot.Inst.NetworkType == ENetworkType.Steam && !netManager.IsHost() && response.RoomAuthVersion != 3)))
		{
			response.ErrorCode = ELoginErrorCode.VersionMismatch;
		}
		switch (response.ErrorCode)
		{
		case ELoginErrorCode.None:
			while (!GameRoot.Inst.InitComplete)
			{
				await UniTask.DelayFrame(1);
				if (!netManager.IsClientLoginPending(connection, joinVersion))
				{
					HandleLoginCheckFailure(netManager, connection, joinVersion);
					return;
				}
			}
			if (!netManager.TryCompleteClientLogin(connection, joinVersion))
			{
				HandleLoginCheckFailure(netManager, connection, joinVersion);
				break;
			}
			IsLogined = true;
			ApplySteamLobbyCode(response.LobbyCode);
			if (GameRoot.Inst.NetworkType == ENetworkType.Steam && !NetworkClient.ready)
			{
				NetworkClient.Ready();
			}
			if (!response.isTestScene)
			{
				MonoSingletonT<SceneManager>.Instance.ChangeScene(2001);
			}
			else
			{
				MonoSingletonT<SceneManager>.Instance.ChangeScene(9999);
			}
			break;
		case ELoginErrorCode.VersionMismatch:
		{
			if (!netManager.TryCompleteClientLogin(connection, joinVersion))
			{
				HandleLoginCheckFailure(netManager, connection, joinVersion);
				break;
			}
			netManager.RecordNetworkJoinResult(SteamNetworkStat.JoinRejected, JoinFailureDetail.VersionMismatch);
			bool flag = ((response.UIDProtocolVersion == 3149) ? (versionIndex < response.VersionIndex) : (response.UIDProtocolVersion > 3149));
			if (GameRoot.Inst.NetworkType == ENetworkType.UOS && response.RoomAuthVersion != 2)
			{
				flag = response.RoomAuthVersion > 2;
			}
			string content = (flag ? SingletonT<LocalizationMgr>.Instance.GetText("UI_Login_BuildInfo_CurrentClinetOld") : SingletonT<LocalizationMgr>.Instance.GetText("UI_Login_BuildInfo_HostClinetOld"));
			await MonoSingletonT<NetManager>.Instance.ShutDownClient();
			if (joinVersion == netManager.ClientJoinVersion && !NetworkClient.active && !NetworkServer.active)
			{
				GameRoot.Inst.LoadingUI.SafeSetActive(active: false);
				await SingletonT<UIManager>.Instance.ShowUI(EUIWindowType.Login);
				GameUtility.ShowCommonConfirmPop(content, SingletonT<LocalizationMgr>.Instance.GetText("UI_CommonConfirmPop_p_confirm2"), SingletonT<LocalizationMgr>.Instance.GetText("UI_CommonConfirmPop_p_close"), null, null);
			}
			break;
		}
		case ELoginErrorCode.RoomFull:
			if (!netManager.TryCompleteClientLogin(connection, joinVersion))
			{
				HandleLoginCheckFailure(netManager, connection, joinVersion);
				break;
			}
			netManager.RecordNetworkJoinResult(SteamNetworkStat.JoinRejected, JoinFailureDetail.RoomFull);
			MonoSingletonT<NetManager>.Instance.ShutDownClient().Forget();
			GameUtility.ShowCommonConfirmPop(SingletonT<LocalizationMgr>.Instance.GetText("RoomError_Full"), SingletonT<LocalizationMgr>.Instance.GetText("CanNotConnectTipsConfirmButton1"), SingletonT<LocalizationMgr>.Instance.GetText("CanNotConnectTipsConfirmButton2"), OnSureCallBack, OnSureCallBack);
			break;
		case ELoginErrorCode.NotInRoom:
			if (!netManager.TryCompleteClientLogin(connection, joinVersion))
			{
				HandleLoginCheckFailure(netManager, connection, joinVersion);
				break;
			}
			netManager.RecordNetworkJoinResult(SteamNetworkStat.JoinRejected, JoinFailureDetail.RoomUnavailable);
			MonoSingletonT<NetManager>.Instance.ShutDownClient().Forget();
			GameUtility.ShowCommonConfirmPop(SingletonT<LocalizationMgr>.Instance.GetText("RoomError_GameStarted"), SingletonT<LocalizationMgr>.Instance.GetText("CanNotConnectTipsConfirmButton1"), SingletonT<LocalizationMgr>.Instance.GetText("CanNotConnectTipsConfirmButton2"), OnSureCallBack, OnSureCallBack);
			break;
		case ELoginErrorCode.HostLoading:
		case ELoginErrorCode.RoomUnavailable:
		case ELoginErrorCode.AuthenticationFailed:
		case ELoginErrorCode.SteamInviteInvalid:
			if (!netManager.TryCompleteClientLogin(connection, joinVersion))
			{
				HandleLoginCheckFailure(netManager, connection, joinVersion);
			}
			else
			{
				ShowRoomAdmissionFailure(response.ErrorCode);
			}
			break;
		case ELoginErrorCode.Kicked:
			if (!netManager.TryCompleteClientLogin(connection, joinVersion))
			{
				HandleLoginCheckFailure(netManager, connection, joinVersion);
			}
			else
			{
				await MonoSingletonT<NetManager>.Instance.ShowRoomKickTipAsync(isRejoin: true);
			}
			break;
		default:
		{
			byte errorCode = (byte)response.ErrorCode;
			netManager.RememberJoinFailureDetail(NetManager.UnmappedJoinCode("Login", errorCode.ToString()));
			break;
		}
		}
	}

	private void OnRoomJoinRejected(RoomJoinRejected_S2C response, int joinVersion)
	{
		if (joinVersion == MonoSingletonT<NetManager>.Instance.ClientJoinVersion && !NetworkServer.active && IsLogined && NetworkClient.isConnected && !MonoSingletonT<RoomManager>.Instance.CreatePlayersComplete)
		{
			ELoginErrorCode errorCode = response.ErrorCode;
			if (errorCode == ELoginErrorCode.HostLoading || errorCode == ELoginErrorCode.RoomUnavailable || errorCode == ELoginErrorCode.NotInRoom || errorCode == ELoginErrorCode.RoomFull)
			{
				ShowRoomAdmissionFailure(response.ErrorCode);
			}
			else if (!Enum.IsDefined(typeof(ELoginErrorCode), response.ErrorCode))
			{
				NetManager instance = MonoSingletonT<NetManager>.Instance;
				byte errorCode2 = (byte)response.ErrorCode;
				instance.RememberJoinFailureDetail(NetManager.UnmappedJoinCode("RoomJoin", errorCode2.ToString()));
			}
		}
	}

	private void ShowRoomAdmissionFailure(ELoginErrorCode errorCode)
	{
		NetManager instance = MonoSingletonT<NetManager>.Instance;
		SteamNetworkStat result = ((errorCode == ELoginErrorCode.AuthenticationFailed) ? SteamNetworkStat.JoinAuthFailed : SteamNetworkStat.JoinRejected);
		instance.RecordNetworkJoinResult(result, errorCode switch
		{
			ELoginErrorCode.RoomFull => JoinFailureDetail.RoomFull, 
			ELoginErrorCode.AuthenticationFailed => JoinFailureDetail.AuthFailed, 
			ELoginErrorCode.SteamInviteInvalid => JoinFailureDetail.InvalidCode, 
			_ => JoinFailureDetail.RoomUnavailable, 
		});
		IsLogined = false;
		MonoSingletonT<SceneManager>.Instance.HandleRoomJoinFailure(errorCode switch
		{
			ELoginErrorCode.HostLoading => "RoomError_HostLoading", 
			ELoginErrorCode.NotInRoom => "RoomError_GameStarted", 
			ELoginErrorCode.RoomFull => "RoomError_Full", 
			ELoginErrorCode.AuthenticationFailed => "RoomTips_CloudUnauthorized", 
			ELoginErrorCode.SteamInviteInvalid => "RoomError_InvalidCode", 
			_ => "RoomError_RoomUnavailable", 
		});
		MonoSingletonT<NetManager>.Instance.ShutDownClient().Forget();
	}

	private void HandleLoginCheckFailure(NetManager netManager, NetworkConnectionToServer connection, int joinVersion)
	{
		if (netManager.TryFailClientLogin(connection, joinVersion, out var failure))
		{
			netManager.ShutDownClient().Forget();
			string key = failure switch
			{
				NetManager.EClientLoginFailure.Timeout => "RoomError_LoginTimeout", 
				NetManager.EClientLoginFailure.ConnectionLost => "RoomError_LoginConnectionLost", 
				_ => "RoomError_LoginStateInvalid", 
			};
			string text = SingletonT<LocalizationMgr>.Instance.GetText(key);
			Action action = OnLoginCheckFailureConfirmed;
			GameUtility.ShowCommonConfirmPop(text, SingletonT<LocalizationMgr>.Instance.GetText("CanNotConnectTipsConfirmButton1"), SingletonT<LocalizationMgr>.Instance.GetText("CanNotConnectTipsConfirmButton2"), action, action);
		}
	}

	private async void OnLoginCheckFailureConfirmed()
	{
		SingletonT<UIManager>.Instance.CloseUI(EUIWindowType.CommonPopup);
		if (SceneHelper.CurSceneIsLogin())
		{
			await SingletonT<UIManager>.Instance.ShowUI(EUIWindowType.Login);
			GameRoot.Inst.LoadingUI.SafeSetActive(active: false);
		}
		else
		{
			GameRoot.Inst.LoadingUI.SafeSetActive(active: false);
			MonoSingletonT<SceneManager>.Instance.ChangeScene(1001);
		}
	}

	private async void OnSureCallBack()
	{
		SingletonT<UIManager>.Instance.CloseUI(EUIWindowType.CommonPopup);
		await SingletonT<UIManager>.Instance.ShowUI(EUIWindowType.Login);
		GameRoot.Inst.LoadingUI.SafeSetActive(active: false);
	}

	private void ApplySteamLobbyCode(ulong lobbyCode)
	{
		if (DebugUtil.IsLogEnabled)
		{
			DebugUtil.LogI($"[LoginManager.Client][ApplySteamLobbyCode] lobbyCode:{lobbyCode}");
		}
		if (lobbyCode != 0L && !MonoSingletonT<NetManager>.Instance.IsHost() && SteamManager.Initialized)
		{
			MonoSingletonT<SteamLobbyManager>.Instance.SetLobbyIdForInvite(new CSteamID(lobbyCode));
		}
	}

	private async UniTask VerifyUOSLoginAsync(NetworkConnectionToClient connection, ServerLoginState state, string claimedSteamId)
	{
		NetManager netManager = MonoSingletonT<NetManager>.Instance;
		using CancellationTokenSource cancellation = new CancellationTokenSource();
		state.VerificationCancellation = cancellation;
		try
		{
			string text = await netManager.VerifyUOSRoomPlayerAsync(claimedSteamId, cancellation.Token);
			if (CanCompleteUOSVerification(netManager, connection, state, cancellation))
			{
				state.KickIdentity = "steam:" + text;
				CompleteServerLoginResponse(connection, state, GetCurrentRoomAdmissionError(state.PlayerID, state.KickIdentity));
			}
		}
		catch (OperationCanceledException)
		{
		}
		catch (Exception)
		{
			if (CanCompleteUOSVerification(netManager, connection, state, cancellation))
			{
				Debug.LogWarning("[LoginManager] UOS 玩家准入检查失败。");
				CompleteServerLoginResponse(connection, state, ELoginErrorCode.AuthenticationFailed);
			}
		}
		finally
		{
			if (state.VerificationCancellation == cancellation)
			{
				state.VerificationCancellation = null;
			}
		}
	}

	private bool CanCompleteUOSVerification(NetManager netManager, NetworkConnectionToClient connection, ServerLoginState state, CancellationTokenSource cancellation)
	{
		if (!cancellation.IsCancellationRequested && state.IsVerifying && state.ErrorCode == ELoginErrorCode.None && (object)netManager == MonoSingletonT<NetManager>.Instance && GameRoot.Inst.NetworkType == ENetworkType.UOS && state.Room == MonoSingletonT<RoomManager>.Instance.CurrentRoom && mServerLoginStates.TryGetValue(connection, out var value) && value == state)
		{
			return netManager.CanProcessServerLogin(connection);
		}
		return false;
	}

	private static void CancelServerVerification(ServerLoginState state)
	{
		state.IsVerifying = false;
		CancellationTokenSource verificationCancellation = state.VerificationCancellation;
		state.VerificationCancellation = null;
		verificationCancellation?.Cancel();
	}

	public void RegisterServerMessageHandlers()
	{
		NetworkServer.RegisterHandler<Login_C2S>(OnLoginRequest, GameRoot.Inst.NetworkType != ENetworkType.Steam);
	}

	public void UnRegisterServerMessageHandlers()
	{
		NetworkServer.UnregisterHandler<Login_C2S>();
		ClearServerLoginStates();
	}

	private void OnLoginRequest(NetworkConnectionToClient connectionToClient, Login_C2S request)
	{
		if (connectionToClient == null || mServerLoginStates.ContainsKey(connectionToClient))
		{
			return;
		}
		if (!connectionToClient.isAuthenticated && GameRoot.Inst.NetworkType != ENetworkType.Steam)
		{
			connectionToClient.Disconnect();
		}
		else
		{
			if (!MonoSingletonT<NetManager>.Instance.CanProcessServerLogin(connectionToClient))
			{
				return;
			}
			Room currentRoom = MonoSingletonT<RoomManager>.Instance.CurrentRoom;
			bool flag = connectionToClient != NetworkServer.localConnection;
			bool flag2 = (GameRoot.Inst.NetworkType == ENetworkType.Steam) & flag;
			if (flag2)
			{
				connectionToClient.isAuthenticated = false;
			}
			bool num = (GameRoot.Inst.NetworkType == ENetworkType.UOS) & flag;
			string kickIdentity = (num ? null : request.PlayerID);
			bool flag3 = GameRoot.Inst.NetworkType != ENetworkType.Steam || !flag || TryGetSteamKickIdentity(connectionToClient, out kickIdentity);
			bool num2 = GameRoot.Inst.NetworkType != ENetworkType.Edgegap || MonoSingletonT<NetManager>.Instance.TryGetEdgegapIdentity(connectionToClient, out kickIdentity);
			ELoginErrorCode eLoginErrorCode = GetCurrentRoomAdmissionError(request.PlayerID, kickIdentity);
			if (!num2 || !flag3)
			{
				eLoginErrorCode = ELoginErrorCode.AuthenticationFailed;
			}
			if (eLoginErrorCode != ELoginErrorCode.Kicked && (request.VersionIndex <= 0 || request.VersionIndex != GameRoot.Inst.VersionIndex))
			{
				eLoginErrorCode = ELoginErrorCode.VersionMismatch;
			}
			if (eLoginErrorCode != ELoginErrorCode.Kicked && request.UIDProtocolVersion != 3149)
			{
				eLoginErrorCode = ELoginErrorCode.VersionMismatch;
			}
			if (num && request.RoomAuthVersion != 2)
			{
				eLoginErrorCode = ELoginErrorCode.VersionMismatch;
			}
			if (num && eLoginErrorCode == ELoginErrorCode.None && !SteamLobbyRoomClient.IsValidRoomPlayerId(request.ClaimedSteamId))
			{
				eLoginErrorCode = ELoginErrorCode.AuthenticationFailed;
			}
			if (flag2 && eLoginErrorCode == ELoginErrorCode.None)
			{
				if (request.RoomAuthVersion != 3)
				{
					eLoginErrorCode = ELoginErrorCode.VersionMismatch;
				}
				else if (!MonoSingletonT<SteamLobbyManager>.Instance.TryValidateInvite(request.SteamLobbyId, request.SteamInviteSecret, kickIdentity, Time.realtimeSinceStartupAsDouble))
				{
					eLoginErrorCode = ELoginErrorCode.SteamInviteInvalid;
				}
			}
			ServerLoginState serverLoginState = new ServerLoginState(request.PlayerID, currentRoom, eLoginErrorCode, kickIdentity)
			{
				SteamLobbyId = ((flag2 && eLoginErrorCode == ELoginErrorCode.None) ? request.SteamLobbyId : 0),
				SteamInviteSecret = ((flag2 && eLoginErrorCode == ELoginErrorCode.None) ? request.SteamInviteSecret : null)
			};
			mServerLoginStates.Add(connectionToClient, serverLoginState);
			if (num && eLoginErrorCode == ELoginErrorCode.None)
			{
				serverLoginState.IsVerifying = true;
				VerifyUOSLoginAsync(connectionToClient, serverLoginState, request.ClaimedSteamId).Forget();
			}
			else
			{
				CompleteServerLoginResponse(connectionToClient, serverLoginState, eLoginErrorCode);
			}
		}
	}

	private static bool TryGetSteamKickIdentity(NetworkConnectionToClient connection, out string kickIdentity)
	{
		kickIdentity = null;
		if (!(Transport.active is FizzySteamworks))
		{
			return false;
		}
		string address = connection.address;
		if (!ulong.TryParse(address, NumberStyles.None, CultureInfo.InvariantCulture, out var result) || address != result.ToString(CultureInfo.InvariantCulture) || !new CSteamID(result).IsValid())
		{
			return false;
		}
		kickIdentity = "steam:" + address;
		return true;
	}

	private void CompleteServerLoginResponse(NetworkConnectionToClient connectionToClient, ServerLoginState state, ELoginErrorCode errorCode)
	{
		state.ErrorCode = errorCode;
		state.IsVerifying = false;
		AbstractScene currentScene = MonoSingletonT<SceneManager>.Instance.CurrentScene;
		Login_S2C message = new Login_S2C
		{
			ErrorCode = errorCode,
			isTestScene = (currentScene != null && currentScene.SceneKind == ESceneKind.Test),
			HostBuildId = (SteamManager.Initialized ? SteamApps.GetAppBuildId() : 0),
			VersionID = GameRoot.Inst.VersionID,
			VersionIndex = GameRoot.Inst.VersionIndex,
			UIDProtocolVersion = 3149u,
			RoomAuthVersion = ((GameRoot.Inst.NetworkType == ENetworkType.UOS) ? 2u : ((GameRoot.Inst.NetworkType == ENetworkType.Steam) ? 3u : 0u))
		};
		if (DebugUtil.IsLogEnabled)
		{
			DebugUtil.LogI("Server Build ID:::" + message.HostBuildId);
		}
		if (GameRoot.Inst.NetworkType == ENetworkType.Steam && SteamManager.Initialized && MonoSingletonT<SteamLobbyManager>.Instance.LobbyID.IsValid())
		{
			message.LobbyCode = MonoSingletonT<SteamLobbyManager>.Instance.LobbyID.m_SteamID;
		}
		if (errorCode == ELoginErrorCode.None)
		{
			if (!MonoSingletonT<NetManager>.Instance.BeginServerRoomJoin(connectionToClient))
			{
				RejectPendingRoomJoin(connectionToClient);
				return;
			}
			if (GameRoot.Inst.NetworkType == ENetworkType.Steam)
			{
				connectionToClient.isAuthenticated = true;
			}
			state.Room.AddCacheConnection(connectionToClient);
		}
		else
		{
			MonoSingletonT<NetManager>.Instance.CompleteServerLogin(connectionToClient);
			MonoSingletonT<RoomManager>.Instance.ScheduleRoomKickDisconnect(connectionToClient);
		}
		connectionToClient.Send(message);
		if (GameRoot.Inst.NetworkType == ENetworkType.Steam && errorCode == ELoginErrorCode.None)
		{
			MonoSingletonT<SteamLobbyManager>.Instance.SendInviteToAuthenticatedClient(connectionToClient);
		}
		if (DebugUtil.IsLogEnabled)
		{
			DebugUtil.LogI($"[LoginManager][OnLoginRequest] errorCode:{errorCode}, response.LobbyCode:{message.LobbyCode}");
		}
	}

	private static ELoginErrorCode GetCurrentRoomAdmissionError(string playerID, string kickIdentity)
	{
		if (MonoSingletonT<RoomManager>.Instance.IsPlayerKicked(kickIdentity))
		{
			return ELoginErrorCode.Kicked;
		}
		if (string.IsNullOrWhiteSpace(playerID))
		{
			return ELoginErrorCode.NotInRoom;
		}
		if (MonoSingletonT<RoomManager>.Instance.CurrentRoom == null)
		{
			return ELoginErrorCode.RoomUnavailable;
		}
		if (MonoSingletonT<SceneManager>.Instance.IsLoadingRoomScene)
		{
			return ELoginErrorCode.HostLoading;
		}
		if (MonoSingletonT<SceneManager>.Instance.IsChangingScene)
		{
			return ELoginErrorCode.RoomUnavailable;
		}
		if (!SceneHelper.CurSceneIsRoom() || MonoSingletonT<ClassroomManager>.Instance.curState != EClassroomState.BeforeClass)
		{
			return ELoginErrorCode.NotInRoom;
		}
		if (!MonoSingletonT<RoomManager>.Instance.IsReadyForJoin)
		{
			return ELoginErrorCode.RoomUnavailable;
		}
		if (!MonoSingletonT<RoomManager>.Instance.RoomIsFull())
		{
			return ELoginErrorCode.None;
		}
		return ELoginErrorCode.RoomFull;
	}

	public bool TryAuthorizeRoomJoin(NetworkConnectionToClient connection, out string playerID)
	{
		playerID = null;
		if (connection == null)
		{
			return false;
		}
		if (!mServerLoginStates.TryGetValue(connection, out var value))
		{
			mServerLoginStates.Add(connection, new ServerLoginState(null, MonoSingletonT<RoomManager>.Instance.CurrentRoom, ELoginErrorCode.NotInRoom));
			connection.Disconnect();
			return false;
		}
		if (value.IsVerifying)
		{
			value.ErrorCode = ELoginErrorCode.AuthenticationFailed;
			CancelServerVerification(value);
		}
		ELoginErrorCode eLoginErrorCode = value.ErrorCode;
		if (eLoginErrorCode == ELoginErrorCode.None)
		{
			if (!MonoSingletonT<NetManager>.Instance.CanProcessServerRoomJoin(connection))
			{
				return false;
			}
			eLoginErrorCode = ((value.Room == MonoSingletonT<RoomManager>.Instance.CurrentRoom) ? GetCurrentRoomAdmissionError(value.PlayerID, value.KickIdentity) : ELoginErrorCode.RoomUnavailable);
			if (eLoginErrorCode == ELoginErrorCode.None && GameRoot.Inst.NetworkType == ENetworkType.Steam && connection != NetworkServer.localConnection && !MonoSingletonT<SteamLobbyManager>.Instance.IsCurrentInvite(value.SteamLobbyId, value.SteamInviteSecret))
			{
				eLoginErrorCode = ELoginErrorCode.SteamInviteInvalid;
			}
		}
		if (eLoginErrorCode != ELoginErrorCode.None)
		{
			if (GameRoot.Inst.NetworkType == ENetworkType.Steam)
			{
				connection.isAuthenticated = false;
			}
			MonoSingletonT<NetManager>.Instance.CompleteServerLogin(connection);
			value.ErrorCode = eLoginErrorCode;
			value.Room?.RemoveCacheConnection(connection);
			switch (eLoginErrorCode)
			{
			case ELoginErrorCode.Kicked:
				MonoSingletonT<RoomManager>.Instance.NotifyRoomKick(connection, isRejoin: true);
				break;
			case ELoginErrorCode.RoomFull:
			case ELoginErrorCode.NotInRoom:
			case ELoginErrorCode.HostLoading:
			case ELoginErrorCode.RoomUnavailable:
				if (MonoSingletonT<RoomManager>.Instance.ScheduleRoomKickDisconnect(connection))
				{
					connection.Send(new RoomJoinRejected_S2C
					{
						ErrorCode = eLoginErrorCode
					});
				}
				break;
			default:
				connection.Disconnect();
				break;
			}
			return false;
		}
		playerID = value.PlayerID;
		return true;
	}

	internal void RejectPendingRoomJoin(NetworkConnectionToClient connection)
	{
		if (connection != null && GameRoot.Inst.NetworkType == ENetworkType.Steam)
		{
			connection.isAuthenticated = false;
		}
		if (connection != null && mServerLoginStates.TryGetValue(connection, out var value))
		{
			value.ErrorCode = ELoginErrorCode.RoomUnavailable;
			CancelServerVerification(value);
			value.Room?.RemoveCacheConnection(connection);
		}
	}

	public string GetPlayerID(NetworkConnectionToClient connectionToClient)
	{
		if (connectionToClient == null || !mServerLoginStates.TryGetValue(connectionToClient, out var value) || value.IsVerifying || value.ErrorCode != ELoginErrorCode.None || value.Room != MonoSingletonT<RoomManager>.Instance.CurrentRoom)
		{
			return null;
		}
		return value.PlayerID;
	}

	public string GetKickIdentity(NetworkConnectionToClient connection)
	{
		if (GetPlayerID(connection) == null)
		{
			return null;
		}
		return mServerLoginStates[connection].KickIdentity;
	}

	public void ForgetPlayerID(NetworkConnectionToClient connection)
	{
		MonoSingletonT<NetManager>.Instance.CompleteServerLogin(connection);
		if (connection != null && mServerLoginStates.TryGetValue(connection, out var value))
		{
			mServerLoginStates.Remove(connection);
			CancelServerVerification(value);
			value.Room?.RemoveCacheConnection(connection);
		}
	}

	private void ClearServerLoginStates()
	{
		foreach (KeyValuePair<NetworkConnectionToClient, ServerLoginState> mServerLoginState in mServerLoginStates)
		{
			CancelServerVerification(mServerLoginState.Value);
			mServerLoginState.Value.Room?.RemoveCacheConnection(mServerLoginState.Key);
		}
		mServerLoginStates.Clear();
	}

	public void Clear()
	{
		ClearServerLoginStates();
		IsLogined = false;
		CancelClientRoomAuthentication();
		if (SteamManager.Initialized && MonoSingletonT<SteamLobbyManager>.Instance.LobbyID.IsValid())
		{
			MonoSingletonT<SteamLobbyManager>.Instance.LeaveLobby(MonoSingletonT<SteamLobbyManager>.Instance.LobbyID, resetState: true);
		}
	}
}
