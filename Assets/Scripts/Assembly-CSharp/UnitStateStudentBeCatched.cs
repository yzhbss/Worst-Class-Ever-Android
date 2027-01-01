public class UnitStateStudentBeCatched : FSMStateBase<Unit>
{
	public override int Priority => 45;

	public UnitStateStudentBeCatched(int iStateID)
		: base(iStateID)
	{
	}

	public override void OnActive(int iFromStateID, FSMChangeStateParam param)
	{
		base.OnActive(iFromStateID, param);
		if (base.owner.isLocalPlayer)
		{
			base.owner.GetComponent<TargetComponent>()?.ClearSelection();
		}
		if (!base.owner.isLocal)
		{
			base.owner.GetComponent<SyncTransformComponet>()?.SetStopSyncState(isStop: true);
			base.owner.GetComponent<SyncTransformComponet>()?.SetStopHeadSyncState(isStopHead: true);
		}
		base.owner.GetComponent<AnimationComponent>()?.ClearAllStudentSitAnim();
		base.owner.GetComponent<AnimationComponent>()?.PlayAnim("Caught", ESyncAnimType.Bool, true.ToString());
		_ = base.owner.isLocalPlayer;
	}

	public override void OnExit(int iToStateID)
	{
		base.OnExit(iToStateID);
		base.owner.GetComponent<AnimationComponent>()?.PlayAnim("Caught", ESyncAnimType.Bool, "false");
		if (!base.owner.isLocal)
		{
			if (iToStateID != 103)
			{
				base.owner.GetComponent<SyncTransformComponet>()?.SetStopSyncState(isStop: false);
			}
			base.owner.GetComponent<SyncTransformComponet>()?.SetStopHeadSyncState(isStopHead: false);
		}
		if (iToStateID == 103)
		{
			base.owner.GetComponent<AnimationComponent>()?.PlayAnim("Punished", ESyncAnimType.Bool, true.ToString());
		}
		_ = base.owner.isLocalPlayer;
	}

	public override bool CanChange(int iToStateID)
	{
		if (!base.owner.isLocal)
		{
			return true;
		}
		return false;
	}
}
