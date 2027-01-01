using System;
using UnityEngine;
using cfg;

public class PhoneComponent : UnitComponent, IStudentItemComponent, IUnitComponent, IComponent, IRecycle, IDisposable
{
	public bool isStartUsing;

	public Item config;

	public bool _ringActive = true;

	private float _ringTimer;

	private const float RingStateCheckInterval = 0.25f;

	private float _ringStateCheckTimer;

	private Transform _phoneLight;

	private bool _lightActive;

	private uint lightRequestID;

	private ulong _drawerUID;

	private ulong _seatPlayerUID;

	public ulong LightHolderUID { get; private set; }

	public override void Init(Unit owner)
	{
		base.Init(owner);
		_drawerUID = owner.GetData<RoleData>().NetData.MountingPointNet.MountingUID;
		Unit unit = (MonoSingletonT<UnitManager>.Instance.GetUnitByUID(_drawerUID)?.GetComponent<DrawerComponent>())?.GetSeatUnit()?.GetComponent<ChairComponent>()?.sitter;
		_seatPlayerUID = ((unit != null && unit.isPlayer) ? unit.UID : 0);
	}

	public override void OnBindObj(ObjectModel obj)
	{
		base.OnBindObj(obj);
		_phoneLight = obj.GetPart(EUnitPartType.Part1);
		_phoneLight.SafeSetActive(_lightActive);
		_ringActive = true;
		_ringTimer = UnityEngine.Random.Range(Tables.TbItem.Get(base.owner.ID).PhoneRingIntervalMin, Tables.TbItem.Get(base.owner.ID).PhoneRingIntervalMax);
		_ringStateCheckTimer = 0f;
		isStartUsing = false;
		config = Tables.TbItem.GetOrDefault(base.owner.ID);
	}

	public void OnItemUseSuccess(Unit user, EStudentItemUseType useType)
	{
		if (config != null && !config.Effect.IsNullOrEmpty())
		{
			MonoSingletonT<ClassroomManager>.Instance.AddTrickCount(user.UID, config.PhoneUseScore);
		}
		base.owner.GetComponent<StudentItemComponent>().ReduceItemDurability();
		PlaySoundRequest request = new PlaySoundRequest
		{
			AudioName = AudioEvents.sfx_PhoneBell_sfx,
			PlaySoundType = EPlaySoundType.OneShoot,
			Position = base.owner.Position,
			UserUID = base.owner.UID,
			IsTrickVoice = true
		};
		MonoSingletonT<AudioManager>.Instance.PlayOneShot(AudioEvents.sfx_PhoneBell_sfx, base.owner.Position, request);
	}

	public void OnItemUsing(Unit user, EStudentItemUseType useType)
	{
	}

	public void OnItemStopUse(Unit user, EStudentItemUseType useType)
	{
		MsgCenter.Broadcast(MsgID.OnHoldStateChanged, argument0: false, 0f);
	}

	public void OnItemStartUse(Unit user, EStudentItemUseType useType)
	{
	}

	public void OnItemBeHeld(Unit user)
	{
		SyncLight(user, active: true);
		user?.GetComponent<AnimationComponent>()?.PlayAnimSync("TakePhone", ESyncAnimType.Bool, "true");
	}

	public void OnStopHeld(Unit user)
	{
		SyncLight(user, active: false);
		user?.GetComponent<AnimationComponent>()?.PlayAnimSync("TakePhone", ESyncAnimType.Bool, "false");
	}

	public override void OnFixedUpdate(float iDt)
	{
		base.OnFixedUpdate(iDt);
		if (!base.IsActive || !NetRuntime.IsServer || !_ringActive || base.owner?.model == null || MonoSingletonT<ClassroomManager>.Instance.curState != EClassroomState.Classing)
		{
			return;
		}
		_ringTimer -= iDt;
		_ringStateCheckTimer -= iDt;
		if (_ringStateCheckTimer <= 0f || _ringTimer <= 0f)
		{
			_ringStateCheckTimer = 0.25f;
			if (ShouldStopRinging())
			{
				_ringActive = false;
				_ringTimer = 0f;
				_ringStateCheckTimer = 0f;
				return;
			}
		}
		if (!(_ringTimer > 0f))
		{
			_ringTimer = UnityEngine.Random.Range(Tables.TbItem.Get(base.owner.ID).PhoneRingIntervalMin, Tables.TbItem.Get(base.owner.ID).PhoneRingIntervalMax);
			PlaySoundRequest request = new PlaySoundRequest
			{
				AudioName = AudioEvents.sfx_PhoneBell_sfx,
				PlaySoundType = EPlaySoundType.OneShoot,
				Position = base.owner.Position,
				UserUID = base.owner.UID,
				IsTrickVoice = true
			};
			MonoSingletonT<AudioManager>.Instance.PlayOneShot(AudioEvents.sfx_PhoneBell_sfx, base.owner.Position, request);
		}
	}

