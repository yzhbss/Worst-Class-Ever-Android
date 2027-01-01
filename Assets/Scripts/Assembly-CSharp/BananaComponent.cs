public class BananaComponent : ThrowablePeelFoodComponent
{
	internal const int ItemID = 6020;

	internal override string UseHint
	{
		get
		{
			if (!base.IsPeel)
			{
				return "Unit_Name_CXJ";
			}
			return "Unit_Name_RXJP";
		}
	}

	public override void OnActive()
	{
		base.OnActive();
		SteamAchievementManager.ForgetBananaAchievementOwner(base.owner.UID);
	}

	protected override void OnPlayerSlipped(Unit player)
	{
		MonoSingletonT<SteamAchievementManager>.Instance.RecordServerBananaSlip(base.owner.UID, player.UID);
	}

	public override void OnPassive()
	{
		SteamAchievementManager.ForgetBananaAchievementOwner(base.owner.UID);
		base.OnPassive();
	}
}
