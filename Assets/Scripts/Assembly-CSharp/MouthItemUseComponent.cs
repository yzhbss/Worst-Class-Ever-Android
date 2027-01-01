using Mirror;
using UnityEngine;
using cfg;

public class MouthItemUseComponent : UnitComponent
{
	public Unit currentMouthItem;

	public Item mouthItemConfig;

	public float _useDura;

	public float _targetDura;

	public bool _isHoldingUse;

	private EStudentItemUseType _useType;

	private bool mIsItemActionActive;

	private int lastMouthPressFrame = -1;

	private ulong balloonUID;

	private uint localPreparePress;

	private uint lastPreparePress;

	private bool pendingPreparation;

	private ulong previousMouthItemUID;

	private bool wasBalloonAvailable;

	private bool balloonInputHeld;

	private double balloonPressStarted = -1.0;

	private float deferredBalloonCharge;

	private float deferredBalloonReleaseAt;

	private bool deferredBalloonRelease;

	private UIManager mUIManager;

	private float mBalloonSyncRemaining;

	private int receivedBalloonRounds;

	internal bool HasUsePriority
	{
		get
		{
			if (currentMouthItem == null)
			{
				return lastMouthPressFrame == Time.frameCount;
			}
			return true;
		}
	}

	internal IAimedMouthItem AimedItem => currentMouthItem?.GetComponent<IAimedMouthItem>();

	public bool IsUsingItem
	{
		get
		{
			if (!_isHoldingUse && !mIsItemActionActive && !balloonInputHeld)
			{
				return AimedItem?.IsAiming ?? false;
			}
			return true;
		}
	}

	public bool MouthHaveItem => currentMouthItem != null;

	public bool BalloonAvailable
	{
		get
		{
			if (base.IsActive && base.owner.isPlayer && base.owner.IsStudent && !base.owner.IsDead && !base.owner.IsOnBed)
			{
				if (!BalloonSettings.testAllowFreeUse)
				{
					if (base.owner.CurState() == 103)
					{
						return MonoSingletonT<ClassroomManager>.Instance.curState == EClassroomState.Classing;
					}
					return false;
				}
				return true;
			}
			return false;
		}
	}

	public float BalloonCooldownRemaining { get; private set; }

	public Vector3 BalloonReleaseDirection { get; private set; }

	private bool Authority => MonoSingletonT<NetManager>.Instance.IsHost();

	private BalloonSettings BalloonSettings => ConfigManager.PlayerSetting.balloon;

	private IMouthItemUseSettings UseSettings => currentMouthItem?.GetComponent<IMouthItemUseSettings>();

	private bool UsesBalloonMouth
	{
		get
		{
			if (!BalloonAvailable)
			{
				if (!Authority)
				{
					return balloonUID != 0;
				}
				return false;
			}
			return true;
		}
	}

	internal bool IsMouthItemSuspended(Unit item)
	{
		if (PortDllVm.HasHookMethod("IsMouthItemSuspended")) PortDllVm.PrefixByMethod("IsMouthItemSuspended", this, new object[] { item });
		if (item != null)
		{
			return previousMouthItemUID == item.UID;
		}
		return false;
	}

	public override void OnActive()
	{
		if (PortDllVm.HasHookMethod("OnActive")) PortDllVm.PrefixByMethod("OnActive", this, null);
		ClearMouthItem();
		lastMouthPressFrame = -1;
		balloonUID = (previousMouthItemUID = 0uL);
		localPreparePress = (lastPreparePress = 0u);
		pendingPreparation = false;
		wasBalloonAvailable = (balloonInputHeld = false);
		BalloonCooldownRemaining = (mBalloonSyncRemaining = 0f);
		receivedBalloonRounds = 0;
		BalloonReleaseDirection = Vector3.forward;
		if (base.owner.isLocalPlayer)
		{
			MsgCenter.Register<eCmdType, eClickType, float>(100, GetCmdInput);
			mUIManager = SingletonT<UIManager>.Instance;
			mUIManager.OperationWindowOpening += FinishBalloonForUI;
		}
	
		if (PortDllVm.HasHookMethod("OnActive")) PortDllVm.PostfixByMethod("OnActive", this, null, null);}

	public void ClearMouthItem()
	{
		if (PortDllVm.HasHookMethod("ClearMouthItem")) PortDllVm.PrefixByMethod("ClearMouthItem", this, null);
		AimedItem?.OnStopHeld(base.owner);
		bool num = currentMouthItem != null;
		currentMouthItem = null;
		mouthItemConfig = null;
		_useDura = (_targetDura = 0f);
		_isHoldingUse = false;
		mIsItemActionActive = false;
		if (num)
		{
			NotifyMouthItemChanged();
		}
	
		if (PortDllVm.HasHookMethod("ClearMouthItem")) PortDllVm.PostfixByMethod("ClearMouthItem", this, null, null);}

