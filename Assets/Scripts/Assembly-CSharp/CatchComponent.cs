using UnityEngine;

public class CatchComponent : UnitComponent
{
	public Unit catchedUnit;

	private float _catchInputUnlockTime;

	public ulong catchedUnitUID { get; private set; }

	internal bool LocalDropRequested { get; set; }

	public bool CanReleaseOrBindStudent
	{
		get
		{
			if (catchedUnitUID != 0L)
			{
				return Time.unscaledTime >= _catchInputUnlockTime;
			}
			return false;
		}
	}

	public override void OnActive()
	{
		base.OnActive();
		MsgCenter.Register<ulong, bool>(2017, OnPlayerUnitRemoved);
	}

	public override void OnPassive()
	{
		base.OnPassive();
		MsgCenter.UnRegister(2017, this);
	}

	private void OnPlayerUnitRemoved(ulong playerUID, bool isStudentPlayer)
	{
		if (base.owner != null && base.owner.isActived && base.owner.IsTeacher && catchedUnitUID != 0L && catchedUnitUID == playerUID)
		{
			ReleaseUnit(clearMount: false, sendMsg: false);
			if (base.owner.CurState() == 202)
			{
				base.owner.GetComponent<FsmComponent>()?.ForceExitState();
			}
		}
	}

	public void CatchUnit(Unit unit)
	{
		if (unit == null || catchedUnit == unit)
		{
			return;
		}
		catchedUnit = unit;
		catchedUnitUID = unit.UID;
		LocalDropRequested = false;
		if (base.owner.IsTeacher && base.owner.isLocalPlayer)
		{
			_catchInputUnlockTime = Time.unscaledTime + ConfigManager.TeacherSetting.catchInputDelay;
			float num = Mathf.Max(0f, SingletonT<RoomRuleDataManager>.Instance.GetCurrentFloatValue(ERoomRuleId.TeacherZBTLXH));
			if (num > 0f)
			{
				base.owner.GetComponent<SkillComponent>()?.UseSkillEnergy(num);
			}
			MonoSingletonT<InputManager>.Instance.QueueInteractionPulse();
			MonoSingletonT<AudioManager>.Instance.PlayOneShot(AudioEvents.sfx_ItemPickup_sfx);
		}
	}

	public void ReleaseUnit(bool clearMount, bool sendMsg)
	{
		if (clearMount && catchedUnit != null)
		{
			catchedUnit.ClearMountingPos(resetScale: true, sendMsg);
		}
		catchedUnit = null;
		catchedUnitUID = 0uL;
		LocalDropRequested = false;
		_catchInputUnlockTime = 0f;
	}

	public override void OnRecycle()
	{
		base.OnRecycle();
		MsgCenter.UnRegister(2017, this);
		ReleaseUnit(clearMount: false, sendMsg: false);
	}

	public override void OnResetData()
	{
		base.OnResetData();
		ReleaseUnit(clearMount: true, sendMsg: false);
	}
}
