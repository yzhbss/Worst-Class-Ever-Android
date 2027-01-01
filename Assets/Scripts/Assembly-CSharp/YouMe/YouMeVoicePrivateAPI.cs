using System.Runtime.InteropServices;

namespace YouMe
{
	public class YouMeVoicePrivateAPI
	{
		private const string LibName = "youme_voice_engine";

		private static YouMeVoicePrivateAPI mInstance;

		[DllImport("youme_voice_engine")]
		private static extern int youme_setConfig(string sdkValidDomain, string QoSReportDomain, string APIDomain, string backupSDKValidIP);

		public static YouMeVoicePrivateAPI GetInstance()
		{
			if (mInstance == null)
			{
				mInstance = new YouMeVoicePrivateAPI();
			}
			return mInstance;
		}

		public YouMeErrorCode SetConfig(string sdkValidDomain, string QoSReportDomain, string APIDomain, string backupSDKValidIP)
		{
			return (YouMeErrorCode)youme_setConfig(sdkValidDomain, QoSReportDomain, APIDomain, backupSDKValidIP);
		}
	}
}
