using System.Collections.Generic;
using Mirror;
using UnityEngine;
using WorstClassEver.Music;
using cfg;

public class StudentItemUseComponent : UnitComponent
{
	internal const float ForcedDropUpSpeed = 5f;

	private const float RelaxedFoodViewportScale = 2f;

	private const float ToiletEatLookDownPitch = 30f;

	private const double BackpackDropHoldSeconds = 1.0;

	public Unit currentHoldUnit;

	public Item holdItemConfig;

	public ItemData itemData;

	public float _useDura;

	public float _targetDura;

	public bool _isHoldingUse;

	private EStudentItemUseType _useType;

	private readonly HashSet<eCmdType> pressedUseInputs = new HashSet<eCmdType>();

	private readonly HashSet<eCmdType> blockedUseInputs = new HashSet<eCmdType>();

	private InputManager useInputManager;

	private ulong backpackDropUID;

	private double backpackDropStartedAt;

	private ulong pendingConveyorReturn;

	private static ulong conveyorRequestSequence;

	private ConveyorReturn_C2S pendingConveyorRequest;

	private float conveyorCheckAt;

	private bool conveyorWasSitting;

	private bool conveyorQuerying;

	private ThrowTrajectoryPreview throwPreview;

	private bool mIsItemActionActive;

	public float _tempBlockInterect;

	internal bool IsPrimaryUsePressed
	{
		get
		{
			if (useInputManager != null && useInputManager.IsUseActionPressed(eCmdType.UseItem))
			{
				return IsUseInputHeld(eCmdType.UseItem);
			}
			return false;
		}
	}

	internal bool IsSweeping
	{
		get
		{
			if (_isHoldingUse)
			{
				Unit unit = currentHoldUnit;
				if (unit == null)
				{
					return false;
				}
				return unit.UnitSubType == EUnitSubType.Broom;
			}
			return false;
		}
	}

	private bool IsHoldingPlayerBroom
	{
		get
		{
			if (base.owner.isPlayer)
			{
				Unit unit = currentHoldUnit;
				if (unit == null)
				{
					return false;
				}
				return unit.UnitSubType == EUnitSubType.Broom;
			}
			return false;
		}
	}

	public bool IsUsingItem
	{
		get
		{
			if (!_isHoldingUse)
			{
				return mIsItemActionActive;
			}
			return true;
		}
	}

	internal bool IsItemUseCameraLocked
	{
		get
		{
			if (!_isHoldingUse || currentHoldUnit == null || !currentHoldUnit.isActived || holdItemConfig == null)
			{
				return false;
			}
			return currentHoldUnit.GetComponent<ThrowablePeelFoodComponent>()?.RequiresEatingView ?? holdItemConfig.LockCameraOnUsing;
		}
	}

	internal override bool ShouldRunUpdate
	{
		get
		{
			if (CampusGateLayoutComponent.ActiveLayout != null && !base.owner.isLocalPlayer && !(useInputManager != null) && backpackDropUID == 0L && !_isHoldingUse)
			{
				return _tempBlockInterect > 0f;
			}
			return true;
		}
	}

	internal override bool ShouldRunLateUpdate
	{
		get
		{
			if (CampusGateLayoutComponent.ActiveLayout != null && !base.owner.isLocalPlayer)
			{
				return throwPreview != null;
			}
			return true;
		}
	}

	private bool CanUseBackpack
	{
		get
		{
			InputManager inputManager = useInputManager;
			if ((object)inputManager == null || !inputManager.CanUseItemInput || base.owner.BedBlocksItems || base.owner.BodyActionsBlocked || base.owner.IsStun || IsUsingItem || _tempBlockInterect > 0f || pendingConveyorReturn != 0L)
			{
				return false;
			}
			MouthItemUseComponent component = base.owner.GetComponent<MouthItemUseComponent>();
			if (component == null || !component.BalloonAvailable)
			{
				if (component != null && component.HasUsePriority)
				{
					if (BackpackComponent.UsesQuickSlots(base.owner))
					{
						return BackpackComponent.GetEquippedMouthSlot(base.owner) != null;
					}
					return false;
				}
				return true;
			}
			return false;
		}
	}

	internal bool CanStoreHeldItem
	{
		get
		{
			if (BackpackComponent.CanStoreItem(base.owner, currentHoldUnit))
			{
				return CanUseBackpack;
			}
			return false;
		}
	}

	internal static bool IsPickupOnly(Unit item)
	{
		if (item == null)
		{
			return false;
		}
		return item.UnitSubType == EUnitSubType.CampusSpeaker;
	}

	public bool IsUseInputHeld(eCmdType command)
	{
		if (pressedUseInputs.Contains(command))
		{
			return !blockedUseInputs.Contains(command);
		}
		return false;
	}

	public override void OnLateUpdate(float iDt)
	{
		base.OnLateUpdate(iDt);
		if (!base.owner.isLocalPlayer || currentHoldUnit == null)
		{
			throwPreview?.Hide();
			return;
		}
		Camera mainCamera = MonoSingletonT<SceneManager>.Instance.MainCamera;
		HotPotPlateComponent component = currentHoldUnit.GetComponent<HotPotPlateComponent>();
		ThrowablePeelFoodComponent component2 = currentHoldUnit.GetComponent<ThrowablePeelFoodComponent>();
		bool flag = component != null || currentHoldUnit.GetComponent<SmokeComponent>() != null || currentHoldUnit.GetComponent<FlashbangComponent>() != null || currentHoldUnit.GetComponent<InkComponent>() != null || (component2 != null && component2.IsPeel) || (currentHoldUnit.GetComponent<ExamAnswerItemComponent>()?.CanThrow ?? false);
		MouthItemUseComponent component3 = base.owner.GetComponent<MouthItemUseComponent>();
		Rigidbody rigidbody = currentHoldUnit.GetComponent<ForceComponent>()?.rigidBody;
		bool num;
		if (!base.owner.BedBlocksItems && flag && !(mainCamera == null) && !base.owner.IsStun && pendingConveyorReturn == 0L && !(_tempBlockInterect > 0f) && (component3 == null || !component3.BalloonAvailable) && component3?.currentMouthItem == null)
		{
			if (component == null)
			{
				if (!(rigidbody == null))
				{
					Item item = holdItemConfig;
					if (item != null)
					{
						num = !item.UseType1;
						goto IL_0177;
					}
				}
			}
			else if (component.CanThrow(base.owner))
			{
				InputManager inputManager = useInputManager;
				if ((object)inputManager != null)
				{
					num = !inputManager.CanUseItemInput;
					goto IL_0177;
				}
			}
		}
		goto IL_0179;
		IL_0177:
		if (!num)
		{
			if (throwPreview == null)
			{
				throwPreview = new ThrowTrajectoryPreview();
			}
			throwPreview.Show(currentHoldUnit, base.owner, mainCamera, rigidbody, component != null);
			return;
		}
		goto IL_0179;
		IL_0179:
		throwPreview?.Hide();
	}

	public override void OnActive()
	{
		base.OnActive();
		mIsItemActionActive = false;
		if (base.owner.isLocalPlayer)
		{
			UnregisterUseInputEvents();
			useInputManager = MonoSingletonT<InputManager>.Instance;
			useInputManager.UseInputSuspended += SuspendUseInput;
			useInputManager.BlockedUseInputReleased += ClearUseInputState;
			MsgCenter.Register<eCmdType, eClickType, float>(100, GetCmdInput);
		}
	}

