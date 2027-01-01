using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using Mirror;
using Steamworks;

public class SteamFriendsManager : MonoSingletonT<SteamFriendsManager>
{
	private sealed class EdgegapFriendInviteRequest
	{
		internal CancellationToken SessionToken { get; set; }

		internal bool FromTelephone { get; set; }

		internal Func<bool> IsMenuCurrent { get; set; }
	}

	private Callback<GameRichPresenceJoinRequested_t> mSessionInviteCallback;

	private Callback<NewUrlLaunchParameters_t> mLaunchParametersCallback;

	private bool mSessionInvitePending;

	private EdgegapFriendInviteRequest mPendingEdgegapFriendInvite;

	protected override void OnInit()
	{
		base.OnInit();
		if (!SteamManager.Initialized)
		{
			DebugUtil.LogE("[OnInit] SteamManager 未初始化");
			return;
		}
		DebugUtil.LogI("[OnInit] SteamFriendsManager OnInit");
		mSessionInviteCallback?.Dispose();
		mSessionInviteCallback = Callback<GameRichPresenceJoinRequested_t>.Create(OnSessionInviteRequested);
		mLaunchParametersCallback?.Dispose();
		mLaunchParametersCallback = Callback<NewUrlLaunchParameters_t>.Create(OnNewUrlLaunchParameters);
		TryConsumeLaunchCommandInvite(includeProcessArguments: true).Forget();
	}

	public void InviteFriend()
	{
		if (GameRoot.Inst.NetworkType == ENetworkType.Edgegap)
		{
			InviteEdgegapFriendAsync().Forget();
		}
		else
		{
			InviteFriendAsync().Forget();
		}
	}

	private async UniTaskVoid InviteFriendAsync()
	{
		if (GameRoot.Inst.NetworkType == ENetworkType.UOS)
		{
			if (!SteamManager.Initialized || !MonoSingletonT<NetManager>.Instance.TryBuildUOSInvite(out var invitation))
			{
				ShowInviteFailPop();
			}
			else
			{
				SteamFriends.ActivateGameOverlayInviteDialogConnectString(invitation);
			}
			return;
		}
		if (GameRoot.Inst.NetworkType != ENetworkType.Steam)
		{
			ShowInviteFailPop();
			return;
		}
		NetManager manager = MonoSingletonT<NetManager>.Instance;
		CSteamID lobbyId = MonoSingletonT<SteamLobbyManager>.Instance.LobbyID;
		int joinVersion = manager.ClientJoinVersion;
		if (MonoSingletonT<SteamLobbyManager>.Instance.IsPrivateSteamRoom)
		{
			if (IsCurrentSteamInvite(lobbyId, manager, joinVersion))
			{
				string shareCode = MonoSingletonT<SteamLobbyManager>.Instance.GetShareCode();
				if (!SteamManager.Initialized || string.IsNullOrEmpty(shareCode))
				{
					ShowInviteFailPop();
				}
				else
				{
					SteamFriends.ActivateGameOverlayInviteDialogConnectString("+join_steam " + shareCode);
				}
			}
			return;
		}
		if (manager.IsHost())
		{
			if (MonoSingletonT<SteamLobbyManager>.Instance.LobbyState != SteamLobbyManager.ELobbyState.Created || !lobbyId.IsValid())
			{
				ShowInviteFailPop();
				return;
			}
		}
		else if (!lobbyId.IsValid())
		{
			ShowInviteFailPop();
			return;
		}
		bool flag = await MonoSingletonT<SteamLobbyManager>.Instance.EnsureLobbyReadyForInvite();
		if (IsCurrentSteamInvite(lobbyId, manager, joinVersion))
		{
			if (!flag)
			{
				ShowInviteFailPop();
			}
			else
			{
				await DelayActivateGameOverlayInviteDialog(lobbyId, manager, joinVersion);
			}
		}
	}

