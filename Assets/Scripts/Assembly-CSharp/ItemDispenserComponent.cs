using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using UnityEngine;
using cfg;

public class ItemDispenserComponent : UnitComponent, IInterectComponent, IUnitComponent, IComponent, IRecycle, IDisposable
{
	private const float TrashCanHoldDuration = 1.5f;

	private VendingMachineConfig config;

	private Transform outPos;

	private Transform button;

	private Vector3 buttonStartLocalPosition;

	private Transform lid;

	private Quaternion lidClosedRotation;

	private Tween dispenseTween;

	private static uint nextDispenseRequest;

	private readonly Dictionary<ulong, uint> lastDispenseRequests = new Dictionary<ulong, uint>();

	private bool selected;

	private bool holding;

	private double holdStarted;

	private ulong localHolderUID;

	private bool IsTrashCan => base.owner.UnitSubType == EUnitSubType.TrashCan;

	private float HoldDuration
	{
		get
		{
			if (!IsTrashCan)
			{
				return Mathf.Max(0.1f, ConfigManager.LevelInteractionSetting.vendingHoldDuration);
			}
			return 1.5f;
		}
	}

	private int RandomPoolId
	{
		get
		{
			if (!IsTrashCan)
			{
				return config.GetRandomPoolId(MonoSingletonT<ClassroomManager>.IsSingletonActive() ? MonoSingletonT<ClassroomManager>.Instance.currentFloor : 0, MonoSingletonT<UnitManager>.IsSingletonActive() ? MonoSingletonT<UnitManager>.Instance.StudentCount : 0);
			}
			return config.randomPoolID;
		}
	}

	private bool Ready
	{
		get
		{
			if (base.IsActive && config != null && outPos != null)
			{
				return Tables.TbRandomPool?.GetOrDefault(RandomPoolId) != null;
			}
			return false;
		}
	}

	private static bool CanDispenseInState(EClassroomState state)
	{
		return state == EClassroomState.Classing;
	}

	public override void OnActive()
	{
		base.OnActive();
		MsgCenter.Register<EClassroomState>(301, OnClassStateChanged);
	}

	private void OnClassStateChanged(EClassroomState state)
	{
		if (!CanDispenseInState(state))
		{
			CancelLocalHold();
		}
		if (selected)
		{
			(SingletonT<UIManager>.Instance.GetOpenUI(EUIWindowType.Interection) as UIInterectionView)?.RefreshInterect(base.owner);
		}
	}

	internal void CommitDispense(ulong playerUID, uint requestID)
	{
		if (NetRuntime.IsServer && requestID != 0 && (!lastDispenseRequests.TryGetValue(playerUID, out var value) || requestID > value))
		{
			lastDispenseRequests[playerUID] = requestID;
			ItemDispenserResult_S2C itemDispenserResult_S2C = new ItemDispenserResult_S2C
			{
				dispenserUID = base.owner.UID,
				playerUID = playerUID,
				success = TryDispense(MonoSingletonT<UnitManager>.Instance.GetUnitByUID(playerUID))
			};
			ApplyDispensed(itemDispenserResult_S2C);
			MonoSingletonT<RoomManager>.Instance.BroadcastToAllExceptHost(itemDispenserResult_S2C);
		}
	}

	private bool CanContinueHold(Unit player)
	{
		if (selected && CanDispense(player) && player.UID == localHolderUID && Application.isFocused && !MonoSingletonT<InputManager>.Instance.FrozedAllInput && !MonoSingletonT<InputManager>.Instance.FrozedPlayerInput)
		{
			return !MonoSingletonT<InputManager>.Instance.FrozedAllWithoutBase;
		}
		return false;
	}

	private void TryCompleteHold(Unit player)
	{
		if (holding && CanContinueHold(player) && !(Time.timeAsDouble - holdStarted < (double)HoldDuration))
		{
			CancelLocalHold();
			if (++nextDispenseRequest == 0)
			{
				nextDispenseRequest++;
			}
			ItemDispenserRequest_C2S itemDispenserRequest_C2S = new ItemDispenserRequest_C2S
			{
				dispenserUID = base.owner.UID,
				playerUID = player.UID,
				requestID = nextDispenseRequest
			};
			if (NetRuntime.IsServer)
			{
				MonoSingletonT<RoomManager>.Instance.GetUnitMessageHandler().OnItemDispenserRequest(null, itemDispenserRequest_C2S);
			}
			else
			{
				MonoSingletonT<RoomManager>.Instance.SendToServer(itemDispenserRequest_C2S);
			}
		}
	}

	private void CancelLocalHold()
	{
		if (holding)
		{
			holding = false;
			localHolderUID = 0uL;
			MsgCenter.Broadcast(MsgID.OnHoldStateChanged, argument0: false, 0f);
		}
	}

