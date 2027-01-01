using System;
using UnityEngine;

public interface IFsmComponent : IUnitComponent, IComponent, IRecycle, IDisposable
{
	bool ChangeState(int state, FSMChangeStateParam param = default(FSMChangeStateParam));

	int CurState();

	int PreState();

	void ResetFsm();

	void ForceExitState();

	void ChangeStateToMove(Vector3 pos);
}
