using System;
using System.Collections.Generic;
using Mirror;
using UnityEngine;

public sealed class EdgegapDtlsTransport : Transport
{
	private sealed class PeerSlot
	{
		internal EdgegapDtlsPeer Peer;

		internal EdgegapDtlsPeer UnreliablePeer;

		internal string Address;

		internal bool Notified;

		private const int mMaximumWaitingDatagrams = 8;

		private const int mMaximumWaitingBytes = 65536;

		private Queue<byte[]> mWaitingDatagrams;

		private Queue<byte[]> mWaitingUnreliableDatagrams;

		private int mWaitingBytes;

		private bool mBindingSent;

		private bool mBindingReceived;

		internal string BindingFailureCode { get; private set; }

		internal bool BindingSent => mBindingSent;

		internal bool BindingReceived => mBindingReceived;

		internal long WaitingSince { get; private set; }

		internal long HandshakeSince { get; private set; }

		internal long BindingSince { get; private set; } = -1L;

		internal long BindingCompletedAt { get; private set; } = -1L;

		internal bool IdentityMismatch
		{
			get
			{
				if (Peer != null && UnreliablePeer != null && Peer.Ready && UnreliablePeer.Ready)
				{
					return !string.Equals(Peer.PeerThumbprint, UnreliablePeer.PeerThumbprint, StringComparison.Ordinal);
				}
				return false;
			}
		}

		private bool ChannelsReady
		{
			get
			{
				if (Peer != null && UnreliablePeer != null && Peer.Ready && UnreliablePeer.Ready)
				{
					return !IdentityMismatch;
				}
				return false;
			}
		}

		internal bool Ready
		{
			get
			{
				if (ChannelsReady && mBindingSent)
				{
					return mBindingReceived;
				}
				return false;
			}
		}

		internal bool Ended
		{
			get
			{
				if (Peer == null || !Peer.Ended)
				{
					if (UnreliablePeer != null)
					{
						return UnreliablePeer.Ended;
					}
					return false;
				}
				return true;
			}
		}

		internal bool Failed
		{
			get
			{
				if (!IdentityMismatch && (Peer == null || !Peer.Failed))
				{
					if (UnreliablePeer != null)
					{
						return UnreliablePeer.Failed;
					}
					return false;
				}
				return true;
			}
		}

		internal bool ApplicationReceiveSuppressed { get; private set; }

		internal void BeginWaiting(long now)
		{
			WaitingSince = now;
			mWaitingDatagrams = new Queue<byte[]>(8);
			mWaitingUnreliableDatagrams = new Queue<byte[]>(8);
		}

		internal void Start(EdgegapDtlsIdentity identity, bool server, string expected, int unreliableLimit, long now)
		{
			try
			{
				HandshakeSince = now;
				Peer = new EdgegapDtlsPeer(identity, server, expected);
				UnreliablePeer = new EdgegapDtlsPeer(identity, server, expected, 1, unreliableLimit);
			}
			catch
			{
				Dispose();
				throw;
			}
		}

		internal EdgegapDtlsPeer Channel(int channel)
		{
			return channel switch
			{
				1 => UnreliablePeer, 
				0 => Peer, 
				_ => null, 
			};
		}

		internal bool ProgressBinding(long now)
		{
			if (!ChannelsReady)
			{
				return true;
			}
			if (BindingSince < 0)
			{
				BindingSince = now;
			}
			byte[] channelBinding = UnreliablePeer.ChannelBinding;
			if (channelBinding == null || channelBinding.Length != 32)
			{
				BindingFailureCode = "DTLS_BINDING_UNAVAILABLE";
				return false;
			}
			if (!mBindingSent)
			{
				byte[] array = new byte[36];
				array[0] = 69;
				array[1] = 71;
				array[2] = 48;
				array[3] = 50;
				Buffer.BlockCopy(channelBinding, 0, array, 4, channelBinding.Length);
				if (!Peer.Send(new ArraySegment<byte>(array), 0))
				{
					BindingFailureCode = "DTLS_BINDING_SEND_FAILED";
					return false;
				}
				mBindingSent = true;
			}
			if (!mBindingReceived)
			{
				byte[] array2 = Peer.TakeApplication();
				if (array2 == null)
				{
					return true;
				}
				if (array2.Length != 37 || array2[0] != 0 || array2[1] != 69 || array2[2] != 71 || array2[3] != 48 || array2[4] != 50)
				{
					BindingFailureCode = "DTLS_BINDING_PROTOCOL_INVALID";
					return false;
				}
				int num = 0;
				for (int i = 0; i < channelBinding.Length; i++)
				{
					num |= channelBinding[i] ^ array2[i + 5];
				}
				if (num != 0)
				{
					BindingFailureCode = "DTLS_CHANNEL_BINDING_MISMATCH";
					return false;
				}
				mBindingReceived = true;
				BindingCompletedAt = now;
			}
			return true;
		}

