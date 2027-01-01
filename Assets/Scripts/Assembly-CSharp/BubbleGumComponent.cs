using System;
using Mirror;
using UnityEngine;
using cfg;

public class BubbleGumComponent : UnitComponent, IStudentItemComponent, IUnitComponent, IComponent, IRecycle, IDisposable, IMouthItemUseSettings
{
	public int bigCount;

	public Transform modelTrans;

	public Transform bubbleTrans;

	public float targetScale = 1f;

	public float curScale;

	private bool isInMouth;

	private bool hasBurst;

	public bool KeepProgressOnStop => false;

	public float GetUseDuration(EStudentItemUseType useType)
	{
		if (PortDllVm.HasHookMethod("GetUseDuration")) PortDllVm.PrefixByMethod("GetUseDuration", this, new object[] { useType });
		return GetBlowDuration(useType);
	}

	public static float GetBlowDuration(EStudentItemUseType useType)
	{
		if (PortDllVm.HasHookMethod("GetBlowDuration")) PortDllVm.PrefixByMethod("GetBlowDuration", null, new object[] { useType });
		Item orDefault = Tables.TbItem.GetOrDefault(6014);
		if (orDefault == null)
		{
			return 0f;
		}
		if (useType == EStudentItemUseType.Type1)
		{
			if (!orDefault.UseType1)
			{
				return 0f;
			}
			return orDefault.UseType1Duration;
		}
		if (!orDefault.UseType2)
		{
			return 0f;
		}
		return orDefault.UseType2Duration;
	}

	public static float GetBlowScale(float count)
	{
		if (PortDllVm.HasHookMethod("GetBlowScale")) PortDllVm.PrefixByMethod("GetBlowScale", null, new object[] { count });
		return 0.6f + count * 0.4f;
	}

	public static float UpdateBlowScale(float current, float target, float dt)
	{
		if (PortDllVm.HasHookMethod("UpdateBlowScale")) PortDllVm.PrefixByMethod("UpdateBlowScale", null, new object[] { current, target, dt });
		return Mathf.MoveTowards(current, target, dt * ConfigManager.PlayerEffectSetting.bubbleGrowSpeed);
	}

	public override void Init(Unit unit)
	{
		if (PortDllVm.HasHookMethod("Init")) PortDllVm.PrefixByMethod("Init", this, new object[] { unit });
		base.Init(unit);
		bigCount = 1;
		targetScale = 1f;
		curScale = 1f;
		isInMouth = false;
		hasBurst = false;
	
		if (PortDllVm.HasHookMethod("Init")) PortDllVm.PostfixByMethod("Init", this, new object[] { unit }, null);}

	public override void OnBindObj(ObjectModel obj)
	{
		if (PortDllVm.HasHookMethod("OnBindObj")) PortDllVm.PrefixByMethod("OnBindObj", this, new object[] { obj });
		base.OnBindObj(obj);
		modelTrans = obj.GetPart(EUnitPartType.Part1);
		bubbleTrans = obj.GetPart(EUnitPartType.Part2);
		curScale = targetScale;
		ApplyAppearance();
		if (isInMouth && !hasBurst && bigCount > 1)
		{
			base.owner.GetComponent<AnimationComponent>()?.PlayAnim("Eating", ESyncAnimType.Bool, "true");
		}
	
		if (PortDllVm.HasHookMethod("OnBindObj")) PortDllVm.PostfixByMethod("OnBindObj", this, new object[] { obj }, null);}

	public override void OnDisBindObj(ObjectModel obj)
	{
		if (PortDllVm.HasHookMethod("OnDisBindObj")) PortDllVm.PrefixByMethod("OnDisBindObj", this, new object[] { obj });
		base.OnDisBindObj(obj);
		modelTrans = null;
		bubbleTrans = null;
	
		if (PortDllVm.HasHookMethod("OnDisBindObj")) PortDllVm.PostfixByMethod("OnDisBindObj", this, new object[] { obj }, null);}

	private void ApplyAppearance()
	{
		if (PortDllVm.HasHookMethod("ApplyAppearance")) PortDllVm.PrefixByMethod("ApplyAppearance", this, null);
		modelTrans.SafeSetActive(!isInMouth);
		if (!(bubbleTrans == null))
		{
			bubbleTrans.localScale = Vector3.one * (isInMouth ? curScale : ConfigManager.PlayerEffectSetting.bubbleBaseScale);
			bubbleTrans.SafeSetActive(isInMouth && !hasBurst && !IsMouthOccupiedByBalloon());
		}
	
		if (PortDllVm.HasHookMethod("ApplyAppearance")) PortDllVm.PostfixByMethod("ApplyAppearance", this, null, null);}

