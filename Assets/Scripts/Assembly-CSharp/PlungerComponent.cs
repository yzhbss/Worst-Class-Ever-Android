using System;
using UnityEngine;

public class PlungerComponent : UnitComponent, IStudentItemComponent, IUnitComponent, IComponent, IRecycle, IDisposable, IHandItemUseSettings
{
	private ToiletComponent target;

	private Unit serverUser;

	private ToiletComponent serverTarget;

	private float serverStartTime;

	private uint serverRevision;

	private ulong unclogSoundUID;

	private void StartUnclogSound(ulong studentUID)
	{
		if (unclogSoundUID != studentUID && studentUID != 0L)
		{
			StopUnclogSound();
			unclogSoundUID = studentUID;
			PlaySoundRequest request = new PlaySoundRequest
			{
				AudioName = AudioEvents.sfx_toiletUnClogging_sfx,
				UserUID = unclogSoundUID,
				Position = target.owner.Position,
				PlaySoundType = EPlaySoundType.Position
			};
			MonoSingletonT<AudioManager>.Instance.Play(request.AudioName, request.Position, request, isCache: true);
		}
	}

	private void StopUnclogSound()
	{
		if (unclogSoundUID != 0L && MonoSingletonT<AudioManager>.IsSingletonActive())
		{
			MonoSingletonT<AudioManager>.Instance.StopAudio(AudioEvents.sfx_toiletUnClogging_sfx, unclogSoundUID, NetRuntime.IsConnected);
		}
		unclogSoundUID = 0uL;
	}

	public void BeginServerUse(Unit user, ToiletComponent toilet)
	{
		if (!CanUseOnTarget(user, toilet))
		{
			CancelServerUse();
		}
		else if (serverUser != user || serverTarget != toilet)
		{
			serverUser = user;
			serverTarget = toilet;
			serverStartTime = Time.time;
			serverRevision = toilet.Revision;
		}
	}

	public bool CompleteServerUse(Unit user, ToiletComponent toilet)
	{
		bool result = CanUseOnTarget(user, toilet) && serverUser == user && serverTarget == toilet && serverRevision == toilet.Revision && Time.time - serverStartTime >= Mathf.Max(0.1f, ConfigManager.LevelSceneSetting.unclogDuration) - 0.1f;
		CancelServerUse();
		return result;
	}

	public void CancelServerUse()
	{
		serverUser = null;
		serverTarget = null;
		serverStartTime = 0f;
		serverRevision = 0u;
	}

	public override void OnUpdate(float dt)
	{
		if (MonoSingletonT<NetManager>.Instance.IsHost() && serverUser != null && (!CanUseOnTarget(serverUser, serverTarget) || serverTarget.Revision != serverRevision || !ToiletInteractionUtility.IsHeldBy(base.owner, serverUser)))
		{
			CancelServerUse();
		}
	}

	public bool CanUseInCurrentState(Unit user)
	{
		if (user == null)
		{
			return false;
		}
		int num = user.CurState();
		if (num == 0 || num == 1 || num == 100)
		{
			StudentCrawlComponent component = user.GetComponent<StudentCrawlComponent>();
			if (component == null)
			{
				return true;
			}
			return !component.IsCrawling;
		}
		return false;
	}

	private static ToiletComponent GetSeatedToilet(Unit user)
	{
		if (user == null || !user.IsSitting)
		{
			return null;
		}
		return user.currentSitUnit?.GetComponent<ToiletComponent>();
	}

	private static ToiletComponent ResolveUseTarget(Unit user)
	{
		ToiletComponent toiletComponent = GetSeatedToilet(user);
		if (toiletComponent == null)
		{
			if (user == null)
			{
				return null;
			}
			TargetComponent component = user.GetComponent<TargetComponent>();
			if (component == null)
			{
				return null;
			}
			Unit curSelectTarget = component.curSelectTarget;
			if (curSelectTarget == null)
			{
				return null;
			}
			toiletComponent = curSelectTarget.GetComponent<ToiletComponent>();
		}
		return toiletComponent;
	}

