using System;

public interface IHandItemUseSettings : IUnitComponent, IComponent, IRecycle, IDisposable
{
	float GetUseDuration(EStudentItemUseType useType);
}
