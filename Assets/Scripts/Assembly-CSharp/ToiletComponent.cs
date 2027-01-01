using System;
using System.Collections.Generic;
using DG.Tweening;
using FMOD.Studio;
using Mirror;
using UnityEngine;

public class ToiletComponent : ChairComponent
{
	private sealed class FlushVisual
	{
		public Unit item;

		public Transform transform;

		public Tween tween;
	}

	private const float FlushSpiralRadius = 0.12f;

	private const float FlushSinkDepth = 0.06f;

	private const float FlushOrbitTurns = 2f;

	private readonly Dictionary<ulong, FlushVisual> flushVisuals = new Dictionary<ulong, FlushVisual>();

	private readonly List<ToiletFlushItemNet> pendingFlushItems = new List<ToiletFlushItemNet>();

	private ToiletFlushItemNet[] appliedItems;

	private ToiletFlushItemNet[] scheduledItems;

	private int firstFlushIndex;

	private bool flushBindingsDirty;

	private float nextBindingRetry;

	private double nextVisualEnd = double.PositiveInfinity;

	private Tween flushingSoundFade;

	private EventInstance? flushingSound;

	private ulong flushingSoundUID;

	private bool waterHadItems;

	private bool waterWasClogged;

	private float npcDoorCloseAt;

	private uint npcDoorOpenCycle;

	public ToiletConfig Config { get; private set; }

	public ToiletModelConfig ModelConfig { get; private set; }

	public Transform StandPoint { get; private set; }

	public Transform FlushPoint { get; private set; }

	public static float InsertFlushDuration => ConfigManager.GameSetting.ToiletInsertFlushDuration;

	private ToiletFlushItemNet[] FlushItems => base.owner.GetData<RoleData>().NetData.ToiletFlushItems ?? Array.Empty<ToiletFlushItemNet>();

	public bool IsFlushing
	{
		get
		{
			if (!IsClogged)
			{
				return FlushItems.Length != 0;
			}
			return false;
		}
	}

	public LevelSceneSetting Settings => ConfigManager.LevelSceneSetting;

	public override bool AllowNPCSit
	{
		get
		{
			if (Config != null && ModelConfig != null)
			{
				return ModelConfig.allowNPCSit;
			}
			return false;
		}
	}

	public bool IsClogged => base.owner.GetData<RoleData>().NetData.ToiletClogged;

	public uint Revision { get; private set; }

	internal override bool ReceivesFixedUpdate => false;

	public override Unit GetDrawerUnit()
	{
		return Config?.GetDrawerUnit();
	}

	public override void OnBindObj(ObjectModel obj)
	{
		Config = obj.GetComponentInParent<ToiletConfig>();
		Config?.GetDoor()?.ReadOccupant();
		config = null;
		ModelConfig = obj.GetComponent<ToiletModelConfig>();
		sitPosTrans = obj.GetPart(EUnitPartType.Part3);
		StandPoint = obj.GetPart(EUnitPartType.Part4);
		FlushPoint = obj.GetPart(EUnitPartType.Part5);
		ModelConfig?.flushEffect?.ConfigureTiming(InsertFlushDuration, 2f, 0.06f, (FlushPoint != null) ? FlushPoint.position : obj.transform.position);
		base.owner.GetComponent<SyncTransformComponet>()?.SetBlockSyncEnt(isStop: true);
		RefreshVisuals();
		ApplyContainedItems();
		UpdateFlushWater();
	}

	public bool CanSit(Unit user)
	{
		if (Config != null && sitPosTrans != null && !isSitted && ToiletInteractionUtility.CanInteract(user, base.owner) && user.IsStudent && !user.IsSitting && !user.BodyActionsBlocked)
		{
			return !ChairComponent.IsClassFinishSitBlocked();
		}
		return false;
	}

	public static bool CanInsert(Unit item)
	{
		if (item != null && item.isActived)
		{
			if (item.GetComponent<FoodComponent>() == null)
			{
				return item.GetComponent<PhoneComponent>() != null;
			}
			return true;
		}
		return false;
	}

