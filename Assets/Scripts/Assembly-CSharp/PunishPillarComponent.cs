using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using Mirror;
using UnityEngine;

public class PunishPillarComponent : UnitComponent, IInterectComponent, IUnitComponent, IComponent, IRecycle, IDisposable
{
	public Unit bindStudent { get; private set; }

	public ulong BoundStudentUID { get; private set; }

	public uint BindingVersion { get; private set; }

	internal bool TryGetPrisoner(Vector3 hitPoint, out Unit student, out Vector3 interactionPoint)
	{
		student = bindStudent;
		return TryGetRescuePoint(student, hitPoint, out interactionPoint);
	}

	internal bool TryGetRescuePoint(Unit student, Vector3 hitPoint, out Vector3 interactionPoint)
	{
		interactionPoint = hitPoint;
		if (student?.transform == null || !student.isActived || student.IsDead || !student.IsStudent || student.CurState() != 103 || base.owner?.transform == null || !base.owner.isActived || base.owner.IsDead)
		{
			return false;
		}
		MountingPointDataNet mountingPointDataNet = student.GetData<RoleData>()?.NetData.MountingPointNet ?? default(MountingPointDataNet);
		if (!mountingPointDataNet.HaveValue || mountingPointDataNet.MountingUID != base.owner.UID || mountingPointDataNet.MountingPoint != EUnitPartType.Part1 || !student.transform.TryGetComponent<CapsuleCollider>(out var component) || !component.enabled)
		{
			return false;
		}
		if ((bindStudent != null && bindStudent != student) || (NetRuntime.IsServer && (bindStudent != student || student.GetComponent<BeCatchedComponent>()?.catcher != base.owner)))
		{
			return false;
		}
		interactionPoint = component.ClosestPoint(hitPoint);
		return true;
	}

	internal static float GetRecentRescuePenalty(Unit rescuer)
	{
		if (PortDllVm.HasHookMethod("GetRecentRescuePenalty")) PortDllVm.PrefixByMethod("GetRecentRescuePenalty", null, new object[] { rescuer });
		if (rescuer == null || !rescuer.isPlayer || !rescuer.IsStudent || (rescuer.GetComponent<BeCatchedComponent>()?.RecentRescuePenaltyUntil ?? 0.0) <= NetworkTime.time)
		{
			return 0f;
		}
		return StudentNumBalanceConfig.GetRecentRescueExtraTime(MonoSingletonT<UnitManager>.Instance.StudentCount);
	}

	internal static float GetRescueDuration(float recentRescuePenalty = 0f)
	{
		if (PortDllVm.HasHookMethod("GetRescueDuration")) PortDllVm.PrefixByMethod("GetRescueDuration", null, new object[] { recentRescuePenalty });
		int num = MonoSingletonT<UnitManager>.Instance.StudentCount - MonoSingletonT<ClassroomManager>.Instance.catchedPlayerList.Count;
		RoomRuleDataManager instance = SingletonT<RoomRuleDataManager>.Instance;
		return Mathf.Max(0f, instance.GetCurrentFloatValue(ERoomRuleId.StudentJYJCSJ) + (float)num * instance.GetCurrentFloatValue(ERoomRuleId.StudentJYSJXZ)) + Mathf.Max(0f, recentRescuePenalty);
	}

	public override void OnActive()
	{
		if (PortDllVm.HasHookMethod("OnActive")) PortDllVm.PrefixByMethod("OnActive", this, null);
		base.OnActive();
		OnResponseReleaseStudent();
		MsgCenter.Register<ulong, bool>(2017, OnPlayerUnitRemoved);
	
		if (PortDllVm.HasHookMethod("OnActive")) PortDllVm.PostfixByMethod("OnActive", this, null, null);}

	public override void OnPassive()
	{
		if (PortDllVm.HasHookMethod("OnPassive")) PortDllVm.PrefixByMethod("OnPassive", this, null);
		base.OnPassive();
		MsgCenter.UnRegister(2017, this);
	
		if (PortDllVm.HasHookMethod("OnPassive")) PortDllVm.PostfixByMethod("OnPassive", this, null, null);}

	public override void OnRecycle()
	{
		if (PortDllVm.HasHookMethod("OnRecycle")) PortDllVm.PrefixByMethod("OnRecycle", this, null);
		base.OnRecycle();
		MsgCenter.UnRegister(2017, this);
		OnResponseReleaseStudent();
		BindingVersion = 0u;
	
		if (PortDllVm.HasHookMethod("OnRecycle")) PortDllVm.PostfixByMethod("OnRecycle", this, null, null);}