	private bool ShouldStopRinging()
	{
		MountingPointDataNet mountingPointNet = base.owner.GetData<RoleData>().NetData.MountingPointNet;
		if (!mountingPointNet.HaveValue || mountingPointNet.MountingUID == 0L)
		{
			return true;
		}
		DrawerComponent drawerComponent = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(_drawerUID)?.GetComponent<DrawerComponent>();
		ChairComponent chairComponent = drawerComponent?.GetSeatUnit()?.GetComponent<ChairComponent>();
		Unit unit = drawerComponent?.DrawerOccupant;
		if (_seatPlayerUID == 0L && unit != null && unit.isPlayer)
		{
			_seatPlayerUID = unit.UID;
		}
		if (_seatPlayerUID == 0L)
		{
			return false;
		}
		Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(_seatPlayerUID);
		bool num;
		if (drawerComponent == null || !drawerComponent.IsBedDrawer)
		{
			if (chairComponent != null)
			{
				num = chairComponent.isSitted;
				goto IL_00cb;
			}
		}
		else if (unit != null)
		{
			num = unit.IsOnBed;
			goto IL_00cb;
		}
		goto IL_00df;
		IL_00df:
		return true;
		IL_00cb:
		if (num && unitByUID != null && unitByUID.isActived && unit == unitByUID)
		{
			MountingPointDataNet mountingPointNet2 = unitByUID.GetData<RoleData>().NetData.MountingPointNet;
			Unit unitByUID2 = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(mountingPointNet2.MountingUID);
			if (mountingPointNet2.HaveValue)
			{
				if (unitByUID2 == null || !unitByUID2.IsTeacher)
				{
					return unitByUID2?.GetComponent<PunishPillarComponent>() != null;
				}
				return true;
			}
			return false;
		}
		goto IL_00df;
	}

	private void SyncLight(Unit user, bool active)
	{
		if (user == null || base.owner == null)
		{
			return;
		}
		if (NetRuntime.IsServer)
		{
			ApplyLightState(active, user.UID);
			MonoSingletonT<RoomManager>.Instance.BroadcastToAllExceptHost(new PhoneLightStateResponse_S2C
			{
				UnitUID = base.owner.UID,
				HolderUID = user.UID,
				Active = active
			});
		}
		else if (user.isLocalPlayer)
		{
			if (++lightRequestID == 0)
			{
				lightRequestID++;
			}
			ApplyLightState(active, user.UID);
			MonoSingletonT<RoomManager>.Instance.SendToServer(new PhoneLightStateRequest_C2S
			{
				UnitUID = base.owner.UID,
				HolderUID = user.UID,
				RequestID = lightRequestID,
				Active = active
			});
		}
	}

	internal void ApplyLightState(PhoneLightStateResponse_S2C response)
	{
		if (response.RequesterUID != MonoSingletonT<UnitManager>.Instance.localPlayerUID || response.RequestID == lightRequestID)
		{
			ApplyLightState(response.Active, response.HolderUID);
		}
	}

	public void ApplyLightState(bool active, ulong holderUID)
	{
		_lightActive = active;
		LightHolderUID = (active ? holderUID : 0);
		_phoneLight.SafeSetActive(active);
	}

	public override void OnDisBindObj(ObjectModel obj)
	{
		base.OnDisBindObj(obj);
		_phoneLight.SafeSetActive(active: false);
		_phoneLight = null;
	}

	public override void OnRecycle()
	{
		base.OnRecycle();
		ApplyLightState(active: false, 0uL);
		_phoneLight = null;
		_drawerUID = 0uL;
		_seatPlayerUID = 0uL;
		_ringActive = false;
		_ringTimer = 0f;
		_ringStateCheckTimer = 0f;
		isStartUsing = false;
		config = null;
		base.owner = null;
	}

	public override void OnPassive()
	{
		base.OnPassive();
		ApplyLightState(active: false, 0uL);
		_ringActive = false;
		_ringTimer = 0f;
		_ringStateCheckTimer = 0f;
	}
}