		internal string ConnectionTimeoutCode(long now, bool server)
		{
			if (Notified)
			{
				return null;
			}
			int num = (server ? 10000 : 40000);
			if (now - HandshakeSince >= num + 10000)
			{
				return "DTLS_CONNECTION_TIMEOUT";
			}
			if (Ready)
			{
				return null;
			}
			if (BindingSince >= 0)
			{
				if (now - BindingSince < 10000)
				{
					return null;
				}
				return "DTLS_BINDING_TIMEOUT";
			}
			if (now - HandshakeSince < num)
			{
				return null;
			}
			return "DTLS_HANDSHAKE_TIMEOUT";
		}

		internal bool BufferWaitingDatagram(ArraySegment<byte> data, int channel, int unreliableLimit)
		{
			if (data.Array == null || data.Count <= 0 || (channel != 0 && channel != 1) || data.Count > ((channel == 0) ? 16384 : unreliableLimit))
			{
				return false;
			}
			if (channel == 0 && (mWaitingDatagrams.Count >= 8 || data.Count > 65536 - mWaitingBytes))
			{
				return false;
			}
			byte[] array = new byte[data.Count];
			Buffer.BlockCopy(data.Array, data.Offset, array, 0, data.Count);
			if (channel == 0)
			{
				mWaitingDatagrams.Enqueue(array);
				mWaitingBytes += array.Length;
			}
			else
			{
				if (mWaitingUnreliableDatagrams.Count >= 8)
				{
					mWaitingUnreliableDatagrams.Dequeue();
				}
				mWaitingUnreliableDatagrams.Enqueue(array);
			}
			return true;
		}

		internal bool StartWaitingHandshake(EdgegapDtlsIdentity identity, int unreliableLimit, long now)
		{
			Start(identity, server: true, null, unreliableLimit, now);
			while (mWaitingDatagrams.Count > 0)
			{
				if (!Peer.Input(new ArraySegment<byte>(mWaitingDatagrams.Dequeue())))
				{
					ClearWaitingDatagrams();
					return false;
				}
			}
			while (mWaitingUnreliableDatagrams.Count > 0)
			{
				if (!UnreliablePeer.Input(new ArraySegment<byte>(mWaitingUnreliableDatagrams.Dequeue())))
				{
					ClearWaitingDatagrams();
					return false;
				}
			}
			ClearWaitingDatagrams();
			return true;
		}

		internal void ClearWaitingDatagrams()
		{
			mWaitingDatagrams?.Clear();
			mWaitingDatagrams = null;
			mWaitingUnreliableDatagrams?.Clear();
			mWaitingUnreliableDatagrams = null;
			mWaitingBytes = 0;
		}

		internal void SuppressApplicationReceive()
		{
			ApplicationReceiveSuppressed = true;
		}

		internal void Stop()
		{
			Peer?.Stop();
			UnreliablePeer?.Stop();
		}

		internal void Dispose()
		{
			Stop();
			Peer?.Dispose();
			UnreliablePeer?.Dispose();
			ClearWaitingDatagrams();
		}
	}

	private const int mMaximumPeers = 32;

	private const int mMaximumPendingHandshakes = 8;

	private const int mMaximumWaitingHandshakes = 24;

	private const int mHandshakeWaitTimeoutMs = 30000;

	private const int mServerHandshakeTimeoutMs = 10000;

	private const int mClientHandshakeTimeoutMs = 40000;

	private const int mBindingTimeoutMs = 10000;

	private const int mMinimumUnreliableApplicationSize = 1038;

	private Transport mInner;

	private Transport mWiredInner;

	private EdgegapDtlsIdentity mIdentity;

	private PeerSlot mClient;

	private bool mClientStarted;

	private bool mServerStarted;

	private string mExpectedServerKeyThumbprint;

	private readonly Dictionary<int, PeerSlot> mPeers = new Dictionary<int, PeerSlot>();

