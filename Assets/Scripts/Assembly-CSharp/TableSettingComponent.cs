using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using Mirror;
using UnityEngine;
using cfg;

public class TableSettingComponent : UnitComponent
{
	internal readonly List<SportsEquipmentComponent> SportsEquipment = new List<SportsEquipmentComponent>();

	internal readonly List<PlaygroundComponent> Playgrounds = new List<PlaygroundComponent>();

	public List<TableConfig> totalTables;

	public bool loadFinished;

	public List<Unit> allUnits = new List<Unit>();

	public List<AutoSyncObject> totalSyncObjects = new List<AutoSyncObject>();

	private int loadVersion;

	private bool creating;

	private ObjectModel boundModel;

	private List<KeyValuePair<ulong, Unit>> pendingUnits;

	private List<AutoSyncObject> hiddenStillLifeFruit;

	private Dictionary<Unit, Pose> stillLifeFruitSlots;

	private Queue<(int itemID, Pose slot)> missingStillLifeFruit;

	internal PlaygroundNavigationArea CleaningInteriorArea { get; set; }

	internal PlaygroundNavigationArea CleaningFloorArea { get; set; }

	public bool LoadFailed { get; private set; }

	private bool IsArtLayout => base.owner.UnitTable?.SubType == ClassroomManager.LayoutSubtypeForFloor(13);

	internal bool OwnsBoundUnit(Unit unit)
	{
		if (unit.model is AutoSyncObject autoSyncObject && autoSyncObject.UID == unit.UID)
		{
			return totalSyncObjects.Contains(autoSyncObject);
		}
		return false;
	}

	internal void ReleaseBoundUnits()
	{
		foreach (AutoSyncObject totalSyncObject in totalSyncObjects)
		{
			if (!(totalSyncObject == null) && !(totalSyncObject == boundModel) && totalSyncObject.UID != 0L)
			{
				Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(totalSyncObject.UID);
				if (unitByUID?.model == totalSyncObject)
				{
					unitByUID.Back();
				}
			}
		}
	}

	public override void OnBindObj(ObjectModel obj)
	{
		base.OnBindObj(obj);
		CancelLoading();
		boundModel = obj;
		creating = false;
		loadFinished = false;
		LoadFailed = false;
		allUnits = new List<Unit>();
		totalSyncObjects = new List<AutoSyncObject>();
		if (!IsArtLayout || !obj.TryGetComponent<TableSettingConfig>(out var component) || !component.TryCollectArtBindings(totalSyncObjects))
		{
			TableConfig[] componentsInChildren = obj.GetComponentsInChildren<TableConfig>();
			foreach (TableConfig tableConfig in componentsInChildren)
			{
				if (tableConfig.IsExamDesk)
				{
					tableConfig.examPaperObject.gameObject.SetActive(value: true);
				}
			}
			obj.GetComponentsInChildren(includeInactive: false, totalSyncObjects);
		}
		if (!IsArtLayout)
		{
			return;
		}
		foreach (AutoSyncObject totalSyncObject in totalSyncObjects)
		{
			if (ThrowablePeelFoodComponent.HasThrowablePeel(totalSyncObject.markUnitID))
			{
				(hiddenStillLifeFruit ?? (hiddenStillLifeFruit = new List<AutoSyncObject>())).Add(totalSyncObject);
				totalSyncObject.gameObject.SetActive(value: false);
			}
		}
		if (hiddenStillLifeFruit != null)
		{
			MsgCenter.Register<EClassroomState>(301, OnStillLifeClassStateChanged);
		}
	}

	internal void CreateUnitFromModel()
	{
		if (MonoSingletonT<NetManager>.Instance.IsHost() && !creating && !loadFinished && !LoadFailed)
		{
			CreateUnitsAsync(null).Forget();
		}
	}

	internal void OnResponseLoadSetting(List<ClassroomUnitSpawn> entries, ClientClassSettingWait wait)
	{
		if (!creating && !loadFinished && !LoadFailed)
		{
			CreateUnitsAsync(entries, wait).Forget();
		}
	}

