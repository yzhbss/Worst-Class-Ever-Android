using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using Mirror;
using UnityEngine;
using cfg;

public class StudentItemComponent : UnitComponent, IInterectComponent, IUnitComponent, IComponent, IRecycle, IDisposable
{
	public Unit holder;

	public ItemData itemData;

	private StudentItemCompletionRule completionRule;

	private bool useCompleted;

	private bool refillCooldownRecorded;

	private bool pickupBlockedByThrow;

	private ulong lastReleasedBy;

	private float lastReleaseTime;

	private bool releasedForceAccepted;

	private bool CompletesOnThrow
	{
		get
		{
			if (completionRule != StudentItemCompletionRule.DurabilityOrThrow)
			{
				return completionRule == StudentItemCompletionRule.Thrown;
			}
			return true;
		}
	}

	public override void OnActive()
	{
		base.OnActive();
		refillCooldownRecorded = false;
		lastReleasedBy = 0uL;
		releasedForceAccepted = false;
		MsgCenter.Register<ulong, bool>(2017, OnPlayerRemoved);
	}

	public override void OnPassive()
	{
		MsgCenter.UnRegister(2017, this);
		if (MonoSingletonT<NetManager>.Instance != null && NetRuntime.IsServer)
		{
			MountingPointDataNet mountingPointNet = base.owner.GetData<RoleData>().NetData.MountingPointNet;
			MonoSingletonT<UnitManager>.Instance.GetUnitByUID(mountingPointNet.SourceDrawerUID)?.GetComponent<DrawerComponent>()?.OnItemDetached(base.owner.UID, MonoSingletonT<ClassroomManager>.Instance.curState == EClassroomState.Classing, mountingPointNet.MountingUID);
		}
		base.OnPassive();
	}

	private void OnPlayerRemoved(ulong playerUID, bool student)
	{
		if (!base.IsActive || base.owner == null || !base.owner.isActived || playerUID == 0L || base.owner.GetComponent<HotPotIngredientComponent>() != null || base.owner.GetComponent<HotPotPlateComponent>() != null || base.owner.GetComponent<ExamAnswerItemComponent>() != null || base.owner.UnitSubType == EUnitSubType.Balloon)
		{
			return;
		}
		MountingPointDataNet mountingPointNet = base.owner.GetData<RoleData>().NetData.MountingPointNet;
		if (!mountingPointNet.HaveValue || mountingPointNet.MountingUID != playerUID)
		{
			return;
		}
		holder = null;
		if (base.owner.UnitSubType == EUnitSubType.BubbleGum && mountingPointNet.MountingPoint == EUnitPartType.Mouth)
		{
			UnitDestroyMessageResponse_S2C unitDestroyMessageResponse_S2C = new UnitDestroyMessageResponse_S2C
			{
				unitUID = base.owner.UID
			};
			MonoSingletonT<RoomManager>.Instance.GetUnitMessageHandler().OnUnitDestroyMessageResponse(unitDestroyMessageResponse_S2C);
			if (NetRuntime.IsServer)
			{
				MonoSingletonT<RoomManager>.Instance.BroadcastToAllExceptHost(unitDestroyMessageResponse_S2C);
			}
		}
		else
		{
			base.owner.ClearMountingPos(resetScale: true, NetRuntime.IsServer);
		}
	}

	public void NotifyMountChanged(MountingPointDataNet previous, MountingPointDataNet next)
	{
		if (!NetRuntime.IsServer)
		{
			return;
		}
		if (next.MountingUID != 0L)
		{
			lastReleasedBy = 0uL;
			releasedForceAccepted = false;
		}
		else if (!releasedForceAccepted)
		{
			Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(previous.MountingUID);
			if (unitByUID != null && (unitByUID.isPlayer || unitByUID.UnitSubType == EUnitSubType.Student_NPC))
			{
				lastReleasedBy = previous.MountingUID;
				lastReleaseTime = Time.unscaledTime;
			}
		}
	}