	internal async UniTask InviteEdgegapFriendAsync(Func<bool> isMenuCurrent = null)
	{
		NetManager manager = MonoSingletonT<NetManager>.Instance;
		CancellationToken token = manager.EdgegapShareSessionToken;
		EdgegapFriendInviteRequest request = mPendingEdgegapFriendInvite;
		bool num = request != null && request.SessionToken == token;
		if (!num)
		{
			request = (mPendingEdgegapFriendInvite = new EdgegapFriendInviteRequest
			{
				SessionToken = token
			});
		}
		if (isMenuCurrent == null)
		{
			request.FromTelephone = true;
		}
		else
		{
			request.IsMenuCurrent = isMenuCurrent;
		}
		if (num)
		{
			return;
		}
		bool couldShare = manager.CanShareEdgegapRoom;
		try
		{
			string code = null;
			Exception failure = null;
			try
			{
				code = await manager.GetEdgegapShareCodeAsync();
			}
			catch (OperationCanceledException)
			{
				return;
			}
			catch (Exception ex2)
			{
				failure = ex2;
			}
			await UniTask.Yield(PlayerLoopTiming.Update);
			if (this == null || mPendingEdgegapFriendInvite != request || manager == null || manager.EdgegapShareSessionToken != token || token.IsCancellationRequested || (couldShare && !manager.CanShareEdgegapRoom))
			{
				return;
			}
			if (!request.FromTelephone)
			{
				Func<bool> isMenuCurrent2 = request.IsMenuCurrent;
				if (isMenuCurrent2 == null || !isMenuCurrent2())
				{
					return;
				}
			}
			string invitation;
			if (string.IsNullOrEmpty(code))
			{
				ShowInviteFailPop(failure);
			}
			else if (manager.EdgegapJoinCode == code && EdgegapRoomInvite.TryEncode(code, out invitation))
			{
				SteamFriends.ActivateGameOverlayInviteDialogConnectString(invitation);
			}
		}
		finally
		{
			if (mPendingEdgegapFriendInvite == request)
			{
				mPendingEdgegapFriendInvite = null;
			}
		}
	}

	private void ShowInviteFailPop(Exception error = null)
	{
		GameUtility.ShowCommonConfirmPop(EdgegapPopupText.Format("InviteFriend_Fail_Tip", error), SingletonT<LocalizationMgr>.Instance.GetText("UI_CommonConfirmPop_p_confirm2"), SingletonT<LocalizationMgr>.Instance.GetText("UI_CommonConfirmPop_p_close"), null, null);
	}

	private bool IsCurrentSteamInvite(CSteamID lobbyId, NetManager manager, int joinVersion)
	{
		if (this != null && SteamManager.Initialized && GameRoot.Inst != null && GameRoot.Inst.NetworkType == ENetworkType.Steam && manager != null && MonoSingletonT<NetManager>.IsSingletonActive() && (object)manager == MonoSingletonT<NetManager>.Instance && manager.ClientJoinVersion == joinVersion && (manager.IsHost() ? NetworkServer.active : NetworkClient.isConnected) && MonoSingletonT<SteamLobbyManager>.IsSingletonActive())
		{
			return MonoSingletonT<SteamLobbyManager>.Instance.LobbyID == lobbyId;
		}
		return false;
	}

	private async UniTask DelayActivateGameOverlayInviteDialog(CSteamID lobbyId, NetManager manager, int joinVersion)
	{
		await UniTask.Delay(300);
		if (!IsCurrentSteamInvite(lobbyId, manager, joinVersion))
		{
			return;
		}
		if (MonoSingletonT<SteamLobbyManager>.Instance.IsPrivateSteamRoom)
		{
			string shareCode = MonoSingletonT<SteamLobbyManager>.Instance.GetShareCode();
			if (string.IsNullOrEmpty(shareCode))
			{
				ShowInviteFailPop();
				return;
			}
			SteamFriends.ActivateGameOverlayInviteDialogConnectString("+join_steam " + shareCode);
		}
		else
		{
			SteamFriends.ActivateGameOverlayInviteDialog(lobbyId);
		}
		if (DebugUtil.IsLogEnabled)
		{
			DebugUtil.LogI($"[DelayActivateGameOverlayInviteDialog] SteamLobbyID:{lobbyId.m_SteamID}");
		}
	}

	private async UniTask TryConsumeLaunchCommandInvite(bool includeProcessArguments = false)
	{
		int launchCommandLine = SteamApps.GetLaunchCommandLine(out var pszCommandLine, 4096);
		string invitation = null;
		if (launchCommandLine > 0 && launchCommandLine < 4095)
		{
			TryGetLaunchInvite(SplitLaunchCommandLine(pszCommandLine), out invitation);
		}
		if ((invitation == null) & includeProcessArguments)
		{
			TryGetLaunchInvite(Environment.GetCommandLineArgs(), out invitation);
		}
		if (invitation != null)
		{
			await JoinSessionInviteAsync(invitation);
		}
	}

	private void OnNewUrlLaunchParameters(NewUrlLaunchParameters_t request)
	{
		TryConsumeLaunchCommandInvite().Forget();
	}