	private void GetCmdInput(eCmdType cmdType, eClickType clickType, float holdTime)
	{
		if (PortDllVm.HasHookMethod("GetCmdInput")) PortDllVm.PrefixByMethod("GetCmdInput", this, new object[] { cmdType, clickType, holdTime });
		RefreshBalloonEquipment();
		if (clickType == eClickType.Down && (cmdType == eCmdType.UseItem || cmdType == eCmdType.UseItem2) && (MouthHaveItem || BalloonAvailable))
		{
			lastMouthPressFrame = Time.frameCount;
		}
		IAimedMouthItem aimedItem = AimedItem;
		if (aimedItem != null)
		{
			aimedItem.HandleInput(cmdType, clickType);
		}
		else
		{
			if (base.owner.BedBlocksItems)
			{
				return;
			}
			if (BalloonAvailable)
			{
				if (cmdType != eCmdType.UseItem)
				{
					return;
				}
				if (clickType == eClickType.Down && !balloonInputHeld && !deferredBalloonRelease && !base.owner.IsStun && BalloonCooldownRemaining <= 0f)
				{
					base.owner.GetComponent<StudentExpressionComponent>()?.OnItemActionStarted();
					balloonInputHeld = true;
					balloonPressStarted = Time.timeAsDouble;
					if (balloonUID == 0L)
					{
						if (++localPreparePress == 0)
						{
							localPreparePress++;
						}
						if (Authority)
						{
							PrepareBalloonOnServer(localPreparePress);
						}
						else
						{
							MonoSingletonT<RoomManager>.Instance.SendToServer(new BalloonPrepare_C2S
							{
								press = localPreparePress
							});
						}
					}
					TryStartBalloon();
					if (balloonInputHeld)
					{
						MsgCenter.Broadcast(MsgID.OnHoldStateChanged, argument0: true, (_isHoldingUse && _targetDura > 0f) ? Mathf.Clamp01(_useDura / _targetDura) : 0f);
					}
				}
				else if (clickType == eClickType.Release && balloonInputHeld)
				{
					StopBalloon(release: true);
				}
			}
			else
			{
				if (currentMouthItem == null)
				{
					return;
				}
				EStudentItemUseType useType;
				switch (cmdType)
				{
				case eCmdType.UseItem:
					useType = EStudentItemUseType.Type1;
					break;
				case eCmdType.UseItem2:
					useType = EStudentItemUseType.Type2;
					break;
				default:
					return;
				}
				if (GetUseDuration(useType) == 0f)
				{
					return;
				}
				switch (clickType)
				{
				case eClickType.Down:
					StartUseItem(useType);
					break;
				case eClickType.Release:
					if (IsUsingItem)
					{
						StopUseItem();
					}
					break;
				}
			}
		}
	
		if (PortDllVm.HasHookMethod("GetCmdInput")) PortDllVm.PostfixByMethod("GetCmdInput", this, new object[] { cmdType, clickType, holdTime }, null);}

	private float GetUseDuration(EStudentItemUseType useType)
	{
		if (PortDllVm.HasHookMethod("GetUseDuration")) PortDllVm.PrefixByMethod("GetUseDuration", this, new object[] { useType });
		if (UseSettings != null)
		{
			return UseSettings.GetUseDuration(useType);
		}
		if (mouthItemConfig == null)
		{
			return 0f;
		}
		if (useType == EStudentItemUseType.Type1)
		{
			if (!mouthItemConfig.UseType1)
			{
				return 0f;
			}
			return mouthItemConfig.UseType1Duration;
		}
		if (!mouthItemConfig.UseType2)
		{
			return 0f;
		}
		return mouthItemConfig.UseType2Duration;
	}

	public void StartUseItem(EStudentItemUseType useType)
	{
		if (PortDllVm.HasHookMethod("StartUseItem")) PortDllVm.PrefixByMethod("StartUseItem", this, new object[] { useType });
		if (currentMouthItem == null || base.owner.IsStun || _isHoldingUse || base.owner.BedBlocksItems || (currentMouthItem.GetComponent<BubbleGumComponent>() != null && base.owner.IsBeControlled()))
		{
			return;
		}
		float useDuration = GetUseDuration(useType);
		if (useDuration != 0f)
		{
			base.owner.GetComponent<StudentExpressionComponent>()?.OnItemActionStarted();
			mIsItemActionActive = true;
			_useType = useType;
			_targetDura = useDuration;
			if (useDuration == -1f)
			{
				UseItemSuccess(useType, infiniteDura: true);
				return;
			}
			_isHoldingUse = true;
			currentMouthItem.GetComponent<IStudentItemComponent>()?.OnItemStartUse(base.owner, useType);
		}
	
		if (PortDllVm.HasHookMethod("StartUseItem")) PortDllVm.PostfixByMethod("StartUseItem", this, new object[] { useType }, null);}

	public void StopUseItem(bool infiniteDura = false, bool stopUseAction = true)
	{
		if (PortDllVm.HasHookMethod("StopUseItem")) PortDllVm.PrefixByMethod("StopUseItem", this, new object[] { infiniteDura, stopUseAction });
		_isHoldingUse = false;
		mIsItemActionActive = false;
		IMouthItemUseSettings useSettings = UseSettings;
		if (useSettings == null || !useSettings.KeepProgressOnStop)
		{
			_useDura = 0f;
		}
		if (base.owner.isLocalPlayer)
		{
			MsgCenter.Broadcast(MsgID.OnHoldStateChanged, argument0: false, 0f);
		}
		if (stopUseAction)
		{
			currentMouthItem?.GetComponent<IStudentItemComponent>()?.OnItemStopUse(base.owner, _useType);
		}
	
		if (PortDllVm.HasHookMethod("StopUseItem")) PortDllVm.PostfixByMethod("StopUseItem", this, new object[] { infiniteDura, stopUseAction }, null);}

	public void InterruptForExpression()
	{
		if (PortDllVm.HasHookMethod("InterruptForExpression")) PortDllVm.PrefixByMethod("InterruptForExpression", this, null);
		if (!IsUsingItem)
		{
			return;
		}
		if (!BalloonAvailable)
		{
			Unit unit = currentMouthItem;
			if (unit == null || unit.UnitSubType != EUnitSubType.Balloon)
			{
				StopUseItem();
				return;
			}
		}
		balloonInputHeld = false;
		StopUseItem(infiniteDura: false, stopUseAction: false);
		base.owner.GetComponent<AnimationComponent>()?.PlayAnimSync("Eating", ESyncAnimType.Bool, "false");
		if (base.owner.isLocalPlayer)
		{
			PublishBalloonState();
		}
		else if (Authority)
		{
			PublishBalloonState();
		}
	
		if (PortDllVm.HasHookMethod("InterruptForExpression")) PortDllVm.PostfixByMethod("InterruptForExpression", this, null, null);}

