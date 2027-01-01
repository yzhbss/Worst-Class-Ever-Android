using System;
using UnityEngine;

internal static class PlayerMovementProbe
{
	private static RaycastHit[] hits = new RaycastHit[16];

	internal static bool TryCast(PhysicsScene scene, Vector3 origin, Vector3 direction, out RaycastHit hit, float distance, int mask, float radius = 0f, Transform ignoreRoot = null)
	{
		bool flag = ((radius > 0f) ? scene.SphereCast(origin, radius, direction, out hit, distance, mask, QueryTriggerInteraction.Ignore) : scene.Raycast(origin, direction, out hit, distance, mask, QueryTriggerInteraction.Ignore));
		if (!flag || !Ignored(hit.collider, ignoreRoot))
		{
			return flag;
		}
		int num;
		while (true)
		{
			num = ((radius > 0f) ? scene.SphereCast(origin, radius, direction, hits, distance, mask, QueryTriggerInteraction.Ignore) : scene.Raycast(origin, direction, hits, distance, mask, QueryTriggerInteraction.Ignore));
			if (num < hits.Length)
			{
				break;
			}
			Array.Resize(ref hits, hits.Length * 2);
		}
		hit = default;
		float num2 = float.PositiveInfinity;
		for (int i = 0; i < num; i++)
		{
			RaycastHit raycastHit = hits[i];
			if (!(raycastHit.distance >= num2) && !Ignored(raycastHit.collider, ignoreRoot))
			{
				hit = raycastHit;
				num2 = raycastHit.distance;
			}
		}
		return num2 < float.PositiveInfinity;
	}

	internal static bool Ignored(Collider collider, Transform ignoreRoot)
	{
		if (collider == null || (ignoreRoot != null && collider.transform.IsChildOf(ignoreRoot)))
		{
			return true;
		}
		ObjectModel componentInParent = collider.GetComponentInParent<ObjectModel>();
		if (componentInParent != null)
		{
			return componentInParent.GroundItemMovement != null;
		}
		return false;
	}
}