	private static string[] SplitLaunchCommandLine(string commandLine)
	{
		if (string.IsNullOrWhiteSpace(commandLine))
		{
			return Array.Empty<string>();
		}
		List<string> list = new List<string>();
		bool flag = false;
		int num = 0;
		for (int i = 0; i <= commandLine.Length; i++)
		{
			if (i < commandLine.Length && commandLine[i] == '"')
			{
				flag = !flag;
			}
			if (i != commandLine.Length && (flag || !char.IsWhiteSpace(commandLine[i])))
			{
				continue;
			}
			if (i > num)
			{
				string text = commandLine.Substring(num, i - num);
				if (text.Length >= 2 && text[0] == '"' && text[text.Length - 1] == '"')
				{
					text = text.Substring(1, text.Length - 2);
				}
				list.Add(text);
			}
			num = i + 1;
		}
		if (!flag)
		{
			return list.ToArray();
		}
		return Array.Empty<string>();
	}

	private static bool TryGetLaunchInvite(string[] arguments, out string invitation)
	{
		invitation = null;
		for (int i = 0; i < arguments.Length; i++)
		{
			string text = arguments[i];
			if (string.IsNullOrEmpty(text))
			{
				continue;
			}
			string text2;
			if (text == "+edgegap_join" || text.StartsWith("+edgegap_join ", StringComparison.Ordinal))
			{
				text2 = "+edgegap_join";
			}
			else if (text == "+connect_uos" || text.StartsWith("+connect_uos ", StringComparison.Ordinal))
			{
				text2 = "+connect_uos";
			}
			else if (string.Equals(text, "+connect_lobby", StringComparison.OrdinalIgnoreCase) || text.StartsWith("+connect_lobby ", StringComparison.OrdinalIgnoreCase))
			{
				text2 = "+connect_lobby";
			}
			else
			{
				if (!(text == "+join_steam") && !text.StartsWith("+join_steam ", StringComparison.Ordinal))
				{
					continue;
				}
				text2 = "+join_steam";
			}
			if (text.Length > text2.Length)
			{
				invitation = text2 + text.Substring(text2.Length);
				return true;
			}
			if (i + 1 < arguments.Length)
			{
				invitation = text2 + " " + arguments[i + 1];
				return true;
			}
		}
		return false;
	}

	private void OnSessionInviteRequested(GameRichPresenceJoinRequested_t request)
	{
		JoinSessionInviteAsync(request.m_rgchConnect).Forget();
	}

	private async UniTask JoinSessionInviteAsync(string invitation)
	{
		if (!MonoSingletonT<NetManager>.IsSingletonActive() || !MonoSingletonT<NetManager>.Instance.IsClientJoinPending(MonoSingletonT<NetManager>.Instance.ClientJoinVersion))
		{
			ulong result;
			if (invitation != null && invitation.StartsWith("+edgegap_join ", StringComparison.Ordinal))
			{
				await JoinEdgegapInviteAsync(invitation);
			}
			else if (invitation != null && invitation.StartsWith("+connect_uos ", StringComparison.Ordinal))
			{
				await JoinUOSInviteAsync(invitation);
			}
			else if (invitation != null && invitation.StartsWith("+join_steam ", StringComparison.Ordinal))
			{
				await JoinSteamPrivateInviteAsync(invitation);
			}
			else if (invitation != null && invitation.StartsWith("+connect_lobby ", StringComparison.Ordinal) && ulong.TryParse(invitation.Substring("+connect_lobby ".Length), out result) && result != 0L)
			{
				await JoinLegacyLobbyInviteAsync(result);
			}
		}
	}

	private async UniTask JoinSteamPrivateInviteAsync(string invitation)
	{
		if (mSessionInvitePending || NetworkClient.active || NetworkServer.active)
		{
			return;
		}
		mSessionInvitePending = true;
		try
		{
			bool simplifiedChinese = NetManager.UsesSimplifiedChinese;
			if (await WaitForInviteLoginAsync())
			{
				string text = invitation.Substring("+join_steam".Length + 1);
				if (!SteamRoomInvite.TryParse(text, out var _, out var secret) || !SteamRoomInvite.IsValidSecret(secret))
				{
					MonoSingletonT<NetManager>.Instance.ShowLobbyErrorTip(SingletonT<LocalizationMgr>.Instance.GetText("RoomError_InvalidCode"));
					return;
				}
				GameRoot.Inst.GameMode = EGameMode.Invite;
				GameRoot.Inst.NetworkType = ENetworkType.Steam;
				await MonoSingletonT<NetManager>.Instance.StartClient(text, resolveUOSCredentials: false, simplifiedChinese);
			}
		}
		finally
		{
			mSessionInvitePending = false;
		}
	}

