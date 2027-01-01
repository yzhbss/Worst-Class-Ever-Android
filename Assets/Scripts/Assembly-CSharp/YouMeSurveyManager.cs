using System;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using YouMe;

public class YouMeSurveyManager : MonoBehaviour
{
	private struct Inflight
	{
		public int seq;

		public float startTime;
	}

	private enum QuestionsCheck
	{
		Ok = 0,
		Failed = 1,
		TaskCanceled = 2,
		TaskExpired = 3
	}

	private const string kPrefabResourcePath = "YouMeSurveyPanel";

	private const int kUploadLogTimeoutSec = 30;

	private const int kUploadLogTimeCD = 500;

	private const float kInflightTimeoutSec = 20f;

	private const float kRetryIntervalSec = 30f;

	private const float kReportThrottleSec = 30f;

	public const int kReportCmdReceived = 1;

	public const int kReportPopupShown = 2;

	public const int kReportPopupBlocked = 3;

	public const int kReportSubmitFailed = 4;

	public const int kReportPopupClosed = 5;

	private const float kExpireCheckIntervalSec = 1f;

	private float _nextExpireCheckTime;

	private static YouMeSurveyManager sInstance;

	private YouMeSurveyPanel _panel;

	private Canvas _ownCanvas;

	private readonly Dictionary<string, Inflight> _fetchingQuestions = new Dictionary<string, Inflight>();

	private readonly Dictionary<string, Inflight> _inflightSubmits = new Dictionary<string, Inflight>();

	private int _nextRequestSeq = 1;

	private readonly Dictionary<string, float> _nextFetchTime = new Dictionary<string, float>();

	private readonly Dictionary<string, float> _nextSubmitTime = new Dictionary<string, float>();

	private static readonly Dictionary<string, float> sReportThrottle = new Dictionary<string, float>();

	private ulong _activeTaskId;

	private string _activeUserId = "";

	private bool _isDuplicate;

	private const string SurveyLibName = "youme_voice_engine";

	public static YouMeSurveyManager Instance => sInstance;

	public static YouMeSurveyManager GetInstance()
	{
		if (sInstance == null)
		{
			GameObject obj = new GameObject("YouMeSurveyManager");
			UnityEngine.Object.DontDestroyOnLoad(obj);
			obj.AddComponent<YouMeSurveyManager>();
		}
		return sInstance;
	}

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
	private static void Bootstrap()
	{
		YouMeVoiceAPI.AddEventListener(YouMeEvent.YOUME_EVENT_INIT_OK, OnBootstrapInitOk);
	}

	private static void OnBootstrapInitOk(YouMeEvent eventType, YouMeErrorCode errorCode, string channelID, string param)
	{
		YouMeVoiceAPI.RemoveEventListener(YouMeEvent.YOUME_EVENT_INIT_OK, OnBootstrapInitOk);
		GetInstance();
		Debug.Log("[Survey] 语音SDK初始化成功，问卷管理器已就绪");
	}

	private void Awake()
	{
		if (sInstance != null && sInstance != this)
		{
			_isDuplicate = true;
			Debug.LogWarning("[Survey] 检测到重复的 YouMeSurveyManager，已销毁多余实例；问卷管理器由 SDK 在初始化成功后自动创建，无需手动挂载");
			UnityEngine.Object.Destroy(this);
		}
		else
		{
			sInstance = this;
		}
	}

	private void OnEnable()
	{
		if (!_isDuplicate)
		{
			YouMeVoiceAPI.AddEventListener(YouMeEvent.YOUME_EVENT_INIT_OK, OnEngineEvent);
			YouMeVoiceAPI.AddEventListener(YouMeEvent.YOUME_EVENT_JOIN_OK, OnEngineEvent);
			YouMeVoiceAPI.AddEventListener(YouMeEvent.YOUME_EVENT_LEAVED_ONE, OnEngineEvent);
			YouMeVoiceAPI.AddEventListener(YouMeEvent.YOUME_EVENT_LEAVED_ALL, OnEngineEvent);
			YouMeVoiceAPI.AddEventListener(YouMeEvent.YOUME_EVENT_COMMON_NOTIFY_SURVEY, OnEngineEvent);
			YouMeSurveyTaskStore.onExpired += OnTaskExpired;
		}
	}

	private void OnDisable()
	{
		if (!_isDuplicate)
		{
			YouMeVoiceAPI.RemoveEventListener(YouMeEvent.YOUME_EVENT_INIT_OK, OnEngineEvent);
			YouMeVoiceAPI.RemoveEventListener(YouMeEvent.YOUME_EVENT_JOIN_OK, OnEngineEvent);
			YouMeVoiceAPI.RemoveEventListener(YouMeEvent.YOUME_EVENT_LEAVED_ONE, OnEngineEvent);
			YouMeVoiceAPI.RemoveEventListener(YouMeEvent.YOUME_EVENT_LEAVED_ALL, OnEngineEvent);
			YouMeVoiceAPI.RemoveEventListener(YouMeEvent.YOUME_EVENT_COMMON_NOTIFY_SURVEY, OnEngineEvent);
			YouMeSurveyTaskStore.onExpired -= OnTaskExpired;
		}
	}

