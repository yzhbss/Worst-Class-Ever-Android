using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

public sealed class VoiceSpeakerPanel : UIPanel
{
	[SerializeField]
	[FormerlySerializedAs("itemTemplate")]
	private RectTransform speakerRow;

	[SerializeField]
	private Image meterFill;

	private readonly List<VoiceActivity> activities = new List<VoiceActivity>();

	protected override void Initialize()
	{
		base.Initialize();
		HideSpeaker();
	}

	protected override void OnUpdate(float dt)
	{
		base.OnUpdate(dt);
		if (!TryGetLocalLevel(out var level))
		{
			HideSpeaker();
			return;
		}
		meterFill.fillAmount = Mathf.MoveTowards(meterFill.fillAmount, level, Time.unscaledDeltaTime * 5f);
		speakerRow.gameObject.SafeSetActive(isActive: true);
	}

	private bool TryGetLocalLevel(out float level)
	{
		level = 0f;
		Unit unit = (MonoSingletonT<UnitManager>.IsSingletonActive() ? MonoSingletonT<UnitManager>.Instance.localPlayer : null);
		if (unit == null || !unit.isActived || !MonoSingletonT<VoiceManager>.IsSingletonActive())
		{
			return false;
		}
		VoiceManager instance = MonoSingletonT<VoiceManager>.Instance;
		if (instance.UsesPushToTalk && !instance.IsPushToTalkPressed)
		{
			return false;
		}
		instance.CollectVoiceActivity(activities);
		foreach (VoiceActivity activity in activities)
		{
			if (activity.IsLocal)
			{
				level = activity.Level;
				return true;
			}
		}
		return false;
	}

	private void HideSpeaker()
	{
		meterFill.fillAmount = 0f;
		speakerRow.gameObject.SafeSetActive(isActive: false);
	}

	private void OnDisable()
	{
		HideSpeaker();
	}
}
