using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using Mirror;
using UnityEngine;

public class StudentInterectComponent : UnitComponent, IInterectComponent, IUnitComponent, IComponent, IRecycle, IDisposable
{
	private const float PliersRescueDurationMultiplier = 0.7f;

	public Vector3 tempV31;

	public Vector3 tempV32;

	private bool _isReleasing;

	private float _releaseTime;

	private float _recentRescuePenalty;

	private eCmdType _rescueCommand;

	private ulong _rescuePliersUID;

	private ulong _rescuePillarUID;

	private uint _rescueBindingVersion;

	internal bool IsReleasing => _isReleasing;

	internal override bool ShouldRunUpdate
	{
		get
		{
			if (CampusGateLayoutComponent.ActiveLayout != null)
			{
				return _isReleasing;
			}
			return true;
		}
	}

	public override void OnBindObj(ObjectModel obj)
	{
		if (PortDllVm.HasHookMethod("OnBindObj")) PortDllVm.PrefixByMethod("OnBindObj", this, new object[] { obj });
		base.OnBindObj(obj);
	
		if (PortDllVm.HasHookMethod("OnBindObj")) PortDllVm.PostfixByMethod("OnBindObj", this, new object[] { obj }, null);}

	public void GetInterectShow(ref List<InterectData> interectDatas)
	{
		interectDatas.Clear();
		if (BeCatchedComponent.CanTeacherTakeNpcShield(MonoSingletonT<UnitManager>.Instance.localPlayer, base.owner))
		{
			interectDatas.Add(new InterectData(eCmdType.Interect1, SingletonT<LocalizationMgr>.Instance.GetText("Unit_Interact_TakeStunnedShieldStudent")));
		}
		else if (BeCatchedComponent.CanGrabNpcShield(MonoSingletonT<UnitManager>.Instance.localPlayer, base.owner))
		{
			if (PliersComponent.FindHeld(MonoSingletonT<UnitManager>.Instance.localPlayer) != null)
			{
				interectDatas.Add(new InterectData(eCmdType.Interect1, SingletonT<LocalizationMgr>.Instance.GetText("Unit_Interact_PliersGrab"))
				{
					displayCommand = eCmdType.UseItem
				});
			}
			else
			{
				interectDatas.Add(new InterectData(eCmdType.Interect1, SingletonT<LocalizationMgr>.Instance.GetText("Unit_Interact_GrabStudentShieldTest")));
			}
		}
		else if (base.owner.CurState() == 103)
		{
			if (!MonoSingletonT<UnitManager>.Instance.localPlayer.IsStun && MonoSingletonT<UnitManager>.Instance.localPlayer.CurState() != 103)
			{
				interectDatas.Add(new InterectData(eCmdType.Interect1, SingletonT<LocalizationMgr>.Instance.GetText("Unit_Interact_Release")));
			}
		}
		else if (base.owner.CurState() != 102 && CanCatchStudent(MonoSingletonT<UnitManager>.Instance.localPlayer))
		{
			interectDatas.Add(new InterectData(eCmdType.Interect1, SingletonT<LocalizationMgr>.Instance.GetText("Unit_Interact_Catch")));
		}
	}

