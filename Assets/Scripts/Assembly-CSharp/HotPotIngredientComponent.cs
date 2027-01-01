using System;
using System.Collections.Generic;
using FMOD;
using FMOD.Studio;
using Mirror;
using UnityEngine;
using cfg;

public class HotPotIngredientComponent : UnitComponent, IStudentItemComponent, IUnitComponent, IComponent, IRecycle, IDisposable
{
	private Transform rawModel;

	private Transform cookedModel;

	private HotPotIngredientConfig config;

	private float pendingUntil;

	private uint nextBiteVersion;

	private bool restoreBinding;

	private EventInstance? eatingAudio;

	private Unit eatingUser;

	private float nextEatingAudioRetryAt;

	private ulong eatingFxUID;

	private HotPotComponent registeredPot;

	private TbItem durationTable;

	private float cookDuration = float.PositiveInfinity;

	internal float LocalRemainingBites => State.RemainingDurability - (float)((nextBiteVersion > State.Version) ? (nextBiteVersion - State.Version) : 0u);

	public HotPotIngredientNet State => base.owner.GetData<RoleData>().NetData.HotPotIngredient;

	public bool IsCooked => State.Cooked;

	private HotPotComponent Pot => ResolvePot(State.PotUID);

	private float Offset
	{
		get
		{
			if (!(config != null))
			{
				return 0.03f;
			}
			return config.surfaceOffset;
		}
	}

	private float Margin
	{
		get
		{
			if (!(config != null))
			{
				return 0.06f;
			}
			return config.footprintRadius;
		}
	}

	public override void OnActive()
	{
		base.OnActive();
		StopEatingAudio();
		StopEatingFx();
		MsgCenter.Register<ulong, bool>(2017, OnPlayerRemoved);
		UpdatePotMembership(State);
	}

	public override void OnPassive()
	{
		RemoveFromPot();
		StopEatingAudio();
		StopEatingFx();
		MsgCenter.UnRegister(2017, this);
		base.OnPassive();
	}

	private void OnPlayerRemoved(ulong uid, bool student)
	{
		if (base.owner != null && base.IsActive && State.HolderUID == uid && MonoSingletonT<NetManager>.Instance.IsHost())
		{
			HotPotIngredientNet state = State;
			state.HolderUID = 0uL;
			state.Mount = new MountingPointDataNet
			{
				HaveValue = true,
				IsInteraction = true,
				isSync = true,
				LayerName = "Interaction"
			};
			state.Version++;
			Publish(state, 0uL, cookedEvent: false);
		}
	}

	private HotPotComponent ResolvePot(ulong uid)
	{
		Unit unit = registeredPot?.owner;
		if (unit != null && unit.isActived && unit.UID == uid)
		{
			return registeredPot;
		}
		return MonoSingletonT<UnitManager>.Instance.GetUnitByUID(uid)?.GetComponent<HotPotComponent>();
	}

	private void ReadCookDuration()
	{
		durationTable = Tables.TbItem;
		List<float> list = durationTable?.GetOrDefault(base.owner.ID)?.Effect;
		cookDuration = ((list != null && list.Count > 0) ? Mathf.Max(0f, list[0]) : float.PositiveInfinity);
	}

	public override void OnBindObj(ObjectModel obj)
	{
		base.OnBindObj(obj);
		ReadCookDuration();
		config = obj.GetComponent<HotPotIngredientConfig>();
		rawModel = obj.GetPart(EUnitPartType.Part1);
		cookedModel = obj.GetPart(EUnitPartType.Part2);
		restoreBinding = State.Initialized;
		UpdatePotMembership(State);
		RefreshVisuals();
	}

	private void UpdatePotMembership(HotPotIngredientNet state)
	{
		HotPotComponent hotPotComponent = ((base.IsActive && state.InPot && !state.Consumed) ? ResolvePot(state.PotUID) : null);
		if (registeredPot != hotPotComponent)
		{
			RemoveFromPot();
			registeredPot = hotPotComponent;
		}
		hotPotComponent?.SetIngredient(base.owner.UID, this, state.Cooked);
	}

	private void RemoveFromPot()
	{
		HotPotComponent hotPotComponent = registeredPot;
		registeredPot = null;
		hotPotComponent?.RemoveIngredient(base.owner.UID);
	}