	private bool IsMouthOccupiedByBalloon()
	{
		if (PortDllVm.HasHookMethod("IsMouthOccupiedByBalloon")) PortDllVm.PrefixByMethod("IsMouthOccupiedByBalloon", this, null);
		MountingPointDataNet mountingPointNet = base.owner.GetData<RoleData>().NetData.MountingPointNet;
		Unit obj = (mountingPointNet.HaveValue ? MonoSingletonT<UnitManager>.Instance.GetUnitByUID(mountingPointNet.MountingUID) : null);
		if (obj == null)
		{
			return false;
		}
		return obj.GetComponent<MouthItemUseComponent>()?.BalloonAvailable == true;
	}

	public void OnItemUseSuccess(Unit user, EStudentItemUseType useType)
	{
		if (PortDllVm.HasHookMethod("OnItemUseSuccess")) PortDllVm.PrefixByMethod("OnItemUseSuccess", this, new object[] { user, useType });
		if (!hasBurst)
		{
			DebugUtil.LogI("吹大一圈");
			BubbleGumScaleRequest_C2S bubbleGumScaleRequest_C2S = new BubbleGumScaleRequest_C2S
			{
				unitUID = base.owner.UID,
				curScale = bigCount + 1
			};
			if (MonoSingletonT<NetManager>.Instance.IsHost())
			{
				NetworkConnectionToClient connectByPlayerUID = MonoSingletonT<RoomManager>.Instance.GetConnectByPlayerUID(MonoSingletonT<UnitManager>.Instance.localPlayerUID);
				MonoSingletonT<RoomManager>.Instance.GetUnitMessageHandler().OnBubbleGumScaleRequest(connectByPlayerUID, bubbleGumScaleRequest_C2S);
			}
			else
			{
				MonoSingletonT<RoomManager>.Instance.SendToServer(bubbleGumScaleRequest_C2S);
			}
			ResponseScaleChanged(bubbleGumScaleRequest_C2S.curScale);
			if (user.isLocalPlayer)
			{
				MonoSingletonT<AudioManager>.Instance.PlayOneShot(AudioEvents.sfx_bubbleBlow_sfx);
			}
			if (bigCount >= ConfigManager.PlayerEffectSetting.bubbleMaxBlowCount)
			{
				user.GetComponent<MouthItemUseComponent>()?.FinishBlowing();
			}
		}
	
		if (PortDllVm.HasHookMethod("OnItemUseSuccess")) PortDllVm.PostfixByMethod("OnItemUseSuccess", this, new object[] { user, useType }, null);}

	public void OnItemUsing(Unit user, EStudentItemUseType useType)
	{
		if (PortDllVm.HasHookMethod("OnItemUsing")) PortDllVm.PrefixByMethod("OnItemUsing", this, new object[] { user, useType });
	
		if (PortDllVm.HasHookMethod("OnItemUsing")) PortDllVm.PostfixByMethod("OnItemUsing", this, new object[] { user, useType }, null);}

	public void ResetScore()
	{
		if (PortDllVm.HasHookMethod("ResetScore")) PortDllVm.PrefixByMethod("ResetScore", this, null);
		bigCount = 1;
	
		if (PortDllVm.HasHookMethod("ResetScore")) PortDllVm.PostfixByMethod("ResetScore", this, null, null);}

	public void OnItemStopUse(Unit user, EStudentItemUseType useType)
	{
		if (PortDllVm.HasHookMethod("OnItemStopUse")) PortDllVm.PrefixByMethod("OnItemStopUse", this, new object[] { user, useType });
		Burst(user);
	
		if (PortDllVm.HasHookMethod("OnItemStopUse")) PortDllVm.PostfixByMethod("OnItemStopUse", this, new object[] { user, useType }, null);}

	public void Burst(Unit user, bool force = false)
	{
		if (PortDllVm.HasHookMethod("Burst")) PortDllVm.PrefixByMethod("Burst", this, new object[] { user, force });
		if (user == null || !user.isLocalPlayer || hasBurst)
		{
			return;
		}
		user.GetComponent<AnimationComponent>()?.PlayAnimSync("Eating", ESyncAnimType.Bool, "false");
		if (bigCount != 1 || force)
		{
			int num = bigCount;
			bigCount = 1;
			hasBurst = true;
			bubbleTrans.SafeSetActive(active: false);
			Item orDefault = Tables.TbItem.GetOrDefault(base.owner.ID);
			if (num > 1 && orDefault != null && orDefault.Effect.Count >= 2)
			{
				float count = orDefault.Effect[0] + orDefault.Effect[1] * (float)num;
				MonoSingletonT<ClassroomManager>.Instance.AddTrickCount(user.UID, count);
			}
			base.owner.GetComponent<AnimationComponent>()?.PlayAnimSync("Eating", ESyncAnimType.Bool, "false");
			PlaySoundRequest request = new PlaySoundRequest
			{
				AudioName = AudioEvents.sfx_bubbleExplode_sfx,
				PlaySoundType = EPlaySoundType.OneShoot,
				Position = base.owner.Position,
				UserUID = base.owner.UID,
				IsTrickVoice = true
			};
			MonoSingletonT<AudioManager>.Instance.PlayOneShot(AudioEvents.sfx_bubbleExplode_sfx, base.owner.Position, request);
			base.owner.GetComponent<StudentItemComponent>()?.ReduceItemDurability();
		}
	
		if (PortDllVm.HasHookMethod("Burst")) PortDllVm.PostfixByMethod("Burst", this, new object[] { user, force }, null);}

