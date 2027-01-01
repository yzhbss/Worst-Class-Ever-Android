using UnityEngine;

public class TargetComponent : UnitComponent
{
	public Unit curSelectTarget;

	public GameObject hitTarget;

	private bool isPauseSearch;

	private int _itemInteractionFrame = -1;

	public bool IsSearchPaused => isPauseSearch;

	public bool HasItemInteractionTarget
	{
		get
		{
			if (!IsItemInteractionTarget(curSelectTarget))
			{
				return _itemInteractionFrame == Time.frameCount;
			}
			return true;
		}
	}

	private static bool IsItemInteractionTarget(Unit target)
	{
		if (target != null)
		{
			if (target.UnitType != EUnitType.StudentStudyItem && target.UnitType != EUnitType.StudentTrickItem && target.UnitSubType != EUnitSubType.Drawer)
			{
				return target.UnitSubType == EUnitSubType.ToiletDrawer;
			}
			return true;
		}
		return false;
	}

	public override void OnActive()
	{
		base.OnActive();
		MsgCenter.Register<ulong, int>(330, OnHoldItem);
		MsgCenter.Register(332, ClearInvalidSelection);
		MsgCenter.Register<ulong, Transform>(2020, OnUnitParentChanged);
		if (base.owner.isLocalPlayer)
		{
			MonoSingletonT<InputManager>.Instance.UseInputSuspended += ClearSelection;
		}
	}

	private void OnHoldItem(ulong unitUID, int itemID)
	{
		ClearInvalidSelection();
	}

	private void OnUnitParentChanged(ulong unitUID, Transform oldParent)
	{
		if (base.owner == null || !base.owner.isActived || MonoSingletonT<UnitManager>.Instance == null || base.owner != MonoSingletonT<UnitManager>.Instance.localPlayer || curSelectTarget == null || curSelectTarget.UID == unitUID || curSelectTarget.transform == null || oldParent == null)
		{
			return;
		}
		Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(unitUID);
		if (unitByUID != null && !(unitByUID.transform == null))
		{
			Transform transform = curSelectTarget.transform;
			if (oldParent.IsChildOf(transform) && !unitByUID.transform.IsChildOf(transform))
			{
				unitByUID.GetComponent<ModelComponent>()?.SelectModel(select: false);
			}
		}
	}

	private void ClearInvalidSelection()
	{
		if (curSelectTarget != null && !MonoSingletonT<TargetManager>.Instance.TargetCanBeSelectedByLocalPlayer(curSelectTarget))
		{
			deselectTarget();
		}
	}

	public override void OnPassive()
	{
		if (MonoSingletonT<InputManager>.IsSingletonActive())
		{
			MonoSingletonT<InputManager>.Instance.UseInputSuspended -= ClearSelection;
		}
		base.OnPassive();
		MsgCenter.UnRegister(330, this);
		MsgCenter.UnRegister(332, this);
		MsgCenter.UnRegister(2020, this);
		if (curSelectTarget != null)
		{
			deselectTarget();
		}
	}

	public override void OnRecycle()
	{
		base.OnRecycle();
		curSelectTarget = null;
		hitTarget = null;
		isPauseSearch = false;
		_itemInteractionFrame = -1;
	}

	public override void OnUpdate(float iDt)
	{
		base.OnUpdate(iDt);
		if (base.owner != MonoSingletonT<UnitManager>.Instance.localPlayer)
		{
			return;
		}
		if (!MonoSingletonT<InputManager>.Instance.CanUseItemInput)
		{
			if (curSelectTarget != null)
			{
				deselectTarget();
			}
		}
		else
		{
			ClearInvalidSelection();
			searchTarget();
		}
	}

	public void PauseSearch()
	{
		isPauseSearch = true;
	}

	public void ResumeSearch()
	{
		isPauseSearch = false;
	}

	private void searchTarget()
	{
		if (isPauseSearch)
		{
			return;
		}
		Unit unit = MonoSingletonT<TargetManager>.Instance.SearchInterectTarget(out var hit);
		if (unit != null)
		{
			if (unit == curSelectTarget)
			{
				if (hitTarget != hit.collider.gameObject)
				{
					hitTarget = hit.collider.gameObject;
					unit.GetComponent<ElevatorComponent>()?.RefreshSelectedButton(hit);
				}
			}
			else
			{
				if (curSelectTarget != null)
				{
					deselectTarget();
				}
				selectTarget(unit, hit);
			}
		}
		else if (curSelectTarget != null)
		{
			deselectTarget();
		}
	}

	private void selectTarget(Unit unit, RaycastHit hit)
	{
		curSelectTarget = unit;
		hitTarget = hit.collider.gameObject;
		curSelectTarget.GetComponent<IInterectComponent>()?.OnSelect(base.owner, hit);
		if (unit.UnitSubType != EUnitSubType.Elevator && unit.GetComponent<CampusRetractableGateComponent>() == null)
		{
			unit.GetComponent<ModelComponent>()?.SelectModel(select: true);
		}
	}

	private void deselectTarget()
	{
		if (IsItemInteractionTarget(curSelectTarget))
		{
			_itemInteractionFrame = Time.frameCount;
		}
		curSelectTarget?.GetComponent<IInterectComponent>()?.OnDisSelect();
		curSelectTarget?.GetComponent<ModelComponent>()?.SelectModel(select: false);
		hitTarget = null;
		curSelectTarget = null;
	}

	public void ClearSelection()
	{
		deselectTarget();
	}
}
