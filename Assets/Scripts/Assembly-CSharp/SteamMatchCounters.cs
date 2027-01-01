using System;
using System.Collections.Generic;
using System.Globalization;

public sealed class SteamMatchCounters
{
	private sealed class Counter
	{
		public long Pending;

		public int? Target;

		public bool Dirty;
	}

	public const string PrivateRoomsCreated = "v2_private_rooms_created_total";

	public const string PublicRoomsCreated = "v2_public_rooms_created_total";

	public const string PrivateMatchesCompleted = "v2_private_matches_completed_total";

	public const string PublicMatchesCompleted = "v2_public_matches_completed_total";

	public const string LanRoomsCreated = "v2_lan_rooms_created_total";

	public const string LanMatchesCompleted = "v2_lan_matches_completed_total";

	public const string YouMeInitFailuresTotal = "v2_youme_init_failures_total";

	public const string YouMeInitCpuCheckFailuresTotal = "v2_youme_init_cpu_check_failures_total";

	public const string YouMeInitRuntimeFailuresTotal = "v2_youme_init_runtime_failures_total";

	private const int LastTrackedFloor = 15;

	private static readonly string[] OutcomeSuffixes = new string[3] { "teacher_timeout_wins_total", "teacher_catch_wins_total", "student_trick_wins_total" };

	public static readonly string[] Names = BuildNames();

	private static readonly string[] NetworkSuffixes = new string[20]
	{
		"host_success", "host_failed", "host_timeout", "host_other_failed", null, null, null, "join_success", "join_failed", "join_rejected",
		"join_timeout", "join_other_failed", "join_host_reply_timeout", "join_auth_failed", "drop_normal_end", "drop_unexpected", "drop_timeout", "drop_connection_error", "drop_unknown", null
	};

	private static readonly string[] JoinFailureSuffixes = new string[17]
	{
		"unknown", "room_full", "room_not_found", "room_closed", "room_unavailable", "invalid_code", "version_mismatch", "auth_failed", "access_denied", "session_conflict",
		"rate_limited", "timeout", "connection_failed", "service_error", "client_state_failed", "unmapped_code", "admission_failed"
	};

	internal static readonly string[] NetworkNames = BuildNetworkNames();

	private readonly Dictionary<string, Counter> counters = new Dictionary<string, Counter>();

	private readonly HashSet<Guid> recordedRounds = new HashSet<Guid>();

	private readonly Dictionary<Guid, SteamRoundContext> startedRounds = new Dictionary<Guid, SteamRoundContext>();

	private readonly HashSet<Guid> createdRooms = new HashSet<Guid>();

	private bool recordedYouMeInitFailure;

	private readonly Dictionary<string, string> errors = new Dictionary<string, string>();

	public IReadOnlyDictionary<string, string> Errors => errors;

	public bool HasDirty
	{
		get
		{
			foreach (Counter value in counters.Values)
			{
				if (value.Dirty)
				{
					return true;
				}
			}
			return false;
		}
	}

	public bool HasPending
	{
		get
		{
			foreach (Counter value in counters.Values)
			{
				if (value.Pending > 0)
				{
					return true;
				}
			}
			return false;
		}
	}

	private static string GetJoinFailureName(SteamNetworkRegion region, bool simplifiedChinese, JoinFailureDetail reason)
	{
		string text = ((region == SteamNetworkRegion.China) ? "cn" : "global");
		string text2 = (simplifiedChinese ? "zhcn" : "nonzhcn");
		return "v2_net_" + text + "_" + text2 + "_join_" + JoinFailureSuffixes[(int)reason] + "_total";
	}

