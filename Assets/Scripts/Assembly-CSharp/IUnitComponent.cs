using System;

public interface IUnitComponent : IComponent, IRecycle, IDisposable
{
	Unit owner { get; set; }

	void Init(Unit owner);

	void OnBindObj(ObjectModel obj);

	void OnDisBindObj(ObjectModel obj);

	void Back();

	void OnUpdate(float iDt);

	void OnFixedUpdate(float iDt);

	void OnLateUpdate(float iDt);

	void OnResetData();
}