	public override void GetInterectShow(ref List<InterectData> interectDatas)
	{
		interectDatas.Clear();
		Unit localPlayer = MonoSingletonT<UnitManager>.Instance.localPlayer;
		if (!ToiletInteractionUtility.CanInteract(localPlayer, base.owner))
		{
			return;
		}
		Unit unit = localPlayer.GetComponent<StudentItemUseComponent>()?.currentHoldUnit;
		if (unit?.GetComponent<PlungerComponent>() != null)
		{
			interectDatas.Add(new InterectData(eCmdType.UseItem, SingletonT<LocalizationMgr>.Instance.GetText(IsClogged ? "Unit_Toilet_Unclog" : "Unit_Toilet_NotClogged")));
			if (CanSit(localPlayer))
			{
				interectDatas.Add(new InterectData(eCmdType.Interect1, SingletonT<LocalizationMgr>.Instance.GetText("Unit_Interact_Sit")));
			}
		}
		else if (CanInsert(unit))
		{
			interectDatas.Add(new InterectData(eCmdType.Interect1, SingletonT<LocalizationMgr>.Instance.GetText(IsClogged ? "Unit_Toilet_Clogged" : "Unit_Toilet_Insert")));
		}
		else if (unit == null && CanSit(localPlayer))
		{
			interectDatas.Add(new InterectData(eCmdType.Interect1, SingletonT<LocalizationMgr>.Instance.GetText("Unit_Interact_Sit")));
		}
	}

	public override void Interect(eCmdType cmdType, eClickType clickType, float holdTime)
	{
		if (cmdType != eCmdType.Interect1 || clickType != eClickType.Down)
		{
			return;
		}
		Unit localPlayer = MonoSingletonT<UnitManager>.Instance.localPlayer;
		if (!ToiletInteractionUtility.CanInteract(localPlayer, base.owner))
		{
			return;
		}
		Unit unit = localPlayer.GetComponent<StudentItemUseComponent>()?.currentHoldUnit;
		if (CanInsert(unit))
		{
			if (IsClogged)
			{
				MonoSingletonT<GameNotifyManager>.Instance.ShowRejected("Unit_Toilet_Clogged");
			}
			else
			{
				ToiletInteractionUtility.Request(base.owner, localPlayer, ToiletOperation.Insert, unit);
			}
		}
		else if ((unit == null || unit.GetComponent<PlungerComponent>() != null) && CanSit(localPlayer))
		{
			base.Interect(cmdType, clickType, holdTime);
		}
	}

	public void SetClogged(bool clogged, bool flush, double pauseTime = 0.0)
	{
		RoleData data = base.owner.GetData<RoleData>();
		if (IsClogged != clogged)
		{
			Revision++;
		}
		data.NetData.ToiletClogged = clogged;
		if (clogged)
		{
			data.NetData.ToiletFlushPauseTime = pauseTime;
			ApplyContainedItems();
			StopFlushingSound(0.1f);
		}
		else
		{
			ClearContainedItems();
			if (flush)
			{
				PlayFlushingSound();
			}
		}
		RefreshVisuals();
		RefreshSelectedInteraction();
		UpdateFlushWater();
	}

	private void RefreshSelectedInteraction()
	{
		Unit localPlayer = MonoSingletonT<UnitManager>.Instance.localPlayer;
		if (base.owner != null && base.owner.isActived && localPlayer != null && localPlayer.GetComponent<TargetComponent>()?.curSelectTarget == base.owner)
		{
			(SingletonT<UIManager>.Instance.GetOpenUI(EUIWindowType.Interection) as UIInterectionView)?.RefreshInterect(base.owner);
		}
	}

	private void PlayFlushingSound()
	{
		if (IsFlushing)
		{
			UpdateFlushWater();
		}
		else
		{
			ModelConfig?.flushEffect?.PlayFlush();
		}
		StopFlushingSound();
		if (base.owner.transform != null)
		{
			flushingSoundUID = base.owner.UID;
			PlaySoundRequest request = new PlaySoundRequest
			{
				UserUID = flushingSoundUID
			};
			flushingSound = MonoSingletonT<AudioManager>.Instance.Play(AudioEvents.sfx_toiletFlushing_sfx, base.owner.Position, request, isCache: true);
		}
	}

