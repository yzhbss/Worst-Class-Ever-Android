public class AbilityComponent : UnitComponent
{
	private readonly int[] mAbilities = new int[2];

	public override void OnActive()
	{
		base.OnActive();
		ResetAllAbility();
	}

	public override void OnPassive()
	{
		base.OnPassive();
		ClearAllAbility();
	}

	public void ResetAllAbility()
	{
		for (int i = 0; i < 2; i++)
		{
			mAbilities[i] = 1;
		}
	}

	private void ClearAllAbility()
	{
		for (int i = 0; i < 2; i++)
		{
			mAbilities[i] = 1;
		}
	}

	public void SetAbility(EAbilityType abilityType, bool enable)
	{
		if (enable)
		{
			mAbilities[(int)abilityType]++;
		}
		else
		{
			mAbilities[(int)abilityType]--;
		}
	}

	public bool HasAbility(EAbilityType abilityType)
	{
		return mAbilities[(int)abilityType] > 0;
	}
}
