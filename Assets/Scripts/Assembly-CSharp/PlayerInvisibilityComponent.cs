using System.Collections.Generic;
using UnityEngine;

public sealed class PlayerInvisibilityComponent : UnitComponent
{
	private const float StationaryFadeSeconds = 0.3f;

	private float stationaryTime = 0.3f;

	private RoleData roleData;

	private ObjectModel model;

	private Vector3 previousPosition;

	private bool moved;

	private List<Renderer> hiddenForPlacement;

	private readonly PlayerInvisibilityVisual visual = new PlayerInvisibilityVisual();

	internal StudentInterectComponent LocalRescue { private get; set; }

	internal double PotionEndsAt => roleData?.NetData.InvisibilityPotionEndsAt ?? 0.0;

	private static double Now
	{
		get
		{
			if (!NetRuntime.HasSession)
			{
				return Time.timeAsDouble;
			}
			return NetRuntime.SessionTime;
		}
	}

	public bool IsInvisible
	{
		get
		{
			if (roleData != null)
			{
				return roleData.NetData.IsInvisible;
			}
			return false;
		}
	}

	public static void ResetPreview()
	{
		PlayerInvisibilityVisual.ResetPreview();
	}

	public override void Init(Unit unit)
	{
		base.Init(unit);
		roleData = unit.GetData<RoleData>();
	}

	public void SetInvisible(bool invisible)
	{
		if (roleData == null || !base.owner.isActived || (invisible && base.owner.IsDead))
		{
			return;
		}
		if (NetRuntime.IsConnected && !NetRuntime.IsServer)
		{
			if (base.owner.isLocalPlayer)
			{
				MonoSingletonT<RoomManager>.Instance.SendToServer(new PlayerInvisibilityRequest_C2S
				{
					Invisible = invisible
				});
			}
		}
		else
		{
			SetAuthorityState(invisible);
		}
	}

	internal void DrinkPotion(float duration)
	{
		if (NetRuntime.IsAuthority && (!IsInvisible || !(PotionEndsAt <= 0.0)))
		{
			SetAuthorityState(invisible: true, Now + (double)Mathf.Max(0.1f, duration));
		}
	}

	internal void EndPotion()
	{
		if (NetRuntime.IsAuthority && PotionEndsAt > 0.0)
		{
			SetAuthorityState(invisible: false);
		}
	}

	public override void OnUpdate(float dt)
	{
		if (NetRuntime.IsAuthority && PotionEndsAt > 0.0 && Now >= PotionEndsAt)
		{
			SetAuthorityState(invisible: false);
		}
	}

	public override void OnLateUpdate(float dt)
	{
		if (model == null)
		{
			return;
		}
		Vector3 position = base.owner.Position;
		moved = !position.Equals(previousPosition);
		previousPosition = position;
		if (!IsInvisible)
		{
			return;
		}
		if (base.owner.isLocalPlayer)
		{
			bool flag = LocalRescue?.IsReleasing ?? false;
			if (roleData.NetData.IsCloakRescuing != flag)
			{
				ApplyRescueState(flag);
				if (NetRuntime.IsConnected && NetRuntime.IsClientOnly)
				{
					MonoSingletonT<RoomManager>.Instance.SendToServer(new CloakRescueRequest_C2S
					{
						Rescuing = flag
					});
				}
			}
		}
		visual.SetVisibility(UpdateVisibility(dt));
	}

	internal void ApplyRescueState(bool rescuing)
	{
		if (IsInvisible && roleData.NetData.IsCloakRescuing != rescuing)
		{
			roleData.NetData.IsCloakRescuing = rescuing;
			if (NetRuntime.IsConnected && NetRuntime.IsServer)
			{
				MonoSingletonT<RoomManager>.Instance.BroadcastToAllExceptHost(new CloakRescueState_S2C
				{
					UnitUID = base.owner.UID,
					Rescuing = rescuing
				});
			}
		}
	}

	private float UpdateVisibility(float dt)
	{
		PlayerEffectSetting playerEffectSetting = ConfigManager.PlayerEffectSetting;
		bool flag = PotionEndsAt > 0.0 && (base.owner.GetComponent<StudentRadioExercisePoseComponent>()?.IsPlayingTrick(RadioExerciseComponent.ClockTime) ?? false);
		stationaryTime = (((moved || roleData.NetData.IsCloakRescuing) | flag) ? 0f : Mathf.Min(0.3f, stationaryTime + dt));
		float value = Mathf.Lerp(Mathf.Min(playerEffectSetting.activeInvisibility, playerEffectSetting.stationaryInvisibility), playerEffectSetting.stationaryInvisibility, stationaryTime / 0.3f);
		return 1f - Mathf.Clamp01(value);
	}

