using System;
using System.Collections.Generic;
using Mirror;
using UnityEngine;
using cfg;

public sealed class ConveyorBeltComponent : UnitComponent
{
	private sealed class Cargo
	{
		public ulong uid;

		public float distance;

		public float loadingTime;

		public int observedFrame = -1;

		public float observedDistance;

		public Vector3 observedPosition;

		public bool skipSpawnUntilWrap;
	}

	private const double PhaseInterval = 0.5;

	private bool slotsDirty;

	private readonly List<Cargo> cargo = new List<Cargo>();

	private ConveyorBeltPath path;

	private bool wasRunning;

	private bool initialStockCreated;

	private readonly Queue<ulong> pendingUseRefills = new Queue<ulong>();

	private readonly HashSet<ulong> completedSourceItems = new HashSet<ulong>();

	private float slotSpacing;

	private ulong[] publishedSlots;

	private uint phaseSequence;

	private float publishedSpeed;

	private double nextPhaseAt;

	private ulong[] remoteSlots;

	private float remoteSlotSpacing;

	private ConveyorBeltPhase_S2C remotePhase;

	private float renderDistance;

	private double lastRenderTime;

	private bool hasRenderDistance;

	private double nextStateRequestAt;

	public ConveyorBelt Config { get; private set; }

	public int RandomPoolId => StudentRandomPoolIds.GetId(9, MonoSingletonT<UnitManager>.Instance.StudentCount, 2);

	public int ItemCount { get; private set; }

	public int ObservationSlotCount => cargo.Count;

	private void OnSourceItemUsed(ulong itemUID, ulong userUID)
	{
		if (NetRuntime.IsAuthority && base.IsActive && base.owner != null && !(Config == null))
		{
			Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(itemUID);
			if (unitByUID?.GetData<RoleData>()?.NetData.SourceConveyorUID == base.owner.UID && completedSourceItems.Add(itemUID))
			{
				Unit unitByUID2 = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(userUID);
				ulong num = ((unitByUID2 != null && unitByUID2.isPlayer && unitByUID2.IsStudent) ? unitByUID2.UID : 0);
				StudentItemWeights.LogRefillCooldownOnUse(num, unitByUID.ID);
				pendingUseRefills.Enqueue(num);
			}
		}
	}

	internal bool DrivesItemPose(Unit unit)
	{
		if (!base.IsActive || Config == null || !Config.isActiveAndEnabled || path.Length < 0.0001f || !IsConveyorOwned(unit))
		{
			return false;
		}
		if (SlotContains(unit.UID))
		{
			return true;
		}
		if (publishedSlots != null)
		{
			return Array.IndexOf(publishedSlots, unit.UID) >= 0;
		}
		return false;
	}

	public bool IsTransportingItem(Unit unit)
	{
		if (base.IsActive && Config != null && Config.isActiveAndEnabled && Config.speed > 0f && IsConveyorOwned(unit))
		{
			return SlotContains(unit.UID);
		}
		return false;
	}

	private bool SlotContains(ulong uid)
	{
		foreach (Cargo item in cargo)
		{
			if (item.uid == uid)
			{
				return true;
			}
		}
		return false;
	}

	internal Unit GetObservationItem(int index)
	{
		if (!base.IsActive || Config == null || !Config.isActiveAndEnabled || Config.speed <= 0f || index < 0 || index >= cargo.Count || cargo[index].uid == 0L)
		{
			return null;
		}
		Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(cargo[index].uid);
		if (!IsConveyorOwned(unitByUID) || unitByUID.GetData<RoleData>().NetData.SourceConveyorUID != base.owner.UID)
		{
			return null;
		}
		return unitByUID;
	}

	public bool TryGetObservationSlot(int index, out Vector3 position)
	{
		position = default;
		if (!base.IsActive || Config == null || path == null || index < 0 || index >= this.cargo.Count)
		{
			return false;
		}
		Cargo cargo = this.cargo[index];
		if (cargo.observedFrame != Time.frameCount || cargo.observedDistance != cargo.distance)
		{
			cargo.observedPosition = path.EvaluatePosition(cargo.distance, out var _);
			cargo.observedDistance = cargo.distance;
			cargo.observedFrame = Time.frameCount;
		}
		position = cargo.observedPosition;
		return true;
	}