	private bool CanUseOnTarget(Unit user, ToiletComponent toilet)
	{
		if (!CanUseInCurrentState(user) || toilet?.owner == null || !toilet.IsClogged || !ToiletInteractionUtility.CanInteract(user, toilet.owner))
		{
			return false;
		}
		ToiletComponent seatedToilet = GetSeatedToilet(user);
		if (seatedToilet != null)
		{
			return seatedToilet == toilet;
		}
		return true;
	}

	internal bool CanUse(Unit user, out string blockedTip)
	{
		ToiletComponent toiletComponent = ResolveUseTarget(user);
		blockedTip = null;
		if (CanUseOnTarget(user, toiletComponent))
		{
			return true;
		}
		if (toiletComponent?.owner == null || !toiletComponent.owner.isActived)
		{
			blockedTip = "Unit_Toilet_AimAtToilet";
		}
		else if (!toiletComponent.IsClogged)
		{
			blockedTip = "Unit_Toilet_NotClogged";
		}
		return false;
	}

	public float GetUseDuration(EStudentItemUseType useType)
	{
		return Mathf.Max(0.1f, ((ResolveUseTarget(MonoSingletonT<UnitManager>.Instance.localPlayer)?.Settings == null) ? ((float?)null) : new float?(ConfigManager.LevelSceneSetting.unclogDuration)) ?? 3f);
	}

	public void OnItemStartUse(Unit user, EStudentItemUseType useType)
	{
		ToiletComponent toilet = ResolveUseTarget(user);
		if (!CanUseOnTarget(user, toilet))
		{
			user?.GetComponent<StudentItemUseComponent>()?.StopUseItem();
			return;
		}
		target = toilet;
		user.GetComponent<AnimationComponent>()?.PlayAnimSync("PlungerAct", ESyncAnimType.Bool, "true");
		StartUnclogSound(user.UID);
		ToiletInteractionUtility.Request(target.owner, user, ToiletOperation.StartUnclog, base.owner);
	}

	public bool IsTargetValid(Unit user)
	{
		if (CanUseOnTarget(user, target))
		{
			return ResolveUseTarget(user) == target;
		}
		return false;
	}

	public void OnItemUseSuccess(Unit user, EStudentItemUseType useType)
	{
		if (IsTargetValid(user))
		{
			ToiletInteractionUtility.Request(target.owner, user, ToiletOperation.Unclog, base.owner);
		}
		user.GetComponent<StudentItemUseComponent>()?.StopUseItem();
		user.GetComponent<StudentItemUseComponent>()?.BlockHeldUseInputs();
	}

	public void OnItemStopUse(Unit user, EStudentItemUseType useType)
	{
		StopUnclogSound();
		user?.GetComponent<AnimationComponent>()?.PlayAnimSync("PlungerAct", ESyncAnimType.Bool, "false");
		if (target?.owner != null && target.owner.isActived)
		{
			ToiletInteractionUtility.Request(target.owner, user, ToiletOperation.CancelUnclog, base.owner);
		}
		target = null;
	}

	public void OnItemUsing(Unit user, EStudentItemUseType useType)
	{
	}

	public void OnItemBeHeld(Unit user)
	{
		user?.GetComponent<AnimationComponent>()?.PlayAnimSync("TakePlunger", ESyncAnimType.Bool, "true");
	}

	public void OnStopHeld(Unit user)
	{
		OnItemStopUse(user, EStudentItemUseType.Type1);
		user?.GetComponent<AnimationComponent>()?.PlayAnimSync("TakePlunger", ESyncAnimType.Bool, "false");
	}

	public override void OnPassive()
	{
		StopUnclogSound();
		base.OnPassive();
	}

	public override void OnDisBindObj(ObjectModel obj)
	{
		StopUnclogSound();
		base.OnDisBindObj(obj);
	}

	public override void OnResetData()
	{
		StopUnclogSound();
		base.OnResetData();
	}

	public override void OnRecycle()
	{
		StopUnclogSound();
		CancelServerUse();
		target = null;
		base.owner = null;
		base.OnRecycle();
	}
}
