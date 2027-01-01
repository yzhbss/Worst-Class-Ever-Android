using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using Mirror;
using UnityEngine;

public sealed class CampusRetractableGateComponent : UnitComponent, IInterectComponent, IUnitComponent, IComponent, IRecycle, IDisposable
{
	private const float SwitchHoldSeconds = 1.5f;

	private static readonly int ObstructionMask = LayerMask.GetMask("Wall", "Door", "Obstacle");

	private CampusRetractableGateConfig config;

	private CampusGateState_S2C state;

	private bool receivedState;

	private bool moving;

	private readonly CampusAudioLoop motor = new CampusAudioLoop(AudioEvents.sfx_ChagangGateMove_sfx);

	private bool selected;

	private double? switchHoldStarted;

	private float openingProgress;

	private float lastNavigationOpening;

	private int navigationSteps;

	private float nextQueryTime;

	private ulong npcUsingSwitch;

	private uint npcReservationRevision;

	private uint npcOpenedRevision;

	internal bool Ready
	{
		get
		{
			if (base.IsActive && config != null)
			{
				return config.isActiveAndEnabled;
			}
			return false;
		}
	}

	internal bool IsOpen
	{
		get
		{
			if (state.open)
			{
				return !moving;
			}
			return false;
		}
	}

	internal override bool ShouldRunUpdate
	{
		get
		{
			if (!switchHoldStarted.HasValue)
			{
				if (Ready)
				{
					if (!moving)
					{
						if (!receivedState && NetRuntime.IsClientOnly)
						{
							return Time.unscaledTime >= nextQueryTime;
						}
						return false;
					}
					return true;
				}
				return false;
			}
			return true;
		}
	}

	public override void OnBindObj(ObjectModel obj)
	{
		config = obj.GetComponent<CampusGateLayoutConfig>()?.retractableGate;
		if (!(config == null))
		{
			navigationSteps = 0;
			RefreshPose();
			config.SetSwitch(state.open);
		}
	}

	public override void OnPassive()
	{
		CancelSwitchHold();
		motor.Stop();
	}

	public override void OnDisBindObj(ObjectModel obj)
	{
		CancelSwitchHold();
		motor.Stop();
		if (config != null)
		{
			config.SetOpening(0f);
			config.SetSwitch(opening: false);
		}
		config = null;
		moving = false;
		openingProgress = 0f;
		npcUsingSwitch = 0uL;
		npcReservationRevision = 0u;
		npcOpenedRevision = 0u;
	}

	public override void OnRecycle()
	{
		CancelSwitchHold();
		motor.Stop();
		config = null;
		state = default;
		receivedState = (moving = (selected = false));
		openingProgress = 0f;
		nextQueryTime = 0f;
		npcUsingSwitch = 0uL;
		npcReservationRevision = 0u;
		npcOpenedRevision = 0u;
		base.owner = null;
	}

	public override void OnUpdate(float dt)
	{
		if (!Ready)
		{
			CancelSwitchHold();
			return;
		}
		if (moving && !UpdateClosingHold(dt) && !state.paused)
		{
			RefreshPose();
		}
		double? num = switchHoldStarted;
		if (num.HasValue)
		{
			double valueOrDefault = num.GetValueOrDefault();
			UpdateSwitchHold(valueOrDefault);
		}
		if (!NetRuntime.IsClientOnly || receivedState || Time.unscaledTime < nextQueryTime)
		{
			return;
		}
		nextQueryTime = Time.unscaledTime + 1f;
		if (NetworkClient.isConnected)
		{
			NetworkConnectionToServer connection = NetworkClient.connection;
			if (connection != null && connection.isAuthenticated)
			{
				MonoSingletonT<RoomManager>.Instance.SendToServer(new CampusGateQuery_C2S
				{
					layoutUID = base.owner.UID
				});
			}
		}
	}

	internal CampusGateState_S2C CreateState()
	{
		CampusGateState_S2C result = state;
		result.layoutUID = base.owner.UID;
		return result;
	}

	internal void ApplyState(CampusGateState_S2C snapshot)
	{
		if (!receivedState || snapshot.revision > state.revision)
		{
			CancelSwitchHold();
			state = snapshot;
			receivedState = true;
			if (config != null)
			{
				RefreshPose();
				config.SetSwitch(state.open);
			}
			if (selected)
			{
				(SingletonT<UIManager>.Instance.GetOpenUI(EUIWindowType.Interection) as UIInterectionView)?.RefreshInterect(base.owner);
			}
		}
	}

	private void RefreshPose()
	{
		openingProgress = state.ProgressAt(NetRuntime.SessionTime, config.TravelDuration);
		moving = openingProgress != (state.open ? 1f : 0f);
		ApplyOpening(openingProgress, moving && !state.paused);
		if (moving && !state.paused && Ready)
		{
			motor.Play(base.owner.UID, config.MovingHeadPosition);
		}
		else
		{
			motor.Stop();
		}
	}