	private static string GetNetworkName(SteamNetworkRegion region, SteamNetworkStat stat)
	{
		if (region == SteamNetworkRegion.None)
		{
			return null;
		}
		switch (stat)
		{
		case SteamNetworkStat.HostEdgegapCapacity:
			if (region != SteamNetworkRegion.Global)
			{
				return null;
			}
			return "v2_net_host_edgegap_capacity_total";
		case SteamNetworkStat.HostUosAllocationFailed:
			if (region != SteamNetworkRegion.China)
			{
				return null;
			}
			return "v2_net_host_uos_allocation_failed_total";
		case SteamNetworkStat.HostUosServiceUnreachable:
			if (region != SteamNetworkRegion.China)
			{
				return null;
			}
			return "v2_net_host_uos_service_unreachable_total";
		case SteamNetworkStat.DropEdgegapRelayTimeout:
			if (region != SteamNetworkRegion.Global)
			{
				return null;
			}
			return "v2_net_drop_edgegap_relay_timeout_total";
		default:
			return ((region == SteamNetworkRegion.China) ? "v2_net_cn_" : "v2_net_global_") + NetworkSuffixes[(int)stat] + "_total";
		}
	}

	private static string[] BuildNetworkNames()
	{
		List<string> list = new List<string>();
		SteamNetworkRegion[] array = new SteamNetworkRegion[2]
		{
			SteamNetworkRegion.China,
			SteamNetworkRegion.Global
		};
		foreach (SteamNetworkRegion steamNetworkRegion in array)
		{
			foreach (SteamNetworkStat value in Enum.GetValues(typeof(SteamNetworkStat)))
			{
				string networkName = GetNetworkName(steamNetworkRegion, value);
				if (networkName != null)
				{
					list.Add(networkName);
				}
			}
			foreach (JoinFailureDetail value2 in Enum.GetValues(typeof(JoinFailureDetail)))
			{
				if (value2 != JoinFailureDetail.AdmissionFailed || steamNetworkRegion == SteamNetworkRegion.Global)
				{
					list.Add(GetJoinFailureName(steamNetworkRegion, simplifiedChinese: true, value2));
					list.Add(GetJoinFailureName(steamNetworkRegion, simplifiedChinese: false, value2));
				}
			}
		}
		return list.ToArray();
	}

	private static string[] BuildNames()
	{
		List<string> list = new List<string>();
		string[] array = new string[2] { "standard", "custom" };
		foreach (string text in array)
		{
			string[] outcomeSuffixes = OutcomeSuffixes;
			foreach (string text2 in outcomeSuffixes)
			{
				list.Add("v2_" + text + "_" + text2);
			}
		}
		for (int k = 1; k <= 8; k++)
		{
			array = OutcomeSuffixes;
			foreach (string text3 in array)
			{
				list.Add("v2_std_p" + k + "_" + text3);
			}
		}
		array = new string[2] { "male", "female" };
		foreach (string text4 in array)
		{
			for (int l = 1; l <= 15; l++)
			{
				string[] outcomeSuffixes = OutcomeSuffixes;
				foreach (string text5 in outcomeSuffixes)
				{
					list.Add("v2_std_t" + text4 + "_f" + l.ToString("D2", CultureInfo.InvariantCulture) + "_" + text5);
				}
			}
		}
		list.Add("v2_private_rooms_created_total");
		list.Add("v2_private_matches_completed_total");
		list.Add("v2_public_matches_completed_total");
		list.Add("v2_public_rooms_created_total");
		list.Add("v2_lan_rooms_created_total");
		list.Add("v2_lan_matches_completed_total");
		list.Add("v2_youme_init_failures_total");
		list.Add("v2_youme_init_cpu_check_failures_total");
		list.Add("v2_youme_init_runtime_failures_total");
		return list.ToArray();
	}

	public SteamMatchCounters()
	{
		string[] names = Names;
		foreach (string key in names)
		{
			counters.Add(key, new Counter());
		}
		names = NetworkNames;
		foreach (string key2 in names)
		{
			counters.Add(key2, new Counter());
		}
	}

