using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using UnityEngine;
using cfg;

public class RandomUtil
{
	private static readonly List<int> weightTool = new List<int>();

	private static readonly Dictionary<List<int>, List<int>> configuredTotals = new Dictionary<List<int>, List<int>>();

	private static int GetRandomSeed()
	{
		byte[] array = new byte[4];
		new RNGCryptoServiceProvider().GetBytes(array);
		return BitConverter.ToInt32(array, 0);
	}

	public static bool IsCatchProbably(float value)
	{
		return (float)UnityEngine.Random.Range(0, 100) < value * 100f;
	}

	public static int Range(int min, int max)
	{
		return UnityEngine.Random.Range(min, max);
	}

	public static float Range(float min, float max)
	{
		return UnityEngine.Random.Range(min, max);
	}

	internal static void PrepareFixedWeights(TbRandomPool table)
	{
		configuredTotals.Clear();
		foreach (RandomPool data in table.DataList)
		{
			Prepare(data.Pool, data.Weights);
			Prepare(data.Pool2, data.Weights2);
		}
		static void Prepare(List<int> targets, List<int> weights)
		{
			int num = Math.Min(targets.Count, weights.Count);
			if (num != 0)
			{
				List<int> list = new List<int>(num);
				BuildCumulativeWeights(weights, num, list);
				configuredTotals.Add(weights, list);
			}
		}
	}

	public static List<int> GetRandomWithCfg(int randomID, int multy = 1, System.Random randomer = null, int? weightedTargetId = null, float weightMultiplier = 1f, IReadOnlyDictionary<int, float> weightMultipliers = null)
	{
		RandomPool randomPool = Tables.TbRandomPool.Get(randomID);
		if (randomPool == null)
		{
			return null;
		}
		int count = UnityEngine.Random.Range(randomPool.RewardCountMin, randomPool.RewardCountMax + 1);
		int count2 = UnityEngine.Random.Range(randomPool.RewardCountMin2, randomPool.RewardCountMax2 + 1);
		List<int> list = new List<int>();
		List<int> randomList = GetRandomList(randomPool.Pool, randomPool.Weights, count, multy, randomer, weightedTargetId, weightMultiplier, weightMultipliers);
		List<int> randomList2 = GetRandomList(randomPool.Pool2, randomPool.Weights2, count2, multy, randomer, weightedTargetId, weightMultiplier, weightMultipliers);
		list.AddRange(randomList);
		list.AddRange(randomList2);
		return list;
	}

	public static List<int> GetRandomWithCfgWithCount(int randomID, int rewardCount, int multy = 1, System.Random randomer = null, int? weightedTargetId = null, float weightMultiplier = 1f, IReadOnlyDictionary<int, float> weightMultipliers = null)
	{
		return GetRandomWithCfgWithCount(Tables.TbRandomPool.Get(randomID), rewardCount, multy, randomer, weightedTargetId, weightMultiplier, weightMultipliers);
	}

	public static List<int> GetRandomWithCfgWithCount(RandomPool cfg, int rewardCount, int multy = 1, System.Random randomer = null, int? weightedTargetId = null, float weightMultiplier = 1f, IReadOnlyDictionary<int, float> weightMultipliers = null)
	{
		if (cfg == null)
		{
			return null;
		}
		List<int> list = new List<int>();
		List<int> randomList = GetRandomList(cfg.Pool, cfg.Weights, rewardCount, multy, randomer, weightedTargetId, weightMultiplier, weightMultipliers);
		List<int> randomList2 = GetRandomList(cfg.Pool2, cfg.Weights2, rewardCount, multy, randomer, weightedTargetId, weightMultiplier, weightMultipliers);
		list.AddRange(randomList);
		list.AddRange(randomList2);
		return list;
	}

	public static List<int> GetRandomWithCfgWithCount(int randomID, int rewardCount1, int rewardCount2, int multy = 1, System.Random randomer = null, int? weightedTargetId = null, float weightMultiplier = 1f, IReadOnlyDictionary<int, float> weightMultipliers = null)
	{
		RandomPool randomPool = Tables.TbRandomPool.Get(randomID);
		if (randomPool == null)
		{
			return null;
		}
		List<int> list = new List<int>();
		List<int> randomList = GetRandomList(randomPool.Pool, randomPool.Weights, rewardCount1, multy, randomer, weightedTargetId, weightMultiplier, weightMultipliers);
		List<int> randomList2 = GetRandomList(randomPool.Pool2, randomPool.Weights2, rewardCount2, multy, randomer, weightedTargetId, weightMultiplier, weightMultipliers);
		list.AddRange(randomList);
		list.AddRange(randomList2);
		return list;
	}

	internal static List<int> GetRandomList(List<int> pools, List<int> weights, int count = 1, int multi = 1, System.Random randomer = null, int? weightedTargetId = null, float weightMultiplier = 1f, IReadOnlyDictionary<int, float> weightMultipliers = null)
	{
		if (count != -1 && HasWeightOverrides(pools, weightedTargetId, weightMultiplier, weightMultipliers))
		{
			return GetRandomWeightWithMultipliers(pools, weights, count * multi, randomer, weightedTargetId, weightMultiplier, weightMultipliers);
		}
		if (count != -1 && weights != null && weights.Count > 0)
		{
			if (configuredTotals.TryGetValue(weights, out var value))
			{
				return DrawIntegerWeights(pools, value, count * multi, randomer);
			}
			return GetRandomWeight(pools, weights, count * multi, randomer);
		}
		List<int> list = new List<int>();
		if (weights == null || weights.Count == 0)
		{
			if (!pools.IsNullOrEmpty())
			{
				for (int i = 0; i < count * multi; i++)
				{
					int index = Range(0, pools.Count);
					list.Add(pools[index]);
				}
			}
		}
		else
		{
			int num = Math.Min(pools.Count, weights.Count);
			for (int j = 0; j < num; j++)
			{
				for (int k = 0; k < weights[j] * multi; k++)
				{
					list.Add(pools[j]);
				}
			}
		}
		return list;
	}