	internal void FinishBalloonForUI()
	{
		if (PortDllVm.HasHookMethod("FinishBalloonForUI")) PortDllVm.PrefixByMethod("FinishBalloonForUI", this, null);
		if (base.owner == null || !base.owner.isLocalPlayer || !IsUsingItem)
		{
			return;
		}
		if (!BalloonAvailable)
		{
			Unit unit = currentMouthItem;
			if (unit == null || unit.UnitSubType != EUnitSubType.Balloon)
			{
				return;
			}
		}
		StopBalloon(release: true);
	
		if (PortDllVm.HasHookMethod("FinishBalloonForUI")) PortDllVm.PostfixByMethod("FinishBalloonForUI", this, null, null);}

	public void OnOwnerStunned()
	{
		if (PortDllVm.HasHookMethod("OnOwnerStunned")) PortDllVm.PrefixByMethod("OnOwnerStunned", this, null);
		RefreshBalloonEquipment();
		AimedItem?.OnHolderStunned(base.owner);
	
		if (PortDllVm.HasHookMethod("OnOwnerStunned")) PortDllVm.PostfixByMethod("OnOwnerStunned", this, null, null);}

	public void InterruptBalloonByChalk()
	{
		if (PortDllVm.HasHookMethod("InterruptBalloonByChalk")) PortDllVm.PrefixByMethod("InterruptBalloonByChalk", this, null);
		if (balloonUID == 0L)
		{
			Unit unit = currentMouthItem;
			if ((unit == null || unit.UnitSubType != EUnitSubType.Balloon) && !balloonInputHeld && !deferredBalloonRelease)
			{
				return;
			}
		}
		balloonInputHeld = false;
		StopUseItem(infiniteDura: false, stopUseAction: false);
		ClearBalloon();
		ClearMouthItem();
		receivedBalloonRounds = 0;
		base.owner.GetComponent<AnimationComponent>()?.PlayAnim("Eating", ESyncAnimType.Bool, "false");
		if (Authority)
		{
			PublishBalloonState(includeOperator: true);
		}
	
		if (PortDllVm.HasHookMethod("InterruptBalloonByChalk")) PortDllVm.PostfixByMethod("InterruptBalloonByChalk", this, null, null);}

	public void InterruptBubbleGum()
	{
		if (PortDllVm.HasHookMethod("InterruptBubbleGum")) PortDllVm.PrefixByMethod("InterruptBubbleGum", this, null);
		if (base.owner.isLocalPlayer && _isHoldingUse)
		{
			BubbleGumComponent bubbleGumComponent = currentMouthItem?.GetComponent<BubbleGumComponent>();
			if (bubbleGumComponent != null)
			{
				StopUseItem(infiniteDura: false, stopUseAction: false);
				bubbleGumComponent.Burst(base.owner, force: true);
			}
		}
	
		if (PortDllVm.HasHookMethod("InterruptBubbleGum")) PortDllVm.PostfixByMethod("InterruptBubbleGum", this, null, null);}

	public void UseItemSuccess(EStudentItemUseType useType, bool infiniteDura = false, bool continuesUse = false)
	{
		if (PortDllVm.HasHookMethod("UseItemSuccess")) PortDllVm.PrefixByMethod("UseItemSuccess", this, new object[] { useType, infiniteDura, continuesUse });
		_useDura = 0f;
		DealSuccessEffect(useType);
		if (balloonUID != 0L)
		{
			Unit unit = currentMouthItem;
			if (unit != null && unit.UnitSubType == EUnitSubType.Balloon)
			{
				PublishBalloonState();
			}
		}
		if (base.owner.isLocalPlayer)
		{
			MsgCenter.Broadcast(MsgID.OnHoldStateChanged, argument0: false, 0f);
		}
	
		if (PortDllVm.HasHookMethod("UseItemSuccess")) PortDllVm.PostfixByMethod("UseItemSuccess", this, new object[] { useType, infiniteDura, continuesUse }, null);}

	public void DealSuccessEffect(EStudentItemUseType useType)
	{
		if (PortDllVm.HasHookMethod("DealSuccessEffect")) PortDllVm.PrefixByMethod("DealSuccessEffect", this, new object[] { useType });
		currentMouthItem?.GetComponent<IStudentItemComponent>()?.OnItemUseSuccess(base.owner, useType);
	
		if (PortDllVm.HasHookMethod("DealSuccessEffect")) PortDllVm.PostfixByMethod("DealSuccessEffect", this, new object[] { useType }, null);}

	public void OnUsingItem(EStudentItemUseType useType)
	{
		if (PortDllVm.HasHookMethod("OnUsingItem")) PortDllVm.PrefixByMethod("OnUsingItem", this, new object[] { useType });
		currentMouthItem?.GetComponent<IStudentItemComponent>()?.OnItemUsing(base.owner, useType);
	
		if (PortDllVm.HasHookMethod("OnUsingItem")) PortDllVm.PostfixByMethod("OnUsingItem", this, new object[] { useType }, null);}

	public void FinishBlowing()
	{
		if (PortDllVm.HasHookMethod("FinishBlowing")) PortDllVm.PrefixByMethod("FinishBlowing", this, null);
		if (balloonUID == 0L)
		{
			StopUseItem();
		}
		else if (base.owner.isLocalPlayer)
		{
			StopBalloon(release: true);
		}
	
		if (PortDllVm.HasHookMethod("FinishBlowing")) PortDllVm.PostfixByMethod("FinishBlowing", this, null, null);}

	public void SetItemInMouth(Unit item)
	{
		if (PortDllVm.HasHookMethod("SetItemInMouth")) PortDllVm.PrefixByMethod("SetItemInMouth", this, new object[] { item });
		TryEquipMouthItem(item);
	
		if (PortDllVm.HasHookMethod("SetItemInMouth")) PortDllVm.PostfixByMethod("SetItemInMouth", this, new object[] { item }, null);}

