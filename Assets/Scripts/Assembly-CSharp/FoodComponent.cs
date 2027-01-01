using System;
using System.Collections.Generic;
using FMOD.Studio;
using UnityEngine;
using cfg;

public class FoodComponent : UnitComponent, IStudentItemComponent, IUnitComponent, IComponent, IRecycle, IDisposable
{
	private const int DragonFruitId = 6042;

	private const int CoconutPowderId = 6043;

	private const int DragonFruitResidueFx = 100010;

	private const int CoconutResidueFx = 100011;

	private const int CoconutFogFx = 100012;

	protected Transform unopenedPart;

	protected Transform openedPart;

	protected Transform residuePart;

	private EventInstance? eatingAudio;

	private Unit eatingUser;

	private ulong eatingFxUserUID;

	protected virtual AudioEvents UseLoopSound
	{
		get
		{
			if (!GameUtility.IsDrink(base.owner.ID))
			{
				return AudioEvents.sfx_StudentEating_sfx;
			}
			return AudioEvents.sfx_StudentDrunking_sfx;
		}
	}

	public bool IsOpened => base.owner.GetData<RoleData>().NetData.FoodOpened;

	private bool HasEatingFeedback
	{
		get
		{
			if (!eatingAudio.HasValue)
			{
				return eatingFxUserUID != 0;
			}
			return true;
		}
	}

	internal override bool ShouldRunUpdate
	{
		get
		{
			if (base.owner.IsOnCampusShelf)
			{
				return HasEatingFeedback;
			}
			return true;
		}
	}

	internal static bool IsFaceResidue(int id)
	{
		if (id != 100010)
		{
			return id == 100011;
		}
		return true;
	}

	internal static bool IsFoodFaceEffect(int id)
	{
		if (!IsFaceResidue(id))
		{
			return id == 100012;
		}
		return true;
	}

	public override void OnActive()
	{
		StopEatingAudio();
		StopEatingFx();
		unopenedPart = null;
		openedPart = null;
		residuePart = null;
	}

	public override void OnBindObj(ObjectModel obj)
	{
		base.OnBindObj(obj);
		unopenedPart = obj.GetPart(EUnitPartType.Part1);
		openedPart = obj.GetPart(EUnitPartType.Part2);
		residuePart = obj.GetPart(EUnitPartType.Part3);
		if (!obj.IsNeedParts)
		{
			UnitPart[] componentsInChildren = obj.GetComponentsInChildren<UnitPart>(includeInactive: true);
			foreach (UnitPart unitPart in componentsInChildren)
			{
				if (unitPart.PartType == EUnitPartType.Part1)
				{
					unopenedPart = unitPart.transform;
				}
				else if (unitPart.PartType == EUnitPartType.Part2)
				{
					openedPart = unitPart.transform;
				}
				else if (unitPart.PartType == EUnitPartType.Part3)
				{
					residuePart = unitPart.transform;
				}
			}
		}
		if (residuePart != null)
		{
			residuePart.gameObject.SetActive(value: false);
		}
		RefreshPackageVisuals();
	}

	protected virtual void RefreshPackageVisuals()
	{
		if (!(unopenedPart == null) && !(openedPart == null))
		{
			unopenedPart.gameObject.SetActive(!IsOpened);
			openedPart.gameObject.SetActive(IsOpened);
		}
	}

	public void ApplyOpened()
	{
		base.owner.GetData<RoleData>().NetData.FoodOpened = true;
		RefreshPackageVisuals();
	}

	private void OpenPackage(Unit user)
	{
		if (user != null && !IsOpened && !(unopenedPart == null) && !(openedPart == null))
		{
			ApplyOpened();
			FoodOpenRequest_C2S foodOpenRequest_C2S = new FoodOpenRequest_C2S
			{
				itemUID = base.owner.UID,
				userUID = user.UID
			};
			if (MonoSingletonT<NetManager>.Instance.IsHost())
			{
				MonoSingletonT<RoomManager>.Instance.GetUnitMessageHandler().OnFoodOpenRequest(null, foodOpenRequest_C2S);
			}
			else
			{
				MonoSingletonT<RoomManager>.Instance.SendToServer(foodOpenRequest_C2S);
			}
		}
	}

	public override void OnDisBindObj(ObjectModel obj)
	{
		StopEatingAudio();
		StopEatingFx();
		unopenedPart = null;
		openedPart = null;
		residuePart = null;
	}

	internal float GetBiteScore(float durability)
	{
		List<float> list = Tables.TbItem.GetOrDefault(base.owner.ID)?.Effect;
		if (list.IsNullOrEmpty())
		{
			return 0f;
		}
		float num = ((durability <= 1f && list.Count > 1) ? list[1] : list[0]);
		int createrItemID = base.owner.GetData<RoleData>().NetData.CreaterItemID;
		if (createrItemID != 0 && MonoSingletonT<ClassroomManager>.Instance.currentFloor == 13)
		{
			cfg.Unit orDefault = Tables.TbUnit.GetOrDefault(createrItemID);
			if (orDefault != null && orDefault.SubType == 326)
			{
				return num * 3f;
			}
		}
		return num;
	}

