using System;
using System.Collections.Generic;
using UnityEngine;

namespace YouMe
{
	internal class YouMeEventCallbackActions
	{
		public string callbackObjName;

		public UnityPcmDataCallbackDelegate pcmCallback;

		public UnityAIAgentStatusCallbackDelegate AIAgentStatusCallback;

		public UnityAIAgentResultCallbackDelegate AIAgentResultCallback;

		public UnityOnEventCallbackDelegate onEventCallback;

		public UnityOnRequestRestAPICallbackDelegate onRequestRestAPICallback;

		public UnityOnDetectNetworkCompleteCallbackDelegate onDetectNetWorkCompleteCallback;

		public UnityOnAVStatisticNewCallbackDelegate onAVStatisticNewCallback;

		public UnityOnMemberChangeCallbackDelegate onMemberChangeCallback;

		public UnityOnBroadCastCallbackDelegate onBroadcastCallback;

		public UnityUploadLogProgressCallbackDelegate uploadLogProgressCallback;

		internal readonly Dictionary<YouMeEvent, UnityOnEventCallbackDelegate> sEventListeners = new Dictionary<YouMeEvent, UnityOnEventCallbackDelegate>();

		internal readonly Dictionary<int, UnityOnRequestRestAPICallbackDelegate> mRestApiCallbacks = new Dictionary<int, UnityOnRequestRestAPICallbackDelegate>();

		public void ExecutePcmCallback(YoumePcmCallbackData data)
		{
			if (pcmCallback != null)
			{
				pcmCallback(data);
			}
		}

		public void ExecuteAIAgentStatusNotify(string aiRoom, string aiName, YouMeAIAgentStatus status, ulong roundMs, int code, string msg)
		{
			if (AIAgentStatusCallback != null)
			{
				AIAgentStatusCallback(aiRoom, aiName, status, roundMs, code, msg);
			}
		}

		public void ExecuteAIAgentResultNotify(string aiRoom, string aiName, YouMeAIAgentResultType type, ulong roundMs, bool isFinal, string result)
		{
			if (AIAgentResultCallback != null)
			{
				AIAgentResultCallback(aiRoom, aiName, type, roundMs, isFinal, result);
			}
		}

		public void ExecuteUploadLogProgressNotify(int progress, YouMeErrorCode err, string msg)
		{
			if (uploadLogProgressCallback != null)
			{
				uploadLogProgressCallback(progress, err, msg);
			}
		}

		public void ExecuteEventCallback(OnEventData_C eventData)
		{
			YouMeEvent evt = (YouMeEvent)eventData.evt;
			if (evt == YouMeEvent.YOUME_EVENT_INIT_OK || evt == YouMeEvent.YOUME_EVENT_JOIN_OK)
			{
				YouMeStringHelper.ResetCache();
			}
			string stringUtf = YouMeStringHelper.GetStringUtf8(eventData.channel, useCache: true);
			string stringUtf2 = YouMeStringHelper.GetStringUtf8(eventData.param, useCache: false);
			if (onEventCallback == null)
			{
				if (callbackObjName != null)
				{
					GameObject gameObject = GameObject.Find(callbackObjName);
					if (gameObject != null)
					{
						string value = $"{eventData.evt},{eventData.err},{stringUtf},{stringUtf2}";
						gameObject.SendMessage("OnEvent", value);
					}
				}
			}
			else
			{
				onEventCallback((YouMeEvent)eventData.evt, (YouMeErrorCode)eventData.err, stringUtf, stringUtf2);
			}
			TriggerEventListener((YouMeEvent)eventData.evt, eventData.err, stringUtf, stringUtf2);
		}