	public bool TryEquipMouthItem(Unit inMouthUnit)
	{
		if (PortDllVm.HasHookMethod("TryEquipMouthItem")) PortDllVm.PrefixByMethod("TryEquipMouthItem", this, new object[] { inMouthUnit });
		if (inMouthUnit == null || !SeatInteractionUtility.CanInteract(base.owner, inMouthUnit))
		{
			return false;
		}
		IAimedMouthItem component = inMouthUnit.GetComponent<IAimedMouthItem>();
		MountingPointDataNet mount;
		if (component != null)
		{
			mount = CreateMouthMount(inMouthUnit);
			if (BackpackComponent.UsesQuickSlots(base.owner) && BackpackComponent.IsSlotMouthItem(inMouthUnit))
			{
				BackpackComponent backpackComponent = BackpackComponent.FindWorn(base.owner);
				if (backpackComponent != null)
				{
					if (!backpackComponent.TryGetMouthSlotMount(base.owner, inMouthUnit, out mount))
					{
						return false;
					}
					goto IL_006e;
				}
			}
			if (!component.CanChangeMount(base.owner, mount))
			{
				return false;
			}
			goto IL_006e;
		}
		if (BalloonAvailable)
		{
			RefreshBalloonEquipment();
		}
		if (BalloonAvailable && inMouthUnit.UnitSubType != EUnitSubType.Balloon)
		{
			previousMouthItemUID = inMouthUnit.UID;
		}
		else
		{
			SetCurrentMouthItem(inMouthUnit);
		}
		TryMountItemInMouth(inMouthUnit, sendMsg: true);
		if (currentMouthItem != inMouthUnit)
		{
			return previousMouthItemUID == inMouthUnit.UID;
		}
		return true;
		IL_006e:
		TryMountItemInMouth(inMouthUnit, sendMsg: true, mount.BackpackOrder);
		if (currentMouthItem != inMouthUnit)
		{
			return IsMouthItemSuspended(inMouthUnit);
		}
		return true;
	}

	public void ApplyTaserMount(Unit item)
	{
		if (PortDllVm.HasHookMethod("ApplyTaserMount")) PortDllVm.PrefixByMethod("ApplyTaserMount", this, new object[] { item });
		EquipAimedItem(item);
	
		if (PortDllVm.HasHookMethod("ApplyTaserMount")) PortDllVm.PostfixByMethod("ApplyTaserMount", this, new object[] { item }, null);}

	public void EquipAimedItem(Unit item)
	{
		if (PortDllVm.HasHookMethod("EquipAimedItem")) PortDllVm.PrefixByMethod("EquipAimedItem", this, new object[] { item });
		RefreshBalloonEquipment();
		if (UsesBalloonMouth)
		{
			previousMouthItemUID = item.UID;
			item.GetComponent<IAimedMouthItem>()?.OnStopHeld(base.owner);
		}
		else if (currentMouthItem != item)
		{
			StopUseItem();
			balloonInputHeld = false;
			ClearBalloon();
			previousMouthItemUID = 0uL;
			wasBalloonAvailable = false;
			ClearMouthItem();
			SetCurrentMouthItem(item);
		}
	
		if (PortDllVm.HasHookMethod("EquipAimedItem")) PortDllVm.PostfixByMethod("EquipAimedItem", this, new object[] { item }, null);}

	internal void ForgetMouthItem(Unit item)
	{
		if (PortDllVm.HasHookMethod("ForgetMouthItem")) PortDllVm.PrefixByMethod("ForgetMouthItem", this, new object[] { item });
		if (IsMouthItemSuspended(item))
		{
			previousMouthItemUID = 0uL;
		}
		if (currentMouthItem == item)
		{
			ClearMouthItem();
		}
	
		if (PortDllVm.HasHookMethod("ForgetMouthItem")) PortDllVm.PostfixByMethod("ForgetMouthItem", this, new object[] { item }, null);}

	private Unit GetPreviousMouthItem()
	{
		if (PortDllVm.HasHookMethod("GetPreviousMouthItem")) PortDllVm.PrefixByMethod("GetPreviousMouthItem", this, null);
		Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(previousMouthItemUID);
		if (unitByUID == null || !unitByUID.isActived || unitByUID.IsDead)
		{
			return null;
		}
		MountingPointDataNet mountingPointDataNet = unitByUID.GetData<RoleData>()?.NetData.MountingPointNet ?? default(MountingPointDataNet);
		if (!mountingPointDataNet.HaveValue || mountingPointDataNet.MountingUID != base.owner.UID || mountingPointDataNet.MountingPoint != EUnitPartType.Mouth)
		{
			return null;
		}
		return unitByUID;
	}

	public bool TryMountItemInMouth(Unit item, bool sendMsg = false, uint backpackOrder = 0u)
	{
		if (PortDllVm.HasHookMethod("TryMountItemInMouth")) PortDllVm.PrefixByMethod("TryMountItemInMouth", this, new object[] { item, sendMsg });
		if (item?.transform == null)
		{
			return false;
		}
		Transform mouthMountAnchor = base.owner.GetMouthMountAnchor();
		if (mouthMountAnchor == null)
		{
			return false;
		}
		MountingPointDataNet mountingPointDataNet = CreateMouthMount(item, backpackOrder);
		item.SetMountingPoint(mountingPointDataNet, sendMsg);
		return item.Parent == mouthMountAnchor;
	}

	private void SetCurrentMouthItem(Unit item)
	{
		if (PortDllVm.HasHookMethod("SetCurrentMouthItem")) PortDllVm.PrefixByMethod("SetCurrentMouthItem", this, new object[] { item });
		if (currentMouthItem != item)
		{
			currentMouthItem = item;
			mouthItemConfig = ((item != null) ? Tables.TbItem.GetOrDefault(item.ID) : null);
			NotifyMouthItemChanged();
		}
	
		if (PortDllVm.HasHookMethod("SetCurrentMouthItem")) PortDllVm.PostfixByMethod("SetCurrentMouthItem", this, new object[] { item }, null);}

