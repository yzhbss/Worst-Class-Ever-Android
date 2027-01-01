using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using YouMe;

public static class YouMeSurveyTaskStore
{
	private class TaskRecord
	{
		public string userid = "";

		public ulong taskId;

		public long deadlineUtc;

		public int status = 1;

		public string questionsJson = "";
	}

	private class PendingSubmit
	{
		public string userid = "";

		public ulong taskId;

		public string body = "";

		public int failCount;
	}

	public class PendingInfo
	{
		public string userid = "";

		public ulong taskId;

		public string body = "";

		public int failCount;
	}

	public const int kStatusActive = 1;

	public const int kStatusCompleted = 2;

	public const int kStatusCanceled = 3;

	public const int kStatusExpired = 4;

	public const int kStatusReplaced = 5;

	public const int kMaxSubmitFailCount = 3;

	private static Action sOnExpired;

	private const string kStoreKey = "YouMeSurvey_Store";

	private const int kMaxTaskRecords = 200;

	private static bool sLoaded;

	private static string sCurrentUserId = "";

	private static string sLastRoomId = "";

	private static readonly List<TaskRecord> sTasks = new List<TaskRecord>();

	private static readonly List<PendingSubmit> sPendings = new List<PendingSubmit>();

	public static string CurrentUserId
	{
		get
		{
			EnsureLoaded();
			return sCurrentUserId;
		}
	}

	public static string LastRoomId
	{
		get
		{
			EnsureLoaded();
			return sLastRoomId;
		}
	}

	public static event Action onExpired
	{
		add
		{
			if (value != null)
			{
				sOnExpired = (Action)Delegate.Remove(sOnExpired, value);
				sOnExpired = (Action)Delegate.Combine(sOnExpired, value);
			}
		}
		remove
		{
			sOnExpired = (Action)Delegate.Remove(sOnExpired, value);
		}
	}

	public static void SetCurrentUser(string userid)
	{
		EnsureLoaded();
		string text = ((userid != null) ? userid : "");
		if (text.Length != 0 && !(text == sCurrentUserId))
		{
			sCurrentUserId = text;
			Save();
		}
	}

	public static void SetLastRoom(string roomid)
	{
		EnsureLoaded();
		string text = ((roomid != null) ? roomid : "");
		if (text.Length != 0 && !(text == sLastRoomId))
		{
			sLastRoomId = text;
			Save();
		}
	}

	public static bool HandlePush(ulong taskId, int validSeconds, string userid)
	{
		EnsureLoaded();
		SetCurrentUser(userid);
		if (FindRecord(userid, taskId) != null)
		{
			return false;
		}
		TaskRecord taskRecord = FindActiveRecord(userid);
		if (taskRecord != null)
		{
			taskRecord.status = 5;
			taskRecord.deadlineUtc = 0L;
			taskRecord.questionsJson = "";
			Debug.Log("[Survey] 收到新任务，覆盖旧的未完成任务 old_task_id:" + taskRecord.taskId + " new_task_id:" + taskId + " userid:" + userid);
		}
		TaskRecord taskRecord2 = new TaskRecord();
		taskRecord2.userid = ((userid != null) ? userid : "");
		taskRecord2.taskId = taskId;
		taskRecord2.deadlineUtc = NowUtc() + Math.Max(0, validSeconds);
		taskRecord2.status = 1;
		sTasks.Add(taskRecord2);
		TrimRecords();
		Save();
		return true;
	}

	public static bool HandleCancel(ulong taskId, string userid)
	{
		EnsureLoaded();
		TaskRecord taskRecord = FindRecord(userid, taskId);
		if (taskRecord == null)
		{
			taskRecord = new TaskRecord();
			taskRecord.userid = ((userid != null) ? userid : "");
			taskRecord.taskId = taskId;
			taskRecord.deadlineUtc = 0L;
			taskRecord.status = 3;
			sTasks.Add(taskRecord);
			TrimRecords();
			Save();
			return false;
		}
		bool result = taskRecord.status == 1;
		taskRecord.status = 3;
		taskRecord.deadlineUtc = 0L;
		taskRecord.questionsJson = "";
		RemovePendingInternal(userid, taskId);
		Save();
		return result;
	}

