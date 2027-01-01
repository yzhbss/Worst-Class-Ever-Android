using System.Runtime.InteropServices;

namespace YouMe
{
	[StructLayout(LayoutKind.Explicit)]
	public struct UnityYouMeEventData_C
	{
		[FieldOffset(0)]
		public OnEventData_C eventData;

		[FieldOffset(0)]
		public OnRequestRestAPIData_C restData;

		[FieldOffset(0)]
		public OnDetectNetworkCompleteData_C networkCompleteData;

		[FieldOffset(0)]
		public OnAVStatisticNewData_C aVStatisticNewData;

		[FieldOffset(0)]
		public OnMemberChangeData_C memberChangeData;

		[FieldOffset(0)]
		public OnBroadCastCallbackData_C broadCastData;
	}
}
