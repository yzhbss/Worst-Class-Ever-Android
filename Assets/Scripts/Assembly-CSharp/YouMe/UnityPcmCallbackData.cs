using System;

namespace YouMe
{
	internal struct UnityPcmCallbackData
	{
		public int channelNum;

		public int samplingRateHz;

		public int bytesPerSample;

		public IntPtr data;

		public int dataSizeInByte;

		public int flag;
	}
}