	internal void OnPotRecycled(HotPotComponent pot)
	{
		if (registeredPot == pot)
		{
			registeredPot = null;
		}
	}

	private void EnsureState()
	{
		if (!State.Initialized)
		{
			HotPotIngredientNet state = State;
			state.Initialized = true;
			state.SourceMount = base.owner.createMountData;
			state.SourceDrawerUID = state.SourceMount.MountingUID;
			state.Mount = base.owner.GetData<RoleData>().NetData.MountingPointNet;
			state.RemainingDurability = base.owner.GetData<ItemData>().CurrentDurability;
			state.WorldScale = base.owner.transform.lossyScale;
			base.owner.GetData<RoleData>().NetData.HotPotIngredient = state;
		}
	}

	public bool CanPickUp(Unit user)
	{
		if (user == null || !user.isPlayer || !user.IsStudent || user.IsDead || user.IsStun || user.IsControllingRemoteDevice || State.Consumed || State.HolderUID != 0L)
		{
			return false;
		}
		if (!State.InPot)
		{
			return true;
		}
		if (IsCooked && Pot != null)
		{
			return Pot.CanUse(user);
		}
		return false;
	}

	public void Request(Unit user, HotPotOperation operation, ulong potUID = 0uL, Vector3 position = default(Vector3))
	{
		if (user == null || Time.unscaledTime < pendingUntil)
		{
			return;
		}
		uint num = Math.Max(State.Version, nextBiteVersion);
		if (operation == HotPotOperation.Eat)
		{
			if (State.HolderUID != user.UID || LocalRemainingBites <= 0f)
			{
				return;
			}
			nextBiteVersion = num + 1;
			if (LocalRemainingBites <= 0f)
			{
				user.GetComponent<StudentItemUseComponent>()?.StopUseItem();
			}
		}
		else
		{
			pendingUntil = Time.unscaledTime + 2f;
		}
		HotPotRequest_C2S hotPotRequest_C2S = new HotPotRequest_C2S
		{
			ItemUID = base.owner.UID,
			UserUID = user.UID,
			PotUID = potUID,
			Operation = operation,
			Position = position,
			Version = num
		};
		if (MonoSingletonT<NetManager>.Instance.IsHost())
		{
			MonoSingletonT<RoomManager>.Instance.GetUnitMessageHandler().OnHotPotRequest(null, hotPotRequest_C2S);
		}
		else
		{
			MonoSingletonT<RoomManager>.Instance.SendToServer(hotPotRequest_C2S);
		}
	}

	public void TryPlaceInHotPot(Unit user)
	{
		if (State.PotUID != 0L)
		{
			ShowTip("Tips_RawIngredientCannotUse");
			return;
		}
		Unit unit = user?.GetComponent<TargetComponent>()?.curSelectTarget;
		HotPotComponent hotPotComponent = ((unit != null && unit.isActived && !unit.IsDead) ? unit.GetComponent<HotPotComponent>() : null);
		if (hotPotComponent == null || !hotPotComponent.TryGetPlacement(user, out var position))
		{
			ShowTip("Tips_RawIngredientCannotUse");
		}
		else
		{
			Request(user, HotPotOperation.Place, hotPotComponent.UID, position);
		}
	}

	private static void ShowTip(string key)
	{
		MonoSingletonT<GameNotifyManager>.Instance.ShowRejected(key);
	}