	private void OnDestroy()
	{
		if (sInstance == this)
		{
			sInstance = null;
		}
	}

	private void Start()
	{
		if (!_isDuplicate)
		{
			TryFetchQuestionsIfNeeded();
		}
	}

	private void Update()
	{
		if (!_isDuplicate && Time.unscaledTime >= _nextExpireCheckTime)
		{
			_nextExpireCheckTime = Time.unscaledTime + 1f;
			YouMeSurveyTaskStore.TickExpireCheck();
		}
	}

	private void OnTaskExpired()
	{
		YouMeSurveyAPI.RaiseTaskChanged();
	}

	public bool Open(Transform parent)
	{
		return Open(parent, 0uL);
	}

	public bool Open(Transform parent, ulong taskId)
	{
		ulong num;
		string text;
		if (YouMeSurveyAPI.useMockData)
		{
			num = 10002uL;
			text = "mock_user";
		}
		else
		{
			num = ((taskId != 0L) ? (YouMeSurveyTaskStore.IsTaskOpenable(taskId) ? taskId : 0) : YouMeSurveyTaskStore.FirstOpenableTaskId());
			if (num == 0L)
			{
				Debug.LogWarning("[Survey] 当前不可打开问卷" + ((taskId != 0L) ? (" task_id:" + taskId) : "") + ": " + YouMeSurveyTaskStore.GetCannotOpenReason());
				return false;
			}
			text = YouMeSurveyTaskStore.CurrentUserId;
		}
		bool flag = IsOpen() && _activeTaskId == num && _activeUserId == text;
		if (!EnsurePanel(parent))
		{
			return false;
		}
		taskId = num;
		_activeTaskId = taskId;
		_activeUserId = text;
		_panel.SetSubmitContext(taskId, text);
		if (_ownCanvas != null)
		{
			_ownCanvas.gameObject.SetActive(_panel.transform.parent == _ownCanvas.transform);
		}
		_panel.gameObject.SetActive(value: true);
		_panel.transform.SetAsLastSibling();
		if (flag)
		{
			Debug.Log("[Survey] 问卷界面已在展示同一任务，保留当前作答进度 task_id:" + taskId);
			return true;
		}
		Report(text, taskId, 2);
		if (YouMeSurveyAPI.useMockData)
		{
			Debug.Log("[Survey] 使用 Mock 数据展示问卷");
			_panel.ApplyResultJson("{\n  \"ActionStatus\": \"OK\",\n  \"ErrorCode\": 0,\n  \"ErrorInfo\": \"\",\n  \"task_status\": \"valid\",\n  \"questionnaire\": {\n    \"qid\": 1, \"version\": 3, \"lang\": \"zh-CN\",\n    \"title\": \"语音体验调查\",\n    \"submit_btn_text\": \"提交\",\n    \"required_hint\": \"请先回答带 * 的必答题\",\n    \"upload_log_text\": \"同时上传SDK日志\",\n    \"questions\": [\n      {\"id\": 101, \"seq\": 1, \"type\": \"single\", \"required\": true,\n       \"text\": \"你对本次语音通话整体是否满意？\",\n       \"options\": [\n         {\"id\": 1001, \"text\": \"满意\"},\n         {\"id\": 1002, \"text\": \"不满意\"}\n       ]},\n      {\"id\": 103, \"seq\": 2, \"type\": \"multi\", \"required\": true,\n       \"text\": \"你遇到过哪些问题？（可多选）\",\n       \"options\": [\n         {\"id\": 1003, \"text\": \"杂音/回声\"},\n         {\"id\": 1004, \"text\": \"断续/卡顿\"},\n         {\"id\": 1005, \"text\": \"延迟高\"},\n         {\"id\": 1006, \"text\": \"音量小\"},\n         {\"id\": 1007, \"text\": \"没有遇到问题\"}\n       ]},\n      {\"id\": 102, \"seq\": 3, \"type\": \"text\", \"required\": false,\n       \"text\": \"其他建议\", \"max_len\": 200}\n    ]\n  }\n}");
			return true;
		}
		_panel.ApplyResultJson(YouMeSurveyTaskStore.GetQuestions(text, taskId));
		return true;
	}

	public void Close()
	{
		if (_panel != null && _panel.gameObject.activeSelf)
		{
			_panel.ClosePanel();
		}
	}