	internal void RecordNetworkResult(SteamNetworkRegion region, SteamNetworkStat result, bool simplifiedChinese = false, JoinFailureDetail detail = JoinFailureDetail.Unknown)
	{
		if (region == SteamNetworkRegion.None || (uint)result >= NetworkSuffixes.Length)
		{
			return;
		}
		SteamNetworkStat? steamNetworkStat;
		switch (result)
		{
		case SteamNetworkStat.HostFailed:
		case SteamNetworkStat.JoinFailed:
		case SteamNetworkStat.DropUnexpected:
			return;
		case SteamNetworkStat.HostTimeout:
		case SteamNetworkStat.HostOtherFailed:
		case SteamNetworkStat.HostEdgegapCapacity:
		case SteamNetworkStat.HostUosAllocationFailed:
		case SteamNetworkStat.HostUosServiceUnreachable:
			steamNetworkStat = SteamNetworkStat.HostFailed;
			break;
		case SteamNetworkStat.JoinRejected:
		case SteamNetworkStat.JoinTimeout:
		case SteamNetworkStat.JoinOtherFailed:
		case SteamNetworkStat.JoinHostReplyTimeout:
		case SteamNetworkStat.JoinAuthFailed:
			steamNetworkStat = SteamNetworkStat.JoinFailed;
			break;
		case SteamNetworkStat.DropTimeout:
		case SteamNetworkStat.DropConnectionError:
		case SteamNetworkStat.DropUnknown:
		case SteamNetworkStat.DropEdgegapRelayTimeout:
			steamNetworkStat = SteamNetworkStat.DropUnexpected;
			break;
		default:
			steamNetworkStat = null;
			break;
		}
		SteamNetworkStat? steamNetworkStat2 = steamNetworkStat;
		string networkName = GetNetworkName(region, result);
		if (networkName == null)
		{
			return;
		}
		counters[networkName].Pending++;
		if (steamNetworkStat2.HasValue)
		{
			counters[GetNetworkName(region, steamNetworkStat2.Value)].Pending++;
		}
		if (steamNetworkStat2 != SteamNetworkStat.JoinFailed)
		{
			return;
		}
		if (detail == JoinFailureDetail.Unknown)
		{
			switch (result)
			{
			case SteamNetworkStat.JoinTimeout:
			case SteamNetworkStat.JoinHostReplyTimeout:
				detail = JoinFailureDetail.Timeout;
				break;
			case SteamNetworkStat.JoinAuthFailed:
				detail = JoinFailureDetail.AuthFailed;
				break;
			}
		}
		counters[GetJoinFailureName(region, simplifiedChinese, detail)].Pending++;
	}

	internal bool RecordYouMeInitFailure(SteamYouMeInitFailure failure)
	{
		if (recordedYouMeInitFailure)
		{
			return false;
		}
		string text = failure switch
		{
			SteamYouMeInitFailure.CpuCheck => "v2_youme_init_cpu_check_failures_total", 
			SteamYouMeInitFailure.Runtime => "v2_youme_init_runtime_failures_total", 
			_ => null, 
		};
		if (text == null)
		{
			return false;
		}
		counters["v2_youme_init_failures_total"].Pending++;
		counters[text].Pending++;
		recordedYouMeInitFailure = true;
		return true;
	}

	public bool RecordRoomCreated(bool isHost, Guid creationId, bool privateRoom, bool isLan = false)
	{
		if (!isHost || creationId == Guid.Empty || !createdRooms.Add(creationId))
		{
			return false;
		}
		counters[privateRoom ? "v2_private_rooms_created_total" : "v2_public_rooms_created_total"].Pending++;
		if (isLan)
		{
			counters["v2_lan_rooms_created_total"].Pending++;
		}
		return true;
	}

	public bool RecordStart(bool isHost, SteamRoundContext context)
	{
		if (!isHost || context.RoundId == Guid.Empty || recordedRounds.Contains(context.RoundId) || startedRounds.ContainsKey(context.RoundId))
		{
			return false;
		}
		startedRounds.Add(context.RoundId, context);
		return true;
	}

