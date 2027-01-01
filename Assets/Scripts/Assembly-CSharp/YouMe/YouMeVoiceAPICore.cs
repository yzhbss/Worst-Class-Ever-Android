using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using AOT;

namespace YouMe
{
	public class YouMeVoiceAPICore
	{
		protected int mEventOnceEventMaxCount = 10;

		internal static List<Action> mEventActions = new List<Action>();

		internal static YouMeEventCallbackActions mEventCallbackActions = new YouMeEventCallbackActions();

		protected bool _withInternalPermissionRequest = true;

		internal IntPtr mUnityYouMeEventBuffer = IntPtr.Zero;

		internal int mUnityYouMeEventBufferSize;

		[MonoPInvokeCallback(typeof(NativeUnityPcmCallbackDelegate))]
		internal static void UnityPcmCallBackFunc(IntPtr param)
		{
			UnityPcmCallbackData unityPcmCallbackData = (UnityPcmCallbackData)Marshal.PtrToStructure(param, typeof(UnityPcmCallbackData));
			YoumePcmCallbackData data = new YoumePcmCallbackData(unityPcmCallbackData.channelNum, unityPcmCallbackData.samplingRateHz, unityPcmCallbackData.bytesPerSample, unityPcmCallbackData.data, unityPcmCallbackData.dataSizeInByte, (YouMePcmCallBackFlag)unityPcmCallbackData.flag);
			lock (mEventActions)
			{
				mEventActions.Add(() =>
				{
					mEventCallbackActions.ExecutePcmCallback(data);
				});
			}
		}

		[MonoPInvokeCallback(typeof(NativeUnityAIAgentStatusCallbackDelegate))]
		internal static void UnityAIAgentStatusCallbackFunc(IntPtr aiRoom, IntPtr aiName, YouMeAIAgentStatus status, ulong roundMs, int code, IntPtr msg)
		{
			if (mEventCallbackActions.AIAgentStatusCallback == null)
			{
				return;
			}
			string t_channel = YouMeStringHelper.GetStringUtf8(aiRoom, useCache: true);
			string t_aiName = YouMeStringHelper.GetStringUtf8(aiName, useCache: true);
			string t_msg = YouMeStringHelper.GetStringUtf8(msg, useCache: false);
			lock (mEventActions)
			{
				mEventActions.Add(() =>
				{
					mEventCallbackActions.ExecuteAIAgentStatusNotify(t_channel, t_aiName, status, roundMs, code, t_msg);
				});
			}
		}

		[MonoPInvokeCallback(typeof(NativeUnityAIAgentResultCallbackDelegate))]
		internal static void UnityAIAgentResultCallbackFunc(IntPtr aiRoom, IntPtr aiName, YouMeAIAgentResultType type, ulong roundMs, bool isFinal, IntPtr result)
		{
			if (mEventCallbackActions.AIAgentResultCallback == null)
			{
				return;
			}
			string t_channel = YouMeStringHelper.GetStringUtf8(aiRoom, useCache: true);
			string t_aiName = YouMeStringHelper.GetStringUtf8(aiName, useCache: true);
			string t_result = YouMeStringHelper.GetStringUtf8(result, useCache: false);
			lock (mEventActions)
			{
				mEventActions.Add(() =>
				{
					mEventCallbackActions.ExecuteAIAgentResultNotify(t_channel, t_aiName, type, roundMs, isFinal, t_result);
				});
			}
		}

		[MonoPInvokeCallback(typeof(NativeUnityUploadLogProgressCallbackDelegate))]
		internal static void UnityUploadLogProgressCallbackFunc(int progress, YouMeErrorCode errcode, IntPtr message)
		{
			if (mEventCallbackActions.uploadLogProgressCallback == null)
			{
				return;
			}
			string t_msg = YouMeStringHelper.GetStringUtf8(message, useCache: true);
			lock (mEventActions)
			{
				mEventActions.Add(() =>
				{
					mEventCallbackActions.ExecuteUploadLogProgressNotify(progress, errcode, t_msg);
				});
			}
		}

		public void DoEventCallback()
		{
			IntPtr unityYouMeEventBuffer = GetUnityYouMeEventBuffer();
			int num = Marshal.SizeOf<UnityYouMeEvent_C>();
			int num2 = YouMeVoiceNative.youme_getEvents(unityYouMeEventBuffer, mEventOnceEventMaxCount);
			if (num2 > 0)
			{
				_ = new UnityYouMeEvent_C[num2];
				for (int i = 0; i < num2; i++)
				{
					UnityYouMeEvent_C eventData = Marshal.PtrToStructure<UnityYouMeEvent_C>(IntPtr.Add(unityYouMeEventBuffer, i * num));
					mEventCallbackActions.ExecuteYouMeEvent(eventData);
				}
			}
			lock (mEventActions)
			{
				mEventActions.ForEach((Action action) =>
				{
					action();
				});
				mEventActions.Clear();
			}
		}

		internal IntPtr GetUnityYouMeEventBuffer()
		{
			int num = Marshal.SizeOf<UnityYouMeEvent_C>() * mEventOnceEventMaxCount;
			if (num != mUnityYouMeEventBufferSize || mUnityYouMeEventBuffer == IntPtr.Zero)
			{
				FreeEventBuffer();
				mUnityYouMeEventBuffer = Marshal.AllocHGlobal(num);
				mUnityYouMeEventBufferSize = num;
			}
			return mUnityYouMeEventBuffer;
		}

		internal void FreeEventBuffer()
		{
			if (mUnityYouMeEventBuffer != IntPtr.Zero)
			{
				Marshal.FreeHGlobal(mUnityYouMeEventBuffer);
				mUnityYouMeEventBuffer = IntPtr.Zero;
			}
			mUnityYouMeEventBufferSize = 0;
		}

		protected YouMeVoiceAPICore()
		{
		}
	}
}
