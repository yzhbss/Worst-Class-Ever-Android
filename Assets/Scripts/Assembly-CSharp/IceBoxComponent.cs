using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using UnityEngine;
using cfg;
using libx;

public class IceBoxComponent : UnitComponent, IInterectComponent, IUnitComponent, IComponent, IRecycle, IDisposable
{
	private IceBoxConfig config;

	private DrawerPlacementGrid grid;

	private Animator animator;

	private bool isOpen;

	private bool receivedState;

	private bool refillPending;

	private bool filling;

	private bool initialStockCreated;

	private uint version;

	private int generation;

	private float nextQuery;

	private readonly Dictionary<ulong, RectInt> itemCells = new Dictionary<ulong, RectInt>();

	private readonly List<ulong> missingItems = new List<ulong>();

	private readonly Queue<(RectInt cells, ulong playerUID)> consumedSpaces = new Queue<(RectInt, ulong)>();

	private readonly Queue<(RectInt cells, ulong playerUID)> pickupRefillSpaces = new Queue<(RectInt, ulong)>();

	private ulong closingPlayerUID;

	private bool Ready
	{
		get
		{
			if (base.IsActive && base.owner != null && base.owner.isActived && config != null)
			{
				return grid != null;
			}
			return false;
		}
	}

	private bool InClass
	{
		get
		{
			if (MonoSingletonT<ClassroomManager>.IsSingletonActive())
			{
				if (MonoSingletonT<ClassroomManager>.Instance.curState != EClassroomState.Prepare)
				{
					return MonoSingletonT<ClassroomManager>.Instance.curState == EClassroomState.Classing;
				}
				return true;
			}
			return false;
		}
	}

	private bool IsClassing
	{
		get
		{
			if (MonoSingletonT<ClassroomManager>.IsSingletonActive())
			{
				return MonoSingletonT<ClassroomManager>.Instance.curState == EClassroomState.Classing;
			}
			return false;
		}
	}

	public bool CanTakeItems
	{
		get
		{
			if (Ready && isOpen)
			{
				return InClass;
			}
			return false;
		}
	}

	public bool CanPlayerTakeItems(Unit player)
	{
		if (!CanTakeItems || player == null)
		{
			return false;
		}
		StudentCrawlComponent component = player.GetComponent<StudentCrawlComponent>();
		if (component == null || !component.IsCrawling)
		{
			return true;
		}
		CapsuleCollider capsuleCollider = player.GetComponent<InputComponent>()?.capCollider;
		if (capsuleCollider == null)
		{
			return false;
		}
		Vector3 position = capsuleCollider.transform.TransformPoint(capsuleCollider.center);
		return config.interiorBounds.Contains(config.transform.InverseTransformPoint(position));
	}

	public override void OnActive()
	{
		base.OnActive();
		MsgCenter.Register<EClassroomState>(301, OnClassStateChanged);
		MsgCenter.Register<ulong, ulong>(2005, OnItemUseCompleted);
		MsgCenter.Register<ulong, Transform>(2020, OnItemParentChanged);
	}

	public override void OnBindObj(ObjectModel obj)
	{
		base.OnBindObj(obj);
		config = obj.GetComponent<IceBoxConfig>();
		grid = obj.GetPart(EUnitPartType.Part2)?.GetComponent<DrawerPlacementGrid>();
		animator = obj.GetComponentInChildren<Animator>(includeInactive: true);
		base.owner.GetComponent<SyncTransformComponet>()?.SetBlockSyncEnt(isStop: true);
		ApplyAnimation(immediate: true);
		initialStockCreated = false;
		refillPending = NetRuntime.IsServer;
	}

	private void OnItemUseCompleted(ulong itemUID, ulong playerUID)
	{
		if (base.IsActive && NetRuntime.IsServer && itemCells.TryGetValue(itemUID, out var value))
		{
			itemCells.Remove(itemUID);
			consumedSpaces.Enqueue((value, playerUID));
		}
	}