	public void Interect(eCmdType cmdType, eClickType eClickType, float holdTime)
	{
		if (PortDllVm.HasHookMethod("Interect")) PortDllVm.PrefixByMethod("Interect", this, new object[] { cmdType, eClickType, holdTime });
		Unit localPlayer = MonoSingletonT<UnitManager>.Instance.localPlayer;
		if (BeCatchedComponent.CanTeacherTakeNpcShield(localPlayer, base.owner))
		{
			if (cmdType == eCmdType.Interect1 && eClickType == eClickType.Down)
			{
				DealArrestEffect();
			}
		}
		else if (BeCatchedComponent.CanGrabNpcShield(localPlayer, base.owner))
		{
			if (!localPlayer.IsSitting && cmdType == eCmdType.Interect1 && eClickType == eClickType.Down)
			{
				localPlayer.GetComponent<BeCatchedComponent>().RequestNpcShield(base.owner, release: false);
			}
		}
		else if (base.owner.CurState() == 103)
		{
			if (cmdType == eCmdType.Interect1 && eClickType == eClickType.Down)
			{
				if (MonoSingletonT<UnitManager>.Instance.localPlayer.IsStun || MonoSingletonT<UnitManager>.Instance.localPlayer.CurState() == 103)
				{
					StopRescue();
					return;
				}
				if (!TryStartPliersRescue(localPlayer, cmdType) && _rescuePliersUID == 0L)
				{
					StartRescue(localPlayer, cmdType);
				}
			}
			if (_isReleasing && cmdType == _rescueCommand && eClickType == eClickType.Release)
			{
				StopRescue();
			}
		}
		else if (base.owner.CurState() != 102 && CanCatchStudent(localPlayer) && cmdType == eCmdType.Interect1 && eClickType == eClickType.Down)
		{
			DealArrestEffect();
		}
	
		if (PortDllVm.HasHookMethod("Interect")) PortDllVm.PostfixByMethod("Interect", this, new object[] { cmdType, eClickType, holdTime }, null);}

	private bool CanCatchStudent(Unit teacher)
	{
		if (teacher != null && teacher.IsTeacher && !teacher.IsStun && base.owner.IsStun)
		{
			return MonoSingletonT<ClassroomManager>.Instance.curState == EClassroomState.Classing;
		}
		return false;
	}

	public void DealArrestEffect()
	{
		if (PortDllVm.HasHookMethod("DealArrestEffect")) PortDllVm.PrefixByMethod("DealArrestEffect", this, null);
		Unit localPlayer = MonoSingletonT<UnitManager>.Instance.localPlayer;
		if (localPlayer == null || !localPlayer.IsTeacher || localPlayer.IsStun || localPlayer.CurrentCatchUnit != null)
		{
			return;
		}
		tempV31 = localPlayer.Position;
		tempV32 = base.owner.Position;
		tempV31.y = 0f;
		tempV32.y = 0f;
		if (Vector3.Distance(tempV32, tempV31) > ConfigManager.TeacherSetting.arrestDistance)
		{
			return;
		}
		SkillComponent component = localPlayer.GetComponent<SkillComponent>();
		if (component == null || !component.CheckCatchEnergy())
		{
			return;
		}
		BeCatchedComponent component2 = base.owner.GetComponent<BeCatchedComponent>();
		if (component2 != null && component2.IsNpcShield)
		{
			if (BeCatchedComponent.CanTeacherTakeNpcShield(localPlayer, base.owner))
			{
				NpcShieldRequest_C2S npcShieldRequest_C2S = new NpcShieldRequest_C2S
				{
					carrierUID = localPlayer.UID,
					npcUID = base.owner.UID,
					takeByTeacher = true
				};
				if (MonoSingletonT<NetManager>.Instance.IsHost())
				{
					MonoSingletonT<RoomManager>.Instance.GetSkillMessageHandler().OnNpcShieldRequest(null, npcShieldRequest_C2S);
				}
				else
				{
					MonoSingletonT<RoomManager>.Instance.SendToServer(npcShieldRequest_C2S);
				}
			}
		}
		else
		{
			UseSkillMessageRequest_C2S useSkillMessageRequest_C2S = new UseSkillMessageRequest_C2S
			{
				skillID = 3,
				targetUID = base.owner.UID,
				userUID = MonoSingletonT<UnitManager>.Instance.localPlayerUID
			};
			if (MonoSingletonT<NetManager>.Instance.IsHost())
			{
				NetworkConnectionToClient connectByPlayerUID = MonoSingletonT<RoomManager>.Instance.GetConnectByPlayerUID(MonoSingletonT<UnitManager>.Instance.localPlayerUID);
				MonoSingletonT<RoomManager>.Instance.GetSkillMessageHandler().OnUseSkillMessageRequest(connectByPlayerUID, useSkillMessageRequest_C2S);
			}
			else
			{
				MonoSingletonT<RoomManager>.Instance.SendToServer(useSkillMessageRequest_C2S);
			}
		}
	
		if (PortDllVm.HasHookMethod("DealArrestEffect")) PortDllVm.PostfixByMethod("DealArrestEffect", this, null, null);}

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

