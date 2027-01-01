using System;
using Mirror;
using UnityEngine;

public class FsmComponent : UnitComponent, IFsmComponent, IUnitComponent, IComponent, IRecycle, IDisposable
{
	private FSMBase<Unit> fsm;

	private RoleData _roleData;

	public override void Init(Unit owner)
	{
		base.Init(owner);
		_roleData = owner.GetData<RoleData>();
		fsm = new FSMBase<Unit>(base.owner);
		fsm.AddState(new UnitStatePlayerIdle(0));
		fsm.AddState(new UnitStatePlayerMove(1));
		fsm.AddState(new UnitStateStudentBed(107));
		fsm.AddState(new UnitStateStudentSit(100));
		fsm.AddState(new UnitStateStudentBeCatched(102));
		fsm.AddState(new UnitStateStudentBeWatched(105));
		fsm.AddState(new UnitStateStudentPunished(103));
		fsm.AddState(new UnitStateStudentExercise(106));
		fsm.AddState(new UnitStateTeacherWatch(203));
		fsm.AddState(new UnitStateTeacherCatch(202));
		if (owner.UnitSubType == EUnitSubType.Student_NPC)
		{
			fsm.InitState(0);
		}
		else
		{
			ChangeState(owner.GetData<RoleData>().NetData.UnitCurState);
		}
	}

	public override void OnActive()
	{
		base.OnActive();
	}

	public override void OnPassive()
	{
		base.OnPassive();
		fsm = null;
	}

	public override void OnUpdate(float iDt)
	{
		base.OnUpdate(iDt);
		if (fsm != null)
		{
			fsm.Update(iDt);
		}
	}

	public override void OnFixedUpdate(float iDt)
	{
		base.OnFixedUpdate(iDt);
		if (fsm != null)
		{
			fsm.FixedUpdate(iDt);
		}
	}

	public bool ChangeState(EUnitFsmStateType stateType, FSMChangeStateParam param = default(FSMChangeStateParam))
	{
		return ChangeState((int)stateType, param);
	}

	public bool ChangeState(int state, FSMChangeStateParam param = default(FSMChangeStateParam))
	{
		int curStateID = fsm.CurStateID;
		if (fsm.ChangeState(state, param))
		{
			_roleData.NetData.UnitCurState = state;
			base.owner.GetComponent<StudentExpressionComponent>()?.OnMainStateChanged(curStateID, state);
			base.owner.GetComponent<StudentCrawlComponent>()?.OnMainStateChanged(state);
			base.owner.GetComponent<CameraComponent>()?.RefreshCameraPos();
			if (base.owner.isLocal && IsStateNeedSync(state))
			{
				UnitStateMessageRequest_C2S message = new UnitStateMessageRequest_C2S
				{
					UnitUID = base.owner.UID,
					StateID = state,
					FSMChangeStateParam = param
				};
				if (MonoSingletonT<NetManager>.Instance.IsHost())
				{
					UnitStateMessageResponse_S2C message2 = new UnitStateMessageResponse_S2C
					{
						UnitUID = base.owner.UID,
						StateID = state,
						FSMChangeStateParam = param
					};
					MonoSingletonT<RoomManager>.Instance.BroadcastToAllExceptHost(message2);
				}
				else
				{
					MonoSingletonT<RoomManager>.Instance.SendToServer(message);
				}
			}
			return true;
		}
		return false;
	}

	public bool IsStateNeedSync(int state)
	{
		return true;
	}

	public bool ChangeStateNet(int state, FSMChangeStateParam param = default(FSMChangeStateParam))
	{
		int curStateID = fsm.CurStateID;
		if (!fsm.ChangeState(state, param))
		{
			return false;
		}
		_roleData.NetData.UnitCurState = state;
		base.owner.GetComponent<StudentExpressionComponent>()?.OnMainStateChanged(curStateID, state);
		base.owner.GetComponent<StudentCrawlComponent>()?.OnMainStateChanged(state);
		base.owner.GetComponent<CameraComponent>()?.RefreshCameraPos();
		return true;
	}

	public int CurState()
	{
		if (fsm == null)
		{
			return 0;
		}
		return fsm.CurStateID;
	}

	public int PreState()
	{
		if (fsm == null)
		{
			return 0;
		}
		return fsm.PreStateID;
	}

	public void ForceExitState()
	{
		if (fsm != null)
		{
			FSMStateBase<Unit> currentState = fsm.GetCurrentState();
			if (currentState != null && currentState.IsActive())
			{
				int stateID = currentState.StateID;
				fsm.GetCurrentState().OnExit(0);
				fsm.InitState(0);
				_roleData.NetData.UnitCurState = 0;
				base.owner.GetComponent<StudentExpressionComponent>()?.OnMainStateChanged(stateID, 0);
				base.owner.GetComponent<CameraComponent>()?.RefreshCameraPos();
			}
		}
	}

	public void ResetFsm()
	{
		base.owner.GetComponent<StudentExpressionComponent>()?.InterruptForStateChange();
		base.owner.GetComponent<StudentCrawlComponent>()?.ApplyCrawling(crawling: false);
		fsm.GetCurrentState().OnExit(0);
	}

	public void RefreshState()
	{
		fsm.GetCurrentState().RefreshState();
	}

	public void ForceRestoreState(int state, FSMChangeStateParam param = default(FSMChangeStateParam))
	{
		if (fsm != null)
		{
			int curStateID = fsm.CurStateID;
			if (fsm.GetCurrentState() != null && fsm.GetCurrentState().IsActive())
			{
				fsm.GetCurrentState().OnExit(state);
			}
			fsm.InitState(state, param);
			_roleData.NetData.UnitCurState = state;
			base.owner.GetComponent<StudentExpressionComponent>()?.OnMainStateChanged(curStateID, state);
			base.owner.GetComponent<StudentCrawlComponent>()?.OnMainStateChanged(state);
			base.owner.GetComponent<CameraComponent>()?.RefreshCameraPos();
		}
	}

	public bool ForceChangeStateAndSync(EUnitFsmStateType stateType, FSMChangeStateParam param = default(FSMChangeStateParam))
	{
		if (fsm == null || MonoSingletonT<NetManager>.Instance == null || !MonoSingletonT<NetManager>.Instance.IsHost())
		{
			return false;
		}
		ForceRestoreState((int)stateType, param);
		UnitStateMessageRequest_C2S request = new UnitStateMessageRequest_C2S
		{
			UnitUID = base.owner.UID,
			StateID = (int)stateType,
			FSMChangeStateParam = param,
			forceOnLocal = true
		};
		NetworkConnectionToClient connectByPlayerUID = MonoSingletonT<RoomManager>.Instance.GetConnectByPlayerUID(MonoSingletonT<UnitManager>.Instance.localPlayerUID);
		MonoSingletonT<RoomManager>.Instance.GetUnitMessageHandler().OnUnitStateMessageRequest(connectByPlayerUID, request);
		return true;
	}

	public void ChangeStateToMove(Vector3 pos)
	{
		ChangeState(1, new FSMChangeStateParam
		{
			vec3Val1 = pos
		});
	}
}
