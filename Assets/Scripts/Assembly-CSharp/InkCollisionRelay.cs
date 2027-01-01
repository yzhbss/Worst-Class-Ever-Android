using System;
using UnityEngine;

public class InkCollisionRelay : MonoBehaviour
{
	public Action<Collider, Vector3> Hit;

	private void OnCollisionEnter(Collision collision)
	{
		if (collision.contactCount > 0)
		{
			ContactPoint contact = collision.GetContact(0);
			Hit?.Invoke(collision.collider, contact.point);
		}
	}

	private void OnTriggerEnter(Collider other)
	{
		Hit?.Invoke(other, other.ClosestPoint(base.transform.position));
	}
}
