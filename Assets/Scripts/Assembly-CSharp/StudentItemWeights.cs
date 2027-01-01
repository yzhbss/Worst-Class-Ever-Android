using System;
using System.Collections.Generic;
using UnityEngine;
using cfg;

public static class StudentItemWeights
{
	private static readonly Dictionary<ulong, double> RefillCooldownEndsAt = new Dictionary<ulong, double>();

	private static GameSetting preparedSettings;

	private static HashSet<int> cooldownItemIds;

	private static string progressCurveError;

	internal static event Action<ulong> RefillCooldownStarted;

	internal static bool HasRefillCooldown(ulong playerUID)
	{
		return GetRemainingCooldown(playerUID) > 0.0;
	}

	internal static void PrepareSettings(GameSetting settings)
	{
		if (preparedSettings != settings)
		{
			HashSet<int> hashSet = new HashSet<int>(settings.ItemWeightNormalItemIds);
			hashSet.UnionWith(settings.ItemWeightPowerfulItemIds);
			progressCurveError = ValidateProgressCurve(settings);
			cooldownItemIds = hashSet;
			preparedSettings = settings;
		}
	}

	private static HashSet<int> GetCooldownItemIds()
	{
		PrepareSettings(ConfigManager.GameSetting);
		return cooldownItemIds;
	}

	internal static void ResetRefillCooldown()
	{
		RefillCooldownEndsAt.Clear();
	}

	private static double GetRemainingCooldown(ulong playerUID)
	{
		if (!RefillCooldownEndsAt.TryGetValue(playerUID, out var value))
		{
			return 0.0;
		}
		return Math.Max(0.0, value - Time.realtimeSinceStartupAsDouble);
	}

	private static bool IsCooldownItem(int itemId)
	{
		return GetCooldownItemIds().Contains(itemId);
	}

	internal static void LogRefillCooldownOnUse(ulong playerUID, int itemId)
	{
		if (DebugUtil.IsLogEnabled)
		{
			ClassroomManager instance = MonoSingletonT<ClassroomManager>.Instance;
			float itemRefillCooldownSeconds = StudentNumBalanceConfig.GetItemRefillCooldownSeconds(MonoSingletonT<UnitManager>.Instance.StudentCount);
			if (playerUID != 0L && instance.curState == EClassroomState.Classing && !(itemRefillCooldownSeconds <= 0f))
			{
				DebugUtil.LogI($"[道具CD] 玩家 {playerUID} 消耗物品 {itemId}，补货判定前剩余 {GetRemainingCooldown(playerUID):F3}s / {itemRefillCooldownSeconds:F3}s");
			}
		}
	}

	internal static bool CanSpawnRefillItem(ulong cooldownPlayerUID, int itemId)
	{
		if (cooldownPlayerUID != 0L && IsCooldownItem(itemId))
		{
			return GetRemainingCooldown(cooldownPlayerUID) <= 0.0;
		}
		return true;
	}

	private static bool IsFoodRefillItem(int itemId)
	{
		if (IsCooldownItem(itemId))
		{
			return false;
		}
		cfg.Unit orDefault = Tables.TbUnit.GetOrDefault(itemId);
		if (orDefault != null)
		{
			EUnitSubType subType = (EUnitSubType)orDefault.SubType;
			return subType == EUnitSubType.Food || subType == EUnitSubType.BubbleGum || subType == EUnitSubType.HotPotIngredient || subType == EUnitSubType.HotPotPlate || subType == EUnitSubType.ToiletFood;
		}
		return false;
	}

	internal static bool CanSpawnFoodRefillItem(ulong playerUID, int itemId)
	{
		if (!(GetRemainingCooldown(playerUID) <= 0.0))
		{
			return IsFoodRefillItem(itemId);
		}
		return true;
	}

	internal static IReadOnlyDictionary<int, float> GetFoodRefillMultipliers(RandomPool pool, ulong playerUID, IReadOnlyDictionary<int, float> weights = null)
	{
		if (pool == null || GetRemainingCooldown(playerUID) <= 0.0)
		{
			return weights;
		}
		Dictionary<int, float> filtered = new Dictionary<int, float>();
		if (weights != null)
		{
			foreach (KeyValuePair<int, float> weight in weights)
			{
				filtered.Add(weight.Key, weight.Value);
			}
		}
		Filter(pool.Pool);
		Filter(pool.Pool2);
		return filtered;
		void Filter(List<int> items)
		{
			foreach (int item in items)
			{
				if (!IsFoodRefillItem(item))
				{
					filtered[item] = 0f;
				}
			}
		}
	}

	internal static void OnRefillItemSpawned(ulong cooldownPlayerUID, int itemId)
	{
		RefreshRefillCooldown(cooldownPlayerUID, itemId, "生成");
	}

