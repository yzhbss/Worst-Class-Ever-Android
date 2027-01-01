using System.Collections.Generic;
using UnityEngine;

public class UIInterectionView : UIWindow
{
	private Unit curInterectUnit;

	public RectTransform rootTransform;

	public RectTransform rectTransform;

	public UILableListCtrl interectList;

	private int visibleRowCount;

	private UIInterectData mData;

	private bool isHolding;

	private float holdCount;

	private ulong curInterectUID;

	private float nextValidationTime;

	private const float ValidationInterval = 0.25f;

	private IInterectComponent interectComp;

	private List<InterectData> interectShowTool = new List<InterectData>();

	protected override void Initialize()
	{
		base.Initialize();
		base.m_WindowType = EUIWindowType.Interection;
		base.m_CanvasOrder = ECanvasOrderType.Menu;
		interectList.SetNeedCache(cache: true);
	}

	protected override void OnActive(IUIParam param)
	{
		MsgCenter.Register<eCmdType, eClickType, float>(100, GetCmdInput);
		MsgCenter.Register<ulong, int>(330, OnHoldItem);
		MsgCenter.Register(331, OnStopHoldItem);
		MsgCenter.Register<bool>(304, OnTeacherCatchStudent);
		PresentInteraction((UIInterectData)(object)param);
	}

	protected override void OnPassive()
	{
		base.OnPassive();
		MsgCenter.UnRegister(100, this);
		MsgCenter.UnRegister(330, this);
		MsgCenter.UnRegister(331, this);
		MsgCenter.UnRegister(304, this);
		isHolding = false;
		holdCount = 0f;
		nextValidationTime = 0f;
		mData = default;
		HideRowsAfter(0);
		HideInterect();
	}

	internal void PresentInteraction(UIInterectData data)
	{
		mData = data;
		isHolding = false;
		holdCount = 0f;
		nextValidationTime = Time.unscaledTime + 0.25f;
		ShowInterect(data.Target);
	}

	private void ShowInterect(Unit target)
	{
		curInterectUnit = target;
		curInterectUID = target.UID;
		interectComp = curInterectUnit.GetComponent<IInterectComponent>();
		showInterectList(target.UID);
	}

	private void OnHoldItem(ulong unitUID, int itemID)
	{
		RefreshInterect(curInterectUnit);
	}

	private void OnStopHoldItem()
	{
		RefreshInterect(curInterectUnit);
	}

	private void OnTeacherCatchStudent(bool isCatching)
	{
		RefreshInterect(curInterectUnit);
	}

	private void showInterectList(ulong uid)
	{
		if (curInterectUnit.UID == uid)
		{
			if (mData.InputHandledExternally && mData.BuildExternalPresentation != null)
			{
				interectShowTool.Clear();
				mData.BuildExternalPresentation(interectShowTool);
			}
			else
			{
				interectComp.GetInterectShow(ref interectShowTool);
			}
			RefreshRows();
		}
	}

	private void RefreshRows()
	{
		if (visibleRowCount == 0 && interectList.m_LablePrefab.GetVisible())
		{
			interectList.m_LablePrefab.SetVisible(value: false);
		}
		int num = visibleRowCount;
		HideRowsAfter(interectShowTool.Count);
		int num2 = (interectShowTool.Count - 1) * 30;
		for (int i = 0; i < interectShowTool.Count; i++)
		{
			UIInterectItemCtrl uIInterectItemCtrl = interectList.GetCtrlByIdx(i) as UIInterectItemCtrl;
			uIInterectItemCtrl.InitInterectItem(interectShowTool[i]);
			if (i >= num)
			{
				uIInterectItemCtrl.SetVisible(value: true);
			}
			if (num != interectShowTool.Count)
			{
				uIInterectItemCtrl.transform.SetLocalPositionY(num2 - i * 60);
			}
		}
		visibleRowCount = interectShowTool.Count;
	}

	private void HideRowsAfter(int count)
	{
		while (visibleRowCount > count)
		{
			visibleRowCount--;
			interectList.RemoveCtrl(interectList.m_Lables[visibleRowCount]);
		}
	}