	private void StopFlushingSound(float fadeDuration = 0f)
	{
		if (fadeDuration > 0f && flushingSoundFade != null)
		{
			return;
		}
		flushingSoundFade?.Kill();
		flushingSoundFade = null;
		if (fadeDuration > 0f && flushingSound.HasValue && flushingSound.Value.isValid())
		{
			EventInstance instance = flushingSound.Value;
			instance.getVolume(out var volume);
			flushingSoundFade = DOVirtual.Float(volume, 0f, fadeDuration, (float value) =>
			{
				if (instance.isValid())
				{
					instance.setVolume(value);
				}
			}).SetEase(Ease.Linear).SetUpdate(isIndependentUpdate: true)
				.OnComplete(() =>
				{
					flushingSoundFade = null;
					ReleaseFlushingSound();
				});
		}
		else
		{
			ReleaseFlushingSound();
		}
	}

	private void ReleaseFlushingSound()
	{
		if (flushingSoundUID != 0L && MonoSingletonT<AudioManager>.IsSingletonActive())
		{
			MonoSingletonT<AudioManager>.Instance.StopAudio(AudioEvents.sfx_toiletFlushing_sfx, flushingSoundUID);
		}
		flushingSound = null;
		flushingSoundUID = 0uL;
	}

	private void RefreshVisuals()
	{
		if (ModelConfig != null && ModelConfig.cloggedVisual != null)
		{
			ModelConfig.cloggedVisual.SetActive(IsClogged);
		}
	}

	public void FlushOnServer(Unit user = null)
	{
		if (MonoSingletonT<NetManager>.Instance.IsHost() && IsClogged)
		{
			ToiletState_S2C toiletState_S2C = new ToiletState_S2C
			{
				unitUID = base.owner.UID,
				userUID = (user?.UID ?? 0),
				operation = ToiletOperation.Unclog,
				value = false,
				flush = true
			};
			MonoSingletonT<RoomManager>.Instance.GetUnitMessageHandler().OnToiletState(toiletState_S2C);
			MonoSingletonT<RoomManager>.Instance.BroadcastToAllExceptHost(toiletState_S2C);
		}
	}

	public override void OnUpdate(float dt)
	{
		RoleData data = base.owner.GetData<RoleData>();
		ToiletFlushItemNet[] flushItems = FlushItems;
		if (flushItems.Length != 0)
		{
			double time = NetworkTime.time;
			if (flushBindingsDirty || appliedItems != flushItems || time >= nextVisualEnd)
			{
				ApplyContainedItems();
			}
			else if (pendingFlushItems.Count > 0 && Time.unscaledTime >= nextBindingRetry)
			{
				RetryPendingItems();
			}
			if (!IsClogged)
			{
				int num = FirstFlushIndex(flushItems);
				if (num >= 0 && time >= flushItems[num].flushEndTime && MonoSingletonT<NetManager>.Instance.IsHost())
				{
					UpdateFlushesOnServer();
				}
				UpdateFlushWater();
			}
			else if (!waterWasClogged || !waterHadItems)
			{
				UpdateFlushWater();
			}
		}
		else if (waterHadItems || data.NetData.ToiletClogged != waterWasClogged)
		{
			UpdateFlushWater();
		}
		ulong toiletSitterUID = data.NetData.ToiletSitterUID;
		if (toiletSitterUID != 0L && sitter == null && sitPosTrans != null)
		{
			Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(toiletSitterUID);
			if (unitByUID != null && unitByUID.isActived)
			{
				OnResponseSitChair(unitByUID);
			}
		}
		if (!MonoSingletonT<NetManager>.Instance.IsHost() || Config == null)
		{
			return;
		}
		if (sitter == null || !sitter.isActived)
		{
			if (isSitted)
			{
				OnResponseUnitStand();
			}
			npcDoorCloseAt = 0f;
			return;
		}
		ToiletDoorComponent door = Config.GetDoor();
		if (sitter.UnitSubType != EUnitSubType.Student_NPC || door == null || !door.IsOpen)
		{
			npcDoorCloseAt = 0f;
			return;
		}
		if (npcDoorCloseAt == 0f || npcDoorOpenCycle != door.OpenCycle)
		{
			npcDoorOpenCycle = door.OpenCycle;
			float maxInclusive = Mathf.Clamp(ConfigManager.LevelSceneSetting.npcCloseDoorDelay, 0.5f, 5f);
			npcDoorCloseAt = Time.time + UnityEngine.Random.Range(0.5f, maxInclusive);
		}
		if (Time.time >= npcDoorCloseAt)
		{
			npcDoorCloseAt = 0f;
			door.SetOpenOnServer(open: false);
		}
	}