	public static ConveyorBelt FindConfig(ObjectModel model)
	{
		if (model == null)
		{
			return null;
		}
		ConveyorBelt[] componentsInChildren = model.GetComponentsInChildren<ConveyorBelt>(includeInactive: true);
		foreach (ConveyorBelt conveyorBelt in componentsInChildren)
		{
			if (conveyorBelt.GetComponentInParent<ObjectModel>() == model)
			{
				return conveyorBelt;
			}
		}
		return null;
	}

	public override void OnActive()
	{
		if (base.owner?.model != null)
		{
			OnBindObj(base.owner.model);
		}
	}

	public override void OnBindObj(ObjectModel obj)
	{
		Release();
		Config = FindConfig(obj);
		if (!(Config == null))
		{
			path = new ConveyorBeltPath(Config);
			MsgCenter.Register<ulong, ulong>(2005, OnSourceItemUsed);
		}
	}

	public override void OnPassive()
	{
		Release();
	}

	public override void OnDisBindObj(ObjectModel obj)
	{
		Release();
	}

	public override void OnRecycle()
	{
		Release();
		phaseSequence = 0u;
		base.owner = null;
	}

	private void Release()
	{
		MsgCenter.UnRegister(2005, this);
		pendingUseRefills.Clear();
		completedSourceItems.Clear();
		ClearCargo();
		ClearRemoteSlots();
		publishedSlots = null;
		nextPhaseAt = 0.0;
		nextStateRequestAt = 0.0;
		Config = null;
		path = null;
		wasRunning = false;
	}

	public override void OnUpdate(float iDt)
	{
		if (!base.IsActive || base.owner == null || !MonoSingletonT<UnitManager>.IsSingletonActive())
		{
			return;
		}
		if (!NetRuntime.IsAuthority)
		{
			RenderRemoteCargo();
		}
		else
		{
			if (!base.owner.isLocal)
			{
				return;
			}
			if (Config == null || !Config.isActiveAndEnabled)
			{
				if (wasRunning)
				{
					ClearCargo();
					wasRunning = false;
					PublishMotion();
				}
				return;
			}
			wasRunning = true;
			float length = path.Length;
			EnsureSlots(length);
			bool flag = MonoSingletonT<ClassroomManager>.IsSingletonActive() && MonoSingletonT<ClassroomManager>.Instance.curState == EClassroomState.Classing;
			if (flag && !initialStockCreated && this.cargo.Count > 0)
			{
				if (Config.prefillOnStart && (Tables.TbRandomPool == null || Tables.TbUnit == null || Tables.TbItem == null))
				{
					return;
				}
				initialStockCreated = true;
				if (Config.prefillOnStart)
				{
					foreach (Cargo item in this.cargo)
					{
						if (item.uid == 0L)
						{
							SpawnItem(item, ConfigManager.LevelSceneSetting.conveyorInitialSpawnChancePercent, initialStock: true, 0uL);
						}
					}
					PublishMotion();
					return;
				}
				if (Config.spawnImmediately && this.cargo[0].distance < 0.0001f)
				{
					SpawnItem(this.cargo[0], ConfigManager.LevelSceneSetting.conveyorRefillSpawnChancePercent, initialStock: false, 0uL);
				}
			}
			for (int num = this.cargo.Count - 1; num >= 0; num--)
			{
				Cargo cargo = this.cargo[num];
				Unit unit = RefreshSlot(cargo);
				if (unit != null && unit.transform == null)
				{
					cargo.loadingTime += iDt;
					if (cargo.loadingTime > 30f)
					{
						SetSlotItem(cargo, 0uL);
						Recycle(unit);
					}
				}
				if (Config.speed <= 0f || length < 0.0001f)
				{
					continue;
				}
				cargo.distance += Config.speed * iDt;
				if (cargo.distance >= length)
				{
					cargo.skipSpawnUntilWrap = false;
					cargo.distance = Mathf.Repeat(cargo.distance, length);
					if (flag && cargo.uid == 0L)
					{
						bool flag2 = pendingUseRefills.Count > 0;
						SpawnItem(cargo, flag2 ? 100f : ConfigManager.LevelSceneSetting.conveyorRefillSpawnChancePercent, initialStock: false, flag2 ? pendingUseRefills.Peek() : 0);
						if (flag2 && cargo.uid != 0L)
						{
							pendingUseRefills.Dequeue();
						}
						continue;
					}
				}
				if (cargo.uid != 0L && !(unit?.transform == null))
				{
					ApplyCargoPose(unit, cargo.distance);
				}
			}
			PublishMotion();
		}
	}