	public override void OnPassive()
	{
		CancelPendingConveyorReturn();
		UnregisterUseInputEvents();
		ClearInvalidHeldItem();
		ExamAnswerItemComponent examAnswerItemComponent = currentHoldUnit?.GetComponent<ExamAnswerItemComponent>();
		if (examAnswerItemComponent != null)
		{
			examAnswerItemComponent.DropIfHeldBy(base.owner.UID);
			if (base.owner.isLocalPlayer)
			{
				examAnswerItemComponent.OnOwnershipLost();
			}
			ClearHandItem(backItem: false);
		}
		else
		{
			Unit unit = currentHoldUnit;
			if (unit != null && unit.GetData<RoleData>()?.NetData.DrawerReturnMount.HaveValue == true && currentHoldUnit.GetComponent<HotPotIngredientComponent>() == null && currentHoldUnit.GetComponent<HotPotPlateComponent>() == null)
			{
				if (NetRuntime.IsServer)
				{
					currentHoldUnit.ClearMountingPos(resetScale: true);
				}
				ClearHandItem(backItem: false);
			}
		}
		if (base.owner.isPlayer && currentHoldUnit?.GetComponent<StudentItemComponent>() != null && currentHoldUnit.GetComponent<HotPotIngredientComponent>() == null && currentHoldUnit.GetComponent<HotPotPlateComponent>() == null)
		{
			ClearHandItem(backItem: false);
		}
		base.OnPassive();
		mIsItemActionActive = false;
		throwPreview?.Dispose();
		throwPreview = null;
		pressedUseInputs.Clear();
		blockedUseInputs.Clear();
		pendingConveyorReturn = 0uL;
		currentHoldUnit?.GetComponent<PenComponent>()?.OnStopHeld(base.owner);
		if (currentHoldUnit?.GetComponent<HotPotIngredientComponent>() == null && currentHoldUnit?.GetComponent<HotPotPlateComponent>() == null)
		{
			currentHoldUnit?.Back();
		}
		MsgCenter.UnRegister(100, this);
		currentHoldUnit = null;
		holdItemConfig = null;
		itemData = null;
		_useDura = 0f;
		_targetDura = 0f;
		_isHoldingUse = false;
		if (base.owner.isLocalPlayer)
		{
			MsgCenter.Broadcast(MsgID.OnStopHoldItem);
		}
		_tempBlockInterect = 0f;
	}

	public override void OnRecycle()
	{
		CancelPendingConveyorReturn();
		throwPreview?.Dispose();
		throwPreview = null;
		base.OnRecycle();
	}

	private bool UpdateUseInputState(eCmdType cmdType, eClickType clickType)
	{
		if (cmdType == eCmdType.UseItem || cmdType == eCmdType.UseItem2)
		{
			switch (clickType)
			{
			case eClickType.Release:
			{
				bool flag = pressedUseInputs.Remove(cmdType);
				if (blockedUseInputs.Remove(cmdType) || !flag)
				{
					return false;
				}
				break;
			}
			case eClickType.Down:
			case eClickType.Hold:
				RefreshUseInputState();
				pressedUseInputs.Add(cmdType);
				if (blockedUseInputs.Contains(cmdType))
				{
					return false;
				}
				break;
			}
		}
		return true;
	}

	internal BackpackComponent GetBackpackDropTarget()
	{
		if (currentHoldUnit == null)
		{
			InputManager inputManager = useInputManager;
			if ((object)inputManager != null && inputManager.CanUseItemInput && !(_tempBlockInterect > 0f) && pendingConveyorReturn == 0L && !ExamPaperView.IsViewingPaper)
			{
				MouthItemUseComponent component = base.owner.GetComponent<MouthItemUseComponent>();
				if (component == null || !component.BalloonAvailable)
				{
					BackpackComponent backpackComponent = BackpackComponent.FindWorn(base.owner);
					if (backpackComponent == null || !backpackComponent.CanDrop(base.owner))
					{
						return null;
					}
					return backpackComponent;
				}
			}
		}
		return null;
	}

	private void UpdateBackpackDrop()
	{
		if (backpackDropUID != 0L)
		{
			BackpackComponent backpackDropTarget = GetBackpackDropTarget();
			bool holding = backpackDropTarget != null && useInputManager.IsUseActionPressed(eCmdType.ThrowItem) && !useInputManager.IsUseActionPressed(eCmdType.Interect1) && !useInputManager.IsUseActionPressed(eCmdType.UseItem) && !useInputManager.IsUseActionPressed(eCmdType.UseItem2);
			if (AdvanceBackpackDrop(backpackDropTarget?.owner.UID ?? 0, holding, Time.unscaledTimeAsDouble) && backpackDropTarget.TryDrop(base.owner))
			{
				useInputManager.QueueInteractionPulse();
			}
		}
	}

	private bool AdvanceBackpackDrop(ulong bagUID, bool holding, double now)
	{
		if (!holding || bagUID != backpackDropUID)
		{
			CancelBackpackDrop();
			return false;
		}
		double num = now - backpackDropStartedAt;
		if (num < 1.0)
		{
			float argument = Mathf.Clamp01((float)(num / 1.0));
			MsgCenter.Broadcast(MsgID.OnHoldStateChanged, argument0: true, argument);
			return false;
		}
		CancelBackpackDrop();
		return true;
	}

	private void CancelBackpackDrop()
	{
		if (backpackDropUID != 0L)
		{
			backpackDropUID = 0uL;
			MsgCenter.Broadcast(MsgID.OnHoldStateChanged, argument0: false, 0f);
		}
	}

	private void StoreHeldItem(BackpackComponent bag)
	{
		currentHoldUnit.SetMountingPoint(bag.StorageMount(currentHoldUnit));
		ClearHandItem(backItem: false);
	}

	private void TakeBackpackItem(BackpackComponent bag, Unit item)
	{
		if (bag.CanWithdraw(base.owner, item))
		{
			if (BackpackComponent.IsSlotMouthItem(item))
			{
				base.owner.GetComponent<MouthItemUseComponent>()?.TryEquipMouthItem(item);
			}
			else
			{
				item.GetComponent<StudentItemComponent>()?.TakeInHand(base.owner);
			}
		}
	}

	private void ToggleBackpackSlot(BackpackComponent bag, Unit item)
	{
		if (item == null)
		{
			return;
		}
		Unit equippedMouthSlot = BackpackComponent.GetEquippedMouthSlot(base.owner);
		if (equippedMouthSlot != null)
		{
			if (!bag.CanStore(base.owner, equippedMouthSlot))
			{
				return;
			}
			equippedMouthSlot.SetMountingPoint(bag.StorageMount(equippedMouthSlot));
			if (equippedMouthSlot == item)
			{
				return;
			}
		}
		if (currentHoldUnit != null)
		{
			if (!bag.CanStore(base.owner, currentHoldUnit))
			{
				return;
			}
			bool num = currentHoldUnit == item;
			StoreHeldItem(bag);
			if (num)
			{
				return;
			}
		}
		TakeBackpackItem(bag, item);
	}

	private void ReadBackpackSlotInput()
	{
		if (!base.owner.isLocalPlayer || !CanUseBackpack || ExamPaperView.IsViewingPaper || !BackpackComponent.UsesQuickSlots(base.owner))
		{
			return;
		}
		for (int i = 0; i < 9; i++)
		{
			if (Input.GetKeyDown((KeyCode)(49 + i)) || Input.GetKeyDown((KeyCode)(257 + i)))
			{
				BackpackComponent backpackComponent = BackpackComponent.FindWorn(base.owner);
				if (backpackComponent != null && i < backpackComponent.Capacity)
				{
					ToggleBackpackSlot(backpackComponent, backpackComponent.GetQuickSlots(base.owner)[i]);
				}
				break;
			}
		}
	}

	internal BackpackComponent GetGamepadBackpackActionTarget(out bool available)
	{
		available = false;
		if (!CanUseBackpack || (currentHoldUnit != null && !BackpackComponent.CanStoreItem(base.owner, currentHoldUnit)))
		{
			return null;
		}
		BackpackComponent backpackComponent = BackpackComponent.FindWorn(base.owner);
		if (backpackComponent == null)
		{
			return null;
		}
		if (currentHoldUnit == null)
		{
			available = backpackComponent.CanWithdraw(base.owner, backpackComponent.LatestItem);
			if (!available)
			{
				return null;
			}
			return backpackComponent;
		}
		available = backpackComponent.CanStore(base.owner, currentHoldUnit);
		return backpackComponent;
	}