	private void OnItemParentChanged(ulong itemUID, Transform oldParent)
	{
		if (!NetRuntime.IsServer || !CanTakeItems || oldParent != grid.transform || !itemCells.ContainsKey(itemUID))
		{
			return;
		}
		RoleData roleData = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(itemUID)?.GetData<RoleData>();
		if (roleData != null)
		{
			MountingPointDataNet mountingPointNet = roleData.NetData.MountingPointNet;
			Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(mountingPointNet.MountingUID);
			if (mountingPointNet.HaveValue && unitByUID != null && unitByUID.isPlayer && unitByUID.IsStudent && (mountingPointNet.MountingPoint == EUnitPartType.HandPosition || mountingPointNet.MountingPoint == EUnitPartType.Mouth))
			{
				QueueConsumedSpaces();
				refillPending = pickupRefillSpaces.Count > 0;
			}
		}
	}

	private void QueueConsumedSpaces()
	{
		while (consumedSpaces.Count > 0)
		{
			pickupRefillSpaces.Enqueue(consumedSpaces.Dequeue());
		}
	}

	private void OnClassStateChanged(EClassroomState state)
	{
		if (!IsClassing)
		{
			generation++;
			filling = (refillPending = false);
			initialStockCreated = false;
		}
		else if (NetRuntime.IsServer && (!initialStockCreated || !isOpen))
		{
			refillPending = true;
		}
	}

	private void ApplyAnimation(bool immediate)
	{
		if (animator != null)
		{
			animator.SetBool("IsOpen", isOpen);
			if (immediate)
			{
				animator.Play(isOpen ? "Open" : "Close", 0, 1f);
			}
		}
		(SingletonT<UIManager>.Instance.GetOpenUI(EUIWindowType.Interection) as UIInterectionView)?.RefreshInterect(base.owner);
	}

	public bool CanInteract(Unit player)
	{
		if (Ready && InClass && player != null && player.isActived && player.isPlayer && player.IsStudent && !player.IsDead && !player.IsBeControlled() && player.transform != null && base.owner.transform != null && Vector3.Distance(player.Position, base.owner.Position) <= 4f)
		{
			if (player.CurState() != 0)
			{
				return player.CurState() == 1;
			}
			return true;
		}
		return false;
	}

	public void HandleRequest(IceBoxRequest_C2S request)
	{
		if (NetRuntime.IsServer && request.version == version && CanInteract(MonoSingletonT<UnitManager>.Instance.GetUnitByUID(request.playerUID)))
		{
			isOpen = !isOpen;
			version++;
			generation++;
			filling = false;
			closingPlayerUID = (isOpen ? 0 : request.playerUID);
			if (!isOpen)
			{
				QueueConsumedSpaces();
			}
			refillPending = !isOpen || (!initialStockCreated && IsClassing && CampusGateLayoutComponent.ActiveLayout != null);
			ApplyAnimation(immediate: false);
			MonoSingletonT<RoomManager>.Instance.BroadcastToAllExceptHost(CreateState());
		}
	}

	public IceBoxState_S2C CreateState()
	{
		return new IceBoxState_S2C
		{
			boxUID = base.owner.UID,
			version = version,
			isOpen = isOpen
		};
	}

	public void Apply(IceBoxState_S2C state)
	{
		if (!receivedState || state.version > version)
		{
			bool immediate = !receivedState;
			receivedState = true;
			version = state.version;
			isOpen = state.isOpen;
			ApplyAnimation(immediate);
		}
	}