	private async UniTask CreateUnitsAsync(List<ClassroomUnitSpawn> entries, ClientClassSettingWait wait = null)
	{
		creating = true;
		int version = loadVersion;
		ObjectModel model = boundModel;
		Unit settingOwner = base.owner;
		ulong settingUID = settingOwner.UID;
		int sceneVersion = MonoSingletonT<SceneManager>.Instance.SceneChangeVersion;
		bool host = MonoSingletonT<NetManager>.Instance.IsHost();
		AutoSyncObject[] marks = totalSyncObjects.ToArray();
		List<Unit> units = allUnits;
		List<KeyValuePair<ulong, Unit>> created = (pendingUnits = new List<KeyValuePair<ulong, Unit>>(marks.Length));
		bool completed = false;
		EClassroomState curState = MonoSingletonT<ClassroomManager>.Instance.curState;
		bool classroomLoad = curState == EClassroomState.Prepare || curState == EClassroomState.Classing;
		double bindingStarted = Time.realtimeSinceStartupAsDouble;
		double maxBindingSliceMs = 0.0;
		int count = marks.Length;
		NetworkQualityLog.RecordClassroomLayout(settingUID, "binding_started", count);
		try
		{
			if (IsArtLayout)
			{
				await ConfigManager.PreloadDoodleBrushAsync();
				if (!IsLoadCurrent(version, model, settingOwner, settingUID, sceneVersion, classroomLoad))
				{
					return;
				}
			}
			TableSettingConfig component = model.GetComponent<TableSettingConfig>();
			int batchSize = Mathf.Max(1, (component != null) ? component.unitBindingsPerFrame : 10);
			double budget = (double)Mathf.Max(0.1f, (component != null) ? component.unitBindingBudgetMs : 2f) / 1000.0;
			if (!host && entries.Count != count)
			{
				throw new InvalidOperationException($"教室清单与本地标记数量不同，settingUID={settingUID}，清单={entries.Count}，本地={count}。");
			}
			HashSet<ulong> hashSet = (host ? null : new HashSet<ulong>());
			for (int i = 0; i < count; i++)
			{
				if (marks[i] == null || (!host && (entries[i].unitUID == 0L || !hashSet.Add(entries[i].unitUID))))
				{
					throw new InvalidOperationException($"教室配置子物体无效，settingUID={settingUID}，index={i}");
				}
			}
			bool cleaningLayout = settingOwner.UnitTable?.SubType == MonoSingletonT<ClassroomManager>.Instance.GetTableSetSubtype(12);
			HashSet<ObjectModel> foodDrawers = ((host & cleaningLayout) ? SelectCleaningFoodDrawers(marks) : null);
			List<ClassroomUnitSpawn> response = (host ? new List<ClassroomUnitSpawn>(count) : null);
			int num = 0;
			double realtimeSinceStartupAsDouble = Time.realtimeSinceStartupAsDouble;
			for (int j = 0; j < count; j++)
			{
				if (!IsLoadCurrent(version, model, settingOwner, settingUID, sceneVersion, classroomLoad))
				{
					return;
				}
				AutoSyncObject autoSyncObject = marks[j];
				if (autoSyncObject == null)
				{
					throw new InvalidOperationException($"教室配置子物体在加载途中失效，settingUID={settingUID}，index={j}");
				}
				UnitDataNet data = MonoSingletonT<UnitManager>.Instance.CreateUnitNetData(autoSyncObject.markUnitID, autoSyncObject.transform.position, autoSyncObject.transform.eulerAngles, null, host ? 0 : entries[j].unitUID, syncMsg: false);
				bool flag = hiddenStillLifeFruit != null && ThrowablePeelFoodComponent.HasThrowablePeel(data.ID);
				if (flag)
				{
					data.IsInteraction = false;
				}
				if (!host)
				{
					data.UseToiletFoodLogic = entries[j].useToiletFoodLogic;
				}
				bool flag2 = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(data.UID) != null;
				Unit unit = null;
				try
				{
					unit = MonoSingletonT<UnitManager>.Instance.CreateCommonUnitAndBindObject(data, host, autoSyncObject);
				}
				finally
				{
					Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(data.UID);
					if (!flag2 && unitByUID != null)
					{
						created.Add(new KeyValuePair<ulong, Unit>(data.UID, unitByUID));
					}
				}
				if (unit == null)
				{
					throw new InvalidOperationException($"创建教室子物体失败，settingUID={settingUID}，index={j}");
				}
				if (flag)
				{
					autoSyncObject.gameObject.SetActive(value: false);
					if (host)
					{
						Transform transform = model.transform;
						TrackStillLifeFruit(unit, new Pose(transform.InverseTransformPoint(autoSyncObject.transform.position), Quaternion.Inverse(transform.rotation) * autoSyncObject.transform.rotation));
					}
				}
				if (cleaningLayout)
				{
					DrawerComponent component2 = unit.GetComponent<DrawerComponent>();
					if (component2 != null)
					{
						component2.ConfigureCleaningDesk(foodDrawers?.Contains(autoSyncObject) ?? false);
						wait?.ApplyPendingDrawerState(component2);
					}
				}
				if (wait != null && IsArtLayout)
				{
					DoodleBoardComponent component3 = unit.GetComponent<DoodleBoardComponent>();
					if (component3 != null)
					{
						wait.InitializeDoodleBoard(component3);
					}
				}
				units.TryAdd(unit);
				if (host)
				{
					SportsEquipmentComponent component4 = unit.GetComponent<SportsEquipmentComponent>();
					if (component4 != null)
					{
						SportsEquipment.TryAdd(component4);
					}
				}
				if (host)
				{
					PlaygroundComponent component5 = unit.GetComponent<PlaygroundComponent>();
					if (component5 != null)
					{
						Playgrounds.TryAdd(component5);
					}
				}
				response?.Add(new ClassroomUnitSpawn
				{
					unitUID = data.UID,
					useToiletFoodLogic = data.UseToiletFoodLogic
				});
				num++;
				if (j + 1 < count && (num >= batchSize || Time.realtimeSinceStartupAsDouble - realtimeSinceStartupAsDouble >= budget))
				{
					maxBindingSliceMs = Math.Max(maxBindingSliceMs, (Time.realtimeSinceStartupAsDouble - realtimeSinceStartupAsDouble) * 1000.0);
					await UniTask.NextFrame();
					num = 0;
					realtimeSinceStartupAsDouble = Time.realtimeSinceStartupAsDouble;
				}
			}
			if (!IsLoadCurrent(version, model, settingOwner, settingUID, sceneVersion, classroomLoad))
			{
				return;
			}
			NetworkQualityLog.RecordClassroomLayout(maxWorkMs: Math.Max(maxBindingSliceMs, (Time.realtimeSinceStartupAsDouble - realtimeSinceStartupAsDouble) * 1000.0), settingUID: settingUID, stage: "binding_finished", entries: count, elapsedMs: (Time.realtimeSinceStartupAsDouble - bindingStarted) * 1000.0);
			if (host && Transport.active != null && MonoSingletonT<RoomManager>.Instance.CurrentRoom != null)
			{
				int maxBytes = Math.Min(960, NetworkMessages.MaxMessageSize(0));
				Room room = MonoSingletonT<RoomManager>.Instance.CurrentRoom;
				List<ClassSettingCreatedMessageResponse_S2C> list = new List<ClassSettingCreatedMessageResponse_S2C>(ClassroomMessageHandler.SplitClassroomLayout(settingUID, response, maxBytes));
				foreach (ClassSettingCreatedMessageResponse_S2C chunk in list)
				{
					await UniTask.NextFrame();
					if (!IsLoadCurrent(version, model, settingOwner, settingUID, sceneVersion, classroomLoad) || MonoSingletonT<RoomManager>.Instance.CurrentRoom != room)
					{
						return;
					}
					MonoSingletonT<RoomManager>.Instance.BroadcastToAllExceptHost(chunk);
				}
			}
			completed = true;
			loadFinished = true;
			OnStillLifeClassStateChanged(MonoSingletonT<ClassroomManager>.Instance.curState);
		}
		catch (Exception exception)
		{
			Debug.LogException(exception);
		}
		finally
		{
			if (!completed)
			{
				NetworkQualityLog.RecordClassroomLayout(settingUID, "binding_cancelled_or_failed", count, (Time.realtimeSinceStartupAsDouble - bindingStarted) * 1000.0);
				RollbackUnits(created);
				units.Clear();
			}
			if (version == loadVersion)
			{
				pendingUnits = null;
				creating = false;
				LoadFailed = !completed;
				if (!completed)
				{
					ClearStillLifeFruit();
					SportsEquipment.Clear();
					Playgrounds.Clear();
				}
			}
		}
	}