	public bool IsOpen()
	{
		if (_panel != null)
		{
			return _panel.gameObject.activeSelf;
		}
		return false;
	}

	private void OnEngineEvent(YouMeEvent eventType, YouMeErrorCode errorCode, string channelID, string param)
	{
		switch (eventType)
		{
		case YouMeEvent.YOUME_EVENT_COMMON_NOTIFY_SURVEY:
			HandleSurveyNotify(param);
			break;
		case YouMeEvent.YOUME_EVENT_INIT_OK:
			_fetchingQuestions.Clear();
			_inflightSubmits.Clear();
			_nextFetchTime.Clear();
			_nextSubmitTime.Clear();
			sReportThrottle.Clear();
			TryFetchQuestionsIfNeeded();
			break;
		case YouMeEvent.YOUME_EVENT_JOIN_OK:
			if (!string.IsNullOrEmpty(param))
			{
				string currentUserId = YouMeSurveyTaskStore.CurrentUserId;
				YouMeSurveyTaskStore.SetCurrentUser(param);
				if (currentUserId != YouMeSurveyTaskStore.CurrentUserId)
				{
					YouMeSurveyAPI.RaiseTaskChanged();
				}
			}
			YouMeSurveyTaskStore.SetLastRoom(channelID);
			TryFetchQuestionsIfNeeded();
			break;
		case YouMeEvent.YOUME_EVENT_LEAVED_ONE:
		case YouMeEvent.YOUME_EVENT_LEAVED_ALL:
			TryRetryPendingSubmit();
			TryFetchQuestionsIfNeeded();
			break;
		}
	}

	private void HandleSurveyNotify(string param)
	{
		JsonData data;
		try
		{
			data = JsonMapper.ToObject(param);
		}
		catch (Exception ex)
		{
			Debug.LogWarning("[Survey] COMMON_NOTIFY 参数解析失败，忽略: " + ex.Message + " param:" + param);
			return;
		}
		string jsonStr = GetJsonStr(data, "cmd", "");
		ulong jsonULong = GetJsonULong(data, "task_id", 0uL);
		int jsonInt = GetJsonInt(data, "valid_seconds", 0);
		string jsonStr2 = GetJsonStr(data, "userid", "");
		Debug.Log("[Survey] 收到问卷推送 cmd:" + jsonStr + " task_id:" + jsonULong + " valid_seconds:" + jsonInt + " userid:" + jsonStr2);
		if ("PUSH".Equals(jsonStr))
		{
			if (IsOpen() && !YouMeSurveyAPI.useMockData && jsonStr2 == _activeUserId && jsonULong != _activeTaskId)
			{
				Debug.Log("[Survey] 正在答题(task_id:" + _activeTaskId + ")，忽略新任务推送 task_id:" + jsonULong);
			}
			else if (YouMeSurveyTaskStore.HandlePush(jsonULong, jsonInt, jsonStr2))
			{
				Report(jsonStr2, jsonULong, 1);
				YouMeSurveyAPI.RaiseTaskChanged();
				RequestQuestions(jsonStr2, jsonULong);
			}
			else
			{
				Debug.Log("[Survey] task_id:" + jsonULong + " 重复推送，按约定忽略");
			}
		}
		else if ("CANCEL".Equals(jsonStr))
		{
			bool num = IsOpen() && _activeTaskId == jsonULong && !YouMeSurveyAPI.useMockData;
			bool flag = YouMeSurveyTaskStore.HandleCancel(jsonULong, jsonStr2);
			if (num)
			{
				Debug.Log("[Survey] 收到取消指令但用户正在答题，界面保持打开 task_id:" + jsonULong);
			}
			if (flag)
			{
				Debug.Log("[Survey] 问卷任务被服务器取消 task_id:" + jsonULong);
				YouMeSurveyAPI.RaiseTaskChanged();
			}
		}
	}

	private void TryFetchQuestionsIfNeeded()
	{
		if (YouMeSurveyAPI.useMockData)
		{
			return;
		}
		string currentUserId = YouMeSurveyTaskStore.CurrentUserId;
		if (!string.IsNullOrEmpty(currentUserId))
		{
			ulong taskIdNeedingQuestions = YouMeSurveyTaskStore.GetTaskIdNeedingQuestions(currentUserId);
			if (taskIdNeedingQuestions != 0L)
			{
				RequestQuestions(currentUserId, taskIdNeedingQuestions);
			}
		}
	}