	private void ApplyCargoPose(Unit unit, float distance)
	{
		EvaluateItemPose(distance, out var position, out var rotation);
		unit.SetPosition(position);
		unit.SetRotation(rotation);
	}

	private void EvaluateItemPose(float distance, out Vector3 position, out Vector3 rotation)
	{
		position = path.EvaluatePosition(distance, out var direction);
		rotation = path.EvaluateRotation(direction).eulerAngles;
	}

	internal bool TryResolveItemSpawnPose(float distance, out Vector3 position, out Vector3 rotation)
	{
		position = (rotation = Vector3.zero);
		if (path == null || path.Length < 0.0001f)
		{
			return false;
		}
		EvaluateItemPose(distance, out position, out rotation);
		return true;
	}

	private ConveyorBeltPhase_S2C CapturePhase()
	{
		if (++phaseSequence == 0)
		{
			phaseSequence++;
		}
		return new ConveyorBeltPhase_S2C
		{
			beltUID = base.owner.UID,
			sequence = phaseSequence,
			serverTime = NetRuntime.SessionTime,
			distance = ((cargo.Count == 0) ? 0f : cargo[0].distance),
			speed = ((cargo.Count == 0) ? 0f : (Mathf.Max(0f, Config.speed) * Time.timeScale))
		};
	}

	private ulong[] CaptureSlots()
	{
		ulong[] array = new ulong[cargo.Count];
		for (int i = 0; i < array.Length; i++)
		{
			array[i] = cargo[i].uid;
		}
		return array;
	}

	internal void SendCurrentState(NetworkConnectionToClient connection)
	{
		if (!base.IsActive || base.owner == null || !base.owner.isLocal || path == null || !Config.isActiveAndEnabled || path.Length < 0.0001f)
		{
			return;
		}
		EnsureSlots(path.Length);
		foreach (Cargo item in cargo)
		{
			RefreshSlot(item);
		}
		connection.Send(new ConveyorBeltState_S2C
		{
			phase = CapturePhase(),
			slotSpacing = slotSpacing,
			slots = CaptureSlots()
		});
	}

	private void PublishMotion()
	{
		if (!NetRuntime.IsConnected || MonoSingletonT<RoomManager>.Instance.CurrentRoom == null)
		{
			return;
		}
		bool flag = publishedSlots == null || publishedSlots.Length != cargo.Count;
		if (!flag && slotsDirty)
		{
			for (int i = 0; i < cargo.Count; i++)
			{
				if (publishedSlots[i] != cargo[i].uid)
				{
					flag = true;
					break;
				}
			}
		}
		slotsDirty = false;
		double sessionTime = NetRuntime.SessionTime;
		if (flag)
		{
			publishedSlots = CaptureSlots();
			ConveyorBeltPhase_S2C phase = CapturePhase();
			MonoSingletonT<RoomManager>.Instance.BroadcastToAllExceptHost(new ConveyorBeltState_S2C
			{
				phase = phase,
				slotSpacing = slotSpacing,
				slots = publishedSlots
			});
			publishedSpeed = phase.speed;
			nextPhaseAt = sessionTime + 0.5;
		}
		else if (ItemCount > 0 && (sessionTime >= nextPhaseAt || publishedSpeed != Mathf.Max(0f, Config.speed) * Time.timeScale))
		{
			ConveyorBeltPhase_S2C message = CapturePhase();
			MonoSingletonT<RoomManager>.Instance.BroadcastToAllExceptHost(message, 1);
			publishedSpeed = message.speed;
			nextPhaseAt = sessionTime + 0.5;
		}
	}

	internal void ApplyNetworkState(ConveyorBeltState_S2C message)
	{
		if (!base.IsActive || Config == null || message.slots == null)
		{
			return;
		}
		if (remoteSlots != null)
		{
			for (int i = 0; i < remoteSlots.Length; i++)
			{
				if (i >= message.slots.Length || remoteSlots[i] != message.slots[i])
				{
					StopDrivingRemoteItem(remoteSlots[i]);
				}
			}
		}
		remoteSlots = message.slots;
		remoteSlotSpacing = message.slotSpacing;
		if (remoteSlots.Length == 0)
		{
			hasRenderDistance = false;
		}
		ApplyNetworkPhase(message.phase);
	}

	internal void ApplyNetworkPhase(ConveyorBeltPhase_S2C phase)
	{
		if (remoteSlots != null && (remotePhase.sequence == 0 || (int)(phase.sequence - remotePhase.sequence) > 0))
		{
			remotePhase = phase;
		}
	}

