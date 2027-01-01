using System;
using System.Collections.Generic;
using UnityEngine;
using cfg;

public class EffectComponent : UnitComponent
{
	public Dictionary<int, FxInstance> effectDic = new Dictionary<int, FxInstance>();

	private readonly Dictionary<int, (int version, float? lifetimeEndTime)> pendingEffects = new Dictionary<int, (int, float?)>();

	private List<FlashFaceTiming> pendingFaceTimings;

	private int effectSpawnVersion;

	public override void OnResetData()
	{
		base.OnResetData();
		RemoveEffect(100005);
	}

	public override void OnRecycle()
	{
		base.OnRecycle();
		RemoveAllEffect();
	}

	public void AddEffect(int effectId, float power, Vector3 offset, Transform parent = null, float duration = 0f, bool loopStart = false, Action<FxInstance> callBack = null, float? lifetimeEndTime = null, FlashFaceTiming flashTiming = default(FlashFaceTiming))
	{
		bool flashFace = effectId == 100005;
		if (flashFace)
		{
			Unit localPlayer = MonoSingletonT<UnitManager>.Instance.localPlayer;
			if (!flashTiming.IsValid || flashTiming.endAt <= NetRuntime.SessionTime || !base.owner.isPlayer || base.owner.isLocalPlayer || (!base.owner.IsTeacher && !base.owner.IsStudent) || (base.owner.IsStudent && (localPlayer == null || localPlayer.IsTeacher)))
			{
				return;
			}
			parent = base.owner.GetPartRoot(EUnitPartType.FaceEffect);
			if (parent == null)
			{
				return;
			}
			offset = Vector3.zero;
		}
		if (FoodComponent.IsFaceResidue(effectId) && base.owner.isLocalPlayer)
		{
			return;
		}
		bool flag = FoodComponent.IsFoodFaceEffect(effectId);
		if ((flag && (parent == null || !base.owner.IsStudent)) || effectId == 0 || Tables.TbFx.Get(effectId) == null)
		{
			return;
		}
		if (effectDic.TryGetValue(effectId, out var value))
		{
			if (value != null)
			{
				if (flashFace)
				{
					value.AddFlashFaceTiming(flashTiming);
				}
				if (flag)
				{
					value.RefreshLifetime();
				}
				ApplyEffectData(value, power, offset, parent, duration, loopStart);
				if (lifetimeEndTime.HasValue)
				{
					value.ExtendLifetimeUntil(lifetimeEndTime.Value);
				}
				callBack?.Invoke(value);
				return;
			}
			if (pendingEffects.TryGetValue(effectId, out (int, float?) value2))
			{
				if (flashFace)
				{
					pendingFaceTimings.Add(flashTiming);
				}
				if (lifetimeEndTime.HasValue && (!value2.Item2.HasValue || lifetimeEndTime.Value > value2.Item2.Value))
				{
					pendingEffects[effectId] = (value2.Item1, lifetimeEndTime);
				}
				return;
			}
			effectDic.Remove(effectId);
		}
		effectDic.SetKeyValue(effectId, null);
		int spawnVersion = ++effectSpawnVersion;
		pendingEffects[effectId] = (spawnVersion, lifetimeEndTime);
		if (flashFace)
		{
			if (pendingFaceTimings == null)
			{
				pendingFaceTimings = new List<FlashFaceTiming>();
			}
			pendingFaceTimings.Add(flashTiming);
		}
		SingletonT<FxManager>.Instance.SpawnFx(effectId, offset, Vector3.zero, base.owner.UID, (parent != null) ? parent : base.owner.transform, (FxInstance fx) =>
		{
			if (!pendingEffects.TryGetValue(effectId, out (int, float?) value3) || value3.Item1 != spawnVersion || !effectDic.TryGetValue(effectId, out var value4) || value4 != null)
			{
				MonoSingletonT<TimeManager>.Instance.CallNextFrame((object arg) =>
				{
					fx.Back();
				}, null);
			}
			else
			{
				effectDic.SetKeyValue(effectId, fx);
				if (value3.Item2.HasValue)
				{
					fx.ExtendLifetimeUntil(value3.Item2.Value);
				}
				ulong fxUID = fx.m_uID;
				fx.Recycled += (FxInstance recycledFx) =>
				{
					if (effectDic.TryGetValue(effectId, out var value5) && value5 == recycledFx)
					{
						effectDic.Remove(effectId);
						pendingEffects.Remove(effectId);
					}
				};
				if (flashFace)
				{
					bool flag2 = false;
					foreach (FlashFaceTiming pendingFaceTiming in pendingFaceTimings)
					{
						flag2 |= fx.AddFlashFaceTiming(pendingFaceTiming);
					}
					pendingFaceTimings.Clear();
					if (!flag2)
					{
						fx.Back();
						return;
					}
				}
				try
				{
					MonoSingletonT<TimeManager>.Instance.CallNextFrame((object arg) =>
					{
						if (effectDic.TryGetValue(effectId, out var value5) && value5 == fx && fx.m_Inited && fx.m_uID == fxUID)
						{
							pendingEffects.Remove(effectId);
							ApplyEffectData(fx, power, offset, parent, duration, loopStart);
						}
					}, null);
				}
				catch
				{
				}
				callBack?.Invoke(fx);
			}
		});
	}

	private void ApplyEffectData(FxInstance fx, float power, Vector3 offset, Transform parent, float duration, bool loopStart)
	{
		if (!(fx == null) && !(fx.transform == null))
		{
			if (fx.m_ID == 100004 && duration > 0f)
			{
				fx.SetStunLifetime(duration);
			}
			else if (fx.m_ID != 100005)
			{
				fx.SetDuration(duration);
			}
			fx.transform.SafeSetActive(active: true);
			fx.transform.localScale = Vector3.one * power;
			if (parent != null)
			{
				fx.transform.SetParent(parent);
			}
			fx.SetLocalPosition(offset);
			fx.transform.localEulerAngles = Vector3.zero;
			if (loopStart)
			{
				GameUtility.ChangeEffectStateByLoop(state: true, fx.gameObject);
			}
		}
	}

	public void RemoveEffect(int effectId, bool loopClose = false)
	{
		if (effectId == 100005 && !loopClose)
		{
			pendingFaceTimings?.Clear();
		}
		if (effectDic.ContainsKey(effectId) && effectDic[effectId] != null)
		{
			if (loopClose)
			{
				GameUtility.ChangeEffectStateByLoop(state: false, effectDic[effectId].gameObject);
				return;
			}
			SingletonT<FxManager>.Instance.RecycleFx(effectDic[effectId]);
			effectDic.Remove(effectId);
			pendingEffects.Remove(effectId);
		}
		else if (effectDic.Remove(effectId))
		{
			pendingEffects.Remove(effectId);
		}
	}

	public bool HaveEffect(int effectID)
	{
		if (effectDic.ContainsKey(effectID) && effectDic[effectID] != null)
		{
			return true;
		}
		return false;
	}

	public void RemoveAllEffect()
	{
		List<FxInstance> list = new List<FxInstance>(effectDic.Values);
		effectDic.Clear();
		pendingEffects.Clear();
		pendingFaceTimings?.Clear();
		if (!list.IsNullOrEmpty())
		{
			foreach (FxInstance item in list)
			{
				if (item != null)
				{
					SingletonT<FxManager>.Instance.RecycleFx(item);
				}
			}
		}
		effectDic.Clear();
		pendingEffects.Clear();
	}
}