	private void RequestQuestions(string userid, ulong taskId)
	{
		string key = InflightKey(userid, taskId);
		if (IsInflight(_fetchingQuestions, key) || IsRetryThrottled(_nextFetchTime, key))
		{
			return;
		}
		string lang = "";
		try
		{
			lang = ToLanguageTag(Application.systemLanguage);
		}
		catch (Exception ex)
		{
			Debug.LogWarning("[Survey] 读取系统语言失败，使用服务端默认语言: " + ex.Message);
		}
		string text = YouMeSurveyDataBuilder.BuildQuestionsBody(taskId, userid, lang);
		int seq = MarkInflight(_fetchingQuestions, key);
		YouMeErrorCode youMeErrorCode = YouMeErrorCode.YOUME_ERROR_UNKNOWN;
		try
		{
			youMeErrorCode = YouMeVoiceAPI.GetInstance().RequestRestApi("survey_questions", text, (int requestId, YouMeErrorCode error, string query, string result) =>
			{
				if (!ConsumeInflight(_fetchingQuestions, key, seq))
				{
					Debug.LogWarning("[Survey] 丢弃迟到的拉题响应（已被新请求取代或已重置）task_id:" + taskId);
				}
				else
				{
					OnQuestionsResponse(userid, taskId, error, result);
				}
			});
		}
		catch (Exception ex2)
		{
			Debug.LogWarning("[Survey] 拉题请求异常: " + ex2.Message);
		}
		Debug.Log("[Survey] 预拉取问卷题目 command:survey_questions body:" + text + " ret:" + youMeErrorCode);
		if (youMeErrorCode != YouMeErrorCode.YOUME_SUCCESS)
		{
			ConsumeInflight(_fetchingQuestions, key, seq);
			MarkRetryThrottle(_nextFetchTime, key);
			string userid2 = userid;
			ulong taskId2 = taskId;
			int num = (int)youMeErrorCode;
			Report(userid2, taskId2, 3, "request_send_failed:" + num);
		}
	}

	private static string ToLanguageTag(SystemLanguage language)
	{
		return language switch
		{
			SystemLanguage.Afrikaans => "af", 
			SystemLanguage.Arabic => "ar", 
			SystemLanguage.Basque => "eu", 
			SystemLanguage.Belarusian => "be", 
			SystemLanguage.Bulgarian => "bg", 
			SystemLanguage.Catalan => "ca", 
			SystemLanguage.Chinese => "zh", 
			SystemLanguage.ChineseSimplified => "zh-Hans", 
			SystemLanguage.ChineseTraditional => "zh-Hant", 
			SystemLanguage.Czech => "cs", 
			SystemLanguage.Danish => "da", 
			SystemLanguage.Dutch => "nl", 
			SystemLanguage.English => "en", 
			SystemLanguage.Estonian => "et", 
			SystemLanguage.Faroese => "fo", 
			SystemLanguage.Finnish => "fi", 
			SystemLanguage.French => "fr", 
			SystemLanguage.German => "de", 
			SystemLanguage.Greek => "el", 
			SystemLanguage.Hebrew => "he", 
			SystemLanguage.Hindi => "hi", 
			SystemLanguage.Hungarian => "hu", 
			SystemLanguage.Icelandic => "is", 
			SystemLanguage.Indonesian => "id", 
			SystemLanguage.Italian => "it", 
			SystemLanguage.Japanese => "ja", 
			SystemLanguage.Korean => "ko", 
			SystemLanguage.Latvian => "lv", 
			SystemLanguage.Lithuanian => "lt", 
			SystemLanguage.Norwegian => "no", 
			SystemLanguage.Polish => "pl", 
			SystemLanguage.Portuguese => "pt", 
			SystemLanguage.Romanian => "ro", 
			SystemLanguage.Russian => "ru", 
			SystemLanguage.SerboCroatian => "sh", 
			SystemLanguage.Slovak => "sk", 
			SystemLanguage.Slovenian => "sl", 
			SystemLanguage.Spanish => "es", 
			SystemLanguage.Swedish => "sv", 
			SystemLanguage.Thai => "th", 
			SystemLanguage.Turkish => "tr", 
			SystemLanguage.Ukrainian => "uk", 
			SystemLanguage.Vietnamese => "vi", 
			_ => "", 
		};
	}

