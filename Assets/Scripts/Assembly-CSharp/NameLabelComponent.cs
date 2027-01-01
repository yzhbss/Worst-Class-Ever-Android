using System.Collections.Generic;
using Steamworks;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class NameLabelComponent : UnitComponent
{
	private const float mVoiceMeterHoldSeconds = 1f;

	private static readonly List<VoiceActivity> mVoiceActivities = new List<VoiceActivity>();

	private static readonly Dictionary<ulong, float> mRemoteVoiceLevels = new Dictionary<ulong, float>();

	private static int mVoiceLevelsFrame = -1;

	private TextMeshPro mNameText;

	private RectTransform mVoiceMeter;

	private Image mVoiceFill;

	private bool mHasVisibleName;

	private float mVoiceMeterHideAt = -1f;

	private float mDisplayedVoiceLevel;

	public string playerName;

	public override void OnActive()
	{
		base.OnActive();
		MonoSingletonT<UnitManager>.Instance.PlayerListChanged -= RefreshShowNameLabel;
		MonoSingletonT<UnitManager>.Instance.PlayerListChanged += RefreshShowNameLabel;
		MsgCenter.Register(161, RefreshShowNameLabel);
		MsgCenter.Register<EClassroomState>(301, OnClassroomStateChanged);
		MsgCenter.Register(2015, RefreshShowNameLabel);
		MsgCenter.Register(1002, RefreshDisplayName);
		RefreshShowNameLabel();
	}

	public override void OnPassive()
	{
		base.OnPassive();
		if (MonoSingletonT<UnitManager>.IsSingletonActive())
		{
			MonoSingletonT<UnitManager>.Instance.PlayerListChanged -= RefreshShowNameLabel;
		}
		MsgCenter.UnRegister(161, this);
		MsgCenter.UnRegister(301, this);
		MsgCenter.UnRegister(2015, this);
		MsgCenter.UnRegister(1002, this);
		ResetVoiceMeter();
	}

	public void OnClassroomStateChanged(EClassroomState state)
	{
		RefreshShowNameLabel();
	}

	public void RefreshShowNameLabel()
	{
		try
		{
			SetShowNameLable(ShouldShowNameLabel(MonoSingletonT<UnitManager>.Instance.localPlayer));
		}
		catch
		{
		}
	}

	private bool ShouldShowNameLabel(Unit localPlayer)
	{
		if (base.owner == null || localPlayer == null)
		{
			return true;
		}
		if (base.owner.isLocalPlayer || base.owner.IsTeacher)
		{
			return false;
		}
		if (!localPlayer.IsTeacher)
		{
			return true;
		}
		if (!base.owner.isPlayer || !base.owner.IsStudent || base.owner.releaseFromPillar || base.owner.CurState() != 103 || !MonoSingletonT<ClassroomManager>.IsSingletonActive() || MonoSingletonT<ClassroomManager>.Instance.curState != EClassroomState.Classing)
		{
			return false;
		}
		MountingPointDataNet mountingPointDataNet = base.owner.GetData<RoleData>()?.NetData.MountingPointNet ?? default(MountingPointDataNet);
		if (mountingPointDataNet.HaveValue && mountingPointDataNet.MountingUID != 0L && mountingPointDataNet.MountingPoint == EUnitPartType.Part1)
		{
			Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(mountingPointDataNet.MountingUID);
			if (unitByUID == null)
			{
				return false;
			}
			return unitByUID.UnitSubType == EUnitSubType.PunishPillar;
		}
		return false;
	}

	public override void OnBindObj(ObjectModel obj)
	{
		Transform part = obj.GetPart(EUnitPartType.NameLabel);
		if (part == null)
		{
			return;
		}
		mNameText = part.GetComponent<TextMeshPro>();
		// ===== 移植补丁：修复头顶名称裁切与中文缺字 =====
		PortNameLabelFix.Apply(mNameText);
		mVoiceMeter = part.Find("VoiceMeter") as RectTransform;
		mVoiceFill = mVoiceMeter?.Find("Fill")?.GetComponent<Image>();
		ResetVoiceMeter();
		if (mNameText != null && mVoiceFill != null)
		{
			mNameText.OnPreRenderText += PositionVoiceMeter;
		}
		RefreshShowNameLabel();
		if (!SteamManager.Initialized)
		{
			return;
		}
		base.OnBindObj(obj);
		RoleData data = base.owner.GetData<RoleData>();
		if (data != null)
		{
			if (base.owner.isLocal)
			{
				data.NetData.Name = SteamFriends.GetPersonaName();
				SetName(SteamFriends.GetPersonaName());
			}
			else
			{
				SetName(data.NetData.Name, sync: false);
			}
		}
	}

	public override void OnDisBindObj(ObjectModel obj)
	{
		if (mNameText != null && mVoiceFill != null)
		{
			mNameText.OnPreRenderText -= PositionVoiceMeter;
		}
		ResetVoiceMeter();
		mHasVisibleName = false;
		mNameText = null;
		mVoiceMeter = null;
		mVoiceFill = null;
		base.OnDisBindObj(obj);
	}

	public override void OnLateUpdate(float iDt)
	{
		base.OnLateUpdate(iDt);
		if (base.owner.isLocal || mNameText == null)
		{
			return;
		}
		if (base.owner.NameLabelVisibilityDirty)
		{
			base.owner.NameLabelVisibilityDirty = false;
			RefreshShowNameLabel();
		}
		if (!mNameText.gameObject.activeInHierarchy)
		{
			return;
		}
		Camera camera = MonoSingletonT<SceneManager>.Instance.CameraCtr?.MainCamera;
		if (camera == null)
		{
			return;
		}
		Transform transform = mNameText.transform;
		transform.rotation = Quaternion.LookRotation(transform.position - camera.transform.position);
		Unit localPlayer = MonoSingletonT<UnitManager>.Instance.localPlayer;
		if (localPlayer != null && localPlayer.IsTeacher)
		{
			if (mVoiceMeterHideAt >= 0f)
			{
				ResetVoiceMeter();
			}
		}
		else
		{
			if (mVoiceFill == null)
			{
				return;
			}
			if (!mHasVisibleName || string.IsNullOrEmpty(mNameText.text))
			{
				ResetVoiceMeter();
				return;
			}
			RefreshRemoteVoiceLevels();
			mRemoteVoiceLevels.TryGetValue(base.owner.UID, out var value);
			float unscaledTime = Time.unscaledTime;
			if (value > 0f || mVoiceMeterHideAt < 0f)
			{
				mVoiceMeterHideAt = unscaledTime + 1f;
			}
			float num = ((value > mDisplayedVoiceLevel) ? 8f : 4f);
			SetVoiceLevel(Mathf.MoveTowards(mDisplayedVoiceLevel, value, num * Time.unscaledDeltaTime));
			mVoiceMeter.SafeSetActive(unscaledTime < mVoiceMeterHideAt);
		}
	}

	private void PositionVoiceMeter(TMP_TextInfo textInfo)
	{
		Bounds textBounds = mNameText.textBounds;
		mHasVisibleName = textInfo.characterCount > 0 && textBounds.size.x > 0f;
		if (mHasVisibleName)
		{
			float num = mVoiceMeter.rect.width * 0.5f;
			mVoiceMeter.anchoredPosition = new Vector2(textBounds.min.x - num, textBounds.center.y);
		}
	}

	private static void RefreshRemoteVoiceLevels()
	{
		if (mVoiceLevelsFrame == Time.frameCount)
		{
			return;
		}
		mVoiceLevelsFrame = Time.frameCount;
		mRemoteVoiceLevels.Clear();
		if (!MonoSingletonT<VoiceManager>.IsSingletonActive() || !MonoSingletonT<RoomManager>.IsSingletonActive())
		{
			return;
		}
		MonoSingletonT<VoiceManager>.Instance.CollectVoiceActivity(mVoiceActivities);
		RoomManager instance = MonoSingletonT<RoomManager>.Instance;
		foreach (VoiceActivity mVoiceActivity in mVoiceActivities)
		{
			if (!mVoiceActivity.IsLocal)
			{
				Unit unit = instance.FindVoicePlayer(mVoiceActivity.VoiceId);
				if (unit != null && !instance.IsPlayerVoiceMuted(unit.UID))
				{
					mRemoteVoiceLevels[unit.UID] = mVoiceActivity.Level;
				}
			}
		}
	}

	private void SetVoiceLevel(float level)
	{
		if (!(mVoiceFill == null))
		{
			mDisplayedVoiceLevel = Mathf.Clamp01(level);
			mVoiceFill.fillAmount = mDisplayedVoiceLevel;
		}
	}

	private void ResetVoiceMeter()
	{
		mVoiceMeterHideAt = -1f;
		SetVoiceLevel(0f);
		mVoiceMeter.SafeSetActive(active: false);
	}

	private void RefreshDisplayName()
	{
		if (!(mNameText == null))
		{
			mNameText.text = ((base.owner.isLocal || string.IsNullOrEmpty(playerName)) ? string.Empty : SingletonT<LocalizationMgr>.Instance.GetPlayerDisplayName(base.owner.UID, playerName));
		}
	}

	public void SetName(string name, bool sync = true)
	{
		if (mNameText == null || mNameText.text == null)
		{
			return;
		}
		if (!SteamManager.Initialized)
		{
			mNameText.text = string.Empty;
			return;
		}
		playerName = name;
		RefreshDisplayName();
		if (sync)
		{
			if (MonoSingletonT<NetManager>.Instance.IsHost())
			{
				SetNameResponse_S2C message = new SetNameResponse_S2C
				{
					UID = base.owner.UID,
					Name = name
				};
				MonoSingletonT<RoomManager>.Instance.BroadcastToAllExceptHost(message);
			}
			else if (MonoSingletonT<NetManager>.Instance.IsClientOnly())
			{
				SetNameRequest_C2S message2 = new SetNameRequest_C2S
				{
					UID = base.owner.UID,
					Name = name
				};
				MonoSingletonT<RoomManager>.Instance.SendToServer(message2);
			}
		}
	}

	public void SetShowNameLable(bool isShow)
	{
		bool flag = isShow && GameRoot.Inst.debug_showName;
		if (!(mNameText == null) && mNameText.gameObject.activeSelf != flag)
		{
			mNameText.SafeSetActive(flag);
			if (!flag)
			{
				ResetVoiceMeter();
			}
		}
	}
}