	public static List<int> GetRandomWeight(List<int> targets, List<int> weights, int count = 1, System.Random randomer = null)
	{
		if (targets == null || weights == null || count == 0 || targets.Count == 0)
		{
			return new List<int>();
		}
		weightTool.Clear();
		BuildCumulativeWeights(weights, Math.Min(targets.Count, weights.Count), weightTool);
		return DrawIntegerWeights(targets, weightTool, count, randomer);
	}

	private static void BuildCumulativeWeights(List<int> weights, int count, List<int> totals)
	{
		int num = 0;
		for (int i = 0; i < count; i++)
		{
			num += weights[i];
			totals.Add(num);
		}
	}

	private static List<int> DrawIntegerWeights(List<int> targets, List<int> totals, int count, System.Random randomer)
	{
		int num = ((totals.Count != 0) ? totals[totals.Count - 1] : 0);
		List<int> list = new List<int>();
		for (int i = 0; i < count; i++)
		{
			int num2 = 0;
			num2 = randomer?.Next(1, num + 1) ?? Range(1, num + 1);
			for (int j = 0; j < totals.Count; j++)
			{
				if (num2 <= totals[j])
				{
					list.Add(targets[j]);
					break;
				}
			}
		}
		return list;
	}

	private static bool HasWeightOverrides(List<int> targets, int? weightedTargetId, float weightMultiplier, IReadOnlyDictionary<int, float> weightMultipliers)
	{
		if (targets == null)
		{
			return false;
		}
		if (weightedTargetId.HasValue && weightMultiplier != 1f && targets.Contains(weightedTargetId.Value))
		{
			return true;
		}
		if (weightMultipliers != null && weightMultipliers.Count > 0)
		{
			for (int i = 0; i < targets.Count; i++)
			{
				if (weightMultipliers.TryGetValue(targets[i], out var value) && value != 1f)
				{
					return true;
				}
			}
		}
		return false;
	}

	private static double GetEffectiveWeight(int targetId, double originalWeight, int? weightedTargetId, float weightMultiplier, IReadOnlyDictionary<int, float> weightMultipliers)
	{
		float num = 1f;
		if (weightMultipliers != null && weightMultipliers.TryGetValue(targetId, out var value))
		{
			num = value;
		}
		else if (weightedTargetId == targetId)
		{
			num = weightMultiplier;
		}
		if (float.IsNaN(num) || float.IsInfinity(num))
		{
			return 0.0;
		}
		return originalWeight * (double)Math.Max(0f, num);
	}

	private static List<int> GetRandomWeightWithMultipliers(List<int> targets, List<int> weights, int count, System.Random randomer, int? weightedTargetId, float weightMultiplier, IReadOnlyDictionary<int, float> weightMultipliers)
	{
		List<int> list = new List<int>();
		if (count <= 0 || float.IsNaN(weightMultiplier) || float.IsInfinity(weightMultiplier))
		{
			return list;
		}
		bool flag = weights != null && weights.Count > 0;
		int num = (flag ? Math.Min(targets.Count, weights.Count) : targets.Count);
		double num2 = 0.0;
		int num3 = -1;
		for (int i = 0; i < num; i++)
		{
			double effectiveWeight = GetEffectiveWeight(targets[i], flag ? ((double)Math.Max(0, weights[i])) : 1.0, weightedTargetId, weightMultiplier, weightMultipliers);
			if (effectiveWeight > 0.0)
			{
				num2 += effectiveWeight;
				num3 = i;
			}
		}
		if (num3 < 0)
		{
			return list;
		}
		for (int j = 0; j < count; j++)
		{
			double num4 = (randomer?.NextDouble() ?? ((double)UnityEngine.Random.value)) * num2;
			double num5 = 0.0;
			int index = num3;
			for (int k = 0; k < num; k++)
			{
				double effectiveWeight2 = GetEffectiveWeight(targets[k], flag ? ((double)Math.Max(0, weights[k])) : 1.0, weightedTargetId, weightMultiplier, weightMultipliers);
				num5 += effectiveWeight2;
				if (num4 < num5)
				{
					index = k;
					break;
				}
			}
			list.Add(targets[index]);
		}
		return list;
	}

	public static List<int> GetRandomAverage(List<int> targets, int count = 1, System.Random randomer = null)
	{
		if (targets == null || targets.Count == 0 || count <= 0)
		{
			return new List<int>();
		}
		List<int> list = targets.Distinct().ToList();
		count = Math.Min(count, list.Count);
		for (int i = 0; i < count; i++)
		{
			int num = randomer?.Next(i, list.Count) ?? UnityEngine.Random.Range(i, list.Count);
			int index = i;
			List<int> list2 = list;
			int index2 = num;
			int num2 = list[num];
			int num3 = list[i];
			int num4 = (list[index] = num2);
			num4 = (list2[index2] = num3);
		}
		return list.GetRange(0, count);
	}
}
