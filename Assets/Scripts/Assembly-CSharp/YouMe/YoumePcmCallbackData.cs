using System;
using System.Runtime.InteropServices;

namespace YouMe
{
	public class YoumePcmCallbackData
	{
		public int channelNum;

		public int samplingRateHz;

		public int bytesPerSample;

		public byte[] data;

		public YouMePcmCallBackFlag flag;

		public YoumePcmCallbackData(int channelNum, int samplingRateHz, int bytesPerSample, IntPtr data, int dataSizeInByte, YouMePcmCallBackFlag flag)
		{
			this.channelNum = channelNum;
			this.samplingRateHz = samplingRateHz;
			this.bytesPerSample = bytesPerSample;
			this.data = new byte[dataSizeInByte];
			this.flag = flag;
			Marshal.Copy(data, this.data, 0, dataSizeInByte);
		}

		public YoumePcmCallbackData(int channelNum, int samplingRateHz, int bytesPerSample, byte[] data, YouMePcmCallBackFlag flag)
		{
			this.channelNum = channelNum;
			this.samplingRateHz = samplingRateHz;
			this.bytesPerSample = bytesPerSample;
			this.data = data;
			this.flag = flag;
		}
	}
}
