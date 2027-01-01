using System;
using FMOD;
using FMOD.Studio;
using FMODUnity;
using Mirror;
using UnityEngine;

public sealed class CampusSpeakerComponent : HandheldDeviceComponent
{
	internal const int ItemId = 6124;

	internal const int DeliveryPoints = 8;

	private Transform cabinet;

	private Vector3 heldOffset;

	private EventInstance music;

	private CampusSpeakerState_S2C state;

	private bool receivedState;

	private float queryAt;

	private float retryAt;

	private SkinnedMeshRenderer woofer;

	private int outward;

	private int inward;

	private CampusSpeakerMotionConfig animationData;

	private double motionStart;

	private double nextSync;

	private float loopLength;

	private float pendingCorrection;

	protected override string HoldParameter => "TakeFood";

	internal float Pulse { get; private set; }

	internal override bool ShouldRunUpdate
	{
		get
		{
			if (!receivedState && !state.playing)
			{
				return Time.unscaledTime >= queryAt;
			}
			return false;
		}
	}

	internal override bool ShouldRunLateUpdate => state.playing;

	public override void OnActive()
	{
		receivedState = NetRuntime.IsServer;
		base.owner.ModelOrMountChanged += OnMountChanged;
	}

	public override void OnBindObj(ObjectModel obj)
	{
		animationData = obj.GetComponent<CampusSpeakerMotionConfig>();
		cabinet = obj.transform.Find("Cabinet");
		Transform transform = obj.transform.Find("ItemHandPos");
		heldOffset = ((transform == null) ? Vector3.zero : (Quaternion.Inverse(transform.localRotation) * transform.localPosition));
		woofer = ((cabinet != null) ? cabinet.GetComponent<SkinnedMeshRenderer>() : null);
		outward = ((woofer != null) ? woofer.sharedMesh.GetBlendShapeIndex("BassOut") : (-1));
		inward = ((woofer != null) ? woofer.sharedMesh.GetBlendShapeIndex("BassIn") : (-1));
		OnMountChanged(base.owner);
	}

	private void OnMountChanged(Unit unit)
	{
		RoleData data = unit.GetData<RoleData>();
		if (data != null)
		{
			MountingPointDataNet mountingPointNet = data.NetData.MountingPointNet;
			bool flag = mountingPointNet.MountingPoint == EUnitPartType.BackpackContents;
			if (cabinet != null)
			{
				cabinet.gameObject.SetActive(!flag);
			}
			if (!state.playing && mountingPointNet.HaveValue && mountingPointNet.MountingUID != 0L && NetRuntime.IsServer && (flag || CampusCarriedItems.IsCarriedInHand(unit, mountingPointNet.MountingPoint)))
			{
				state.playing = true;
				state.startedAt = NetRuntime.SessionTime;
				MonoSingletonT<RoomManager>.Instance.BroadcastToAllExceptHost(Snapshot());
			}
		}
	}

	internal CampusSpeakerState_S2C Snapshot()
	{
		state.itemUID = base.owner.UID;
		state.secondTrack = false;
		return state;
	}

	internal void ApplyState(CampusSpeakerState_S2C snapshot)
	{
		if (snapshot.itemUID == base.owner.UID && !state.playing)
		{
			receivedState = true;
			state = snapshot;
		}
	}

	public override void OnUpdate(float dt)
	{
		if (receivedState || !NetRuntime.IsClientOnly || !(Time.unscaledTime >= queryAt))
		{
			return;
		}
		queryAt = Time.unscaledTime + 1f;
		if (NetworkClient.isConnected)
		{
			NetworkConnectionToServer connection = NetworkClient.connection;
			if (connection != null && connection.isAuthenticated)
			{
				MonoSingletonT<RoomManager>.Instance.SendToServer(new CampusSpeakerQuery_C2S
				{
					itemUID = base.owner.UID
				});
			}
		}
	}