	private void OnPlayerUnitRemoved(ulong playerUID, bool isStudentPlayer)
	{
		if (PortDllVm.HasHookMethod("OnPlayerUnitRemoved")) PortDllVm.PrefixByMethod("OnPlayerUnitRemoved", this, new object[] { playerUID, isStudentPlayer });
		if (base.owner != null && base.owner.isActived && playerUID != 0L && BoundStudentUID == playerUID)
		{
			OnResponseReleaseStudent();
		}
	
		if (PortDllVm.HasHookMethod("OnPlayerUnitRemoved")) PortDllVm.PostfixByMethod("OnPlayerUnitRemoved", this, new object[] { playerUID, isStudentPlayer }, null);}

	public static int GetRealStudentEnergyReward()
	{
		if (PortDllVm.HasHookMethod("GetRealStudentEnergyReward")) PortDllVm.PrefixByMethod("GetRealStudentEnergyReward", null, null);
		return StudentNumBalanceConfig.GetStudentCaptureEnergyReward(MonoSingletonT<UnitManager>.Instance.StudentCount);
	}

	public void RewardTeacherForRealStudent(Unit teacher, Unit student, int recoveredEnergy)
	{
		if (PortDllVm.HasHookMethod("RewardTeacherForRealStudent")) PortDllVm.PrefixByMethod("RewardTeacherForRealStudent", this, new object[] { teacher, student, recoveredEnergy });
		if (teacher != null && teacher.IsTeacher && teacher.isLocalPlayer && student != null && student.isPlayer && student.IsStudent && recoveredEnergy > 0)
		{
			teacher.GetComponent<SkillComponent>()?.AddSkillEnergy(recoveredEnergy);
			ClassroomNotify.TeacherCaughtTrueTarget(recoveredEnergy);
		}
	
		if (PortDllVm.HasHookMethod("RewardTeacherForRealStudent")) PortDllVm.PostfixByMethod("RewardTeacherForRealStudent", this, new object[] { teacher, student, recoveredEnergy }, null);}

	public void GetInterectShow(ref List<InterectData> interectDatas)
	{
		interectDatas.Clear();
		if (bindStudent != MonoSingletonT<UnitManager>.Instance.localPlayer && MonoSingletonT<UnitManager>.Instance.localPlayer.IsTeacher && MonoSingletonT<UnitManager>.Instance.localPlayer.CurrentCatchUnit != null && bindStudent == null)
		{
			interectDatas.Add(new InterectData(eCmdType.Interect1, SingletonT<LocalizationMgr>.Instance.GetText("Unit_Interact_MountPillar")));
		}
	}

	public void Interect(eCmdType cmdType, eClickType eClickType, float holdTime)
	{
		if (PortDllVm.HasHookMethod("Interect")) PortDllVm.PrefixByMethod("Interect", this, new object[] { cmdType, eClickType, holdTime });
		if (bindStudent == MonoSingletonT<UnitManager>.Instance.localPlayer || !MonoSingletonT<UnitManager>.Instance.localPlayer.IsTeacher || bindStudent != null || MonoSingletonT<UnitManager>.Instance.localPlayer.CurrentCatchUnit == null || cmdType != eCmdType.Interect1 || eClickType != eClickType.Down)
		{
			return;
		}
		CatchComponent component = MonoSingletonT<UnitManager>.Instance.localPlayer.GetComponent<CatchComponent>();
		if (component != null && component.CanReleaseOrBindStudent)
		{
			BeCatchedComponent component2 = MonoSingletonT<UnitManager>.Instance.localPlayer.CurrentCatchUnit.GetComponent<BeCatchedComponent>();
			if (component2 != null && component2.catcher != null)
			{
				MonoSingletonT<AudioManager>.Instance.PlayOneShot(AudioEvents.sfx_ItemDrop_sfx);
				BindStudentToPillar(MonoSingletonT<UnitManager>.Instance.localPlayer.CurrentCatchUnit);
			}
		}
	
		if (PortDllVm.HasHookMethod("Interect")) PortDllVm.PostfixByMethod("Interect", this, new object[] { cmdType, eClickType, holdTime }, null);}

	public void OnSelect(Unit from, RaycastHit hit)
	{
		if (PortDllVm.HasHookMethod("OnSelect")) PortDllVm.PrefixByMethod("OnSelect", this, new object[] { from, hit });
		if (!SingletonT<UIManager>.Instance.IsUIOpen(EUIWindowType.Interection))
		{
			SingletonT<UIManager>.Instance.ShowUI(EUIWindowType.Interection, new UIInterectData
			{
				Target = base.owner
			}).Forget();
			MsgCenter.Broadcast(310, argument0: true);
		}
	
		if (PortDllVm.HasHookMethod("OnSelect")) PortDllVm.PostfixByMethod("OnSelect", this, new object[] { from, hit }, null);}

	public void OnDisSelect()
	{
		if (PortDllVm.HasHookMethod("OnDisSelect")) PortDllVm.PrefixByMethod("OnDisSelect", this, null);
		if (SingletonT<UIManager>.Instance.IsUIOpen(EUIWindowType.Interection))
		{
			SingletonT<UIManager>.Instance.CloseUI(EUIWindowType.Interection);
			MsgCenter.Broadcast(310, argument0: false);
		}
	
		if (PortDllVm.HasHookMethod("OnDisSelect")) PortDllVm.PostfixByMethod("OnDisSelect", this, null, null);}

