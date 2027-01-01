using System;
using UnityEngine;

public class LogicObject : IMonoBehaviour, IEntityUpdate, IEntityFixedUpdate, IEntityLateUpdate, IRecycle, IDisposable
{
	public int ID { get; private set; }

	public ulong UID { get; private set; }

	public bool isLocalPlayer { get; set; }

	public bool isOtherPlayer { get; set; }

	public bool isPlayer { get; set; }

	public bool isLocal { get; private set; }

	public GameObject gameObject
	{
		get
		{
			if (!model)
			{
				return null;
			}
			return model.gameObject;
		}
	}

	public Transform transform
	{
		get
		{
			if (!model)
			{
				return null;
			}
			return model.transform;
		}
	}

	public ObjectModel model { get; private set; }

	public bool isActived { get; private set; }

	public bool backNextFrame { get; private set; }

	public void SetID(int id)
	{
		ID = id;
	}

	public void SetUID(ulong uid)
	{
		UID = uid;
	}

	public void SetIsLocal(bool islocal)
	{
		isLocal = islocal;
	}

	public void SetAwake()
	{
		Initialize();
		SetActive(active: true);
	}

	public void Back()
	{
		SetActive(active: false);
		ObjectManager.objPool.Push(this);
		backNextFrame = false;
	}

	public void BackNextFrame()
	{
		backNextFrame = true;
	}

	public virtual void BindObject(ObjectModel obj)
	{
		model = obj;
		model.PrepareForBind();
		model.gameObject.SetActive(isActived);
		model.OnBind(this);
	}

	public virtual void DisBindObject(ObjectModel obj)
	{
		obj?.OnDisBind();
		MonoSingletonT<UnitManager>.Instance.PushModel(model);
		model = null;
	}

	public void Update(float iDt)
	{
		if (backNextFrame)
		{
			Back();
		}
		OnUpdate(iDt);
	}

	public void FixedUpdate(float iDt)
	{
		if (backNextFrame)
		{
			Back();
		}
		OnFixedUpdate(iDt);
	}

	public void LateUpdate(float iDt)
	{
		OnLateUpdate(iDt);
	}

	public void SetActive(bool active)
	{
		isActived = active;
		gameObject?.SetActive(active);
		if (active)
		{
			OnActive();
		}
		else
		{
			OnPassive();
		}
	}

	protected virtual void Initialize()
	{
	}

	protected virtual void OnActive()
	{
	}

	protected virtual void OnPassive()
	{
	}

	protected virtual void OnRecycle()
	{
		isPlayer = false;
		isLocalPlayer = false;
		isOtherPlayer = false;
		isLocal = false;
		ID = 0;
		UID = 0uL;
	}

	protected virtual void OnUpdate(float iDt)
	{
	}

	protected virtual void OnFixedUpdate(float iDt)
	{
	}

	protected virtual void OnLateUpdate(float iDt)
	{
	}

	protected virtual void OnDestroy()
	{
	}

	public void Dispose()
	{
	}

	public void Recycle()
	{
		OnRecycle();
	}
}
