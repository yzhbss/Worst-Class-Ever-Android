using System;
using System.Globalization;
using System.IO;
using System.Threading;
using Mirror.BouncyCastle.Tls;

internal sealed class EdgegapDtlsPeer : IDisposable
{
	private sealed class FailureSnapshot
	{
		internal string Code { get; }

		internal string Phase { get; }

		internal FailureSnapshot(string code, string phase)
		{
			Code = code;
			Phase = phase;
		}
	}

	internal const int MaxApplicationSize = 1048576;

	internal const int MaxRecordPlaintext = 16000;

	private const int mRecordOverheadBudget = 64;

	private readonly int mChannelId;

	private readonly int mDatagramLimit;

	private readonly EdgegapDtlsDatagrams mDatagrams;

	private readonly EdgegapDtlsQueue mSend;

	private readonly EdgegapDtlsQueue mReceive;

	private readonly Thread mWorker;

	private volatile bool mStopping;

	private volatile bool mReady;

	private volatile bool mEnded;

	private volatile bool mFailed;

	private volatile string mPhase = "handshake";

	private volatile bool mHandshakeCompleted;

	private FailureSnapshot mFailure;

	private long mReceivedDatagrams;

	private long mSentDatagrams;

	private string mPeerThumbprint;

	private uint mNextSendMessage = 1u;

	internal bool Ready
	{
		get
		{
			if (mReady && !mStopping)
			{
				return !mEnded;
			}
			return false;
		}
	}

	internal bool Ended => mEnded;

	internal bool Failed => mFailed;

	internal string PeerThumbprint
	{
		get
		{
			if (!Ready)
			{
				return null;
			}
			return mPeerThumbprint;
		}
	}

	internal int ApplicationLimit { get; }

	internal byte[] ChannelBinding { get; private set; }

	internal string FailureCode => Volatile.Read(ref mFailure)?.Code ?? "NONE";

	internal string Phase => Volatile.Read(ref mFailure)?.Phase ?? mPhase;

	internal string DiagnosticSummary
	{
		get
		{
			FailureSnapshot failureSnapshot = Volatile.Read(ref mFailure);
			return string.Format(CultureInfo.InvariantCulture, "channel={0}, phase={1}, code={2}, rx={3}, tx={4}, established={5}", (mChannelId == 0) ? "reliable" : "unreliable", failureSnapshot?.Phase ?? mPhase, failureSnapshot?.Code ?? "NONE", Interlocked.Read(ref mReceivedDatagrams), Interlocked.Read(ref mSentDatagrams), mHandshakeCompleted ? "true" : "false");
		}
	}

	internal static string ClassifyFailure(Exception error, string phase)
	{
		if (error is TlsTimeoutException)
		{
			if (!(phase == "handshake"))
			{
				return "DTLS_RECEIVE_TIMEOUT";
			}
			return "DTLS_HANDSHAKE_TIMEOUT";
		}
		if (error is TlsFatalAlert tlsFatalAlert)
		{
			return "DTLS_LOCAL_ALERT_" + tlsFatalAlert.AlertDescription.ToString(CultureInfo.InvariantCulture);
		}
		if (error is TlsFatalAlertReceived tlsFatalAlertReceived)
		{
			return "DTLS_REMOTE_ALERT_" + tlsFatalAlertReceived.AlertDescription.ToString(CultureInfo.InvariantCulture);
		}
		if (error != null && error.GetType() == typeof(IOException))
		{
			switch (error.Message)
			{
			case "DTLS queue expired.":
				return "DTLS_QUEUE_EXPIRED";
			case "DTLS queue full.":
				return "DTLS_QUEUE_FULL";
			case "DTLS channel closed.":
				return "DTLS_CHANNEL_CLOSED";
			case "DTLS record too large.":
				return "DTLS_RECORD_TOO_LARGE";
			case "DTLS handshake failed.":
				return "DTLS_HANDSHAKE_VALIDATION_FAILED";
			case "Invalid DTLS application datagram.":
				return "DTLS_INVALID_APPLICATION_DATAGRAM";
			case "DTLS message limit reached.":
				return "DTLS_MESSAGE_LIMIT";
			case "Invalid DTLS fragment.":
				return "DTLS_INVALID_FRAGMENT";
			case "Invalid DTLS fragment sequence.":
				return "DTLS_INVALID_FRAGMENT_SEQUENCE";
			case "Invalid DTLS fragment binding.":
				return "DTLS_INVALID_FRAGMENT_BINDING";
			case "DTLS reassembly expired.":
				return "DTLS_REASSEMBLY_EXPIRED";
			}
		}
		return "DTLS_INTERNAL_ERROR";
	}