	public bool AcceptReleasedForce(Unit user)
	{
		if (user == null)
		{
			return false;
		}
		MountingPointDataNet mountingPointNet = base.owner.GetData<RoleData>().NetData.MountingPointNet;
		int num;
		if (mountingPointNet.MountingUID != user.UID)
		{
			if (mountingPointNet.MountingUID == 0L && lastReleasedBy == user.UID)
			{
				num = ((Time.unscaledTime - lastReleaseTime <= 2f) ? 1 : 0);
				if (num != 0)
				{
					goto IL_005e;
				}
			}
			else
			{
				num = 0;
			}
			goto IL_006d;
		}
		num = 1;
		goto IL_005e;
		IL_006d:
		return (byte)num != 0;
		IL_005e:
		lastReleasedBy = 0uL;
		releasedForceAccepted = true;
		goto IL_006d;
	}

	public bool CanChangeDrawerMount(Unit user, MountingPointDataNet next)
	{
		UnitDataNet netData = base.owner.GetData<RoleData>().NetData;
		MountingPointDataNet mountingPointNet = netData.MountingPointNet;
		DrawerComponent drawerComponent = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(next.MountingUID)?.GetComponent<DrawerComponent>();
		bool flag = base.owner.GetComponent<IServerConsumedItem>() != null;
		if (base.owner.UnitSubType != EUnitSubType.Broom && !flag && !netData.DrawerReturnMount.HaveValue && mountingPointNet.SourceDrawerUID == 0L && drawerComponent == null)
		{
			return true;
		}
		if (user == null || !user.isPlayer || !next.HaveValue)
		{
			return false;
		}
		if (next.MountingUID == user.UID)
		{
			if (flag && (!user.IsStudent || user.BodyActionsBlocked || next.MountingPoint != EUnitPartType.HandPosition))
			{
				return false;
			}
			if (next.MountingPoint != EUnitPartType.Mouth)
			{
				foreach (Unit value in MonoSingletonT<UnitManager>.Instance.unitsDict.Values)
				{
					if (value == base.owner || value == null || !value.isActived || value.IsDead || value.GetComponent<StudentItemComponent>() == null)
					{
						continue;
					}
					MountingPointDataNet mountingPointNet2 = value.GetData<RoleData>().NetData.MountingPointNet;
					if (mountingPointNet2.HaveValue && mountingPointNet2.MountingUID == user.UID)
					{
						EUnitPartType mountingPoint = mountingPointNet2.MountingPoint;
						if (mountingPoint == EUnitPartType.HandPosition || mountingPoint == EUnitPartType.StudentSnake)
						{
							return false;
						}
					}
				}
			}
			Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(mountingPointNet.MountingUID);
			if (user.isActived && !user.IsDead && !user.IsStun)
			{
				if (mountingPointNet.MountingUID != user.UID)
				{
					if (netData.IsInteraction)
					{
						if (unitByUID == null)
						{
							return true;
						}
						return !unitByUID.isPlayer;
					}
					return false;
				}
				return true;
			}
			return false;
		}
		if (mountingPointNet.MountingUID != user.UID)
		{
			return false;
		}
		if (next.MountingUID != 0L)
		{
			if (base.owner.UnitSubType == EUnitSubType.Broom)
			{
				Unit unitByUID2 = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(next.MountingUID);
				if (unitByUID2 != null && unitByUID2.UnitSubType == EUnitSubType.BroomStorage)
				{
					goto IL_023e;
				}
			}
			if (next.MountingUID == mountingPointNet.SourceDrawerUID)
			{
				return drawerComponent?.ContainsGeneratedItem(base.owner.UID) ?? false;
			}
			return false;
		}
		goto IL_023e;
		IL_023e:
		return true;
	}

	public override void Init(Unit owner)
	{
		base.Init(owner);
		pickupBlockedByThrow = false;
	}

	public override void OnResetData()
	{
		base.OnResetData();
		pickupBlockedByThrow = false;
	}

	public override void OnRecycle()
	{
		base.OnRecycle();
		pickupBlockedByThrow = false;
		holder = null;
		itemData = null;
		completionRule = StudentItemCompletionRule.DurabilityOrThrow;
		useCompleted = false;
		base.owner = null;
	}

	public void ApplyThrown()
	{
		pickupBlockedByThrow = base.owner.GetComponent<ExamAnswerItemComponent>() == null;
	}

	public override void OnBindObj(ObjectModel obj)
	{
		base.OnBindObj(obj);
		StudentItemCompletionConfig component = obj.GetComponent<StudentItemCompletionConfig>();
		completionRule = ((component != null) ? component.completionRule : StudentItemCompletionRule.DurabilityOrThrow);
		useCompleted = false;
		holder = null;
		InitItemData();
	}

