using System.Collections.Generic;
using UnityEngine;

public class UIPopNoticeView : UIWindow
{
	public UILableListCtrl commonNotifyList;

	private Dictionary<EGameNotifyType, UI_NotifyInfo> _notifyDict = new Dictionary<EGameNotifyType, UI_NotifyInfo>();

	protected override void Initialize()
	{
		base.Initialize();
		base.m_WindowType = EUIWindowType.PopNotice;
		base.m_CanvasOrder = ECanvasOrderType.PopUp;
	}

	protected override void OnActive()
	{
		base.OnActive();
		RegistAction();
	}

	protected override void OnPassive()
	{
		base.OnPassive();
		UnRegistAction();
	}

	protected override void OnRecycle()
	{
		base.OnRecycle();
	}

	private void RegistAction()
	{
		MsgCenter.Register<string, Sprite, float>(420, OnReceiveCommonNotify);
	}

	private void UnRegistAction()
	{
		MsgCenter.UnRegister(420, this);
	}

	private void OnReceiveCommonNotify(string desc, Sprite icon, float duration)
	{
		UI_CommonNotifyInfo uI_CommonNotifyInfo = commonNotifyList.GetCtrlByIdx(0) as UI_CommonNotifyInfo;
		if (!(uI_CommonNotifyInfo == null))
		{
			uI_CommonNotifyInfo.SetInfo(desc, icon, duration);
			uI_CommonNotifyInfo.SafeSetActive(active: true);
			uI_CommonNotifyInfo.StartAnim();
		}
	}
}
