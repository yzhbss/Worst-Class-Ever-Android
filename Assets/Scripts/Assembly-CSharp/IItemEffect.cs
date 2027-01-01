public interface IItemEffect
{
	EItemEffectType EffectType { get; }

	bool CleanRemainTime { get; }

	bool Execute(ItemEffectContext context);

	void Stop(ItemEffectContext context);

	float GetAutoStopDuration(int itemId);
}