	internal bool TryStartPliersRescue(Unit rescuer, eCmdType command)
	{
		if (PortDllVm.HasHookMethod("TryStartPliersRescue")) PortDllVm.PrefixByMethod("TryStartPliersRescue", this, new object[] { rescuer, command });
		if (base.owner.CurState() != 103)
		{
			return false;
		}
		PliersComponent pliersComponent = rescuer.GetComponent<BeCatchedComponent>()?.FindPliersForRescue();
		if (pliersComponent == null)
		{
			return false;
		}
		MountingPointDataNet mountingPointNet = base.owner.GetData<RoleData>().NetData.MountingPointNet;
		PunishPillarComponent punishPillarComponent = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(mountingPointNet.MountingUID)?.GetComponent<PunishPillarComponent>();
		if (punishPillarComponent == null || !punishPillarComponent.TryGetRescuePoint(base.owner, base.owner.Position, out var _))
		{
			return false;
		}
		if (!_isReleasing)
		{
			_rescuePliersUID = pliersComponent.owner.UID;
			_rescuePillarUID = punishPillarComponent.owner.UID;
			_rescueBindingVersion = punishPillarComponent.BindingVersion;
			StartRescue(rescuer, command);
		}
		return true;
	}

	private void StartRescue(Unit rescuer, eCmdType command)
	{
		if (PortDllVm.HasHookMethod("StartRescue")) PortDllVm.PrefixByMethod("StartRescue", this, new object[] { rescuer, command });
		_releaseTime = 0f;
		_isReleasing = true;
		PlayerInvisibilityComponent component = rescuer.GetComponent<PlayerInvisibilityComponent>();
		if (component != null)
		{
			component.LocalRescue = this;
		}
		_rescueCommand = command;
		_recentRescuePenalty = PunishPillarComponent.GetRecentRescuePenalty(rescuer);
	
		if (PortDllVm.HasHookMethod("StartRescue")) PortDllVm.PostfixByMethod("StartRescue", this, new object[] { rescuer, command }, null);}

	private void StopRescue()
	{
		if (PortDllVm.HasHookMethod("StopRescue")) PortDllVm.PrefixByMethod("StopRescue", this, null);
		_releaseTime = 0f;
		_isReleasing = false;
		_rescuePliersUID = 0uL;
		_rescuePillarUID = 0uL;
		_rescueBindingVersion = 0u;
		MsgCenter.Broadcast(MsgID.OnHoldStateChanged, argument0: false, 0f);
	
		if (PortDllVm.HasHookMethod("StopRescue")) PortDllVm.PostfixByMethod("StopRescue", this, null, null);}

	public override void OnPassive()
	{
		if (PortDllVm.HasHookMethod("OnPassive")) PortDllVm.PrefixByMethod("OnPassive", this, null);
		if (_isReleasing)
		{
			StopRescue();
		}
	
		if (PortDllVm.HasHookMethod("OnPassive")) PortDllVm.PostfixByMethod("OnPassive", this, null, null);}

	public override void OnResetData()
	{
		if (PortDllVm.HasHookMethod("OnResetData")) PortDllVm.PrefixByMethod("OnResetData", this, null);
		if (_isReleasing)
		{
			StopRescue();
		}
	
		if (PortDllVm.HasHookMethod("OnResetData")) PortDllVm.PostfixByMethod("OnResetData", this, null, null);}