	public void InitItemData()
	{
		Item orDefault = Tables.TbItem.GetOrDefault(base.owner.ID);
		ItemData data = base.owner.GetData<ItemData>();
		UnitDataNet netData = base.owner.GetData<RoleData>().NetData;
		data.CurrentDurability = Mathf.Max(0f, orDefault.Durability - (float)netData.FoodBitesTaken);
		if (base.owner.UnitSubType == EUnitSubType.Pliers)
		{
			data.CurrentDurability = Mathf.Max(0f, orDefault.Durability - (float)netData.PliersUsesCompleted);
		}
		ExamAnswerItemComponent component = base.owner.GetComponent<ExamAnswerItemComponent>();
		if (component != null && component.State.Initialized)
		{
			data.CurrentDurability = component.State.RemainingUses;
		}
		if (netData.ToiletFoodLeftovers || netData.BananaPeeled)
		{
			data.CurrentDurability = 0f;
		}
		HotPotIngredientComponent component2 = base.owner.GetComponent<HotPotIngredientComponent>();
		if (component2 != null && component2.State.Initialized)
		{
			data.CurrentDurability = component2.State.RemainingDurability;
		}
		data.ItemID = base.owner.ID;
		data.ItemUID = base.owner.UID;
		itemData = data;
	}

	public void GetInterectShow(ref List<InterectData> interectDatas)
	{
		interectDatas.Clear();
		Unit localPlayer = MonoSingletonT<UnitManager>.Instance.localPlayer;
		if (!CanInteract(localPlayer))
		{
			return;
		}
		ExamPaperComponent examPaper = GetExamPaper(localPlayer);
		if (examPaper != null)
		{
			if (examPaper.CanBeUsedBy(localPlayer))
			{
				examPaper.GetInterectShow(ref interectDatas);
			}
		}
		else
		{
			interectDatas.Add(new InterectData(eCmdType.Interect1, SingletonT<LocalizationMgr>.Instance.GetText("Unit_Interact_PickUp")));
		}
	}

	public void Interect(eCmdType cmdType, eClickType eClickType, float holdTime)
	{
		Interect(cmdType, eClickType, holdTime, MonoSingletonT<UnitManager>.Instance?.localPlayer);
	}

	public void Interect(eCmdType cmdType, eClickType eClickType, float holdTime, Unit interactor)
	{
		if (!CanInteract(interactor) || cmdType != eCmdType.Interect1 || eClickType != eClickType.Down)
		{
			return;
		}
		Item orDefault = Tables.TbItem.GetOrDefault(base.owner.ID);
		if (orDefault != null && BackpackComponent.UsesQuickSlots(interactor) && BackpackComponent.CanOccupyQuickSlot(base.owner))
		{
			BackpackComponent backpackComponent = BackpackComponent.FindWorn(interactor);
			if (backpackComponent != null)
			{
				if (backpackComponent.Capacity == 0)
				{
					return;
				}
				if (!backpackComponent.HasRoomFor(base.owner))
				{
					if (interactor.isLocalPlayer)
					{
						MonoSingletonT<GameNotifyManager>.Instance.ShowRejected("Backpack_Full");
					}
					return;
				}
				Unit unit = interactor.GetComponent<StudentItemUseComponent>()?.currentHoldUnit;
				MouthItemUseComponent component = interactor.GetComponent<MouthItemUseComponent>();
				bool flag = BackpackComponent.IsSlotMouthItem(base.owner);
				if (flag || unit != null || BackpackComponent.GetEquippedMouthSlot(interactor) != null)
				{
					if (backpackComponent.CanPickUpIntoBag(interactor, base.owner))
					{
						if (!flag || unit != null || component?.currentMouthItem != null || component == null || !component.TryEquipMouthItem(base.owner))
						{
							base.owner.SetMountingPoint(backpackComponent.StorageMount(base.owner));
						}
						if (interactor.isLocalPlayer)
						{
							MonoSingletonT<InputManager>.Instance.QueueInteractionPulse();
							MonoSingletonT<AudioManager>.Instance.PlayOneShot(AudioEvents.sfx_ItemPickup_sfx);
						}
					}
					return;
				}
			}
		}
		if (IsHandPickupBlocked(interactor))
		{
			if (interactor.isLocalPlayer)
			{
				MonoSingletonT<GameNotifyManager>.Instance.ShowRejected("Tips_PutItemDown");
			}
			return;
		}
		ExamPaperComponent examPaper = GetExamPaper(interactor);
		if (examPaper != null)
		{
			if (interactor.isLocalPlayer && examPaper.CanBeUsedBy(interactor))
			{
				examPaper.Interect(cmdType, eClickType, holdTime);
			}
			return;
		}
		HotPotIngredientComponent component2 = base.owner.GetComponent<HotPotIngredientComponent>();
		if (component2 != null)
		{
			component2.Request(interactor, HotPotOperation.PickUp, 0uL);
			return;
		}
		HotPotPlateComponent component3 = base.owner.GetComponent<HotPotPlateComponent>();
		if (component3 != null)
		{
			component3.Request(interactor, HotPotOperation.PickUp, 0uL);
		}
		else
		{
			if (orDefault == null)
			{
				return;
			}
			if (orDefault.MountPos == 1)
			{
				TakeInHand(interactor);
			}
			else if (orDefault.MountPos == 15)
			{
				MouthItemUseComponent component4 = interactor.GetComponent<MouthItemUseComponent>();
				if (component4 != null && component4.currentMouthItem == null && component4.TryEquipMouthItem(base.owner))
				{
					base.owner.GetComponent<BubbleGumComponent>()?.OnInMouse();
					holder = interactor;
				}
			}
		}
	}