	internal static void OnRefillItemConsumed(ulong playerUID, int itemId)
	{
		RefreshRefillCooldown(playerUID, itemId, "消耗");
	}

	internal static void RefreshRefillCooldown(ulong playerUID, int itemId, string action, bool allowPrepare = false)
	{
		if (playerUID == 0L || !IsCooldownItem(itemId))
		{
			return;
		}
		ClassroomManager instance = MonoSingletonT<ClassroomManager>.Instance;
		float itemRefillCooldownSeconds = StudentNumBalanceConfig.GetItemRefillCooldownSeconds(MonoSingletonT<UnitManager>.Instance.StudentCount);
		if (!(itemRefillCooldownSeconds <= 0f) && (instance.curState == EClassroomState.Classing || (allowPrepare && instance.curState == EClassroomState.Prepare)))
		{
			RefillCooldownEndsAt[playerUID] = Time.realtimeSinceStartupAsDouble + (double)itemRefillCooldownSeconds;
			RefillCooldownStarted?.Invoke(playerUID);
			if (DebugUtil.IsLogEnabled)
			{
				DebugUtil.LogI($"[道具CD] 玩家 {playerUID} {action}道具 {itemId}，开始 {itemRefillCooldownSeconds:F3}s 冷却");
			}
		}
	}

	internal static IReadOnlyDictionary<int, float> GetRefillMultipliers(RandomPool pool, ulong playerUID, out ulong cooldownPlayerUID)
	{
		cooldownPlayerUID = 0uL;
		IReadOnlyDictionary<int, float> currentMultipliers = GetCurrentMultipliers();
		ClassroomManager instance = MonoSingletonT<ClassroomManager>.Instance;
		float itemRefillCooldownSeconds = StudentNumBalanceConfig.GetItemRefillCooldownSeconds(MonoSingletonT<UnitManager>.Instance.StudentCount);
		if (pool == null || playerUID == 0L || instance.curState != EClassroomState.Classing || itemRefillCooldownSeconds <= 0f)
		{
			return currentMultipliers;
		}
		HashSet<int> hashSet = GetCooldownItemIds();
		bool hasCooldownItem = false;
		bool hasOtherItem = false;
		CheckRefillPool(pool.Pool, pool.Weights, currentMultipliers, hashSet, ref hasCooldownItem, ref hasOtherItem);
		CheckRefillPool(pool.Pool2, pool.Weights2, currentMultipliers, hashSet, ref hasCooldownItem, ref hasOtherItem);
		if (!hasCooldownItem || !hasOtherItem)
		{
			return currentMultipliers;
		}
		cooldownPlayerUID = playerUID;
		double remainingCooldown = GetRemainingCooldown(playerUID);
		if (remainingCooldown <= 0.0)
		{
			if (DebugUtil.IsLogEnabled)
			{
				DebugUtil.LogI($"[道具CD] 玩家 {playerUID}，补货池 {pool.Id}，允许抽取道具");
			}
			return currentMultipliers;
		}
		if (DebugUtil.IsLogEnabled)
		{
			DebugUtil.LogI($"[道具CD] 玩家 {playerUID}，补货池 {pool.Id}，道具权重归零，剩余 {remainingCooldown:F3}s / {itemRefillCooldownSeconds:F3}s");
		}
		Dictionary<int, float> dictionary = new Dictionary<int, float>();
		if (currentMultipliers != null)
		{
			foreach (KeyValuePair<int, float> item in currentMultipliers)
			{
				dictionary.Add(item.Key, item.Value);
			}
		}
		foreach (int item2 in hashSet)
		{
			dictionary[item2] = 0f;
		}
		return dictionary;
	}

	private static void CheckRefillPool(List<int> items, List<int> baseWeights, IReadOnlyDictionary<int, float> multipliers, HashSet<int> cooldownItems, ref bool hasCooldownItem, ref bool hasOtherItem)
	{
		if (items == null)
		{
			return;
		}
		bool flag = baseWeights != null && baseWeights.Count > 0;
		for (int i = 0; i < items.Count; i++)
		{
			if (hasCooldownItem & hasOtherItem)
			{
				break;
			}
			if (flag && (i >= baseWeights.Count || baseWeights[i] <= 0))
			{
				continue;
			}
			int num = items[i];
			if (multipliers == null || !multipliers.TryGetValue(num, out var value) || !(value <= 0f))
			{
				if (cooldownItems.Contains(num))
				{
					hasCooldownItem = true;
				}
				else
				{
					hasOtherItem = true;
				}
			}
		}
	}

