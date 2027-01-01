using System;
using Mirror;
using UnityEngine;
using cfg;

public sealed class PlayerShrinkComponent : UnitComponent
{
	private const double RetryInterval = 0.2;

	private RoleData role;

	private Transform root;

	private PlayerStandingClearance standingClearance;

	private Vector3 normalScale;

	private bool small;

	private double nextCheck;

	private static float SmallScale => Tables.TbItem.Get(6103).ShrinkScale;

	internal bool IsSmall => small;

	internal float ScaleFactor
	{
		get
		{
			if (!small)
			{
				return 1f;
			}
			return SmallScale;
		}
	}

	internal Vector3 DetachedScale
	{
		get
		{
			if (!(root != null))
			{
				return Vector3.one;
			}
			return normalScale * ScaleFactor;
		}
	}

	internal Vector3 DetachedScaleForRelease
	{
		get
		{
			if (!(root != null) || !(EndsAt > 0.0) || !(EndsAt <= Now))
			{
				return DetachedScale;
			}
			return normalScale;
		}
	}

	internal double EndsAt => role?.NetData.ShrinkPotionEndsAt ?? 0.0;

	internal bool ShowTimer
	{
		get
		{
			if (!(EndsAt > 0.0))
			{
				return small;
			}
			return true;
		}
	}

	internal int SecondsLeft => Mathf.Max(0, Mathf.CeilToInt((float)(EndsAt - Now)));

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

	private bool HasFixedPose
	{
		get
		{
			if (!base.owner.IsSitting && !base.owner.IsOnBed && !base.owner.IsOnCaptureMount)
			{
				return base.owner.GetComponent<BeCatchedComponent>()?.IsNpcShield ?? false;
			}
			return true;
		}
	}

	private Transform IgnoredMouth
	{
		get
		{
			if (!base.owner.isLocalPlayer || !MonoSingletonT<SceneManager>.IsSingletonActive())
			{
				return null;
			}
			return MonoSingletonT<SceneManager>.Instance.CameraCtr?.mousePos;
		}
	}

	public override void Init(Unit unit)
	{
		base.Init(unit);
		role = unit.GetData<RoleData>();
	}

	internal void Drink(float duration)
	{
		Publish(Now + (double)Mathf.Max(0.1f, duration));
	}

	internal void EndPotion()
	{
		if (NetRuntime.IsAuthority && !(EndsAt <= 0.0))
		{
			double num = Math.Min(EndsAt, Math.Max(1E-06, Now));
			if (num != EndsAt)
			{
				Publish(num);
			}
			TryFinishAtMount();
		}
	}

	private void Publish(double endsAt)
	{
		ApplyState(endsAt);
		if (NetRuntime.IsConnected && NetRuntime.IsServer)
		{
			MonoSingletonT<RoomManager>.Instance.BroadcastToAllExceptHost(new ShrinkPotionState_S2C
			{
				UnitUID = base.owner.UID,
				EndsAt = endsAt
			});
		}
	}

	internal void ApplyState(double endsAt)
	{
		if (role != null && EndsAt != endsAt)
		{
			bool num = endsAt > Now && endsAt > EndsAt;
			role.NetData.ShrinkPotionEndsAt = endsAt;
			PlayerHudDurationSource.Changed(base.owner);
			standingClearance?.ResetSearch();
			nextCheck = 0.0;
			SetSize(endsAt > 0.0, transition: true);
			if (num)
			{
				MonoSingletonT<AudioManager>.Instance.PlayOneShot(AudioEvents.sfx_InvisibilityPotion_sfx, base.owner.Position);
			}
			if (num && base.owner.isLocalPlayer)
			{
				MonoSingletonT<GameNotifyManager>.Instance.QueueLocalizedNotice("Tips_ShrinkEffectGained");
			}
		}
	}

	public override void OnBindObj(ObjectModel obj)
	{
		if (!(root == obj.transform))
		{
			Unbind();
			root = obj.transform;
			normalScale = root.localScale;
			if (obj.TryGetComponent<CapsuleCollider>(out var component))
			{
				int collisionLayer = LayerMask.NameToLayer(base.owner.isLocalPlayer ? "PlayerSelf" : "Player");
				standingClearance = new PlayerStandingClearance(component, collisionLayer);
			}
			SetSize(EndsAt > 0.0, transition: false);
		}
	}

	public override void OnUpdate(float dt)
	{
		double endsAt = EndsAt;
		if (endsAt <= 0.0 || (NetRuntime.HasSession && !base.owner.isLocalPlayer))
		{
			return;
		}
		double now = Now;
		if (!(now < endsAt) && (!(now < nextCheck) || HasFixedPose))
		{
			nextCheck = now + 0.2;
			Vector3 position;
			if (HasFixedPose || CanFitStanding(1f))
			{
				FinishLocalRestore(endsAt, null);
			}
			else if (TryNearby(out position))
			{
				FinishLocalRestore(endsAt, position);
			}
		}
	}

	internal void TryFinishAtMount()
	{
		if (NetRuntime.IsAuthority && EndsAt > 0.0 && Now >= EndsAt && HasFixedPose)
		{
			Publish(0.0);
		}
	}