	public void OnItemStartUse(Unit user, EStudentItemUseType useType)
	{
		if (PortDllVm.HasHookMethod("OnItemStartUse")) PortDllVm.PrefixByMethod("OnItemStartUse", this, new object[] { user, useType });
		if (hasBurst)
		{
			hasBurst = false;
			curScale = (targetScale = 1f);
			ApplyAppearance();
		}
	
		if (PortDllVm.HasHookMethod("OnItemStartUse")) PortDllVm.PostfixByMethod("OnItemStartUse", this, new object[] { user, useType }, null);}

	public void OnItemBeHeld(Unit user)
	{
		if (PortDllVm.HasHookMethod("OnItemBeHeld")) PortDllVm.PrefixByMethod("OnItemBeHeld", this, new object[] { user });
	
		if (PortDllVm.HasHookMethod("OnItemBeHeld")) PortDllVm.PostfixByMethod("OnItemBeHeld", this, new object[] { user }, null);}

	public void OnStopHeld(Unit user)
	{
		if (PortDllVm.HasHookMethod("OnStopHeld")) PortDllVm.PrefixByMethod("OnStopHeld", this, new object[] { user });
	
		if (PortDllVm.HasHookMethod("OnStopHeld")) PortDllVm.PostfixByMethod("OnStopHeld", this, new object[] { user }, null);}

	public void ResponseScaleChanged(int count)
	{
		if (PortDllVm.HasHookMethod("ResponseScaleChanged")) PortDllVm.PrefixByMethod("ResponseScaleChanged", this, new object[] { count });
		if (!hasBurst)
		{
			bigCount = count;
			targetScale = GetBlowScale(count);
			OnResponseInMouse();
			base.owner.GetComponent<AnimationComponent>()?.PlayAnim("Eating", ESyncAnimType.Bool, "true");
		}
	
		if (PortDllVm.HasHookMethod("ResponseScaleChanged")) PortDllVm.PostfixByMethod("ResponseScaleChanged", this, new object[] { count }, null);}

	public void OnInMouse()
	{
		if (PortDllVm.HasHookMethod("OnInMouse")) PortDllVm.PrefixByMethod("OnInMouse", this, null);
		BubbleInMouseRequest_C2S bubbleInMouseRequest_C2S = new BubbleInMouseRequest_C2S
		{
			unitUID = base.owner.UID
		};
		if (MonoSingletonT<NetManager>.Instance.IsHost())
		{
			NetworkConnectionToClient connectByPlayerUID = MonoSingletonT<RoomManager>.Instance.GetConnectByPlayerUID(MonoSingletonT<UnitManager>.Instance.localPlayerUID);
			MonoSingletonT<RoomManager>.Instance.GetUnitMessageHandler().OnBubbleInMouseRequest(connectByPlayerUID, bubbleInMouseRequest_C2S);
		}
		else
		{
			MonoSingletonT<RoomManager>.Instance.SendToServer(bubbleInMouseRequest_C2S);
		}
		OnResponseInMouse();
	
		if (PortDllVm.HasHookMethod("OnInMouse")) PortDllVm.PostfixByMethod("OnInMouse", this, null, null);}

	public void OnResponseInMouse()
	{
		if (PortDllVm.HasHookMethod("OnResponseInMouse")) PortDllVm.PrefixByMethod("OnResponseInMouse", this, null);
		if (!isInMouth && !hasBurst)
		{
			isInMouth = true;
			ApplyAppearance();
		}
	
		if (PortDllVm.HasHookMethod("OnResponseInMouse")) PortDllVm.PostfixByMethod("OnResponseInMouse", this, null, null);}

	public override void OnUpdate(float iDt)
	{
		if (PortDllVm.HasHookMethod("OnUpdate")) PortDllVm.PrefixByMethod("OnUpdate", this, new object[] { iDt });
		base.OnUpdate(iDt);
		if (!(bubbleTrans == null) && isInMouth && !hasBurst)
		{
			bubbleTrans.SafeSetActive(!IsMouthOccupiedByBalloon());
			if (!Mathf.Approximately(curScale, targetScale))
			{
				curScale = UpdateBlowScale(curScale, targetScale, iDt);
				bubbleTrans.localScale = Vector3.one * curScale;
			}
		}
	
		if (PortDllVm.HasHookMethod("OnUpdate")) PortDllVm.PostfixByMethod("OnUpdate", this, new object[] { iDt }, null);}
}