	internal void TakeInHand(Unit interactor)
	{
		StudentItemUseComponent component = interactor.GetComponent<StudentItemUseComponent>();
		if (component != null)
		{
			bool num = component.currentHoldUnit != base.owner && ConveyorBeltComponent.CanReturnItem(component.currentHoldUnit) && base.owner.GetComponent<HotPotIngredientComponent>() == null && base.owner.GetComponent<HotPotPlateComponent>() == null;
			component.HoldItem(base.owner);
			if (!num && component.currentHoldUnit == base.owner)
			{
				holder = interactor;
				base.owner.GetComponent<IStudentItemComponent>()?.OnItemBeHeld(interactor);
			}
		}
	}

	public bool IsHandPickupBlocked(Unit interactor)
	{
		Unit unit = interactor?.GetComponent<StudentItemUseComponent>()?.currentHoldUnit;
		if (unit == null || unit == base.owner || GetExamPaper(interactor) != null)
		{
			return false;
		}
		HotPotIngredientComponent component = base.owner.GetComponent<HotPotIngredientComponent>();
		if (component != null)
		{
			return component.CanPickUp(interactor);
		}
		HotPotPlateComponent component2 = base.owner.GetComponent<HotPotPlateComponent>();
		if (component2 != null)
		{
			if (unit.UnitSubType != EUnitSubType.Book)
			{
				return component2.CanPickUp(interactor);
			}
			return false;
		}
		Item orDefault = Tables.TbItem.GetOrDefault(base.owner.ID);
		if (orDefault != null && orDefault.MountPos == 1)
		{
			if (unit.GetComponent<HotPotIngredientComponent>() == null)
			{
				return unit.GetComponent<HotPotPlateComponent>() != null;
			}
			return true;
		}
		return false;
	}

	internal bool CanInteract(Unit interactor)
	{
		if (!SeatInteractionUtility.CanInteract(interactor, base.owner))
		{
			return false;
		}
		if (pickupBlockedByThrow || (base.owner.GetComponent<ThrowablePeelFoodComponent>() != null && !base.owner.GetData<RoleData>().NetData.IsInteraction))
		{
			return false;
		}
		if (interactor.IsTeacher && base.owner.UnitSubType != EUnitSubType.ExamCheatSheet)
		{
			return false;
		}
		PenComponent component = base.owner.GetComponent<PenComponent>();
		if (component != null && !component.CanBeHeldBy(interactor))
		{
			return false;
		}
		return true;
	}