	public static float CalculateProgressGap(float remainingTime, float duration, float score, float targetScore, int caughtStudentCount, int studentCount)
	{
		if (duration <= 0f || targetScore <= 0f)
		{
			return 0f;
		}
		float num = Mathf.Clamp(duration - remainingTime, 0f, duration);
		float num2 = Mathf.Clamp01(score / targetScore);
		float num3 = num / duration - num2;
		if (num3 < 0f || studentCount <= 0)
		{
			return num3;
		}
		float num4 = Mathf.Clamp01((float)caughtStudentCount / (float)studentCount);
		float itemWeightCaptureTimeConstant = ConfigManager.GameSetting.ItemWeightCaptureTimeConstant;
		if (itemWeightCaptureTimeConstant <= 0f)
		{
			throw new InvalidOperationException("GameSetting.itemWeight_captureTimeConstant must be positive.");
		}
		float num5 = 1f - Mathf.Exp((0f - num) / itemWeightCaptureTimeConstant);
		float b = Mathf.Max(0f, num4 - num5) * (1f - num2);
		return Mathf.Max(num3, b);
	}

	private static string ValidateProgressCurve(GameSetting settings)
	{
		List<float> itemWeightProgressGapPoints = settings.ItemWeightProgressGapPoints;
		List<float> itemWeightProgressMultipliers = settings.ItemWeightProgressMultipliers;
		if (itemWeightProgressGapPoints.Count == 0 || itemWeightProgressGapPoints.Count != itemWeightProgressMultipliers.Count)
		{
			return "GameSetting item weight curve arrays must be nonempty and equal in length.";
		}
		for (int i = 0; i < itemWeightProgressGapPoints.Count; i++)
		{
			if (itemWeightProgressMultipliers[i] < 0f || (i > 0 && itemWeightProgressGapPoints[i] <= itemWeightProgressGapPoints[i - 1]))
			{
				return "GameSetting item weight curve requires increasing points and nonnegative multipliers.";
			}
		}
		return null;
	}

	internal static float CalculateProgressMultiplier(float gap)
	{
		GameSetting gameSetting = ConfigManager.GameSetting;
		PrepareSettings(gameSetting);
		if (progressCurveError != null)
		{
			throw new InvalidOperationException(progressCurveError);
		}
		List<float> itemWeightProgressGapPoints = gameSetting.ItemWeightProgressGapPoints;
		List<float> itemWeightProgressMultipliers = gameSetting.ItemWeightProgressMultipliers;
		if (gap <= itemWeightProgressGapPoints[0])
		{
			return itemWeightProgressMultipliers[0];
		}
		for (int i = 1; i < itemWeightProgressGapPoints.Count; i++)
		{
			if (gap <= itemWeightProgressGapPoints[i])
			{
				float t = (gap - itemWeightProgressGapPoints[i - 1]) / (itemWeightProgressGapPoints[i] - itemWeightProgressGapPoints[i - 1]);
				return Mathf.Lerp(itemWeightProgressMultipliers[i - 1], itemWeightProgressMultipliers[i], t);
			}
		}
		return itemWeightProgressMultipliers[itemWeightProgressMultipliers.Count - 1];
	}

	public static IReadOnlyDictionary<int, float> GetCurrentMultipliers()
	{
		return GetCurrentMultipliers(includePrepare: false);
	}

	internal static IReadOnlyDictionary<int, float> GetCurrentMultipliers(bool includePrepare)
	{
		IReadOnlyDictionary<int, float> itemWeightMultipliers = SingletonT<RoomRuleDataManager>.Instance.ItemWeightMultipliers;
		if (!Application.isPlaying)
		{
			return itemWeightMultipliers;
		}
		ClassroomManager instance = MonoSingletonT<ClassroomManager>.Instance;
		bool flag = instance.curState == EClassroomState.Classing && instance.ClassDuration > 0f && instance.StudentTargetScore > 0f;
		if (!flag && (!includePrepare || instance.curState != EClassroomState.Prepare))
		{
			return itemWeightMultipliers;
		}
		int studentCount = MonoSingletonT<UnitManager>.Instance.StudentCount;
		float num = 0f;
		if (flag)
		{
			num = CalculateProgressGap(instance.classTimeCount, instance.ClassDuration, instance.currentTrickCount, instance.StudentTargetScore, instance.catchedPlayerList.Count, studentCount);
		}
		float itemWeightMultiplier = StudentNumBalanceConfig.GetItemWeightMultiplier(studentCount);
		if (num == 0f && itemWeightMultiplier == 1f)
		{
			return itemWeightMultipliers;
		}
		Dictionary<int, float> dictionary = new Dictionary<int, float>();
		if (itemWeightMultipliers != null)
		{
			foreach (KeyValuePair<int, float> item in itemWeightMultipliers)
			{
				dictionary.Add(item.Key, item.Value);
			}
		}
		float num2 = CalculateProgressMultiplier(num) * itemWeightMultiplier;
		foreach (int cooldownItemId in cooldownItemIds)
		{
			dictionary[cooldownItemId] = (dictionary.TryGetValue(cooldownItemId, out var value) ? value : 1f) * num2;
		}
		return dictionary;
	}
}