	public bool Execute(HotPotRequest_C2S request, bool ignoreCampusTraffic = false)
	{
		if (!MonoSingletonT<NetManager>.Instance.IsHost() || base.owner.transform == null)
		{
			return false;
		}
		EnsureState();
		Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(request.UserUID);
		HotPotIngredientNet state = State;
		if (unitByUID == null || !unitByUID.isActived || !unitByUID.isPlayer || !unitByUID.IsStudent || ((unitByUID.IsDead || unitByUID.IsStun || unitByUID.IsControllingRemoteDevice) && request.Operation != HotPotOperation.Drop) || state.Consumed || request.Version != state.Version)
		{
			return false;
		}
		StudentItemUseComponent component = unitByUID.GetComponent<StudentItemUseComponent>();
		if (request.Operation == HotPotOperation.PickUp)
		{
			foreach (Unit value in MonoSingletonT<UnitManager>.Instance.unitsDict.Values)
			{
				if (value?.GetComponent<HotPotIngredientComponent>()?.State.HolderUID == unitByUID.UID)
				{
					return false;
				}
				if (value?.GetComponent<HotPotPlateComponent>()?.State.HolderUID == unitByUID.UID)
				{
					return false;
				}
			}
			if (!CanPickUp(unitByUID) || component?.currentHoldUnit != null || Vector3.Distance(unitByUID.Position, base.owner.Position) > ConfigManager.GameSetting.InteractionHotPotIngredientPickupDistance)
			{
				return false;
			}
			if (state.InPot && !state.Cooked)
			{
				state.CookedSeconds += (float)(NetworkTime.time - state.CookingStartedAt);
			}
			state.InPot = false;
			state.HolderUID = unitByUID.UID;
			state.Mount = new MountingPointDataNet
			{
				HaveValue = true,
				IsKinematic = true,
				IsInteraction = false,
				MountingUID = unitByUID.UID,
				MountingPoint = EUnitPartType.HandPosition,
				LayerName = "IngorePhysics",
				resetLocalScale = true
			};
		}
		else
		{
			if (state.HolderUID != unitByUID.UID)
			{
				return false;
			}
			if (request.Operation == HotPotOperation.Eat)
			{
				if (!state.Cooked || state.RemainingDurability <= 0f)
				{
					return false;
				}
				state.RemainingDurability = Mathf.Max(0f, state.RemainingDurability - 1f);
				state.Consumed = state.RemainingDurability <= 0f;
			}
			else if (request.Operation == HotPotOperation.Drop || (request.Operation == HotPotOperation.Return && state.PotUID == 0L && state.SourceDrawerUID == 0L))
			{
				state.HolderUID = 0uL;
				state.Mount = new MountingPointDataNet
				{
					HaveValue = true,
					IsInteraction = true,
					isSync = true,
					IgnoreCampusTraffic = ignoreCampusTraffic,
					LayerName = "Interaction"
				};
			}
			else if (request.Operation == HotPotOperation.Return && state.PotUID == 0L)
			{
				if (!state.SourceMount.HaveValue || MonoSingletonT<UnitManager>.Instance.GetUnitByUID(state.SourceDrawerUID) == null)
				{
					return false;
				}
				state.HolderUID = 0uL;
				state.Mount = state.SourceMount;
			}
			else
			{
				HotPotComponent hotPotComponent = MonoSingletonT<UnitManager>.Instance.GetUnitByUID((request.Operation == HotPotOperation.Return) ? state.PotUID : request.PotUID)?.GetComponent<HotPotComponent>();
				if (hotPotComponent == null || !hotPotComponent.CanUse(unitByUID))
				{
					return false;
				}
				if (request.Operation == HotPotOperation.Place)
				{
					if (state.Cooked || state.PotUID != 0L || !hotPotComponent.Contains(request.Position, Margin))
					{
						return false;
					}
					state.PotPosition = hotPotComponent.PotTransform.InverseTransformPoint(request.Position);
					state.PotPosition.y = 0f;
					state.MotionTimeOffset = UnityEngine.Random.Range(0f, MathF.PI * 2f);
					state.PotYaw = UnityEngine.Random.Range(0f, 360f);
				}
				else if (request.Operation != HotPotOperation.Return)
				{
					return false;
				}
				state.PotUID = hotPotComponent.UID;
				state.HolderUID = 0uL;
				state.InPot = true;
				state.CookingStartedAt = NetworkTime.time;
				state.Mount = new MountingPointDataNet
				{
					HaveValue = true,
					IsKinematic = true,
					IsTrigger = false,
					IsInteraction = true,
					MountingUID = hotPotComponent.UID,
					MountingPoint = EUnitPartType.None,
					UseLocalPose = true,
					LocalPosition = hotPotComponent.PotTransform.InverseTransformPoint(hotPotComponent.GetPosition(state, Offset, Margin, base.owner.UID)),
					LocalRotation = new Vector3(0f, state.PotYaw, 0f),
					LocalScale = GetPotScale(hotPotComponent, state.WorldScale),
					LayerName = "Interaction"
				};
			}
		}
		state.Version++;
		Publish(state, unitByUID.UID, cookedEvent: false);
		if (state.Consumed)
		{
			Item orDefault = Tables.TbItem.GetOrDefault(base.owner.ID);
			if (orDefault != null && orDefault.Effect != null && orDefault.Effect.Count > 1)
			{
				MonoSingletonT<ClassroomManager>.Instance.AddTrickCount(unitByUID.UID, orDefault.Effect[1]);
			}
			if (state.SourceDrawerUID != 0L)
			{
				MsgCenter.Broadcast(MsgID.OnItemUseCompleted, base.owner.UID, unitByUID.UID);
			}
			base.owner.SyncBack();
		}
		return true;
	}