	private void OnStillLifeClassStateChanged(EClassroomState state)
	{
		if (state == EClassroomState.Classing && loadFinished)
		{
			RestoreStillLifeFruit();
		}
	}

	private void RestoreStillLifeFruit()
	{
		if (hiddenStillLifeFruit == null)
		{
			return;
		}
		MsgCenter.UnRegister(301, this);
		foreach (AutoSyncObject item in hiddenStillLifeFruit)
		{
			if (!(item == null))
			{
				Unit unit = ((item.UID != 0L) ? MonoSingletonT<UnitManager>.Instance.GetUnitByUID(item.UID) : null);
				if (unit?.model == item)
				{
					RoleData data = unit.GetData<RoleData>();
					MountingPointDataNet mountingPointNet = data.NetData.MountingPointNet;
					data.NetData.IsInteraction = !mountingPointNet.HaveValue || mountingPointNet.IsInteraction;
				}
				item.gameObject.SetActive(value: true);
			}
		}
		hiddenStillLifeFruit = null;
	}

	private void TrackStillLifeFruit(Unit fruit, Pose slot)
	{
		(stillLifeFruitSlots ?? (stillLifeFruitSlots = new Dictionary<Unit, Pose>()))[fruit] = slot;
		fruit.ModelOrMountChanged += OnStillLifeFruitChanged;
	}