	public void OnUse(bool use, bool result)
	{
		if (PortDllVm.HasHookMethod("OnUse")) PortDllVm.PrefixByMethod("OnUse", this, new object[] { use, result });
	
		if (PortDllVm.HasHookMethod("OnUse")) PortDllVm.PostfixByMethod("OnUse", this, new object[] { use, result }, null);}

	public void BindStudentToPillar(Unit student)
	{
		if (PortDllVm.HasHookMethod("BindStudentToPillar")) PortDllVm.PrefixByMethod("BindStudentToPillar", this, new object[] { student });
		TeacherBindStudentMessageRequest_C2S teacherBindStudentMessageRequest_C2S = new TeacherBindStudentMessageRequest_C2S
		{
			teacherUID = MonoSingletonT<UnitManager>.Instance.localPlayerUID,
			studentUID = student.UID,
			pillarUID = base.owner.UID
		};
		if (MonoSingletonT<NetManager>.Instance.IsHost())
		{
			NetworkConnectionToClient connectByPlayerUID = MonoSingletonT<RoomManager>.Instance.GetConnectByPlayerUID(MonoSingletonT<UnitManager>.Instance.localPlayerUID);
			MonoSingletonT<RoomManager>.Instance.GetSkillMessageHandler().OnTeacherBindStudentMessageRequest(connectByPlayerUID, teacherBindStudentMessageRequest_C2S);
		}
		else
		{
			MonoSingletonT<RoomManager>.Instance.SendToServer(teacherBindStudentMessageRequest_C2S);
		}
		if (student.UnitSubType == EUnitSubType.Student_NPC)
		{
			MonoSingletonT<UnitManager>.Instance.localPlayer.GetComponent<SkillComponent>()?.UseSkillEnergy(ConfigManager.TeacherSetting.energyPunish);
			ClassroomNotify.TeacherCaughtWrongTarget(ConfigManager.TeacherSetting.energyPunish);
		}
	
		if (PortDllVm.HasHookMethod("BindStudentToPillar")) PortDllVm.PostfixByMethod("BindStudentToPillar", this, new object[] { student }, null);}

	public void ReleaseStudent()
	{
		if (PortDllVm.HasHookMethod("ReleaseStudent")) PortDllVm.PrefixByMethod("ReleaseStudent", this, null);
		StudentReleaseMessageRequest_C2S studentReleaseMessageRequest_C2S = new StudentReleaseMessageRequest_C2S
		{
			pillarUID = base.owner.UID,
			studentUID = bindStudent.UID
		};
		if (MonoSingletonT<NetManager>.Instance.IsHost())
		{
			NetworkConnectionToClient connectByPlayerUID = MonoSingletonT<RoomManager>.Instance.GetConnectByPlayerUID(MonoSingletonT<UnitManager>.Instance.localPlayerUID);
			MonoSingletonT<RoomManager>.Instance.GetSkillMessageHandler().OnStudentReleaseMessageRequest(connectByPlayerUID, studentReleaseMessageRequest_C2S);
		}
		else
		{
			MonoSingletonT<RoomManager>.Instance.SendToServer(studentReleaseMessageRequest_C2S);
		}
	
		if (PortDllVm.HasHookMethod("ReleaseStudent")) PortDllVm.PostfixByMethod("ReleaseStudent", this, null, null);}

	public void OnResponseBindStudent(Unit student, uint version)
	{
		if (PortDllVm.HasHookMethod("OnResponseBindStudent")) PortDllVm.PrefixByMethod("OnResponseBindStudent", this, new object[] { student, version });
		bindStudent = student;
		BoundStudentUID = student.UID;
		BindingVersion = version;
	
		if (PortDllVm.HasHookMethod("OnResponseBindStudent")) PortDllVm.PostfixByMethod("OnResponseBindStudent", this, new object[] { student, version }, null);}

	public void OnResponseReleaseStudent()
	{
		if (PortDllVm.HasHookMethod("OnResponseReleaseStudent")) PortDllVm.PrefixByMethod("OnResponseReleaseStudent", this, null);
		bindStudent = null;
		BoundStudentUID = 0uL;
	
		if (PortDllVm.HasHookMethod("OnResponseReleaseStudent")) PortDllVm.PostfixByMethod("OnResponseReleaseStudent", this, null, null);}

	public override void OnResetData()
	{
		if (PortDllVm.HasHookMethod("OnResetData")) PortDllVm.PrefixByMethod("OnResetData", this, null);
		base.OnResetData();
		OnResponseReleaseStudent();
	
		if (PortDllVm.HasHookMethod("OnResetData")) PortDllVm.PostfixByMethod("OnResetData", this, null, null);}
}
