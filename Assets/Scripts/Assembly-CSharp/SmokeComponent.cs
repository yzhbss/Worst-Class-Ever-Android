using System;
using UnityEngine;
using cfg;

public class SmokeComponent : UnitComponent, IStudentItemComponent, IUnitComponent, IComponent, IRecycle, IDisposable
{
	private const int SmokeEffectID = 100001;

	public bool isThrowing;

	private float timeCount;

	private bool actived;

	private bool recycleRequested;

	private uint expiryTimerID;

	private ulong effectVersion;

	private ulong smokeOwnerUID;

	public override void OnPassive()
	{
		ClearSmokeState();
		base.OnPassive();
	}

	public override void OnRecycle()
	{
		ClearSmokeState();
		base.IsActive = false;
		base.owner = null;
		base.OnRecycle();
	}

	private void CancelExpiry()
	{
		effectVersion++;
		uint num = expiryTimerID;
		expiryTimerID = 0u;
		if (num != 0 && MonoSingletonT<TimeManager>.IsSingletonActive())
		{
			MonoSingletonT<TimeManager>.Instance.StopTimer(num);
		}
	}

	private void ClearSmokeState()
	{
		CancelExpiry();
		ulong num = ((smokeOwnerUID != 0L) ? smokeOwnerUID : (base.owner?.UID ?? 0));
		smokeOwnerUID = 0uL;
		isThrowing = false;
		timeCount = 0f;
		actived = false;
		recycleRequested = false;
		if (num != 0L)
		{
			SingletonT<FxManager>.Instance.RecycleFx(100001, num);
			MonoSingletonT<AudioManager>.Instance.StopAudio(AudioEvents.sfx_SmokeGrenade_sfx, num);
		}
	}

	public void OnItemUseSuccess(Unit user, EStudentItemUseType useType)
	{
		if (!isThrowing && !actived && !recycleRequested)
		{
			Vector3 force = MonoSingletonT<SceneManager>.Instance.MainCamera.transform.forward * ConfigManager.GameSetting.ThrowForwardImpulse + Vector3.up * ConfigManager.GameSetting.ThrowUpwardImpulse;
			user.GetComponent<StudentItemUseComponent>().DropItemTowards(base.owner, force);
			isThrowing = true;
			timeCount = Tables.TbItem.Get(base.owner.ID).SmokeActivationDelay;
			if (!MonoSingletonT<NetManager>.Instance.IsHost())
			{
				SmokeActiveRequest_C2S message = new SmokeActiveRequest_C2S
				{
					unitUID = base.owner.UID
				};
				MonoSingletonT<RoomManager>.Instance.SendToServer(message);
			}
			user.GetComponent<AnimationComponent>()?.PlayAnimSync("Throw");
		}
	}

	public void OnItemUsing(Unit user, EStudentItemUseType useType)
	{
	}

	public void OnItemStopUse(Unit user, EStudentItemUseType useType)
	{
	}

	public void OnItemStartUse(Unit user, EStudentItemUseType useType)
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

	public override void OnFixedUpdate(float iDt)
	{
		base.OnFixedUpdate(iDt);
		if (isThrowing && base.owner.GetComponent<ForceComponent>() != null && MonoSingletonT<NetManager>.Instance.IsHost() && base.owner.GetComponent<ForceComponent>().GetVelocity().magnitude <= Tables.TbItem.Get(base.owner.ID).SmokeActivationMaxSpeed)
		{
			timeCount -= iDt;
			if (timeCount <= 0f)
			{
				ReleaseSmoke();
				isThrowing = false;
			}
		}
	}

	public void ReleaseSmoke()
	{
		if (!MonoSingletonT<NetManager>.Instance.IsHost() || base.owner == null || !base.owner.isActived || actived || recycleRequested)
		{
			return;
		}
		CancelExpiry();
		actived = true;
		isThrowing = false;
		Unit smokeOwner = base.owner;
		ulong uid = (smokeOwnerUID = smokeOwner.UID);
		ulong version = effectVersion;
		Item orDefault = Tables.TbItem.GetOrDefault(base.owner.ID);
		if (orDefault != null && !orDefault.Effect.IsNullOrEmpty())
		{
			expiryTimerID = MonoSingletonT<TimeManager>.Instance.DelayCall(orDefault.Effect[0], (object args) =>
			{
				if (version == effectVersion && base.owner == smokeOwner && smokeOwner.UID == uid && smokeOwner.isActived && actived)
				{
					BackItem();
				}
			}).m_uID;
		}
		SingletonT<FxManager>.Instance.SpawnFxSync(100001, smokeOwner.Position, Vector3.zero, uid);
		PlaySoundRequest request = new PlaySoundRequest
		{
			AudioName = AudioEvents.sfx_SmokeGrenade_sfx,
			IsTrickVoice = false,
			PlaySoundType = EPlaySoundType.Position,
			Position = base.owner.Position,
			UserUID = base.owner.UID
		};
		MonoSingletonT<AudioManager>.Instance.Play(AudioEvents.sfx_SmokeGrenade_sfx, base.owner.Position, request, isCache: true);
	}

	public void BackItem()
	{
		if (MonoSingletonT<NetManager>.Instance.IsHost() && base.owner != null && base.owner.isActived && !recycleRequested)
		{
			recycleRequested = true;
			CancelExpiry();
			SingletonT<FxManager>.Instance.RecycleFxSync(100001, base.owner.UID);
			base.owner.SyncBack();
		}
	}

	public void OnResponseThrowSmoke()
	{
		if (base.owner != null && base.owner.isActived && !isThrowing && !actived && !recycleRequested)
		{
			isThrowing = true;
			timeCount = Tables.TbItem.Get(base.owner.ID).SmokeActivationDelay;
		}
	}
}