		public void AddEventListener(YouMeEvent eventType, UnityOnEventCallbackDelegate handler)
		{
			if (handler == null)
			{
				return;
			}
			if (sEventListeners.TryGetValue(eventType, out var value) && value != null)
			{
				Delegate[] invocationList = value.GetInvocationList();
				for (int i = 0; i < invocationList.Length; i++)
				{
					if ((UnityOnEventCallbackDelegate)invocationList[i] == handler)
					{
						return;
					}
				}
				sEventListeners[eventType] = (UnityOnEventCallbackDelegate)Delegate.Combine(value, handler);
			}
			else
			{
				sEventListeners[eventType] = handler;
			}
		}

		public void RemoveEventListener(YouMeEvent eventType, UnityOnEventCallbackDelegate handler)
		{
			if (handler != null && sEventListeners.TryGetValue(eventType, out var value))
			{
				value = (UnityOnEventCallbackDelegate)Delegate.Remove(value, handler);
				if (value == null)
				{
					sEventListeners.Remove(eventType);
				}
				else
				{
					sEventListeners[eventType] = value;
				}
			}
		}

		public void SetRequestRestApiCallback(int requestID, UnityOnRequestRestAPICallbackDelegate callback)
		{
			mRestApiCallbacks[requestID] = callback;
		}

		public void ClearRequestRestApiCallbacks()
		{
			mRestApiCallbacks.Clear();
		}

		private void TriggerEventListener(YouMeEvent eventType, int errorCode, string channelID, string param)
		{
			if (!sEventListeners.TryGetValue(eventType, out var value) || value == null)
			{
				return;
			}
			try
			{
				value(eventType, (YouMeErrorCode)errorCode, channelID, param);
			}
			catch (Exception ex)
			{
				Debug.LogError("eventListener exception:" + ex);
			}
		}

		public void ExecuteRequestRestAPICallback(OnRequestRestAPIData_C eventData)
		{
			string stringUtf = YouMeStringHelper.GetStringUtf8(eventData.query, useCache: false);
			string stringUtf2 = YouMeStringHelper.GetStringUtf8(eventData.result, useCache: false);
			if (mRestApiCallbacks.TryGetValue(eventData.requestId, out var value))
			{
				mRestApiCallbacks.Remove(eventData.requestId);
				try
				{
					value(eventData.requestId, (YouMeErrorCode)eventData.err, stringUtf, stringUtf2);
					return;
				}
				catch (Exception ex)
				{
					Debug.LogError("RestApiCallback handler exception:" + ex);
					return;
				}
			}
			if (onRequestRestAPICallback == null)
			{
				if (callbackObjName != null)
				{
					GameObject gameObject = GameObject.Find(callbackObjName);
					if (gameObject != null)
					{
						string value2 = new JsonData
						{
							["type"] = 1,
							["requestid"] = eventData.requestId,
							["error"] = eventData.err,
							["query"] = stringUtf,
							["result"] = stringUtf2
						}.ToJson();
						gameObject.SendMessage("OnRequestRestApi", value2);
					}
				}
			}
			else
			{
				onRequestRestAPICallback(eventData.requestId, (YouMeErrorCode)eventData.err, stringUtf, stringUtf2);
			}
		}

		public void ExecuteDetectNetWorkCompleteCallback(OnDetectNetworkCompleteData_C eventData)
		{
			if (onDetectNetWorkCompleteCallback == null)
			{
				if (callbackObjName != null)
				{
					GameObject gameObject = GameObject.Find(callbackObjName);
					if (gameObject != null)
					{
						string stringUtf = YouMeStringHelper.GetStringUtf8(eventData.result, useCache: false);
						string value = new JsonData
						{
							["type"] = 4,
							["bNetworkOK"] = eventData.networkOk,
							["result"] = stringUtf
						}.ToJson();
						gameObject.SendMessage("onDetectNetWorkComplete", value);
					}
				}
			}
			else
			{
				string stringUtf2 = YouMeStringHelper.GetStringUtf8(eventData.result, useCache: false);
				onDetectNetWorkCompleteCallback(eventData.networkOk == 1, stringUtf2);
			}
		}

