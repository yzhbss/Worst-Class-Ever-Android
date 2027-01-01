using System;
using UnityEngine;
using cfg;

public class ThrowablePeelFoodComponent : FoodComponent, IHandItemUseSettings, IUnitComponent, IComponent, IRecycle, IDisposable, IItemDurabilityDepletedHandler
{
	internal const int WatermelonID = 6044;

	private Transform thrownPart;

	private float settledTime;

	private Vector3 previousSettlePosition;

	private bool consumed;

	private uint armVersion;

	private uint reportedArmVersion;

	private Vector3 armPosition;

	protected UnitDataNet Data => base.owner.GetData<RoleData>().NetData;

	public bool IsPeel => Data.BananaPeeled;

	internal bool RequiresEatingView => !IsPeel;

	internal virtual string UseHint
	{
		get
		{
			if (!IsPeel)
			{
				return "item_OperationCmds2";
			}
			return "UI_GuideKey_HotPotThrow";
		}
	}

	public PeelFoodState State
	{
		get
		{
			if (!Data.BananaThrown)
			{
				if (!IsPeel)
				{
					if (!base.IsOpened)
					{
						return PeelFoodState.Unopened;
					}
					return PeelFoodState.Opened;
				}
				return PeelFoodState.HeldPeel;
			}
			return PeelFoodState.ThrownPeel;
		}
	}

	private bool IsArmed => (armVersion & 1) != 0;

	private bool IsMounted
	{
		get
		{
			if (Data.MountingPointNet.HaveValue)
			{
				return Data.MountingPointNet.MountingUID != 0;
			}
			return false;
		}
	}

	internal static bool HasThrowablePeel(int id)
	{
		if (id != 6020)
		{
			return id == 6044;
		}
		return true;
	}

	public override void OnActive()
	{
		base.OnActive();
		settledTime = 0f;
		consumed = false;
		armVersion = (reportedArmVersion = 0u);
		armPosition = Vector3.zero;
	}

	public override void OnBindObj(ObjectModel obj)
	{
		thrownPart = obj.GetPart(EUnitPartType.Part4);
		base.OnBindObj(obj);
	}

	public override void OnDisBindObj(ObjectModel obj)
	{
		thrownPart = null;
		base.OnDisBindObj(obj);
	}

	protected override void RefreshPackageVisuals()
	{
		PeelFoodState state = State;
		bool flag = state == PeelFoodState.ThrownPeel;
		bool flag2 = state == PeelFoodState.Opened;
		if (unopenedPart != null)
		{
			unopenedPart.gameObject.SetActive(state == PeelFoodState.Unopened || (flag2 && openedPart == null));
		}
		if (openedPart != null)
		{
			openedPart.gameObject.SetActive(flag2);
		}
		if (residuePart != null)
		{
			residuePart.gameObject.SetActive(state == PeelFoodState.HeldPeel || (flag && thrownPart == null));
		}
		if (thrownPart != null)
		{
			thrownPart.gameObject.SetActive(flag);
		}
	}

	public float GetUseDuration(EStudentItemUseType useType)
	{
		if (IsPeel)
		{
			return 0f;
		}
		Item orDefault = Tables.TbItem.GetOrDefault(base.owner.ID);
		if (orDefault == null || !(orDefault.UseType1Duration > 0f))
		{
			return 1.6f;
		}
		return orDefault.UseType1Duration;
	}

	public override void OnItemStartUse(Unit user, EStudentItemUseType useType)
	{
		if (!IsPeel)
		{
			base.OnItemStartUse(user, useType);
		}
	}

	public override void OnItemUseSuccess(Unit user, EStudentItemUseType useType)
	{
		if (!IsPeel)
		{
			base.OnItemUseSuccess(user, useType);
			return;
		}
		Camera mainCamera = MonoSingletonT<SceneManager>.Instance.MainCamera;
		StudentItemUseComponent studentItemUseComponent = user?.GetComponent<StudentItemUseComponent>();
		if (!(mainCamera == null) && studentItemUseComponent != null && studentItemUseComponent.currentHoldUnit == base.owner && State != PeelFoodState.ThrownPeel)
		{
			studentItemUseComponent.DropItemTowards(base.owner, mainCamera.transform.forward * ConfigManager.GameSetting.ThrowForwardImpulse + Vector3.up * ConfigManager.GameSetting.ThrowUpwardImpulse);
			user.GetComponent<AnimationComponent>()?.PlayAnimSync("Throw");
		}
	}

	public bool OnDurabilityDepleted(Unit user)
	{
		if (user == null)
		{
			return false;
		}
		ApplyPeel();
		StudentItemUseComponent component = user.GetComponent<StudentItemUseComponent>();
		component?.StopUseItem();
		component?.BlockHeldUseInputs();
		BananaPeel_C2S bananaPeel_C2S = new BananaPeel_C2S
		{
			itemUID = base.owner.UID,
			userUID = user.UID
		};
		if (MonoSingletonT<NetManager>.Instance.IsHost())
		{
			MonoSingletonT<RoomManager>.Instance.GetUnitMessageHandler().OnBananaPeel(null, bananaPeel_C2S);
		}
		else
		{
			MonoSingletonT<RoomManager>.Instance.SendToServer(bananaPeel_C2S);
		}
		return true;
	}

