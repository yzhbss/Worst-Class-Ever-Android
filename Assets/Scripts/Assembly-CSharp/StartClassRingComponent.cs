using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using UnityEngine;

public class StartClassRingComponent : UnitComponent, IInterectComponent, IUnitComponent, IComponent, IRecycle, IDisposable
{
	public const int UnitID = 4007;

	public void GetInterectShow(ref List<InterectData> interectDatas)
	{
		interectDatas.Clear();
		if (MonoSingletonT<ClassroomManager>.Instance.curState == EClassroomState.BeforeClass)
		{
			interectDatas.Add(new InterectData(eCmdType.Interect1, SingletonT<LocalizationMgr>.Instance.GetText("Unit_StartClass")));
		}
	}

	public void Interect(eCmdType cmdType, eClickType eClickType, float holdTime)
	{
		if (MonoSingletonT<ClassroomManager>.Instance.curState == EClassroomState.BeforeClass && cmdType == eCmdType.Interect1 && eClickType == eClickType.Down)
		{
			MonoSingletonT<ClassroomManager>.Instance.SendStartClassMsg(base.owner.UID);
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