	private void OnQuestionsResponse(string userid, ulong taskId, YouMeErrorCode error, string result)
	{
		Debug.Log("[Survey] 收到问卷题目响应 task_id:" + taskId + " error:" + error.ToString() + " result:" + result);
		if (!YouMeSurveyTaskStore.IsTaskActive(userid, taskId))
		{
			Debug.Log("[Survey] 任务已不在进行中（被覆盖/取消/过期），丢弃题目响应 task_id:" + taskId);
			return;
		}
		string key = InflightKey(userid, taskId);
		if (error != YouMeErrorCode.YOUME_SUCCESS && string.IsNullOrEmpty(result))
		{
			MarkRetryThrottle(_nextFetchTime, key);
			Report(userid, taskId, 3, "rest_error:" + error);
			return;
		}
		string reason;
		switch (CheckQuestionsResult(result, out reason))
		{
		case QuestionsCheck.Ok:
			if (YouMeSurveyTaskStore.SaveQuestions(userid, taskId, result))
			{
				_nextFetchTime.Remove(key);
				Debug.Log("[Survey] 题目拉取成功并已持久化，问卷可打开 task_id:" + taskId);
				YouMeSurveyAPI.RaiseTaskChanged();
			}
			break;
		case QuestionsCheck.TaskCanceled:
			Debug.Log("[Survey] 拉题响应判定任务已取消 task_id:" + taskId);
			Report(userid, taskId, 3, reason);
			if (YouMeSurveyTaskStore.HandleCancel(taskId, userid))
			{
				YouMeSurveyAPI.RaiseTaskChanged();
			}
			break;
		case QuestionsCheck.TaskExpired:
			Debug.Log("[Survey] 拉题响应判定任务已过期 task_id:" + taskId);
			Report(userid, taskId, 3, reason);
			YouMeSurveyTaskStore.MarkExpired(userid, taskId);
			break;
		default:
			Debug.LogWarning("[Survey] 题目数据不可用 task_id:" + taskId + " reason:" + reason);
			MarkRetryThrottle(_nextFetchTime, key);
			Report(userid, taskId, 3, reason);
			break;
		}
	}

	private static QuestionsCheck CheckQuestionsResult(string result, out string reason)
	{
		reason = "";
		if (string.IsNullOrEmpty(result))
		{
			reason = "empty_result";
			return QuestionsCheck.Failed;
		}
		JsonData jsonData;
		try
		{
			jsonData = JsonMapper.ToObject(result);
		}
		catch (Exception ex)
		{
			reason = "parse_failed:" + ex.Message;
			return QuestionsCheck.Failed;
		}
		if (jsonData == null || !jsonData.IsObject)
		{
			reason = "invalid_format";
			return QuestionsCheck.Failed;
		}
		int jsonInt = GetJsonInt(jsonData, "ErrorCode", 0);
		if (jsonInt != 0)
		{
			string jsonStr = GetJsonStr(jsonData, "ErrorInfo", "");
			reason = "server_error:" + jsonInt + (string.IsNullOrEmpty(jsonStr) ? "" : (":" + jsonStr));
			return QuestionsCheck.Failed;
		}
		string jsonStr2 = GetJsonStr(jsonData, "task_status", "valid");
		if (!"valid".Equals(jsonStr2))
		{
			reason = "task_status:" + jsonStr2;
			if ("canceled".Equals(jsonStr2))
			{
				return QuestionsCheck.TaskCanceled;
			}
			if ("expired".Equals(jsonStr2))
			{
				return QuestionsCheck.TaskExpired;
			}
			return QuestionsCheck.Failed;
		}
		JsonData jsonData2 = null;
		if (HasJsonKey(jsonData, "questionnaire"))
		{
			jsonData2 = jsonData["questionnaire"];
		}
		else if (HasJsonKey(jsonData, "data") && jsonData["data"] != null && jsonData["data"].IsObject && HasJsonKey(jsonData["data"], "questionnaire"))
		{
			jsonData2 = jsonData["data"]["questionnaire"];
		}
		if (jsonData2 == null || !jsonData2.IsObject)
		{
			reason = "no_questionnaire";
			return QuestionsCheck.Failed;
		}
		int num = 0;
		if (HasJsonKey(jsonData2, "questions") && jsonData2["questions"].IsArray)
		{
			for (int i = 0; i < jsonData2["questions"].Count; i++)
			{
				string jsonStr3 = GetJsonStr(jsonData2["questions"][i], "type", "");
				if ("single".Equals(jsonStr3) || "multi".Equals(jsonStr3) || "text".Equals(jsonStr3))
				{
					num++;
				}
			}
		}
		if (num == 0)
		{
			reason = "no_questions";
			return QuestionsCheck.Failed;
		}
		return QuestionsCheck.Ok;
	}

	private void OnPanelSubmit(string body)
	{
		ulong activeTaskId = _activeTaskId;
		bool flag = _panel != null && _panel.IsUploadLogOn();
		YouMeSurveyAPI.RaiseSubmitted(activeTaskId);
		if (YouMeSurveyAPI.useMockData)
		{
			Debug.Log("[Survey] Mock 模式，跳过提交请求 uploadLog:" + flag + " body:" + body);
			return;
		}
		YouMeSurveyTaskStore.MarkCompleted(_activeUserId, activeTaskId);
		YouMeSurveyAPI.RaiseTaskChanged();
		if (flag)
		{
			try
			{
				Debug.Log("[Survey] 上传SDK日志 ret:" + YouMeVoiceAPI.GetInstance().UploadLog(_activeUserId, 30, null, 500));
			}
			catch (Exception ex)
			{
				Debug.LogWarning("[Survey] 上传SDK日志异常: " + ex.Message);
			}
		}
		SendSubmit(_activeUserId, activeTaskId, body, 0);
	}