		public void ExecuteAVStatisticNewCallback(OnAVStatisticNewData_C eventData)
		{
			if (onAVStatisticNewCallback != null)
			{
				string stringUtf = YouMeStringHelper.GetStringUtf8(eventData.userId, useCache: true);
				string stringUtf2 = YouMeStringHelper.GetStringUtf8(eventData.param, useCache: false);
				onAVStatisticNewCallback((YouMeAVStatisticType)eventData.type, stringUtf, eventData.value, stringUtf2);
			}
		}

		public void ExecuteMemberChangeCallback(OnMemberChangeData_C eventData)
		{
			if (onMemberChangeCallback == null)
			{
				if (callbackObjName != null)
				{
					GameObject gameObject = GameObject.Find(callbackObjName);
					if (gameObject != null)
					{
						string stringUtf = YouMeStringHelper.GetStringUtf8(eventData.listMemberChange, useCache: false);
						gameObject.SendMessage("OnMemberChange", stringUtf);
					}
				}
			}
			else
			{
				string stringUtf2 = YouMeStringHelper.GetStringUtf8(eventData.channel, useCache: true);
				string stringUtf3 = YouMeStringHelper.GetStringUtf8(eventData.listMemberChange, useCache: false);
				onMemberChangeCallback(stringUtf2, stringUtf3, eventData.bUpdate == 1);
			}
		}

		public void ExecuteBroadcastCallback(OnBroadCastCallbackData_C eventData)
		{
			if (onBroadcastCallback == null)
			{
				if (callbackObjName != null)
				{
					GameObject gameObject = GameObject.Find(callbackObjName);
					if (gameObject != null)
					{
						string stringUtf = YouMeStringHelper.GetStringUtf8(eventData.channel, useCache: true);
						string stringUtf2 = YouMeStringHelper.GetStringUtf8(eventData.param1, useCache: false);
						string stringUtf3 = YouMeStringHelper.GetStringUtf8(eventData.param2, useCache: false);
						string stringUtf4 = YouMeStringHelper.GetStringUtf8(eventData.content, useCache: false);
						string value = $"{eventData.bc},{stringUtf},{stringUtf2},{stringUtf3},{stringUtf4}";
						gameObject.SendMessage("OnBroadcast", value);
					}
				}
			}
			else
			{
				string stringUtf5 = YouMeStringHelper.GetStringUtf8(eventData.channel, useCache: true);
				string stringUtf6 = YouMeStringHelper.GetStringUtf8(eventData.param1, useCache: false);
				string stringUtf7 = YouMeStringHelper.GetStringUtf8(eventData.param2, useCache: false);
				string stringUtf8 = YouMeStringHelper.GetStringUtf8(eventData.content, useCache: false);
				onBroadcastCallback((YouMeBroadcast)eventData.bc, stringUtf5, stringUtf6, stringUtf7, stringUtf8);
			}
		}

		public void ExecuteYouMeEvent(UnityYouMeEvent_C eventData)
		{
			switch (eventData.type)
			{
			case CallbackType.CALLBACK_TYPE_EVENT:
				ExecuteEventCallback(eventData.data.eventData);
				break;
			case CallbackType.CALLBACK_TYPE_REST_API_RESPONSE:
				ExecuteRequestRestAPICallback(eventData.data.restData);
				break;
			case CallbackType.CALLBACK_TYPE_DETECT_NETWORK:
				ExecuteDetectNetWorkCompleteCallback(eventData.data.networkCompleteData);
				break;
			case CallbackType.CALLBACK_TYPE_AVSTATISTIC_NEW:
				ExecuteAVStatisticNewCallback(eventData.data.aVStatisticNewData);
				break;
			case CallbackType.CALLBACK_TYPE_MEMBER_CHANGE:
				ExecuteMemberChangeCallback(eventData.data.memberChangeData);
				break;
			case CallbackType.CALLBACK_TYPE_BROADCAST:
				ExecuteBroadcastCallback(eventData.data.broadCastData);
				break;
			}
		}
	}
}
