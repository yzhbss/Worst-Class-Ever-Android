using cfg;

public sealed class InvisibilityPotionComponent : StudentPotionComponent
{
	public const int ItemID = 6101;

	protected override void RequestDrink(ulong itemUID)
	{
		MonoSingletonT<RoomManager>.Instance.SendToServer(new DrinkInvisibilityPotion_C2S
		{
			ItemUID = itemUID
		});
	}

	protected override void ApplyEffect(Unit user)
	{
		user.GetComponent<PlayerInvisibilityComponent>()?.DrinkPotion(Tables.TbItem.Get(base.owner.ID).BuffDuration);
	}
}