	private readonly List<KeyValuePair<int, PeerSlot>> mSnapshot = new List<KeyValuePair<int, PeerSlot>>();

	private readonly List<KeyValuePair<int, PeerSlot>> mWaiting = new List<KeyValuePair<int, PeerSlot>>(24);

	public Transport Inner
	{
		get
		{
			return mInner;
		}
		set
		{
			if (mClientStarted || mServerStarted)
			{
				throw new InvalidOperationException("Transport is active.");
			}
			if (value == this)
			{
				throw new ArgumentException("Invalid inner transport.");
			}
			Unwire();
			mInner = value;
		}
	}

	public string ExpectedServerKeyThumbprint
	{
		get
		{
			return mExpectedServerKeyThumbprint;
		}
		set
		{
			if (mClientStarted)
			{
				throw new InvalidOperationException("Client is active.");
			}
			mExpectedServerKeyThumbprint = value;
		}
	}

	public string LocalKeyThumbprint => mIdentity?.Thumbprint;

	public bool ClientAuthenticated
	{
		get
		{
			if (mClient != null)
			{
				return mClient.Ready;
			}
			return false;
		}
	}

	public override bool IsEncrypted => true;

	public override string EncryptionCipher => "DTLS1.2/ECDHE-ECDSA-AES128-GCM-SHA256";

	private long ConnectionNow()
	{
		return EdgegapDtlsQueue.NowMs;
	}

	private long WaitingNow()
	{
		return EdgegapDtlsQueue.NowMs;
	}

	public void ConfigureIdentity(byte[] privateKeyDer, byte[] publicKeyDer)
	{
		if (mClientStarted || mServerStarted)
		{
			throw new InvalidOperationException("Transport is active.");
		}
		mIdentity = new EdgegapDtlsIdentity(privateKeyDer, publicKeyDer);
	}

	public bool TryGetPeerKeyThumbprint(int connectionId, out string thumbprint)
	{
		thumbprint = ((mPeers.TryGetValue(connectionId, out var value) && value.Ready) ? value.Peer.PeerThumbprint : null);
		return thumbprint != null;
	}

	public void SuppressServerApplicationReceive(int connectionId)
	{
		if (mPeers.TryGetValue(connectionId, out var value))
		{
			value.SuppressApplicationReceive();
		}
	}

	private void EnsureConfigured(bool forClient)
	{
		if (mIdentity == null || mInner == null || !mInner.Available() || mInner.GetMaxPacketSize() < 16384 || GetMaxPacketSize(1) < 1038)
		{
			throw new InvalidOperationException("DTLS transport is not configured.");
		}
		if (forClient)
		{
			string expectedServerKeyThumbprint = ExpectedServerKeyThumbprint;
			if (expectedServerKeyThumbprint == null || expectedServerKeyThumbprint.Length != 43)
			{
				throw new InvalidOperationException("Missing trusted host identity.");
			}
			string text = expectedServerKeyThumbprint;
			foreach (char c in text)
			{
				if ((c < 'A' || c > 'Z') && (c < 'a' || c > 'z') && (c < '0' || c > '9') && c != '-' && c != '_')
				{
					throw new InvalidOperationException("Invalid trusted host identity.");
				}
			}
		}
		Wire();
	}

	private void Wire()
	{
		if (!(mWiredInner == mInner))
		{
			Unwire();
			mWiredInner = mInner;
			Transport transport = mInner;
			transport.OnClientConnected = (Action)Delegate.Combine(transport.OnClientConnected, new Action(ClientInnerConnected));
			Transport transport2 = mInner;
			transport2.OnClientDataReceived = (Action<ArraySegment<byte>, int>)Delegate.Combine(transport2.OnClientDataReceived, new Action<ArraySegment<byte>, int>(ClientInnerData));
			Transport transport3 = mInner;
			transport3.OnClientDisconnected = (Action)Delegate.Combine(transport3.OnClientDisconnected, new Action(ClientInnerDisconnected));
			Transport transport4 = mInner;
			transport4.OnClientError = (Action<TransportError, string>)Delegate.Combine(transport4.OnClientError, new Action<TransportError, string>(ClientInnerError));
			Transport transport5 = mInner;
			transport5.OnClientTransportException = (Action<Exception>)Delegate.Combine(transport5.OnClientTransportException, new Action<Exception>(ClientInnerException));
			Transport transport6 = mInner;
			transport6.OnServerConnected = (Action<int>)Delegate.Combine(transport6.OnServerConnected, new Action<int>(ServerInnerConnectedLegacy));
			Transport transport7 = mInner;
			transport7.OnServerConnectedWithAddress = (Action<int, string>)Delegate.Combine(transport7.OnServerConnectedWithAddress, new Action<int, string>(ServerInnerConnected));
			Transport transport8 = mInner;
			transport8.OnServerDataReceived = (Action<int, ArraySegment<byte>, int>)Delegate.Combine(transport8.OnServerDataReceived, new Action<int, ArraySegment<byte>, int>(ServerInnerData));
			Transport transport9 = mInner;
			transport9.OnServerDisconnected = (Action<int>)Delegate.Combine(transport9.OnServerDisconnected, new Action<int>(ServerInnerDisconnected));
			Transport transport10 = mInner;
			transport10.OnServerError = (Action<int, TransportError, string>)Delegate.Combine(transport10.OnServerError, new Action<int, TransportError, string>(ServerInnerError));
			Transport transport11 = mInner;
			transport11.OnServerTransportException = (Action<int, Exception>)Delegate.Combine(transport11.OnServerTransportException, new Action<int, Exception>(ServerInnerException));
		}
	}

