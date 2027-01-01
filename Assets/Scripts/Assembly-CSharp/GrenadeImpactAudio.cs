using System;
using FMOD.Studio;
using UnityEngine;

public sealed class GrenadeImpactAudio : MonoBehaviour
{
	private const float MinImpactSpeed = 0.8f;

	private const float FullImpactSpeed = 8f;

	private const float ContactTolerance = 0.025f;

	private const double ImpactSoundCooldown = 0.1;

	private RaycastHit[] sweepHits = new RaycastHit[8];

	private BoxCollider[] shapes;

	private Rigidbody body;

	private bool thrown;

	private Collider lastContact;

	private Vector3 lastContactPosition;

	private Vector3 lastContactNormal;

	private double nextImpactSoundTime = double.NegativeInfinity;

	private void Awake()
	{
		body = GetComponent<Rigidbody>();
		shapes = GetComponentsInChildren<BoxCollider>(includeInactive: true);
	}

	public void BeginThrow()
	{
		thrown = true;
	}

	public void EndThrow()
	{
		thrown = false;
		lastContact = null;
		nextImpactSoundTime = double.NegativeInfinity;
	}

	private void OnCollisionEnter(Collision collision)
	{
		if (thrown && !(body == null) && !body.isKinematic && collision.contactCount != 0)
		{
			ContactPoint contact = collision.GetContact(0);
			RememberContact(collision.collider, base.transform.position, contact.normal);
			PlayImpact(contact.point, Mathf.Abs(Vector3.Dot(collision.relativeVelocity, contact.normal)));
		}
	}

	public void PlayVisualContact(Vector3 desired, float deltaTime)
	{
		if (!thrown || body == null || !body.isKinematic || deltaTime <= 0f)
		{
			return;
		}
		Vector3 position = base.transform.position;
		Vector3 vector = desired - position;
		float magnitude = vector.magnitude;
		if (magnitude < 0.0001f)
		{
			return;
		}
		Vector3 vector2 = vector / magnitude;
		RaycastHit raycastHit = default;
		float num = magnitude + 0.025f;
		BoxCollider[] array = shapes;
		foreach (BoxCollider boxCollider in array)
		{
			if (!boxCollider.enabled || boxCollider.isTrigger || !boxCollider.gameObject.activeInHierarchy)
			{
				continue;
			}
			Vector3 lossyScale = boxCollider.transform.lossyScale;
			Vector3 halfExtents = Vector3.Scale(boxCollider.size * 0.5f, new Vector3(Mathf.Abs(lossyScale.x), Mathf.Abs(lossyScale.y), Mathf.Abs(lossyScale.z)));
			Vector3 center = boxCollider.transform.TransformPoint(boxCollider.center);
			int num2;
			while ((num2 = Physics.BoxCastNonAlloc(center, halfExtents, vector2, sweepHits, boxCollider.transform.rotation, num, -1, QueryTriggerInteraction.Ignore)) == sweepHits.Length)
			{
				Array.Resize(ref sweepHits, num2 * 2);
			}
			for (int j = 0; j < num2; j++)
			{
				RaycastHit raycastHit2 = sweepHits[j];
				Collider collider = raycastHit2.collider;
				if (!(collider == null) && !(raycastHit2.distance <= 0f) && !(raycastHit2.distance >= num) && !(Vector3.Dot(vector2, raycastHit2.normal) >= -0.01f) && !collider.transform.IsChildOf(base.transform) && !Physics.GetIgnoreLayerCollision(boxCollider.gameObject.layer, collider.gameObject.layer) && ((boxCollider.excludeLayers.value | body.excludeLayers.value) & (1 << collider.gameObject.layer)) == 0 && !Physics.GetIgnoreCollision(boxCollider, collider))
				{
					raycastHit = raycastHit2;
					num = raycastHit2.distance;
				}
			}
		}
		if (lastContact != null && Vector3.Dot(position - lastContactPosition, lastContactNormal) > 0.025f)
		{
			lastContact = null;
		}
		if (!(raycastHit.collider == null) && (!(raycastHit.collider == lastContact) || !(Vector3.Dot(raycastHit.normal, lastContactNormal) >= 0.9f)))
		{
			Vector3 vector3 = ((raycastHit.rigidbody != null) ? raycastHit.rigidbody.GetPointVelocity(raycastHit.point) : Vector3.zero);
			float num3 = 0f - Vector3.Dot(vector / deltaTime - vector3, raycastHit.normal);
			if (!(num3 < 0.8f))
			{
				RememberContact(raycastHit.collider, position + vector2 * num, raycastHit.normal);
				PlayImpact(raycastHit.point, num3);
			}
		}
	}

	private void RememberContact(Collider other, Vector3 position, Vector3 normal)
	{
		lastContact = other;
		lastContactPosition = position;
		lastContactNormal = normal;
	}

	private void PlayImpact(Vector3 position, float speed)
	{
		if (speed < 0.8f)
		{
			return;
		}
		double realtimeSinceStartupAsDouble = Time.realtimeSinceStartupAsDouble;
		if (!(realtimeSinceStartupAsDouble < nextImpactSoundTime))
		{
			nextImpactSoundTime = realtimeSinceStartupAsDouble + 0.1;
			float strength = Mathf.InverseLerp(0.8f, 8f, speed);
			MonoSingletonT<AudioManager>.Instance.PlayOneShot(AudioEvents.sfx_GrenadeHit_sfx, position, (EventInstance instance) =>
			{
				instance.setVolume(Mathf.Lerp(0.18f, 1f, strength));
				instance.setPitch(Mathf.Lerp(1.12f, 0.9f, strength));
			});
		}
	}
}
