using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using Mirror;
using UnityEngine;

public sealed class RadioBroadcastComponent : UnitComponent, IInterectComponent, IUnitComponent, IComponent, IRecycle, IDisposable, IClassroomMechanism
{
	private Renderer[] renderers;

	private readonly MechanismAvailabilityPulse availabilityPulse = new MechanismAvailabilityPulse();

	private Material appliedMaterial;

	private bool? appliedVisibility;

	private bool visualsDirty;

	private bool previewWasActive;

	private bool lastAuthority;

	private bool receivedState;

	private double nextStateRequestAt;

	public RadioBroadcastConfig Config { get; private set; }

	public RadioBroadcastState State { get; private set; }

	private static bool Authority => NetRuntime.IsAuthority;

	public bool CanPreviewAvailability
	{
		get
		{
			if (base.IsActive && Config != null && Config.isActiveAndEnabled)
			{
				return State != RadioBroadcastState.Active;
			}
			return false;
		}
	}

	public event Action<RadioBroadcastState> StateChanged;

	public void PreviewAvailability()
	{
		availabilityPulse.Preview();
		MarkVisualsDirty();
	}

	private void MarkVisualsDirty()
	{
		visualsDirty = true;
	}

	private void OnUsesChanged(int uses)
	{
		MarkVisualsDirty();
	}

	private void OnPhaseChanged(EClassroomState phase)
	{
		MarkVisualsDirty();
	}

	public override void OnActive()
	{
		Unsubscribe();
		MonoSingletonT<UnitManager>.Instance.PlayerListChanged += MarkVisualsDirty;
		MonoSingletonT<ClassroomManager>.Instance.MechanismUsesChanged += OnUsesChanged;
		TrickVoiceSenseComponent.LocalAbilityChanged += MarkVisualsDirty;
		MsgCenter.Register<EClassroomState>(301, OnPhaseChanged);
		MsgCenter.Register(161, MarkVisualsDirty);
		MarkVisualsDirty();
		receivedState = false;
		nextStateRequestAt = 0.0;
	}

	public override void OnBindObj(ObjectModel obj)
	{
		ReleaseModel();
		Config = obj.GetComponent<RadioBroadcastConfig>();
		if (!(Config == null))
		{
			Config.ActivityChanged += MarkVisualsDirty;
			MarkVisualsDirty();
			availabilityPulse.Bind(Config.transform);
			renderers = Config.GetComponentsInChildren<Renderer>(includeInactive: true);
			State = RadioBroadcastState.Hidden;
			UpdateVisuals();
		}
	}

	public override void OnUpdate(float dt)
	{
		if (!base.IsActive || Config == null)
		{
			return;
		}
		bool authority = Authority;
		if (!authority && !receivedState)
		{
			UnitMessageHandler.RequestMechanismState(base.owner.UID, ref nextStateRequestAt);
		}
		if (visualsDirty || lastAuthority != authority || (previewWasActive && !availabilityPulse.IsPreviewing))
		{
			visualsDirty = false;
			lastAuthority = authority;
			RadioBroadcastState state = State;
			if (authority)
			{
				if (!Config.isActiveAndEnabled || MonoSingletonT<ClassroomManager>.Instance.curState != EClassroomState.Classing)
				{
					SetState(RadioBroadcastState.Hidden);
				}
				else
				{
					RefreshMechanismAvailability();
				}
			}
			if (State == state)
			{
				UpdateVisuals();
			}
		}
		else if (availabilityPulse.IsPlaying)
		{
			availabilityPulse.Update(visible: true);
		}
	}

	public bool CanBeSelectedBy(Unit player)
	{
		if (base.IsActive && Config != null && Config.isActiveAndEnabled && State == RadioBroadcastState.Available && player != null && player.isPlayer && player.IsTeacher && player.isActived && !player.IsDead && player.GetComponent<TrickVoiceSenseComponent>() != null && !player.GetComponent<TrickVoiceSenseComponent>().HasAbility && MonoSingletonT<ClassroomManager>.Instance.curState == EClassroomState.Classing)
		{
			return MonoSingletonT<ClassroomManager>.Instance.CanUseMechanism;
		}
		return false;
	}

