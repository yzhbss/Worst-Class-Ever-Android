using System;
using System.Collections.Generic;

public class UnitComponent : IUnitComponent, IComponent, IRecycle, IDisposable
{
	private static readonly Dictionary<Type, bool> updateOverrides = new Dictionary<Type, bool>();

	private static readonly Dictionary<Type, bool> fixedUpdateOverrides = new Dictionary<Type, bool>();

	private static readonly Dictionary<Type, bool> lateUpdateOverrides = new Dictionary<Type, bool>();

	internal virtual bool ReceivesUpdate
	{
		get
		{
			Type type = GetType();
			if (!updateOverrides.TryGetValue(type, out var value))
			{
				value = new Action<float>(((IUnitComponent)this).OnUpdate).Method.DeclaringType != typeof(UnitComponent);
				updateOverrides.Add(type, value);
			}
			return value;
		}
	}

	internal virtual bool ReceivesFixedUpdate
	{
		get
		{
			Type type = GetType();
			if (!fixedUpdateOverrides.TryGetValue(type, out var value))
			{
				value = new Action<float>(((IUnitComponent)this).OnFixedUpdate).Method.DeclaringType != typeof(UnitComponent);
				fixedUpdateOverrides.Add(type, value);
			}
			return value;
		}
	}

	internal virtual bool ReceivesLateUpdate
	{
		get
		{
			Type type = GetType();
			if (!lateUpdateOverrides.TryGetValue(type, out var value))
			{
				value = new Action<float>(((IUnitComponent)this).OnLateUpdate).Method.DeclaringType != typeof(UnitComponent);
				lateUpdateOverrides.Add(type, value);
			}
			return value;
		}
	}

	protected bool HasInactiveModel
	{
		get
		{
			if (owner?.model != null)
			{
				return !owner.model.gameObject.activeInHierarchy;
			}
			return false;
		}
	}

	internal virtual bool ShouldRunUpdate => true;

	internal virtual bool ShouldRunFixedUpdate => true;

	internal virtual bool ShouldRunLateUpdate => true;

	public Unit owner { get; set; }

	public bool IsActive { get; set; }

	public virtual void Init(Unit owner)
	{
		this.owner = owner;
	}

	public void Wake(bool wake)
	{
		IsActive = wake;
		if (IsActive)
		{
			OnActive();
		}
		else
		{
			OnPassive();
		}
	}

	public virtual void Refresh()
	{
	}

	public virtual void OnActive()
	{
	}

	public virtual void OnPassive()
	{
	}

	public virtual void OnUpdate(float iDt)
	{
	}

	public virtual void OnFixedUpdate(float iDt)
	{
	}

	public virtual void OnLateUpdate(float iDt)
	{
	}

	public virtual void OnBindObj(ObjectModel obj)
	{
	}

	public virtual void OnDisBindObj(ObjectModel obj)
	{
	}

	public void Back()
	{
		ObjectManager.comPools.Push(this);
	}

	public virtual void OnRecycle()
	{
	}

	public void Recycle()
	{
		OnRecycle();
	}

	public void Dispose()
	{
	}

	public virtual void OnResetData()
	{
	}
}