	public override void OnUpdate(float dt)
	{
		base.OnUpdate(dt);
		if (!Ready)
		{
			return;
		}
		if (!NetRuntime.IsServer)
		{
			if (!receivedState && Time.time >= nextQuery)
			{
				nextQuery = Time.time + 2f;
				MonoSingletonT<RoomManager>.Instance.SendToServer(new IceBoxQuery_C2S
				{
					boxUID = base.owner.UID
				});
			}
		}
		else if (IsClassing && refillPending && !filling)
		{
			CampusGateLayoutComponent campusGateLayoutComponent = (initialStockCreated ? null : CampusGateLayoutComponent.ActiveLayout);
			if (campusGateLayoutComponent == null || campusGateLayoutComponent.TryStartCampusStock())
			{
				refillPending = false;
				RefillAsync(campusGateLayoutComponent).Forget();
			}
		}
	}

	private bool CanFill(int token)
	{
		if (token == generation && NetRuntime.IsServer && Ready)
		{
			return IsClassing;
		}
		return false;
	}

	private async UniTask RefillAsync(CampusGateLayoutComponent layout)
	{
		int token = generation;
		bool initialStock = !initialStockCreated;
		bool fillAll = initialStock || !isOpen;
		filling = true;
		if (initialStock)
		{
			consumedSpaces.Clear();
			pickupRefillSpaces.Clear();
		}
		try
		{
			missingItems.Clear();
			foreach (KeyValuePair<ulong, RectInt> itemCell in itemCells)
			{
				Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(itemCell.Key);
				if (unitByUID == null || !unitByUID.isActived || unitByUID.IsDead)
				{
					missingItems.Add(itemCell.Key);
				}
			}
			foreach (ulong missingItem in missingItems)
			{
				itemCells.Remove(missingItem);
			}
			int randomPoolId = config.GetRandomPoolId(MonoSingletonT<ClassroomManager>.Instance.currentFloor, MonoSingletonT<UnitManager>.Instance.StudentCount, initialStock);
			RandomPool pool = Tables.TbRandomPool?.GetOrDefault(randomPoolId);
			if (pool == null)
			{
				return;
			}
			int capacity = Mathf.Max(1, ConfigManager.LevelSceneSetting.iceBoxCapacity);
			int attempts = capacity * 4;
			bool first = true;
			while (CanFill(token) && itemCells.Count < capacity && (fillAll || pickupRefillSpaces.Count > 0) && attempts-- > 0)
			{
				bool hasRequest = !initialStock && pickupRefillSpaces.Count > 0;
				(RectInt cells, ulong playerUID) request = (hasRequest ? pickupRefillSpaces.Peek() : default((RectInt, ulong)));
				ulong playerUID = (initialStock ? 0 : closingPlayerUID);
				if (hasRequest)
				{
					playerUID = request.playerUID;
				}
				IReadOnlyDictionary<int, float> foodRefillMultipliers = StudentItemWeights.GetFoodRefillMultipliers(pool, playerUID, StudentItemWeights.GetCurrentMultipliers());
				IReadOnlyDictionary<int, float> weightMultipliers = foodRefillMultipliers;
				List<int> randomWithCfg = RandomUtil.GetRandomWithCfg(randomPoolId, 1, null, null, 1f, weightMultipliers);
				if (randomWithCfg == null || randomWithCfg.Count == 0)
				{
					break;
				}
				foreach (int itemID in randomWithCfg)
				{
					if (!CanFill(token) || itemCells.Count >= capacity || (!fillAll && pickupRefillSpaces.Count == 0))
					{
						break;
					}
					if (!first && layout != null)
					{
						while (!layout.TryStartCampusStock())
						{
							await UniTask.NextFrame();
							if (!CanFill(token) || CampusGateLayoutComponent.ActiveLayout != layout)
							{
								return;
							}
						}
					}
					first = false;
					RectInt? refillSpace = (fillAll ? ((RectInt?)null) : new RectInt?(request.cells));
					bool flag = await TryCreateFood(itemID, token, refillSpace, playerUID);
					if (!CanFill(token))
					{
						return;
					}
					if (flag & hasRequest)
					{
						pickupRefillSpaces.Dequeue();
						break;
					}
				}
			}
			if (initialStock && CanFill(token) && itemCells.Count > 0)
			{
				initialStockCreated = true;
			}
		}
		finally
		{
			if (token == generation)
			{
				filling = false;
			}
		}
	}

