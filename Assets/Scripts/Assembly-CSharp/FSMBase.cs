using System.Collections.Generic;

public class FSMBase<T>
{
	private FSMStateBase<T> _curState;

	protected Dictionary<int, FSMStateBase<T>> _dicStates = new Dictionary<int, FSMStateBase<T>>();

	public Dictionary<int, List<int>> _listStateRelation = new Dictionary<int, List<int>>();

	public int PreStateID { get; private set; }

	public int CurStateID
	{
		get
		{
			if (_curState != null)
			{
				return _curState.StateID;
			}
			return -1;
		}
	}

	public T mAgent { get; private set; }

	public FSMStateBase<T> GetCurrentState()
	{
		return _curState;
	}

	public FSMBase(T agent)
	{
		mAgent = agent;
	}

	public void SetAgent(T agent)
	{
		mAgent = agent;
	}

	public void ClearAgent()
	{
		mAgent = default;
	}

	public void ClearState()
	{
		PreStateID = 0;
		foreach (FSMStateBase<T> value in _dicStates.Values)
		{
			value.Dispose();
		}
		_dicStates.Clear();
	}

	public FSMStateBase<T> GetState(int iStateID)
	{
		FSMStateBase<T> value = null;
		if (!_dicStates.TryGetValue(iStateID, out value))
		{
			DebugUtil.LogE("不包含指定ID的状态。iStateID: " + iStateID);
		}
		return value;
	}

	public void AddState(FSMStateBase<T> state)
	{
		if (!_dicStates.ContainsKey(state.StateID))
		{
			state.SetAgent(mAgent);
			_dicStates.Add(state.StateID, state);
		}
	}

	public void DeleteState(FSMStateBase<T> state)
	{
		if (_dicStates.Remove(state.StateID))
		{
			_dicStates.Remove(state.StateID);
		}
		state.Dispose();
	}

	public void InitState(int stateID, FSMChangeStateParam param = default(FSMChangeStateParam))
	{
		FSMStateBase<T> value = null;
		if (!_dicStates.TryGetValue(stateID, out value))
		{
			DebugUtil.LogE("状态机初始化没有该状态");
			return;
		}
		_curState = value;
		_curState.OnActive(value.StateID, param);
	}

	public void Recycle()
	{
		ClearState();
	}

	public void Dispose()
	{
	}

	public bool ChangeState(int stateID, FSMChangeStateParam param = default(FSMChangeStateParam))
	{
		FSMStateBase<T> value = null;
		if (!_dicStates.TryGetValue(stateID, out value))
		{
			DebugUtil.LogE("状态机没有该状态");
			return false;
		}
		return ChangeState(value, param);
	}

	public bool ChangeState(FSMStateBase<T> state, FSMChangeStateParam param)
	{
		int stateID = state.StateID;
		if (_curState != null)
		{
			if (!_curState.CanChange(stateID) && _curState.Priority > state.Priority)
			{
				return false;
			}
			PreStateID = _curState.StateID;
			_curState.OnExit(stateID);
		}
		_curState = state;
		_curState.OnActive(PreStateID, param);
		return true;
	}

	public virtual void Update(float dt = 0f)
	{
		if (_curState != null)
		{
			_curState.Update(dt);
		}
	}

	public virtual void FixedUpdate(float dt = 0f)
	{
		if (_curState != null)
		{
			_curState.FixedUpdate(dt);
		}
	}
}
