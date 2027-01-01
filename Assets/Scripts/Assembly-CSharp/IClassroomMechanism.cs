using System;
using UnityEngine;

public interface IClassroomMechanism : IUnitComponent, IComponent, IRecycle, IDisposable
{
	bool CanPreviewAvailability { get; }

	void PreviewAvailability();

	bool CanBeSelectedBy(Unit player);

	bool CanActivateBy(Unit player, Vector3 hitPoint);

	void ActivateMechanism(Unit teacher);

	bool TryDebugActivate(Unit teacher);

	void RefreshMechanismAvailability();

	void ResetMechanismForRound();
}