	public override void OnFixedUpdate(float dt)
	{
	}

	public override void UnitStand()
	{
		npcDoorCloseAt = 0f;
		Unit unit = sitter;
		Transform standPoint = StandPoint;
		base.owner.GetData<RoleData>().NetData.ToiletSitterUID = 0uL;
		Config?.GetDoor()?.ReadOccupant();
		base.UnitStand();
		if (unit != null && unit.isLocal && !(standPoint == null))
		{
			MountingPointDataNet mountingPointNet = unit.GetData<RoleData>().NetData.MountingPointNet;
			if (!mountingPointNet.HaveValue || mountingPointNet.MountingUID == 0L)
			{
				unit.SetPosition(standPoint.position);
			}
		}
	}

	public override void OnResponseSitChair(Unit player)
	{
		bool flag = !isSitted || sitter != player;
		if (flag)
		{
			npcDoorCloseAt = 0f;
		}
		bool num = (player.UnitSubType == EUnitSubType.Student_NPC) & flag;
		base.owner.GetData<RoleData>().NetData.ToiletSitterUID = player.UID;
		Config?.GetDoor()?.ReadOccupant();
		base.OnResponseSitChair(player);
		if (num && MonoSingletonT<NetManager>.Instance.IsHost() && IsClogged && !IsFlushing)
		{
			FlushOnServer();
		}
	}

	public override void OnResponseUnitStand()
	{
		npcDoorCloseAt = 0f;
		base.owner.GetData<RoleData>().NetData.ToiletSitterUID = 0uL;
		Config?.GetDoor()?.ReadOccupant();
		base.OnResponseUnitStand();
	}

	public override void OnDisBindObj(ObjectModel obj)
	{
		Config?.GetDoor()?.OnToiletUnavailable();
		npcDoorCloseAt = 0f;
		ModelConfig?.flushEffect?.ResetEffect();
		StopFlushingSound();
		StopAllFlushTweens(detach: true);
		FlushPoint = null;
		Config = null;
		ModelConfig = null;
		StandPoint = null;
		config = null;
		sitPosTrans = null;
		base.OnDisBindObj(obj);
	}

	public override void OnRecycle()
	{
		ModelConfig?.flushEffect?.ResetEffect();
		StopFlushingSound();
		StopAllFlushTweens();
		FlushPoint = null;
		Config = null;
		ModelConfig = null;
		StandPoint = null;
		config = null;
		sitPosTrans = null;
		sitter = null;
		isSitted = false;
		npcDoorCloseAt = 0f;
		Revision = 0u;
		base.OnRecycle();
		base.owner = null;
	}

	public void ApplyInsertStarted(ToiletState_S2C state)
	{
		ToiletFlushItemNet[] flushItems = FlushItems;
		if (!IsClogged && state.itemUID != 0L && FindFlushItem(flushItems, state.itemUID) < 0)
		{
			ToiletFlushItemNet[] array = new ToiletFlushItemNet[flushItems.Length + 1];
			Array.Copy(flushItems, array, flushItems.Length);
			array[flushItems.Length] = new ToiletFlushItemNet
			{
				itemUID = state.itemUID,
				userUID = state.userUID,
				mountingPoint = state.mountingPoint,
				flushEndTime = state.flushEndTime
			};
			base.owner.GetData<RoleData>().NetData.ToiletFlushItems = array;
			ApplyContainedItems();
			if (flushItems.Length == 0)
			{
				PlayFlushingSound();
			}
			RefreshSelectedInteraction();
		}
	}

