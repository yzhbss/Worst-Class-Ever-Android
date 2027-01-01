using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using UnityEngine;

public class TeachingPlanComponent : UnitComponent, IInterectComponent, IUnitComponent, IComponent, IRecycle, IDisposable
{
	public TeachingPlanConfig config;

	public float coolDown;

	public float useTimeCount;

	public bool isUsing;

	private float _energyRecoveryTime;

	public Transform normalState;

	public Transform holdState;

	public override void OnBindObj(ObjectModel obj)
	{
		base.OnBindObj(obj);
		config = obj.GetComponent<TeachingPlanConfig>();
		coolDown = 0f;
		_energyRecoveryTime = 0f;
		normalState = obj.GetPart(EUnitPartType.Part1);
		holdState = obj.GetPart(EUnitPartType.Part2);
		OnResponseChangeHoldState(base.owner.GetData<RoleData>().NetData.TeachingPlanReading);
		base.owner.GetComponent<SyncTransformComponet>()?.SetBlockSyncEnt(isStop: true);
	}

	public override void OnRecycle()
	{
		base.OnRecycle();
		SetUsing(use: false);
		_energyRecoveryTime = 0f;
	}

	public override void OnPassive()
	{
		base.OnPassive();
		SetUsing(use: false);
		_energyRecoveryTime = 0f;
	}

	public override void OnDisBindObj(ObjectModel obj)
	{
		base.OnDisBindObj(obj);
		SetUsing(use: false);
		_energyRecoveryTime = 0f;
	}

	public override void OnResetData()
	{
		base.OnResetData();
		SetUsing(use: false);
		_energyRecoveryTime = 0f;
	}

	private void SetUsing(bool use)
	{
		if (isUsing != use)
		{
			isUsing = use;
			SkillComponent skillComponent = MonoSingletonT<UnitManager>.Instance.localPlayer?.GetComponent<SkillComponent>();
			if (skillComponent != null)
			{
				skillComponent.PauseAutoEnergyConsume = use;
			}
		}
	}

	public void GetInterectShow(ref List<InterectData> interectDatas)
	{
		interectDatas.Clear();
		if (!MonoSingletonT<UnitManager>.Instance.localPlayer.IsStudent && !(config == null) && MonoSingletonT<UnitManager>.Instance.localPlayer.CurrentCatchUnit == null)
		{
			if (coolDown > 0f)
			{
				interectDatas.Add(new InterectData(eCmdType.Interect1, string.Format(SingletonT<LocalizationMgr>.Instance.GetText("Unit_Interact_Cooldown"), coolDown)));
			}
			else
			{
				interectDatas.Add(new InterectData(eCmdType.Interect1, SingletonT<LocalizationMgr>.Instance.GetText("Unit_Interact_ReadTeachingPlan"), hold: false, holdCheck: true));
			}
		}
	}

	public void Interect(eCmdType cmdType, eClickType eClickType, float holdTime)
	{
		if (cmdType == eCmdType.Interect1 && eClickType == eClickType.Release)
		{
			StopReading();
		}
		else if (!MonoSingletonT<UnitManager>.Instance.localPlayer.IsStudent && !(config == null) && MonoSingletonT<UnitManager>.Instance.localPlayer.CurrentCatchUnit == null && cmdType == eCmdType.Interect1 && eClickType == eClickType.Down && coolDown <= 0f)
		{
			_energyRecoveryTime = 0f;
			SetUsing(use: true);
			MonoSingletonT<UnitManager>.Instance.localPlayer.GetComponent<AnimationComponent>()?.PlayAnimSync("Reading", ESyncAnimType.Bool, isUsing.ToString());
			MountingPointDataNet mountingPointDataNet = new MountingPointDataNet
			{
				HaveValue = true,
				IsInteraction = true,
				IsKinematic = true,
				isSync = false,
				IsTrigger = false,
				LayerName = "Interaction",
				MountingPoint = EUnitPartType.BeforeCamera,
				OtherPlayerMountingPoint = EUnitPartType.HandPosition,
				MountingUID = MonoSingletonT<UnitManager>.Instance.localPlayerUID
			};
			base.owner.SetMountingPoint(mountingPointDataNet);
			ChangeHoldState(isUsing);
		}
	}

	private void StopReading()
	{
		if (isUsing)
		{
			SetUsing(use: false);
			_energyRecoveryTime = 0f;
			MonoSingletonT<UnitManager>.Instance.localPlayer?.GetComponent<AnimationComponent>()?.PlayAnimSync("Reading", ESyncAnimType.Bool, "False");
			base.owner.ReturnToCreateMountPos(resetScale: true);
			ChangeHoldState(isHolding: false);
			MsgCenter.Broadcast(MsgID.OnHoldStateChanged, argument0: false, 0f);
		}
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
		StopReading();
	}

	public void OnUse(bool use, bool result)
	{
	}

	public override void OnUpdate(float iDt)
	{
		base.OnUpdate(iDt);
		if (config == null)
		{
			return;
		}
		if (coolDown > 0f)
		{
			coolDown -= iDt;
		}
		if (isUsing && coolDown <= 0f)
		{
			_energyRecoveryTime += Mathf.Min(iDt, Mathf.Max(0f, config.holdTime - useTimeCount));
			while (_energyRecoveryTime >= 1f)
			{
				_energyRecoveryTime--;
				float blackboardEnergyRecovery = StudentNumBalanceConfig.GetBlackboardEnergyRecovery();
				MonoSingletonT<UnitManager>.Instance.localPlayer.GetComponent<SkillComponent>()?.AddSkillEnergy(blackboardEnergyRecovery);
			}
			useTimeCount += iDt;
			if (useTimeCount >= config.holdTime)
			{
				UseSuccess();
				return;
			}
			float argument = useTimeCount / config.holdTime;
			MsgCenter.Broadcast(MsgID.OnHoldStateChanged, argument0: true, argument);
		}
		else if (!isUsing && useTimeCount > 0f)
		{
			useTimeCount -= iDt * config.reduceSpeed;
		}
	}

	public void UseSuccess()
	{
		Debug.LogError("教案完成");
		float blackboardEnergyRecovery = StudentNumBalanceConfig.GetBlackboardEnergyRecovery();
		MonoSingletonT<UnitManager>.Instance.localPlayer.GetComponent<SkillComponent>()?.AddSkillEnergy(blackboardEnergyRecovery);
		coolDown = config.coolDown;
		useTimeCount = 0f;
		StopReading();
		MonoSingletonT<UnitManager>.Instance.localPlayer.GetComponent<TargetComponent>()?.ClearSelection();
	}

	public void ChangeHoldState(bool isHolding)
	{
		OnResponseChangeHoldState(isHolding);
		TeacherBookReadingRequest_C2S message = new TeacherBookReadingRequest_C2S
		{
			isReading = isHolding,
			unitUID = base.owner.UID
		};
		if (MonoSingletonT<NetManager>.Instance.IsHost())
		{
			TeacherBookReadingResponse_S2C message2 = new TeacherBookReadingResponse_S2C
			{
				unitUID = base.owner.UID,
				isReading = isHolding
			};
			MonoSingletonT<RoomManager>.Instance.BroadcastToAllExceptHost(message2);
		}
		else
		{
			MonoSingletonT<RoomManager>.Instance.SendToServer(message);
		}
	}

	public void OnResponseChangeHoldState(bool isHolding)
	{
		base.owner.GetData<RoleData>().NetData.TeachingPlanReading = isHolding;
		normalState.SafeSetActive(!isHolding);
		holdState.SafeSetActive(isHolding);
	}
}