	internal bool CanPickUpIntoBackpack(Unit player)
	{
		if (!(player.transform == null) && !(base.owner.transform == null) && CanInteract(player))
		{
			if (!BackpackComponent.IsSlotMouthItem(base.owner))
			{
				Item orDefault = Tables.TbItem.GetOrDefault(base.owner.ID);
				if (orDefault == null || orDefault.MountPos != 1)
				{
					goto IL_00ac;
				}
			}
			EUnitSubType unitSubType = base.owner.UnitSubType;
			if (unitSubType != EUnitSubType.Pen && unitSubType != EUnitSubType.Book && base.owner.GetComponent<ExamAnswerItemComponent>() == null && base.owner.GetComponent<HotPotIngredientComponent>() == null && base.owner.GetComponent<HotPotPlateComponent>() == null)
			{
				UnitDataNet netData = base.owner.GetData<RoleData>().NetData;
				MountingPointDataNet mountingPointNet = netData.MountingPointNet;
				Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(mountingPointNet.MountingUID);
				if (netData.IsInteraction && (unitByUID == null || !unitByUID.isPlayer) && (unitByUID == null || !unitByUID.IsStudent) && (unitByUID == null || !unitByUID.IsTeacher))
				{
					EUnitPartType mountingPoint = mountingPointNet.MountingPoint;
					if (mountingPoint != EUnitPartType.BackpackContents && mountingPoint != EUnitPartType.BackpackWear)
					{
						LevelInteractionSetting levelInteractionSetting = ConfigManager.LevelInteractionSetting;
						Vector3 position = player.Position;
						Collider component = base.owner.transform.GetComponent<Collider>();
						Vector3 vector5 = ((component != null) ? component.bounds.ClosestPoint(position) : base.owner.Position) - position;
						float num = levelInteractionSetting.GetInteractionDistance(player) + base.owner.UnitTable.ExtraInterectDistance + CampusShelfComponent.ShelfExtraReach(base.owner);
						if (player.IsSitting && netData.SourceConveyorUID != 0L && mountingPointNet.HaveValue && mountingPointNet.MountingUID == 0L && mountingPointNet.IsKinematic)
						{
							num += Mathf.Max(0f, levelInteractionSetting.seatedConveyorExtraDistance);
						}
						if (Mathf.Abs(vector5.y) <= levelInteractionSetting.rayDistance)
						{
							return vector5.x * vector5.x + vector5.z * vector5.z <= num * num;
						}
						return false;
					}
				}
				return false;
			}
		}
		goto IL_00ac;
		IL_00ac:
		return false;
	}

