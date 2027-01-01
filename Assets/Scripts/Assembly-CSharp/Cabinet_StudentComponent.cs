using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using UnityEngine;

public class Cabinet_StudentComponent : UnitComponent, IInterectComponent, IUnitComponent, IComponent, IRecycle, IDisposable
{
	public void GetInterectShow(ref List<InterectData> interectDatas)
	{
		interectDatas.Clear();
		if (MonoSingletonT<ClassroomManager>.Instance.CanChangeIdentify(MonoSingletonT<UnitManager>.Instance.localPlayer, 2001))
		{
			interectDatas.Add(new InterectData(eCmdType.Interect1, SingletonT<LocalizationMgr>.Instance.GetText("Unit_ChangeIdentity_Student")));
		}
	}

	public void Interect(eCmdType cmdType, eClickType eClickType, float holdTime)
	{
		if (cmdType == eCmdType.Interect1 && eClickType == eClickType.Down)
		{
			MonoSingletonT<RoomManager>.Instance.ChangeIdentify(isTeacher: false);
		}
	}

	public void OnSelect(Unit from, RaycastHit hit)
	{
		if (!SingletonT<UIManager>.Instance.IsUIOpen(EUIWindowType.Interection))
		{
			SingletonT<UIManager>.Instance.ShowUI(EUIWindowType.Interection, new UIInterectData
			{
				Target = base.owner
			}).Forget();
			MsgCenter.Broadcast(310, argument0: true);
		}
	}

	public void OnDisSelect()
	{
		if (SingletonT<UIManager>.Instance.IsUIOpen(EUIWindowType.Interection))
		{
			SingletonT<UIManager>.Instance.CloseUI(EUIWindowType.Interection);
			MsgCenter.Broadcast(310, argument0: false);
		}
	}

	public void OnUse(bool use, bool result)
	{
	}
}