	private void FinishLocalRestore(double endsAt, Vector3? destination)
	{
		ApplyRestoreResult(destination);
		if (NetRuntime.HasSession)
		{
			if (NetRuntime.IsServer)
			{
				BroadcastRestore(endsAt, destination, null);
				return;
			}
			MonoSingletonT<RoomManager>.Instance.SendToServer(new PlayerSizeRestored_C2S
			{
				EndsAt = endsAt,
				Relocated = destination.HasValue,
				Position = destination.GetValueOrDefault()
			});
		}
	}

	internal void HandleRestoreResult(PlayerSizeRestored_C2S result, NetworkConnectionToClient source)
	{
		if (NetRuntime.IsServer && !(EndsAt <= 0.0) && EndsAt == result.EndsAt && (!result.Relocated || SphereSweep.IsFinite(result.Position)))
		{
			Vector3? destination = ((result.Relocated && MayLeavePosition()) ? new Vector3?(result.Position) : ((Vector3?)null));
			ApplyRestoreResult(destination);
			BroadcastRestore(result.EndsAt, destination, source);
		}
	}

	private void BroadcastRestore(double endsAt, Vector3? destination, NetworkConnectionToClient source)
	{
		if (destination.HasValue)
		{
			MonoSingletonT<RoomManager>.Instance.BroadcastToAllExcept(new PlayerSizeRelocation_S2C
			{
				UnitUID = base.owner.UID,
				EndsAt = endsAt,
				Position = destination.Value
			}, source, includeHost: false);
		}
		else
		{
			MonoSingletonT<RoomManager>.Instance.BroadcastToAllExcept(new ShrinkPotionState_S2C
			{
				UnitUID = base.owner.UID,
				EndsAt = 0.0
			}, source, includeHost: false);
		}
	}

	internal void ApplyRelocationMessage(PlayerSizeRelocation_S2C message)
	{
		if (!NetRuntime.IsAuthority && !(EndsAt <= 0.0) && EndsAt == message.EndsAt)
		{
			ApplyRestoreResult(MayLeavePosition() ? new Vector3?(message.Position) : ((Vector3?)null));
		}
	}

	private void ApplyRestoreResult(Vector3? destination)
	{
		if (destination.HasValue)
		{
			base.owner.ApplyPlayerRelocation(destination.Value);
		}
		ApplyState(0.0);
	}

	private bool MayLeavePosition()
	{
		if (role != null && !base.owner.IsDead && role.NetData.MountingPointNet.MountingUID == 0L)
		{
			int num = base.owner.CurState();
			if (num != 102 && num != 103 && num != 100 && num != 107)
			{
				return num != 106;
			}
			return false;
		}
		return false;
	}

	private bool TryNearby(out Vector3 position)
	{
		position = default;
		if (standingClearance != null && GameRoot.Inst != null && MayLeavePosition())
		{
			return standingClearance.TryNearby(1f / ScaleFactor, IgnoredMouth, out position);
		}
		return false;
	}

	internal bool CanStandWhileSmall()
	{
		if (small)
		{
			return CanFitStanding(SmallScale);
		}
		return true;
	}

	private bool CanFitStanding(float factor)
	{
		if (standingClearance == null || role.NetData.MountingPointNet.MountingUID != 0L)
		{
			return false;
		}
		return standingClearance.TryFit(factor / ScaleFactor, IgnoredMouth);
	}

	private void SetSize(bool shrink, bool transition)
	{
		if (!(root == null) && small != shrink)
		{
			CameraComponent component = base.owner.GetComponent<CameraComponent>();
			Transform transform = component?.VirtualCamera?.Follow;
			Vector3 oldEyePosition = ((transform != null) ? transform.position : Vector3.zero);
			small = shrink;
			root.localScale = DetachedScale;
			base.owner.GetComponent<InputComponent>()?.OnBodySizeChanged(ScaleFactor);
			if (!shrink & transition)
			{
				base.owner.GetComponent<StudentCrawlComponent>()?.RefreshDeferredStanding();
			}
			Physics.SyncTransforms();
			component?.OnPlayerSizeChanged(ScaleFactor, transform, oldEyePosition, transition);
			if (transition && standingClearance != null)
			{
				ShrinkPotionPulse.Play(root, standingClearance.Height * Mathf.Abs(root.lossyScale.y) / ScaleFactor, shrink);
			}
		}
	}

	internal void ReapplyMountedSize()
	{
		if (small && root != null)
		{
			root.localScale = DetachedScale;
		}
	}

	public override void OnResetData()
	{
		nextCheck = 0.0;
		if (NetRuntime.IsAuthority && EndsAt > 0.0)
		{
			Publish(Math.Min(EndsAt, Math.Max(1E-06, Now)));
		}
	}

	private void Unbind()
	{
		if (small)
		{
			if (root != null)
			{
				root.localScale = normalScale;
			}
			small = false;
			base.owner.GetComponent<InputComponent>()?.OnBodySizeChanged(1f);
			base.owner.GetComponent<CameraComponent>()?.OnPlayerSizeChanged(1f, null, default, smooth: false);
		}
		root = null;
		standingClearance = null;
		nextCheck = 0.0;
	}

	public override void OnDisBindObj(ObjectModel obj)
	{
		if (root == obj.transform)
		{
			Unbind();
		}
	}

	public override void OnPassive()
	{
		Unbind();
		if (role != null)
		{
			role.NetData.ShrinkPotionEndsAt = 0.0;
		}
		PlayerHudDurationSource.Changed(base.owner);
	}

	public override void OnRecycle()
	{
		OnPassive();
		role = null;
		base.owner = null;
	}
}