	public virtual void OnItemUseSuccess(Unit user, EStudentItemUseType useType)
	{
		DebugUtil.LogI("吃零食成功");
		float currentDurability = base.owner.GetData<ItemData>().CurrentDurability;
		if (currentDurability <= 0f)
		{
			return;
		}
		bool num = currentDurability <= 1f;
		if (NetRuntime.IsServer || MonoSingletonT<ClassroomManager>.Instance.currentFloor != 10)
		{
			float biteScore = GetBiteScore(currentDurability);
			if (biteScore != 0f)
			{
				MonoSingletonT<ClassroomManager>.Instance.AddTrickCount(user.UID, biteScore);
			}
		}
		if (num)
		{
			if (user.isLocalPlayer && user.IsStudent && MonoSingletonT<ClassroomManager>.Instance.currentFloor == 15)
			{
				CampusGateLayoutComponent activeLayout = CampusGateLayoutComponent.ActiveLayout;
				if (activeLayout != null && activeLayout.IsDeliveryItem(base.owner.ID))
				{
					MonoSingletonT<GameNotifyManager>.Instance.QueueLocalizedNotice("CampusGate_DeliverForScore");
				}
			}
			StopEatingAudio();
			StopEatingFx();
			PlayFinishedFoodEffects(user);
			user.GetComponent<AnimationComponent>()?.PlayAnimSync("Eating", ESyncAnimType.Bool, "false");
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
				if (user.isLocalPlayer && !GameUtility.IsDrink(base.owner.ID))
				{
					instance.setVolume(0f);
				}
			});
		}
		base.owner.GetComponent<StudentItemComponent>()?.ReduceItemDurability();
	}

	private void PlayFinishedFoodEffects(Unit user)
	{
		if (user != null && user.isLocalPlayer && user.IsStudent)
		{
			switch (base.owner.ID)
			{
			case 6042:
				PlayFaceEffect(100010);
				break;
			case 6043:
				PlayFaceEffect(100011);
				PlayFaceEffect(100012);
				break;
			}
		}
		void PlayFaceEffect(int id)
		{
			if (NetRuntime.HasSession)
			{
				SingletonT<FxManager>.Instance.SpawnFxInComponentSync(id, user.UID, 1f, Vector3.zero, EUnitPartType.FaceEffect);
			}
			else
			{
				user.GetComponent<EffectComponent>()?.AddEffect(id, 1f, Vector3.zero, user.GetPartRoot(EUnitPartType.FaceEffect));
			}
		}
	}

	public void OnItemUsing(Unit user, EStudentItemUseType useType)
	{
	}

	public void OnItemStopUse(Unit user, EStudentItemUseType useType)
	{
		StopEatingAudio();
		user?.GetComponent<AnimationComponent>()?.PlayAnimSync("Eating", ESyncAnimType.Bool, "false");
		StopEatingFx();
	}

	public virtual void OnItemStartUse(Unit user, EStudentItemUseType useType)
	{
		StartEatingAudio(user);
		OpenPackage(user);
		user?.GetComponent<AnimationComponent>()?.PlayAnimSync("Eating", ESyncAnimType.Bool, "true");
		StartEatingFx(user);
	}

	public void OnItemBeHeld(Unit user)
	{
		user?.GetComponent<AnimationComponent>()?.PlayHoldItemAnim(base.owner, holding: true);
	}

	public void OnStopHeld(Unit user)
	{
		StopEatingAudio();
		StopEatingFx();
		user?.GetComponent<AnimationComponent>()?.PlayHoldItemAnim(base.owner, holding: false);
	}

	private void StartEatingAudio(Unit user)
	{
		StopEatingAudio();
		if (user != null && user.isLocalPlayer && user.isPlayer && user.IsStudent)
		{
			eatingUser = user;
			eatingAudio = MonoSingletonT<AudioManager>.Instance.Play(UseLoopSound);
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
	}

	public override void OnUpdate(float dt)
	{
		base.OnUpdate(dt);
		if (HasEatingFeedback)
		{
			StudentItemUseComponent studentItemUseComponent = eatingUser?.GetComponent<StudentItemUseComponent>();
			if (eatingUser == null || !eatingUser.isActived || !eatingUser.isLocalPlayer || eatingUser.IsDead || eatingUser.IsStun || studentItemUseComponent == null || !studentItemUseComponent._isHoldingUse || studentItemUseComponent.currentHoldUnit != base.owner || base.owner.GetData<ItemData>().CurrentDurability <= 0f)
			{
				StopEatingAudio();
				StopEatingFx();
			}
		}
	}

	public override void OnPassive()
	{
		StopEatingAudio();
		StopEatingFx();
		base.OnPassive();
	}

	public override void OnResetData()
	{
		StopEatingAudio();
		StopEatingFx();
		base.OnResetData();
	}

	public override void OnRecycle()
	{
		StopEatingAudio();
		StopEatingFx();
		base.OnRecycle();
	}

	private void StartEatingFx(Unit user)
	{
		StopEatingFx();
		if (user == null || !user.isLocalPlayer || !user.IsStudent)
		{
			return;
		}
		Transform partRoot = user.GetPartRoot(EUnitPartType.StudentEatEffect);
		EffectComponent component = user.GetComponent<EffectComponent>();
		if (!(partRoot == null) && component != null)
		{
			eatingFxUserUID = user.UID;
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

	private void StopEatingFx()
	{
		if (eatingFxUserUID != 0L)
		{
			ulong num = eatingFxUserUID;
			eatingFxUserUID = 0uL;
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