	private void Unwire()
	{
		if (!(mWiredInner == null))
		{
			Transport transport = mWiredInner;
			transport.OnClientConnected = (Action)Delegate.Remove(transport.OnClientConnected, new Action(ClientInnerConnected));
			Transport transport2 = mWiredInner;
			transport2.OnClientDataReceived = (Action<ArraySegment<byte>, int>)Delegate.Remove(transport2.OnClientDataReceived, new Action<ArraySegment<byte>, int>(ClientInnerData));
			Transport transport3 = mWiredInner;
			transport3.OnClientDisconnected = (Action)Delegate.Remove(transport3.OnClientDisconnected, new Action(ClientInnerDisconnected));
			Transport transport4 = mWiredInner;
			transport4.OnClientError = (Action<TransportError, string>)Delegate.Remove(transport4.OnClientError, new Action<TransportError, string>(ClientInnerError));
			Transport transport5 = mWiredInner;
			transport5.OnClientTransportException = (Action<Exception>)Delegate.Remove(transport5.OnClientTransportException, new Action<Exception>(ClientInnerException));
			Transport transport6 = mWiredInner;
			transport6.OnServerConnected = (Action<int>)Delegate.Remove(transport6.OnServerConnected, new Action<int>(ServerInnerConnectedLegacy));
			Transport transport7 = mWiredInner;
			transport7.OnServerConnectedWithAddress = (Action<int, string>)Delegate.Remove(transport7.OnServerConnectedWithAddress, new Action<int, string>(ServerInnerConnected));
			Transport transport8 = mWiredInner;
			transport8.OnServerDataReceived = (Action<int, ArraySegment<byte>, int>)Delegate.Remove(transport8.OnServerDataReceived, new Action<int, ArraySegment<byte>, int>(ServerInnerData));
			Transport transport9 = mWiredInner;
			transport9.OnServerDisconnected = (Action<int>)Delegate.Remove(transport9.OnServerDisconnected, new Action<int>(ServerInnerDisconnected));
			Transport transport10 = mWiredInner;
			transport10.OnServerError = (Action<int, TransportError, string>)Delegate.Remove(transport10.OnServerError, new Action<int, TransportError, string>(ServerInnerError));
			Transport transport11 = mWiredInner;
			transport11.OnServerTransportException = (Action<int, Exception>)Delegate.Remove(transport11.OnServerTransportException, new Action<int, Exception>(ServerInnerException));
			mWiredInner = null;
		}
	}

	private void ClientInnerConnected()
	{
		if (mClientStarted && mClient == null)
		{
			mClient = new PeerSlot();
			mClient.Start(mIdentity, server: false, ExpectedServerKeyThumbprint, UnreliableDatagramLimit(), ConnectionNow());
		}
	}

	private void ClientInnerData(ArraySegment<byte> data, int channel)
	{
		EdgegapDtlsPeer edgegapDtlsPeer = mClient?.Channel(channel);
		if (edgegapDtlsPeer == null || !edgegapDtlsPeer.Input(data))
		{
			FailClient(TransportError.InvalidReceive, "DTLS_INPUT_REJECTED");
		}
	}