	private void RecordFailure(Exception error, string phase)
	{
		FailureSnapshot value = new FailureSnapshot(ClassifyFailure(error, phase), phase);
		Interlocked.CompareExchange(ref mFailure, value, null);
		mFailed = true;
	}

	internal static int UnreliableApplicationLimit(int datagramLimit)
	{
		return Math.Max(0, datagramLimit - 64 - 1);
	}

	internal EdgegapDtlsPeer(EdgegapDtlsIdentity identity, bool server, string expectedServerThumbprint, int channelId = 0, int datagramLimit = 16384)
	{
		EdgegapDtlsPeer edgegapDtlsPeer = this;
		if (channelId < 0 || channelId > 1 || datagramLimit <= 65 || datagramLimit > 16384)
		{
			throw new ArgumentOutOfRangeException("datagramLimit");
		}
		mChannelId = channelId;
		mDatagramLimit = datagramLimit;
		bool flag = channelId == 1;
		ApplicationLimit = (flag ? UnreliableApplicationLimit(datagramLimit) : 1048576);
		mDatagrams = new EdgegapDtlsDatagrams(flag, datagramLimit);
		mSend = new EdgegapDtlsQueue(flag);
		mReceive = new EdgegapDtlsQueue(flag);
		mWorker = new Thread(() =>
		{
			edgegapDtlsPeer.Run(identity, server, expectedServerThumbprint);
		})
		{
			IsBackground = true,
			Name = (flag ? "Edgegap DTLS Unreliable" : "Edgegap DTLS Reliable")
		};
		mWorker.Start();
	}

	private void Run(EdgegapDtlsIdentity identity, bool server, string expected)
	{
		DtlsTransport dtlsTransport = null;
		EdgegapDtlsReassembly edgegapDtlsReassembly = ((mChannelId == 0) ? new EdgegapDtlsReassembly() : null);
		try
		{
			if (server)
			{
				EdgegapDtlsServer edgegapDtlsServer = new EdgegapDtlsServer(identity);
				dtlsTransport = new DtlsServerProtocol().Accept(edgegapDtlsServer, mDatagrams);
				mPeerThumbprint = edgegapDtlsServer.PeerThumbprint;
				ChannelBinding = edgegapDtlsServer.ChannelBinding;
			}
			else
			{
				EdgegapDtlsClient edgegapDtlsClient = new EdgegapDtlsClient(identity, expected);
				dtlsTransport = new DtlsClientProtocol().Connect(edgegapDtlsClient, mDatagrams);
				mPeerThumbprint = edgegapDtlsClient.PeerThumbprint;
				ChannelBinding = edgegapDtlsClient.ChannelBinding;
			}
			mHandshakeCompleted = true;
			mPhase = "limits";
			int num = ((mChannelId == 0) ? 16000 : (ApplicationLimit + 1));
			if (string.IsNullOrEmpty(mPeerThumbprint) || ChannelBinding == null || ChannelBinding.Length != 32 || dtlsTransport.GetSendLimit() < num)
			{
				throw new IOException("DTLS handshake failed.");
			}
			if (mStopping)
			{
				return;
			}
			mReady = true;
			byte[] array = new byte[dtlsTransport.GetReceiveLimit()];
			byte[] fragment = ((mChannelId == 0) ? new byte[16000] : null);
			while (!mStopping)
			{
				mPhase = "send";
				for (int i = 0; i < 32; i++)
				{
					byte[] array2 = mSend.Take();
					if (array2 == null)
					{
						break;
					}
					if (mChannelId == 0)
					{
						SendFragments(dtlsTransport, array2, fragment);
					}
					else
					{
						dtlsTransport.Send(array2, 0, array2.Length);
					}
				}
				mPhase = "reassembly";
				edgegapDtlsReassembly?.CheckTimeout(EdgegapDtlsQueue.NowMs);
				mPhase = "receive";
				int num2 = dtlsTransport.Receive(array, 0, array.Length, 5);
				if (num2 < 0)
				{
					continue;
				}
				byte[] array3;
				if (mChannelId == 0)
				{
					mPhase = "reassembly";
					array3 = edgegapDtlsReassembly.Accept(array, num2, EdgegapDtlsQueue.NowMs);
				}
				else
				{
					if (num2 < 1 || num2 > ApplicationLimit + 1 || array[0] != mChannelId)
					{
						throw new IOException("Invalid DTLS application datagram.");
					}
					array3 = new byte[num2];
					Buffer.BlockCopy(array, 0, array3, 0, num2);
				}
				mPhase = "deliver";
				if (array3 != null && !mReceive.Put(array3))
				{
					throw new IOException("DTLS queue full.");
				}
			}
		}
		catch (Exception error)
		{
			if (!mStopping)
			{
				RecordFailure(error, mPhase);
			}
		}
		finally
		{
			mReady = false;
			try
			{
				dtlsTransport?.Close();
			}
			catch
			{
			}
			mDatagrams.Close();
			mSend.Close();
			mReceive.Close();
			edgegapDtlsReassembly?.Dispose();
			mPhase = "closed";
			mEnded = true;
		}
	}

