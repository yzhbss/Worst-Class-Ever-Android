using System;
using System.Collections.Generic;
using Dissonance.Datastructures;
using Dissonance.Extensions;
using Dissonance.Networking;
using Mirror;
using UnityEngine;

namespace Dissonance.Integrations.MirrorIgnorance
{
	[HelpURL("https://placeholder-software.co.uk/dissonance/docs/Basics/Quick-Start-MirrorIgnorance/")]
	public class MirrorIgnoranceCommsNetwork : BaseCommsNetwork<MirrorIgnoranceServer, MirrorIgnoranceClient, MirrorConn, Unit, Unit>
	{
		internal const byte ReliableSequencedChannel = 0;

		internal const byte UnreliableChannel = 1;

		private readonly Dissonance.Datastructures.ConcurrentPool<byte[]> _loopbackBuffers = new Dissonance.Datastructures.ConcurrentPool<byte[]>(8, () => new byte[1024]);

		private readonly List<ArraySegment<byte>> _loopbackQueue = new List<ArraySegment<byte>>();

		private NetworkMode mLoggedVoiceMode;

		internal static bool IsEdgegapSession
		{
			get
			{
				if (GameRoot.Inst != null)
				{
					return GameRoot.Inst.NetworkType == ENetworkType.Edgegap;
				}
				return false;
			}
		}

		internal static bool IsVoiceSessionReady
		{
			get
			{
				if (GameRoot.Inst != null && GameRoot.Inst.NetworkType == ENetworkType.Steam)
				{
					if (!NetworkServer.active)
					{
						if (NetworkClient.isConnected)
						{
							return NetworkClient.ready;
						}
						return false;
					}
					return true;
				}
				if (IsEdgegapSession)
				{
					if (MonoSingletonT<NetManager>.IsSingletonActive())
					{
						return MonoSingletonT<NetManager>.Instance.EdgegapVoiceReady;
					}
					return false;
				}
				return true;
			}
		}

		internal static bool CanUseVoiceConnection(NetworkConnection connection)
		{
			if (!IsEdgegapSession)
			{
				return true;
			}
			if (!IsVoiceSessionReady || connection == null)
			{
				return false;
			}
			if (NetworkServer.active && connection == NetworkClient.connection)
			{
				connection = NetworkServer.localConnection;
			}
			return MonoSingletonT<NetManager>.Instance.CanUseEdgegapVoice(connection);
		}

		protected override MirrorIgnoranceServer CreateServer(Unit details)
		{
			return new MirrorIgnoranceServer(this);
		}

		protected override MirrorIgnoranceClient CreateClient(Unit details)
		{
			return new MirrorIgnoranceClient(this);
		}

		protected override void Update()
		{
			if (VoiceManager.UsesIndependentVoice || (GameRoot.Inst != null && GameRoot.Inst.NetworkType == ENetworkType.UOS) || !IsVoiceSessionReady)
			{
				if (base.Mode != NetworkMode.None || base.Server != null || base.Client != null)
				{
					base.OnDisable();
				}
				RecycleLoopbackPackets();
				LogVoiceNetworkMode();
				return;
			}
			if (base.IsInitialized)
			{
				bool active = NetworkServer.active;
				bool active2 = NetworkClient.active;
				if ((active | active2) && (!active2 || NetworkClient.connection != null))
				{
					if (base.Mode.IsServerEnabled() != active || base.Mode.IsClientEnabled() != active2)
					{
						if (active & active2)
						{
							RunAsHost(Unit.None, Unit.None);
						}
						else if (active)
						{
							RunAsDedicatedServer(Unit.None);
						}
						else if (active2)
						{
							RunAsClient(Unit.None);
						}
					}
				}
				else if (base.Mode != NetworkMode.None)
				{
					Stop();
					RecycleLoopbackPackets();
				}
				for (int i = 0; i < _loopbackQueue.Count; i++)
				{
					if (CanUseVoiceConnection(NetworkServer.localConnection))
					{
						base.Client?.NetworkReceivedPacket(_loopbackQueue[i]);
					}
					_loopbackBuffers.Put(_loopbackQueue[i].Array);
				}
				_loopbackQueue.Clear();
			}
			base.Update();
			LogVoiceNetworkMode();
		}

		protected override void OnDisable()
		{
			base.OnDisable();
			RecycleLoopbackPackets();
			LogVoiceNetworkMode();
		}

		private void LogVoiceNetworkMode()
		{
			NetworkMode mode = base.Mode;
			if (mLoggedVoiceMode != mode)
			{
				mLoggedVoiceMode = mode;
				if (mode == NetworkMode.None)
				{
					DebugUtil.LogI("[Voice][Dissonance] 语音网络已停止。");
				}
				else if (DebugUtil.IsLogEnabled)
				{
					DebugUtil.LogI($"[Voice][Dissonance] 语音网络已启动；模式：{mode}。");
				}
			}
		}

		private void RecycleLoopbackPackets()
		{
			for (int i = 0; i < _loopbackQueue.Count; i++)
			{
				byte[] array = _loopbackQueue[i].Array;
				if (array != null)
				{
					_loopbackBuffers.Put(array);
				}
			}
			_loopbackQueue.Clear();
		}

		protected override void Initialize()
		{
			NetworkServer.ReplaceHandler<DissonanceNetworkMessage>(NullMessageReceivedHandler);
			base.Initialize();
		}

		internal bool PreprocessPacketToClient(ArraySegment<byte> packet, MirrorConn destination)
		{
			if (!CanUseVoiceConnection(destination.Connection))
			{
				return true;
			}
			if (base.Server == null)
			{
				throw Log.CreatePossibleBugException("server packet preprocessing running, but this peer is not a server", "8f9dc0a0-1b48-4a7f-9bb6-f767b2542ab1");
			}
			if (base.Client == null)
			{
				return false;
			}
			if (NetworkClient.connection != destination.Connection && (!IsEdgegapSession || NetworkServer.localConnection != destination.Connection))
			{
				return false;
			}
			if (base.Client != null)
			{
				_loopbackQueue.Add(packet.CopyToSegment(_loopbackBuffers.Get()));
			}
			return true;
		}

		internal bool PreprocessPacketToServer(ArraySegment<byte> packet)
		{
			if (!IsVoiceSessionReady)
			{
				return true;
			}
			if (base.Client == null)
			{
				throw Log.CreatePossibleBugException("client packet processing running, but this peer is not a client", "dd75dce4-e85c-4bb3-96ec-3a3636cc4fbe");
			}
			if (base.Server == null)
			{
				return false;
			}
			NetworkConnection connection = (IsEdgegapSession ? ((NetworkConnection)NetworkServer.localConnection) : ((NetworkConnection)NetworkClient.connection));
			if (CanUseVoiceConnection(connection))
			{
				base.Server.NetworkReceivedPacket(new MirrorConn(connection), packet);
			}
			return true;
		}

		internal static void NullMessageReceivedHandler(DissonanceNetworkMessage msg)
		{
			if (Logs.GetLogLevel(LogCategory.Network) <= LogLevel.Trace)
			{
				Debug.Log("Discarding Dissonance network message");
			}
			msg.Dispose();
		}
	}
}