	public bool ApplyInsertResult(ToiletState_S2C state)
	{
		if (IsClogged || FindFlushItem(FlushItems, state.itemUID) < 0)
		{
			return false;
		}
		if (state.value)
		{
			SetClogged(clogged: true, flush: false, state.flushPauseTime);
		}
		else
		{
			RemoveContainedItem(state.itemUID);
			RefreshSelectedInteraction();
		}
		return true;
	}

	private void UpdateFlushWater()
	{
		ToiletFlushItemNet[] flushItems = FlushItems;
		waterHadItems = flushItems.Length != 0;
		waterWasClogged = IsClogged;
		ToiletFlushEffect toiletFlushEffect = ModelConfig?.flushEffect;
		if (!(toiletFlushEffect == null))
		{
			int num = FirstFlushIndex(flushItems);
			float itemProgress = ((num >= 0) ? GetFlushProgress(flushItems[num], waterWasClogged ? base.owner.GetData<RoleData>().NetData.ToiletFlushPauseTime : NetworkTime.time) : 0f);
			toiletFlushEffect.SyncItemFlush(waterHadItems && !waterWasClogged, waterWasClogged, itemProgress);
		}
	}

	private static int FindFlushItem(ToiletFlushItemNet[] items, ulong itemUID)
	{
		for (int i = 0; i < items.Length; i++)
		{
			if (items[i].itemUID == itemUID)
			{
				return i;
			}
		}
		return -1;
	}

	private int FirstFlushIndex(ToiletFlushItemNet[] items)
	{
		if (scheduledItems != items)
		{
			scheduledItems = items;
			firstFlushIndex = FindFinishedFlushItem(items, double.PositiveInfinity);
		}
		return firstFlushIndex;
	}

	private static int FindFinishedFlushItem(ToiletFlushItemNet[] items, double now)
	{
		int num = -1;
		for (int i = 0; i < items.Length; i++)
		{
			if (items[i].flushEndTime <= now && (num < 0 || items[i].flushEndTime < items[num].flushEndTime))
			{
				num = i;
			}
		}
		return num;
	}

	private static float GetFlushProgress(ToiletFlushItemNet item, double time)
	{
		return Mathf.Clamp01(1f - (float)(item.flushEndTime - time) / InsertFlushDuration);
	}

	private void UpdateFlushesOnServer()
	{
		while (IsFlushing)
		{
			ToiletFlushItemNet[] flushItems = FlushItems;
			int num = FirstFlushIndex(flushItems);
			if (num >= 0 && !(flushItems[num].flushEndTime > NetworkTime.time))
			{
				ToiletFlushItemNet toiletFlushItemNet = flushItems[num];
				Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(toiletFlushItemNet.itemUID);
				bool flag = unitByUID != null && unitByUID.isActived && UnityEngine.Random.value < Mathf.Clamp01(ConfigManager.LevelSceneSetting.clogProbability);
				ToiletState_S2C toiletState_S2C = new ToiletState_S2C
				{
					unitUID = base.owner.UID,
					userUID = toiletFlushItemNet.userUID,
					itemUID = toiletFlushItemNet.itemUID,
					operation = ToiletOperation.Insert,
					value = flag,
					flush = !flag,
					flushPauseTime = toiletFlushItemNet.flushEndTime
				};
				MonoSingletonT<RoomManager>.Instance.GetUnitMessageHandler().OnToiletState(toiletState_S2C);
				MonoSingletonT<RoomManager>.Instance.BroadcastToAllExceptHost(toiletState_S2C);
				continue;
			}
			break;
		}
	}