	private void GetCmdInput(eCmdType cmdType, eClickType clickType, float holdTime)
	{
		if (!UpdateUseInputState(cmdType, clickType) || (useInputManager != null && !useInputManager.CanUseItemInput && clickType != eClickType.Release) || base.owner.BedBlocksItems)
		{
			return;
		}
		MouthItemUseComponent component = base.owner.GetComponent<MouthItemUseComponent>();
		if ((component != null && component.BalloonAvailable) || _tempBlockInterect > 0f || pendingConveyorReturn != 0L)
		{
			return;
		}
		if (cmdType == eCmdType.UseItem2)
		{
			InputManager inputManager = useInputManager;
			if ((object)inputManager != null && inputManager.ActionFromGamepad(cmdType))
			{
				BackpackComponent gamepadBackpackActionTarget = GetGamepadBackpackActionTarget(out var available);
				if (gamepadBackpackActionTarget != null)
				{
					if (clickType == eClickType.Down)
					{
						blockedUseInputs.Add(cmdType);
						if (currentHoldUnit == null)
						{
							TakeBackpackItem(gamepadBackpackActionTarget, gamepadBackpackActionTarget.LatestItem);
						}
						else if (available)
						{
							StoreHeldItem(gamepadBackpackActionTarget);
						}
					}
					return;
				}
			}
		}
		if (cmdType == eCmdType.ThrowItem && clickType == eClickType.Down)
		{
			BackpackComponent backpackDropTarget = GetBackpackDropTarget();
			if (backpackDropTarget != null)
			{
				backpackDropUID = backpackDropTarget.owner.UID;
				backpackDropStartedAt = Time.unscaledTimeAsDouble;
				MsgCenter.Broadcast(MsgID.OnHoldStateChanged, argument0: true, 0f);
				return;
			}
		}
		if (holdItemConfig == null || currentHoldUnit == null)
		{
			return;
		}
		ExamAnswerItemComponent component2 = currentHoldUnit.GetComponent<ExamAnswerItemComponent>();
		if (component2 != null && component2.HandleInput(base.owner, cmdType, clickType))
		{
			return;
		}
		if (currentHoldUnit.GetComponent<HotPotPlateComponent>() != null)
		{
			switch (cmdType)
			{
			case eCmdType.UseItem:
				if (clickType == eClickType.Down)
				{
					StartUseItem(EStudentItemUseType.Type1);
				}
				return;
			default:
				return;
			case eCmdType.ThrowItem:
				break;
			}
		}
		if (clickType == eClickType.Down && cmdType == eCmdType.ThrowItem && currentHoldUnit.GetComponent<PlungerComponent>() != null)
		{
			ReturnItem();
			return;
		}
		if (clickType == eClickType.Down && cmdType == eCmdType.ThrowItem)
		{
			ToiletFoodComponent component3 = currentHoldUnit.GetComponent<ToiletFoodComponent>();
			if (component3 != null && component3.IsLeftovers)
			{
				TryDropItemInPlace(fromLeftoversQ: true);
				return;
			}
		}
		if (clickType == eClickType.Down && base.owner.IsSitting && cmdType == eCmdType.ThrowItem && TryRequestConveyorReturn())
		{
			return;
		}
		switch (cmdType)
		{
		case eCmdType.ThrowItem:
			if (clickType == eClickType.Down)
			{
				bool num = currentHoldUnit.GetComponent<PenComponent>() != null || currentHoldUnit.GetComponent<ThrowablePeelFoodComponent>() != null;
				if (!IsHoldingPlayerBroom && (base.owner.IsSitting || base.owner.IsHalfLying))
				{
					ReturnItem();
				}
				else
				{
					DropItemInPlace();
				}
				if (num)
				{
					MonoSingletonT<AudioManager>.Instance.PlayOneShot(AudioEvents.sfx_ItemDrop_sfx);
				}
				if (base.owner.isLocalPlayer && currentHoldUnit == null)
				{
					MonoSingletonT<InputManager>.Instance.QueueInteractionPulse();
				}
			}
			break;
		case eCmdType.UseItem:
		{
			HotPotIngredientComponent component5 = currentHoldUnit.GetComponent<HotPotIngredientComponent>();
			if (component5 != null && !component5.IsCooked)
			{
				if (clickType == eClickType.Down)
				{
					component5.TryPlaceInHotPot(base.owner);
				}
				break;
			}
			MouthItemUseComponent component6 = base.owner.GetComponent<MouthItemUseComponent>();
			if ((component6 != null && component6.HasUsePriority) || !holdItemConfig.UseType1)
			{
				break;
			}
			switch (clickType)
			{
			case eClickType.Down:
				if (!CanUseHeldItem())
				{
					MonoSingletonT<GameNotifyManager>.Instance.ShowRejected(GetLookDownTip());
					break;
				}
				StartUseItem(EStudentItemUseType.Type1);
				_useType = EStudentItemUseType.Type1;
				break;
			case eClickType.Release:
				StopUseItem(holdItemConfig.UseType1Duration == -1f);
				break;
			}
			break;
		}
		case eCmdType.UseItem2:
		{
			if (currentHoldUnit.GetComponent<HotPotIngredientComponent>() != null)
			{
				break;
			}
			MouthItemUseComponent component4 = base.owner.GetComponent<MouthItemUseComponent>();
			if ((component4 != null && component4.HasUsePriority) || !holdItemConfig.UseType2)
			{
				break;
			}
			switch (clickType)
			{
			case eClickType.Down:
				if (!CanUseHeldItem())
				{
					MonoSingletonT<GameNotifyManager>.Instance.ShowRejected(GetLookDownTip());
					break;
				}
				StartUseItem(EStudentItemUseType.Type2);
				_useType = EStudentItemUseType.Type2;
				break;
			case eClickType.Release:
				StopUseItem(holdItemConfig.UseType1Duration == -1f);
				break;
			}
			break;
		}
		}
	}

	private bool CanUseHeldItem()
	{
		if (currentHoldUnit == null || holdItemConfig == null)
		{
			return false;
		}
		if (currentHoldUnit.GetComponent<ThrowablePeelFoodComponent>()?.RequiresEatingView ?? holdItemConfig.NeedLookToTarget)
		{
			return IsHeldItemInView();
		}
		return true;
	}

	private string GetLookDownTip()
	{
		return currentHoldUnit.UnitSubType switch
		{
			EUnitSubType.ExamCheatSheet => "Unit_Item_LookDownToReadCheatSheet", 
			EUnitSubType.Phone => "Unit_Item_LookDownToCheckPhone", 
			_ => GameUtility.IsDrink(currentHoldUnit.ID) ? "Unit_Item_LookDownToDrink" : "Unit_Item_LookDownToEat", 
		};
	}

	private bool IsHeldItemInView()
	{
		Camera mainCamera = MonoSingletonT<SceneManager>.Instance.MainCamera;
		if (mainCamera == null)
		{
			return false;
		}
		int num = (MonoSingletonT<ClassroomManager>.IsSingletonActive() ? MonoSingletonT<ClassroomManager>.Instance.currentFloor : 0);
		bool flag = IsHoldingFood();
		if (flag && num == 6)
		{
			CameraComponent component = base.owner.GetComponent<CameraComponent>();
			if (component != null && component.ViewPitch >= 30f)
			{
				return true;
			}
		}
		bool flag2 = flag && (ClassroomManager.IsPlaygroundFloor(num) || num == 12);
		return GameUtility.IsPointInView(mainCamera, currentHoldUnit.Position, flag2 ? 2f : 1f);
	}

	private bool IsHoldingFood()
	{
		if (currentHoldUnit?.GetComponent<FoodComponent>() == null)
		{
			return currentHoldUnit?.GetComponent<HotPotIngredientComponent>() != null;
		}
		return true;
	}

