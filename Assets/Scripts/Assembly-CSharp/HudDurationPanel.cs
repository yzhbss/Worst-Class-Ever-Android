using System;
using System.Collections.Generic;
using Mirror;
using UnityEngine;

public sealed class HudDurationPanel : UIPanel
{
	[SerializeField]
	private HudDurationItem itemTemplate;

	[SerializeField]
	[Min(0f)]
	private float rowSpacing = 10f;

	private readonly List<HudDurationItem> items = new List<HudDurationItem>();

	private readonly Dictionary<(HudDurationKind Kind, int ID), HudDurationItem> itemsByKey = new Dictionary<(HudDurationKind, int), HudDurationItem>();

	private readonly Stack<HudDurationItem> pool = new Stack<HudDurationItem>();

	private readonly HashSet<(HudDurationKind Kind, int ID)> activeKeys = new HashSet<(HudDurationKind, int)>();

	private readonly List<HudDurationEntry> entries = new List<HudDurationEntry>();

	private readonly List<ExamInspirationNet> inspirations = new List<ExamInspirationNet>();

	private static readonly Comparison<HudDurationEntry> AcquisitionOrder = CompareAcquiredTime;

	private Unit displayedPlayer;

	private ulong displayedPlayerUID;

	private int displayedVersion;

	private bool dirty = true;

	private bool wasEligible;

	private bool wasExam;

	private uint displayedEpoch;

	private float RowStep => ((RectTransform)itemTemplate.transform).rect.height + rowSpacing;

	private void OnSettingChanged(ESettingType type, string value)
	{
		if (type == ESettingType.Language)
		{
			dirty = true;
		}
	}

	protected override void OnActive()
	{
		base.OnActive();
		itemTemplate.gameObject.SetActive(value: false);
		MsgCenter.UnRegister(1001, this);
		MsgCenter.Register<ESettingType, string>(1001, OnSettingChanged);
		dirty = true;
		RefreshItems();
	}

	protected override void OnUpdate(float dt)
	{
		base.OnUpdate(dt);
		RefreshItems();
	}

	private void RefreshItems()
	{
		Unit localPlayer = MonoSingletonT<UnitManager>.Instance.localPlayer;
		if (displayedPlayer != localPlayer || displayedPlayerUID != (localPlayer?.UID ?? 0))
		{
			ClearItems();
			displayedPlayer = localPlayer;
			displayedPlayerUID = localPlayer?.UID ?? 0;
		}
		bool flag = localPlayer != null && localPlayer.isActived && !localPlayer.IsDead && localPlayer.IsStudent;
		bool flag2 = flag && MonoSingletonT<ClassroomManager>.Instance.currentFloor == 10 && MonoSingletonT<ClassroomManager>.Instance.curState == EClassroomState.Classing;
		if (!dirty && displayedVersion == PlayerHudDurationSource.Version && flag == wasEligible && flag2 == wasExam && (!flag2 || displayedEpoch == ExamAuthority.Epoch) && UpdateTimes(flag2))
		{
			return;
		}
		dirty = false;
		displayedVersion = PlayerHudDurationSource.Version;
		wasEligible = flag;
		wasExam = flag2;
		displayedEpoch = ExamAuthority.Epoch;
		PlayerHudDurationSource.Collect(localPlayer, entries, inspirations);
		entries.Sort(AcquisitionOrder);
		activeKeys.Clear();
		foreach (HudDurationEntry entry in entries)
		{
			activeKeys.Add(entry.Key);
			if (!itemsByKey.TryGetValue(entry.Key, out var value))
			{
				if (pool.Count == 0 && itemTemplate == null)
				{
					Debug.LogError("[Port] HudDurationPanel.itemTemplate 为空，跳过计时项实例化");
					continue;
				}
				value = ((pool.Count > 0) ? pool.Pop() : UnityEngine.Object.Instantiate(itemTemplate, itemTemplate.transform.parent));
				items.Add(value);
				itemsByKey.Add(entry.Key, value);
				value.Refresh(entry);
				value.Show((float)(items.Count - 1) * RowStep);
			}
			else
			{
				value.Refresh(entry);
				if (value.IsExiting)
				{
					value.Show((float)items.IndexOf(value) * RowStep);
				}
			}
		}
		foreach (HudDurationItem item in items)
		{
			if (!activeKeys.Contains(item.Key))
			{
				item.Hide(OnItemHidden);
			}
		}
	}

	private bool UpdateTimes(bool exam)
	{
		if (entries.Count == 0)
		{
			return true;
		}
		double num = (exam ? NetworkTime.time : 0.0);
		double effectTime = PlayerHudDurationSource.EffectTime;
		foreach (HudDurationEntry entry in entries)
		{
			double num2 = entry.EndsAt - ((entry.Kind == HudDurationKind.Inspiration) ? num : effectTime);
			if (num2 <= 0.0 && (entry.Kind == HudDurationKind.Inspiration || entry.ID == 6101 || entry.ID == 6013))
			{
				return false;
			}
			itemsByKey[entry.Key].RefreshTime(num2, entry.Duration);
		}
		return true;
	}

	private static int CompareAcquiredTime(HudDurationEntry left, HudDurationEntry right)
	{
		int num = left.AcquiredAt.CompareTo(right.AcquiredAt);
		if (num != 0)
		{
			return num;
		}
		int kind = (int)left.Kind;
		num = kind.CompareTo((int)right.Kind);
		if (num == 0)
		{
			return left.ID.CompareTo(right.ID);
		}
		return num;
	}

	private void OnItemHidden(HudDurationItem item)
	{
		itemsByKey.Remove(item.Key);
		items.Remove(item);
		item.ResetForPool();
		pool.Push(item);
		for (int i = 0; i < items.Count; i++)
		{
			items[i].SetRow((float)i * RowStep, animate: true);
		}
	}

	private void ClearItems()
	{
		foreach (HudDurationItem item in items)
		{
			item.ResetForPool();
			pool.Push(item);
		}
		items.Clear();
		itemsByKey.Clear();
		activeKeys.Clear();
		entries.Clear();
		inspirations.Clear();
		dirty = true;
		displayedPlayer = null;
		displayedPlayerUID = 0uL;
	}

	protected override void OnPassive()
	{
		MsgCenter.UnRegister(1001, this);
		ClearItems();
		base.OnPassive();
	}

	private void OnDisable()
	{
		ClearItems();
	}
}