	private static Vector3 GetPotScale(HotPotComponent pot, Vector3 worldScale)
	{
		Vector3 lossyScale = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(pot.UID).transform.lossyScale;
		return new Vector3(worldScale.x / lossyScale.x, worldScale.y / lossyScale.y, worldScale.z / lossyScale.z);
	}

	private void Publish(HotPotIngredientNet state, ulong userUID, bool cookedEvent)
	{
		state.Mount.SourceDrawerUID = ((state.Mount.MountingUID == 0L) ? 0 : base.owner.GetData<RoleData>().NetData.MountingPointNet.SourceDrawerUID);
		if (state.Mount.MountingUID == 0L)
		{
			state.SourceDrawerUID = 0uL;
			state.SourceMount = default;
		}
		HotPotState_S2C hotPotState_S2C = new HotPotState_S2C
		{
			ItemUID = base.owner.UID,
			State = state,
			RequestUserUID = userUID,
			CookedEvent = cookedEvent
		};
		Apply(hotPotState_S2C);
		MonoSingletonT<RoomManager>.Instance.BroadcastToAllExceptHost(hotPotState_S2C);
	}

	public void Apply(HotPotState_S2C response)
	{
		if (response.State.Version < State.Version)
		{
			return;
		}
		bool num = response.CookedEvent && !State.Cooked && response.State.Cooked;
		bool flag = !State.Consumed && response.State.Consumed;
		ulong holderUID = State.HolderUID;
		if (holderUID != response.State.HolderUID || response.Rejected)
		{
			nextBiteVersion = response.State.Version;
		}
		bool num2 = !State.Initialized || State.HolderUID != response.State.HolderUID || State.InPot != response.State.InPot;
		base.owner.GetData<RoleData>().NetData.HotPotIngredient = response.State;
		UpdatePotMembership(response.State);
		pendingUntil = 0f;
		base.owner.GetData<ItemData>().CurrentDurability = response.State.RemainingDurability;
		Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(holderUID);
		if (holderUID != response.State.HolderUID || response.State.Consumed)
		{
			StudentItemUseComponent studentItemUseComponent = unitByUID?.GetComponent<StudentItemUseComponent>();
			if (studentItemUseComponent?.currentHoldUnit == base.owner)
			{
				studentItemUseComponent.StopUseItem();
				studentItemUseComponent.BlockHeldUseInputs();
				studentItemUseComponent.ClearHandItem(backItem: false);
			}
		}
		if (num2 && response.State.Mount.HaveValue)
		{
			base.owner.SetMountingPoint(response.State.Mount, sendMsg: false);
		}
		Unit unitByUID2 = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(response.State.HolderUID);
		base.owner.GetComponent<StudentItemComponent>().holder = unitByUID2;
		if (!response.State.Consumed && unitByUID2 != null && unitByUID2.GetComponent<StudentItemUseComponent>()?.currentHoldUnit != base.owner)
		{
			unitByUID2.GetComponent<StudentItemUseComponent>()?.ApplyHotPotHeldItem(base.owner);
		}
		if (base.owner.transform != null && response.State.InPot && Pot?.PotTransform != null && Pot.Config != null)
		{
			base.owner.transform.position = Pot.GetPosition(State, Offset, Margin, base.owner.UID);
		}
		RefreshVisuals();
		if (num)
		{
			Pot?.PlayCooked(base.owner.Position);
		}
		if (flag && unitByUID != null && unitByUID.isLocalPlayer)
		{
			PlayFinishedEatingAudio(unitByUID);
		}
	}