	public void StartUseItem(EStudentItemUseType useType)
	{
		if (base.owner.IsControllingRemoteDevice)
		{
			return;
		}
		ExamAnswerItemComponent examAnswerItemComponent = currentHoldUnit?.GetComponent<ExamAnswerItemComponent>();
		if (examAnswerItemComponent != null && (useType != EStudentItemUseType.Type1 || !examAnswerItemComponent.CanRead(base.owner)))
		{
			return;
		}
		HotPotPlateComponent hotPotPlateComponent = currentHoldUnit?.GetComponent<HotPotPlateComponent>();
		if (hotPotPlateComponent != null)
		{
			if (useType == EStudentItemUseType.Type1)
			{
				MouthItemUseComponent component = base.owner.GetComponent<MouthItemUseComponent>();
				if (component == null || !component.HasUsePriority)
				{
					hotPotPlateComponent.OnItemUseSuccess(base.owner, useType);
				}
			}
		}
		else
		{
			if (base.owner.BedBlocksItems)
			{
				return;
			}
			Unit unit = currentHoldUnit;
			if (unit != null && unit.GetComponent<ToiletFoodComponent>()?.IsLeftovers == true)
			{
				return;
			}
			Unit unit2 = currentHoldUnit;
			if (unit2 != null && unit2.UnitSubType == EUnitSubType.Broom && (useType != EStudentItemUseType.Type1 || holdItemConfig == null || holdItemConfig.UseType1Duration <= 0f || !BroomComponent.CanSweep(base.owner, currentHoldUnit)))
			{
				return;
			}
			PlungerComponent plungerComponent = currentHoldUnit?.GetComponent<PlungerComponent>();
			if (plungerComponent != null)
			{
				if (useType != EStudentItemUseType.Type1 || !plungerComponent.CanUseInCurrentState(base.owner))
				{
					return;
				}
				if (!plungerComponent.CanUse(base.owner, out var blockedTip))
				{
					MonoSingletonT<GameNotifyManager>.Instance.ShowRejected(blockedTip);
					return;
				}
			}
			HotPotIngredientComponent hotPotIngredientComponent = currentHoldUnit?.GetComponent<HotPotIngredientComponent>();
			if ((hotPotIngredientComponent != null && (!hotPotIngredientComponent.IsCooked || hotPotIngredientComponent.LocalRemainingBites <= 0f || useType != EStudentItemUseType.Type1)) || holdItemConfig == null || currentHoldUnit == null || (useType != EStudentItemUseType.Type1 && useType != EStudentItemUseType.Type2) || (useType == EStudentItemUseType.Type1 && !holdItemConfig.UseType1) || (useType == EStudentItemUseType.Type2 && !holdItemConfig.UseType2))
			{
				return;
			}
			base.owner.GetComponent<StudentExpressionComponent>()?.OnItemActionStarted();
			mIsItemActionActive = true;
			_useType = useType;
			float num = currentHoldUnit?.GetComponent<IHandItemUseSettings>()?.GetUseDuration(useType) ?? ((useType == EStudentItemUseType.Type1) ? holdItemConfig.UseType1Duration : holdItemConfig.UseType2Duration);
			if (base.owner.IsStudent && num > 0f && IsHoldingFood())
			{
				num = GameUtility.GetStudentEatingDuration(num);
			}
			if (holdItemConfig.UseType1 && useType == EStudentItemUseType.Type1)
			{
				if (num == -1f)
				{
					UseItemSuccess(EStudentItemUseType.Type1, infiniteDura: true);
					return;
				}
				if (num <= 0f)
				{
					UseItemSuccess(EStudentItemUseType.Type1);
					return;
				}
				_isHoldingUse = true;
				_targetDura = num;
				currentHoldUnit?.GetComponent<IStudentItemComponent>()?.OnItemStartUse(base.owner, useType);
			}
			else if (holdItemConfig.UseType2 && useType == EStudentItemUseType.Type2)
			{
				if (num == -1f)
				{
					UseItemSuccess(EStudentItemUseType.Type2, infiniteDura: true);
					return;
				}
				if (num <= 0f)
				{
					UseItemSuccess(EStudentItemUseType.Type2);
					return;
				}
				_isHoldingUse = true;
				_targetDura = num;
				currentHoldUnit?.GetComponent<IStudentItemComponent>()?.OnItemStartUse(base.owner, useType);
			}
		}
	}

	public void OnUsingItem(EStudentItemUseType useType)
	{
		currentHoldUnit?.GetComponent<IStudentItemComponent>()?.OnItemUsing(base.owner, useType);
	}

	public void UseItemSuccess(EStudentItemUseType useType, bool infiniteDura = false, bool continuesUse = false)
	{
		_useDura = 0f;
		DealSuccessEffect(useType);
		if (base.owner.isLocalPlayer)
		{
			MsgCenter.Broadcast(MsgID.OnHoldStateChanged, argument0: false, 0f);
		}
	}

	public void DealSuccessEffect(EStudentItemUseType useType)
	{
		currentHoldUnit?.GetComponent<IStudentItemComponent>()?.OnItemUseSuccess(base.owner, useType);
	}

	public void SuspendForBed()
	{
		foreach (eCmdType pressedUseInput in pressedUseInputs)
		{
			blockedUseInputs.Add(pressedUseInput);
		}
		StopUseItem();
		throwPreview?.Hide();
	}

	public void StopUseItem(bool infiniteDura = false, bool stopUseAction = true)
	{
		mIsItemActionActive = false;
		_isHoldingUse = false;
		_useDura = 0f;
		if (base.owner.isLocalPlayer)
		{
			MsgCenter.Broadcast(MsgID.OnHoldStateChanged, argument0: false, 0f);
		}
		if (stopUseAction)
		{
			currentHoldUnit?.GetComponent<IStudentItemComponent>()?.OnItemStopUse(base.owner, _useType);
		}
	}

	public void InterruptForExpression()
	{
		if (IsUsingItem)
		{
			StopUseItem();
			BlockHeldUseInputs();
		}
	}

	private bool ClearInvalidHeldItem()
	{
		if (currentHoldUnit == null)
		{
			return false;
		}
		if (currentHoldUnit.isActived && !currentHoldUnit.IsDead && currentHoldUnit.GetData<RoleData>() != null)
		{
			return false;
		}
		StopUseItem(infiniteDura: false, stopUseAction: false);
		ClearHandItem(backItem: false, stopUseAction: false);
		return true;
	}

	public void ReturnItem(bool returnImmediately = false)
	{
		if (ClearInvalidHeldItem())
		{
			return;
		}
		Unit unit = currentHoldUnit;
		if (unit != null && unit.GetComponent<ToiletFoodComponent>()?.IsLeftovers == true)
		{
			DropItemInPlace();
		}
		else
		{
			if (currentHoldUnit == null)
			{
				return;
			}
			Unit unit2 = currentHoldUnit;
			ulong uID = unit2.UID;
			StopUseItem();
			BlockHeldUseInputs();
			if (currentHoldUnit != unit2 || unit2.UID != uID || ClearInvalidHeldItem())
			{
				return;
			}
			HotPotIngredientComponent component = currentHoldUnit.GetComponent<HotPotIngredientComponent>();
			HotPotPlateComponent component2 = currentHoldUnit.GetComponent<HotPotPlateComponent>();
			if (component2 != null)
			{
				component2.Request(base.owner, HotPotOperation.Return, 0uL);
				return;
			}
			if (component != null)
			{
				component.Request(base.owner, HotPotOperation.Return, 0uL);
				return;
			}
			PenComponent component3 = currentHoldUnit.GetComponent<PenComponent>();
			if (component3 != null)
			{
				component3.EndHolding(base.owner, component3.HoldVersion, returnImmediately);
			}
			else
			{
				BookComponent component4 = currentHoldUnit.GetComponent<BookComponent>();
				if (component4 != null)
				{
					component4.OnStopHeld(base.owner);
				}
				else
				{
					currentHoldUnit.ReturnToCreateMountPos(resetScale: true);
					currentHoldUnit.GetComponent<IStudentItemComponent>()?.OnStopHeld(base.owner);
				}
			}
			currentHoldUnit = null;
			holdItemConfig = null;
			itemData = null;
			_isHoldingUse = false;
			_useDura = 0f;
			if (base.owner.isLocalPlayer)
			{
				MsgCenter.Broadcast(MsgID.OnHoldStateChanged, argument0: false, 0f);
				MsgCenter.Broadcast(MsgID.OnStopHoldItem);
			}
		}
	}