	public override void OnLateUpdate(float dt)
	{
		MountingPointDataNet mountingPointNet = base.owner.GetData<RoleData>().NetData.MountingPointNet;
		bool flag = mountingPointNet.MountingPoint == EUnitPartType.BackpackContents;
		Transform transform = ((!flag) ? base.owner.transform : MonoSingletonT<UnitManager>.Instance.GetUnitByUID(mountingPointNet.MountingUID)?.transform);
		if (transform == null)
		{
			return;
		}
		ATTRIBUTES_3D attributes = transform.position.To3DAttributes();
		if (!music.isValid())
		{
			if (Time.unscaledTime < retryAt || !MonoSingletonT<AudioManager>.IsSingletonActive())
			{
				return;
			}
			retryAt = Time.unscaledTime + 1f;
			Pulse = 0f;
			if (!MonoSingletonT<AudioManager>.Instance.TryCreateEventInstance(AudioEvents.bgm_CampusSpeaker, out music))
			{
				return;
			}
			music.set3DAttributes(attributes);
			int num = 0;
			loopLength = 0f;
			if (music.getDescription(out var description) == RESULT.OK && description.getLength(out var length) == RESULT.OK && length > 0)
			{
				loopLength = (float)length * 0.001f;
				num = (int)(Math.Max(0.0, NetRuntime.SessionTime - state.startedAt) * 1000.0 % (double)length);
				if (music.setTimelinePosition(num) != RESULT.OK)
				{
					num = 0;
				}
			}
			if (music.start() != RESULT.OK)
			{
				music.release();
				music = default;
				return;
			}
			double unscaledTimeAsDouble = Time.unscaledTimeAsDouble;
			motionStart = unscaledTimeAsDouble - (double)num * 0.001;
			nextSync = unscaledTimeAsDouble + 3.0;
			pendingCorrection = 0f;
		}
		else
		{
			music.set3DAttributes(attributes);
		}
		if (!(animationData == null))
		{
			byte[] frames = animationData.GetFrames(second: false);
			if (loopLength <= 0f)
			{
				loopLength = (float)frames.Length / 60f;
			}
			float seconds = MotionTime(Time.unscaledTimeAsDouble, Time.unscaledDeltaTime);
			Pulse = CampusSpeakerMotionConfig.Sample(frames, seconds);
			if (!flag && cabinet != null)
			{
				ApplyMotion(mountingPointNet.MountingUID != 0);
			}
		}
	}

	private float MotionTime(double now, float dt)
	{
		float num = (float)(now - motionStart);
		if (now >= nextSync)
		{
			nextSync = now + 3.0;
			if (music.getTimelinePosition(out var position) == RESULT.OK)
			{
				float num2 = Mathf.Repeat((float)position * 0.001f - num + loopLength * 0.5f, loopLength) - loopLength * 0.5f;
				pendingCorrection = ((Mathf.Abs(num2) < 0.025f) ? 0f : num2);
			}
		}
		float num3 = ((Mathf.Abs(pendingCorrection) > 0.2f) ? pendingCorrection : Mathf.Clamp(pendingCorrection, -0.15f * dt, 0.15f * dt));
		pendingCorrection -= num3;
		motionStart -= num3;
		return Mathf.Repeat(num + num3, loopLength);
	}

	private void ApplyMotion(bool held)
	{
		if (woofer != null && outward >= 0 && inward >= 0)
		{
			float num = Mathf.Clamp(Pulse * 1.3f, -0.39f, 1f);
			woofer.SetBlendShapeWeight(outward, Mathf.Max(0f, num) * 100f);
			woofer.SetBlendShapeWeight(inward, Mathf.Max(0f, 0f - num) * 256.41028f);
		}
		Vector3 vector = new Vector3(0.235f, 0.17f, 0.19f) * Pulse;
		cabinet.localScale = Vector3.one + vector;
		cabinet.localPosition = Vector3.Scale(held ? heldOffset : (Vector3.up * 0.2685f), vector);
	}

	private void ResetCabinet()
	{
		animationData = null;
		if (woofer != null)
		{
			if (outward >= 0)
			{
				woofer.SetBlendShapeWeight(outward, 0f);
			}
			if (inward >= 0)
			{
				woofer.SetBlendShapeWeight(inward, 0f);
			}
			woofer = null;
		}
		if (!(cabinet == null))
		{
			cabinet.localScale = Vector3.one;
			cabinet.localPosition = Vector3.zero;
			cabinet.gameObject.SetActive(value: true);
			cabinet = null;
		}
	}

	public override void OnDisBindObj(ObjectModel obj)
	{
		ResetCabinet();
	}

	public override void OnPassive()
	{
		base.owner.ModelOrMountChanged -= OnMountChanged;
		ResetCabinet();
		Pulse = 0f;
		if (music.isValid())
		{
			music.stop(FMOD.Studio.STOP_MODE.IMMEDIATE);
			music.release();
		}
		music = default;
		state = default;
		receivedState = false;
		queryAt = (retryAt = 0f);
		base.OnPassive();
	}

	public override void OnItemUseSuccess(Unit user, EStudentItemUseType useType)
	{
	}
}