	private void ClientInnerDisconnected()
	{
		if (mClientStarted && mClient != null && !mClient.Notified)
		{
			Debug.LogError("[Edgegap][DTLS] 安全连接建立前收到远端断开通知，请同时检查房主日志。" + FailureMessage(mClient, "DTLS_REMOTE_DISCONNECT"));
		}
		CloseClient(closeInner: false);
	}

	private void ClientInnerError(TransportError error, string ignored)
	{
		FailClient(error, "DTLS_INNER_TRANSPORT_ERROR");
	}

	private void ClientInnerException(Exception ignored)
	{
		FailClient(TransportError.Unexpected, "DTLS_INNER_TRANSPORT_EXCEPTION");
	}

	private void ServerInnerConnectedLegacy(int id)
	{
		ServerInnerConnected(id, mInner.ServerGetClientAddress(id));
	}

	private void ServerInnerConnected(int id, string address)
	{
		if (!mServerStarted || mPeers.ContainsKey(id))
		{
			return;
		}
		if (mPeers.Count >= 32)
		{
			mInner.ServerDisconnect(id);
			return;
		}
		PeerSlot peerSlot = new PeerSlot
		{
			Address = address
		};
		if (mWaiting.Count == 0 && CountPendingHandshakes() < 8)
		{
			peerSlot.Start(mIdentity, server: true, null, UnreliableDatagramLimit(), ConnectionNow());
		}
		else
		{
			if (mWaiting.Count >= 24)
			{
				mInner.ServerDisconnect(id);
				return;
			}
			peerSlot.BeginWaiting(WaitingNow());
			mWaiting.Add(new KeyValuePair<int, PeerSlot>(id, peerSlot));
		}
		mPeers.Add(id, peerSlot);
	}

	private void ServerInnerData(int id, ArraySegment<byte> data, int channel)
	{
		if (!mPeers.TryGetValue(id, out var value))
		{
			return;
		}
		bool num;
		if (value.Peer == null)
		{
			num = value.BufferWaitingDatagram(data, channel, UnreliableDatagramLimit());
		}
		else
		{
			EdgegapDtlsPeer edgegapDtlsPeer = value.Channel(channel);
			if (edgegapDtlsPeer == null)
			{
				goto IL_003e;
			}
			num = edgegapDtlsPeer.Input(data);
		}
		if (num)
		{
			return;
		}
		goto IL_003e;
		IL_003e:
		FailServer(id, TransportError.InvalidReceive, "DTLS_INPUT_REJECTED");
	}

	private int CountPendingHandshakes()
	{
		int num = 0;
		foreach (PeerSlot value in mPeers.Values)
		{
			if (value.Peer != null && !value.Ready)
			{
				num++;
			}
		}
		return num;
	}

	private void StartWaitingHandshakes()
	{
		while (mServerStarted && mWaiting.Count > 0 && CountPendingHandshakes() < 8)
		{
			KeyValuePair<int, PeerSlot> keyValuePair = mWaiting[0];
			mWaiting.RemoveAt(0);
			if (IsCurrent(keyValuePair.Key, keyValuePair.Value))
			{
				if (WaitingNow() - keyValuePair.Value.WaitingSince >= 30000)
				{
					FailServer(keyValuePair.Key, TransportError.Timeout, "DTLS_WAITING_TIMEOUT");
				}
				else if (!keyValuePair.Value.StartWaitingHandshake(mIdentity, UnreliableDatagramLimit(), ConnectionNow()))
				{
					FailServer(keyValuePair.Key, TransportError.InvalidReceive, "DTLS_WAITING_INPUT_REJECTED");
				}
			}
		}
	}

	private void ServerInnerDisconnected(int id)
	{
		CloseServerPeer(id, closeInner: false);
	}

	private void ServerInnerError(int id, TransportError error, string ignored)
	{
		FailServer(id, error, "DTLS_INNER_TRANSPORT_ERROR");
	}

	private void ServerInnerException(int id, Exception ignored)
	{
		FailServer(id, TransportError.Unexpected, "DTLS_INNER_TRANSPORT_EXCEPTION");
	}