	private bool TryRequestConveyorReturn(Unit takeOut = null)
	{
		if (!ConveyorBeltComponent.CanReturnItem(currentHoldUnit))
		{
			return false;
		}
		StopUseItem();
		BlockHeldUseInputs();
		pendingConveyorReturn = currentHoldUnit.UID;
		if (++conveyorRequestSequence == 0L)
		{
			conveyorRequestSequence++;
		}
		ConveyorReturn_C2S conveyorReturn_C2S = (pendingConveyorRequest = new ConveyorReturn_C2S
		{
			requestID = conveyorRequestSequence,
			playerUID = base.owner.UID,
			itemUID = pendingConveyorReturn,
			takeOutUID = (takeOut?.UID ?? 0)
		});
		conveyorWasSitting = base.owner.IsSitting;
		conveyorQuerying = false;
		conveyorCheckAt = Time.unscaledTime + 3f;
		if (NetRuntime.IsAuthority)
		{
			MonoSingletonT<RoomManager>.Instance.GetUnitMessageHandler().OnConveyorReturn(null, conveyorReturn_C2S);
		}
		else
		{
			MonoSingletonT<RoomManager>.Instance.SendToServer(conveyorReturn_C2S);
		}
		return true;
	}

	public bool AcceptConveyorResponse(ConveyorReturn_S2C result)
	{
		if (!result.isSnapshot && pendingConveyorReturn != 0L && (base.owner.IsSitting != conveyorWasSitting || base.owner.IsDead || base.owner.IsStun || base.owner.IsBeControlled()))
		{
			conveyorQuerying = true;
			conveyorCheckAt = 0f;
		}
		if (pendingConveyorReturn != 0L && result.itemUID == pendingConveyorReturn && result.requestID == pendingConveyorRequest.requestID)
		{
			if (conveyorQuerying)
			{
				return result.isSnapshot;
			}
			return true;
		}
		return false;
	}

	private void CancelPendingConveyorReturn()
	{
		if (pendingConveyorReturn != 0L)
		{
			ConveyorReturn_C2S conveyorReturn_C2S = pendingConveyorRequest;
			conveyorReturn_C2S.queryOnly = true;
			pendingConveyorReturn = 0uL;
			StopUseItem();
			ClearHandItem(backItem: false);
			if (NetRuntime.IsAuthority)
			{
				MonoSingletonT<RoomManager>.Instance.GetUnitMessageHandler().OnConveyorReturn(null, conveyorReturn_C2S);
			}
			else if (NetRuntime.IsConnected)
			{
				MonoSingletonT<RoomManager>.Instance.SendToServer(conveyorReturn_C2S);
			}
		}
	}

	private void CheckPendingConveyorReturn()
	{
		if (pendingConveyorReturn == 0L || !base.owner.isLocalPlayer)
		{
			return;
		}
		bool flag = base.owner.IsSitting != conveyorWasSitting || base.owner.IsDead || base.owner.IsStun || base.owner.IsBeControlled();
		if (!(Time.unscaledTime < conveyorCheckAt) || (!conveyorQuerying && flag))
		{
			conveyorQuerying = true;
			conveyorCheckAt = Time.unscaledTime + 3f;
			ConveyorReturn_C2S conveyorReturn_C2S = pendingConveyorRequest;
			conveyorReturn_C2S.queryOnly = true;
			if (NetRuntime.IsAuthority)
			{
				MonoSingletonT<RoomManager>.Instance.GetUnitMessageHandler().OnConveyorReturn(null, conveyorReturn_C2S);
			}
			else if (NetRuntime.IsConnected)
			{
				MonoSingletonT<RoomManager>.Instance.SendToServer(conveyorReturn_C2S);
			}
		}
	}

	public void ReconcileConveyorReturn(ulong itemUID, Unit held)
	{
		if (pendingConveyorReturn != itemUID)
		{
			return;
		}
		pendingConveyorReturn = 0uL;
		if (currentHoldUnit != null && currentHoldUnit != held && (currentHoldUnit.UID == itemUID || currentHoldUnit.UID == pendingConveyorRequest.takeOutUID))
		{
			StopUseItem();
			ClearHandItem(backItem: false);
		}
		if (held != null && held.isActived && currentHoldUnit == null)
		{
			currentHoldUnit = held;
			holdItemConfig = Tables.TbItem.GetOrDefault(held.ID);
			itemData = held.GetData<ItemData>();
			if (base.owner.isLocalPlayer)
			{
				MsgCenter.Broadcast(MsgID.OnHoldItem, held.UID, held.ID);
			}
		}
		if (DebugUtil.IsLogEnabled)
		{
			DebugUtil.LogI($"传送带归还请求 {pendingConveyorRequest.requestID} 已完成权威核对，当前持物：{held?.UID ?? 0}");
		}
	}

	public void CompleteConveyorReturn(ulong itemUID, bool success)
	{
		if (pendingConveyorReturn == itemUID)
		{
			pendingConveyorReturn = 0uL;
		}
		if (success && currentHoldUnit != null && currentHoldUnit.UID == itemUID)
		{
			StopUseItem();
			BlockHeldUseInputs();
			currentHoldUnit.GetComponent<IStudentItemComponent>()?.OnStopHeld(base.owner);
			ClearHandItem(backItem: false, stopUseAction: false);
			if (base.owner.isLocalPlayer)
			{
				MsgCenter.Broadcast(MsgID.OnHoldStateChanged, argument0: false, 0f);
			}
		}
	}

	public override void OnUpdate(float iDt)
	{
		base.OnUpdate(iDt);
		CheckPendingConveyorReturn();
		RefreshUseInputState();
		ReadBackpackSlotInput();
		UpdateBackpackDrop();
		if (IsSweeping)
		{
			if (BroomComponent.CanSweep(base.owner, currentHoldUnit) && (!base.owner.isLocalPlayer || IsPrimaryUsePressed))
			{
				MouthItemUseComponent component = base.owner.GetComponent<MouthItemUseComponent>();
				if (component == null || !component.HasUsePriority)
				{
					goto IL_0071;
				}
			}
			StopUseItem();
			return;
		}
		goto IL_0071;
		IL_0071:
		if (base.owner.BedBlocksItems)
		{
			if (_isHoldingUse)
			{
				SuspendForBed();
			}
			return;
		}
		MouthItemUseComponent component2 = base.owner.GetComponent<MouthItemUseComponent>();
		if (component2 != null && component2.BalloonAvailable)
		{
			if (_isHoldingUse)
			{
				StopUseItem(infiniteDura: false, IsSweeping);
			}
			return;
		}
		if (_tempBlockInterect > 0f)
		{
			_tempBlockInterect -= iDt;
		}
		if (holdItemConfig == null || !_isHoldingUse || !(_targetDura > 0f))
		{
			return;
		}
		ExamAnswerItemComponent examAnswerItemComponent = currentHoldUnit?.GetComponent<ExamAnswerItemComponent>();
		if (examAnswerItemComponent != null && !CanContinueExamReading(examAnswerItemComponent))
		{
			StopUseItem();
			return;
		}
		PlungerComponent plungerComponent = currentHoldUnit?.GetComponent<PlungerComponent>();
		if (plungerComponent != null && (!plungerComponent.IsTargetValid(base.owner) || base.owner.IsStun || base.owner.IsDead || base.owner.IsBeControlled() || MonoSingletonT<InputManager>.Instance.FrozedPlayerInput))
		{
			StopUseItem();
			return;
		}
		float num = ((IsSweeping && CleaningBeatAnimation.IsPrankMusicPlaying) ? 1.5f : 1f);
		_useDura += iDt * num;
		if (_useDura > _targetDura && _targetDura != -1f)
		{
			UseItemSuccess(_useType, infiniteDura: false, continuesUse: true);
			return;
		}
		OnUsingItem(_useType);
		if (_isHoldingUse)
		{
			float argument = _useDura / _targetDura;
			if (base.owner.isLocalPlayer)
			{
				MsgCenter.Broadcast(MsgID.OnHoldStateChanged, argument0: true, argument);
			}
		}
	}