	private async UniTask JoinLegacyLobbyInviteAsync(ulong lobbyId)
	{
		if (mSessionInvitePending || NetworkClient.active || NetworkServer.active)
		{
			return;
		}
		mSessionInvitePending = true;
		try
		{
			bool simplifiedChinese = NetManager.UsesSimplifiedChinese;
			if (await WaitForInviteLoginAsync())
			{
				GameRoot.Inst.GameMode = EGameMode.Invite;
				MonoSingletonT<SteamLobbyManager>.Instance.JoinLobbyByCode(lobbyId.ToString(), simplifiedChinese);
			}
		}
		finally
		{
			mSessionInvitePending = false;
		}
	}

	private async UniTask JoinUOSInviteAsync(string invitation)
	{
		if (mSessionInvitePending || NetworkClient.active || NetworkServer.active)
		{
			return;
		}
		mSessionInvitePending = true;
		try
		{
			bool simplifiedChinese = NetManager.UsesSimplifiedChinese;
			if (await WaitForInviteLoginAsync())
			{
				if (!UOSRoomInvite.TryDecode(invitation, out var roomUuid, out var roomCode, out var joinCode))
				{
					MonoSingletonT<NetManager>.Instance.ShowLobbyErrorTip(SingletonT<LocalizationMgr>.Instance.GetText("RoomError_InvalidCode"));
					return;
				}
				GameRoot.Inst.GameMode = EGameMode.Invite;
				GameRoot.Inst.NetworkType = ENetworkType.UOS;
				await MonoSingletonT<NetManager>.Instance.StartUOSClientAsync(roomCode, joinCode, roomUuid, resolveCredentials: false, quickJoin: false, simplifiedChinese);
			}
		}
		finally
		{
			mSessionInvitePending = false;
		}
	}

	private async UniTask JoinEdgegapInviteAsync(string invitation)
	{
		if (mSessionInvitePending || NetworkClient.active || NetworkServer.active)
		{
			return;
		}
		mSessionInvitePending = true;
		try
		{
			bool simplifiedChinese = NetManager.UsesSimplifiedChinese;
			if (await WaitForInviteLoginAsync())
			{
				if (!EdgegapRoomInvite.TryDecode(invitation, out var shareCode))
				{
					MonoSingletonT<NetManager>.Instance.ShowLobbyErrorTip(SingletonT<LocalizationMgr>.Instance.GetText("RoomError_InvalidCode"));
					return;
				}
				if (!MonoSingletonT<NetManager>.Instance.IsEdgegapConfigured)
				{
					MonoSingletonT<NetManager>.Instance.ShowLobbyErrorTip(EdgegapRoomInvite.NotConfiguredMessage);
					return;
				}
				GameRoot.Inst.GameMode = EGameMode.Invite;
				GameRoot.Inst.NetworkType = ENetworkType.Edgegap;
				await MonoSingletonT<NetManager>.Instance.JoinEdgegapRoomAsync(shareCode, this.GetCancellationTokenOnDestroy(), simplifiedChinese);
			}
		}
		catch (OperationCanceledException)
		{
		}
		finally
		{
			mSessionInvitePending = false;
		}
	}

	private async UniTask<bool> WaitForInviteLoginAsync()
	{
		await UniTask.WaitUntil(() => NetworkClient.active || NetworkServer.active || (GameRoot.Inst != null && GameRoot.Inst.InitComplete && MonoSingletonT<SceneManager>.IsSingletonActive() && MonoSingletonT<SceneManager>.Instance.CurrentScene != null && !MonoSingletonT<SceneManager>.Instance.IsChangingScene), PlayerLoopTiming.Update, this.GetCancellationTokenOnDestroy());
		int result;
		if (!NetworkClient.active && !NetworkServer.active && !MonoSingletonT<NetManager>.Instance.IsHost())
		{
			AbstractScene currentScene = MonoSingletonT<SceneManager>.Instance.CurrentScene;
			if (currentScene != null && currentScene.SceneKind == ESceneKind.Login)
			{
				result = ((!MonoSingletonT<SceneManager>.Instance.IsChangingScene) ? 1 : 0);
				goto IL_00db;
			}
		}
		result = 0;
		goto IL_00db;
		IL_00db:
		return (byte)result != 0;
	}

	private void OnDestroy()
	{
		mSessionInviteCallback?.Dispose();
		mSessionInviteCallback = null;
		mLaunchParametersCallback?.Dispose();
		mLaunchParametersCallback = null;
	}
}
