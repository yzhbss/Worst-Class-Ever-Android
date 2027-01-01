using System;
using cfg;

public static class StudentNumBalanceConfig
{
	private static TbStudentNumBalance cachedTable;

	private static int cachedCount;

	private static StudentNumBalance cachedRow;

	public static StudentNumBalance GetForStudentCount(int studentCount)
	{
		if (studentCount <= 0)
		{
			return null;
		}
		TbStudentNumBalance tbStudentNumBalance = Tables.TbStudentNumBalance;
		if (tbStudentNumBalance == null)
		{
			throw new InvalidOperationException("StudentNumBalance JSON table has not been loaded.");
		}
		if (cachedTable == tbStudentNumBalance && cachedCount == studentCount)
		{
			return cachedRow;
		}
		StudentNumBalance studentNumBalance = null;
		foreach (StudentNumBalance data in tbStudentNumBalance.DataList)
		{
			if (data.Id > 0 && data.Id <= studentCount && (studentNumBalance == null || data.Id > studentNumBalance.Id))
			{
				studentNumBalance = data;
			}
		}
		if (studentNumBalance == null)
		{
			throw new InvalidOperationException($"StudentNumBalance has no row for student count {studentCount}.");
		}
		cachedTable = tbStudentNumBalance;
		cachedCount = studentCount;
		return cachedRow = studentNumBalance;
	}

	public static float GetStudentTargetScore(int studentCount)
	{
		return (GetForStudentCount(studentCount)?.StudentTargetScore ?? 0f) * GetRoomMultiplier(ERoomRuleId.ClassWZDDD);
	}

	public static int GetStudentCaptureEnergyReward(int studentCount)
	{
		return GetForStudentCount(studentCount)?.StudentCaptureEnergyReward ?? 0;
	}

	public static float GetTeacherAttackStunDuration()
	{
		float teacherAttackStunDuration = GetForStudentCount(Math.Max(1, MonoSingletonT<UnitManager>.Instance.StudentCount)).TeacherAttackStunDuration;
		return Math.Max(0f, teacherAttackStunDuration) * GetRoomMultiplier(ERoomRuleId.TeacherFBXYSJ);
	}

	public static float GetItemWeightMultiplier(int studentCount)
	{
		float val = GetForStudentCount(studentCount)?.ItemWeightPercent ?? 100f;
		return Math.Max(0f, val) / 100f;
	}

	public static float GetItemRefillCooldownSeconds(int studentCount)
	{
		if (studentCount <= 0)
		{
			return 0f;
		}
		float val = GetForStudentCount(studentCount)?.ItemRefillCooldownSeconds ?? ConfigManager.GameSetting.ItemWeightRefillCooldownSeconds.GetValueOrDefault();
		return Math.Max(0f, val);
	}

	public static float GetRecentRescueExtraTime(int studentCount)
	{
		return Math.Max(0f, GetForStudentCount(studentCount)?.RecentRescueExtraTime ?? 0f);
	}

	public static float GetTeacherEnergyDrainPerTick()
	{
		float val = GetForStudentCount(MonoSingletonT<UnitManager>.Instance.StudentCount)?.TeacherEnergyDrainPerTick ?? 0f;
		return Math.Max(0f, val) * GetRoomMultiplier(ERoomRuleId.TeacherTLXJSD);
	}

	public static float GetBlackboardEnergyRecoveryPerTick()
	{
		float blackboardEnergyRecoveryPerTick = GetForStudentCount(Math.Max(1, MonoSingletonT<UnitManager>.Instance.StudentCount)).BlackboardEnergyRecoveryPerTick;
		return Math.Max(0f, blackboardEnergyRecoveryPerTick) * GetRoomMultiplier(ERoomRuleId.TeacherTLHFSD);
	}

	public static float GetBlackboardEnergyRecovery()
	{
		return GetForStudentCount(Math.Max(1, MonoSingletonT<UnitManager>.Instance.StudentCount)).BlackboardEnergyRecovery * GetRoomMultiplier(ERoomRuleId.TeacherTLHFSD);
	}

	private static float GetRoomMultiplier(ERoomRuleId ruleId)
	{
		if (!SingletonT<RoomRuleDataManager>.Instance.TryGetRuleData(ruleId, out var ruleData) || ruleData == null)
		{
			return 1f;
		}
		return SingletonT<RoomRuleDataManager>.Instance.GetCurrentFloatValue(ruleId);
	}
}
