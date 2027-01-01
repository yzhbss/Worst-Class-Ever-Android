using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using UnityEngine;

public class ToiletDoorComponent : UnitComponent, IInterectComponent, IUnitComponent, IComponent, IRecycle, IDisposable
{
	private ToiletDoorConfig config;

	private ToiletConfig toiletConfig;

	private Transform occupancySign;

	private Transform occupiedSignPoint;

	private Transform vacantSignPoint;

	private float occupancySignProgress;

	private bool moving;

	private bool signMoving;

	private bool occupied;

	private bool awaitingToilet;

	private float nextToiletLookup;

	internal override bool ShouldRunUpdate
	{
		get
		{
			if (!moving && !signMoving)
			{
				if (awaitingToilet)
				{
					return Time.unscaledTime >= nextToiletLookup;
				}
				return false;
			}
			return true;
		}
	}

	internal bool Ready
	{
		get
		{
			if (base.IsActive && config != null && config.isActiveAndEnabled)
			{
				return config.pivot != null;
			}
			return false;
		}
	}

	public Transform OutsidePoint
	{
		get
		{
			if (!(config != null))
			{
				return null;
			}
			return config.doorOutPos;
		}
	}

	public Transform EntryPoint
	{
		get
		{
			if (!(config != null))
			{
				return null;
			}
			return config.doorEnterPos;
		}
	}

	public bool IsOpen => base.owner.GetData<RoleData>().NetData.ToiletDoorOpen;

	internal uint OpenCycle { get; private set; }

	public bool IsPassable
	{
		get
		{
			if (config != null && config.pivot != null && IsOpen)
			{
				return Quaternion.Angle(config.pivot.localRotation, TargetRotation) < 5f;
			}
			return false;
		}
	}

	private Quaternion TargetRotation => Quaternion.Euler(config.closedEuler) * Quaternion.Euler(0f, IsOpen ? config.openAngle : 0f, 0f);

	public override void OnActive()
	{
		base.OnActive();
		InitializeDoorState();
		MsgCenter.Register<EClassroomState>(301, OnClassroomStateChanged);
	}

	public override void OnPassive()
	{
		MsgCenter.UnRegister(301, this);
		base.OnPassive();
	}

	private void OnClassroomStateChanged(EClassroomState state)
	{
		if ((state == EClassroomState.Prepare || state == EClassroomState.Classing) && base.owner != null && base.owner.isActived && MonoSingletonT<NetManager>.Instance.IsHost())
		{
			SetOpenOnServer(state == EClassroomState.Prepare);
		}
	}

	private void InitializeDoorState()
	{
		RoleData data = base.owner.GetData<RoleData>();
		if (!data.NetData.ToiletDoorInitialized)
		{
			data.NetData.ToiletDoorOpen = !MonoSingletonT<ClassroomManager>.IsSingletonActive() || MonoSingletonT<ClassroomManager>.Instance.curState != EClassroomState.Classing;
			data.NetData.ToiletDoorInitialized = true;
		}
	}

	public override void OnBindObj(ObjectModel obj)
	{
		config = obj.GetComponent<ToiletDoorConfig>();
		toiletConfig = obj.GetComponentInParent<ToiletConfig>();
		occupancySign = obj.GetPart(EUnitPartType.Part1);
		occupiedSignPoint = obj.GetPart(EUnitPartType.Part2);
		vacantSignPoint = obj.GetPart(EUnitPartType.Part3);
		base.owner.GetComponent<SyncTransformComponet>()?.SetBlockSyncEnt(isStop: true);
		if (config != null && config.pivot != null)
		{
			config.pivot.localRotation = TargetRotation;
		}
		moving = (signMoving = (occupied = (awaitingToilet = false)));
		ReadOccupant();
		RefreshOccupancySign(0f, immediate: true);
	}

	public void ApplyOpen(bool open, bool sound)
	{
		bool flag = IsOpen != open;
		moving |= flag;
		if (flag & open)
		{
			OpenCycle++;
		}
		base.owner.GetData<RoleData>().NetData.ToiletDoorOpen = open;
		base.owner.GetData<RoleData>().NetData.ToiletDoorInitialized = true;
		if ((flag & sound) && base.owner.transform != null)
		{
			MonoSingletonT<AudioManager>.Instance.PlayOneShot(open ? AudioEvents.sfx_DoorOpen_sfx : AudioEvents.sfx_DoorClose_sfx, base.owner.Position);
		}
	}

	public void SetOpenOnServer(bool open)
	{
		if (MonoSingletonT<NetManager>.Instance.IsHost() && IsOpen != open)
		{
			ApplyOpen(open, sound: true);
			MonoSingletonT<RoomManager>.Instance.BroadcastToAllExceptHost(new ToiletState_S2C
			{
				unitUID = base.owner.UID,
				operation = ToiletOperation.Door,
				value = open
			});
		}
	}

