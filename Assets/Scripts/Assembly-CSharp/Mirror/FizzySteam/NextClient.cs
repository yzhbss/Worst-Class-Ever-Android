using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Steamworks;
using UnityEngine;

namespace Mirror.FizzySteam
{
	public class NextClient : NextCommon, IClient
	{
		private TimeSpan ConnectionTimeout;

		private Callback<SteamNetConnectionStatusChangedCallback_t> c_onConnectionChange;

		private CancellationTokenSource cancelToken;

		private TaskCompletionSource<Task> connectedComplete;

		private CSteamID hostSteamID = CSteamID.Nil;

		private HSteamNetConnection HostConnection;

		private List<Action> BufferedData;

		private bool mDisconnected;

		public bool Connected { get; private set; }

		public bool Error { get; private set; }

		private event Action<byte[], int> OnReceivedData;

		private event Action OnConnected;

		private event Action OnDisconnected;

		private event Action<TransportError, string> mOnError;

		private NextClient(FizzySteamworks transport)
		{
			ConnectionTimeout = TimeSpan.FromSeconds(Math.Max(1, transport.Timeout));
			BufferedData = new List<Action>();
		}

		public static NextClient CreateClient(FizzySteamworks transport, string host)
		{
			NextClient c = new NextClient(transport);
			c.OnConnected += () =>
			{
				transport.OnClientConnected();
			};
			c.OnDisconnected += () =>
			{
				transport.HandleClientDisconnected(c);
			};
			c.mOnError += (TransportError error, string reason) =>
			{
				transport.OnClientError?.Invoke(error, reason);
			};
			c.OnReceivedData += (byte[] data, int ch) =>
			{
				transport.OnClientDataReceived(new ArraySegment<byte>(data), ch);
			};
			try
			{
				SteamNetworkingUtils.InitRelayNetworkAccess();
				c.Connect(host);
			}
			catch (FormatException)
			{
				Debug.LogError("Connection string was not in the right format. Did you enter a SteamId?");
				c.Error = true;
				c.OnConnectionFailed();
			}
			catch (Exception ex2)
			{
				Debug.LogError("Unexpected exception: " + ex2.Message);
				c.Error = true;
				c.OnConnectionFailed();
			}
			return c;
		}

		private async void Connect(string host)
		{
			cancelToken = new CancellationTokenSource();
			try
			{
				c_onConnectionChange = Callback<SteamNetConnectionStatusChangedCallback_t>.Create(OnConnectionStatusChanged);
				hostSteamID = new CSteamID(ulong.Parse(host));
				connectedComplete = new TaskCompletionSource<Task>();
				OnConnected += SetConnectedComplete;
				SteamNetworkingIdentity identityRemote = default;
				identityRemote.SetSteamID(hostSteamID);
				SteamNetworkingConfigValue_t[] array = new SteamNetworkingConfigValue_t[0];
				HostConnection = SteamNetworkingSockets.ConnectP2P(ref identityRemote, 0, array.Length, array);
				if (HostConnection.m_HSteamNetConnection == 0)
				{
					OnConnectionFailed();
					return;
				}
				Task connectedCompleteTask = connectedComplete.Task;
				Task timeOutTask = Task.Delay(ConnectionTimeout, cancelToken.Token);
				if (await Task.WhenAny(connectedCompleteTask, timeOutTask) != connectedCompleteTask && !cancelToken.IsCancellationRequested)
				{
					if (timeOutTask.IsCompleted)
					{
						Debug.LogError("Connection to " + host + " timed out.");
						mOnError?.Invoke(TransportError.Timeout, "Steam connection timed out.");
					}
					OnConnectionFailed();
				}
			}
			catch (FormatException)
			{
				Debug.LogError("Connection string was not in the right format. Did you enter a SteamId?");
				Error = true;
				OnConnectionFailed();
			}
			catch (Exception ex2)
			{
				Debug.LogError("Unexpected exception: " + ex2.Message);
				Error = true;
				OnConnectionFailed();
			}
			finally
			{
				OnConnected -= SetConnectedComplete;
				cancelToken.Cancel();
				cancelToken.Dispose();
				cancelToken = null;
			}
		}