	public void ApplyDispensed(ItemDispenserResult_S2C result)
	{
		if (!result.success || !base.IsActive)
		{
			return;
		}
		if (IsTrashCan && MonoSingletonT<UnitManager>.Instance.localPlayer?.UID == result.playerUID)
		{
			MonoSingletonT<GameNotifyManager>.Instance.QueueLocalizedNotice("Tips_TrashCanItemFound");
		}
		if (config == null)
		{
			return;
		}
		dispenseTween?.Kill();
		if (lid != null)
		{
			Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(result.playerUID);
			if (unitByUID?.transform != null)
			{
				MonoSingletonT<AudioManager>.Instance.PlayOneShot(AudioEvents.sfx_DoorOpen_sfx, unitByUID.Position);
			}
			Quaternion endValue = lidClosedRotation * Quaternion.AngleAxis(45f, Vector3.right);
			float duration = Mathf.Max(0.01f, config.trashCanLidMoveDuration);
			dispenseTween = DOTween.Sequence().Append(lid.DOLocalRotateQuaternion(endValue, duration).SetEase(Ease.InOutSine)).Append(lid.DOLocalRotateQuaternion(lidClosedRotation, duration).SetEase(Ease.InOutSine));
		}
		else
		{
			if (!(button != null))
			{
				return;
			}
			button.localPosition = buttonStartLocalPosition;
			dispenseTween = button.DOLocalMoveX(buttonStartLocalPosition.x - Mathf.Max(0f, ConfigManager.LevelInteractionSetting.vendingButtonPressDistance), Mathf.Max(0.01f, ConfigManager.LevelInteractionSetting.vendingButtonMoveDuration)).SetEase(Ease.InOutSine).SetLoops(2, LoopType.Yoyo);
		}
		dispenseTween.OnComplete(() =>
		{
			dispenseTween = null;
		});
	}

	private void ResetDispenseAnimation()
	{
		dispenseTween?.Kill();
		dispenseTween = null;
		if (lid != null)
		{
			lid.localRotation = lidClosedRotation;
		}
		if (button != null)
		{
			button.localPosition = buttonStartLocalPosition;
		}
	}

	private void ClearModelParts()
	{
		ResetDispenseAnimation();
		config = null;
		outPos = null;
		lid = null;
		lidClosedRotation = Quaternion.identity;
		button = null;
		buttonStartLocalPosition = Vector3.zero;
	}

	public override void OnUpdate(float dt)
	{
		base.OnUpdate(dt);
		if (!base.IsActive || !holding)
		{
			return;
		}
		Unit localPlayer = MonoSingletonT<UnitManager>.Instance.localPlayer;
		if (!CanContinueHold(localPlayer))
		{
			CancelLocalHold();
			return;
		}
		TryCompleteHold(localPlayer);
		if (holding)
		{
			MsgCenter.Broadcast(MsgID.OnHoldStateChanged, argument0: true, (float)((Time.timeAsDouble - holdStarted) / (double)HoldDuration));
		}
	}

	public override void OnBindObj(ObjectModel obj)
	{
		base.OnBindObj(obj);
		ClearModelParts();
		config = obj.GetComponent<VendingMachineConfig>();
		outPos = obj.GetPart(EUnitPartType.Part1);
		Transform part = obj.GetPart(EUnitPartType.Part2);
		if (IsTrashCan)
		{
			lid = part;
			if (lid != null)
			{
				lidClosedRotation = lid.localRotation;
			}
		}
		else if (part != null)
		{
			button = part;
			buttonStartLocalPosition = button.localPosition;
		}
		base.owner.GetComponent<SyncTransformComponet>()?.SetBlockSyncEnt(isStop: true);
	}

	public bool CanDispense(Unit player)
	{
		if (CanShowInteraction(player))
		{
			return CanDispenseInState(MonoSingletonT<ClassroomManager>.Instance.curState);
		}
		return false;
	}

	private bool CanShowInteraction(Unit player)
	{
		if (!MonoSingletonT<ClassroomManager>.IsSingletonActive() || base.owner == null)
		{
			return false;
		}
		EClassroomState curState = MonoSingletonT<ClassroomManager>.Instance.curState;
		if ((CanDispenseInState(curState) || (!IsTrashCan && curState == EClassroomState.Prepare)) && Ready && base.owner.isActived && player != null && player.isActived && player.isPlayer && player.IsStudent && !player.IsDead && !player.BodyActionsBlocked && player.transform != null && base.owner.transform != null && (player.CurState() == 0 || player.CurState() == 1))
		{
			return Vector3.Distance(player.Position, base.owner.Position) <= ConfigManager.GameSetting.InteractionVendingServerDistance;
		}
		return false;
	}