	private static ulong ScanOpenable(ulong matchTaskId)
	{
		EnsureLoaded();
		ulong num = 0uL;
		bool flag = false;
		long num2 = NowUtc();
		for (int i = 0; i < sTasks.Count; i++)
		{
			TaskRecord taskRecord = sTasks[i];
			if (taskRecord.status == 1 && !(taskRecord.userid != sCurrentUserId))
			{
				if (num2 >= taskRecord.deadlineUtc)
				{
					MarkExpiredInternal(taskRecord);
					flag = true;
				}
				else if (taskRecord.questionsJson.Length != 0 && (matchTaskId == 0L || taskRecord.taskId == matchTaskId) && num == 0L)
				{
					num = taskRecord.taskId;
				}
			}
		}
		if (flag)
		{
			Save();
		}
		return num;
	}

	public static bool CanOpen()
	{
		return ScanOpenable(0uL) != 0;
	}

	public static ulong FirstOpenableTaskId()
	{
		return ScanOpenable(0uL);
	}

	public static bool IsTaskOpenable(ulong taskId)
	{
		if (taskId != 0L)
		{
			return ScanOpenable(taskId) == taskId;
		}
		return false;
	}

	public static string GetCannotOpenReason()
	{
		EnsureLoaded();
		if (string.IsNullOrEmpty(sCurrentUserId))
		{
			return "尚未确定当前账号（未进房/未收到推送）";
		}
		TaskRecord taskRecord = FindActiveRecord(sCurrentUserId);
		if (taskRecord == null)
		{
			return "当前账号(" + sCurrentUserId + ")没有进行中的问卷任务";
		}
		if (NowUtc() >= taskRecord.deadlineUtc)
		{
			return "问卷任务已过期 task_id:" + taskRecord.taskId;
		}
		if (taskRecord.questionsJson.Length == 0)
		{
			return "问卷任务题目尚未拉取成功 task_id:" + taskRecord.taskId;
		}
		return "当前账号(" + sCurrentUserId + ")没有可打开的问卷任务";
	}

	public static void MarkCompleted(string userid, ulong taskId)
	{
		EnsureLoaded();
		TaskRecord taskRecord = FindRecord(userid, taskId);
		if (taskRecord == null)
		{
			taskRecord = new TaskRecord();
			taskRecord.userid = ((userid != null) ? userid : "");
			taskRecord.taskId = taskId;
			sTasks.Add(taskRecord);
			TrimRecords();
		}
		taskRecord.status = 2;
		taskRecord.deadlineUtc = 0L;
		taskRecord.questionsJson = "";
		RemovePendingInternal(userid, taskId);
		Save();
	}

	public static void TickExpireCheck()
	{
		EnsureLoaded();
		bool flag = false;
		long num = NowUtc();
		for (int i = 0; i < sTasks.Count; i++)
		{
			TaskRecord taskRecord = sTasks[i];
			if (taskRecord.status == 1 && num >= taskRecord.deadlineUtc)
			{
				MarkExpiredInternal(taskRecord);
				flag = true;
			}
		}
		if (flag)
		{
			Save();
		}
	}

	public static void MarkExpired(string userid, ulong taskId)
	{
		EnsureLoaded();
		TaskRecord taskRecord = FindRecord(userid, taskId);
		if (taskRecord != null && taskRecord.status == 1)
		{
			MarkExpiredInternal(taskRecord);
			Save();
		}
	}

	private static void MarkExpiredInternal(TaskRecord record)
	{
		record.status = 4;
		record.questionsJson = "";
		RemovePendingInternal(record.userid, record.taskId);
		Debug.Log("[Survey] 问卷任务已过期 task_id:" + record.taskId + " userid:" + record.userid);
		if (sOnExpired != null)
		{
			try
			{
				sOnExpired();
			}
			catch (Exception ex)
			{
				Debug.LogError("[Survey] onExpired 处理异常: " + ex);
			}
		}
	}

	public static bool SaveQuestions(string userid, ulong taskId, string questionsJson)
	{
		EnsureLoaded();
		if (string.IsNullOrEmpty(questionsJson))
		{
			return false;
		}
		TaskRecord taskRecord = FindRecord(userid, taskId);
		if (taskRecord == null || taskRecord.status != 1)
		{
			return false;
		}
		taskRecord.questionsJson = questionsJson;
		Save();
		return true;
	}

	public static string GetQuestions(string userid, ulong taskId)
	{
		EnsureLoaded();
		TaskRecord taskRecord = FindRecord(userid, taskId);
		if (taskRecord == null)
		{
			return "";
		}
		return taskRecord.questionsJson;
	}