	public override void OnUpdate(float dt)
	{
		base.OnUpdate(dt);
		if (eatingUser != null || eatingAudio.HasValue || eatingFxUID != 0L)
		{
			StudentItemUseComponent studentItemUseComponent = eatingUser?.GetComponent<StudentItemUseComponent>();
			if (eatingUser == null || !eatingUser.isActived || !eatingUser.isLocalPlayer || eatingUser.IsDead || eatingUser.IsStun || studentItemUseComponent == null || !studentItemUseComponent._isHoldingUse || studentItemUseComponent.currentHoldUnit != base.owner || State.Consumed)
			{
				StopEatingAudio();
				StopEatingFx();
			}
			else
			{
				RefreshEatingAudio();
			}
		}
		if (restoreBinding && base.owner?.transform != null)
		{
			if (State.Mount.MountingUID != 0L && MonoSingletonT<UnitManager>.Instance.GetUnitByUID(State.Mount.MountingUID)?.transform == null)
			{
				return;
			}
			restoreBinding = false;
			base.owner.createMountData = State.SourceMount;
			base.owner.SetMountingPoint(State.Mount, sendMsg: false);
			Apply(new HotPotState_S2C
			{
				ItemUID = base.owner.UID,
				State = State
			});
		}
		Transform transform = base.owner?.transform;
		if (transform == null)
		{
			return;
		}
		HotPotIngredientNet state = State;
		if (!state.InPot || state.Consumed)
		{
			return;
		}
		HotPotComponent hotPotComponent = ResolvePot(state.PotUID);
		if (hotPotComponent?.PotTransform == null || hotPotComponent.Config == null)
		{
			return;
		}
		if (registeredPot != hotPotComponent)
		{
			RemoveFromPot();
			registeredPot = hotPotComponent;
			hotPotComponent.SetIngredient(base.owner.UID, this, state.Cooked);
		}
		transform.position = hotPotComponent.GetFloatingPosition(in state, Offset, Margin, base.owner.UID);
		if (!state.Cooked && MonoSingletonT<NetManager>.Instance.IsHost())
		{
			if (durationTable != Tables.TbItem)
			{
				ReadCookDuration();
			}
			if ((double)state.CookedSeconds + NetworkTime.time - state.CookingStartedAt >= (double)cookDuration)
			{
				state.Cooked = true;
				state.CookedSeconds = cookDuration;
				state.Version++;
				Publish(state, 0uL, cookedEvent: true);
			}
		}
	}

	internal void RefreshVisuals()
	{
		HotPotIngredientNet state = State;
		int num;
		if (!state.Consumed && !double.IsPositiveInfinity(state.CookingStartedAt))
		{
			if (state.InPot && !state.Cooked)
			{
				HotPotComponent pot = Pot;
				num = ((pot == null || pot.Config?.hideWhileCooking != true) ? 1 : 0);
			}
			else
			{
				num = 1;
			}
		}
		else
		{
			num = 0;
		}
		bool flag = (byte)num != 0;
		if (rawModel != null)
		{
			rawModel.gameObject.SetActive(flag && !state.Cooked);
		}
		if (cookedModel != null)
		{
			cookedModel.gameObject.SetActive(flag && state.Cooked);
		}
		(SingletonT<UIManager>.Instance.GetOpenUI(EUIWindowType.Interection) as UIInterectionView)?.RefreshInterect(base.owner);
	}

	public void OnItemUseSuccess(Unit user, EStudentItemUseType useType)
	{
		if (IsCooked && useType == EStudentItemUseType.Type1)
		{
			Request(user, HotPotOperation.Eat, 0uL);
		}
	}

	public void OnItemUsing(Unit user, EStudentItemUseType useType)
	{
	}

	public void OnItemStartUse(Unit user, EStudentItemUseType useType)
	{
		if (!IsCooked || useType != EStudentItemUseType.Type1)
		{
			return;
		}
		StartEatingAudio(user);
		user?.GetComponent<AnimationComponent>()?.PlayAnimSync("Eating", ESyncAnimType.Bool, "true");
		if (user == null || !user.isLocalPlayer || !user.IsStudent)
		{
			return;
		}
		StopEatingFx();
		Transform partRoot = user.GetPartRoot(EUnitPartType.StudentEatEffect);
		EffectComponent component = user.GetComponent<EffectComponent>();
		if (!(partRoot == null) && component != null)
		{
			eatingFxUID = user.UID;
			if (NetRuntime.HasSession)
			{
				SingletonT<FxManager>.Instance.SpawnFxInComponentSync(100007, user.UID, 1f, Vector3.zero, EUnitPartType.StudentEatEffect);
			}
			else
			{
				component.AddEffect(100007, 1f, Vector3.zero, partRoot);
			}
		}
	}