	public void RefreshInterect(Unit target)
	{
		if (target != null && target.isActived && curInterectUnit == target && interectComp != null)
		{
			Unit localPlayer = MonoSingletonT<UnitManager>.Instance.localPlayer;
			if (localPlayer != null && (mData.InputHandledExternally || localPlayer.GetComponent<TargetComponent>()?.curSelectTarget == target))
			{
				showInterectList(target.UID);
			}
		}
	}

	public void RefreshDescription(Unit target, eCmdType command, string description)
	{
		if (target == null || !target.isActived || curInterectUnit != target || interectComp == null || MonoSingletonT<UnitManager>.Instance.localPlayer?.GetComponent<TargetComponent>()?.curSelectTarget != target)
		{
			return;
		}
		foreach (UILableCtrl lable in interectList.m_Lables)
		{
			if (lable is UIInterectItemCtrl uIInterectItemCtrl && uIInterectItemCtrl.gameObject.activeSelf && uIInterectItemCtrl.cmdType == command)
			{
				uIInterectItemCtrl.SetInteractionDescription(description);
				break;
			}
		}
	}

	public void HideInterect()
	{
		curInterectUnit = null;
		curInterectUID = 0uL;
		interectComp = null;
		CloseWindow();
	}

	protected override void OnLateUpdate(float iDt)
	{
		if (mData.InputHandledExternally)
		{
			if (curInterectUnit == null || !curInterectUnit.isActived)
			{
				SetVisible(value: false);
				curInterectUnit = null;
			}
		}
		else if (!(Time.unscaledTime < nextValidationTime))
		{
			nextValidationTime = Time.unscaledTime + 0.25f;
			if (!IsInteractionValid())
			{
				CloseInvalidInteraction();
			}
		}
	}

	private bool IsInteractionValid()
	{
		if (curInterectUnit == null || !curInterectUnit.isActived || curInterectUnit.IsDead || curInterectUID == 0L || curInterectUnit.UID != curInterectUID || interectComp == null)
		{
			return false;
		}
		Unit localPlayer = MonoSingletonT<UnitManager>.Instance.localPlayer;
		if (localPlayer == null || !localPlayer.isActived || localPlayer.IsDead || MonoSingletonT<InputManager>.Instance.PlayerInputContext != null || localPlayer.GetComponent<TargetComponent>()?.curSelectTarget != curInterectUnit)
		{
			return false;
		}
		return MonoSingletonT<TargetManager>.Instance.TargetCanBeSelectedByLocalPlayer(curInterectUnit);
	}

	private void CloseInvalidInteraction()
	{
		isHolding = false;
		holdCount = 0f;
		if (MonoSingletonT<InputManager>.Instance.PlayerInputContext == null)
		{
			MsgCenter.Broadcast(310, argument0: false);
			MsgCenter.Broadcast(MsgID.OnHoldStateChanged, argument0: false, 0f);
		}
		HideInterect();
	}

	protected override void OnUpdate(float iDt)
	{
		base.OnUpdate(iDt);
		if (isHolding)
		{
			holdCount += iDt;
		}
	}

	private void GetCmdInput(eCmdType cmdType, eClickType clickType, float holdTime)
	{
		if (mData.InputHandledExternally)
		{
			return;
		}
		Unit localPlayer = MonoSingletonT<UnitManager>.Instance.localPlayer;
		if (localPlayer != null && localPlayer.GetComponent<BeCatchedComponent>()?.HandleNpcShieldInput(cmdType, clickType) == true)
		{
			isHolding = false;
			holdCount = 0f;
		}
		else
		{
			if (cmdType != eCmdType.Interect1)
			{
				return;
			}
			if (IsInteractionValid())
			{
				foreach (UILableCtrl lable in interectList.m_Lables)
				{
					if (lable is UIInterectItemCtrl { isActiveAndEnabled: not false } uIInterectItemCtrl && uIInterectItemCtrl.cmdType == cmdType)
					{
						if (clickType == eClickType.Down)
						{
							isHolding = true;
						}
						if (clickType == eClickType.Release)
						{
							isHolding = false;
							holdCount = 0f;
						}
						if (uIInterectItemCtrl.InterectPress(clickType, holdCount))
						{
							interectComp.Interect(cmdType, clickType, holdCount);
							break;
						}
					}
				}
				return;
			}
			CloseInvalidInteraction();
		}
	}

	public void ClearSelect()
	{
		curInterectUnit = null;
		isHolding = false;
		holdCount = 0f;
	}
}
