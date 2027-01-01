using System;

public interface IItemDurabilityDepletedHandler : IUnitComponent, IComponent, IRecycle, IDisposable
{
	bool OnDurabilityDepleted(Unit user);
}