	private void RenderRemoteCargo()
	{
		if (Config == null || !Config.isActiveAndEnabled)
		{
			return;
		}
		float length = path.Length;
		if (length < 0.0001f)
		{
			return;
		}
		if (remoteSlots == null)
		{
			UnitMessageHandler.RequestMechanismState(base.owner.UID, ref nextStateRequestAt);
		}
		else
		{
			if (remoteSlots.Length == 0)
			{
				return;
			}
			double num = NetRuntime.SessionTime + NetworkClient.bufferTime;
			float num2 = Mathf.Repeat(remotePhase.distance + (float)Math.Max(0.0, num - remotePhase.serverTime) * remotePhase.speed, length);
			if (hasRenderDistance)
			{
				float num3 = renderDistance + (float)(num - lastRenderTime) * remotePhase.speed;
				float num4 = Mathf.Repeat(num2 - num3 + length * 0.5f, length) - length * 0.5f;
				float num5 = 1f - Mathf.Exp(-12f * Time.unscaledDeltaTime);
				renderDistance = Mathf.Repeat(num3 + num4 * num5, length);
			}
			else
			{
				renderDistance = num2;
				hasRenderDistance = true;
			}
			lastRenderTime = num;
			for (int i = 0; i < remoteSlots.Length; i++)
			{
				ulong num6 = remoteSlots[i];
				if (num6 == 0L)
				{
					continue;
				}
				Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(num6);
				if (unitByUID != null && !unitByUID.isLocal && HasWorldConveyorMount(unitByUID) && unitByUID.GetData<RoleData>()?.NetData.SourceConveyorUID == base.owner.UID)
				{
					unitByUID.GetComponent<SyncTransformComponet>()?.SetConveyorPoseDriven(driven: true);
					if (unitByUID.transform != null)
					{
						ApplyCargoPose(unitByUID, Mathf.Repeat(remoteSlotSpacing * (float)i + renderDistance, length));
					}
				}
			}
		}
	}

	private void ClearRemoteSlots()
	{
		if (remoteSlots != null)
		{
			ulong[] array = remoteSlots;
			for (int i = 0; i < array.Length; i++)
			{
				StopDrivingRemoteItem(array[i]);
			}
		}
		remoteSlots = null;
		remotePhase = default;
		hasRenderDistance = false;
	}

	private static void StopDrivingRemoteItem(ulong uid)
	{
		if (uid != 0L && MonoSingletonT<UnitManager>.IsSingletonActive())
		{
			Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(uid);
			if (unitByUID != null && !unitByUID.isLocal)
			{
				unitByUID.GetComponent<SyncTransformComponet>()?.SetConveyorPoseDriven(driven: false);
			}
		}
	}

	private void EnsureSlots(float length)
	{
		if (cargo.Count == 0 && !(length < 0.0001f))
		{
			int slotCount = path.SlotCount;
			slotSpacing = path.SlotSpacing;
			for (int i = 0; i < slotCount; i++)
			{
				cargo.Add(new Cargo
				{
					distance = slotSpacing * (float)i
				});
			}
		}
	}

	private void SetSlotItem(Cargo slot, ulong uid)
	{
		if (slot.uid != uid)
		{
			if (slot.uid == 0L)
			{
				ItemCount++;
			}
			else if (uid == 0L)
			{
				ItemCount--;
			}
			slot.uid = uid;
			slotsDirty = true;
		}
	}

	private Unit RefreshSlot(Cargo entry)
	{
		if (entry.uid == 0L)
		{
			return null;
		}
		Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(entry.uid);
		if (IsConveyorOwned(unitByUID))
		{
			return unitByUID;
		}
		SetSlotItem(entry, 0uL);
		entry.loadingTime = 0f;
		return null;
	}

	public static bool CanReturnItem(Unit item)
	{
		if (item != null)
		{
			EUnitSubType unitSubType = item.UnitSubType;
			if (unitSubType != EUnitSubType.Book && unitSubType != EUnitSubType.Pen)
			{
				return (item.GetData<RoleData>()?.NetData.SourceConveyorUID ?? 0) != 0;
			}
		}
		return false;
	}

