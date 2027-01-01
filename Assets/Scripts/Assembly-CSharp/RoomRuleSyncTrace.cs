using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using Mirror;
using UnityEngine;

public static class RoomRuleSyncTrace
{
	[Serializable]
	private class RuleTraceValue
	{
		public string category;

		public string ruleId;

		public int itemId;

		public string value;
	}

	[Serializable]
	private class Entry
	{
		public string utc;

		public string kind;

		public int frame;

		public double elapsedSeconds;

		public int editId;

		public int broadcastId;

		public string reason;

		public string rule;

		public string oldValue;

		public string newValue;

		public string messageType;

		public bool isCustomRules;

		public int ruleCount;

		public List<RuleTraceValue> ruleValues;

		public int channel;

		public int bytesPerRecipient;

		public int recipients;

		public long bytes;

		public int totalEdits;

		public int totalBroadcasts;

		public long totalRecipientMessages;

		public long totalBytes;
	}

	private static StreamWriter sWriter;

	private static bool sFailed;

	private static double sStartedAt;

	private static int sEdits;

	private static int sBroadcasts;

	private static int sActiveBroadcast;

	private static int sBroadcastRecipients;

	private static long sBroadcastBytes;

	private static long sRecipientMessages;

	private static long sBytes;

	internal static bool Enabled
	{
		get
		{
			if (GameRoot.Inst != null && GameRoot.Inst.TraceRoomRules)
			{
				return !sFailed;
			}
			return false;
		}
	}

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void Reset()
	{
		Close();
		sFailed = false;
		sEdits = 0;
		sBroadcasts = 0;
		sActiveBroadcast = 0;
		sRecipientMessages = 0L;
		sBytes = 0L;
	}

	public static void RecordEdit(RuleItem item, string oldValue, string newValue)
	{
		if (Enabled && !(item == null) && StartIfNeeded())
		{
			sEdits++;
			Write(new Entry
			{
				kind = "EDIT",
				rule = ((item.Category == ERoomRuleCategory.Props) ? $"Props/ItemID={item.ItemID}" : $"{item.Category}/{item.RuleId}"),
				oldValue = oldValue,
				newValue = newValue
			});
		}
	}

	public static void BeginBroadcast(RoomRuleSettings_S2C message, string reason)
	{
		if (sWriter != null)
		{
			sActiveBroadcast = ++sBroadcasts;
			sBroadcastRecipients = 0;
			sBroadcastBytes = 0L;
			Write(new Entry
			{
				kind = "BROADCAST_BEGIN",
				reason = reason,
				messageType = "RoomRuleSettings_S2C",
				isCustomRules = message.IsCustomRules,
				ruleCount = (message.RuleValues?.Count ?? 0),
				ruleValues = CaptureValues(message.RuleValues)
			});
		}
	}

	public static void EndBroadcast()
	{
		if (sWriter != null && sActiveBroadcast != 0)
		{
			Write(new Entry
			{
				kind = "BROADCAST_END",
				recipients = sBroadcastRecipients,
				bytes = sBroadcastBytes
			});
			sActiveBroadcast = 0;
		}
	}

	private static bool StartIfNeeded()
	{
		if (sWriter != null)
		{
			return true;
		}
		if (sFailed)
		{
			return false;
		}
		try
		{
			string text = Path.Combine(Application.isEditor ? Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs")) : Application.persistentDataPath, "RoomRuleTrace");
			Directory.CreateDirectory(text);
			string text2 = Path.Combine(text, $"rules-{DateTime.UtcNow:yyyyMMdd-HHmmss-fff}-{Process.GetCurrentProcess().Id}.jsonl");
			sWriter = new StreamWriter(text2, append: false, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false))
			{
				AutoFlush = true
			};
			File.WriteAllText(Path.Combine(text, "latest.txt"), text2, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
			sStartedAt = Time.realtimeSinceStartupAsDouble;
			NetworkDiagnostics.OutMessageEvent -= OnSend;
			NetworkDiagnostics.OutMessageEvent += OnSend;
			Application.quitting -= Close;
			Application.quitting += Close;
			Write(new Entry
			{
				kind = "START",
				reason = "First accepted host rule edit; bytes exclude transport overhead."
			});
			if (DebugUtil.IsLogEnabled)
			{
				DebugUtil.LogI("[RoomRuleTrace] Recording rule edits and actual Mirror sends: " + text2);
			}
			return true;
		}
		catch (Exception exception)
		{
			Fail(exception);
			return false;
		}
	}

	private static void OnSend(NetworkDiagnostics.MessageInfo info)
	{
		if (sWriter != null && info.message is RoomRuleSettings_S2C roomRuleSettings_S2C)
		{
			long num = (long)info.bytes * (long)info.count;
			sRecipientMessages += info.count;
			sBytes += num;
			if (sActiveBroadcast != 0)
			{
				sBroadcastRecipients += info.count;
				sBroadcastBytes += num;
			}
			Write(new Entry
			{
				kind = "SEND",
				messageType = "RoomRuleSettings_S2C",
				isCustomRules = roomRuleSettings_S2C.IsCustomRules,
				ruleCount = (roomRuleSettings_S2C.RuleValues?.Count ?? 0),
				ruleValues = CaptureValues(roomRuleSettings_S2C.RuleValues),
				channel = info.channel,
				bytesPerRecipient = info.bytes,
				recipients = info.count,
				bytes = num
			});
		}
	}

	private static List<RuleTraceValue> CaptureValues(List<RoomRuleValue> values)
	{
		if (values == null)
		{
			return null;
		}
		List<RuleTraceValue> list = new List<RuleTraceValue>(values.Count);
		foreach (RoomRuleValue value in values)
		{
			list.Add(new RuleTraceValue
			{
				category = value.Category.ToString(),
				ruleId = value.RuleId.ToString(),
				itemId = value.ItemID,
				value = value.Value
			});
		}
		return list;
	}

	private static void Write(Entry entry)
	{
		if (sWriter == null)
		{
			return;
		}
		try
		{
			entry.utc = DateTime.UtcNow.ToString("O");
			entry.frame = Time.frameCount;
			entry.elapsedSeconds = Time.realtimeSinceStartupAsDouble - sStartedAt;
			entry.editId = sEdits;
			entry.broadcastId = sActiveBroadcast;
			entry.totalEdits = sEdits;
			entry.totalBroadcasts = sBroadcasts;
			entry.totalRecipientMessages = sRecipientMessages;
			entry.totalBytes = sBytes;
			sWriter.WriteLine(JsonUtility.ToJson(entry));
		}
		catch (Exception exception)
		{
			Fail(exception);
		}
	}

	private static void Fail(Exception exception)
	{
		sFailed = true;
		Close();
		UnityEngine.Debug.LogWarning("[RoomRuleTrace] Recording disabled; gameplay synchronization is unaffected: " + exception.Message);
	}

	private static void Close()
	{
		NetworkDiagnostics.OutMessageEvent -= OnSend;
		Application.quitting -= Close;
		try
		{
			sWriter?.Dispose();
		}
		catch (Exception)
		{
		}
		sWriter = null;
	}
}
