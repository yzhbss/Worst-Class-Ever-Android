using UnityEngine;

public sealed class ProjectileTrailParticle : MonoBehaviour
{
	internal ProjectileTrailVfx Owner;

	internal bool Draining;

	private void LateUpdate()
	{
		if (!Draining && Owner != null)
		{
			Owner.FollowProjectile(GetComponent<ParticleSystem>());
		}
	}

	private void OnParticleSystemStopped()
	{
		if (Draining)
		{
			if (Owner != null)
			{
				Owner.ReturnToPool(GetComponent<ParticleSystem>());
			}
			else
			{
				Object.Destroy(base.gameObject);
			}
		}
	}
}
