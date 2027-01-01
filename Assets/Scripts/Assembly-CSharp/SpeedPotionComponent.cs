using cfg;

public sealed class SpeedPotionComponent : StudentPotionComponent
{
	public const int ItemID = 6013;

	protected override void RequestDrink(ulong itemUID)
	{
		MonoSingletonT<RoomManager>.Instance.SendToServer(new DrinkSpeedPotion_C2S
		{
			ItemUID = itemUID
		});
	}

	protected override void ApplyEffect(Unit user)
	{
		Item item = Tables.TbItem.Get(base.owner.ID);
		user.GetComponent<PlayerSpeedBoostComponent>()?.Grant(item.MoveSpeedIncrease, item.BuffDuration);
	}
}