	public bool TryDispense(Unit player)
	{
		if (!NetRuntime.IsServer || !CanDispense(player))
		{
			return false;
		}
		RandomPool orDefault = Tables.TbRandomPool.GetOrDefault(RandomPoolId);
		IReadOnlyDictionary<int, float> readOnlyDictionary = (IsTrashCan ? StudentItemWeights.GetFoodRefillMultipliers(orDefault, player.UID, StudentItemWeights.GetCurrentMultipliers()) : StudentItemWeights.GetRefillMultipliers(orDefault, player.UID, out var _));
		IReadOnlyDictionary<int, float> weightMultipliers = readOnlyDictionary;
		List<int> randomWithCfgWithCount = RandomUtil.GetRandomWithCfgWithCount(orDefault, 1, 1, null, null, 1f, weightMultipliers);
		if (randomWithCfgWithCount == null || randomWithCfgWithCount.Count == 0)
		{
			return false;
		}
		int num = randomWithCfgWithCount[UnityEngine.Random.Range(0, randomWithCfgWithCount.Count)];
		CampusGateLayoutComponent.RefillQuota refillQuota = CampusGateLayoutComponent.ActiveLayout?.GetRefillQuota(num);
		if (refillQuota != null && refillQuota.Exhausted)
		{
			return false;
		}
		if (!StudentItemWeights.CanSpawnRefillItem(player.UID, num))
		{
			return false;
		}
		cfg.Unit orDefault2 = Tables.TbUnit.GetOrDefault(num);
		if (orDefault2 == null || string.IsNullOrEmpty(orDefault2.ModelPath) || (orDefault2.Type != 6 && orDefault2.Type != 5) || Tables.TbItem.GetOrDefault(num) == null)
		{
			return false;
		}
		if (MonoSingletonT<UnitManager>.Instance.CreateLooseItem(num, outPos.position, outPos.eulerAngles) == null)
		{
			return false;
		}
		refillQuota?.Consume();
		StudentItemWeights.OnRefillItemSpawned(player.UID, num);
		return true;
	}

	public void GetInterectShow(ref List<InterectData> data)
	{
		data.Clear();
		if (CanShowInteraction(MonoSingletonT<UnitManager>.Instance.localPlayer))
		{
			data.Add(new InterectData(eCmdType.Interect1, SingletonT<LocalizationMgr>.Instance.GetText("Unit_Interact_HoldDispenseItem")));
		}
	}

	public void Interect(eCmdType command, eClickType click, float hold)
	{
		if (command != eCmdType.Interect1)
		{
			return;
		}
		switch (click)
		{
		case eClickType.Release:
			TryCompleteHold(MonoSingletonT<UnitManager>.Instance.localPlayer);
			CancelLocalHold();
			break;
		case eClickType.Down:
			if (selected && !holding && CanShowInteraction(MonoSingletonT<UnitManager>.Instance.localPlayer))
			{
				if (!CanDispenseInState(MonoSingletonT<ClassroomManager>.Instance.curState))
				{
					MonoSingletonT<GameNotifyManager>.Instance.ShowRejected("Unit_Interact_DispenserAfterClassStart");
					break;
				}
				holding = true;
				localHolderUID = MonoSingletonT<UnitManager>.Instance.localPlayer.UID;
				holdStarted = Time.timeAsDouble;
				MsgCenter.Broadcast(MsgID.OnHoldStateChanged, argument0: true, 0f);
			}
			break;
		}
	}

	public void OnSelect(Unit from, RaycastHit hit)
	{
		selected = true;
		if (!SingletonT<UIManager>.Instance.IsUIOpen(EUIWindowType.Interection))
		{
			SingletonT<UIManager>.Instance.ShowUI(EUIWindowType.Interection, new UIInterectData
			{
				Target = base.owner
			}).Forget();
		}
	}

	public void OnDisSelect()
	{
		selected = false;
		CancelLocalHold();
		if (SingletonT<UIManager>.Instance.IsUIOpen(EUIWindowType.Interection))
		{
			SingletonT<UIManager>.Instance.CloseUI(EUIWindowType.Interection);
		}
	}

	public void OnUse(bool use, bool result)
	{
	}

	public override void OnResetData()
	{
		ResetDispenseAnimation();
		CancelLocalHold();
		base.OnResetData();
	}

	public override void OnPassive()
	{
		MsgCenter.UnRegister(301, this);
		ClearModelParts();
		CancelLocalHold();
		selected = false;
		base.OnPassive();
	}

	public override void OnDisBindObj(ObjectModel obj)
	{
		ClearModelParts();
		CancelLocalHold();
		selected = false;
		base.OnDisBindObj(obj);
	}

	public override void OnRecycle()
	{
		MsgCenter.UnRegister(301, this);
		ClearModelParts();
		CancelLocalHold();
		lastDispenseRequests.Clear();
		selected = (holding = false);
		localHolderUID = 0uL;
		base.owner = null;
		base.OnRecycle();
	}
}