	public override void OnUpdate(float dt)
	{
		if (awaitingToilet && Time.unscaledTime >= nextToiletLookup)
		{
			ReadOccupant();
		}
		if (moving && config != null && config.pivot != null)
		{
			Quaternion targetRotation = TargetRotation;
			Quaternion localRotation = config.pivot.localRotation;
			float num = Mathf.Max(1f, ConfigManager.LevelInteractionSetting.toiletDoorRotationSpeed) * dt;
			moving = Quaternion.Angle(localRotation, targetRotation) > num;
			config.pivot.localRotation = (moving ? Quaternion.RotateTowards(localRotation, targetRotation, num) : targetRotation);
		}
		RefreshOccupancySign(dt);
	}

	internal void OnToiletUnavailable()
	{
		if (!(toiletConfig == null))
		{
			occupied = false;
			signMoving = (awaitingToilet = true);
			nextToiletLookup = Time.unscaledTime + 0.2f;
		}
	}

	internal void ReadOccupant()
	{
		if (!(toiletConfig == null))
		{
			Unit toiletUnit = toiletConfig.GetToiletUnit();
			awaitingToilet = toiletUnit == null || !toiletUnit.isActived;
			nextToiletLookup = Time.unscaledTime + 0.2f;
			occupied = !awaitingToilet && toiletUnit.GetData<RoleData>().NetData.ToiletSitterUID != 0;
			signMoving = true;
		}
	}

	private void RefreshOccupancySign(float dt, bool immediate = false)
	{
		signMoving = false;
		if (!(occupancySign == null) && !(occupiedSignPoint == null) && !(vacantSignPoint == null) && !(toiletConfig == null) && !(config == null))
		{
			float num = (occupied ? 1f : 0f);
			if (immediate || config.occupancySignMoveDuration <= 0f)
			{
				occupancySignProgress = num;
			}
			else
			{
				occupancySignProgress = Mathf.MoveTowards(occupancySignProgress, num, dt / config.occupancySignMoveDuration);
			}
			signMoving = occupancySignProgress != num;
			Vector3 vector = Vector3.Lerp(vacantSignPoint.position, occupiedSignPoint.position, occupancySignProgress);
			if (occupancySign.position != vector)
			{
				occupancySign.position = vector;
			}
		}
	}

	public void GetInterectShow(ref List<InterectData> interectDatas)
	{
		interectDatas.Clear();
		if (!(config == null) && ToiletInteractionUtility.CanInteract(MonoSingletonT<UnitManager>.Instance.localPlayer, base.owner))
		{
			interectDatas.Add(new InterectData(eCmdType.Interect1, SingletonT<LocalizationMgr>.Instance.GetText(IsOpen ? "Unit_Interact_Close" : "Unit_Interact_Open")));
		}
	}

	public void Interect(eCmdType cmdType, eClickType clickType, float holdTime)
	{
		Unit localPlayer = MonoSingletonT<UnitManager>.Instance.localPlayer;
		if (config != null && cmdType == eCmdType.Interect1 && clickType == eClickType.Down && ToiletInteractionUtility.CanInteract(localPlayer, base.owner))
		{
			ToiletInteractionUtility.Request(base.owner, localPlayer, ToiletOperation.Door);
		}
	}

	public void OnSelect(Unit from, RaycastHit hit)
	{
		SingletonT<UIManager>.Instance.ShowUI(EUIWindowType.Interection, new UIInterectData
		{
			Target = base.owner
		}).Forget();
	}

	public void OnDisSelect()
	{
		SingletonT<UIManager>.Instance.CloseUI(EUIWindowType.Interection);
	}

	public void OnUse(bool use, bool result)
	{
	}

	public override void OnDisBindObj(ObjectModel obj)
	{
		if (config != null && config.pivot != null)
		{
			config.pivot.localRotation = Quaternion.Euler(config.closedEuler);
		}
		if (occupancySign != null && vacantSignPoint != null)
		{
			occupancySign.position = vacantSignPoint.position;
		}
		moving = (signMoving = (awaitingToilet = false));
		config = null;
		toiletConfig = null;
		occupancySign = null;
		occupiedSignPoint = null;
		vacantSignPoint = null;
		occupancySignProgress = 0f;
	}

	public override void OnRecycle()
	{
		MsgCenter.UnRegister(301, this);
		config = null;
		toiletConfig = null;
		occupancySign = null;
		occupiedSignPoint = null;
		vacantSignPoint = null;
		occupancySignProgress = 0f;
		base.owner = null;
		base.OnRecycle();
	}
}
