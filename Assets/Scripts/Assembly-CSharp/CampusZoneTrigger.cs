using UnityEngine;

[DisallowMultipleComponent]
public sealed class CampusZoneTrigger : MonoBehaviour
{
	private bool changed;

	internal static CampusZoneTrigger Bind(BoxCollider zone)
	{
		if (zone == null || !zone.isTrigger)
		{
			return null;
		}
		if (!zone.TryGetComponent<CampusZoneTrigger>(out var component))
		{
			component = zone.gameObject.AddComponent<CampusZoneTrigger>();
		}
		component.changed = true;
		return component;
	}

	private void OnEnable()
	{
		changed = true;
	}

	private void OnTriggerEnter(Collider other)
	{
		MarkCharacter(other);
	}

	private void OnTriggerExit(Collider other)
	{
		MarkCharacter(other);
	}

	private void MarkCharacter(Collider other)
	{
		if ((CampusScannerComponent.CharacterLayers & (1 << other.gameObject.layer)) != 0)
		{
			changed = true;
		}
	}

	internal bool ConsumeChange()
	{
		bool result = changed;
		changed = false;
		return result;
	}
}
