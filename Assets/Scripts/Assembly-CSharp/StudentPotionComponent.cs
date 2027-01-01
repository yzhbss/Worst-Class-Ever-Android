public abstract class StudentPotionComponent : UnitComponent
{
	internal const AudioEvents EffectSound = AudioEvents.sfx_InvisibilityPotion_sfx;

	private bool consumed;

	public override void OnActive()
	{
		base.OnActive();
		consumed = false;
	}

	internal void OnDrinkFinished(Unit user)
	{
		if (NetRuntime.IsAuthority)
		{
			DrinkIfHeldBy(user);
		}
		else if (user != null && user.isLocalPlayer)
		{
			RequestDrink(base.owner.UID);
		}
	}

	internal void DrinkIfHeldBy(Unit user)
	{
		if (!consumed && base.owner.isActived && !base.owner.IsDead && user != null && user.isActived && !user.IsDead && user.isPlayer && user.IsStudent && !user.IsStun && !user.IsControllingRemoteDevice)
		{
			MountingPointDataNet mountingPointNet = base.owner.GetData<RoleData>().NetData.MountingPointNet;
			if (mountingPointNet.HaveValue && mountingPointNet.MountingUID == user.UID && mountingPointNet.MountingPoint == EUnitPartType.HandPosition)
			{
				consumed = true;
				ApplyEffect(user);
			}
		}
	}

	protected abstract void RequestDrink(ulong itemUID);

	protected abstract void ApplyEffect(Unit user);
}