	public static ulong GetTaskIdNeedingQuestions(string userid)
	{
		EnsureLoaded();
		TaskRecord taskRecord = FindActiveRecord(userid);
		if (taskRecord == null || NowUtc() >= taskRecord.deadlineUtc || taskRecord.questionsJson.Length > 0)
		{
			return 0uL;
		}
		return taskRecord.taskId;
	}

	public static bool IsTaskActive(string userid, ulong taskId)
	{
		EnsureLoaded();
		TaskRecord taskRecord = FindRecord(userid, taskId);
		if (taskRecord != null)
		{
			return taskRecord.status == 1;
		}
		return false;
	}

	public static List<PendingInfo> GetPendingSubmits()
	{
		EnsureLoaded();
		List<PendingInfo> list = new List<PendingInfo>();
		foreach (PendingSubmit sPending in sPendings)
		{
			if (!string.IsNullOrEmpty(sPending.body) && sPending.failCount < 3)
			{
				PendingInfo pendingInfo = new PendingInfo();
				pendingInfo.userid = sPending.userid;
				pendingInfo.taskId = sPending.taskId;
				pendingInfo.body = sPending.body;
				pendingInfo.failCount = sPending.failCount;
				list.Add(pendingInfo);
			}
		}
		return list;
	}

	public static void SavePendingSubmit(string userid, ulong taskId, string body, int failCount)
	{
		EnsureLoaded();
		RemovePendingInternal(userid, taskId);
		PendingSubmit pendingSubmit = new PendingSubmit();
		pendingSubmit.userid = ((userid != null) ? userid : "");
		pendingSubmit.taskId = taskId;
		pendingSubmit.body = ((body != null) ? body : "");
		pendingSubmit.failCount = failCount;
		sPendings.Add(pendingSubmit);
		Save();
	}

	public static void RemovePendingSubmit(string userid, ulong taskId)
	{
		EnsureLoaded();
		if (RemovePendingInternal(userid, taskId))
		{
			Save();
		}
	}

	private static bool RemovePendingInternal(string userid, ulong taskId)
	{
		bool result = false;
		string text = ((userid != null) ? userid : "");
		for (int num = sPendings.Count - 1; num >= 0; num--)
		{
			if (sPendings[num].taskId == taskId && sPendings[num].userid == text)
			{
				sPendings.RemoveAt(num);
				result = true;
			}
		}
		return result;
	}

	public static void ResetAll()
	{
		sCurrentUserId = "";
		sLastRoomId = "";
		sTasks.Clear();
		sPendings.Clear();
		sLoaded = true;
		PlayerPrefs.DeleteKey("YouMeSurvey_Store");
		PlayerPrefs.Save();
	}

	private static TaskRecord FindRecord(string userid, ulong taskId)
	{
		string text = ((userid != null) ? userid : "");
		foreach (TaskRecord sTask in sTasks)
		{
			if (sTask.taskId == taskId && sTask.userid == text)
			{
				return sTask;
			}
		}
		return null;
	}

	private static TaskRecord FindActiveRecord(string userid)
	{
		string text = ((userid != null) ? userid : "");
		foreach (TaskRecord sTask in sTasks)
		{
			if (sTask.status == 1 && sTask.userid == text)
			{
				return sTask;
			}
		}
		return null;
	}

	private static void TrimRecords()
	{
		int num = 0;
		while (sTasks.Count > 200 && num < sTasks.Count)
		{
			if (sTasks[num].status != 1)
			{
				sTasks.RemoveAt(num);
			}
			else
			{
				num++;
			}
		}
	}

	private static long NowUtc()
	{
		return DateTimeOffset.UtcNow.ToUnixTimeSeconds();
	}

	private static void EnsureLoaded()
	{
		if (sLoaded)
		{
			return;
		}
		sLoaded = true;
		try
		{
			string text = PlayerPrefs.GetString("YouMeSurvey_Store", "");
			if (!string.IsNullOrEmpty(text))
			{
				ParseStore(text);
			}
		}
		catch (Exception ex)
		{
			Debug.LogError("[Survey] 任务状态加载失败，已重置: " + ex.Message);
			ResetAll();
		}
	}

