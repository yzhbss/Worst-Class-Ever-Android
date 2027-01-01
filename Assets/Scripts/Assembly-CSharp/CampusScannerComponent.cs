using System;
using System.Collections.Generic;
using FMOD;
using FMOD.Studio;
using Mirror;
using UnityEngine;
using UnityEngine.Rendering;

public sealed class CampusScannerComponent : UnitComponent
{
	private CampusScannerConfig config;

	private CampusZoneScanTimer scanTimer;

	private readonly List<Unit> carriedItems = new List<Unit>();

	private Dictionary<ulong, bool> previous = new Dictionary<ulong, bool>();

	private Dictionary<ulong, bool> current = new Dictionary<ulong, bool>();

	private MaterialPropertyBlock alarmColor;

	private LineRenderer frame;

	private Light beacon;

	private bool? frameBright;

	private readonly CampusAudioLoop notice = new CampusAudioLoop(AudioEvents.sfx_ChagangContrabandNotice_sfx);

	private EventInstance? sound;

	private float startedAt;

	private float endsAt;

	private float flashInterval;

	private Collider[] overlaps = new Collider[16];

	private CampusZoneTrigger trigger;

	private float nextScan;

	private Vector3 center;

	private Vector3 extent;

	private Quaternion rotation;

	internal static readonly int CharacterLayers = LayerMask.GetMask("Player", "PlayerSelf", "HitBox", "HitBox_Self");

	internal override bool ShouldRunFixedUpdate
	{
		get
		{
			if (config != null)
			{
				if (config.isSchoolGate && endsAt == 0f && previous.Count == 0)
				{
					if (NetRuntime.IsServer)
					{
						return MonoSingletonT<ClassroomManager>.Instance.curState == EClassroomState.Classing;
					}
					return false;
				}
				return true;
			}
			return false;
		}
	}

	public override void OnBindObj(ObjectModel obj)
	{
		config = (CampusScannerConfig)obj;
		trigger = (NetRuntime.IsServer ? CampusZoneTrigger.Bind(config.zone) : null);
		nextScan = 0f;
		BoxCollider zone = config.zone;
		if (!(zone == null))
		{
			Transform transform = zone.transform;
			center = transform.TransformPoint(zone.center);
			extent = Vector3.Scale(zone.size, transform.lossyScale) * 0.5f;
			rotation = transform.rotation;
		}
	}

	public override void OnPassive()
	{
		notice.Stop();
		ResetScan();
	}

	private void ResetScan()
	{
		previous.Clear();
		current.Clear();
		carriedItems.Clear();
		nextScan = 0f;
	}

	public override void OnDisBindObj(ObjectModel obj)
	{
		ClearLights();
		notice.Stop();
		EventInstance? eventInstance = sound;
		if (eventInstance.HasValue)
		{
			EventInstance valueOrDefault = eventInstance.GetValueOrDefault();
			if (valueOrDefault.isValid())
			{
				valueOrDefault.stop(STOP_MODE.IMMEDIATE);
			}
		}
		sound = null;
		if (frame != null)
		{
			UnityEngine.Object.Destroy(frame.gameObject);
		}
		frame = null;
		beacon = null;
		trigger = null;
		scanTimer = default;
		config = null;
		ResetScan();
	}

	public override void OnFixedUpdate(float dt)
	{
		if (!config.isSchoolGate)
		{
			if (base.IsActive && config.isActiveAndEnabled && config.zone != null && CampusAudioLoop.AtCampus(MonoSingletonT<UnitManager>.Instance.localPlayer))
			{
				if (notice.NeedsBroadcastUpdate)
				{
					notice.Play(base.owner.UID, center);
				}
			}
			else
			{
				notice.Stop();
			}
		}
		if (endsAt != 0f)
		{
			Tick(Time.time);
		}
		if (!NetRuntime.IsServer || MonoSingletonT<ClassroomManager>.Instance.curState != EClassroomState.Classing)
		{
			ResetScan();
		}
		else if (!(config.zone == null) && scanTimer.Advance(dt) && (!(trigger != null) || !trigger.isActiveAndEnabled || !config.zone.enabled || trigger.ConsumeChange() || previous.Count != 0 || !(Time.time < nextScan)))
		{
			nextScan = Time.time + 0.5f;
			Scan();
		}
	}

	private void Scan()
	{
		int num;
		while ((num = Physics.OverlapBoxNonAlloc(center, extent, overlaps, rotation, CharacterLayers, QueryTriggerInteraction.Collide)) == overlaps.Length)
		{
			Array.Resize(ref overlaps, overlaps.Length * 2);
		}
		bool flag = false;
		for (int i = 0; i < num; i++)
		{
			ObjectModel componentInParent = overlaps[i].GetComponentInParent<ObjectModel>();
			overlaps[i] = null;
			if (componentInParent == null || componentInParent.UID == 0L || current.ContainsKey(componentInParent.UID))
			{
				continue;
			}
			Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(componentInParent.UID);
			if (unitByUID != null && unitByUID.isActived && (unitByUID.isPlayer || unitByUID.GetComponent<StudentNPCComponent>() != null))
			{
				bool flag2 = CampusCarriedItems.CarriesContraband(unitByUID, carriedItems);
				current.Add(componentInParent.UID, flag2);
				if (flag2 && (!previous.TryGetValue(componentInParent.UID, out var value) || !value))
				{
					flag = true;
				}
			}
		}
		Dictionary<ulong, bool> dictionary = current;
		Dictionary<ulong, bool> dictionary2 = previous;
		previous = dictionary;
		current = dictionary2;
		current.Clear();
		carriedItems.Clear();
		if (flag)
		{
			CampusGateAlarm_S2C message = new CampusGateAlarm_S2C
			{
				scannerUID = base.owner.UID
			};
			MonoSingletonT<RoomManager>.Instance.BroadcastToAllExceptHost(message);
			if (NetworkClient.active)
			{
				ShowAlarm(message);
			}
		}
	}

