using cfg;

public sealed class ShrinkPotionComponent : StudentPotionComponent
{
	public const int ItemID = 6103;

	protected override void RequestDrink(ulong itemUID)
	{
		MonoSingletonT<RoomManager>.Instance.SendToServer(new DrinkShrinkPotion_C2S
		{
			ItemUID = itemUID
		});
	}

	protected override void ApplyEffect(Unit user)
	{
		user.GetComponent<PlayerShrinkComponent>()?.Drink(Tables.TbItem.Get(base.owner.ID).BuffDuration);
	}
}
