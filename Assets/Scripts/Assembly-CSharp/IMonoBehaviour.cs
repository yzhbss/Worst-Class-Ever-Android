using System;
using UnityEngine;

public interface IMonoBehaviour : IEntityUpdate, IEntityFixedUpdate, IEntityLateUpdate, IRecycle, IDisposable
{
	GameObject gameObject { get; }

	Transform transform { get; }

	bool isActived { get; }

	void SetActive(bool active);
}