	public bool CanActivateBy(Unit player, Vector3 hitPoint)
	{
		if (!Authority || !CanBeSelectedBy(player) || base.owner.transform == null || player.transform == null || !TrickVoiceSenseComponent.IsFinite(hitPoint))
		{
			return false;
		}
		Transform partRoot = player.GetPartRoot(EUnitPartType.HeadPosition);
		Vector3 vector = ((partRoot != null) ? partRoot.position : (player.Position + Vector3.up * 1.6f));
		Vector3 vector2 = hitPoint - vector;
		float magnitude = vector2.magnitude;
		Vector3 vector3 = hitPoint - player.Position;
		vector3.y = 0f;
		if (magnitude < 0.001f || magnitude > ConfigManager.LevelInteractionSetting.rayDistance + 0.5f || vector3.magnitude > ConfigManager.LevelInteractionSetting.teacherDistance + 0.5f)
		{
			return false;
		}
		float num = float.MaxValue;
		Transform transform = null;
		RaycastHit[] array = Physics.RaycastAll(vector, vector2 / magnitude, magnitude + 0.2f, player.IsTeacher ? ConstantDefine.InteractionLayerMask_Teacher : ConstantDefine.InteractionLayerMask_Student, QueryTriggerInteraction.UseGlobal);
		for (int i = 0; i < array.Length; i++)
		{
			RaycastHit raycastHit = array[i];
			if (!raycastHit.collider.transform.IsChildOf(player.transform) && !(raycastHit.distance >= num))
			{
				num = raycastHit.distance;
				transform = raycastHit.collider.transform;
			}
		}
		if (transform != null)
		{
			return transform.IsChildOf(base.owner.transform);
		}
		return false;
	}

	public void ActivateMechanism(Unit teacher)
	{
		if (Authority && State == RadioBroadcastState.Available)
		{
			StartBroadcast(teacher);
		}
	}

	public bool TryDebugActivate(Unit teacher)
	{
		if (NetRuntime.IsServer && CanPreviewAvailability)
		{
			ClassroomManager instance = MonoSingletonT<ClassroomManager>.Instance;
			if ((object)instance != null && instance.curState == EClassroomState.Classing)
			{
				StartBroadcast(teacher);
				return true;
			}
		}
		return false;
	}

	private void StartBroadcast(Unit teacher)
	{
		SetState(RadioBroadcastState.Active);
		TrickVoiceSenseComponent trickVoiceSenseComponent = teacher?.GetComponent<TrickVoiceSenseComponent>();
		if (trickVoiceSenseComponent != null && !trickVoiceSenseComponent.HasAbility)
		{
			trickVoiceSenseComponent.Grant();
		}
	}

	public void RefreshMechanismAvailability()
	{
		if (Authority && base.IsActive && !(Config == null) && State != RadioBroadcastState.Active)
		{
			SetState((Config.isActiveAndEnabled && MonoSingletonT<ClassroomManager>.Instance.curState == EClassroomState.Classing && MonoSingletonT<ClassroomManager>.Instance.CanUseMechanism) ? RadioBroadcastState.Available : RadioBroadcastState.Hidden);
		}
	}

	public void ResetMechanismForRound()
	{
		if (Authority)
		{
			SetState(RadioBroadcastState.Hidden);
		}
	}

	private void SetState(RadioBroadcastState state)
	{
		if (State != state)
		{
			State = state;
			UpdateVisuals();
			if (NetRuntime.IsServer && base.owner != null)
			{
				MonoSingletonT<RoomManager>.Instance.BroadcastToAllExceptHost(CreateStateMessage());
			}
			StateChanged?.Invoke(State);
		}
	}

	private RadioBroadcastState_S2C CreateStateMessage()
	{
		return new RadioBroadcastState_S2C
		{
			unitUID = base.owner.UID,
			state = State
		};
	}

	internal void SendCurrentState(NetworkConnectionToClient connection)
	{
		if (base.IsActive && Config != null && base.owner != null)
		{
			connection.Send(CreateStateMessage());
		}
	}

	public void ApplyNetworkState(RadioBroadcastState_S2C message)
	{
		if (!Authority && base.IsActive && !(Config == null) && base.owner != null && message.unitUID == base.owner.UID)
		{
			receivedState = true;
			SetState(message.state);
		}
	}

	private void UpdateVisuals()
	{
		bool flag = base.IsActive && Config != null && Config.isActiveAndEnabled && State == RadioBroadcastState.Active;
		previewWasActive = availabilityPulse.IsPreviewing;
		bool flag2 = CanBeSelectedBy(MonoSingletonT<UnitManager>.Instance?.localPlayer);
		bool flag3 = (flag | flag2) || (previewWasActive && CanPreviewAvailability);
		availabilityPulse.Update(flag3 && !flag);
		if (renderers != null && appliedVisibility != flag3)
		{
			appliedVisibility = flag3;
			Renderer[] array = renderers;
			foreach (Renderer renderer in array)
			{
				if (renderer != null)
				{
					renderer.forceRenderingOff = !flag3;
				}
			}
		}
		Material material = ((Config == null) ? null : (flag ? Config.originalMaterial : Config.ghostMaterial));
		if (material != null && material != appliedMaterial && Config.rendererList != null)
		{
			foreach (Renderer renderer2 in Config.rendererList)
			{
				if (!(renderer2 == null))
				{
					Material[] sharedMaterials = renderer2.sharedMaterials;
					for (int j = 0; j < sharedMaterials.Length; j++)
					{
						sharedMaterials[j] = material;
					}
					renderer2.sharedMaterials = sharedMaterials;
				}
			}
			appliedMaterial = material;
		}
		TargetComponent targetComponent = MonoSingletonT<UnitManager>.Instance?.localPlayer?.GetComponent<TargetComponent>();
		if (targetComponent != null && targetComponent.curSelectTarget == base.owner && !flag2)
		{
			targetComponent.ClearSelection();
		}
	}