	public void HoldItem(Unit unit)
	{
		if (currentHoldUnit?.GetComponent<HotPotPlateComponent>() != null)
		{
			if (base.owner.isLocalPlayer && unit != null && unit != currentHoldUnit)
			{
				MonoSingletonT<GameNotifyManager>.Instance.ShowRejected("Tips_PutItemDown");
			}
			return;
		}
		HotPotPlateComponent hotPotPlateComponent = unit?.GetComponent<HotPotPlateComponent>();
		if (hotPotPlateComponent != null)
		{
			hotPotPlateComponent.Request(base.owner, HotPotOperation.PickUp, 0uL);
			return;
		}
		if (currentHoldUnit?.GetComponent<HotPotIngredientComponent>() != null)
		{
			if (base.owner.isLocalPlayer && unit != null && unit != currentHoldUnit)
			{
				MonoSingletonT<GameNotifyManager>.Instance.ShowRejected("Tips_PutItemDown");
			}
			return;
		}
		HotPotIngredientComponent hotPotIngredientComponent = unit?.GetComponent<HotPotIngredientComponent>();
		if (hotPotIngredientComponent != null)
		{
			if (currentHoldUnit == null)
			{
				hotPotIngredientComponent.Request(base.owner, HotPotOperation.PickUp, 0uL);
			}
			else if (base.owner.isLocalPlayer && hotPotIngredientComponent.CanPickUp(base.owner))
			{
				MonoSingletonT<GameNotifyManager>.Instance.ShowRejected("Tips_PutItemDown");
			}
		}
		else
		{
			if (pendingConveyorReturn != 0L || !SeatInteractionUtility.CanInteract(base.owner, unit))
			{
				return;
			}
			PenComponent penComponent = unit?.GetComponent<PenComponent>();
			if (penComponent != null && !penComponent.CanBeHeldBy(base.owner))
			{
				return;
			}
			if (!BackpackComponent.TryGetPickupOrder(base.owner, unit, out var order))
			{
				if (base.owner.isLocalPlayer)
				{
					MonoSingletonT<GameNotifyManager>.Instance.ShowRejected("Backpack_Full");
				}
				return;
			}
			if (unit != null && unit != currentHoldUnit && ConveyorBeltComponent.CanReturnItem(currentHoldUnit))
			{
				TryRequestConveyorReturn(unit);
				return;
			}
			Unit unit2 = currentHoldUnit;
			if (unit2 != null && unit2.UnitSubType == EUnitSubType.Book && base.owner.IsSitting)
			{
				TryReturnBook();
			}
			else if (currentHoldUnit != null)
			{
				if (IsHoldingPlayerBroom || (!base.owner.IsSitting && !base.owner.IsOnBed && MonoSingletonT<ClassroomManager>.Instance.currentFloor == 12))
				{
					if (!TryDropItemInPlace())
					{
						return;
					}
				}
				else
				{
					ReturnItem();
				}
			}
			BlockHeldUseInputs();
			currentHoldUnit = unit;
			holdItemConfig = Tables.TbItem.GetOrDefault(unit.ID);
			itemData = unit.GetData<ItemData>();
			ChangeToHandPos(unit, order);
			if (base.owner.isLocalPlayer)
			{
				MsgCenter.Broadcast(MsgID.OnHoldItem, currentHoldUnit.UID, currentHoldUnit.ID);
			}
			if (base.owner.isLocalPlayer)
			{
				MonoSingletonT<InputManager>.Instance.QueueInteractionPulse();
				unit2 = currentHoldUnit;
				AudioEvents eventName = ((unit2 != null && unit2.UnitSubType == EUnitSubType.Book) ? AudioEvents.sfx_BookPickup_sfx : AudioEvents.sfx_ItemPickup_sfx);
				MonoSingletonT<AudioManager>.Instance.PlayOneShot(eventName);
			}
		}
	}

	public void ApplyHotPotHeldItem(Unit unit)
	{
		if (currentHoldUnit != null && currentHoldUnit != unit)
		{
			ReturnItem();
		}
		BlockHeldUseInputs();
		currentHoldUnit = unit;
		holdItemConfig = Tables.TbItem.GetOrDefault(unit.ID);
		itemData = unit.GetData<ItemData>();
		unit.GetComponent<IStudentItemComponent>()?.OnItemBeHeld(base.owner);
		if (base.owner.isLocalPlayer)
		{
			MsgCenter.Broadcast(MsgID.OnHoldItem, unit.UID, unit.ID);
			MonoSingletonT<InputManager>.Instance.QueueInteractionPulse();
			MonoSingletonT<AudioManager>.Instance.PlayOneShot(AudioEvents.sfx_ItemPickup_sfx);
		}
	}

	public void BlockHeldUseInputs()
	{
		foreach (eCmdType pressedUseInput in pressedUseInputs)
		{
			blockedUseInputs.Add(pressedUseInput);
		}
	}

	private void ClearUseInputState(eCmdType command)
	{
		pressedUseInputs.Remove(command);
		blockedUseInputs.Remove(command);
	}

	private bool CanContinueExamReading(ExamAnswerItemComponent item)
	{
		if (CanUseHeldItem() && item.CanRead(base.owner, notify: false))
		{
			return IsPrimaryUsePressed;
		}
		return false;
	}

	private void RefreshUseInputState()
	{
		if (!(useInputManager == null) && Application.isFocused)
		{
			RefreshUseInputState(eCmdType.UseItem);
			RefreshUseInputState(eCmdType.UseItem2);
		}
	}

	private void RefreshUseInputState(eCmdType command)
	{
		if (blockedUseInputs.Contains(command) && useInputManager.TryGetUseControlPressed(command, out var pressed))
		{
			if (!pressed)
			{
				ClearUseInputState(command);
				return;
			}
			pressedUseInputs.Add(command);
			blockedUseInputs.Add(command);
		}
	}

	private void SuspendUseInput()
	{
		CancelBackpackDrop();
		blockedUseInputs.Add(eCmdType.UseItem);
		blockedUseInputs.Add(eCmdType.UseItem2);
		if (IsUsingItem)
		{
			StopUseItem();
		}
		(currentHoldUnit?.GetComponent<ExamAnswerItemComponent>())?.InterruptLocalInput();
	}

	private void UnregisterUseInputEvents()
	{
		CancelBackpackDrop();
		if (!(useInputManager == null))
		{
			useInputManager.UseInputSuspended -= SuspendUseInput;
			useInputManager.BlockedUseInputReleased -= ClearUseInputState;
			useInputManager = null;
		}
	}

	private void ChangeToHandPos(Unit unit, uint backpackOrder)
	{
		if (unit.UnitSubType != EUnitSubType.Book && unit.UnitSubType != EUnitSubType.Pen)
		{
			unit.SetMountingPoint(HandMount(base.owner, unit, backpackOrder));
		}
	}