	private string FailureMessage(PeerSlot slot, string code)
	{
		if (slot == null)
		{
			return "Secure connection failed. code=" + code + "; state=not_started";
		}
		long num = ((slot.Peer == null) ? WaitingNow() : ConnectionNow());
		long num2 = ((slot.Peer == null) ? slot.WaitingSince : slot.HandshakeSince);
		long num3 = Math.Max(0L, num - num2);
		long num4 = ((slot.Peer == null) ? 0 : Math.Max(0L, ((slot.BindingSince >= 0) ? slot.BindingSince : num) - slot.HandshakeSince));
		long num5 = ((slot.BindingSince < 0) ? 0 : Math.Max(0L, ((slot.BindingCompletedAt >= 0) ? slot.BindingCompletedAt : num) - slot.BindingSince));
		string arg = (slot.Notified ? "connected" : ((slot.Peer == null) ? "waiting" : ((slot.BindingSince >= 0) ? "binding" : "handshake")));
		return $"Secure connection failed. code={code}; elapsedMs={num3}; phase={arg}; " + $"handshakeElapsedMs={num4}; bindingElapsedMs={num5}; notified={slot.Notified}; " + $"bindingSent={slot.BindingSent}; bindingReceived={slot.BindingReceived}; " + "R=[" + (slot.Peer?.DiagnosticSummary ?? "waiting") + "]; U=[" + (slot.UnreliablePeer?.DiagnosticSummary ?? "waiting") + "]";
	}

	private void FailClient(TransportError error, string code = "DTLS_TRANSPORT_FAILURE")
	{
		if (mClientStarted)
		{
			string text = FailureMessage(mClient, code);
			Debug.LogError("[Edgegap][DTLS] 客户端安全连接失败：" + text);
			OnClientError?.Invoke(error, text);
			CloseClient(closeInner: true);
		}
	}

	private void FailServer(int id, TransportError error, string code = "DTLS_TRANSPORT_FAILURE")
	{
		if (mPeers.TryGetValue(id, out var value))
		{
			string text = FailureMessage(value, code);
			Debug.LogError("[Edgegap][DTLS] 房主安全连接失败：" + text);
			OnServerError?.Invoke(id, error, text);
		}
		CloseServerPeer(id, closeInner: true);
	}

	private void CloseClient(bool closeInner)
	{
		if (mClientStarted || mClient != null)
		{
			mClientStarted = false;
			PeerSlot peerSlot = mClient;
			mClient = null;
			peerSlot?.Dispose();
			if (closeInner)
			{
				mInner?.ClientDisconnect();
			}
			OnClientDisconnected?.Invoke();
		}
	}

	private void CloseServerPeer(int id, bool closeInner)
	{
		bool num = mPeers.TryGetValue(id, out var value);
		if (num)
		{
			mPeers.Remove(id);
			mWaiting.Remove(new KeyValuePair<int, PeerSlot>(id, value));
			value.ClearWaitingDatagrams();
		}
		value?.Dispose();
		if (closeInner)
		{
			mInner?.ServerDisconnect(id);
		}
		if (num && value.Notified)
		{
			OnServerDisconnected?.Invoke(id);
		}
	}

	private void PumpClient()
	{
		PeerSlot peerSlot = mClient;
		if (peerSlot == null)
		{
			return;
		}
		if (peerSlot.Ended || peerSlot.IdentityMismatch)
		{
			FailClient(peerSlot.Failed ? TransportError.InvalidReceive : TransportError.ConnectionClosed, peerSlot.IdentityMismatch ? "DTLS_CHANNEL_IDENTITY_MISMATCH" : "DTLS_CHANNEL_ENDED");
			return;
		}
		for (int i = 0; i <= 1; i++)
		{
			if (mClient != peerSlot)
			{
				break;
			}
			EdgegapDtlsPeer edgegapDtlsPeer = peerSlot.Channel(i);
			for (int j = 0; j < 128; j++)
			{
				if (mClient != peerSlot)
				{
					break;
				}
				byte[] array = edgegapDtlsPeer.TakeDatagram();
				if (array == null)
				{
					break;
				}
				mInner.ClientSend(new ArraySegment<byte>(array), i);
			}
		}
		if (mClient != peerSlot)
		{
			return;
		}
		if (!peerSlot.ProgressBinding(ConnectionNow()))
		{
			FailClient(TransportError.InvalidReceive, peerSlot.BindingFailureCode ?? "DTLS_BINDING_FAILED");
			return;
		}
		string text = peerSlot.ConnectionTimeoutCode(ConnectionNow(), server: false);
		if (text != null)
		{
			FailClient(TransportError.Timeout, text);
			return;
		}
		if (peerSlot.Ready && !peerSlot.Notified)
		{
			peerSlot.Notified = true;
			OnClientConnected?.Invoke();
		}
		for (int k = 0; k <= 1; k++)
		{
			if (mClient != peerSlot)
			{
				break;
			}
			if (!peerSlot.Notified)
			{
				break;
			}
			EdgegapDtlsPeer edgegapDtlsPeer2 = peerSlot.Channel(k);
			for (int l = 0; l < 128; l++)
			{
				if (mClient != peerSlot)
				{
					break;
				}
				byte[] array2 = edgegapDtlsPeer2.TakeApplication();
				if (array2 == null)
				{
					break;
				}
				OnClientDataReceived?.Invoke(new ArraySegment<byte>(array2, 1, array2.Length - 1), k);
			}
		}
	}

