using UnityEngine;
using cfg;

internal static class LevelBalanceConfig
{
	private static LevelBalance GetCurrent()
	{
		return GetForFloor(MonoSingletonT<ClassroomManager>.IsSingletonActive() ? MonoSingletonT<ClassroomManager>.Instance.currentFloor : 2);
	}

	private static LevelBalance GetForFloor(int floorId)
	{
		TbLevelBalance tbLevelBalance = Tables.TbLevelBalance;
		object obj = tbLevelBalance?.GetOrDefault(floorId);
		if (obj == null)
		{
			if (tbLevelBalance == null)
			{
				return null;
			}
			obj = tbLevelBalance.GetOrDefault(2);
		}
		return (LevelBalance)obj;
	}

	private static bool IsFemaleTeacher(Unit teacher)
	{
		if (teacher == null)
		{
			return false;
		}
		return teacher.ID == 1002;
	}

	public static float GetPassiveDrainMultiplier(Unit teacher)
	{
		LevelBalance current = GetCurrent();
		return Mathf.Max(0f, ((!IsFemaleTeacher(teacher)) ? current?.TeacherPassiveDrainMultiplierMale : current?.TeacherPassiveDrainMultiplierFemale) ?? 1f);
	}

	public static float GetSprintDrainPerSecond(Unit teacher, int? floorId = null)
	{
		LevelBalance levelBalance = (floorId.HasValue ? GetForFloor(floorId.Value) : GetCurrent());
		float? obj = ((!IsFemaleTeacher(teacher)) ? levelBalance?.TeacherSprintDrainMultiplierMale : levelBalance?.TeacherSprintDrainMultiplierFemale);
		return ConfigManager.SprintSetting.energyCostPerSecond * Mathf.Max(0f, obj ?? 1f);
	}

	public static float GetBlackboardRecoveryRateMultiplier(Unit teacher)
	{
		LevelBalance current = GetCurrent();
		return Mathf.Max(0f, ((!IsFemaleTeacher(teacher)) ? current?.BlackboardRecoveryRateMultiplierMale : current?.BlackboardRecoveryRateMultiplierFemale) ?? 1f);
	}

	public static float GetSprintSpeedMultiplier(Unit teacher)
	{
		LevelBalance current = GetCurrent();
		return Mathf.Max(0f, ((!IsFemaleTeacher(teacher)) ? current?.TeacherSprintSpeedMultiplierMale : current?.TeacherSprintSpeedMultiplierFemale) ?? 1f);
	}

	public static float GetChalkThrowSpeed(Unit teacher)
	{
		LevelBalance current = GetCurrent();
		return Mathf.Max(1f, ((!IsFemaleTeacher(teacher)) ? current?.ChalkThrowSpeedMale : current?.ChalkThrowSpeedFemale) ?? 16f);
	}

	public static float GetEraserThrowSpeed(Unit teacher)
	{
		LevelBalance current = GetCurrent();
		return Mathf.Max(0.1f, ((!IsFemaleTeacher(teacher)) ? current?.EraserThrowSpeedMale : current?.EraserThrowSpeedFemale) ?? 16f);
	}
}