	private void NotifyMouthItemChanged()
	{
		if (PortDllVm.HasHookMethod("NotifyMouthItemChanged")) PortDllVm.PrefixByMethod("NotifyMouthItemChanged", this, null);
		if (base.owner.isLocalPlayer)
		{
			MsgCenter.Broadcast(MsgID.OnMouthItemChanged);
		}
	
		if (PortDllVm.HasHookMethod("NotifyMouthItemChanged")) PortDllVm.PostfixByMethod("NotifyMouthItemChanged", this, null, null);}

	internal MountingPointDataNet CreateMouthMount(Unit item = null, uint backpackOrder = 0u)
	{
		if (PortDllVm.HasHookMethod("CreateMouthMount")) PortDllVm.PrefixByMethod("CreateMouthMount", this, null);
		return new MountingPointDataNet
		{
			HaveValue = true,
			IsInteraction = false,
			IsKinematic = true,
			IsTrigger = false,
			LayerName = "IngorePhysics",
			MountingPoint = EUnitPartType.Mouth,
			MountingUID = base.owner.UID,
			SourceDrawerUID = (item?.GetData<RoleData>().NetData.MountingPointNet.SourceDrawerUID ?? 0),
			BackpackOrder = backpackOrder,
			resetLocalScale = true,
			isSync = false
		};
	}

	public override void OnUpdate(float dt)
	{
		if (PortDllVm.HasHookMethod("OnUpdate")) PortDllVm.PrefixByMethod("OnUpdate", this, new object[] { dt });
		if (pendingPreparation)
		{
			TryPrepareBalloon();
		}
		if (base.owner.isLocalPlayer)
		{
			BalloonCooldownRemaining = Mathf.Max(0f, BalloonCooldownRemaining - dt);
		}
		if (base.owner.isLocalPlayer && (balloonInputHeld || deferredBalloonRelease) && (!BalloonAvailable || base.owner.IsStun || base.owner.BedBlocksItems || BalloonCooldownRemaining > 0f || (balloonInputHeld && (MonoSingletonT<InputManager>.Instance.FrozedAllInput || MonoSingletonT<InputManager>.Instance.FrozedPlayerInput || MonoSingletonT<InputManager>.Instance.FrozedAllWithoutBase)) || (deferredBalloonRelease && Time.unscaledTime >= deferredBalloonReleaseAt)))
		{
			StopBalloon(release: false);
		}
		RefreshBalloonEquipment();
		bool flag = base.owner.isLocalPlayer && !_isHoldingUse && (balloonInputHeld || deferredBalloonRelease) && TryStartBalloon();
		if (base.owner.isLocalPlayer && balloonInputHeld && !_isHoldingUse && balloonPressStarted >= 0.0)
		{
			float blowDuration = BubbleGumComponent.GetBlowDuration(EStudentItemUseType.Type1);
			if (blowDuration > 0f)
			{
				MsgCenter.Broadcast(MsgID.OnHoldStateChanged, argument0: true, Mathf.Clamp01(GetDeferredBalloonCharge() / blowDuration));
			}
		}
		if (BalloonAvailable && Authority && base.owner.IsStun && _isHoldingUse)
		{
			StopUseItem(infiniteDura: false, stopUseAction: false);
			PublishBalloonState();
		}
		if (currentMouthItem != null && _isHoldingUse && _targetDura > 0f)
		{
			if (!flag)
			{
				_useDura += dt;
			}
			if (currentMouthItem.UnitSubType == EUnitSubType.Balloon && !base.owner.isLocalPlayer)
			{
				_useDura = Mathf.Min(_useDura, _targetDura);
			}
			else if (_useDura >= _targetDura)
			{
				UseItemSuccess(_useType, infiniteDura: false, continuesUse: true);
			}
			if (_isHoldingUse)
			{
				OnUsingItem(_useType);
				if (base.owner.isLocalPlayer)
				{
					MsgCenter.Broadcast(MsgID.OnHoldStateChanged, argument0: true, Mathf.Clamp01(_useDura / _targetDura));
				}
			}
		}
		UpdateBalloonStateSync(dt);
	
		if (PortDllVm.HasHookMethod("OnUpdate")) PortDllVm.PostfixByMethod("OnUpdate", this, new object[] { dt }, null);}

	private void RefreshBalloonEquipment()
	{
		if (PortDllVm.HasHookMethod("RefreshBalloonEquipment")) PortDllVm.PrefixByMethod("RefreshBalloonEquipment", this, null);
		bool usesBalloonMouth = UsesBalloonMouth;
		bool flag = usesBalloonMouth != wasBalloonAvailable;
		wasBalloonAvailable = usesBalloonMouth;
		if (usesBalloonMouth & flag)
		{
			if (currentMouthItem != null && currentMouthItem.UnitSubType != EUnitSubType.Balloon)
			{
				previousMouthItemUID = currentMouthItem.UID;
			}
			balloonInputHeld = false;
			StopUseItem(infiniteDura: false, stopUseAction: false);
			ClearMouthItem();
		}
		else if (!usesBalloonMouth & flag)
		{
			balloonInputHeld = false;
			ClearBalloon();
			ClearMouthItem();
			Unit previousMouthItem = GetPreviousMouthItem();
			previousMouthItemUID = 0uL;
			SetCurrentMouthItem(previousMouthItem);
			previousMouthItem?.GetComponent<IAimedMouthItem>()?.OnItemBeHeld(base.owner);
			base.owner.GetComponent<AnimationComponent>()?.PlayAnim("Eating", ESyncAnimType.Bool, "false");
			if (base.owner.isLocalPlayer)
			{
				MsgCenter.Broadcast(MsgID.OnHoldStateChanged, argument0: false, 0f);
			}
		}
		if (flag && Authority)
		{
			PublishBalloonState(includeOperator: true);
		}
		if (flag)
		{
			NotifyMouthItemChanged();
		}
		if (usesBalloonMouth && balloonUID != 0L)
		{
			SetCurrentMouthItem(MonoSingletonT<UnitManager>.Instance.GetUnitByUID(balloonUID));
			if (!Authority && !base.owner.isLocalPlayer)
			{
				currentMouthItem?.GetComponent<BalloonComponent>()?.ApplyRounds(receivedBalloonRounds);
			}
		}
	
		if (PortDllVm.HasHookMethod("RefreshBalloonEquipment")) PortDllVm.PostfixByMethod("RefreshBalloonEquipment", this, null, null);}