	public void OnItemStopUse(Unit user, EStudentItemUseType useType)
	{
		StopEatingAudio();
		StopEatingFx();
		user?.GetComponent<AnimationComponent>()?.PlayAnimSync("Eating", ESyncAnimType.Bool, "false");
	}

	public void OnItemBeHeld(Unit user)
	{
		user?.GetComponent<AnimationComponent>()?.PlayHoldItemAnim(base.owner, holding: true);
	}

	public void OnStopHeld(Unit user)
	{
		OnItemStopUse(user, EStudentItemUseType.Type1);
		user?.GetComponent<AnimationComponent>()?.PlayHoldItemAnim(base.owner, holding: false);
	}

	public override void OnDisBindObj(ObjectModel obj)
	{
		StopEatingAudio();
		StopEatingFx();
		rawModel = (cookedModel = null);
		config = null;
		base.OnDisBindObj(obj);
	}

	public override void OnRecycle()
	{
		RemoveFromPot();
		durationTable = null;
		cookDuration = float.PositiveInfinity;
		StopEatingAudio();
		StopEatingFx();
		MsgCenter.UnRegister(2017, this);
		restoreBinding = false;
		rawModel = (cookedModel = null);
		config = null;
		pendingUntil = 0f;
		nextBiteVersion = 0u;
		base.owner = null;
		base.OnRecycle();
	}

	private void StartEatingAudio(Unit user)
	{
		StopEatingAudio();
		if (user != null && user.isLocalPlayer && user.isPlayer && user.IsStudent)
		{
			eatingUser = user;
			RefreshEatingAudio();
		}
	}

	private void RefreshEatingAudio()
	{
		if (eatingAudio.HasValue && eatingAudio.Value.isValid())
		{
			if (eatingAudio.Value.getPlaybackState(out var state) == RESULT.OK && state == PLAYBACK_STATE.STOPPED)
			{
				eatingAudio.Value.start();
			}
		}
		else if (!(Time.unscaledTime < nextEatingAudioRetryAt))
		{
			nextEatingAudioRetryAt = Time.unscaledTime + 0.5f;
			eatingAudio = MonoSingletonT<AudioManager>.Instance.Play(AudioEvents.sfx_StudentEating_sfx);
		}
	}

	private void StopEatingAudio()
	{
		if (eatingAudio.HasValue && eatingAudio.Value.isValid())
		{
			eatingAudio.Value.stop(STOP_MODE.IMMEDIATE);
			eatingAudio.Value.release();
		}
		eatingAudio = null;
		eatingUser = null;
		nextEatingAudioRetryAt = 0f;
	}

	private void PlayFinishedEatingAudio(Unit user)
	{
		StopEatingAudio();
		StopEatingFx();
		PlaySoundRequest request = new PlaySoundRequest
		{
			AudioName = AudioEvents.sfx_StudentEat_sfx,
			PlaySoundType = EPlaySoundType.OneShoot,
			Position = user.Position,
			UserUID = user.UID,
			IsTrickVoice = true
		};
		MonoSingletonT<AudioManager>.Instance.PlayOneShot(AudioEvents.sfx_StudentEat_sfx, user.Position, request, (EventInstance instance) =>
		{
			instance.setVolume(0f);
		});
	}

	public override void OnResetData()
	{
		StopEatingAudio();
		StopEatingFx();
		base.OnResetData();
	}

	private void StopEatingFx()
	{
		if (eatingFxUID != 0L)
		{
			ulong num = eatingFxUID;
			eatingFxUID = 0uL;
			if (NetRuntime.HasSession)
			{
				SingletonT<FxManager>.Instance.RemoveFxInComponentSync(100007, num);
			}
			else
			{
				MonoSingletonT<UnitManager>.Instance.GetUnitByUID(num)?.GetComponent<EffectComponent>()?.RemoveEffect(100007);
			}
		}
	}
}
