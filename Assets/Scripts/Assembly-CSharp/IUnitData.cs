using System;

public class IUnitData : IData, IRecycle, IDisposable
{
	public void Back()
	{
		ObjectManager.comPools.Push(this);
	}

	public void Recycle()
	{
		OnRecycle();
	}

	protected virtual void OnRecycle()
	{
	}

	public void Dispose()
	{
	}
}
