using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using Mirror;
using UnityEngine;
using cfg;
using libx;

public class HotPotPlateComponent : UnitComponent, IStudentItemComponent, IUnitComponent, IComponent, IRecycle, IDisposable
{
	private const float ThrowSurfaceOffset = 0.03f;

	private const float MaxThrowDuration = 1.2f;

	private const float EmptyThrowAimDistance = 30f;

	private HotPotPlateConfig config;

	private float pendingUntil;

	private uint? pouringVersion;

	private bool restoreBinding;

	private int lifetime;

	private Rigidbody flightBody;

	private bool originalDetectCollisions;

	public HotPotPlateNet State => base.owner.GetData<RoleData>().NetData.HotPotPlate;

	internal bool IsInFlight => State.Flight.ThrowerUID != 0;

	private static double ThrowTime
	{
		get
		{
			if (!NetRuntime.IsServer)
			{
				return NetworkTime.time + NetworkClient.bufferTime;
			}
			return NetworkTime.time;
		}
	}

	public override void OnActive()
	{
		base.OnActive();
		lifetime++;
		MsgCenter.Register<ulong, bool>(2017, OnPlayerRemoved);
	}

	public override void OnPassive()
	{
		RestoreThrowCollisions();
		lifetime++;
		MsgCenter.UnRegister(2017, this);
		base.OnPassive();
	}

	public override void OnBindObj(ObjectModel obj)
	{
		base.OnBindObj(obj);
		config = obj.GetComponent<HotPotPlateConfig>();
		restoreBinding = State.Initialized;
		if (State.Consumed)
		{
			obj.gameObject.SetActive(value: false);
		}
	}

	public bool CanPickUp(Unit user)
	{
		if (user != null && user.isPlayer && user.IsStudent && !user.IsDead && !user.IsStun && !user.IsControllingRemoteDevice && !State.Consumed && State.HolderUID == 0L)
		{
			return !IsInFlight;
		}
		return false;
	}

	internal bool CanThrow(Unit user)
	{
		if (base.IsActive && base.owner.transform != null && user != null && user.isActived && user.isPlayer && user.IsStudent && !user.IsDead && !user.IsStun && !user.BodyActionsBlocked && !user.BedBlocksItems && State.HolderUID == user.UID && !State.Consumed)
		{
			return !IsInFlight;
		}
		return false;
	}

	internal static Vector3 ResolveThrowAim(Camera camera, out Unit target)
	{
		target = null;
		Vector3 result = InkComponent.GetAimRay(camera).GetPoint(30f);
		float num = 0.040000003f;
		IReadOnlyList<HotPotComponent> activePots = HotPotComponent.ActivePots;
		for (int i = 0; i < activePots.Count; i++)
		{
			HotPotComponent hotPotComponent = activePots[i];
			if (hotPotComponent.CanTargetWithThrow)
			{
				Vector3 throwDestination = hotPotComponent.GetThrowDestination(0.03f);
				float aimError = InkComponent.GetAimError(camera, throwDestination);
				if (!(aimError > num) && (aimError != num || target == null || hotPotComponent.UID < target.UID))
				{
					target = hotPotComponent.owner;
					result = throwDestination;
					num = aimError;
				}
			}
		}
		return result;
	}

