using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using Mirror;
using UnityEngine;

public class ChairComponent : UnitComponent, IInterectComponent, IUnitComponent, IComponent, IRecycle, IDisposable
{
	public Transform playerAnimTrans;

	private Vector3 _tempV31;

	public TableConfig config;

	public Unit sitter;

	public bool isSitted;

	public Vector3 closePos;

	public Vector3 openPos;

	public Transform sitPosTrans;

	public List<Transform> npcSitPosTrans;

	public Vector3 _targetPos;

	public virtual bool AllowNPCSit
	{
		get
		{
			if (config != null)
			{
				return config.AllowNPCSit;
			}
			return false;
		}
	}

	public virtual Unit GetDrawerUnit()
	{
		return config?.GetDrawerUnit();
	}

	public override void OnActive()
	{
		base.OnActive();
		MsgCenter.Register<ulong, bool>(2017, OnPlayerUnitRemoved);
		isSitted = false;
		sitter = null;
		closePos = (openPos = Vector3.zero);
		_targetPos = Vector3.zero;
		config = null;
		sitPosTrans = null;
	}

	private void NotifySeatChanged()
	{
		if (MonoSingletonT<StudentNPCManager>.IsSingletonActive())
		{
			MonoSingletonT<StudentNPCManager>.Instance.OnChairVacatedOrDisabled(this);
		}
	}

	public override void OnDisBindObj(ObjectModel obj)
	{
		NotifySeatChanged();
		base.OnDisBindObj(obj);
	}

	public override void OnPassive()
	{
		NotifySeatChanged();
		base.OnPassive();
		MsgCenter.UnRegister(2017, this);
	}

	public override void OnRecycle()
	{
		base.OnRecycle();
		MsgCenter.UnRegister(2017, this);
		sitter = null;
		isSitted = false;
		_targetPos = Vector3.zero;
	}

	private void OnPlayerUnitRemoved(ulong playerUID, bool isStudentPlayer)
	{
		if (base.owner != null && base.owner.isActived && playerUID != 0L && sitter != null && sitter.UID == playerUID)
		{
			config?.DrawingBoard?.CloseSeat(playerUID, disconnected: true);
			sitter = null;
			OnResponseUnitStand();
		}
	}

	public override void OnBindObj(ObjectModel obj)
	{
		base.OnBindObj(obj);
		config = obj.GetComponentInParent<TableConfig>();
		playerAnimTrans = MonoSingletonT<UnitManager>.Instance.localPlayer?.GetPartRoot(EUnitPartType.PlayerAnim_Chair);
		isSitted = false;
		if (closePos == Vector3.zero && obj.GetPart(EUnitPartType.Part2) != null)
		{
			closePos = obj.GetPart(EUnitPartType.Part2).position;
		}
		if (openPos == Vector3.zero && obj.GetPart(EUnitPartType.Part1) != null)
		{
			openPos = obj.GetPart(EUnitPartType.Part1).position;
		}
		sitPosTrans = obj.GetPart(EUnitPartType.Part3);
		_targetPos = closePos;
		base.owner.GetComponent<SyncTransformComponet>()?.SetBlockSyncEnt(isStop: true);
		if (sitter != null && config != null && config.IsExamDesk)
		{
			ExamAuthority.OnStudentSeated(sitter, this);
		}
	}

	protected internal static bool IsClassFinishSitBlocked()
	{
		if (!MonoSingletonT<ClassroomManager>.IsSingletonActive())
		{
			return false;
		}
		ClassroomManager instance = MonoSingletonT<ClassroomManager>.Instance;
		if (instance.curState == EClassroomState.ClassFinish)
		{
			return instance.finishTimeCount <= 2f;
		}
		return false;
	}

	public virtual void GetInterectShow(ref List<InterectData> interectDatas)
	{
		interectDatas.Clear();
		if (!MonoSingletonT<UnitManager>.Instance.localPlayer.IsTeacher && !MonoSingletonT<UnitManager>.Instance.localPlayer.IsSitting && !MonoSingletonT<UnitManager>.Instance.localPlayer.IsOnBed && !MonoSingletonT<UnitManager>.Instance.localPlayer.BodyActionsBlocked && !IsClassFinishSitBlocked() && base.owner.CurState() != 100)
		{
			interectDatas.Add(new InterectData(eCmdType.Interect1, SingletonT<LocalizationMgr>.Instance.GetText("Unit_Interact_Sit")));
		}
	}

	public virtual void Interect(eCmdType cmdType, eClickType eClickType, float holdTime)
	{
		Unit localPlayer = MonoSingletonT<UnitManager>.Instance.localPlayer;
		if (!localPlayer.IsTeacher && !localPlayer.IsSitting && !localPlayer.IsOnBed && !localPlayer.BodyActionsBlocked && !IsClassFinishSitBlocked() && cmdType == eCmdType.Interect1 && eClickType == eClickType.Down)
		{
			ChairSittedMessageRequest_C2S chairSittedMessageRequest_C2S = new ChairSittedMessageRequest_C2S
			{
				chairUID = base.owner.UID,
				playerUID = localPlayer.UID,
				isSit = true
			};
			if (MonoSingletonT<NetManager>.Instance.IsHost())
			{
				NetworkConnectionToClient connectByPlayerUID = MonoSingletonT<RoomManager>.Instance.GetConnectByPlayerUID(MonoSingletonT<UnitManager>.Instance.localPlayerUID);
				MonoSingletonT<RoomManager>.Instance.GetUnitMessageHandler().OnChairSittedMessageRequest(connectByPlayerUID, chairSittedMessageRequest_C2S);
			}
			else
			{
				MonoSingletonT<RoomManager>.Instance.SendToServer(chairSittedMessageRequest_C2S);
			}
		}
	}