	public bool TryReturnItem(Unit player, Unit item, out MountingPointDataNet mount, Unit takeOut = null)
	{
		mount = default;
		if (!NetRuntime.IsAuthority || !base.IsActive || base.owner == null || !base.owner.isLocal || Config == null || !Config.isActiveAndEnabled || path == null || path.Length < 0.0001f || player == null || !player.isActived || player.transform == null || player.IsDead || (!player.IsSitting && takeOut == null) || !CanReturnItem(item) || !item.isActived || item.transform == null || item.GetData<RoleData>()?.NetData.SourceConveyorUID != base.owner.UID)
		{
			return false;
		}
		if (item.GetData<RoleData>().NetData.MountingPointNet.MountingUID != player.UID)
		{
			return false;
		}
		foreach (Unit value in MonoSingletonT<UnitManager>.Instance.unitsDict.Values)
		{
			DrawerComponent drawerComponent = value?.GetComponent<DrawerComponent>();
			if (drawerComponent != null && drawerComponent.TryStoreHeldItem(player, item, out mount, takeOut))
			{
				return true;
			}
		}
		EnsureSlots(path.Length);
		Cargo cargo = null;
		float num = float.PositiveInfinity;
		bool flag = false;
		foreach (Cargo item2 in this.cargo)
		{
			RefreshSlot(item2);
			if (takeOut != null && item2.uid == takeOut.UID)
			{
				cargo = item2;
				break;
			}
			bool flag2 = item2.uid == 0;
			if (!flag || flag2)
			{
				Vector3 direction = path.EvaluatePosition(item2.distance, out direction) - player.Position;
				float sqrMagnitude = direction.sqrMagnitude;
				if (cargo == null || (flag2 && !flag) || sqrMagnitude < num)
				{
					cargo = item2;
					num = sqrMagnitude;
					flag = flag2;
				}
			}
		}
		if (cargo == null)
		{
			return false;
		}
		Vector3 localPosition = path.EvaluatePosition(cargo.distance, out var direction2);
		mount = new MountingPointDataNet
		{
			HaveValue = true,
			IsKinematic = true,
			IsTrigger = true,
			IsInteraction = true,
			LayerName = "Interaction",
			isSync = true,
			UseLocalPose = true,
			LocalPosition = localPosition,
			LocalRotation = path.EvaluateRotation(direction2).eulerAngles,
			LocalScale = (item.createMountData.UseLocalPose ? item.createMountData.LocalScale : Vector3.one)
		};
		Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(cargo.uid);
		SetSlotItem(cargo, item.UID);
		cargo.loadingTime = 0f;
		cargo.skipSpawnUntilWrap = false;
		if (unitByUID != null && unitByUID != item && unitByUID != takeOut)
		{
			Recycle(unitByUID);
		}
		return true;
	}

	public static bool RollSpawnChance(float percent)
	{
		if (!(percent >= 100f))
		{
			if (percent > 0f)
			{
				return UnityEngine.Random.Range(0f, 100f) < percent;
			}
			return false;
		}
		return true;
	}

	private bool IsRefillLimitReached(int limit)
	{
		if (limit <= 0)
		{
			return true;
		}
		if (ItemCount < limit)
		{
			return false;
		}
		int num = 0;
		foreach (Cargo item in cargo)
		{
			if (RefreshSlot(item) != null && ++num >= limit)
			{
				return true;
			}
			if (ItemCount < limit)
			{
				return false;
			}
		}
		return false;
	}

