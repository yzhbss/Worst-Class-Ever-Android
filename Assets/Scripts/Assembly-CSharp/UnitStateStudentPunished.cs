using System;
using UnityEngine;

public class UnitStateStudentPunished : FSMStateBase<Unit>
{
	private const float PositionCheckInterval = 1f;

	private const float PositionCorrectionDistance = 0.5f;

	private float positionCheckTime;

	public override int Priority => 70;

	internal static void TraceBinding(Unit student, string reason, bool includeStack = false)
	{
		if (PortDllVm.HasHookMethod("TraceBinding")) PortDllVm.PrefixByMethod("TraceBinding", null, new object[] { student, reason, includeStack });
		if (DebugUtil.IsLogEnabled && student != null && student.isPlayer && student.IsStudent)
		{
			MountingPointDataNet mountingPointDataNet = student.GetData<RoleData>()?.NetData.MountingPointNet ?? default(MountingPointDataNet);
			Unit unit = student.GetComponent<BeCatchedComponent>()?.catcher;
			DebugUtil.LogI($"[PillarTrace] frame={Time.frameCount} time={Time.realtimeSinceStartup:F3} " + $"host={NetRuntime.IsServer} local={student.isLocal} student={student.UID} " + $"state={student.CurState()} release={student.releaseFromPillar} catcher={unit?.UID ?? 0} " + $"mount={mountingPointDataNet.MountingUID} part={mountingPointDataNet.MountingPoint} " + "class=" + (MonoSingletonT<ClassroomManager>.IsSingletonActive() ? MonoSingletonT<ClassroomManager>.Instance.curState.ToString() : "none") + " event=" + reason + (includeStack ? ("\n" + Environment.StackTrace) : ""));
		}
	
		if (PortDllVm.HasHookMethod("TraceBinding")) PortDllVm.PostfixByMethod("TraceBinding", null, new object[] { student, reason, includeStack }, null);}

	public UnitStateStudentPunished(int iStateID)
		: base(iStateID)
	{
	}

	public override void OnActive(int iFromStateID, FSMChangeStateParam param)
	{
		if (PortDllVm.HasHookMethod("OnActive")) PortDllVm.PrefixByMethod("OnActive", this, new object[] { iFromStateID, param });
		if (DebugUtil.IsLogEnabled)
		{
			TraceBinding(base.owner, $"enter from={iFromStateID}");
		}
		base.OnActive(iFromStateID, param);
		base.owner.NameLabelVisibilityDirty = true;
		if (base.owner.isLocalPlayer)
		{
			base.owner.GetComponent<TargetComponent>()?.ClearSelection();
		}
		positionCheckTime = 0f;
		base.owner.GetComponent<SyncTransformComponet>()?.SetStopSyncState(isStop: true);
		if (!base.owner.isPlayer)
		{
			base.owner.GetComponent<SyncTransformComponet>()?.SetStopHeadSyncState(isStopHead: true);
		}
		MonoSingletonT<ClassroomManager>.Instance.CheckIfAllStudengPunished();
		base.owner.GetComponent<AnimationComponent>()?.PlayAnim("Punished", ESyncAnimType.Bool, true.ToString());
	
		if (PortDllVm.HasHookMethod("OnActive")) PortDllVm.PostfixByMethod("OnActive", this, new object[] { iFromStateID, param }, null);}

	public override void OnExit(int iToStateID)
	{
		if (PortDllVm.HasHookMethod("OnExit")) PortDllVm.PrefixByMethod("OnExit", this, new object[] { iToStateID });
		if (DebugUtil.IsLogEnabled)
		{
			TraceBinding(base.owner, $"exit to={iToStateID}", includeStack: true);
		}
		base.OnExit(iToStateID);
		base.owner.NameLabelVisibilityDirty = true;
		positionCheckTime = 0f;
		base.owner.ClearMountingPos(resetScale: true, sendMsg: false);
		base.owner.releaseFromPillar = false;
		base.owner.GetComponent<AnimationComponent>()?.PlayAnim("Punished", ESyncAnimType.Bool, false.ToString());
		base.owner.GetComponent<SyncTransformComponet>()?.SetStopSyncState(isStop: false);
		if (!base.owner.isPlayer)
		{
			base.owner.GetComponent<SyncTransformComponet>()?.SetStopHeadSyncState(isStopHead: false);
		}
	
		if (PortDllVm.HasHookMethod("OnExit")) PortDllVm.PostfixByMethod("OnExit", this, new object[] { iToStateID }, null);}

	public override void Update(float dt)
	{
		if (PortDllVm.HasHookMethod("Update")) PortDllVm.PrefixByMethod("Update", this, new object[] { dt });
		base.Update(dt);
		if (!IsActive() || base.owner == null || !base.owner.isPlayer || !base.owner.IsStudent || base.owner.isLocalPlayer || base.owner.IsDead || base.owner.transform == null)
		{
			return;
		}
		positionCheckTime += dt;
		if (positionCheckTime < 1f)
		{
			return;
		}
		positionCheckTime = 0f;
		if (base.owner.CurState() != 103 || base.owner.releaseFromPillar)
		{
			return;
		}
		Unit unit = base.owner.GetComponent<BeCatchedComponent>()?.catcher;
		if (unit == null || unit.IsDead || unit.UnitSubType != EUnitSubType.PunishPillar)
		{
			return;
		}
		RoleData data = base.owner.GetData<RoleData>();
		if (data == null)
		{
			return;
		}
		MountingPointDataNet mountingPointNet = data.NetData.MountingPointNet;
		if (mountingPointNet.HaveValue && mountingPointNet.MountingUID == unit.UID && mountingPointNet.MountingPoint == EUnitPartType.Part1 && !mountingPointNet.isSync)
		{
			Transform partRoot = unit.GetPartRoot(EUnitPartType.Part1);
			if (!(partRoot == null) && !(base.owner.transform.parent != partRoot) && !((base.owner.transform.position - partRoot.position).sqrMagnitude <= 0.25f))
			{
				base.owner.GetComponent<SyncTransformComponet>()?.ApplyTransformImmediately(partRoot.position, partRoot.eulerAngles);
			}
		}
	
		if (PortDllVm.HasHookMethod("Update")) PortDllVm.PostfixByMethod("Update", this, new object[] { dt }, null);}

	public override bool CanChange(int iToStateID)
	{
		if (PortDllVm.HasHookMethod("CanChange")) PortDllVm.PrefixByMethod("CanChange", this, new object[] { iToStateID });
		if (!base.owner.isLocal)
		{
			return true;
		}
		return base.owner.releaseFromPillar;
	}
}