	public void GetInterectShow(ref List<InterectData> data)
	{
		data.Clear();
		if (CanBeSelectedBy(MonoSingletonT<UnitManager>.Instance.localPlayer))
		{
			data.Add(new InterectData(eCmdType.Interect1, SingletonT<LocalizationMgr>.Instance.GetText("Unit_Interact_Enable")));
		}
	}

	public void Interect(eCmdType cmdType, eClickType clickType, float holdTime)
	{
		if (cmdType == eCmdType.Interect1 && clickType == eClickType.Down && CanBeSelectedBy(MonoSingletonT<UnitManager>.Instance.localPlayer) && MonoSingletonT<TargetManager>.Instance.SearchInterectTarget(out var hit) == base.owner)
		{
			ActivateRadioBroadcast_C2S activateRadioBroadcast_C2S = new ActivateRadioBroadcast_C2S
			{
				unitUID = base.owner.UID,
				hitPoint = hit.point
			};
			if (NetRuntime.IsServer)
			{
				NetworkConnectionToClient connectByPlayerUID = MonoSingletonT<RoomManager>.Instance.GetConnectByPlayerUID(MonoSingletonT<UnitManager>.Instance.localPlayerUID);
				MonoSingletonT<RoomManager>.Instance.GetClassroomMessageHandler().OnActivateRadioBroadcast(connectByPlayerUID, activateRadioBroadcast_C2S);
			}
			else if (NetRuntime.IsClientOnly)
			{
				MonoSingletonT<RoomManager>.Instance.SendToServer(activateRadioBroadcast_C2S);
			}
		}
	}

	public void OnSelect(Unit from, RaycastHit hit)
	{
		if (CanBeSelectedBy(from) && !SingletonT<UIManager>.Instance.IsUIOpen(EUIWindowType.Interection))
		{
			SingletonT<UIManager>.Instance.ShowUI(EUIWindowType.Interection, new UIInterectData
			{
				Target = base.owner
			}).Forget();
			MsgCenter.Broadcast(310, argument0: true);
		}
	}

	public void OnDisSelect()
	{
		if (SingletonT<UIManager>.Instance.IsUIOpen(EUIWindowType.Interection))
		{
			SingletonT<UIManager>.Instance.CloseUI(EUIWindowType.Interection);
		}
	}

	public void OnUse(bool use, bool result)
	{
	}

	public override void OnPassive()
	{
		Unsubscribe();
		availabilityPulse.CancelPreview();
		SetState(RadioBroadcastState.Hidden);
		UpdateVisuals();
	}

	private void Unsubscribe()
	{
		if (MonoSingletonT<UnitManager>.IsSingletonActive())
		{
			MonoSingletonT<UnitManager>.Instance.PlayerListChanged -= MarkVisualsDirty;
		}
		if (MonoSingletonT<ClassroomManager>.IsSingletonActive())
		{
			MonoSingletonT<ClassroomManager>.Instance.MechanismUsesChanged -= OnUsesChanged;
		}
		TrickVoiceSenseComponent.LocalAbilityChanged -= MarkVisualsDirty;
		MsgCenter.UnRegister(301, this);
		MsgCenter.UnRegister(161, this);
	}

	public override void OnDisBindObj(ObjectModel obj)
	{
		ReleaseModel();
	}

	public override void OnRecycle()
	{
		Unsubscribe();
		ReleaseModel();
		StateChanged = null;
		base.owner = null;
	}

	private void ReleaseModel()
	{
		SetState(RadioBroadcastState.Hidden);
		if (renderers != null)
		{
			Renderer[] array = renderers;
			foreach (Renderer renderer in array)
			{
				if (renderer != null)
				{
					renderer.forceRenderingOff = true;
				}
			}
		}
		if (Config != null)
		{
			Config.ActivityChanged -= MarkVisualsDirty;
		}
		availabilityPulse.Release();
		appliedVisibility = null;
		previewWasActive = false;
		Config = null;
		renderers = null;
		appliedMaterial = null;
		receivedState = false;
		nextStateRequestAt = 0.0;
	}
}