	private ExamPaperComponent GetExamPaper(Unit interactor)
	{
		if (base.owner?.GetComponent<PenComponent>() == null)
		{
			return null;
		}
		TableConfig tableConfig = ((base.owner.model != null) ? base.owner.model.GetComponentInParent<TableConfig>() : null);
		if (tableConfig == null && interactor != null && interactor.IsSitting)
		{
			TableConfig tableConfig2 = interactor.currentSitUnit?.GetComponent<ChairComponent>()?.config;
			if (tableConfig2 != null && tableConfig2.IsExamDesk && SeatInteractionUtility.GetUsablePen(interactor, tableConfig2)?.owner == base.owner)
			{
				tableConfig = tableConfig2;
			}
		}
		if (!(tableConfig != null) || !tableConfig.IsExamDesk)
		{
			return null;
		}
		return tableConfig.GetExamPaperUnit()?.GetComponent<ExamPaperComponent>();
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

	public void NotifyUseCompleted(Unit user)
	{
		Unit unit = base.owner;
		if ((unit == null || unit.GetComponent<ExamAnswerItemComponent>()?.IsBook != true) && base.owner?.GetComponent<HotPotPlateComponent>() == null && base.owner?.GetComponent<HotPotIngredientComponent>() == null && !useCompleted && user != null && base.owner != null)
		{
			useCompleted = true;
			ItemUseCompleted_C2S itemUseCompleted_C2S = new ItemUseCompleted_C2S
			{
				itemUID = base.owner.UID,
				userUID = user.UID
			};
			if (MonoSingletonT<NetManager>.Instance.IsHost())
			{
				MonoSingletonT<RoomManager>.Instance.GetUnitMessageHandler().OnItemUseCompleted(null, itemUseCompleted_C2S);
			}
			else
			{
				MonoSingletonT<RoomManager>.Instance.SendToServer(itemUseCompleted_C2S);
			}
		}
	}

	public void OnThrown(Unit user)
	{
		if (base.owner.GetComponent<ExamAnswerItemComponent>() == null && CompletesOnThrow)
		{
			NotifyUseCompleted(user);
		}
	}

	internal void RecordRefillCooldownOnThrow(Unit user)
	{
		if (CompletesOnThrow)
		{
			RecordRefillCooldownOnUse(user);
		}
	}

	internal void RecordRefillCooldownOnUse(Unit user)
	{
		if (!refillCooldownRecorded && user != null && user.isPlayer && user.IsStudent)
		{
			refillCooldownRecorded = true;
			StudentItemWeights.OnRefillItemConsumed(user.UID, base.owner.ID);
		}
	}

	public void ReduceItemDurability()
	{
		if (base.owner.GetComponent<HotPotPlateComponent>() != null || base.owner.GetComponent<HotPotIngredientComponent>() != null || itemData.CurrentDurability <= 0f)
		{
			return;
		}
		int num = 0;
		if (base.owner.GetComponent<FoodComponent>() != null)
		{
			num = ++base.owner.GetData<RoleData>().NetData.FoodBitesTaken;
		}
		itemData.CurrentDurability--;
		if (num > 0 && itemData.CurrentDurability <= 0f)
		{
			MonoSingletonT<UnitManager>.Instance.NotifyMountedItemChanged(base.owner.GetData<RoleData>().NetData.MountingPointNet.MountingUID);
		}
		if (itemData.CurrentDurability > 0f || num > 0)
		{
			UseItemMessageRequest_C2S useItemMessageRequest_C2S = new UseItemMessageRequest_C2S
			{
				itemUID = base.owner.UID,
				foodBitesTaken = num
			};
			if (MonoSingletonT<NetManager>.Instance.IsHost())
			{
				NetworkConnectionToClient connectByPlayerUID = MonoSingletonT<RoomManager>.Instance.GetConnectByPlayerUID(MonoSingletonT<UnitManager>.Instance.localPlayerUID);
				MonoSingletonT<RoomManager>.Instance.GetUnitMessageHandler().OnUseItemMessageRequest(connectByPlayerUID, useItemMessageRequest_C2S);
			}
			else
			{
				MonoSingletonT<RoomManager>.Instance.SendToServer(useItemMessageRequest_C2S);
			}
		}
		if (!(itemData.CurrentDurability <= 0f))
		{
			return;
		}
		IItemDurabilityDepletedHandler component = base.owner.GetComponent<IItemDurabilityDepletedHandler>();
		if (component != null && component.OnDurabilityDepleted(holder))
		{
			return;
		}
		base.owner.GetComponent<StudentPotionComponent>()?.OnDrinkFinished(holder);
		if (completionRule == StudentItemCompletionRule.DurabilityOrThrow || completionRule == StudentItemCompletionRule.DurabilityDepleted)
		{
			NotifyUseCompleted(holder);
		}
		if (holder == null)
		{
			return;
		}
		Item orDefault = Tables.TbItem.GetOrDefault(base.owner.ID);
		if (orDefault != null)
		{
			if (orDefault.MountPos == 1)
			{
				StudentItemUseComponent component2 = holder.GetComponent<StudentItemUseComponent>();
				component2?.StopUseItem(infiniteDura: false, stopUseAction: false);
				component2?.ClearHandItem(backItem: false);
			}
			else
			{
				holder.GetComponent<MouthItemUseComponent>()?.ClearMouthItem();
				holder.GetComponent<MouthItemUseComponent>()?.StopUseItem(infiniteDura: false, stopUseAction: false);
			}
			if (!MonoSingletonT<NetManager>.Instance.IsHost() && base.owner.model != null)
			{
				base.owner.model.gameObject.SetActive(value: false);
			}
			base.owner.SyncBack();
		}
	}

	public void OnResponseUseItem(int foodBitesTaken)
	{
		if (foodBitesTaken > 0)
		{
			RoleData data = base.owner.GetData<RoleData>();
			if (foodBitesTaken <= data.NetData.FoodBitesTaken)
			{
				return;
			}
			data.NetData.FoodBitesTaken = foodBitesTaken;
			float num = Mathf.Max(0f, Tables.TbItem.Get(base.owner.ID).Durability - (float)foodBitesTaken);
			if (itemData != null)
			{
				itemData.CurrentDurability = num;
			}
			if (num == 0f)
			{
				MonoSingletonT<UnitManager>.Instance.NotifyMountedItemChanged(data.NetData.MountingPointNet.MountingUID);
			}
			if (num == 0f)
			{
				ThrowablePeelFoodComponent component = base.owner.GetComponent<ThrowablePeelFoodComponent>();
				if (component != null && !component.IsPeel)
				{
					component.ApplyPeel();
				}
			}
		}
		else if (itemData != null)
		{
			itemData.CurrentDurability--;
		}
	}
}
