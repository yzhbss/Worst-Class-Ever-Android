using UnityEngine;

public struct HotPotIngredientNet
{
	public bool Initialized;

	public bool Cooked;

	public bool InPot;

	public bool Consumed;

	public ulong PotUID;

	public ulong HolderUID;

	public ulong SourceDrawerUID;

	public MountingPointDataNet SourceMount;

	public MountingPointDataNet Mount;

	public float CookedSeconds;

	public double CookingStartedAt;

	public Vector3 PotPosition;

	public float MotionTimeOffset;

	public float PotYaw;

	public float RemainingDurability;

	public uint Version;

	public Vector3 WorldScale;
}