	private void SendFragments(DtlsTransport channel, byte[] packet, byte[] fragment)
	{
		int num = packet.Length - 1;
		int num2 = 0;
		uint num3 = mNextSendMessage++;
		if (num3 == 0)
		{
			throw new IOException("DTLS message limit reached.");
		}
		do
		{
			int num4 = Math.Min(num - num2, 15987);
			fragment[0] = packet[0];
			EdgegapDtlsReassembly.WriteUInt(fragment, 1, num3);
			EdgegapDtlsReassembly.WriteUInt(fragment, 5, (uint)num);
			EdgegapDtlsReassembly.WriteUInt(fragment, 9, (uint)num2);
			Buffer.BlockCopy(packet, num2 + 1, fragment, 13, num4);
			channel.Send(fragment, 0, 13 + num4);
			num2 += num4;
		}
		while (num2 < num && !mStopping);
	}

	internal bool Input(ArraySegment<byte> packet)
	{
		if (mStopping || packet.Array == null || packet.Count == 0 || packet.Count > mDatagramLimit)
		{
			return false;
		}
		byte[] array = new byte[packet.Count];
		Buffer.BlockCopy(packet.Array, packet.Offset, array, 0, packet.Count);
		bool num = mDatagrams.Input(array);
		if (num)
		{
			Interlocked.Increment(ref mReceivedDatagrams);
		}
		return num;
	}

	internal bool Send(ArraySegment<byte> packet, int channel)
	{
		if (!Ready || packet.Array == null || packet.Count > ApplicationLimit || channel != mChannelId)
		{
			return false;
		}
		byte[] array = new byte[packet.Count + 1];
		array[0] = (byte)channel;
		Buffer.BlockCopy(packet.Array, packet.Offset, array, 1, packet.Count);
		return mSend.Put(array);
	}

	internal byte[] TakeDatagram()
	{
		byte[] array = TakeOnMainThread(mDatagrams.Outgoing, "send");
		if (array != null)
		{
			Interlocked.Increment(ref mSentDatagrams);
		}
		return array;
	}

	internal byte[] TakeApplication()
	{
		return TakeOnMainThread(mReceive, "deliver");
	}

	private byte[] TakeOnMainThread(EdgegapDtlsQueue queue, string phase)
	{
		try
		{
			return queue.Take();
		}
		catch (Exception error)
		{
			if (!mStopping)
			{
				RecordFailure(error, phase);
			}
			Stop();
			return null;
		}
	}

	internal void Stop()
	{
		mStopping = true;
		mDatagrams.Close();
		mSend.Close();
		mReceive.Close();
	}

	public void Dispose()
	{
		Stop();
		if (Thread.CurrentThread != mWorker)
		{
			mWorker.Join();
		}
	}
}