	public void ApplyPeel()
	{
		bool num = !IsPeel;
		UnitDataNet netData = base.owner.GetData<RoleData>().NetData;
		netData.BananaPeeled = true;
		netData.FoodOpened = true;
		base.owner.GetData<RoleData>().NetData = netData;
		base.owner.GetData<ItemData>().CurrentDurability = 0f;
		RefreshPackageVisuals();
		Unit localPlayer = MonoSingletonT<UnitManager>.Instance.localPlayer;
		if (num && localPlayer?.GetComponent<StudentItemUseComponent>()?.currentHoldUnit == base.owner)
		{
			MsgCenter.Broadcast(MsgID.OnHoldItem, base.owner.UID, base.owner.ID);
		}
	}

	public void ApplyThrown()
	{
		settledTime = 0f;
		if (NetRuntime.IsServer && IsArmed)
		{
			SetArmed(armed: false);
		}
		base.owner.GetData<RoleData>().NetData.BananaThrown = true;
		ApplyPeel();
	}

	public override void OnPassive()
	{
		StudentItemUseComponent studentItemUseComponent = MonoSingletonT<UnitManager>.Instance.localPlayer?.GetComponent<StudentItemUseComponent>();
		if (studentItemUseComponent != null && studentItemUseComponent.currentHoldUnit == base.owner)
		{
			studentItemUseComponent.StopUseItem();
			studentItemUseComponent.ClearHandItem(backItem: false);
		}
		base.OnPassive();
	}

	public override void OnFixedUpdate(float dt)
	{
		if (!IsPeel || consumed || base.owner.transform == null)
		{
			return;
		}
		bool isServer = NetRuntime.IsServer;
		if (!isServer && !IsArmed)
		{
			return;
		}
		MountingPointDataNet mountingPointNet = Data.MountingPointNet;
		bool flag = base.owner.ID == 6044 && mountingPointNet.HaveValue && !mountingPointNet.IsKinematic;
		if (IsMounted || (isServer && !Data.BananaThrown && !flag))
		{
			settledTime = 0f;
			if (isServer && IsArmed)
			{
				SetArmed(armed: false);
			}
			return;
		}
		Item config = Tables.TbItem.Get(base.owner.ID);
		if (isServer)
		{
			UpdateArming(dt, config);
		}
		uint num = armVersion;
		if (!IsArmed || num == reportedArmVersion)
		{
			return;
		}
		UnitManager instance = MonoSingletonT<UnitManager>.Instance;
		Unit localPlayer = instance.localPlayer;
		if (CanSlip(localPlayer) && InTriggerRange(localPlayer.Position, config))
		{
			reportedArmVersion = num;
			if (isServer)
			{
				TryConsume(localPlayer, num);
				return;
			}
			MonoSingletonT<RoomManager>.Instance.SendToServer(new BananaStep_C2S
			{
				itemUID = base.owner.UID,
				version = num
			});
		}
		else
		{
			if (!isServer)
			{
				return;
			}
			foreach (Unit npcCharacter in instance.NpcCharacters)
			{
				if (!npcCharacter.isPlayer && npcCharacter.isLocal)
				{
					Transform transform = npcCharacter.transform;
					if (!(transform == null) && InTriggerRange(transform.position, config) && CanSlip(npcCharacter))
					{
						TryConsume(npcCharacter, num);
						break;
					}
				}
			}
		}
	}

	private bool InTriggerRange(Vector3 position, Item config)
	{
		Vector3 vector5 = position - armPosition;
		if (Mathf.Abs(vector5.y) <= config.BananaTriggerHeightTolerance)
		{
			return vector5.x * vector5.x + vector5.z * vector5.z <= config.BananaTriggerRadius * config.BananaTriggerRadius;
		}
		return false;
	}

	private void UpdateArming(float dt, Item config)
	{
		Rigidbody rigidbody = base.owner.GetComponent<ForceComponent>()?.rigidBody;
		if (rigidbody == null)
		{
			return;
		}
		Vector3 position = base.owner.Position;
		bool flag = ((!rigidbody.isKinematic) ? (rigidbody.velocity.sqrMagnitude <= config.BananaActivationMaxSpeedSquared) : (!base.owner.isLocal && (position - previousSettlePosition).sqrMagnitude <= config.BananaActivationMaxSpeedSquared * dt * dt));
		previousSettlePosition = position;
		if (IsArmed)
		{
			if (!flag || (base.owner.Position - armPosition).sqrMagnitude > 0.0009f)
			{
				SetArmed(armed: false);
			}
			return;
		}
		if (!flag || !IsOnGround())
		{
			settledTime = 0f;
			return;
		}
		settledTime += dt;
		if (settledTime >= config.BananaSettleDuration)
		{
			SetArmed(armed: true);
		}
	}