	private void ShowLights()
	{
		if (frame == null)
		{
			GameObject gameObject = new GameObject("Scanner warning")
			{
				layer = config.gameObject.layer
			};
			frame = gameObject.AddComponent<LineRenderer>();
			frame.sharedMaterial = config.field.sharedMaterial;
			frame.shadowCastingMode = ShadowCastingMode.Off;
			frame.receiveShadows = false;
			frame.positionCount = 4;
			frame.numCornerVertices = 4;
			frame.numCapVertices = 3;
			frame.SetPropertyBlock(alarmColor);
			frameBright = null;
			BoxCollider zone = config.zone;
			frame.transform.SetParent(zone.transform, worldPositionStays: false);
			frame.transform.localPosition = zone.center;
			frame.useWorldSpace = false;
			Vector3 vector = zone.size * 0.5f;
			float num = vector.x - 0.055f;
			float num2 = vector.y - 0.08f;
			frame.SetPositions(new Vector3[4]
			{
				new Vector3(0f - num, 0f - num2, 0f),
				new Vector3(0f - num, num2, 0f),
				new Vector3(num, num2, 0f),
				new Vector3(num, 0f - num2, 0f)
			});
			beacon = frame.gameObject.AddComponent<Light>();
			beacon.type = LightType.Point;
			beacon.color = new Color(1f, 0.035f, 0.01f);
			beacon.range = 2.1f;
			beacon.shadows = LightShadows.None;
		}
		frame.gameObject.SetActive(value: true);
	}

	private void Trigger(float now)
	{
		startedAt = now;
		flashInterval = Mathf.Max(0.05f, config.alarmFlashInterval);
		endsAt = Mathf.Max(endsAt, now + Mathf.Max(0.1f, config.alarmSeconds));
		SetStrips(alarmColor);
		if (config.field != null && config.zone != null)
		{
			ShowLights();
		}
		Tick(now);
		EventInstance? eventInstance = sound;
		if (eventInstance.HasValue)
		{
			EventInstance valueOrDefault = eventInstance.GetValueOrDefault();
			if (valueOrDefault.isValid() && valueOrDefault.getPlaybackState(out var state) == RESULT.OK && state != PLAYBACK_STATE.STOPPED)
			{
				return;
			}
		}
		if (!(config.zone == null))
		{
			sound = MonoSingletonT<AudioManager>.Instance?.Play(AudioEvents.sfx_SecurityCameraAlart_sfx, center);
			eventInstance = sound;
			if (eventInstance.HasValue && eventInstance.GetValueOrDefault().getDescription(out var description) == RESULT.OK && description.getLength(out var length) == RESULT.OK && length > 0)
			{
				endsAt = Mathf.Max(endsAt, now + (float)length * 0.001f);
			}
		}
	}

	private void Tick(float now)
	{
		if (endsAt == 0f)
		{
			return;
		}
		if (now >= endsAt)
		{
			ClearLights();
			return;
		}
		bool flag = (Mathf.FloorToInt(Mathf.Max(0f, now - startedAt) / flashInterval) & 1) == 0;
		if (config.field != null && config.field.enabled != flag)
		{
			config.field.enabled = flag;
		}
		if (frameBright != flag && frame != null)
		{
			frame.widthMultiplier = (flag ? 0.085f : 0.035f);
			beacon.intensity = (flag ? 5f : 0.4f);
			frameBright = flag;
		}
	}

	private void ClearLights()
	{
		if (endsAt != 0f)
		{
			endsAt = 0f;
			if (config.field != null)
			{
				config.field.enabled = false;
			}
			if (frame != null)
			{
				frame.gameObject.SetActive(value: false);
			}
			frameBright = null;
			SetStrips(null);
		}
	}

	private void SetStrips(MaterialPropertyBlock color)
	{
		if (config.strips == null)
		{
			return;
		}
		Renderer[] strips = config.strips;
		foreach (Renderer renderer in strips)
		{
			if (renderer != null)
			{
				renderer.SetPropertyBlock(color);
			}
		}
	}

	internal static void ShowAlarm(CampusGateAlarm_S2C message)
	{
		CampusScannerComponent campusScannerComponent = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(message.scannerUID)?.GetComponent<CampusScannerComponent>();
		if (!(campusScannerComponent?.config == null))
		{
			if (campusScannerComponent.alarmColor == null)
			{
				campusScannerComponent.alarmColor = new MaterialPropertyBlock();
				campusScannerComponent.alarmColor.SetColor("_BaseColor", Color.red);
			}
			campusScannerComponent.Trigger(Time.time);
		}
	}
}