	private void PumpServer()
	{
		mSnapshot.Clear();
		foreach (KeyValuePair<int, PeerSlot> mPeer in mPeers)
		{
			mSnapshot.Add(mPeer);
		}
		foreach (KeyValuePair<int, PeerSlot> item in mSnapshot)
		{
			int key = item.Key;
			PeerSlot value = item.Value;
			if (!IsCurrent(key, value))
			{
				continue;
			}
			if (value.Peer == null)
			{
				if (WaitingNow() - value.WaitingSince >= 30000)
				{
					FailServer(key, TransportError.Timeout, "DTLS_WAITING_TIMEOUT");
				}
				continue;
			}
			if (value.Ended || value.IdentityMismatch)
			{
				FailServer(key, value.Failed ? TransportError.InvalidReceive : TransportError.ConnectionClosed, value.IdentityMismatch ? "DTLS_CHANNEL_IDENTITY_MISMATCH" : "DTLS_CHANNEL_ENDED");
				continue;
			}
			for (int i = 0; i <= 1; i++)
			{
				if (!IsCurrent(key, value))
				{
					break;
				}
				EdgegapDtlsPeer edgegapDtlsPeer = value.Channel(i);
				for (int j = 0; j < 128; j++)
				{
					if (!IsCurrent(key, value))
					{
						break;
					}
					byte[] array = edgegapDtlsPeer.TakeDatagram();
					if (array == null)
					{
						break;
					}
					mInner.ServerSend(key, new ArraySegment<byte>(array), i);
				}
			}
			if (!IsCurrent(key, value))
			{
				continue;
			}
			if (!value.ProgressBinding(ConnectionNow()))
			{
				FailServer(key, TransportError.InvalidReceive, value.BindingFailureCode ?? "DTLS_BINDING_FAILED");
				continue;
			}
			string text = value.ConnectionTimeoutCode(ConnectionNow(), server: true);
			if (text != null)
			{
				FailServer(key, TransportError.Timeout, text);
				continue;
			}
			if (value.Ready && !value.Notified)
			{
				value.Notified = true;
				OnServerConnectedWithAddress?.Invoke(key, value.Address);
				if (OnServerConnectedWithAddress == null)
				{
					OnServerConnected?.Invoke(key);
				}
			}
			for (int k = 0; k <= 1; k++)
			{
				if (!IsCurrent(key, value))
				{
					break;
				}
				if (!value.Notified)
				{
					break;
				}
				EdgegapDtlsPeer edgegapDtlsPeer2 = value.Channel(k);
				for (int l = 0; l < 128; l++)
				{
					if (!IsCurrent(key, value))
					{
						break;
					}
					byte[] array2 = edgegapDtlsPeer2.TakeApplication();
					if (array2 == null)
					{
						break;
					}
					if (!value.ApplicationReceiveSuppressed)
					{
						OnServerDataReceived?.Invoke(key, new ArraySegment<byte>(array2, 1, array2.Length - 1), k);
					}
				}
			}
		}
		mSnapshot.Clear();
		StartWaitingHandshakes();
	}

	private bool IsCurrent(int id, PeerSlot slot)
	{
		if (mPeers.TryGetValue(id, out var value))
		{
			return value == slot;
		}
		return false;
	}

	public override bool Available()
	{
		if (mInner != null)
		{
			return mInner.Available();
		}
		return false;
	}

	public override bool ClientConnected()
	{
		return ClientAuthenticated;
	}

	public override void ClientConnect(string address)
	{
		if (mClientStarted)
		{
			throw new InvalidOperationException("Client is active.");
		}
		EnsureConfigured(forClient: true);
		mClientStarted = true;
		try
		{
			mInner.ClientConnect(address);
		}
		catch
		{
			FailClient(TransportError.Unexpected);
		}
	}