	private void ApplyOpening(float progress, bool inMotion)
	{
		config.SetPhysicalOpening(progress);
		if (navigationSteps == 0)
		{
			navigationSteps = Mathf.Max(1, Mathf.CeilToInt(config.OpenPassageWidth.magnitude / 0.06f));
			lastNavigationOpening = -1f;
		}
		float num = (inMotion ? (Mathf.Floor(progress * (float)navigationSteps) / (float)navigationSteps) : progress);
		if (lastNavigationOpening != num)
		{
			config.SetNavigationOpening(num);
			lastNavigationOpening = num;
		}
	}

	private bool UpdateClosingHold(float dt)
	{
		if (state.open || !NetRuntime.IsServer)
		{
			return false;
		}
		double sessionTime = NetRuntime.SessionTime;
		float next = (state.paused ? Mathf.MoveTowards(openingProgress, 0f, Mathf.Max(dt, Time.fixedDeltaTime) / config.TravelDuration) : state.ProgressAt(sessionTime, config.TravelDuration));
		bool flag = config.IsClosingPathOccupied(openingProgress, next);
		if (flag == state.paused)
		{
			return false;
		}
		CampusGateState_S2C snapshot = CreateState();
		snapshot.revision++;
		snapshot.paused = flag;
		snapshot.startedAt = sessionTime;
		snapshot.startProgress = openingProgress;
		CommitState(snapshot);
		return true;
	}

	private bool CanOperate(Unit actor)
	{
		if (Ready && actor != null && actor.isActived && (actor.IsTeacher || actor.IsStudent) && !actor.IsDead && !actor.IsStun && !actor.IsInBackrooms)
		{
			return !actor.BodyActionsBlocked;
		}
		return false;
	}

	internal bool CanSelect(Unit player)
	{
		if (NetRuntime.IsServer || receivedState)
		{
			return CanOperate(player);
		}
		return false;
	}

	internal bool IsSwitch(Collider hit)
	{
		if (config != null)
		{
			return hit == config.SwitchCollider;
		}
		return false;
	}

	internal bool CanReach(Unit actor, Vector3 point, bool checkObstruction = true)
	{
		Vector3 position = actor.Position;
		Transform partRoot = actor.GetPartRoot(EUnitPartType.RayCheckPos);
		Vector3 start = ((partRoot != null) ? partRoot.position : (position + Vector3.up));
		Vector3 vector = point - position;
		vector.y = point.y - Mathf.Clamp(point.y, Mathf.Min(position.y, start.y), Mathf.Max(position.y, start.y));
		float interactionDistance = ConfigManager.LevelInteractionSetting.GetInteractionDistance(actor);
		if (vector.sqrMagnitude <= interactionDistance * interactionDistance)
		{
			if (checkObstruction)
			{
				return !Physics.Linecast(start, point, ObstructionMask, QueryTriggerInteraction.Ignore);
			}
			return true;
		}
		return false;
	}

	internal bool TrySetOpen(Unit actor, bool open, uint expectedRevision, Vector3 point)
	{
		if (!NetRuntime.IsServer || !CanOperate(actor) || state.revision != expectedRevision || state.open == open || !((config.SwitchCollider.ClosestPoint(point) - point).sqrMagnitude <= 0.0025f) || !CanReach(actor, point, !actor.isPlayer))
		{
			return false;
		}
		double sessionTime = NetRuntime.SessionTime;
		CampusGateState_S2C snapshot = new CampusGateState_S2C
		{
			layoutUID = base.owner.UID,
			revision = state.revision + 1,
			open = open,
			startedAt = sessionTime,
			startProgress = openingProgress
		};
		CommitState(snapshot);
		return true;
	}

	private void CommitState(CampusGateState_S2C snapshot)
	{
		ApplyState(snapshot);
		MonoSingletonT<RoomManager>.Instance.BroadcastToAllExceptHost(snapshot);
	}

	internal Vector3 NpcApproach(bool inside)
	{
		return config.NpcApproach(inside);
	}

	internal bool IsInsideCampus(Vector3 position)
	{
		return config.transform.InverseTransformPoint(position).x >= 0.8f;
	}

	internal Vector3 OpenPassage(ulong uid)
	{
		Vector3 result = config.MovingHeadPosition + config.OpenPassageWidth * (0.32f + (float)(uid % 5) * 0.09f) + config.transform.right * 0.9f;
		result.y = config.NpcApproach(inside: true).y;
		return result;
	}