	internal static MountingPointDataNet HandMount(Unit player, Unit unit, uint backpackOrder = 0u)
	{
		MountingPointDataNet result = new MountingPointDataNet
		{
			HaveValue = true,
			IsInteraction = false,
			IsKinematic = true
		};
		EUnitSubType unitSubType = unit.UnitSubType;
		result.IsTrigger = unitSubType == EUnitSubType.Ink || unitSubType == EUnitSubType.CampusSpeaker;
		result.LayerName = "IngorePhysics";
		unitSubType = unit.UnitSubType;
		result.MountingPoint = ((unitSubType != EUnitSubType.Plunger && unitSubType != EUnitSubType.Broom) ? EUnitPartType.HandPosition : EUnitPartType.StudentSnake);
		result.MountingUID = player.UID;
		result.SourceDrawerUID = unit.GetData<RoleData>().NetData.MountingPointNet.SourceDrawerUID;
		result.BackpackOrder = backpackOrder;
		result.resetLocalScale = true;
		result.isSync = false;
		return result;
	}

	public void ClearHandItem(bool backItem = true, bool stopUseAction = true)
	{
		if (_isHoldingUse)
		{
			StopUseItem(infiniteDura: false, stopUseAction: false);
		}
		throwPreview?.Hide();
		if (backItem)
		{
			currentHoldUnit.SyncBack();
		}
		if (!backItem & stopUseAction)
		{
			currentHoldUnit?.GetComponent<IStudentItemComponent>()?.OnStopHeld(base.owner);
		}
		base.owner.GetComponent<AnimationComponent>()?.ClearHoldItemAnim();
		currentHoldUnit = null;
		holdItemConfig = null;
		itemData = null;
		_useDura = 0f;
		_targetDura = 999f;
		_isHoldingUse = false;
		mIsItemActionActive = false;
		if (base.owner.isLocalPlayer)
		{
			MsgCenter.Broadcast(MsgID.OnStopHoldItem);
		}
	}

	public void ReconcileItemMount(Unit unit, MountingPointDataNet mount)
	{
		ReconcileItemMount(unit, mount, reconcileHeldItem: false);
	}

	internal void ReconcileItemMount(Unit unit, MountingPointDataNet mount, bool reconcileHeldItem)
	{
		StudentItemComponent component = unit.GetComponent<StudentItemComponent>();
		if (component == null || (!reconcileHeldItem && unit.UnitSubType != EUnitSubType.Broom && !unit.GetData<RoleData>().NetData.DrawerReturnMount.HaveValue && unit.GetComponent<ExamAnswerItemComponent>() == null && unit.GetComponent<IServerConsumedItem>() == null))
		{
			return;
		}
		bool flag = mount.HaveValue && mount.MountingUID == base.owner.UID && mount.MountingPoint != EUnitPartType.Mouth;
		if (!flag && currentHoldUnit == unit)
		{
			unit.GetComponent<ExamAnswerItemComponent>()?.OnOwnershipLost();
			StopUseItem();
			ClearHandItem(backItem: false);
			if (component.holder == base.owner)
			{
				component.holder = null;
			}
		}
		else if (flag && currentHoldUnit != unit && unit.transform != null && (unit.UnitSubType != EUnitSubType.Broom || !BroomComponent.IsBlockedDuringBreak(base.owner)))
		{
			if (currentHoldUnit != null)
			{
				StopUseItem();
				ClearHandItem(backItem: false);
			}
			BlockHeldUseInputs();
			currentHoldUnit = unit;
			holdItemConfig = Tables.TbItem.GetOrDefault(unit.ID);
			itemData = unit.GetData<ItemData>();
			component.holder = base.owner;
			unit.GetComponent<IStudentItemComponent>()?.OnItemBeHeld(base.owner);
			if (base.owner.isLocalPlayer)
			{
				MsgCenter.Broadcast(MsgID.OnHoldItem, unit.UID, unit.ID);
			}
		}
	}

	public void OnLeaveSeat()
	{
		if (currentHoldUnit != null)
		{
			EUnitSubType unitSubType = currentHoldUnit.UnitSubType;
			if (unitSubType == EUnitSubType.Book || unitSubType == EUnitSubType.Pen)
			{
				ReturnItem(returnImmediately: true);
			}
		}
	}

	public void DropItemInPlace()
	{
		TryDropItemInPlace();
	}

	private bool TryDropItemInPlace(bool fromLeftoversQ = false)
	{
		HotPotPlateComponent hotPotPlateComponent = currentHoldUnit?.GetComponent<HotPotPlateComponent>();
		if (hotPotPlateComponent != null)
		{
			StopUseItem();
			hotPotPlateComponent.Request(base.owner, HotPotOperation.Drop, 0uL);
			return false;
		}
		HotPotIngredientComponent hotPotIngredientComponent = currentHoldUnit?.GetComponent<HotPotIngredientComponent>();
		if (hotPotIngredientComponent != null)
		{
			StopUseItem();
			hotPotIngredientComponent.Request(base.owner, HotPotOperation.Drop, 0uL);
			return false;
		}
		if (currentHoldUnit == null)
		{
			return false;
		}
		MountingPointDataNet mountingPointDataNet = default;
		if (IsHoldingPlayerBroom)
		{
			mountingPointDataNet = currentHoldUnit.GetComponent<BroomComponent>().GetPlayerDropMount(base.owner);
		}
		StopUseItem();
		BlockHeldUseInputs();
		Unit unit = currentHoldUnit;
		if (mountingPointDataNet.HaveValue)
		{
			unit.SetMountingPoint(mountingPointDataNet);
		}
		else if (!fromLeftoversQ || !TryDropLeftoversLocally(unit))
		{
			unit.ClearMountingPos(resetScale: true);
		}
		ClearDroppedHandItem(unit);
		if (!fromLeftoversQ && TryGetLeftoversDropDirection(unit, out var direction))
		{
			PushDroppedToiletLeftovers(unit, direction);
		}
		return true;
	}

	private void ClearDroppedHandItem(Unit unit)
	{
		if (currentHoldUnit == unit)
		{
			ClearHandItem(backItem: false);
		}
		StudentItemComponent component = unit.GetComponent<StudentItemComponent>();
		if (component != null && component.holder == base.owner)
		{
			component.holder = null;
		}
	}

	private bool TryGetLeftoversDropDirection(Unit unit, out Vector3 direction)
	{
		direction = default;
		if (base.owner.isLocalPlayer && base.owner.LastArrivedFloor == 6 && base.owner.IsSitting)
		{
			Transform transform = base.owner.currentSitUnit?.GetComponent<ToiletComponent>()?.sitPosTrans;
			if ((object)transform != null)
			{
				ToiletFoodComponent component = unit.GetComponent<ToiletFoodComponent>();
				if (component != null && component.IsLeftovers)
				{
					Camera mainCamera = MonoSingletonT<SceneManager>.Instance.MainCamera;
					Vector3 vector5 = ((mainCamera != null) ? mainCamera.transform.forward : transform.forward);
					vector5 = Vector3.ProjectOnPlane(vector5, Vector3.up).normalized;
					Vector3 normalized = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
					float angle = Mathf.Clamp(Vector3.Dot(Vector3.Cross(Vector3.up, normalized), vector5) * 16f + Random.Range(-4f, 4f), -20f, 20f);
					direction = Quaternion.AngleAxis(angle, Vector3.up) * normalized;
					return true;
				}
			}
		}
		return false;
	}

	private bool TryDropLeftoversLocally(Unit unit)
	{
		float toiletLeftoverDropImpulse = ConfigManager.LevelInteractionSetting.toiletLeftoverDropImpulse;
		if (!(toiletLeftoverDropImpulse <= 0f) && TryGetLeftoversDropDirection(unit, out var direction) && !(unit.GetComponent<ForceComponent>()?.rigidBody == null))
		{
			SyncTransformComponet component = unit.GetComponent<SyncTransformComponet>();
			if (component != null)
			{
				ToiletLeftoversDrop_C2S toiletLeftoversDrop_C2S = new ToiletLeftoversDrop_C2S
				{
					ItemUID = unit.UID,
					SeatUID = base.owner.currentSitUnit.UID,
					Position = unit.Position,
					Rotation = unit.Rotation,
					Direction = direction
				};
				if (MonoSingletonT<NetManager>.Instance.IsHost())
				{
					return MonoSingletonT<RoomManager>.Instance.GetUnitMessageHandler().TryStartLeftoversDrop(null, unit, toiletLeftoversDrop_C2S);
				}
				toiletLeftoversDrop_C2S.RequestID = unit.NextMountRequestID();
				component.PredictLeftoversDrop(toiletLeftoversDrop_C2S, direction * toiletLeftoverDropImpulse);
				MonoSingletonT<RoomManager>.Instance.SendToServer(toiletLeftoversDrop_C2S);
				return true;
			}
		}
		return false;
	}

