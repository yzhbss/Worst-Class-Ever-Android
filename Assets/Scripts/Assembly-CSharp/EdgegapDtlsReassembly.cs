using System;
using System.IO;

internal sealed class EdgegapDtlsReassembly : IDisposable
{
	internal const int HeaderSize = 13;

	private uint mExpectedMessage = 1u;

	private byte[] mBuffer;

	private int mReceived;

	private long mStartedAt;

	internal static void WriteUInt(byte[] target, int offset, uint value)
	{
		for (int i = 0; i < 4; i++)
		{
			target[offset + i] = (byte)(value >> i * 8);
		}
	}

	private static uint ReadUInt(byte[] source, int offset)
	{
		return (uint)(source[offset] | (source[offset + 1] << 8) | (source[offset + 2] << 16) | (source[offset + 3] << 24));
	}

	internal byte[] Accept(byte[] fragment, int count, long now)
	{
		CheckTimeout(now);
		if (fragment == null || count < 13 || count > fragment.Length || count > 16000 || fragment[0] != 0)
		{
			throw new IOException("Invalid DTLS fragment.");
		}
		uint num = ReadUInt(fragment, 1);
		uint num2 = ReadUInt(fragment, 5);
		uint num3 = ReadUInt(fragment, 9);
		int num4 = count - 13;
		if (num == 0 || num != mExpectedMessage || num2 > 1048576 || num3 != mReceived || (num4 == 0 && num2 != 0) || (uint)((int)num3 + num4) > num2)
		{
			throw new IOException("Invalid DTLS fragment sequence.");
		}
		if (mBuffer == null)
		{
			mBuffer = new byte[num2 + 1];
			mBuffer[0] = fragment[0];
			mStartedAt = now;
		}
		if (mBuffer.Length != (int)(num2 + 1) || mBuffer[0] != fragment[0])
		{
			throw new IOException("Invalid DTLS fragment binding.");
		}
		Buffer.BlockCopy(fragment, 13, mBuffer, mReceived + 1, num4);
		mReceived += num4;
		if (mReceived != num2)
		{
			return null;
		}
		byte[] result = mBuffer;
		mBuffer = null;
		mReceived = 0;
		mExpectedMessage++;
		return result;
	}

	internal void CheckTimeout(long now)
	{
		if (mBuffer != null && now - mStartedAt >= 10000)
		{
			throw new IOException("DTLS reassembly expired.");
		}
	}

	public void Dispose()
	{
		mBuffer = null;
		mReceived = 0;
	}
}