	private void OnStillLifeFruitChanged(Unit fruit)
	{
		MountingPointDataNet? mountingPointDataNet = fruit.GetData<RoleData>()?.NetData.MountingPointNet;
		if (mountingPointDataNet.HasValue && mountingPointDataNet.GetValueOrDefault().MountingPoint == EUnitPartType.HandPosition && mountingPointDataNet.Value.MountingUID != 0L && stillLifeFruitSlots.Remove(fruit, out var value))
		{
			fruit.ModelOrMountChanged -= OnStillLifeFruitChanged;
			(missingStillLifeFruit ?? (missingStillLifeFruit = new Queue<(int, Pose)>())).Enqueue((fruit.ID, value));
			if (missingStillLifeFruit.Count == 1)
			{
				RestockStillLifeFruit(loadVersion, MonoSingletonT<SceneManager>.Instance.SceneChangeVersion).Forget();
			}
		}
	}

	private async UniTask RestockStillLifeFruit(int version, int sceneVersion)
	{
		while (missingStillLifeFruit.Count > 0)
		{
			await UniTask.Delay(TimeSpan.FromSeconds(12.0));
			if (version != loadVersion)
			{
				break;
			}
			if (LoadFailed || boundModel == null || sceneVersion != MonoSingletonT<SceneManager>.Instance.SceneChangeVersion || MonoSingletonT<ClassroomManager>.Instance.curState != EClassroomState.Classing)
			{
				missingStillLifeFruit.Clear();
				break;
			}
			(int itemID, Pose slot) tuple = missingStillLifeFruit.Peek();
			int item = tuple.itemID;
			Pose item2 = tuple.slot;
			Transform transform = boundModel.transform;
			Unit unit = MonoSingletonT<UnitManager>.Instance.CreateLooseItem(item, transform.TransformPoint(item2.position) + Vector3.up * 0.3f, (transform.rotation * item2.rotation).eulerAngles);
			if (unit != null)
			{
				TrackStillLifeFruit(unit, item2);
				missingStillLifeFruit.Dequeue();
			}
		}
	}