	private void PushDroppedToiletLeftovers(Unit unit, Vector3 direction)
	{
		float toiletLeftoverDropImpulse = ConfigManager.LevelInteractionSetting.toiletLeftoverDropImpulse;
		if (!(toiletLeftoverDropImpulse <= 0f))
		{
			UnitAddForceMessageRequest_C2S unitAddForceMessageRequest_C2S = new UnitAddForceMessageRequest_C2S
			{
				throwerUID = base.owner.UID,
				unitUID = unit.UID,
				startPos = unit.Position,
				force = direction.normalized * toiletLeftoverDropImpulse,
				forceMode = ForceMode.Impulse
			};
			if (MonoSingletonT<NetManager>.Instance.IsHost())
			{
				NetworkConnectionToClient connectByPlayerUID = MonoSingletonT<RoomManager>.Instance.GetConnectByPlayerUID(base.owner.UID);
				MonoSingletonT<RoomManager>.Instance.GetUnitMessageHandler().OnUnitAddForceMessageRequest(connectByPlayerUID, unitAddForceMessageRequest_C2S);
			}
			else
			{
				MonoSingletonT<RoomManager>.Instance.SendToServer(unitAddForceMessageRequest_C2S);
			}
		}
	}

	public void ForceDropItem()
	{
		if (ClearInvalidHeldItem() || currentHoldUnit == null)
		{
			return;
		}
		Unit unit = currentHoldUnit;
		if (unit.GetComponent<HotPotPlateComponent>() != null || unit.GetComponent<HotPotIngredientComponent>() != null)
		{
			DropItemInPlace();
			return;
		}
		if (unit.UnitSubType == EUnitSubType.Book || unit.GetComponent<PenComponent>() != null)
		{
			ReturnItem();
			return;
		}
		ulong uID = unit.UID;
		StopUseItem();
		if (currentHoldUnit == unit && unit.UID == uID && !ClearInvalidHeldItem())
		{
			unit.ClearMountingPos(resetScale: true);
			LaunchForcedDrop(unit, base.owner.UID);
			ClearDroppedHandItem(unit);
		}
	}

	internal static void LaunchForcedDrop(Unit unit, ulong throwerUID)
	{
		UnitAddForceMessageRequest_C2S unitAddForceMessageRequest_C2S = new UnitAddForceMessageRequest_C2S
		{
			throwerUID = throwerUID,
			force = Vector3.up * 5f,
			forceMode = ForceMode.VelocityChange,
			unitUID = unit.UID,
			startPos = unit.Position
		};
		if (MonoSingletonT<NetManager>.Instance.IsHost())
		{
			MonoSingletonT<RoomManager>.Instance.GetUnitMessageHandler().OnUnitAddForceMessageRequest(null, unitAddForceMessageRequest_C2S);
		}
		else
		{
			MonoSingletonT<RoomManager>.Instance.SendToServer(unitAddForceMessageRequest_C2S);
		}
	}

	public void DropItemTowards(Unit unit, Vector3 force)
	{
		if (unit == null || unit != currentHoldUnit)
		{
			return;
		}
		ExamAnswerItemComponent component = unit.GetComponent<ExamAnswerItemComponent>();
		if (component != null && !component.CanThrow)
		{
			return;
		}
		Camera mainCamera = MonoSingletonT<SceneManager>.Instance.MainCamera;
		Vector3 vector5 = ((mainCamera != null) ? ThrowTrajectorySettings.GetBallisticLaunchPosition(mainCamera, ConfigManager.ThrowTrajectorySetting) : unit.Position);
		if (mainCamera != null && ThrowTrajectorySettings.TryGetHandLaunchPosition(base.owner, unit, out var position))
		{
			Rigidbody rigidbody = unit.GetComponent<ForceComponent>()?.rigidBody;
			if ((object)rigidbody != null)
			{
				if (throwPreview == null)
				{
					throwPreview = new ThrowTrajectoryPreview();
				}
				force = throwPreview.GetHandThrowImpulse(unit, base.owner, rigidbody, vector5, force, position);
				vector5 = position;
			}
		}
		throwPreview?.Hide();
		unit.GetComponent<ThrowablePeelFoodComponent>()?.ApplyThrown();
		unit.GetComponent<StudentItemComponent>()?.ApplyThrown();
		unit.ClearMountingPos(resetScale: true);
		unit.GetComponent<ForceComponent>()?.IgnoreThrowerCollisions(base.owner);
		UnitAddForceMessageRequest_C2S unitAddForceMessageRequest_C2S = new UnitAddForceMessageRequest_C2S
		{
			isThrow = true,
			throwerUID = base.owner.UID,
			force = force,
			forceMode = ForceMode.Impulse,
			unitUID = currentHoldUnit.UID,
			startPos = vector5
		};
		if (MonoSingletonT<NetManager>.Instance.IsHost())
		{
			NetworkConnectionToClient connectByPlayerUID = MonoSingletonT<RoomManager>.Instance.GetConnectByPlayerUID(MonoSingletonT<UnitManager>.Instance.localPlayerUID);
			MonoSingletonT<RoomManager>.Instance.GetUnitMessageHandler().OnUnitAddForceMessageRequest(connectByPlayerUID, unitAddForceMessageRequest_C2S);
		}
		else
		{
			unitAddForceMessageRequest_C2S.predictionId = unit.GetComponent<SyncTransformComponet>()?.PredictThrow(unitAddForceMessageRequest_C2S.startPos, unitAddForceMessageRequest_C2S.force, unitAddForceMessageRequest_C2S.forceMode) ?? 0;
			MonoSingletonT<RoomManager>.Instance.SendToServer(unitAddForceMessageRequest_C2S);
		}
		FinishItemThrow(unit);
	}

	internal void FinishItemThrow(Unit unit)
	{
		throwPreview?.Hide();
		currentHoldUnit.GetComponent<IStudentItemComponent>()?.OnStopHeld(base.owner);
		StopUseItem();
		currentHoldUnit = null;
		holdItemConfig = null;
		itemData = null;
		_targetDura = 0f;
		if (base.owner.isLocalPlayer)
		{
			MsgCenter.Broadcast(MsgID.OnStopHoldItem);
		}
		unit.GetComponent<StudentItemComponent>()?.OnThrown(base.owner);
	}

	public void TryReturnBook()
	{
		if (currentHoldUnit != null && currentHoldUnit.UnitSubType == EUnitSubType.Book)
		{
			currentHoldUnit.GetComponent<BookComponent>()?.ReleaseStandingBook(base.owner);
		}
	}

	public void TempBlockInterect(float blockTime)
	{
		_tempBlockInterect = blockTime;
	}

	public override void OnResetData()
	{
		CancelPendingConveyorReturn();
		base.OnResetData();
		throwPreview?.Hide();
		pendingConveyorReturn = 0uL;
		pressedUseInputs.Clear();
		blockedUseInputs.Clear();
		currentHoldUnit?.GetComponent<PenComponent>()?.OnStopHeld(base.owner);
		currentHoldUnit?.SyncBack();
		currentHoldUnit = null;
		holdItemConfig = null;
		itemData = null;
		_useDura = 0f;
		_targetDura = 0f;
		_isHoldingUse = false;
		mIsItemActionActive = false;
		if (base.owner.isLocalPlayer)
		{
			MsgCenter.Broadcast(MsgID.OnStopHoldItem);
		}
		_tempBlockInterect = 0f;
	}
}
