using System;

public interface IStudentItemComponent : IUnitComponent, IComponent, IRecycle, IDisposable
{
	void OnItemUseSuccess(Unit user, EStudentItemUseType useType);

	void OnItemUsing(Unit user, EStudentItemUseType useType);

	void OnItemStopUse(Unit user, EStudentItemUseType useType);

	void OnItemStartUse(Unit user, EStudentItemUseType useType);

	void OnItemBeHeld(Unit user);

	void OnStopHeld(Unit user);
}