	private void SendSubmit(string userid, ulong taskId, string body, int failCountSoFar)
	{
		string key = InflightKey(userid, taskId);
		if (IsInflight(_inflightSubmits, key))
		{
			return;
		}
		int seq = MarkInflight(_inflightSubmits, key);
		YouMeErrorCode youMeErrorCode = YouMeErrorCode.YOUME_ERROR_UNKNOWN;
		try
		{
			youMeErrorCode = YouMeVoiceAPI.GetInstance().RequestRestApi("survey_submit", body, (int requestId, YouMeErrorCode error, string query, string result) =>
			{
				if (!ConsumeInflight(_inflightSubmits, key, seq))
				{
					Debug.LogWarning("[Survey] 丢弃迟到的提交响应（已被新请求取代或已重置）task_id:" + taskId);
				}
				else
				{
					OnSubmitResponse(userid, taskId, body, failCountSoFar, error, result);
				}
			});
		}
		catch (Exception ex)
		{
			Debug.LogWarning("[Survey] 提交请求异常: " + ex.Message);
		}
		Debug.Log("[Survey] 提交问卷答案 command:survey_submit body:" + body + " ret:" + youMeErrorCode.ToString() + " failCountSoFar:" + failCountSoFar);
		if (youMeErrorCode != YouMeErrorCode.YOUME_SUCCESS)
		{
			ConsumeInflight(_inflightSubmits, key, seq);
			string userid2 = userid;
			ulong taskId2 = taskId;
			string body2 = body;
			int failCount = failCountSoFar;
			int num = (int)youMeErrorCode;
			OnSubmitAttemptFailed(userid2, taskId2, body2, failCount, "send_failed:" + num);
		}
	}

	private void OnSubmitResponse(string userid, ulong taskId, string body, int failCountSoFar, YouMeErrorCode error, string result)
	{
		Debug.Log("[Survey] 收到提交答案响应 error:" + error.ToString() + " task_id:" + taskId + " result:" + result);
		if (error == YouMeErrorCode.YOUME_SUCCESS)
		{
			_nextSubmitTime.Remove(InflightKey(userid, taskId));
			YouMeSurveyTaskStore.RemovePendingSubmit(userid, taskId);
			Debug.Log("[Survey] 提交答案成功 task_id:" + taskId);
		}
		else
		{
			OnSubmitAttemptFailed(userid, taskId, body, failCountSoFar + 1, BuildFailReason(error, result));
		}
	}

	private void OnSubmitAttemptFailed(string userid, ulong taskId, string body, int failCount, string reason)
	{
		Debug.LogWarning("[Survey] 提交失败 task_id:" + taskId + " 连续失败:" + failCount + " reason:" + reason);
		MarkRetryThrottle(_nextSubmitTime, InflightKey(userid, taskId));
		Report(userid, taskId, 4, reason);
		if (failCount >= 3)
		{
			YouMeSurveyTaskStore.RemovePendingSubmit(userid, taskId);
			Debug.LogWarning("[Survey] 提交连续失败" + failCount + "次，放弃重试并清除缓存 task_id:" + taskId);
		}
		else
		{
			YouMeSurveyTaskStore.SavePendingSubmit(userid, taskId, body, failCount);
		}
	}

	private void TryRetryPendingSubmit()
	{
		if (YouMeSurveyAPI.useMockData)
		{
			return;
		}
		List<YouMeSurveyTaskStore.PendingInfo> pendingSubmits = YouMeSurveyTaskStore.GetPendingSubmits();
		if (pendingSubmits.Count == 0)
		{
			return;
		}
		foreach (YouMeSurveyTaskStore.PendingInfo item in pendingSubmits)
		{
			string key = InflightKey(item.userid, item.taskId);
			if (!IsInflight(_inflightSubmits, key) && !IsRetryThrottled(_nextSubmitTime, key))
			{
				Debug.Log("[Survey] 退出房间，重试缓存的问卷提交 task_id:" + item.taskId + " 已失败:" + item.failCount + "次");
				SendSubmit(item.userid, item.taskId, item.body, item.failCount);
			}
		}
	}

	private static string InflightKey(string userid, ulong taskId)
	{
		return ((userid != null) ? userid : "") + "|" + taskId;
	}

	private static bool IsInflight(Dictionary<string, Inflight> inflight, string key)
	{
		if (!inflight.TryGetValue(key, out var value))
		{
			return false;
		}
		if (Time.unscaledTime - value.startTime < 20f)
		{
			return true;
		}
		inflight.Remove(key);
		Debug.LogWarning("[Survey] 在途请求超时未收到响应，允许重新发起 key:" + key);
		return false;
	}

