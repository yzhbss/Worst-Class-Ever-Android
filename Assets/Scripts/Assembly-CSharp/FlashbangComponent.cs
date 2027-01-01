using System;
using UnityEngine;
using cfg;

public class FlashbangComponent : UnitComponent, IStudentItemComponent, IUnitComponent, IComponent, IRecycle, IDisposable
{
	private bool thrown;

	private ulong mThrowerUID;

	private ulong mThrowerSteamID;

	private float fuseRemaining;

	public override void OnPassive()
	{
		thrown = false;
		mThrowerUID = 0uL;
		mThrowerSteamID = 0uL;
		fuseRemaining = 0f;
	}

	public void OnItemUseSuccess(Unit user, EStudentItemUseType useType)
	{
		StudentItemUseComponent studentItemUseComponent = user?.GetComponent<StudentItemUseComponent>();
		Camera mainCamera = MonoSingletonT<SceneManager>.Instance.MainCamera;
		if (!thrown && studentItemUseComponent != null && studentItemUseComponent.currentHoldUnit == base.owner && !(mainCamera == null))
		{
			studentItemUseComponent.DropItemTowards(base.owner, mainCamera.transform.forward * ConfigManager.GameSetting.ThrowForwardImpulse + Vector3.up * ConfigManager.GameSetting.ThrowUpwardImpulse);
			StartFuse(user.UID);
			if (!MonoSingletonT<NetManager>.Instance.IsHost())
			{
				MonoSingletonT<RoomManager>.Instance.SendToServer(new FlashbangThrow_C2S
				{
					itemUID = base.owner.UID,
					userUID = user.UID
				});
			}
			user.GetComponent<AnimationComponent>()?.PlayAnimSync("Throw");
		}
	}

	public void StartFuse(ulong throwerUID)
	{
		if (!thrown)
		{
			thrown = true;
			mThrowerUID = throwerUID;
			mThrowerSteamID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(throwerUID)?.GetData<RoleData>().NetData.SteamID ?? 0;
			fuseRemaining = Tables.TbItem.Get(base.owner.ID).FlashbangActivationDelay;
		}
	}

	public override void OnFixedUpdate(float dt)
	{
		if (!thrown || !MonoSingletonT<NetManager>.Instance.IsHost())
		{
			return;
		}
		ForceComponent component = base.owner.GetComponent<ForceComponent>();
		if (component != null && !(component.GetVelocity().sqrMagnitude > Tables.TbItem.Get(base.owner.ID).FlashbangActivationMaxSpeedSquared))
		{
			fuseRemaining -= dt;
			if (!(fuseRemaining > 0f))
			{
				thrown = false;
				Item orDefault = Tables.TbItem.GetOrDefault(base.owner.ID);
				float num = ((orDefault != null && orDefault.Effect.Count > 0) ? orDefault.Effect[0] : 6f);
				FlashbangExploded_S2C message = new FlashbangExploded_S2C
				{
					achievementToken = ((num > 0f) ? MonoSingletonT<SteamAchievementManager>.Instance.RecordServerFlashExplosion(mThrowerUID, mThrowerSteamID) : 0),
					itemUID = base.owner.UID,
					position = base.owner.Position,
					duration = num
				};
				ApplyExplosion(message);
				MonoSingletonT<RoomManager>.Instance.BroadcastToAllExceptHost(message);
				base.owner.SyncBack();
			}
		}
	}

	public static void ApplyExplosion(FlashbangExploded_S2C message)
	{
		Unit localPlayer = MonoSingletonT<UnitManager>.Instance.localPlayer;
		Camera mainCamera = MonoSingletonT<SceneManager>.Instance.MainCamera;
		if (mainCamera != null)
		{
			localPlayer?.GetComponent<FlashBlindComponent>()?.BeginExplosionFlash(message.position, mainCamera, message.duration, message.achievementToken);
		}
		PlayerSetting playerSetting = ConfigManager.PlayerSetting;
		float burstDuration = ((playerSetting != null) ? Mathf.Clamp(ConfigManager.PlayerEffectSetting.flashbangBloomDuration, 0.05f, 2f) : 0.3f);
		SingletonT<FxManager>.Instance.SpawnFx(100005, message.position, Vector3.zero, message.itemUID, null, (FxInstance fx) =>
		{
			fx.SetFlashBurstLifetime(burstDuration);
		});
		MonoSingletonT<AudioManager>.Instance.PlayOneShot(AudioEvents.sfx_Flash_sfx, message.position);
	}

	public void OnItemBeHeld(Unit user)
	{
		user?.GetComponent<AnimationComponent>()?.PlayHoldItemAnim(base.owner, holding: true);
	}

	public void OnStopHeld(Unit user)
	{
		user?.GetComponent<AnimationComponent>()?.PlayHoldItemAnim(base.owner, holding: false);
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
}
