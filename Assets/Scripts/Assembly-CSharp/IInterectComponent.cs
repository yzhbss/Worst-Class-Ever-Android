using System;
using System.Collections.Generic;
using UnityEngine;

public interface IInterectComponent : IUnitComponent, IComponent, IRecycle, IDisposable
{
	void GetInterectShow(ref List<InterectData> interectDatas);

	void Interect(eCmdType cmdType, eClickType eClickType, float holdTime);

	void OnSelect(Unit from, RaycastHit hit);

	void OnDisSelect();

	void OnUse(bool use, bool result);
}
