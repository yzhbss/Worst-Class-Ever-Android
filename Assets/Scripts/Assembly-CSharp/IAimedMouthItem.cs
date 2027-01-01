using System;

public interface IAimedMouthItem : IStudentItemComponent, IUnitComponent, IComponent, IRecycle, IDisposable, IItemMountHandler
{
	bool IsAiming { get; }

	float AimFieldOfView { get; }

	float AimTransitionSpeed { get; }

	void HandleInput(eCmdType command, eClickType click);

	void OnHolderStunned(Unit player);
}
