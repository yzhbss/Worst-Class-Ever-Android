using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(MeshCollider))]
public sealed class SurveillanceLightTrigger : MonoBehaviour
{
	private readonly HashSet<Collider> contacts = new HashSet<Collider>();

	private MeshCollider beam;

	public void SetDetecting(bool detecting)
	{
		if (beam == null)
		{
			beam = GetComponent<MeshCollider>();
		}
		if (beam.enabled != detecting)
		{
			beam.enabled = detecting;
			if (!detecting)
			{
				contacts.Clear();
			}
		}
	}

	private void OnTriggerEnter(Collider other)
	{
		contacts.Add(other);
	}

	private void OnTriggerExit(Collider other)
	{
		contacts.Remove(other);
	}

	private void OnDisable()
	{
		contacts.Clear();
	}

	public bool TryGetContactPoint(Transform part, Vector3 lens, out Vector3 point)
	{
		point = default;
		if (part == null || !part.TryGetComponent<Collider>(out var component) || !component.enabled || !part.gameObject.activeInHierarchy || !contacts.Contains(component))
		{
			return false;
		}
		if (beam == null || !beam.enabled || !Physics.ComputePenetration(beam, base.transform.position, base.transform.rotation, component, part.position, part.rotation, out var _, out var _))
		{
			return false;
		}
		point = component.ClosestPoint(beam.ClosestPoint(component.ClosestPoint(lens)));
		return true;
	}
}
