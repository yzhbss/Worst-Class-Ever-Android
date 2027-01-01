using System;

public interface IMouthItemUseSettings : IUnitComponent, IComponent, IRecycle, IDisposable
{
	bool KeepProgressOnStop { get; }

	float GetUseDuration(EStudentItemUseType useType);
}
