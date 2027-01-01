using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using UnityEngine;

public sealed class LightSwitchComponent : UnitComponent, IInterectComponent, IUnitComponent, IComponent, IRecycle, IDisposable
{
	public const int UnitID = 3022;

	private LightSwitchConfig config;

	private Collider[] colliders;

	private bool holding;

	private bool consumed;

	private float heldTime;

	private uint holdVersion;

	private bool holdTarget;

	private Animator switchAnimator;

	private bool hasVisualState;

	private uint visualVersion;

	private bool visualOn;

	private float nextIdleRefresh;

	public LightGroupComponent Group
	{
		get
		{
			ObjectModel objectModel = ((config?.lightGroup != null) ? config.lightGroup.GetComponent<ObjectModel>() : null);
			if (!(objectModel == null))
			{
				return MonoSingletonT<UnitManager>.Instance.GetUnitByUID(objectModel.UID)?.GetComponent<LightGroupComponent>();
			}
			return null;
		}
	}

	public bool IsOn => Group?.IsOn ?? false;

	public uint Version => Group?.Version ?? 0;

	public bool Ready
	{
		get
		{
			if (base.IsActive && config != null && config.isActiveAndEnabled)
			{
				return Group?.Ready ?? false;
			}
			return false;
		}
	}

	public override void OnActive()
	{
		nextIdleRefresh = 0f;
		holding = (consumed = (hasVisualState = false));
		switchAnimator = null;
		heldTime = 0f;
		config = null;
		colliders = null;
		switchAnimator = null;
		hasVisualState = false;
	}

	public override void OnBindObj(ObjectModel obj)
	{
		nextIdleRefresh = 0f;
		config = obj.GetComponent<LightSwitchConfig>();
		switchAnimator = obj.GetComponentInChildren<Animator>(includeInactive: true);
		hasVisualState = false;
		colliders = obj.GetComponentsInChildren<Collider>(includeInactive: true);
	}

	public bool CanSelect(Unit player)
	{
		Group?.EnsureStateRequested();
		if (Ready && (NetRuntime.IsServer || Group.ReceivedState) && player != null && player.isPlayer && player.isActived && !player.IsDead && !player.IsStun && !player.IsBeControlled() && !player.BedBlocksItems && (player.IsTeacher || player.IsStudent) && player.CurState() != 102)
		{
			return player.CurState() != 103;
		}
		return false;
	}

	public void GetInterectShow(ref List<InterectData> data)
	{
		data.Clear();
		if (CanSelect(MonoSingletonT<UnitManager>.Instance.localPlayer))
		{
			data.Add(new InterectData(eCmdType.Interect1, SingletonT<LocalizationMgr>.Instance.GetText(IsOn ? "Unit_Light_Off" : "Unit_Light_On"), hold: false, holdCheck: true));
		}
	}

	public void Interect(eCmdType command, eClickType click, float holdTime)
	{
		if (command != eCmdType.Interect1)
		{
			return;
		}
		switch (click)
		{
		case eClickType.Release:
			CancelHolding();
			consumed = false;
			break;
		case eClickType.Down:
			if (!consumed && CanSelect(MonoSingletonT<UnitManager>.Instance.localPlayer))
			{
				RefreshPresentation(Group);
				holding = true;
				heldTime = 0f;
				holdVersion = Version;
				holdTarget = !IsOn;
			}
			break;
		}
	}

	public override void OnUpdate(float dt)
	{
		if (!holding && Time.unscaledTime < nextIdleRefresh)
		{
			return;
		}
		nextIdleRefresh = Time.unscaledTime + 0.1f;
		LightGroupComponent lightGroupComponent = Group;
		if (config == null || !config.isActiveAndEnabled || lightGroupComponent == null || !lightGroupComponent.Ready)
		{
			CancelHolding();
			return;
		}
		RefreshPresentation(lightGroupComponent);
		if (!holding)
		{
			return;
		}
		Unit localPlayer = MonoSingletonT<UnitManager>.Instance.localPlayer;
		if (!CanSelect(localPlayer) || Version != holdVersion || !Application.isFocused || localPlayer.GetComponent<TargetComponent>()?.curSelectTarget != base.owner || MonoSingletonT<InputManager>.Instance.FrozedAllInput || MonoSingletonT<InputManager>.Instance.FrozedPlayerInput || MonoSingletonT<InputManager>.Instance.FrozedAllWithoutBase)
		{
			CancelHolding();
			return;
		}
		heldTime += Mathf.Max(0f, dt);
		float num = Mathf.Max(0.1f, ConfigManager.LevelInteractionSetting.lightSwitchHoldDuration);
		MsgCenter.Broadcast(MsgID.OnHoldStateChanged, argument0: true, Mathf.Clamp01(heldTime / num));
		if (heldTime < num)
		{
			return;
		}
		consumed = true;
		CancelHolding();
		if (MonoSingletonT<TargetManager>.Instance.SearchInterectTarget(out var hit) == base.owner)
		{
			LightGroupRequest_C2S lightGroupRequest_C2S = new LightGroupRequest_C2S
			{
				unitUID = base.owner.UID,
				expectedVersion = holdVersion,
				isOn = holdTarget,
				hitPoint = hit.point
			};
			if (NetRuntime.IsServer)
			{
				TrySetState(localPlayer, lightGroupRequest_C2S);
			}
			else
			{
				MonoSingletonT<RoomManager>.Instance.SendToServer(lightGroupRequest_C2S);
			}
		}
	}

