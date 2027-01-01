using System.Collections.Generic;
using Rewired;
using UnityEngine;
using UnityEngine.UI;

public class UIKeyTips : UIPanel
{
	public List<JKeyPairT<eCmdType, string>> keyBoardCmdTypeTips;

	public List<JKeyPairT<eCmdType, string>> joystickCmdTypeTips;

	public UILableListCtrl keyList;

	private void OnEnable()
	{
		MsgCenter.Register(151, RefreshKeyTips);
		RefreshKeyTips();
	}

	private void OnDisable()
	{
		MsgCenter.UnRegister(151, this);
	}

	public void RefreshKeyTips()
	{
		List<JKeyPairT<eCmdType, string>> list = ((InputManager.currentControllerType == ControllerType.Joystick) ? joystickCmdTypeTips : keyBoardCmdTypeTips);
		for (int i = 0; i < list.Count; i++)
		{
			UIKeyBindCtrl uIKeyBindCtrl = (UIKeyBindCtrl)keyList.GetCtrlByIdx(i);
			uIKeyBindCtrl.UpdateCmdType(list[i].Key, list[i].Value);
			if (!uIKeyBindCtrl.GetVisible())
			{
				uIKeyBindCtrl.SetVisible(value: true);
			}
		}
		for (int j = list.Count; j < keyList.GetLength(); j++)
		{
			UILableCtrl ctrlByIdx = keyList.GetCtrlByIdx(j);
			if (ctrlByIdx.GetVisible())
			{
				ctrlByIdx.SetVisible(value: false);
			}
		}
		LayoutRebuilder.MarkLayoutForRebuild((RectTransform)keyList.transform);
	}
}
