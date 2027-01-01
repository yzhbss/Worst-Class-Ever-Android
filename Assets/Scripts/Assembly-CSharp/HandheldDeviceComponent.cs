using System;

public abstract class HandheldDeviceComponent : UnitComponent, IStudentItemComponent, IUnitComponent, IComponent, IRecycle, IDisposable
{
	protected virtual string HoldParameter => "HoldFakeBell";

	public abstract void OnItemUseSuccess(Unit user, EStudentItemUseType useType);

	public virtual void OnItemStartUse(Unit user, EStudentItemUseType useType)
	{
	}

	public virtual void OnItemUsing(Unit user, EStudentItemUseType useType)
	{
	}

	public virtual void OnItemStopUse(Unit user, EStudentItemUseType useType)
	{
	}

	public void OnItemBeHeld(Unit user)
	{
		user?.GetComponent<AnimationComponent>()?.PlayHoldItemAnim(base.owner, holding: true, HoldParameter);
	}

	public virtual void OnStopHeld(Unit user)
	{
		user?.GetComponent<AnimationComponent>()?.PlayHoldItemAnim(base.owner, holding: false, HoldParameter);
	}

	public override void OnPassive()
	{
		Unit unit = base.owner.GetComponent<StudentItemComponent>()?.holder;
		if (unit != null && unit.isLocalPlayer && unit.isActived)
		{
			Unit unit2 = unit.GetComponent<StudentItemUseComponent>()?.currentHoldUnit;
			if (unit2 == null || unit2 == base.owner)
			{
				OnStopHeld(unit);
			}
		}
	}
}
