using TMPro;
using UnityEngine;

public class TeacherComputerComponent : UnitComponent
{
	public ClassroomComputerManager computerManager;

	public ComputerStationConfig config;

	private TextMeshPro screenText;

	private bool IsComputerClass()
	{
		ClassroomManager instance = MonoSingletonT<ClassroomManager>.Instance;
		if (instance != null)
		{
			return instance.currentFloor == 5;
		}
		return false;
	}

	public override void OnUpdate(float iDt)
	{
		base.OnUpdate(iDt);
		if (base.IsActive && screenText != null && screenText.enabled != IsComputerClass())
		{
			RefreshPlayingGameCount();
		}
	}

	public override void OnActive()
	{
		base.OnActive();
		computerManager = MonoSingletonT<ClassroomComputerManager>.Instance;
		MsgCenter.Register<int>(303, OnPlayingGameCountChanged);
		RefreshPlayingGameCount();
	}

	public override void OnBindObj(ObjectModel obj)
	{
		base.OnBindObj(obj);
		Transform transform = obj?.GetPart(EUnitPartType.Part1);
		if (transform == null && obj != null)
		{
			UnitPart[] componentsInChildren = obj.GetComponentsInChildren<UnitPart>(includeInactive: true);
			foreach (UnitPart unitPart in componentsInChildren)
			{
				if (unitPart.PartType == EUnitPartType.Part1)
				{
					transform = unitPart.transform;
					break;
				}
			}
		}
		screenText = ((transform != null) ? transform.GetComponent<TextMeshPro>() : null);
		RefreshPlayingGameCount();
	}

	public override void OnDisBindObj(ObjectModel obj)
	{
		screenText = null;
		base.OnDisBindObj(obj);
	}

	public override void OnPassive()
	{
		MsgCenter.UnRegister(303, this);
		if (screenText != null)
		{
			screenText.text = string.Empty;
			screenText.enabled = false;
		}
		base.OnPassive();
	}

	public override void OnRecycle()
	{
		MsgCenter.UnRegister(303, this);
		screenText = null;
		config = null;
		computerManager = null;
		base.owner = null;
		base.OnRecycle();
	}

	private void OnPlayingGameCountChanged(int count)
	{
		if (screenText != null)
		{
			bool flag = IsComputerClass();
			screenText.enabled = flag;
			screenText.text = (flag ? string.Format(SingletonT<LocalizationMgr>.Instance.GetText("UI_TeacherComputer_PlayingGameCount"), count) : string.Empty);
		}
	}

	private void RefreshPlayingGameCount()
	{
		OnPlayingGameCountChanged((computerManager != null) ? computerManager.PlayingGameCount : 0);
	}
}