	public override void ClientConnect(Uri uri)
	{
		if (mClientStarted)
		{
			throw new InvalidOperationException("Client is active.");
		}
		EnsureConfigured(forClient: true);
		mClientStarted = true;
		try
		{
			mInner.ClientConnect(uri);
		}
		catch
		{
			FailClient(TransportError.Unexpected);
		}
	}

	public override void ClientSend(ArraySegment<byte> data, int channelId = 0)
	{
		if (mClient != null && mClient.Ready && mClient.Notified)
		{
			EdgegapDtlsPeer edgegapDtlsPeer = mClient.Channel(channelId);
			if (edgegapDtlsPeer != null && edgegapDtlsPeer.Send(data, channelId))
			{
				OnClientDataSent?.Invoke(data, channelId);
				return;
			}
		}
		FailClient(TransportError.InvalidSend, "DTLS_APPLICATION_SEND_REJECTED");
	}

	public override void ClientDisconnect()
	{
		CloseClient(closeInner: true);
	}

	public override Uri ServerUri()
	{
		return mInner.ServerUri();
	}

	public override bool ServerActive()
	{
		if (mServerStarted && mInner != null)
		{
			return mInner.ServerActive();
		}
		return false;
	}

	public override void ServerStart()
	{
		if (mServerStarted)
		{
			throw new InvalidOperationException("Server is active.");
		}
		EnsureConfigured(forClient: false);
		mServerStarted = true;
		try
		{
			mInner.ServerStart();
		}
		catch
		{
			ServerStop();
			throw new InvalidOperationException("Secure server could not start.");
		}
	}

	public override void ServerSend(int id, ArraySegment<byte> data, int channelId = 0)
	{
		if (!mPeers.TryGetValue(id, out var value))
		{
			return;
		}
		if (value.Ready && value.Notified)
		{
			EdgegapDtlsPeer edgegapDtlsPeer = value.Channel(channelId);
			if (edgegapDtlsPeer != null && edgegapDtlsPeer.Send(data, channelId))
			{
				OnServerDataSent?.Invoke(id, data, channelId);
				return;
			}
		}
		FailServer(id, TransportError.InvalidSend, "DTLS_APPLICATION_SEND_REJECTED");
	}

	public override void ServerDisconnect(int connectionId)
	{
		CloseServerPeer(connectionId, closeInner: true);
	}

	public override string ServerGetClientAddress(int connectionId)
	{
		return mInner.ServerGetClientAddress(connectionId);
	}

	public override void ServerStop()
	{
		mServerStarted = false;
		List<PeerSlot> list = new List<PeerSlot>(mPeers.Values);
		mPeers.Clear();
		mWaiting.Clear();
		foreach (PeerSlot item in list)
		{
			item.ClearWaitingDatagrams();
			item.Stop();
		}
		foreach (PeerSlot item2 in list)
		{
			item2.Dispose();
		}
		mInner?.ServerStop();
	}

	private int UnreliableDatagramLimit()
	{
		return Math.Min((mInner != null) ? mInner.GetMaxPacketSize(1) : 1181, 16384);
	}

	public override int GetMaxPacketSize(int channelId = 0)
	{
		return channelId switch
		{
			0 => 1048576, 
			1 => EdgegapDtlsPeer.UnreliableApplicationLimit(UnreliableDatagramLimit()), 
			_ => 0, 
		};
	}

	public override int GetBatchThreshold(int channelId = 0)
	{
		return Math.Min(1200, GetMaxPacketSize(channelId));
	}

	public override void ClientEarlyUpdate()
	{
		if (base.enabled)
		{
			mInner?.ClientEarlyUpdate();
			PumpClient();
		}
	}

	public override void ServerEarlyUpdate()
	{
		if (base.enabled)
		{
			mInner?.ServerEarlyUpdate();
			PumpServer();
		}
	}

	public override void ClientLateUpdate()
	{
		if (base.enabled)
		{
			PumpClient();
			mInner?.ClientLateUpdate();
		}
	}

	public override void ServerLateUpdate()
	{
		if (base.enabled)
		{
			PumpServer();
			mInner?.ServerLateUpdate();
		}
	}

	public override void Shutdown()
	{
		ClientDisconnect();
		ServerStop();
		mInner?.Shutdown();
		Unwire();
		mIdentity = null;
		ExpectedServerKeyThumbprint = null;
	}

	private void OnDestroy()
	{
		Shutdown();
	}
}