		private void OnConnectionStatusChanged(SteamNetConnectionStatusChangedCallback_t param)
		{
			if (mDisconnected || param.m_hConn != HostConnection)
			{
				return;
			}
			if (param.m_info.m_eState == ESteamNetworkingConnectionState.k_ESteamNetworkingConnectionState_Connected)
			{
				if (Connected)
				{
					return;
				}
				Connected = true;
				OnConnected();
				Debug.Log("Connection established.");
				if (BufferedData.Count > 0)
				{
					Debug.Log($"{BufferedData.Count} received before connection was established. Processing now.");
					int num = 0;
					while (!mDisconnected && num < BufferedData.Count)
					{
						BufferedData[num]();
						num++;
					}
					BufferedData.Clear();
				}
			}
			else if (param.m_info.m_eState == ESteamNetworkingConnectionState.k_ESteamNetworkingConnectionState_ClosedByPeer || param.m_info.m_eState == ESteamNetworkingConnectionState.k_ESteamNetworkingConnectionState_ProblemDetectedLocally)
			{
				Debug.Log("Connection was closed by peer, " + param.m_info.m_szEndDebug);
				if (param.m_info.m_eEndReason == 4001 || param.m_info.m_eEndReason == 5003)
				{
					mOnError?.Invoke(TransportError.Timeout, "Steam connection timed out.");
				}
				Disconnect();
			}
			else
			{
				Debug.Log("Connection state changed: " + param.m_info.m_eState.ToString() + " - " + param.m_info.m_szEndDebug);
			}
		}

		public void Disconnect()
		{
			if (!mDisconnected)
			{
				mDisconnected = true;
				Error = true;
				Connected = false;
				OnConnected -= SetConnectedComplete;
				cancelToken?.Cancel();
				Dispose();
				if (HostConnection.m_HSteamNetConnection != 0)
				{
					Debug.Log("Sending Disconnect message");
					SteamNetworkingSockets.CloseConnection(HostConnection, 0, "Graceful disconnect", bEnableLinger: false);
					HostConnection.m_HSteamNetConnection = 0u;
				}
				BufferedData.Clear();
				OnDisconnected?.Invoke();
			}
		}

		protected void Dispose()
		{
			if (c_onConnectionChange != null)
			{
				c_onConnectionChange.Dispose();
				c_onConnectionChange = null;
			}
		}

		private void InternalDisconnect()
		{
			Disconnect();
		}

		public void ReceiveData()
		{
			if (mDisconnected || HostConnection.m_HSteamNetConnection == 0)
			{
				return;
			}
			IntPtr[] array = new IntPtr[256];
			int num;
			if ((num = SteamNetworkingSockets.ReceiveMessagesOnConnection(HostConnection, array, 256)) <= 0)
			{
				return;
			}
			for (int i = 0; i < num; i++)
			{
				var (data, ch) = ProcessMessage(array[i]);
				if (mDisconnected)
				{
					continue;
				}
				if (Connected)
				{
					OnReceivedData(data, ch);
					continue;
				}
				BufferedData.Add(() =>
				{
					OnReceivedData(data, ch);
				});
			}
		}

		public void Send(byte[] data, int channelId)
		{
			try
			{
				EResult eResult = SendSocket(HostConnection, data, channelId);
				switch (eResult)
				{
				case EResult.k_EResultNoConnection:
				case EResult.k_EResultInvalidParam:
					Debug.Log("Connection to server was lost.");
					InternalDisconnect();
					break;
				default:
					Debug.LogError("Could not send: " + eResult);
					break;
				case EResult.k_EResultOK:
					break;
				}
			}
			catch (Exception ex)
			{
				Debug.LogError("SteamNetworking exception during Send: " + ex.Message);
				InternalDisconnect();
			}
		}

		private void SetConnectedComplete()
		{
			connectedComplete.TrySetResult(connectedComplete.Task);
		}

		private void OnConnectionFailed()
		{
			Disconnect();
		}

		public void FlushData()
		{
			if (!mDisconnected && HostConnection.m_HSteamNetConnection != 0)
			{
				SteamNetworkingSockets.FlushMessagesOnConnection(HostConnection);
			}
		}
	}
}