	private float GetDeferredBalloonCharge()
	{
		if (PortDllVm.HasHookMethod("GetDeferredBalloonCharge")) PortDllVm.PrefixByMethod("GetDeferredBalloonCharge", this, null);
		if (!(balloonPressStarted < 0.0))
		{
			return (float)(Time.timeAsDouble - balloonPressStarted);
		}
		return deferredBalloonCharge;
	}

	private void ClearDeferredBalloonInput()
	{
		if (PortDllVm.HasHookMethod("ClearDeferredBalloonInput")) PortDllVm.PrefixByMethod("ClearDeferredBalloonInput", this, null);
		balloonPressStarted = -1.0;
		deferredBalloonCharge = 0f;
		deferredBalloonRelease = false;
	
		if (PortDllVm.HasHookMethod("ClearDeferredBalloonInput")) PortDllVm.PostfixByMethod("ClearDeferredBalloonInput", this, null, null);}

	private bool TryStartBalloon()
	{
		if (PortDllVm.HasHookMethod("TryStartBalloon")) PortDllVm.PrefixByMethod("TryStartBalloon", this, null);
		Unit unit = currentMouthItem;
		if (unit == null || unit.UnitSubType != EUnitSubType.Balloon || currentMouthItem.transform == null || !BalloonAvailable || BalloonCooldownRemaining > 0f)
		{
			return false;
		}
		StartUseItem(EStudentItemUseType.Type1);
		if (!_isHoldingUse)
		{
			return false;
		}
		bool flag = deferredBalloonRelease;
		float num = GetDeferredBalloonCharge();
		ClearDeferredBalloonInput();
		_useDura += num;
		while (_isHoldingUse && _targetDura > 0f && _useDura >= _targetDura)
		{
			float useDura = _useDura - _targetDura;
			UseItemSuccess(_useType, infiniteDura: false, continuesUse: true);
			if (_isHoldingUse)
			{
				_useDura = useDura;
			}
		}
		if (flag && _isHoldingUse)
		{
			StopBalloon(release: true);
		}
		else if (_isHoldingUse)
		{
			PublishBalloonState();
		}
		return true;
	}

	private void StopBalloon(bool release)
	{
		if (PortDllVm.HasHookMethod("StopBalloon")) PortDllVm.PrefixByMethod("StopBalloon", this, new object[] { release });
		if (balloonInputHeld)
		{
			Camera camera = base.owner.GetComponent<CameraComponent>()?.MainCamera;
			BalloonReleaseDirection = ((camera != null) ? camera.transform.forward : base.owner.transform.forward);
		}
		balloonInputHeld = false;
		if (!release)
		{
			ClearDeferredBalloonInput();
		}
		if (!_isHoldingUse && balloonPressStarted >= 0.0)
		{
			deferredBalloonCharge = GetDeferredBalloonCharge();
			balloonPressStarted = -1.0;
			deferredBalloonRelease = true;
			deferredBalloonReleaseAt = Time.unscaledTime + 10f;
			MsgCenter.Broadcast(MsgID.OnHoldStateChanged, argument0: false, 0f);
			return;
		}
		Unit unit = currentMouthItem;
		if (unit == null || unit.UnitSubType != EUnitSubType.Balloon)
		{
			if (base.owner.isLocalPlayer)
			{
				MsgCenter.Broadcast(MsgID.OnHoldStateChanged, argument0: false, 0f);
			}
			return;
		}
		StopUseItem(infiniteDura: false, release && _isHoldingUse && !base.owner.IsStun);
		if (balloonUID != 0L)
		{
			PublishBalloonState();
		}
	
		if (PortDllVm.HasHookMethod("StopBalloon")) PortDllVm.PostfixByMethod("StopBalloon", this, new object[] { release }, null);}

	internal void PrepareBalloonOnServer(uint press)
	{
		if (PortDllVm.HasHookMethod("PrepareBalloonOnServer")) PortDllVm.PrefixByMethod("PrepareBalloonOnServer", this, new object[] { press });
		if (Authority && press != 0 && (lastPreparePress == 0 || (int)(press - lastPreparePress) > 0))
		{
			lastPreparePress = press;
			pendingPreparation = true;
			TryPrepareBalloon();
		}
	
		if (PortDllVm.HasHookMethod("PrepareBalloonOnServer")) PortDllVm.PostfixByMethod("PrepareBalloonOnServer", this, new object[] { press }, null);}

	private void TryPrepareBalloon()
	{
		if (PortDllVm.HasHookMethod("TryPrepareBalloon")) PortDllVm.PrefixByMethod("TryPrepareBalloon", this, null);
		if (!BalloonAvailable || base.owner.IsStun)
		{
			pendingPreparation = false;
			return;
		}
		RefreshBalloonEquipment();
		EnsureBalloon();
		if (balloonUID != 0L)
		{
			pendingPreparation = false;
			PublishBalloonState(includeOperator: true);
		}
	
		if (PortDllVm.HasHookMethod("TryPrepareBalloon")) PortDllVm.PostfixByMethod("TryPrepareBalloon", this, null, null);}