	private int MarkInflight(Dictionary<string, Inflight> inflight, string key)
	{
		Inflight value = default;
		value.seq = _nextRequestSeq++;
		value.startTime = Time.unscaledTime;
		inflight[key] = value;
		return value.seq;
	}

	private static bool ConsumeInflight(Dictionary<string, Inflight> inflight, string key, int seq)
	{
		if (!inflight.TryGetValue(key, out var value) || value.seq != seq)
		{
			return false;
		}
		inflight.Remove(key);
		return true;
	}

	private static bool IsRetryThrottled(Dictionary<string, float> nextTime, string key)
	{
		if (nextTime.TryGetValue(key, out var value))
		{
			return Time.unscaledTime < value;
		}
		return false;
	}

	private static void MarkRetryThrottle(Dictionary<string, float> nextTime, string key)
	{
		nextTime[key] = Time.unscaledTime + 30f;
	}

	private void OnPanelCloseClicked()
	{
		Report(_activeUserId, _activeTaskId, 5);
		if (!YouMeSurveyAPI.useMockData)
		{
			YouMeSurveyTaskStore.MarkCompleted(_activeUserId, _activeTaskId);
			YouMeSurveyAPI.RaiseTaskChanged();
		}
	}

	private void OnPanelLoadFailed(string reason)
	{
		Report(_activeUserId, _activeTaskId, 3, reason);
	}

	private void OnPanelClosed()
	{
		if (_ownCanvas != null)
		{
			_ownCanvas.gameObject.SetActive(value: false);
		}
	}

	[DllImport("youme_voice_engine", EntryPoint = "youme_reportSurveyEvent")]
	private static extern int NativeReportSurveyEvent(ulong taskId, int eventType, string reason, string userid, string roomid);

	private static YouMeErrorCode ReportSurveyEvent(ulong taskId, int eventType, string reason, string userid, string roomid)
	{
		return (YouMeErrorCode)NativeReportSurveyEvent(taskId, eventType, reason ?? "", userid ?? "", roomid ?? "");
	}

	private static void Report(string userid, ulong taskId, int eventType, string reason = "")
	{
		if (YouMeSurveyAPI.useMockData)
		{
			Debug.Log("[Survey] Mock 模式跳过事件上报 task_id:" + taskId + " event:" + eventType + " reason:" + reason);
			return;
		}
		if (IsReportThrottled(taskId, eventType))
		{
			Debug.Log("[Survey] 同类失败事件上报过于频繁，本次跳过 task_id:" + taskId + " event:" + eventType + " reason:" + reason);
			return;
		}
		string lastRoomId = YouMeSurveyTaskStore.LastRoomId;
		try
		{
			YouMeErrorCode youMeErrorCode = ReportSurveyEvent(taskId, eventType, reason, userid, lastRoomId);
			Debug.Log("[Survey] 事件上报 task_id:" + taskId + " event:" + eventType + " reason:" + reason + " userid:" + userid + " roomid:" + lastRoomId + " ret:" + youMeErrorCode);
		}
		catch (Exception ex)
		{
			Debug.LogWarning("[Survey] 事件上报异常: " + ex.Message);
		}
	}

	private static bool IsReportThrottled(ulong taskId, int eventType)
	{
		if (eventType != 3 && eventType != 4)
		{
			return false;
		}
		string key = taskId + "|" + eventType;
		if (sReportThrottle.TryGetValue(key, out var value) && Time.unscaledTime < value)
		{
			return true;
		}
		sReportThrottle[key] = Time.unscaledTime + 30f;
		return false;
	}

	private bool EnsurePanel(Transform parent)
	{
		Transform transform = parent;
		if (transform == null)
		{
			transform = EnsureOwnCanvas().transform;
		}
		EnsureEventSystem();
		if (_panel == null)
		{
			GameObject gameObject = Resources.Load<GameObject>("YouMeSurveyPanel");
			if (gameObject == null)
			{
				Debug.LogError("[Survey] 找不到问卷界面预制 Resources/YouMeSurveyPanel，请确认 YouMeVoiceEngine/Survey/Resources/YouMeSurveyPanel.prefab 已随包发布");
				return false;
			}
			GameObject gameObject2 = UnityEngine.Object.Instantiate(gameObject, transform);
			gameObject2.name = gameObject.name;
			_panel = gameObject2.GetComponent<YouMeSurveyPanel>();
			if (_panel == null)
			{
				Debug.LogError("[Survey] 预制上缺少 YouMeSurveyPanel 组件");
				UnityEngine.Object.Destroy(gameObject2);
				return false;
			}
			_panel.Init();
			_panel.onSubmit = OnPanelSubmit;
			_panel.onClosed = OnPanelClosed;
			_panel.onCloseClicked = OnPanelCloseClicked;
			_panel.onLoadFailed = OnPanelLoadFailed;
		}
		else if (_panel.transform.parent != transform)
		{
			_panel.transform.SetParent(transform, worldPositionStays: false);
		}
		return true;
	}