	private void SpawnItem(Cargo slot, float spawnChancePercent, bool initialStock = false, ulong playerUID = 0uL)
	{
		if (!initialStock)
		{
			int limit = (Config.useSlotCountAsRefillLimit ? cargo.Count : Mathf.Max(0, Config.maxAutoRefillItems));
			if (IsRefillLimitReached(limit))
			{
				return;
			}
		}
		int id = StudentRandomPoolIds.GetId(9, MonoSingletonT<UnitManager>.Instance.StudentCount, initialStock ? 1 : 2);
		if (id <= 0 || Tables.TbRandomPool == null || Tables.TbUnit == null || Tables.TbItem == null || slot.skipSpawnUntilWrap)
		{
			return;
		}
		if (!RollSpawnChance(spawnChancePercent))
		{
			slot.skipSpawnUntilWrap = true;
			return;
		}
		RandomPool orDefault = Tables.TbRandomPool.GetOrDefault(id);
		ulong cooldownPlayerUID = 0uL;
		IReadOnlyDictionary<int, float> readOnlyDictionary = (initialStock ? StudentItemWeights.GetCurrentMultipliers() : StudentItemWeights.GetRefillMultipliers(orDefault, playerUID, out cooldownPlayerUID));
		IReadOnlyDictionary<int, float> weightMultipliers = readOnlyDictionary;
		List<int> randomWithCfgWithCount = RandomUtil.GetRandomWithCfgWithCount(orDefault, 1, 1, null, null, 1f, weightMultipliers);
		if (randomWithCfgWithCount == null || randomWithCfgWithCount.Count == 0)
		{
			Debug.LogWarning($"传送带 RandomPool ID 不存在或未抽到物品：{id}", Config);
			return;
		}
		int num = randomWithCfgWithCount[UnityEngine.Random.Range(0, randomWithCfgWithCount.Count)];
		cfg.Unit orDefault2 = Tables.TbUnit.GetOrDefault(num);
		if (orDefault2 == null || orDefault2.Type != 6 || string.IsNullOrEmpty(orDefault2.ModelPath) || Tables.TbItem.GetOrDefault(num) == null)
		{
			Debug.LogWarning($"传送带 RandomPool {id} 抽到了无效的学生道具 ID：{num}", Config);
			return;
		}
		EvaluateItemPose(slot.distance, out var position, out var rotation);
		bool isConnected = NetRuntime.IsConnected;
		bool flag = isConnected && base.owner.ignoreJoinRoomInit && base.owner.model is AutoSyncObject;
		UnitDataNet unitDataNet = MonoSingletonT<UnitManager>.Instance.CreateUnitNetData(num, position, rotation, delegate(ref UnitDataNet netData)
		{
			ApplyItemSpawnDefaults(ref netData, base.owner.UID);
		}, 0uL, isConnected && !flag);
		if (flag)
		{
			ConveyorItemBorn_S2C message = new ConveyorItemBorn_S2C
			{
				beltUID = base.owner.UID,
				unitUID = unitDataNet.UID,
				itemID = num,
				pathDistance = slot.distance,
				useToiletFoodLogic = unitDataNet.UseToiletFoodLogic
			};
			NetworkQualityLog.RecordConveyorItemSpawn(message, unitDataNet, initialStock);
			MonoSingletonT<RoomManager>.Instance.BroadcastToAllExceptHost(message);
		}
		if (MonoSingletonT<UnitManager>.Instance.CreateCommonUnit(unitDataNet, isLocal: true) != null)
		{
			StudentItemWeights.OnRefillItemSpawned(cooldownPlayerUID, num);
			SetSlotItem(slot, unitDataNet.UID);
			slot.loadingTime = 0f;
		}
	}

	internal static void ApplyItemSpawnDefaults(ref UnitDataNet data, ulong beltUID)
	{
		data.IgnoreSync = false;
		data.SourceConveyorUID = beltUID;
		data.IsInteraction = true;
		data.MountingPointNet = new MountingPointDataNet
		{
			HaveValue = true,
			MountingPoint = EUnitPartType.None,
			IsKinematic = true,
			IsTrigger = true,
			IsInteraction = true,
			LayerName = "Interaction",
			isSync = true
		};
	}

	private static bool IsConveyorOwned(Unit unit)
	{
		if (unit != null && unit.isLocal)
		{
			return HasWorldConveyorMount(unit);
		}
		return false;
	}

	internal static bool HasWorldConveyorMount(Unit unit)
	{
		if (!unit.isActived)
		{
			return false;
		}
		if (unit.GetComponent<StudentItemComponent>()?.holder != null)
		{
			return false;
		}
		RoleData data = unit.GetData<RoleData>();
		if (data != null && data.NetData.MountingPointNet.MountingUID == 0L)
		{
			return data.NetData.MountingPointNet.IsKinematic;
		}
		return false;
	}

	private static void Recycle(Unit unit)
	{
		ulong uID = unit.UID;
		unit.Back();
		if (NetRuntime.IsConnected)
		{
			MonoSingletonT<RoomManager>.Instance.BroadcastToAllExceptHost(new UnitDestroyMessageResponse_S2C
			{
				unitUID = uID
			});
		}
	}

	private void ClearCargo()
	{
		if (NetRuntime.IsAuthority && MonoSingletonT<UnitManager>.IsSingletonActive())
		{
			foreach (Cargo item in cargo)
			{
				Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(item.uid);
				if (IsConveyorOwned(unitByUID))
				{
					Recycle(unitByUID);
				}
			}
		}
		cargo.Clear();
		ItemCount = 0;
		slotsDirty = true;
		slotSpacing = 0f;
		initialStockCreated = false;
	}
}