	internal void AcceptBalloonBlow(BalloonBlowState_S2C state)
	{
		if (PortDllVm.HasHookMethod("AcceptBalloonBlow")) PortDllVm.PrefixByMethod("AcceptBalloonBlow", this, new object[] { state });
		if (balloonUID != 0L && state.balloonUID == balloonUID && BalloonAvailable)
		{
			state.playerUID = base.owner.UID;
			ApplyBalloonState(state);
			PublishBalloonState();
		}
	
		if (PortDllVm.HasHookMethod("AcceptBalloonBlow")) PortDllVm.PostfixByMethod("AcceptBalloonBlow", this, new object[] { state }, null);}

	internal void AcceptBalloonLaunch(BalloonLaunch_C2S result, NetworkConnectionToClient source)
	{
		if (PortDllVm.HasHookMethod("AcceptBalloonLaunch")) PortDllVm.PrefixByMethod("AcceptBalloonLaunch", this, new object[] { result, source });
		if (balloonUID != 0L && balloonUID == result.launch.balloonUID && BalloonAvailable)
		{
			BalloonComponent obj = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(balloonUID)?.GetComponent<BalloonComponent>();
			if (obj != null && obj.AcceptLaunch(base.owner.UID, result))
			{
				MonoSingletonT<RoomManager>.Instance.BroadcastToAllExcept(result.launch, source, includeHost: false);
				OnBalloonReleased();
			}
		}
	
		if (PortDllVm.HasHookMethod("AcceptBalloonLaunch")) PortDllVm.PostfixByMethod("AcceptBalloonLaunch", this, new object[] { result, source }, null);}

	private void EnsureBalloon()
	{
		if (PortDllVm.HasHookMethod("EnsureBalloon")) PortDllVm.PrefixByMethod("EnsureBalloon", this, null);
		if (balloonUID != 0L && MonoSingletonT<UnitManager>.Instance.GetUnitByUID(balloonUID) != null)
		{
			return;
		}
		Transform partRoot = base.owner.GetPartRoot(EUnitPartType.Mouth);
		if (!(partRoot == null))
		{
			Unit unit = MonoSingletonT<UnitManager>.Instance.CreateCommonUnitDirectly(6017, partRoot.position, Vector3.zero, delegate(ref UnitDataNet data)
			{
				data.CreaterUID = base.owner.UID;
				data.IsInteraction = false;
				data.IgnoreSync = true;
				data.MountingPointNet = CreateMouthMount();
			});
			balloonUID = unit?.UID ?? 0;
			SetCurrentMouthItem(unit);
			TryMountItemInMouth(unit);
		}
	
		if (PortDllVm.HasHookMethod("EnsureBalloon")) PortDllVm.PostfixByMethod("EnsureBalloon", this, null, null);}

	public void OnBalloonReleased()
	{
		if (PortDllVm.HasHookMethod("OnBalloonReleased")) PortDllVm.PrefixByMethod("OnBalloonReleased", this, null);
		ClearBalloon(recycle: false);
		ClearMouthItem();
		if (base.owner.isLocalPlayer)
		{
			BalloonCooldownRemaining = Mathf.Max(0f, SingletonT<RoomRuleDataManager>.Instance.GetCurrentFloatValue(ERoomRuleId.StudentQQLQCL));
		}
		if (Authority)
		{
			PublishBalloonState();
		}
	
		if (PortDllVm.HasHookMethod("OnBalloonReleased")) PortDllVm.PostfixByMethod("OnBalloonReleased", this, null, null);}

	private void ClearBalloon(bool recycle = true)
	{
		if (PortDllVm.HasHookMethod("ClearBalloon")) PortDllVm.PrefixByMethod("ClearBalloon", this, new object[] { recycle });
		pendingPreparation = false;
		ClearDeferredBalloonInput();
		ulong num = balloonUID;
		balloonUID = 0uL;
		Unit unit = currentMouthItem;
		if (unit != null && unit.UID == num)
		{
			SetCurrentMouthItem(null);
		}
		if (recycle && Authority && num != 0L)
		{
			Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(num);
			if (unitByUID?.GetData<RoleData>()?.NetData.CreaterUID == base.owner.UID)
			{
				unitByUID.SyncBack();
			}
		}
	
		if (PortDllVm.HasHookMethod("ClearBalloon")) PortDllVm.PostfixByMethod("ClearBalloon", this, new object[] { recycle }, null);}

	private void UpdateBalloonStateSync(float dt)
	{
		if (PortDllVm.HasHookMethod("UpdateBalloonStateSync")) PortDllVm.PrefixByMethod("UpdateBalloonStateSync", this, new object[] { dt });
		if (Authority)
		{
			mBalloonSyncRemaining -= dt;
			if (BalloonAvailable && mBalloonSyncRemaining <= 0f)
			{
				PublishBalloonState();
			}
		}
	
		if (PortDllVm.HasHookMethod("UpdateBalloonStateSync")) PortDllVm.PostfixByMethod("UpdateBalloonStateSync", this, new object[] { dt }, null);}

