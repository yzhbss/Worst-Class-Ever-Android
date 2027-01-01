using System;
using System.IO;
using Mirror.BouncyCastle.Tls;

internal sealed class EdgegapDtlsDatagrams : DatagramTransport, DatagramReceiver, DatagramSender, TlsCloseable
{
	internal const int DatagramLimit = 16384;

	private readonly int mDatagramLimit;

	private readonly bool mUnreliable;

	private volatile bool mClosed;

	internal EdgegapDtlsQueue Incoming { get; }

	internal EdgegapDtlsQueue Outgoing { get; }

	internal EdgegapDtlsDatagrams(bool unreliable = false, int datagramLimit = 16384)
	{
		mDatagramLimit = datagramLimit;
		mUnreliable = unreliable;
		Incoming = new EdgegapDtlsQueue(unreliable);
		Outgoing = new EdgegapDtlsQueue(unreliable);
	}

	public int GetReceiveLimit()
	{
		return mDatagramLimit;
	}

	public int GetSendLimit()
	{
		return mDatagramLimit;
	}

	internal static int DatagramMaximumAgeMs(byte[] data, int offset, int length)
	{
		if (data == null || offset < 0 || length < 13 || offset > data.Length - length)
		{
			return 250;
		}
		int num = offset + length;
		bool flag = false;
		while (offset < num)
		{
			if (num - offset < 13 || data[offset + 1] != 254 || (data[offset + 2] != 253 && data[offset + 2] != byte.MaxValue))
			{
				return 250;
			}
			byte b = data[offset];
			if (b < 20 || b > 23)
			{
				return 250;
			}
			int num2 = (data[offset + 11] << 8) | data[offset + 12];
			if (num2 == 0 || num2 > num - offset - 13)
			{
				return 250;
			}
			flag |= b != 23;
			offset += 13 + num2;
		}
		if (!flag)
		{
			return 250;
		}
		return 10000;
	}

	internal bool Input(byte[] data)
	{
		return Incoming.Put(data, mUnreliable ? DatagramMaximumAgeMs(data, 0, (data != null) ? data.Length : 0) : 0);
	}

	public int Receive(byte[] buffer, int offset, int length, int waitMillis)
	{
		if (mClosed)
		{
			throw new IOException("DTLS channel closed.");
		}
		byte[] array = Incoming.Take(Math.Max(waitMillis, 0));
		if (mClosed)
		{
			throw new IOException("DTLS channel closed.");
		}
		if (array == null)
		{
			return -1;
		}
		if (array.Length > length)
		{
			throw new IOException("DTLS record too large.");
		}
		Buffer.BlockCopy(array, 0, buffer, offset, array.Length);
		return array.Length;
	}

	public void Send(byte[] buffer, int offset, int length)
	{
		if (mClosed || length > mDatagramLimit)
		{
			throw new IOException("DTLS channel closed.");
		}
		byte[] array = new byte[length];
		Buffer.BlockCopy(buffer, offset, array, 0, length);
		if (!Outgoing.PutWait(array, mUnreliable ? DatagramMaximumAgeMs(array, 0, array.Length) : 0))
		{
			throw new IOException("DTLS queue full.");
		}
	}

	public void Close()
	{
		mClosed = true;
		Incoming.Close();
		Outgoing.Close();
	}
}