	internal bool TryReserveNpcPassage(Unit student)
	{
		if (!NetRuntime.IsServer || !CanOperate(student) || npcUsingSwitch != 0L || state.open || moving || student.UnitSubType != EUnitSubType.Student_NPC || config.transform.InverseTransformPoint(student.Position).x >= 0f)
		{
			return false;
		}
		npcUsingSwitch = student.UID;
		npcReservationRevision = state.revision;
		npcOpenedRevision = 0u;
		return true;
	}

	internal bool HasNpcSwitchReservation(Unit student)
	{
		if (npcUsingSwitch == student.UID)
		{
			return state.revision == (state.open ? npcOpenedRevision : npcReservationRevision);
		}
		return false;
	}

	internal bool TryOpenForNpc(Unit student)
	{
		if (state.open || !HasNpcSwitchReservation(student))
		{
			return false;
		}
		Vector3 point = config.SwitchCollider.ClosestPoint(student.Position + Vector3.up);
		if (!TrySetOpen(student, open: true, state.revision, point))
		{
			return false;
		}
		npcOpenedRevision = state.revision;
		return true;
	}

	internal void ReleaseNpcPassage(Unit student, bool crossed)
	{
		if (npcUsingSwitch == student.UID)
		{
			npcUsingSwitch = 0uL;
			npcReservationRevision = 0u;
			if (crossed && Ready && state.open && state.revision == npcOpenedRevision)
			{
				Vector3 point = config.SwitchCollider.ClosestPoint(student.Position + Vector3.up);
				TrySetOpen(student, open: false, state.revision, point);
			}
			npcOpenedRevision = 0u;
		}
	}

	public void GetInterectShow(ref List<InterectData> data)
	{
		data.Clear();
		if (CanSelect(MonoSingletonT<UnitManager>.Instance.localPlayer))
		{
			string key = (state.open ? "Unit_Interact_Close" : "Unit_Interact_Open");
			data.Add(new InterectData(eCmdType.Interect1, SingletonT<LocalizationMgr>.Instance.GetText(key), hold: false, holdCheck: false, 0f, SingletonT<LocalizationMgr>.Instance.GetText("Item_ShortChut_Press")));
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
			CancelSwitchHold();
			break;
		case eClickType.Down:
		{
			if (!switchHoldStarted.HasValue && selected && MonoSingletonT<TargetManager>.Instance.SearchInterectTarget(out var hit) == base.owner && IsSwitch(hit.collider))
			{
				switchHoldStarted = Time.timeAsDouble;
				MsgCenter.Broadcast(MsgID.OnHoldStateChanged, argument0: true, 0f);
			}
			break;
		}
		}
	}

	private void CancelSwitchHold()
	{
		if (switchHoldStarted.HasValue)
		{
			switchHoldStarted = null;
			MsgCenter.Broadcast(MsgID.OnHoldStateChanged, argument0: false, 0f);
		}
	}

	private void UpdateSwitchHold(double started)
	{
		Unit localPlayer = MonoSingletonT<UnitManager>.Instance.localPlayer;
		if (!CanSelect(localPlayer) || localPlayer.GetComponent<TargetComponent>()?.curSelectTarget != base.owner || !MonoSingletonT<InputManager>.Instance.IsUseActionPressed(eCmdType.Interect1) || MonoSingletonT<InputManager>.Instance.FrozedAllWithoutBase)
		{
			CancelSwitchHold();
			return;
		}
		double num = Time.timeAsDouble - started;
		if (num < 1.5)
		{
			MsgCenter.Broadcast(MsgID.OnHoldStateChanged, argument0: true, (float)(num / 1.5));
			return;
		}
		CancelSwitchHold();
		if (MonoSingletonT<TargetManager>.Instance.SearchInterectTarget(out var hit) == base.owner && IsSwitch(hit.collider))
		{
			if (NetRuntime.IsServer)
			{
				TrySetOpen(localPlayer, !state.open, state.revision, hit.point);
				return;
			}
			MonoSingletonT<RoomManager>.Instance.SendToServer(new CampusGateSet_C2S
			{
				layoutUID = base.owner.UID,
				revision = state.revision,
				open = !state.open,
				hitPoint = hit.point
			});
		}
	}

	public void OnSelect(Unit from, RaycastHit hit)
	{
		selected = true;
		base.owner.model.SelectPart(config.SwitchCollider.transform);
		SingletonT<UIManager>.Instance.ShowUI(EUIWindowType.Interection, new UIInterectData
		{
			Target = base.owner
		}).Forget();
	}

	public void OnDisSelect()
	{
		CancelSwitchHold();
		selected = false;
		SingletonT<UIManager>.Instance.CloseUI(EUIWindowType.Interection);
	}

	public void OnUse(bool use, bool result)
	{
	}
}