	private void PublishBalloonState(bool includeOperator = false)
	{
		if (PortDllVm.HasHookMethod("PublishBalloonState")) PortDllVm.PrefixByMethod("PublishBalloonState", this, new object[] { includeOperator });
		BalloonComponent balloonComponent = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(balloonUID)?.GetComponent<BalloonComponent>();
		BalloonBlowState_S2C balloonBlowState_S2C = new BalloonBlowState_S2C
		{
			playerUID = base.owner.UID,
			balloonUID = balloonUID,
			completedRounds = (balloonComponent?.CompletedRounds ?? 0),
			progress = ((_targetDura > 0f) ? Mathf.Clamp01(_useDura / _targetDura) : 0f),
			isBlowing = (balloonUID != 0L && _isHoldingUse)
		};
		mBalloonSyncRemaining = (balloonBlowState_S2C.isBlowing ? 0.25f : 1f);
		if (!Authority)
		{
			if (base.owner.isLocalPlayer && balloonUID != 0L)
			{
				MonoSingletonT<RoomManager>.Instance.SendToServer(new BalloonBlowResult_C2S
				{
					state = balloonBlowState_S2C
				});
			}
		}
		else
		{
			RoomManager instance = MonoSingletonT<RoomManager>.Instance;
			NetworkConnectionToClient connection = (includeOperator ? null : instance.CurrentRoom?.GetConnectByPlayerUID(base.owner.UID));
			instance.BroadcastToAllExcept(balloonBlowState_S2C, connection, includeHost: false);
		}
	
		if (PortDllVm.HasHookMethod("PublishBalloonState")) PortDllVm.PostfixByMethod("PublishBalloonState", this, new object[] { includeOperator }, null);}

	public void ApplyBalloonState(BalloonBlowState_S2C state)
	{
		if (PortDllVm.HasHookMethod("ApplyBalloonState")) PortDllVm.PrefixByMethod("ApplyBalloonState", this, new object[] { state });
		int num = Mathf.Clamp(state.completedRounds, 0, ConfigManager.PlayerEffectSetting.bubbleMaxBlowCount - 1);
		if (base.owner.isLocalPlayer)
		{
			if (state.balloonUID == balloonUID)
			{
				return;
			}
			if (balloonUID != 0L)
			{
				ClearBalloon(recycle: false);
				ClearMouthItem();
			}
			if (state.balloonUID == 0L)
			{
				balloonInputHeld = false;
			}
		}
		balloonUID = state.balloonUID;
		receivedBalloonRounds = num;
		RefreshBalloonEquipment();
		if (BalloonAvailable || balloonUID != 0L)
		{
			_useType = EStudentItemUseType.Type1;
			_targetDura = BubbleGumComponent.GetBlowDuration(EStudentItemUseType.Type1);
			_useDura = Mathf.Clamp01(state.progress) * _targetDura;
			_isHoldingUse = state.isBlowing;
			SetCurrentMouthItem(MonoSingletonT<UnitManager>.Instance.GetUnitByUID(balloonUID));
			currentMouthItem?.GetComponent<BalloonComponent>()?.ApplyRounds(receivedBalloonRounds);
			if (base.owner.isLocalPlayer && !_isHoldingUse && !balloonInputHeld)
			{
				MsgCenter.Broadcast(MsgID.OnHoldStateChanged, argument0: false, 0f);
			}
		}
	
		if (PortDllVm.HasHookMethod("ApplyBalloonState")) PortDllVm.PostfixByMethod("ApplyBalloonState", this, new object[] { state }, null);}

	public void ForceDropItem()
	{
		if (PortDllVm.HasHookMethod("ForceDropItem")) PortDllVm.PrefixByMethod("ForceDropItem", this, null);
		if (BalloonAvailable)
		{
			balloonInputHeld = false;
			ClearDeferredBalloonInput();
			StopUseItem(infiniteDura: false, stopUseAction: false);
			if (base.owner.isLocalPlayer)
			{
				PublishBalloonState();
			}
		}
		else if (currentMouthItem != null)
		{
			currentMouthItem?.GetComponent<BubbleGumComponent>()?.ResetScore();
			currentMouthItem?.GetComponent<IStudentItemComponent>()?.OnItemStopUse(base.owner, _useType);
		}
	
		if (PortDllVm.HasHookMethod("ForceDropItem")) PortDllVm.PostfixByMethod("ForceDropItem", this, null, null);}

	public override void OnResetData()
	{
		if (PortDllVm.HasHookMethod("OnResetData")) PortDllVm.PrefixByMethod("OnResetData", this, null);
		ClearBalloon();
		Unit unit = currentMouthItem;
		if (unit == null || unit.UnitSubType != EUnitSubType.Balloon)
		{
			currentMouthItem?.SyncBack();
		}
		if (previousMouthItemUID != 0L && (Authority || base.owner.isLocalPlayer))
		{
			GetPreviousMouthItem()?.SyncBack();
		}
		ClearMouthItem();
		previousMouthItemUID = 0uL;
		wasBalloonAvailable = (balloonInputHeld = false);
		BalloonCooldownRemaining = 0f;
		if (Authority && base.owner.isPlayer)
		{
			PublishBalloonState(includeOperator: true);
		}
		if (base.owner.isLocalPlayer)
		{
			MsgCenter.Broadcast(MsgID.OnHoldStateChanged, argument0: false, 0f);
			MsgCenter.Broadcast(MsgID.OnStopHoldItem);
		}
	
		if (PortDllVm.HasHookMethod("OnResetData")) PortDllVm.PostfixByMethod("OnResetData", this, null, null);}

	public override void OnPassive()
	{
		if (PortDllVm.HasHookMethod("OnPassive")) PortDllVm.PrefixByMethod("OnPassive", this, null);
		MsgCenter.UnRegister(100, this);
		if (mUIManager != null)
		{
			mUIManager.OperationWindowOpening -= FinishBalloonForUI;
			mUIManager = null;
		}
		ClearBalloon();
		ClearMouthItem();
		previousMouthItemUID = 0uL;
		wasBalloonAvailable = (balloonInputHeld = false);
		if (base.owner.isLocalPlayer)
		{
			MsgCenter.Broadcast(MsgID.OnHoldStateChanged, argument0: false, 0f);
			MsgCenter.Broadcast(MsgID.OnStopHoldItem);
		}
	
		if (PortDllVm.HasHookMethod("OnPassive")) PortDllVm.PostfixByMethod("OnPassive", this, null, null);}
}
