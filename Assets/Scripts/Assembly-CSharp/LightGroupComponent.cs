using System.Collections.Generic;
using Mirror;
using UnityEngine;

public sealed class LightGroupComponent : UnitComponent
{
	private static readonly Dictionary<string, LightGroupComponent> roomGroups = new Dictionary<string, LightGroupComponent>();

	private string registeredRoomId;

	public const int UnitID = 3023;

	private LightGroupConfig config;

	private bool initialized;

	private float queryTimer;

	public bool ReceivedState { get; private set; }

	public bool IsOn { get; private set; }

	public uint Version { get; private set; }

	public bool Ready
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

	private bool IsDormitoryGroup
	{
		get
		{
			if (config != null)
			{
				return !string.IsNullOrWhiteSpace(config.roomId);
			}
			return false;
		}
	}

	public static LightGroupComponent FindByRoom(string roomId)
	{
		if (string.IsNullOrWhiteSpace(roomId))
		{
			return null;
		}
		if (!roomGroups.TryGetValue(roomId.Trim(), out var value) || !value.Ready)
		{
			return null;
		}
		return value;
	}

	private void UnregisterRoom()
	{
		if (registeredRoomId != null && roomGroups.TryGetValue(registeredRoomId, out var value) && value == this)
		{
			roomGroups.Remove(registeredRoomId);
		}
		registeredRoomId = null;
	}

	public override void OnActive()
	{
		UnregisterRoom();
		config = null;
		bool flag = (ReceivedState = false);
		initialized = flag;
		Version = 0u;
		IsOn = false;
		queryTimer = 0f;
		MsgCenter.Register<EClassroomState>(301, OnClassroomStateChanged);
	}

	public override void OnBindObj(ObjectModel obj)
	{
		UnregisterRoom();
		config = obj.GetComponent<LightGroupConfig>();
		if (config == null)
		{
			return;
		}
		if (!string.IsNullOrWhiteSpace(config.roomId))
		{
			string text = config.roomId.Trim();
			if (roomGroups.TryGetValue(text, out var value) && value != this)
			{
				Debug.LogError("Duplicate light group roomId: " + text, config);
			}
			else
			{
				registeredRoomId = text;
				roomGroups[text] = this;
			}
		}
		if (!initialized)
		{
			initialized = true;
			IsOn = config.initialOn && (!IsDormitoryGroup || MonoSingletonT<ClassroomManager>.Instance.curState != EClassroomState.Classing);
		}
		ApplyLights();
		queryTimer = 0f;
		EnsureStateRequested();
	}

	public override void OnUpdate(float dt)
	{
		EnsureStateRequested();
	}

	public void EnsureStateRequested()
	{
		if (Ready && !NetRuntime.IsServer && !ReceivedState && NetworkClient.isConnected && NetworkClient.connection != null && NetworkClient.connection.isAuthenticated && !(Time.unscaledTime < queryTimer))
		{
			queryTimer = Time.unscaledTime + 2f;
			MonoSingletonT<RoomManager>.Instance.SendToServer(new LightGroupQuery_C2S
			{
				unitUID = base.owner.UID
			});
		}
	}

	public bool TrySetState(uint expectedVersion, bool isOn)
	{
		if (!NetRuntime.IsServer || !Ready || expectedVersion != Version || isOn == IsOn)
		{
			return false;
		}
		IsOn = isOn;
		Publish();
		return true;
	}

	public LightGroupState_S2C CreateState()
	{
		return new LightGroupState_S2C
		{
			unitUID = base.owner.UID,
			version = Version,
			isOn = IsOn
		};
	}

	private void Publish()
	{
		Version++;
		ApplyLights();
		MonoSingletonT<RoomManager>.Instance.BroadcastToAllExceptHost(CreateState());
	}

	public void ApplyState(LightGroupState_S2C state)
	{
		if (state.unitUID == base.owner.UID && (!initialized || state.version >= Version))
		{
			ReceivedState = (initialized = true);
			Version = state.version;
			IsOn = state.isOn;
			ApplyLights();
		}
	}

	private void ApplyLights()
	{
		if (config?.lights == null)
		{
			return;
		}
		foreach (Light light in config.lights)
		{
			if (light != null)
			{
				light.enabled = IsOn;
			}
		}
	}

	private void OnClassroomStateChanged(EClassroomState state)
	{
		if (state == EClassroomState.BeforeClass)
		{
			OnResetData();
		}
		if (state == EClassroomState.Classing && IsDormitoryGroup)
		{
			TrySetState(Version, isOn: false);
		}
	}

	public override void OnResetData()
	{
		if (NetRuntime.IsServer && Ready)
		{
			IsOn = config.initialOn;
			Publish();
		}
	}

	public override void OnDisBindObj(ObjectModel obj)
	{
		UnregisterRoom();
		config = null;
	}

	public override void OnPassive()
	{
		UnregisterRoom();
		MsgCenter.UnRegister(301, this);
		config = null;
	}
}