	private void TryThrow(Unit user, Camera camera)
	{
		if (camera == null || !CanThrow(user) || Time.unscaledTime < pendingUntil)
		{
			return;
		}
		Vector3 vector5 = ResolveThrowAim(camera, out var target);
		if (target == null)
		{
			MonoSingletonT<GameNotifyManager>.Instance.ShowRejected("Unit_HotPot_PlaceInside");
			return;
		}
		if (target.GetComponent<HotPotComponent>().CanUse(user))
		{
			Request(user, HotPotOperation.Place, target.UID);
			return;
		}
		Vector3 launchPosition = InkComponent.GetLaunchPosition(camera, user, base.owner);
		HotPotRequest_C2S request = new HotPotRequest_C2S
		{
			ItemUID = base.owner.UID,
			UserUID = user.UID,
			PotUID = target.UID,
			Version = State.Version,
			Operation = HotPotOperation.Throw,
			Position = launchPosition
		};
		HotPotThrowNet hotPotThrowNet = new HotPotThrowNet
		{
			ThrowerUID = user.UID,
			TargetUID = target.UID,
			Destination = vector5,
			StartRotation = base.owner.Rotation,
			StartedAt = ThrowTime,
			Duration = Mathf.Clamp(Vector3.Distance(launchPosition, vector5) / Mathf.Max(1f, ConfigManager.GameSetting.ThrowMaxSpeed), 0.2f, 1.2f)
		};
		if (NetRuntime.IsServer)
		{
			ProcessRequest(null, request, hotPotThrowNet).Forget();
			return;
		}
		MonoSingletonT<RoomManager>.Instance.SendToServer(new HotPotThrow_C2S
		{
			Request = request,
			Flight = hotPotThrowNet
		});
		HotPotPlateNet state = State;
		SetFlight(request.Position, hotPotThrowNet, ref state);
		state.Version++;
		Apply(new HotPotPlateState_S2C
		{
			ItemUID = base.owner.UID,
			State = state
		});
	}

