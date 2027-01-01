using System;

public interface IItemMountHandler : IUnitComponent, IComponent, IRecycle, IDisposable
{
	bool CanChangeMount(Unit player, MountingPointDataNet mount);

	void ReconcileMount(MountingPointDataNet mount);
}