	private async UniTask<bool> TryCreateFood(int itemID, int token, RectInt? refillSpace, ulong playerUID)
	{
		cfg.Unit orDefault = Tables.TbUnit.GetOrDefault(itemID);
		if (orDefault == null || orDefault.Type != 6 || string.IsNullOrEmpty(orDefault.ModelPath))
		{
			return false;
		}
		AssetRequest request = AssetsMgr.LoadAsync<GameObject>(orDefault.ModelPath);
		try
		{
			if (!request.isDone)
			{
				await UniTask.WaitUntil(() => request.isDone);
			}
			if (!CanFill(token) || !StudentItemWeights.CanSpawnFoodRefillItem(playerUID, itemID))
			{
				return false;
			}
			GameObject gameObject = request.asset as GameObject;
			ItemPlacementGrid itemPlacementGrid = ((gameObject != null) ? gameObject.GetComponentInChildren<ItemPlacementGrid>(includeInactive: true) : null);
			if (itemPlacementGrid == null || gameObject.transform.localToWorldMatrix.determinant == 0f || grid.transform.localToWorldMatrix.determinant == 0f)
			{
				Debug.LogWarning($"冰箱零食 {itemID} 缺少有效的 ItemPlacementGrid 或模型缩放无效。", config);
				return false;
			}
			List<RectInt> list = new List<RectInt>(itemCells.Values);
			if (refillSpace.HasValue)
			{
				for (int num = 0; num < grid.Rows; num++)
				{
					for (int num2 = 0; num2 < grid.Columns; num2++)
					{
						if (!refillSpace.Value.Contains(new Vector2Int(num2, num)))
						{
							list.Add(new RectInt(num2, num, 1, 1));
						}
					}
				}
			}
			if (!DrawerGridLayout.TryPlaceSingle(grid.Columns, grid.Rows, new DrawerGridLayout.Item
			{
				size = new Vector2Int(itemPlacementGrid.Columns, itemPlacementGrid.Rows),
				rotatedSize = new Vector2Int(itemPlacementGrid.Rows, itemPlacementGrid.Columns),
				allowRotate = itemPlacementGrid.AllowRotate90
			}, list, out var placement))
			{
				return false;
			}
			Transform transform = grid.transform;
			Quaternion rotation = Quaternion.Inverse(gameObject.transform.rotation) * itemPlacementGrid.WorldRotation;
			Quaternion quaternion = Quaternion.Inverse(transform.rotation) * grid.WorldRotation * Quaternion.Euler(0f, placement.rotated ? 90f : 0f, 0f) * Quaternion.Inverse(rotation);
			Vector3 b = gameObject.transform.InverseTransformPoint(itemPlacementGrid.WorldMatrix.MultiplyPoint3x4(Vector3.zero));
			Vector3 vector5 = transform.InverseTransformPoint(grid.WorldMatrix.MultiplyPoint3x4(grid.GetCellCenter(placement.cells))) - quaternion * Vector3.Scale(gameObject.transform.localScale, b);
			MountingPointDataNet mount = new MountingPointDataNet
			{
				HaveValue = true,
				MountingUID = base.owner.UID,
				MountingPoint = EUnitPartType.None,
				IsKinematic = true,
				IsInteraction = true,
				LayerName = "Interaction",
				UseLocalPose = true,
				LocalPosition = vector5,
				LocalRotation = quaternion.eulerAngles,
				LocalScale = gameObject.transform.localScale,
				isSync = false
			};
			UnitDataNet data = MonoSingletonT<UnitManager>.Instance.CreateUnitNetData(itemID, transform.TransformPoint(vector5), (transform.rotation * quaternion).eulerAngles, delegate(ref UnitDataNet net)
			{
				net.MountingPointNet = mount;
				net.IsInteraction = true;
				net.IgnoreSync = true;
			}, 0uL);
			if (MonoSingletonT<UnitManager>.Instance.CreateCommonUnit(data, isLocal: true) != null)
			{
				StudentItemWeights.OnRefillItemSpawned(playerUID, itemID);
				itemCells.Add(data.UID, placement.cells);
				return true;
			}
			return false;
		}
		finally
		{
			AssetsMgr.Unload(request);
		}
	}