	private void ApplyContainedItems()
	{
		if (!base.IsActive)
		{
			return;
		}
		appliedItems = FlushItems;
		flushBindingsDirty = false;
		pendingFlushItems.Clear();
		nextBindingRetry = Time.unscaledTime + 0.2f;
		nextVisualEnd = double.PositiveInfinity;
		bool isClogged = IsClogged;
		double num = (isClogged ? base.owner.GetData<RoleData>().NetData.ToiletFlushPauseTime : NetworkTime.time);
		ToiletFlushItemNet[] array = appliedItems;
		for (int i = 0; i < array.Length; i++)
		{
			ToiletFlushItemNet toiletFlushItemNet = array[i];
			if (!isClogged && toiletFlushItemNet.flushEndTime > num)
			{
				nextVisualEnd = Math.Min(nextVisualEnd, toiletFlushItemNet.flushEndTime);
			}
			if (!ApplyContainedItem(toiletFlushItemNet, isClogged, num))
			{
				pendingFlushItems.Add(toiletFlushItemNet);
			}
		}
	}

	private void RetryPendingItems()
	{
		nextBindingRetry = Time.unscaledTime + 0.2f;
		bool isClogged = IsClogged;
		double poseTime = (isClogged ? base.owner.GetData<RoleData>().NetData.ToiletFlushPauseTime : NetworkTime.time);
		for (int num = pendingFlushItems.Count - 1; num >= 0; num--)
		{
			if (ApplyContainedItem(pendingFlushItems[num], isClogged, poseTime))
			{
				pendingFlushItems.RemoveAt(num);
			}
		}
	}

	private void OnFlushItemChanged(Unit item)
	{
		flushBindingsDirty = true;
		if (flushVisuals.TryGetValue(item.UID, out var value) && value.transform != item.transform)
		{
			StopFlushTween(item.UID);
		}
	}

	private bool ApplyContainedItem(ToiletFlushItemNet entry, bool paused, double poseTime)
	{
		Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(entry.itemUID);
		if (unitByUID == null || !unitByUID.isActived)
		{
			StopFlushTween(entry.itemUID);
			return false;
		}
		RoleData data = unitByUID.GetData<RoleData>();
		data.NetData.IsInteraction = false;
		StudentItemComponent component = unitByUID.GetComponent<StudentItemComponent>();
		if (component != null)
		{
			component.holder = null;
		}
		if (data.NetData.MountingPointNet.MountingUID != base.owner.UID || data.NetData.MountingPointNet.MountingPoint != EUnitPartType.Part5)
		{
			unitByUID.SetMountData(data, entry.mountingPoint);
		}
		if (unitByUID.transform == null || FlushPoint == null)
		{
			StopFlushTween(entry.itemUID);
			return false;
		}
		if (!flushVisuals.TryGetValue(entry.itemUID, out var value))
		{
			value = new FlushVisual
			{
				item = unitByUID
			};
			unitByUID.ModelOrMountChanged += OnFlushItemChanged;
			flushVisuals.Add(entry.itemUID, value);
		}
		if (value.transform != unitByUID.transform || unitByUID.transform.parent != FlushPoint)
		{
			value.tween?.Kill();
			value.tween = null;
			value.transform = unitByUID.transform;
			unitByUID.SetMountingPoint(entry.mountingPoint, sendMsg: false);
		}
		float flushProgress = GetFlushProgress(entry, poseTime);
		if (paused)
		{
			value.tween?.Pause();
			ApplyFlushPose(value.transform, entry.mountingPoint, flushProgress);
		}
		else if (flushProgress >= 1f)
		{
			value.tween?.Kill();
			value.tween = null;
			ApplyFlushPose(value.transform, entry.mountingPoint, 1f);
		}
		else if (value.tween == null || !value.tween.IsActive())
		{
			ApplyFlushPose(value.transform, entry.mountingPoint, flushProgress);
			Transform target = value.transform;
			MountingPointDataNet mount = entry.mountingPoint;
			float duration = (1f - flushProgress) * InsertFlushDuration;
			value.tween = DOVirtual.Float(flushProgress, 1f, duration, (float progress) =>
			{
				ApplyFlushPose(target, mount, progress);
			}).SetEase(Ease.Linear).SetAutoKill(autoKillOnCompletion: false);
		}
		return true;
	}

