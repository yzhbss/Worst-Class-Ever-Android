using System;

public class FSMStateBase<T> : IDisposable
{
	private bool _bActive;

	private int _iStateID;

	public FSMChangeStateParam mParams;

	public int StateID => _iStateID;

	public virtual int Priority => 1;

	public T owner { get; private set; }

	public bool IsActive()
	{
		return _bActive;
	}

	public FSMStateBase(int iStateID)
	{
		_iStateID = iStateID;
		_bActive = false;
	}

	public void SetAgent(T agent)
	{
		owner = agent;
	}

	public virtual void OnActive(int iFromStateID, FSMChangeStateParam param)
	{
		_bActive = true;
		mParams = param;
	}

	public virtual void OnExit(int iToStateID)
	{
		_bActive = false;
	}

	public virtual void Update(float dt)
	{
	}

	public virtual void FixedUpdate(float dt)
	{
	}

	public virtual bool CanChange(int iToStateID)
	{
		return true;
	}

	public void Recycle()
	{
		_bActive = false;
		_iStateID = 0;
	}

	public void Dispose()
	{
	}

	public virtual void RefreshState()
	{
		OnActive(StateID, mParams);
	}
}