	public void Request(Unit user, HotPotOperation operation, ulong potUID = 0uL, Vector3 position = default(Vector3))
	{
		if (user == null || Time.unscaledTime < pendingUntil)
		{
			return;
		}
		if (operation == HotPotOperation.PickUp)
		{
			StudentItemUseComponent component = user.GetComponent<StudentItemUseComponent>();
			if (!CanPickUp(user) || component == null)
			{
				return;
			}
			component.TryReturnBook();
			if (component.currentHoldUnit != null)
			{
				if (user.isLocalPlayer && component.currentHoldUnit.UnitSubType != EUnitSubType.Book)
				{
					MonoSingletonT<GameNotifyManager>.Instance.ShowRejected("Tips_PutItemDown");
				}
				return;
			}
		}
		else if (State.Consumed || State.HolderUID != user.UID)
		{
			return;
		}
		pendingUntil = Time.unscaledTime + 2f;
		HotPotRequest_C2S hotPotRequest_C2S = new HotPotRequest_C2S
		{
			ItemUID = base.owner.UID,
			UserUID = user.UID,
			PotUID = potUID,
			Operation = operation,
			Position = position,
			Version = State.Version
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

	private void EnsureState()
	{
		if (!State.Initialized)
		{
			HotPotPlateNet state = State;
			state.Initialized = true;
			state.SourceMount = base.owner.createMountData;
			state.Mount = base.owner.GetData<RoleData>().NetData.MountingPointNet;
			base.owner.GetData<RoleData>().NetData.HotPotPlate = state;
		}
	}

	private bool CanExecute(HotPotRequest_C2S request, out Unit user)
	{
		user = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(request.UserUID);
		if (base.IsActive && base.owner?.transform != null && !State.Consumed && request.Version == State.Version && user != null && user.isActived && user.isPlayer && user.IsStudent)
		{
			if (user.IsDead || user.IsStun || user.IsControllingRemoteDevice)
			{
				return request.Operation == HotPotOperation.Drop;
			}
			return true;
		}
		return false;
	}

	public async UniTask ProcessRequest(NetworkConnectionToClient connection, HotPotRequest_C2S request, HotPotThrowNet launch = default(HotPotThrowNet), bool ignoreCampusTraffic = false)
	{
		int version = lifetime;
		ulong uid = base.owner.UID;
		bool ownsPour = false;
		bool statePublished = false;
		try
		{
			if (!MonoSingletonT<NetManager>.Instance.IsHost() || base.owner.transform == null)
			{
				return;
			}
			EnsureState();
			HotPotPlateNet state = State;
			if (pouringVersion == state.Version)
			{
				return;
			}
			if (IsInFlight)
			{
				if (connection != null || request.Operation != HotPotOperation.LandThrow || request.ItemUID != uid || request.Version != state.Version || request.UserUID != state.Flight.ThrowerUID || request.PotUID != state.Flight.TargetUID)
				{
					return;
				}
				pouringVersion = state.Version;
				ownsPour = true;
				bool poured = false;
				try
				{
					poured = await Pour(request, version);
				}
				catch (Exception exception)
				{
					Debug.LogException(exception);
				}
				if (IsCurrent(version, uid, state.Version))
				{
					ulong sourceDrawerUID = state.Mount.SourceDrawerUID;
					HotPotThrowNet flight = state.Flight;
					state.Flight = default;
					state.Consumed = poured;
					if (!poured)
					{
						state.Mount = new MountingPointDataNet
						{
							HaveValue = true,
							IsInteraction = true,
							isSync = true,
							UseLocalPose = true,
							LocalPosition = flight.Destination,
							LocalRotation = state.Mount.LocalRotation,
							LocalScale = state.Mount.LocalScale,
							LayerName = "Interaction"
						};
					}
					state.Version++;
					Publish(state);
					statePublished = true;
					if (poured)
					{
						CompletePour(uid, request.PotUID, request.UserUID, sourceDrawerUID, wasThrown: true);
					}
				}
			}
			else
			{
				if (!CanExecute(request, out var user))
				{
					return;
				}
				if (request.Operation == HotPotOperation.PickUp)
				{
					if (!CanPickUp(user) || user.GetComponent<StudentItemUseComponent>()?.currentHoldUnit != null || Vector3.Distance(user.Position, base.owner.Position) > ConfigManager.GameSetting.InteractionHotPotPlateDistance)
					{
						return;
					}
					foreach (Unit value in MonoSingletonT<UnitManager>.Instance.unitsDict.Values)
					{
						if (value?.GetComponent<HotPotPlateComponent>()?.State.HolderUID == user.UID || value?.GetComponent<HotPotIngredientComponent>()?.State.HolderUID == user.UID)
						{
							return;
						}
					}
					state.HolderUID = user.UID;
					state.Mount = new MountingPointDataNet
					{
						HaveValue = true,
						IsKinematic = true,
						MountingUID = user.UID,
						MountingPoint = EUnitPartType.HandPosition,
						LayerName = "IngorePhysics",
						resetLocalScale = true
					};
				}
				else
				{
					if (state.HolderUID != user.UID)
					{
						return;
					}
					if (request.Operation == HotPotOperation.Throw)
					{
						HotPotThrowNet flight2 = launch;
						if (!CanThrow(user) || flight2.ThrowerUID != user.UID || flight2.TargetUID != request.PotUID || !SphereSweep.IsFinite(request.Position) || !SphereSweep.IsFinite(flight2.Destination) || !SphereSweep.IsFinite(flight2.StartRotation) || !(flight2.Duration > 0f) || !(flight2.Duration <= 1.2f) || double.IsNaN(flight2.StartedAt) || double.IsInfinity(flight2.StartedAt))
						{
							return;
						}
						double throwTime = ThrowTime;
						flight2.StartedAt = Math.Clamp(flight2.StartedAt, throwTime - (double)flight2.Duration, throwTime);
						SetFlight(request.Position, flight2, ref state);
					}
					else if (request.Operation == HotPotOperation.Place)
					{
						pouringVersion = state.Version;
						ownsPour = true;
						if (!(await Pour(request, version)))
						{
							return;
						}
						state.Consumed = true;
						state.HolderUID = 0uL;
					}
					else if (request.Operation == HotPotOperation.Return && state.SourceMount.HaveValue)
					{
						if (!state.SourceMount.HaveValue || MonoSingletonT<UnitManager>.Instance.GetUnitByUID(state.SourceMount.MountingUID) == null)
						{
							return;
						}
						state.HolderUID = 0uL;
						state.Mount = state.SourceMount;
					}
					else
					{
						if (request.Operation != HotPotOperation.Drop && request.Operation != HotPotOperation.Return)
						{
							return;
						}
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
				}
				state.Version++;
				Publish(state);
				statePublished = true;
				if (state.Consumed)
				{
					CompletePour(uid, request.PotUID, user.UID, 0uL);
				}
			}
		}
		catch (Exception exception2)
		{
			Debug.LogException(exception2);
		}
		finally
		{
			if (version == lifetime && base.owner != null && base.owner.UID == uid && base.IsActive)
			{
				if (ownsPour && pouringVersion == request.Version)
				{
					pouringVersion = null;
				}
				if (!statePublished)
				{
					HotPotPlateState_S2C hotPotPlateState_S2C = new HotPotPlateState_S2C
					{
						ItemUID = uid,
						State = State,
						RejectedThrow = (request.Operation == HotPotOperation.Throw && State.Version == request.Version)
					};
					if (connection != null)
					{
						connection.Send(hotPotPlateState_S2C);
					}
					else
					{
						Apply(hotPotPlateState_S2C);
					}
				}
			}
		}
	}

	private void SetFlight(Vector3 position, HotPotThrowNet flight, ref HotPotPlateNet state)
	{
		ulong sourceDrawerUID = state.Mount.SourceDrawerUID;
		state.Flight = flight;
		state.HolderUID = 0uL;
		state.Mount = new MountingPointDataNet
		{
			HaveValue = true,
			IsKinematic = true,
			UseLocalPose = true,
			SourceDrawerUID = sourceDrawerUID,
			LocalPosition = position,
			LocalRotation = flight.StartRotation,
			LocalScale = base.owner.transform.lossyScale,
			LayerName = "IngorePhysics"
		};
	}

	private bool IsCurrent(int modelLifetime, ulong itemUid, uint stateVersion)
	{
		if (lifetime == modelLifetime && base.owner != null && base.owner.UID == itemUid && base.IsActive)
		{
			return State.Version == stateVersion;
		}
		return false;
	}

	private bool CanPour(HotPotRequest_C2S request, int modelLifetime, HotPotComponent pot)
	{
		if (!IsCurrent(modelLifetime, request.ItemUID, request.Version) || base.owner.transform == null || State.Consumed)
		{
			return false;
		}
		if (request.Operation == HotPotOperation.LandThrow)
		{
			if (request.UserUID == State.Flight.ThrowerUID && request.PotUID == State.Flight.TargetUID)
			{
				return pot?.CanTargetWithThrow ?? false;
			}
			return false;
		}
		if (CanExecute(request, out var user) && State.HolderUID == request.UserUID)
		{
			return pot?.CanUse(user) ?? false;
		}
		return false;
	}

	private void CompletePour(ulong itemUID, ulong potUID, ulong userUID, ulong sourceDrawer = 0uL, bool wasThrown = false)
	{
		Vector3 position = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(potUID)?.Position ?? base.owner.Position;
		MonoSingletonT<AudioManager>.Instance.PlayOneShot(AudioEvents.sfx_foodIntoHotpot_sfx, position, new PlaySoundRequest
		{
			AudioName = AudioEvents.sfx_foodIntoHotpot_sfx,
			PlaySoundType = EPlaySoundType.OneShoot,
			Position = position,
			UserUID = potUID,
			IsTrickVoice = false
		});
		if (wasThrown)
		{
			MonoSingletonT<UnitManager>.Instance.GetUnitByUID(sourceDrawer)?.GetComponent<DrawerComponent>()?.OnItemDetached(itemUID, allowRefill: true, userUID);
		}
		else
		{
			MsgCenter.Broadcast(MsgID.OnItemUseCompleted, itemUID, userUID);
		}
		base.owner.SyncBack();
	}

	private async UniTask<bool> Pour(HotPotRequest_C2S request, int version)
	{
		if (config == null || config.foodCount < 1 || config.foodCount > 3)
		{
			return false;
		}
		int foodID = config.foodID;
		int count = config.foodCount;
		cfg.Unit orDefault = Tables.TbUnit.GetOrDefault(foodID);
		Item item = Tables.TbItem.GetOrDefault(foodID);
		if (orDefault == null || orDefault.SubType != 608 || item == null || item.Durability <= 0f || item.Effect == null || item.Effect.Count < 2)
		{
			return false;
		}
		AssetRequest asset = AssetsMgr.LoadAsync<GameObject>(orDefault.ModelPath);
		List<UnitDataNet> staged = new List<UnitDataNet>();
		bool committed = false;
		try
		{
			if (!asset.isDone)
			{
				await UniTask.WaitUntil(() => asset.isDone);
			}
			HotPotComponent pot = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(request.PotUID)?.GetComponent<HotPotComponent>();
			GameObject gameObject = asset.asset as GameObject;
			if (gameObject == null || gameObject.GetComponent<ObjectModel>() == null || !CanPour(request, version, pot))
			{
				return false;
			}
			HotPotIngredientConfig component = gameObject.GetComponent<HotPotIngredientConfig>();
			float offset = ((component != null) ? component.surfaceOffset : 0.03f);
			float margin = ((component != null) ? component.footprintRadius : 0.06f);
			Vector3 localScale = gameObject.transform.localScale;
			for (int num = 0; num < count; num++)
			{
				UnitDataNet unitDataNet = MonoSingletonT<UnitManager>.Instance.CreateUnitNetData(foodID, pot.PotTransform.position, Vector3.zero, null, 0uL, syncMsg: false);
				HotPotIngredientNet hotPotIngredientNet = new HotPotIngredientNet
				{
					Initialized = true,
					InPot = true,
					PotUID = pot.UID,
					Version = 1u,
					CookingStartedAt = double.PositiveInfinity,
					RemainingDurability = item.Durability,
					WorldScale = localScale,
					MotionTimeOffset = UnityEngine.Random.Range(0f, MathF.PI * 2f),
					PotYaw = UnityEngine.Random.Range(0f, 360f)
				};
				Vector3 lossyScale = pot.PotTransform.lossyScale;
				hotPotIngredientNet.Mount = new MountingPointDataNet
				{
					HaveValue = true,
					IsKinematic = true,
					IsInteraction = true,
					MountingUID = pot.UID,
					MountingPoint = EUnitPartType.None,
					UseLocalPose = true,
					LocalPosition = pot.PotTransform.InverseTransformPoint(pot.GetPosition(hotPotIngredientNet, offset, margin, unitDataNet.UID)),
					LocalRotation = new Vector3(0f, hotPotIngredientNet.PotYaw, 0f),
					LocalScale = new Vector3(localScale.x / lossyScale.x, localScale.y / lossyScale.y, localScale.z / lossyScale.z),
					LayerName = "Interaction"
				};
				unitDataNet.HotPotIngredient = hotPotIngredientNet;
				unitDataNet.MountingPointNet = hotPotIngredientNet.Mount;
				unitDataNet.IgnoreSync = true;
				unitDataNet.Position = pot.GetPosition(hotPotIngredientNet, offset, margin, unitDataNet.UID);
				unitDataNet.Rotation = (pot.PotTransform.rotation * Quaternion.Euler(0f, hotPotIngredientNet.PotYaw, 0f)).eulerAngles;
				staged.Add(unitDataNet);
				Unit unit = MonoSingletonT<UnitManager>.Instance.CreateCommonUnit(unitDataNet, isLocal: true);
				if (unit == null)
				{
					return false;
				}
				unit.ignoreJoinRoomInit = true;
			}
			foreach (UnitDataNet data in staged)
			{
				Unit unit2 = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(data.UID);
				if (unit2 == null)
				{
					return false;
				}
				await unit2.GetComponent<ModelComponent>().LoadModel(data.FromPool);
				if (!CanPour(request, version, pot) || MonoSingletonT<UnitManager>.Instance.GetUnitByUID(data.UID) != unit2 || unit2.model == null)
				{
					return false;
				}
			}
			double time = NetworkTime.time;
			for (int num2 = 0; num2 < staged.Count; num2++)
			{
				UnitDataNet value = staged[num2];
				HotPotIngredientNet hotPotIngredient = value.HotPotIngredient;
				hotPotIngredient.CookingStartedAt = time;
				value.HotPotIngredient = hotPotIngredient;
				staged[num2] = value;
				Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(value.UID);
				unitByUID.GetData<RoleData>().NetData.HotPotIngredient = hotPotIngredient;
				unitByUID.ignoreJoinRoomInit = false;
				unitByUID.GetComponent<HotPotIngredientComponent>().RefreshVisuals();
			}
			foreach (UnitDataNet item2 in staged)
			{
				MonoSingletonT<RoomManager>.Instance.BroadcastToAllExceptHost(new UnitBornMessageResponse_S2C
				{
					unitUID = item2.UID,
					netData = item2
				});
			}
			committed = true;
			return true;
		}
		catch (Exception exception)
		{
			Debug.LogException(exception);
			return false;
		}
		finally
		{
			if (!committed)
			{
				foreach (UnitDataNet item3 in staged)
				{
					MonoSingletonT<UnitManager>.Instance.GetUnitByUID(item3.UID)?.Back();
				}
			}
			AssetsMgr.Unload(asset);
		}
	}

	private void Publish(HotPotPlateNet state)
	{
		bool flag = state.Mount.MountingUID == 0L && state.Flight.ThrowerUID == 0;
		state.Mount.SourceDrawerUID = (flag ? 0 : base.owner.GetData<RoleData>().NetData.MountingPointNet.SourceDrawerUID);
		if (flag)
		{
			state.SourceMount = default;
		}
		HotPotPlateState_S2C hotPotPlateState_S2C = new HotPotPlateState_S2C
		{
			ItemUID = base.owner.UID,
			State = state
		};
		Apply(hotPotPlateState_S2C);
		MonoSingletonT<RoomManager>.Instance.BroadcastToAllExceptHost(hotPotPlateState_S2C);
	}

	public void Apply(HotPotPlateState_S2C response)
	{
		bool flag = response.RejectedThrow && IsInFlight && State.Flight.ThrowerUID == MonoSingletonT<UnitManager>.Instance.localPlayerUID && response.State.Version + 1 == State.Version;
		if (response.State.Version < State.Version && !flag)
		{
			return;
		}
		ulong holderUID = State.HolderUID;
		bool isInFlight = IsInFlight;
		bool flag2 = response.State.Flight.ThrowerUID != 0;
		bool num = !State.Initialized || holderUID != response.State.HolderUID || isInFlight != flag2;
		base.owner.GetData<RoleData>().NetData.HotPotPlate = response.State;
		pendingUntil = 0f;
		Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(holderUID);
		StudentItemUseComponent studentItemUseComponent = unitByUID?.GetComponent<StudentItemUseComponent>();
		if ((holderUID != State.HolderUID || State.Consumed) && studentItemUseComponent?.currentHoldUnit == base.owner)
		{
			studentItemUseComponent.StopUseItem();
			studentItemUseComponent.BlockHeldUseInputs();
			studentItemUseComponent.ClearHandItem(backItem: false);
		}
		if (isInFlight && !flag2)
		{
			RestoreThrowCollisions();
		}
		if (num && !State.Consumed && State.Mount.HaveValue && base.owner.transform != null)
		{
			base.owner.SetMountingPoint(State.Mount, sendMsg: false);
		}
		if (flag2)
		{
			DisableThrowCollisions();
			if (!isInFlight && unitByUID != null && unitByUID.isLocalPlayer)
			{
				unitByUID.GetComponent<AnimationComponent>()?.PlayAnimSync("Throw");
			}
		}
		Unit unitByUID2 = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(State.HolderUID);
		base.owner.GetComponent<StudentItemComponent>().holder = unitByUID2;
		if (!State.Consumed)
		{
			StudentItemUseComponent studentItemUseComponent2 = unitByUID2?.GetComponent<StudentItemUseComponent>();
			if (studentItemUseComponent2 != null && studentItemUseComponent2.currentHoldUnit != base.owner)
			{
				studentItemUseComponent2.ApplyHotPotHeldItem(base.owner);
			}
		}
		if (State.Consumed && base.owner.model != null)
		{
			base.owner.model.gameObject.SetActive(value: false);
		}
	}

	private void OnPlayerRemoved(ulong uid, bool student)
	{
		if (base.owner != null && base.IsActive && MonoSingletonT<NetManager>.Instance.IsHost() && (State.HolderUID == uid || State.Flight.ThrowerUID == uid))
		{
			HotPotPlateNet state = State;
			state.HolderUID = 0uL;
			MountingPointDataNet mount = new MountingPointDataNet
			{
				HaveValue = true,
				IsInteraction = true,
				isSync = true,
				LayerName = "Interaction"
			};
			if (IsInFlight)
			{
				SampleThrowPose(state, out mount.LocalPosition, out mount.LocalRotation);
				mount.UseLocalPose = true;
				mount.LocalScale = state.Mount.LocalScale;
			}
			state.Flight = default;
			state.Mount = mount;
			state.Version++;
			Publish(state);
		}
	}

	public override void OnUpdate(float dt)
	{
		base.OnUpdate(dt);
		if (base.owner.transform == null)
		{
			return;
		}
		if (restoreBinding)
		{
			if (State.Mount.MountingUID != 0L && MonoSingletonT<UnitManager>.Instance.GetUnitByUID(State.Mount.MountingUID)?.transform == null)
			{
				return;
			}
			restoreBinding = false;
			base.owner.createMountData = State.SourceMount;
			base.owner.SetMountingPoint(State.Mount, sendMsg: false);
			Apply(new HotPotPlateState_S2C
			{
				ItemUID = base.owner.UID,
				State = State
			});
		}
		if (IsInFlight)
		{
			UpdateThrow();
		}
	}

	private void DisableThrowCollisions()
	{
		if (!(flightBody != null) && !(base.owner.model == null))
		{
			flightBody = base.owner.model.GetComponent<Rigidbody>();
			if (!(flightBody == null))
			{
				originalDetectCollisions = flightBody.detectCollisions;
				flightBody.detectCollisions = false;
			}
		}
	}

	private void RestoreThrowCollisions()
	{
		if (flightBody != null)
		{
			flightBody.detectCollisions = originalDetectCollisions;
		}
		flightBody = null;
	}

	private static float SampleThrowPose(HotPotPlateNet state, out Vector3 position, out Vector3 rotation)
	{
		HotPotThrowNet flight = state.Flight;
		float num = Mathf.Clamp01((float)((ThrowTime - flight.StartedAt) / (double)flight.Duration));
		position = InkComponent.SampleCurve(state.Mount.LocalPosition, flight.Destination, num);
		rotation = (Quaternion.Euler(state.Mount.LocalRotation) * Quaternion.AngleAxis(360f * num, Vector3.right)).eulerAngles;
		return num;
	}

	private void UpdateThrow()
	{
		DisableThrowCollisions();
		HotPotPlateNet state = State;
		float num = SampleThrowPose(state, out var position, out var rotation);
		base.owner.SetPosition(position);
		base.owner.SetRotation(rotation);
		if (num >= 1f && NetRuntime.IsServer && pouringVersion != state.Version)
		{
			ProcessRequest(null, new HotPotRequest_C2S
			{
				Operation = HotPotOperation.LandThrow,
				ItemUID = base.owner.UID,
				Version = state.Version,
				UserUID = state.Flight.ThrowerUID,
				PotUID = state.Flight.TargetUID
			}).Forget();
		}
	}

	public void OnItemUseSuccess(Unit user, EStudentItemUseType useType)
	{
		if (useType == EStudentItemUseType.Type1 && user.isLocalPlayer)
		{
			TryThrow(user, MonoSingletonT<SceneManager>.Instance.MainCamera);
		}
	}

	public void OnItemUsing(Unit user, EStudentItemUseType useType)
	{
	}

	public void OnItemStartUse(Unit user, EStudentItemUseType useType)
	{
	}

	public void OnItemStopUse(Unit user, EStudentItemUseType useType)
	{
	}

	public void OnItemBeHeld(Unit user)
	{
		user?.GetComponent<AnimationComponent>()?.PlayHoldItemAnim(base.owner, holding: true);
	}

	public void OnStopHeld(Unit user)
	{
		user?.GetComponent<AnimationComponent>()?.PlayHoldItemAnim(base.owner, holding: false);
	}

	public override void OnDisBindObj(ObjectModel obj)
	{
		RestoreThrowCollisions();
		config = null;
		restoreBinding = false;
		base.OnDisBindObj(obj);
	}

	public override void OnRecycle()
	{
		RestoreThrowCollisions();
		lifetime++;
		MsgCenter.UnRegister(2017, this);
		config = null;
		pendingUntil = 0f;
		pouringVersion = null;
		restoreBinding = false;
		base.owner = null;
		base.OnRecycle();
	}

	public override void OnResetData()
	{
		RestoreThrowCollisions();
		base.OnResetData();
	}
}