	private void ApplyFlushPose(Transform target, MountingPointDataNet mount, float progress)
	{
		if (!(target == null) && !(FlushPoint == null))
		{
			progress = Mathf.Clamp01(progress);
			float f = progress * 2f * MathF.PI * 2f;
			float num = 0.12f * (1f - progress);
			Vector3 vector5 = new Vector3(Mathf.Cos(f) * num, -0.06f * progress * progress, Mathf.Sin(f) * num);
			target.position = FlushPoint.TransformPoint(mount.LocalPosition) + FlushPoint.rotation * vector5;
			target.localRotation = Quaternion.Euler(mount.LocalRotation) * Quaternion.Euler(0f, progress * 1080f, 0f);
		}
	}

	private void StopFlushTween(ulong itemUID)
	{
		if (flushVisuals.TryGetValue(itemUID, out var value))
		{
			value.item.ModelOrMountChanged -= OnFlushItemChanged;
			value.tween?.Kill();
			flushVisuals.Remove(itemUID);
		}
	}

	private void StopAllFlushTweens(bool detach = false)
	{
		foreach (KeyValuePair<ulong, FlushVisual> flushVisual in flushVisuals)
		{
			FlushVisual value = flushVisual.Value;
			value.item.ModelOrMountChanged -= OnFlushItemChanged;
			value.tween?.Kill();
			if (detach && value.transform != null && value.transform.parent == FlushPoint)
			{
				Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(flushVisual.Key);
				if (unitByUID != null)
				{
					unitByUID.Parent = null;
				}
				value.transform.SetParent(null, worldPositionStays: true);
			}
		}
		flushVisuals.Clear();
		pendingFlushItems.Clear();
		scheduledItems = (appliedItems = null);
		nextVisualEnd = double.PositiveInfinity;
		flushBindingsDirty = false;
	}

	private void RemoveContainedItem(ulong itemUID)
	{
		ToiletFlushItemNet[] flushItems = FlushItems;
		int num = FindFlushItem(flushItems, itemUID);
		if (num >= 0)
		{
			ToiletFlushItemNet[] array = new ToiletFlushItemNet[flushItems.Length - 1];
			Array.Copy(flushItems, 0, array, 0, num);
			Array.Copy(flushItems, num + 1, array, num, flushItems.Length - num - 1);
			base.owner.GetData<RoleData>().NetData.ToiletFlushItems = array;
			StopFlushTween(itemUID);
			RecycleContainedItem(itemUID);
		}
	}

	private void ClearContainedItems()
	{
		ToiletFlushItemNet[] flushItems = FlushItems;
		RoleData data = base.owner.GetData<RoleData>();
		data.NetData.ToiletFlushItems = Array.Empty<ToiletFlushItemNet>();
		data.NetData.ToiletFlushPauseTime = 0.0;
		StopAllFlushTweens();
		ToiletFlushItemNet[] array = flushItems;
		for (int i = 0; i < array.Length; i++)
		{
			ToiletFlushItemNet toiletFlushItemNet = array[i];
			RecycleContainedItem(toiletFlushItemNet.itemUID);
		}
	}

	private void RecycleContainedItem(ulong itemUID)
	{
		Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(itemUID);
		if (unitByUID == null || !unitByUID.isActived)
		{
			return;
		}
		MountingPointDataNet mountingPointNet = unitByUID.GetData<RoleData>().NetData.MountingPointNet;
		if (mountingPointNet.HaveValue && mountingPointNet.MountingUID == base.owner.UID && mountingPointNet.MountingPoint == EUnitPartType.Part5)
		{
			if (MonoSingletonT<NetManager>.Instance.IsHost())
			{
				unitByUID.SyncBack();
			}
			else
			{
				unitByUID.Back();
			}
		}
	}

	public override void OnPassive()
	{
		Config?.GetDoor()?.OnToiletUnavailable();
		ModelConfig?.flushEffect?.ResetEffect();
		StopFlushingSound();
		ClearContainedItems();
		base.OnPassive();
	}

	public override void OnResetData()
	{
		ModelConfig?.flushEffect?.ResetEffect();
		StopFlushingSound();
		base.OnResetData();
		SetClogged(clogged: false, flush: false);
	}
}