	private void SetAuthorityState(bool invisible, double potionEndsAt = 0.0)
	{
		if (IsInvisible != invisible || PotionEndsAt != potionEndsAt)
		{
			ApplyInvisible(invisible, potionEndsAt);
			if (NetRuntime.IsConnected && NetRuntime.IsServer)
			{
				MonoSingletonT<RoomManager>.Instance.BroadcastToAllExceptHost(new PlayerInvisibilityState_S2C
				{
					UnitUID = base.owner.UID,
					Invisible = invisible,
					PotionEndsAt = PotionEndsAt
				});
			}
		}
	}

	internal void ApplyInvisible(bool invisible, double potionEndsAt = 0.0)
	{
		if (roleData != null)
		{
			bool num = invisible && potionEndsAt > Now && potionEndsAt > PotionEndsAt;
			roleData.NetData.IsInvisible = invisible;
			PlayerHudDurationSource.Changed(base.owner);
			roleData.NetData.InvisibilityPotionEndsAt = (invisible ? potionEndsAt : 0.0);
			if (num)
			{
				MonoSingletonT<AudioManager>.Instance.PlayOneShot(AudioEvents.sfx_InvisibilityPotion_sfx, base.owner.Position);
			}
			if (num && base.owner.isLocalPlayer)
			{
				MonoSingletonT<GameNotifyManager>.Instance.QueueLocalizedNotice("Tips_InvisibilityEffectGained");
			}
			if (invisible)
			{
				visual.Apply(model, UpdateVisibility(0f));
				return;
			}
			stationaryTime = 0.3f;
			roleData.NetData.IsCloakRescuing = false;
			visual.Restore();
		}
	}

	public override void OnBindObj(ObjectModel obj)
	{
		RestorePlacementRenderers();
		visual.Restore();
		model = obj;
		previousPosition = base.owner.Position;
		moved = false;
		stationaryTime = 0.3f;
		if (IsInvisible)
		{
			visual.Apply(model, UpdateVisibility(0f));
		}
		if (base.owner.isLocalPlayer || !roleData.NetData.WaitingForTeacherPlacement)
		{
			return;
		}
		if (hiddenForPlacement == null)
		{
			hiddenForPlacement = new List<Renderer>();
		}
		Renderer[] componentsInChildren = obj.GetComponentsInChildren<Renderer>(includeInactive: true);
		foreach (Renderer renderer in componentsInChildren)
		{
			if (!renderer.forceRenderingOff)
			{
				renderer.forceRenderingOff = true;
				hiddenForPlacement.Add(renderer);
			}
		}
	}

	internal void SetBackpack(BackpackConfig bag, bool attached)
	{
		visual.SetBackpack(bag, attached);
	}

	internal void FinishTeacherPlacement()
	{
		if (roleData != null)
		{
			roleData.NetData.WaitingForTeacherPlacement = false;
		}
		RestorePlacementRenderers();
	}

	private void RestorePlacementRenderers()
	{
		if (hiddenForPlacement == null)
		{
			return;
		}
		foreach (Renderer item in hiddenForPlacement)
		{
			if (item != null)
			{
				item.forceRenderingOff = false;
			}
		}
		hiddenForPlacement.Clear();
	}

	public override void OnDisBindObj(ObjectModel obj)
	{
		RestorePlacementRenderers();
		visual.Restore();
		model = null;
	}

	public override void OnResetData()
	{
		LocalRescue = null;
		if (IsInvisible && NetRuntime.IsConnected && NetRuntime.IsServer)
		{
			SetInvisible(invisible: false);
		}
		else
		{
			ApplyInvisible(invisible: false);
		}
	}

	public override void OnPassive()
	{
		LocalRescue = null;
		RestorePlacementRenderers();
		ApplyInvisible(invisible: false);
		visual.SetBackpack(null);
		model = null;
	}

	public override void OnRecycle()
	{
		OnPassive();
		roleData = null;
		base.owner = null;
	}
}