	private static void ParseStore(string data)
	{
		JsonData jsonData = JsonMapper.ToObject(data);
		sCurrentUserId = ReadStr(jsonData, "cur_user");
		sLastRoomId = ReadStr(jsonData, "last_room");
		sTasks.Clear();
		if (HasKey(jsonData, "tasks") && jsonData["tasks"].IsArray)
		{
			for (int i = 0; i < jsonData["tasks"].Count; i++)
			{
				JsonData data2 = jsonData["tasks"][i];
				TaskRecord taskRecord = new TaskRecord();
				taskRecord.userid = ReadStr(data2, "userid");
				taskRecord.taskId = ReadULong(data2, "task_id");
				taskRecord.deadlineUtc = ReadLong(data2, "deadline_utc");
				taskRecord.status = (int)ReadLong(data2, "status");
				taskRecord.questionsJson = ReadStr(data2, "questions");
				sTasks.Add(taskRecord);
			}
		}
		sPendings.Clear();
		if (HasKey(jsonData, "pendings") && jsonData["pendings"].IsArray)
		{
			for (int j = 0; j < jsonData["pendings"].Count; j++)
			{
				JsonData data3 = jsonData["pendings"][j];
				PendingSubmit pendingSubmit = new PendingSubmit();
				pendingSubmit.userid = ReadStr(data3, "userid");
				pendingSubmit.taskId = ReadULong(data3, "task_id");
				pendingSubmit.body = ReadStr(data3, "body");
				pendingSubmit.failCount = (int)ReadLong(data3, "fail_count");
				sPendings.Add(pendingSubmit);
			}
		}
	}

	private static void Save()
	{
		JsonData jsonData = new JsonData();
		jsonData["cur_user"] = sCurrentUserId;
		jsonData["last_room"] = sLastRoomId;
		JsonData jsonData2 = new JsonData();
		jsonData2.SetJsonType(JsonType.Array);
		foreach (TaskRecord sTask in sTasks)
		{
			JsonData jsonData3 = new JsonData();
			jsonData3["userid"] = sTask.userid;
			jsonData3["task_id"] = sTask.taskId.ToString();
			jsonData3["deadline_utc"] = sTask.deadlineUtc;
			jsonData3["status"] = sTask.status;
			if (sTask.questionsJson.Length > 0)
			{
				jsonData3["questions"] = sTask.questionsJson;
			}
			jsonData2.Add(jsonData3);
		}
		jsonData["tasks"] = jsonData2;
		JsonData jsonData4 = new JsonData();
		jsonData4.SetJsonType(JsonType.Array);
		foreach (PendingSubmit sPending in sPendings)
		{
			JsonData jsonData5 = new JsonData();
			jsonData5["userid"] = sPending.userid;
			jsonData5["task_id"] = sPending.taskId.ToString();
			jsonData5["body"] = sPending.body;
			jsonData5["fail_count"] = sPending.failCount;
			jsonData4.Add(jsonData5);
		}
		jsonData["pendings"] = jsonData4;
		PlayerPrefs.SetString("YouMeSurvey_Store", jsonData.ToJson());
		PlayerPrefs.Save();
	}

	private static long ReadLong(JsonData data, string key)
	{
		return JsonToLong(HasKey(data, key) ? data[key] : null);
	}

	private static ulong ReadULong(JsonData data, string key)
	{
		if (!HasKey(data, key) || data[key] == null)
		{
			return 0uL;
		}
		JsonData jsonData = data[key];
		if (jsonData.IsString)
		{
			if (ulong.TryParse((string)jsonData, out var result))
			{
				return result;
			}
			return 0uL;
		}
		return (ulong)JsonToLong(jsonData);
	}

	private static string ReadStr(JsonData data, string key)
	{
		if (!HasKey(data, key) || data[key] == null || !data[key].IsString)
		{
			return "";
		}
		return (string)data[key];
	}

	private static bool HasKey(JsonData data, string key)
	{
		if (data != null && data.IsObject)
		{
			return ((IDictionary)data).Contains((object)key);
		}
		return false;
	}

	private static long JsonToLong(JsonData v)
	{
		if (v == null)
		{
			return 0L;
		}
		if (v.IsInt)
		{
			return (int)v;
		}
		if (v.IsLong)
		{
			return (long)v;
		}
		if (v.IsDouble)
		{
			return (long)(double)v;
		}
		if (v.IsString && long.TryParse((string)v, out var result))
		{
			return result;
		}
		return 0L;
	}
}