	public bool Record(bool isHost, SteamRoundContext context, SteamMatchOutcome outcome)
	{
		if (!isHost || context.RoundId == Guid.Empty)
		{
			return false;
		}
		if (startedRounds.TryGetValue(context.RoundId, out var value))
		{
			context = value;
		}
		int num;
		switch (outcome)
		{
		case SteamMatchOutcome.TeacherTimeout:
			num = 0;
			break;
		case SteamMatchOutcome.TeacherCatch:
			num = 1;
			break;
		case SteamMatchOutcome.StudentTrick:
			num = 2;
			break;
		default:
			return false;
		}
		if (!recordedRounds.Add(context.RoundId))
		{
			return false;
		}
		string text = OutcomeSuffixes[num];
		counters["v2_" + (context.IsCustom ? "custom" : "standard") + "_" + text].Pending++;
		if (!context.IsCustom)
		{
			if (context.StartingPlayers >= 1 && context.StartingPlayers <= 8)
			{
				Dictionary<string, Counter> dictionary = counters;
				int startingPlayers = context.StartingPlayers;
				dictionary["v2_std_p" + startingPlayers + "_" + text].Pending++;
			}
			string text2 = ((context.Teacher == SteamTelemetryTeacher.Male) ? "male" : ((context.Teacher == SteamTelemetryTeacher.Female) ? "female" : null));
			if (text2 != null && context.Floor >= 1 && context.Floor <= 15)
			{
				Dictionary<string, Counter> dictionary2 = counters;
				string[] obj = new string[6] { "v2_std_t", text2, "_f", null, null, null };
				int startingPlayers = context.Floor;
				obj[3] = startingPlayers.ToString("D2", CultureInfo.InvariantCulture);
				obj[4] = "_";
				obj[5] = text;
				dictionary2[string.Concat(obj)].Pending++;
			}
		}
		if (context.PrivateRoom.HasValue)
		{
			counters[context.PrivateRoom.Value ? "v2_private_matches_completed_total" : "v2_public_matches_completed_total"].Pending++;
		}
		if (context.IsLan)
		{
			counters["v2_lan_matches_completed_total"].Pending++;
		}
		return true;
	}

	public bool Apply(Func<string, int?> read, Func<string, int, bool> write)
	{
		errors.Clear();
		bool flag = false;
		foreach (KeyValuePair<string, Counter> counter in counters)
		{
			Counter value = counter.Value;
			if (value.Pending == 0L && !value.Dirty)
			{
				continue;
			}
			int? num = read(counter.Key);
			if (!num.HasValue || num.Value < 0)
			{
				errors[counter.Key] = "个人累计值读取失败或无效，保留事件；检查当前 App 的已发布配置";
				continue;
			}
			int num2 = Math.Max(value.Target ?? num.Value, num.Value);
			if (value.Pending > int.MaxValue - num2)
			{
				errors[counter.Key] = "累计值将超过 INT 上限，保留事件，不溢出也不截断";
				continue;
			}
			int num3 = num2 + (int)value.Pending;
			if (!write(counter.Key, num3))
			{
				errors[counter.Key] = "SetStat 失败，保留待处理事件和累计目标";
				continue;
			}
			flag |= value.Pending > 0 || value.Target != num3;
			value.Pending = 0L;
			value.Target = num3;
			value.Dirty = true;
		}
		return flag;
	}

	public Dictionary<string, int> CaptureUpload()
	{
		Dictionary<string, int> dictionary = new Dictionary<string, int>();
		foreach (KeyValuePair<string, Counter> counter in counters)
		{
			if (counter.Value.Dirty && counter.Value.Target.HasValue)
			{
				dictionary.Add(counter.Key, counter.Value.Target.Value);
			}
		}
		return dictionary;
	}

	public void ConfirmUpload(Dictionary<string, int> batch)
	{
		foreach (KeyValuePair<string, int> item in batch)
		{
			Counter counter = counters[item.Key];
			if (counter.Target == item.Value)
			{
				counter.Dirty = false;
			}
		}
	}

	public bool MatchesUpload(Dictionary<string, int> batch)
	{
		Dictionary<string, int> dictionary = CaptureUpload();
		if (dictionary.Count != batch.Count)
		{
			return false;
		}
		foreach (KeyValuePair<string, int> item in dictionary)
		{
			if (!batch.TryGetValue(item.Key, out var value) || value != item.Value)
			{
				return false;
			}
		}
		return true;
	}
}