	private void ReleaseStudent(Unit catcher)
	{
		if (PortDllVm.HasHookMethod("ReleaseStudent")) PortDllVm.PrefixByMethod("ReleaseStudent", this, new object[] { catcher });
		StudentReleaseMessageRequest_C2S studentReleaseMessageRequest_C2S = new StudentReleaseMessageRequest_C2S
		{
			teacherUID = (catcher.IsTeacher ? catcher.UID : 0),
			pillarUID = catcher.UID,
			studentUID = base.owner.UID,
			pliersUID = _rescuePliersUID,
			pillarBindingVersion = _rescueBindingVersion
		};
		StopRescue();
		if (MonoSingletonT<NetManager>.Instance.IsHost())
		{
			NetworkConnectionToClient connectByPlayerUID = MonoSingletonT<RoomManager>.Instance.GetConnectByPlayerUID(MonoSingletonT<UnitManager>.Instance.localPlayerUID);
			MonoSingletonT<RoomManager>.Instance.GetSkillMessageHandler().OnStudentReleaseMessageRequest(connectByPlayerUID, studentReleaseMessageRequest_C2S);
		}
		else
		{
			MonoSingletonT<RoomManager>.Instance.SendToServer(studentReleaseMessageRequest_C2S);
		}
	
		if (PortDllVm.HasHookMethod("ReleaseStudent")) PortDllVm.PostfixByMethod("ReleaseStudent", this, new object[] { catcher }, null);}

	public void OnDisSelect()
	{
		if (PortDllVm.HasHookMethod("OnDisSelect")) PortDllVm.PrefixByMethod("OnDisSelect", this, null);
		if (SingletonT<UIManager>.Instance.IsUIOpen(EUIWindowType.Interection))
		{
			SingletonT<UIManager>.Instance.CloseUI(EUIWindowType.Interection);
			MsgCenter.Broadcast(310, argument0: false);
		}
		StopRescue();
	
		if (PortDllVm.HasHookMethod("OnDisSelect")) PortDllVm.PostfixByMethod("OnDisSelect", this, null, null);}

	public void OnUse(bool use, bool result)
	{
		if (PortDllVm.HasHookMethod("OnUse")) PortDllVm.PrefixByMethod("OnUse", this, new object[] { use, result });
	
		if (PortDllVm.HasHookMethod("OnUse")) PortDllVm.PostfixByMethod("OnUse", this, new object[] { use, result }, null);}

	public override void OnUpdate(float iDt)
	{
		if (PortDllVm.HasHookMethod("OnUpdate")) PortDllVm.PrefixByMethod("OnUpdate", this, new object[] { iDt });
		base.OnUpdate(iDt);
		if (!_isReleasing)
		{
			return;
		}
		Unit localPlayer = MonoSingletonT<UnitManager>.Instance.localPlayer;
		if (localPlayer == null || localPlayer.IsStun || localPlayer.IsControllingRemoteDevice || base.owner.CurState() != 103)
		{
			StopRescue();
			return;
		}
		Unit unit = base.owner.GetComponent<BeCatchedComponent>()?.catcher;
		if (_rescuePliersUID != 0L)
		{
			unit = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(_rescuePillarUID);
			PunishPillarComponent punishPillarComponent = unit?.GetComponent<PunishPillarComponent>();
			if (!MonoSingletonT<InputManager>.Instance.IsUseActionPressed(_rescueCommand) || MonoSingletonT<TargetManager>.Instance.SearchInterectTarget(out var _) != base.owner || localPlayer.GetComponent<BeCatchedComponent>()?.FindPliersForRescue()?.owner.UID != _rescuePliersUID || punishPillarComponent == null || (_rescueBindingVersion != 0 && punishPillarComponent.BindingVersion != _rescueBindingVersion) || !punishPillarComponent.TryGetRescuePoint(base.owner, base.owner.Position, out var _))
			{
				StopRescue();
				return;
			}
		}
		_releaseTime += iDt;
		float num = PunishPillarComponent.GetRescueDuration(_recentRescuePenalty);
		if (_rescuePliersUID != 0L)
		{
			num *= 0.7f;
		}
		float argument = ((num > 0f) ? Mathf.Clamp01(_releaseTime / num) : 1f);
		MsgCenter.Broadcast(MsgID.OnHoldStateChanged, argument0: true, argument);
		if ((num <= 0f || _releaseTime >= num) && unit != null && unit.GetComponent<PunishPillarComponent>() != null)
		{
			bool num2 = _rescuePliersUID != 0;
			ReleaseStudent(unit);
			if (!num2)
			{
				OnDisSelect();
			}
		}
	
		if (PortDllVm.HasHookMethod("OnUpdate")) PortDllVm.PostfixByMethod("OnUpdate", this, new object[] { iDt }, null);}
}