	public void GetInterectShow(ref List<InterectData> data)
	{
		data.Clear();
		Unit localPlayer = MonoSingletonT<UnitManager>.Instance.localPlayer;
		if (Ready && InClass && localPlayer != null && localPlayer.IsStudent)
		{
			data.Add(new InterectData(eCmdType.Interect1, SingletonT<LocalizationMgr>.Instance.GetText(isOpen ? "Unit_Interact_Close" : "Unit_Interact_Open")));
		}
	}

	public void Interect(eCmdType command, eClickType click, float holdTime)
	{
		if (command == eCmdType.Interect1 && click == eClickType.Down)
		{
			Unit localPlayer = MonoSingletonT<UnitManager>.Instance.localPlayer;
			if (CanInteract(localPlayer))
			{
				RequestToggle(localPlayer);
			}
		}
	}

	private void RequestToggle(Unit player)
	{
		IceBoxRequest_C2S iceBoxRequest_C2S = new IceBoxRequest_C2S
		{
			boxUID = base.owner.UID,
			playerUID = player.UID,
			version = version
		};
		if (NetRuntime.IsServer)
		{
			HandleRequest(iceBoxRequest_C2S);
		}
		else
		{
			MonoSingletonT<RoomManager>.Instance.SendToServer(iceBoxRequest_C2S);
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
		}
	}

	public void OnDisSelect()
	{
		SingletonT<UIManager>.Instance.CloseUI(EUIWindowType.Interection);
	}

	public void OnUse(bool use, bool result)
	{
	}

	public override void OnResetData()
	{
		base.OnResetData();
		consumedSpaces.Clear();
		pickupRefillSpaces.Clear();
		closingPlayerUID = 0uL;
		generation++;
		filling = (initialStockCreated = false);
		if (NetRuntime.IsServer)
		{
			isOpen = false;
			version++;
			refillPending = true;
			ApplyAnimation(immediate: true);
			MonoSingletonT<RoomManager>.Instance.BroadcastToAllExceptHost(CreateState());
		}
	}

	private void ClearBinding()
	{
		generation++;
		closingPlayerUID = 0uL;
		consumedSpaces.Clear();
		pickupRefillSpaces.Clear();
		filling = (refillPending = (initialStockCreated = false));
		if (animator != null)
		{
			animator.SetBool("IsOpen", value: false);
			animator.Play("Close", 0, 1f);
		}
		config = null;
		grid = null;
		animator = null;
	}

	public override void OnDisBindObj(ObjectModel obj)
	{
		ClearBinding();
		base.OnDisBindObj(obj);
	}

	public override void OnPassive()
	{
		MsgCenter.UnRegister(301, this);
		MsgCenter.UnRegister(2005, this);
		MsgCenter.UnRegister(2020, this);
		ClearBinding();
		base.OnPassive();
	}

	public override void OnRecycle()
	{
		MsgCenter.UnRegister(301, this);
		MsgCenter.UnRegister(2005, this);
		MsgCenter.UnRegister(2020, this);
		ClearBinding();
		itemCells.Clear();
		consumedSpaces.Clear();
		pickupRefillSpaces.Clear();
		missingItems.Clear();
		isOpen = (receivedState = (initialStockCreated = false));
		version = 0u;
		nextQuery = 0f;
		base.owner = null;
		base.OnRecycle();
	}
}
