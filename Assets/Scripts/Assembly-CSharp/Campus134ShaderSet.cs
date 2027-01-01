using System;
using UnityEngine;

public sealed class Campus134ShaderSet : ScriptableObject
{
	[Serializable]
	public sealed class Tier
	{
		public ShaderVariantCollection common;

		public ShaderVariantCollection single;

		public ShaderVariantCollection cascaded;

		public ShaderVariantCollection Shadow(bool useCascades)
		{
			if (!useCascades)
			{
				return single;
			}
			return cascaded;
		}
	}

	public const string Resource = "Campus134/ElevatorShaders";

	public const int TierCount = 3;

	public Tier[] groups;

	public ShaderVariantCollection prioritySingle;

	public ShaderVariantCollection priorityCascaded;

	public ShaderVariantCollection Priority(bool useCascades)
	{
		if (!useCascades)
		{
			return prioritySingle;
		}
		return priorityCascaded;
	}

	public int Count(int tier, bool useCascades)
	{
		Tier tier2 = groups[tier];
		return tier2.common.variantCount + tier2.Shadow(useCascades).variantCount + ((tier == 0) ? Priority(useCascades).variantCount : 0);
	}
}