	public bool TrySetState(Unit player, LightGroupRequest_C2S request)
	{
		if (player == null || player.IsControllingRemoteDevice || !NetRuntime.IsServer || !CanSelect(player) || request.expectedVersion != Version || request.unitUID != base.owner.UID || request.isOn == IsOn)
		{
			return false;
		}
		float interactionDistance = ConfigManager.LevelInteractionSetting.GetInteractionDistance(player);
		Vector3 vector = request.hitPoint - player.Position;
		vector.y = 0f;
		if (!(vector.sqrMagnitude <= interactionDistance * interactionDistance))
		{
			return false;
		}
		bool flag = false;
		Collider[] array = colliders;
		foreach (Collider collider in array)
		{
			if (collider != null && collider.enabled && collider.gameObject.activeInHierarchy && (collider.ClosestPoint(request.hitPoint) - request.hitPoint).sqrMagnitude <= 0.04f)
			{
				flag = true;
				break;
			}
		}
		if (flag)
		{
			return CommitState(request.expectedVersion, request.isOn);
		}
		return false;
	}

	internal void CommitDroneState(Unit player, ulong groupUID, uint expectedVersion, bool isOn)
	{
		if (NetRuntime.IsServer && CanSelect(player) && Group.owner.UID == groupUID)
		{
			CommitState(expectedVersion, isOn);
		}
	}

	private bool CommitState(uint expectedVersion, bool isOn)
	{
		if (!Group.TrySetState(expectedVersion, isOn))
		{
			return false;
		}
		PlaySoundRequest request = new PlaySoundRequest
		{
			AudioName = AudioEvents.sfx_lightSwitch_sfx,
			PlaySoundType = EPlaySoundType.OneShoot,
			Position = base.owner.Position,
			UserUID = base.owner.UID
		};
		MonoSingletonT<AudioManager>.Instance.PlayOneShot(request.AudioName, request.Position, request);
		return true;
	}

	private void RefreshPresentation(LightGroupComponent group)
	{
		if (group == null || (!NetRuntime.IsServer && !group.ReceivedState) || (hasVisualState && visualVersion == group.Version && visualOn == group.IsOn))
		{
			return;
		}
		bool flag = !hasVisualState;
		visualVersion = group.Version;
		visualOn = group.IsOn;
		hasVisualState = true;
		CancelHolding();
		if (switchAnimator != null && switchAnimator.runtimeAnimatorController != null)
		{
			switchAnimator.SetBool("IsOn", visualOn);
			if (flag)
			{
				switchAnimator.Play(visualOn ? "Opened" : "Closed", 0, 1f);
				switchAnimator.Update(0f);
			}
		}
		(SingletonT<UIManager>.Instance.GetOpenUI(EUIWindowType.Interection) as UIInterectionView)?.RefreshInterect(base.owner);
	}

	private void CancelHolding()
	{
		if (holding)
		{
			MsgCenter.Broadcast(MsgID.OnHoldStateChanged, argument0: false, 0f);
		}
		holding = false;
		heldTime = 0f;
	}

	public override void OnDisBindObj(ObjectModel obj)
	{
		CancelHolding();
		config = null;
		colliders = null;
		switchAnimator = null;
		hasVisualState = false;
	}

	public override void OnPassive()
	{
		CancelHolding();
		config = null;
		colliders = null;
		switchAnimator = null;
		hasVisualState = false;
	}

	public void OnSelect(Unit from, RaycastHit hit)
	{
		if (!SingletonT<UIManager>.Instance.IsUIOpen(EUIWindowType.Interection))
		{
			SingletonT<UIManager>.Instance.ShowUI(EUIWindowType.Interection, new UIInterectData
			{
				Target = base.owner
			}).Forget();
		}
	}

	public void OnDisSelect()
	{
		CancelHolding();
		consumed = false;
		if (SingletonT<UIManager>.Instance.IsUIOpen(EUIWindowType.Interection))
		{
			SingletonT<UIManager>.Instance.CloseUI(EUIWindowType.Interection);
		}
	}

	public void OnUse(bool use, bool result)
	{
	}
}
