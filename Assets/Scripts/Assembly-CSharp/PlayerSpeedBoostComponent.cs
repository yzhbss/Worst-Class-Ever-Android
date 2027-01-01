using UnityEngine;

public sealed class PlayerSpeedBoostComponent : UnitComponent
{
	private RoleData role;

	internal float ActiveBonus => role?.NetData.SpeedPotion.ActiveBonus ?? 0f;

	internal double EndsAt => role?.NetData.SpeedPotion.EndsAt ?? 0.0;

	public override void OnActive()
	{
		role = base.owner.GetData<RoleData>();
	}

	internal void Grant(float increase, float duration)
	{
		if (role != null && NetRuntime.IsAuthority)
		{
			Publish(new SpeedPotionState
			{
				SpeedIncrease = Mathf.Max(0f, increase),
				EndsAt = SpeedPotionState.Now + (double)Mathf.Max(0.1f, duration)
			});
		}
	}

	private void Publish(SpeedPotionState state)
	{
		ApplyState(state);
		if (NetRuntime.IsConnected && NetRuntime.IsServer)
		{
			MonoSingletonT<RoomManager>.Instance.BroadcastToAllExceptHost(new SpeedPotionState_S2C
			{
				UnitUID = base.owner.UID,
				State = state
			});
		}
	}

	internal void ApplyState(SpeedPotionState state)
	{
		if (role != null)
		{
			bool num = state.ActiveBonus > 0f && state.EndsAt > EndsAt;
			role.NetData.SpeedPotion = state;
			PlayerHudDurationSource.Changed(base.owner);
			if (num)
			{
				MonoSingletonT<AudioManager>.Instance.PlayOneShot(AudioEvents.sfx_InvisibilityPotion_sfx, base.owner.Position);
			}
			if (num && base.owner.isLocalPlayer)
			{
				MonoSingletonT<GameNotifyManager>.Instance.QueueLocalizedNotice("Tips_SpeedEffectGained");
			}
		}
	}

	public override void OnResetData()
	{
		if (role != null && role.NetData.SpeedPotion.SpeedIncrease > 0f)
		{
			Publish(default);
		}
	}

	public override void OnPassive()
	{
		if (role != null)
		{
			role.NetData.SpeedPotion = default;
		}
		PlayerHudDurationSource.Changed(base.owner);
		role = null;
	}

	public override void OnRecycle()
	{
		OnPassive();
		base.owner = null;
	}
}