	private void ClearStillLifeFruit()
	{
		missingStillLifeFruit?.Clear();
		if (stillLifeFruitSlots == null)
		{
			return;
		}
		foreach (Unit key in stillLifeFruitSlots.Keys)
		{
			key.ModelOrMountChanged -= OnStillLifeFruitChanged;
		}
		stillLifeFruitSlots.Clear();
	}

	private static HashSet<ObjectModel> SelectCleaningFoodDrawers(AutoSyncObject[] marks)
	{
		HashSet<ObjectModel> hashSet = new HashSet<ObjectModel>();
		int cleaningFoodDrawerCount = ConfigManager.GameSetting.CleaningFoodDrawerCount;
		if (cleaningFoodDrawerCount <= 0)
		{
			return hashSet;
		}
		List<ObjectModel> list = new List<ObjectModel>();
		foreach (AutoSyncObject autoSyncObject in marks)
		{
			if (!autoSyncObject.isActiveAndEnabled)
			{
				continue;
			}
			cfg.Unit orDefault = Tables.TbUnit.GetOrDefault(autoSyncObject.markUnitID);
			if (orDefault != null && orDefault.SubType == 303)
			{
				TableConfig componentInParent = autoSyncObject.GetComponentInParent<TableConfig>();
				if (componentInParent != null && componentInParent.isActiveAndEnabled && !(componentInParent is TeacherTableConfig) && componentInParent.AllowDrawerItemGeneration && componentInParent.drawerUnit == autoSyncObject)
				{
					list.Add(autoSyncObject);
				}
			}
		}
		int num = Mathf.Min(cleaningFoodDrawerCount, list.Count);
		for (int j = 0; j < num; j++)
		{
			int index = UnityEngine.Random.Range(j, list.Count);
			hashSet.Add(list[index]);
			list[index] = list[j];
		}
		return hashSet;
	}

	private bool IsLoadCurrent(int version, ObjectModel model, Unit settingOwner, ulong settingUID, int sceneVersion, bool classroomLoad)
	{
		if (version == loadVersion && base.owner == settingOwner && settingOwner.UID == settingUID && settingOwner.isActived && model != null && settingOwner.model == model && MonoSingletonT<SceneManager>.Instance.SceneChangeVersion == sceneVersion)
		{
			if (classroomLoad)
			{
				EClassroomState curState = MonoSingletonT<ClassroomManager>.Instance.curState;
				return curState == EClassroomState.Prepare || curState == EClassroomState.Classing;
			}
			return true;
		}
		return false;
	}

	private void CancelLoading()
	{
		RestoreStillLifeFruit();
		ClearStillLifeFruit();
		SportsEquipment.Clear();
		Playgrounds.Clear();
		CleaningInteriorArea = null;
		CleaningFloorArea = null;
		loadVersion++;
		creating = false;
		loadFinished = false;
		LoadFailed = true;
		boundModel = null;
		List<KeyValuePair<ulong, Unit>> list = pendingUnits;
		pendingUnits = null;
		if (list != null)
		{
			RollbackUnits(list);
		}
	}

	private static void RollbackUnits(List<KeyValuePair<ulong, Unit>> units)
	{
		while (units.Count > 0)
		{
			int index = units.Count - 1;
			KeyValuePair<ulong, Unit> keyValuePair = units[index];
			units.RemoveAt(index);
			if (MonoSingletonT<UnitManager>.Instance.GetUnitByUID(keyValuePair.Key) == keyValuePair.Value)
			{
				keyValuePair.Value.Back();
			}
		}
	}

	public override void OnPassive()
	{
		CancelLoading();
		base.OnPassive();
	}

	public override void OnDisBindObj(ObjectModel obj)
	{
		CancelLoading();
		base.OnDisBindObj(obj);
	}

	public override void OnRecycle()
	{
		CancelLoading();
		totalTables = null;
		totalSyncObjects.Clear();
		allUnits.Clear();
		base.OnRecycle();
	}

	public void ResetState()
	{
	}
}