	public void ApplyOverlayCanvasSortingOrder()
	{
		if (_ownCanvas != null)
		{
			_ownCanvas.sortingOrder = YouMeSurveyAPI.overlayCanvasSortingOrder;
		}
	}

	private Canvas EnsureOwnCanvas()
	{
		if (_ownCanvas != null)
		{
			return _ownCanvas;
		}
		GameObject gameObject = new GameObject("YouMeSurveyCanvas");
		UnityEngine.Object.DontDestroyOnLoad(gameObject);
		_ownCanvas = gameObject.AddComponent<Canvas>();
		_ownCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
		_ownCanvas.sortingOrder = YouMeSurveyAPI.overlayCanvasSortingOrder;
		CanvasScaler canvasScaler = gameObject.AddComponent<CanvasScaler>();
		canvasScaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
		canvasScaler.referenceResolution = new Vector2(1920f, 1080f);
		canvasScaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
		canvasScaler.matchWidthOrHeight = 0.5f;
		gameObject.AddComponent<GraphicRaycaster>();
		return _ownCanvas;
	}

	private static void EnsureEventSystem()
	{
		if (!(EventSystem.current != null) && !(FindAnyEventSystem() != null))
		{
			GameObject obj = new GameObject("YouMeSurveyEventSystem", typeof(EventSystem));
			UnityEngine.Object.DontDestroyOnLoad(obj);
			AddInputModule(obj);
		}
	}

	private static EventSystem FindAnyEventSystem()
	{
		return UnityEngine.Object.FindObjectOfType<EventSystem>();
	}

	private static void AddInputModule(GameObject go)
	{
		Type type = null;
		if (type == null)
		{
			type = typeof(StandaloneInputModule);
		}
		go.AddComponent(type);
	}

	private static string BuildFailReason(YouMeErrorCode error, string result)
	{
		if (!string.IsNullOrEmpty(result))
		{
			try
			{
				JsonData data = JsonMapper.ToObject(result);
				int jsonInt = GetJsonInt(data, "ErrorCode", 0);
				string jsonStr = GetJsonStr(data, "ErrorInfo", "");
				if (jsonInt != 0 || !string.IsNullOrEmpty(jsonStr))
				{
					return "server_error:" + jsonInt + (string.IsNullOrEmpty(jsonStr) ? "" : (":" + jsonStr));
				}
			}
			catch (Exception)
			{
			}
		}
		return "rest_error:" + error;
	}

	private static bool HasJsonKey(JsonData data, string key)
	{
		if (data != null && data.IsObject)
		{
			return ((IDictionary)data).Contains((object)key);
		}
		return false;
	}

	private static int GetJsonInt(JsonData data, string key, int defaultValue)
	{
		if (!HasJsonKey(data, key))
		{
			return defaultValue;
		}
		JsonData jsonData = data[key];
		if (jsonData == null)
		{
			return defaultValue;
		}
		if (jsonData.IsInt)
		{
			return (int)jsonData;
		}
		if (jsonData.IsLong)
		{
			return (int)(long)jsonData;
		}
		if (jsonData.IsDouble)
		{
			return (int)(double)jsonData;
		}
		if (jsonData.IsString && int.TryParse((string)jsonData, out var result))
		{
			return result;
		}
		return defaultValue;
	}

	private static string GetJsonStr(JsonData data, string key, string defaultValue)
	{
		if (!HasJsonKey(data, key))
		{
			return defaultValue;
		}
		JsonData jsonData = data[key];
		if (jsonData == null || !jsonData.IsString)
		{
			return defaultValue;
		}
		return (string)jsonData;
	}

	private static ulong GetJsonULong(JsonData data, string key, ulong defaultValue)
	{
		if (!HasJsonKey(data, key))
		{
			return defaultValue;
		}
		JsonData jsonData = data[key];
		if (jsonData == null)
		{
			return defaultValue;
		}
		if (jsonData.IsString)
		{
			if (ulong.TryParse((string)jsonData, out var result))
			{
				return result;
			}
			return defaultValue;
		}
		if (jsonData.IsInt)
		{
			return (ulong)(int)jsonData;
		}
		if (jsonData.IsLong)
		{
			return (ulong)(long)jsonData;
		}
		if (jsonData.IsDouble)
		{
			return (ulong)(double)jsonData;
		}
		return defaultValue;
	}
}
