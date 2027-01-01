using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using Mirror;
using UnityEngine;
using WorstClassEver.Modding;

[NetMessageHandler(ENetMessageHandlerType.RoomSettings)]
public class RoomSettingsMessageHandler : INetMessageHandler
{
	private CancellationTokenSource mNetworkModNotice;

	private bool mNetworkModSnapshotReceived;

	public void RegisterClientMessageHandlers()
	{
		mNetworkModSnapshotReceived = false;
		NetworkClient.RegisterHandler<RoomSettings_S2C>(OnRoomSettingsResponse);
		NetworkClient.RegisterHandler<RoomRuleSettings_S2C>(OnRoomRuleSettingsResponse);
		NetworkClient.RegisterHandler<RoomKicked_S2C>(OnRoomKicked);
		if (GameRoot.Inst.NetworkType == ENetworkType.UOS)
		{
			NetworkClient.RegisterHandler<UOSInviteCredentials_S2C>(OnUOSInviteCredentials);
		}
	}

	public void UnRegisterClientMessageHandlers()
	{
		mNetworkModNotice?.Cancel();
		NetworkClient.UnregisterHandler<RoomSettings_S2C>();
		NetworkClient.UnregisterHandler<RoomRuleSettings_S2C>();
		NetworkClient.UnregisterHandler<RoomKicked_S2C>();
		NetworkClient.UnregisterHandler<UOSInviteCredentials_S2C>();
	}

	private void OnUOSInviteCredentials(UOSInviteCredentials_S2C response)
	{
		MonoSingletonT<NetManager>.Instance.ApplyUOSInviteCredentials(response);
	}

	private void OnRoomSettingsResponse(RoomSettings_S2C response)
	{
		MonoSingletonT<RoomManager>.Instance.ApplyRoomSettings(response);
	}

	private void OnRoomRuleSettingsResponse(RoomRuleSettings_S2C response)
	{
		if (!SingletonT<RoomRuleDataManager>.Instance.TryApplyRuleValues(response.IsCustomRules, response.RuleValues))
		{
			DebugUtil.LogE("[RoomSettings] 收到无效房间规则快照");
			return;
		}
		if (response.NotifyRulesChanged)
		{
			MonoSingletonT<GameNotifyManager>.Instance.ShowCommonNotify(SingletonT<LocalizationMgr>.Instance.GetText("RoomTips_RulesChanged"), null, 3f);
		}
		if (response.NetworkModManifest != null && !mNetworkModSnapshotReceived && !MonoSingletonT<NetManager>.Instance.IsHost())
		{
			mNetworkModSnapshotReceived = true;
			ShowNetworkModNoticeAsync(response.NetworkModManifest).Forget();
		}
	}

	private async UniTask ShowNetworkModNoticeAsync(string manifest)
	{
		SceneManager sceneManager = MonoSingletonT<SceneManager>.Instance;
		int sceneVersion = sceneManager.SceneChangeVersion;
		NetworkConnectionToServer connection = NetworkClient.connection;
		bool closed;
		using (CancellationTokenSource cancellation = new CancellationTokenSource())
		{
			mNetworkModNotice = cancellation;
			sceneManager.SceneChanging += cancellation.Cancel;
			UICommonPopupView popup = null;
			string content = null;
			bool leaveRoom = false;
			closed = false;
			try
			{
				await UniTask.WaitUntil(() => !IsCurrentRoom() || !sceneManager.IsLoadingRoomScene, PlayerLoopTiming.Update, cancellation.Token);
				if (!IsCurrentRoom() || sceneManager.IsChangingScene || !MonoSingletonT<RoomManager>.Instance.CreatePlayersComplete)
				{
					return;
				}
				string warning = NetworkModManifest.GetWarning(manifest);
				if (warning == null)
				{
					return;
				}
				UIManager ui = SingletonT<UIManager>.Instance;
				await UniTask.WaitUntil(() => !IsCurrentRoom() || !ui.IsUIOpenOrLoading(EUIWindowType.CommonPopup), PlayerLoopTiming.Update, cancellation.Token);
				if (!IsCurrentRoom())
				{
					return;
				}
				popup = (await ui.ShowUI(EUIWindowType.CommonPopup, null, cancellation.Token)) as UICommonPopupView;
				if (!(popup == null))
				{
					content = ModText.Get("NetworkRisk") + "\n\n" + warning;
					popup.Closed += OnClosed;
					popup.SetInfo(content, ModText.Get("NetworkUnderstood"), ModText.Get("NetworkLeave"), null, () =>
					{
						leaveRoom = true;
					}, cancelOnBack: false);
					popup.EnableScrollableContent();
					await UniTask.WaitUntil(() => closed || !IsCurrentRoom(), PlayerLoopTiming.Update, cancellation.Token);
					if (leaveRoom && IsCurrentRoom())
					{
						MonoSingletonT<RoomManager>.Instance.LeaveRoom();
					}
				}
			}
			catch (OperationCanceledException)
			{
			}
			catch (Exception exception)
			{
				Debug.LogException(exception);
			}
			finally
			{
				sceneManager.SceneChanging -= cancellation.Cancel;
				if (mNetworkModNotice == cancellation)
				{
					mNetworkModNotice = null;
				}
				if (popup != null)
				{
					popup.Closed -= OnClosed;
					if (!closed && popup.contentTxt.text == content)
					{
						popup.CloseWindow();
					}
				}
			}
		}
		bool IsCurrentRoom()
		{
			if (NetworkClient.isConnected && connection == NetworkClient.connection && sceneVersion == sceneManager.SceneChangeVersion)
			{
				return SceneHelper.CurSceneIsRoom();
			}
			return false;
		}
		void OnClosed()
		{
			closed = true;
		}
	}

	private void OnRoomKicked(RoomKicked_S2C message)
	{
		MonoSingletonT<NetManager>.Instance.ShowRoomKickTipAsync(message.IsRejoin).Forget();
	}

	public void RegisterServerMessageHandlers()
	{
	}

	public void UnRegisterServerMessageHandlers()
	{
	}
}