	private void SetArmed(bool armed)
	{
		settledTime = 0f;
		BananaHazard_S2C bananaHazard_S2C = new BananaHazard_S2C
		{
			itemUID = base.owner.UID,
			version = armVersion + (uint)((armed != IsArmed) ? 1 : 2),
			position = (armed ? base.owner.Position : Vector3.zero)
		};
		SaveHazard(bananaHazard_S2C);
		MonoSingletonT<RoomManager>.Instance.BroadcastToAllExceptHost(bananaHazard_S2C);
	}

	public static void ApplyHazard(BananaHazard_S2C state)
	{
		MonoSingletonT<UnitManager>.Instance.GetUnitByUID(state.itemUID)?.GetComponent<ThrowablePeelFoodComponent>()?.SaveHazard(state);
	}

	private void SaveHazard(BananaHazard_S2C state)
	{
		if ((int)(state.version - armVersion) > 0)
		{
			armVersion = state.version;
			armPosition = state.position;
			if (IsArmed && !IsPeel)
			{
				ApplyPeel();
			}
		}
	}

	private static bool CanSlip(Unit player)
	{
		if (player == null || !player.isActived || player.IsDead || player.IsSitting || player.GetComponent<BeCatchedComponent>()?.catcher != null)
		{
			return false;
		}
		if (player.isPlayer)
		{
			if (!player.IsStudent)
			{
				if (player.IsTeacher)
				{
					TeacherStunComponent component = player.GetComponent<TeacherStunComponent>();
					if (component == null)
					{
						return true;
					}
					return !component.IsProtectedFromPeels;
				}
				return false;
			}
			return true;
		}
		if (player.UnitSubType == EUnitSubType.Student_NPC)
		{
			return player.GetComponent<StudentNPCComponent>()?.CanStepOnPeel ?? false;
		}
		return false;
	}

	internal void TryConsume(Unit player, uint version)
	{
		if (!NetRuntime.IsServer || !base.owner.isActived || consumed || !IsArmed || version != armVersion || IsMounted)
		{
			return;
		}
		if (!CanSlip(player))
		{
			if (player != null && player.IsTeacher)
			{
				TeacherStunComponent component = player.GetComponent<TeacherStunComponent>();
				if (component != null && component.IsProtectedFromPeels)
				{
					SetArmed(armed: true);
				}
			}
			return;
		}
		consumed = true;
		Vector3 position = player.Position;
		BananaSlip_S2C message = new BananaSlip_S2C
		{
			playerUID = player.UID
		};
		ApplySlip(message);
		OnPlayerSlipped(player);
		MonoSingletonT<RoomManager>.Instance.BroadcastToAllExceptHost(message);
		PlaySoundRequest request = new PlaySoundRequest
		{
			AudioName = AudioEvents.sfx_BananaSlipp_sfx,
			PlaySoundType = EPlaySoundType.OneShoot,
			Position = position,
			UserUID = player.UID
		};
		MonoSingletonT<AudioManager>.Instance.PlayOneShot(request.AudioName, position, request);
		base.owner.SyncBack();
	}

	private bool IsOnGround()
	{
		RaycastHit[] array = Physics.RaycastAll(base.owner.Position + Vector3.up * 0.08f, Vector3.down, 0.3f, -5, QueryTriggerInteraction.Ignore);
		for (int i = 0; i < array.Length; i++)
		{
			RaycastHit raycastHit = array[i];
			if (!raycastHit.collider.transform.IsChildOf(base.owner.transform))
			{
				ObjectModel componentInParent = raycastHit.collider.GetComponentInParent<ObjectModel>();
				Unit unit = ((componentInParent != null) ? MonoSingletonT<UnitManager>.Instance.GetUnitByUID(componentInParent.UID) : null);
				if ((unit == null || (!unit.IsStudent && !unit.IsTeacher)) && raycastHit.normal.y > 0.5f)
				{
					return true;
				}
			}
		}
		return false;
	}

	protected virtual void OnPlayerSlipped(Unit player)
	{
	}

	public static void ApplySlip(BananaSlip_S2C message)
	{
		Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(message.playerUID);
		if (unitByUID != null)
		{
			StudentCrawlComponent component = unitByUID.GetComponent<StudentCrawlComponent>();
			if (component != null && component.IsCrawling)
			{
				component.ApplyCrawling(crawling: false);
			}
			unitByUID.GetComponent<CameraComponent>()?.PlayBananaSlipCamera();
			if (unitByUID.IsTeacher)
			{
				unitByUID.GetComponent<TeacherStunComponent>()?.GetSlip();
			}
			else
			{
				unitByUID.GetComponent<StudentStunComponent>()?.DealStunEffect(EStunType.Banana);
			}
		}
	}
}