	public void StudentSit(Unit student)
	{
		ChairSittedMessageRequest_C2S chairSittedMessageRequest_C2S = new ChairSittedMessageRequest_C2S
		{
			chairUID = base.owner.UID,
			playerUID = student.UID,
			isSit = true
		};
		if (MonoSingletonT<NetManager>.Instance.IsHost())
		{
			NetworkConnectionToClient connectByPlayerUID = MonoSingletonT<RoomManager>.Instance.GetConnectByPlayerUID(MonoSingletonT<UnitManager>.Instance.localPlayerUID);
			MonoSingletonT<RoomManager>.Instance.GetUnitMessageHandler().OnChairSittedMessageRequest(connectByPlayerUID, chairSittedMessageRequest_C2S);
		}
		else
		{
			MonoSingletonT<RoomManager>.Instance.SendToServer(chairSittedMessageRequest_C2S);
		}
	}

	public virtual void OnResponseSitChair(Unit player)
	{
		if (player.isLocal && player.UnitSubType != EUnitSubType.Student_NPC && player.CurState() != 100)
		{
			player.ChangeState(EUnitFsmStateType.StudentSit, new FSMChangeStateParam
			{
				uintVal1 = base.owner.UID
			});
			if (sitPosTrans == null)
			{
				Debug.LogError("Chair Init Error   sitPosTransNull");
				return;
			}
			_tempV31 = sitPosTrans.transform.position;
			player.SetPosition(_tempV31);
			player.transform.forward = sitPosTrans.forward;
			player.currentSitUnit = base.owner;
		}
		if (player.isLocalPlayer && player.IsSitting && player.currentSitUnit == base.owner)
		{
			if (sitter != player || !isSitted)
			{
				MonoSingletonT<InputManager>.Instance.QueueInteractionPulse();
			}
			MonoSingletonT<AudioManager>.Instance.PlayOneShot(AudioEvents.sfx_ItemPickup_sfx);
		}
		sitter = player;
		isSitted = true;
		_targetPos = openPos;
		config?.DrawingBoard?.ShowStudentPainting(player);
		ExamAuthority.OnStudentSeated(player, this);
		if (MonoSingletonT<StudentNPCManager>.IsSingletonActive())
		{
			MonoSingletonT<StudentNPCManager>.Instance.OnChairOccupied(this, player);
		}
		GetDrawerUnit()?.GetComponent<DrawerComponent>()?.TryInitRandomItemsForSeatedPlayer();
	}

	public virtual void OnResponseUnitStand()
	{
		if (sitter != null)
		{
			config?.DrawingBoard?.CloseSeat(sitter.UID);
		}
		bool isAuthority = NetRuntime.IsAuthority;
		GetDrawerUnit()?.GetComponent<DrawerComponent>()?.CloseDrawer(isLocalPlayer: false, isAuthority);
		config?.GetDrawerUnit(lower: true)?.GetComponent<DrawerComponent>()?.CloseDrawer(isLocalPlayer: false, isAuthority);
		if (sitter != null)
		{
			if (sitter.currentSitUnit != null)
			{
				ulong uID = sitter.currentSitUnit.UID;
				sitter.lastSitUnit = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(uID);
			}
			sitter.currentSitUnit = null;
		}
		isSitted = false;
		sitter = null;
		_targetPos = closePos;
		NotifySeatChanged();
	}

	public override void OnFixedUpdate(float iDt)
	{
		base.OnFixedUpdate(iDt);
		if (!(_targetPos == Vector3.zero))
		{
			MoveChairTowardsTarget(iDt);
		}
	}

	protected void MoveChairTowardsTarget(float dt)
	{
		Transform transform = base.owner.transform;
		if (transform == null)
		{
			return;
		}
		Vector3 position = transform.position;
		if (!position.Equals(_targetPos))
		{
			Vector3 position2 = Vector3.Lerp(position, _targetPos, dt * 5f);
			if (!position2.Equals(position))
			{
				transform.position = position2;
			}
		}
	}

	public virtual void UnitStand()
	{
		ChairSittedMessageRequest_C2S chairSittedMessageRequest_C2S = new ChairSittedMessageRequest_C2S
		{
			chairUID = base.owner.UID,
			playerUID = (sitter?.UID ?? 0),
			isSit = false
		};
		if (MonoSingletonT<NetManager>.Instance.IsHost())
		{
			NetworkConnectionToClient connectByPlayerUID = MonoSingletonT<RoomManager>.Instance.GetConnectByPlayerUID(MonoSingletonT<UnitManager>.Instance.localPlayerUID);
			MonoSingletonT<RoomManager>.Instance.GetUnitMessageHandler().OnChairSittedMessageRequest(connectByPlayerUID, chairSittedMessageRequest_C2S);
		}
		else
		{
			MonoSingletonT<RoomManager>.Instance.SendToServer(chairSittedMessageRequest_C2S);
		}
		isSitted = false;
		sitter = null;
		_targetPos = closePos;
		NotifySeatChanged();
	}

	public void OnSelect(Unit from, RaycastHit hit)
	{
		if (!SingletonT<UIManager>.Instance.IsUIOpen(EUIWindowType.Interection))
		{
			SingletonT<UIManager>.Instance.ShowUI(EUIWindowType.Interection, new UIInterectData
			{
				Target = base.owner
			}).Forget();
			MsgCenter.Broadcast(310, argument0: true);
		}
	}

	public void OnDisSelect()
	{
		if (SingletonT<UIManager>.Instance.IsUIOpen(EUIWindowType.Interection))
		{
			SingletonT<UIManager>.Instance.CloseUI(EUIWindowType.Interection);
			MsgCenter.Broadcast(310, argument0: false);
		}
	}

	public void OnUse(bool use, bool result)
	{
	}
}
