using System.Collections.Generic;
using UnityEngine;

public sealed class ProjectileTrailVfx : MonoBehaviour
{
	[SerializeField]
	private ParticleSystem trailTemplate;

	[SerializeField]
	private Color trailColor = Color.white;

	private readonly Stack<ParticleSystem> available = new Stack<ParticleSystem>();

	private readonly List<ParticleSystem> instances = new List<ParticleSystem>();

	private ParticleSystem activeTrail;

	private bool restartAfterTeleport;

	public void SetTrailPlaying(bool playing)
	{
		if (!playing)
		{
			ReleaseTail();
		}
		else if (!(activeTrail != null) && !(trailTemplate == null) && base.gameObject.activeInHierarchy)
		{
			while (available.Count > 0 && activeTrail == null)
			{
				activeTrail = available.Pop();
			}
			if (activeTrail == null)
			{
				activeTrail = Object.Instantiate(trailTemplate);
				activeTrail.name = "Basic Trail Taper (Pooled)";
				activeTrail.gameObject.AddComponent<ProjectileTrailParticle>().Owner = this;
				instances.Add(activeTrail);
			}
			activeTrail.GetComponent<ProjectileTrailParticle>().Draining = false;
			restartAfterTeleport = false;
			activeTrail.transform.SetPositionAndRotation(base.transform.position, base.transform.rotation);
			activeTrail.transform.localScale = base.transform.lossyScale;
			activeTrail.gameObject.SetActive(value: true);
			activeTrail.Stop(withChildren: true, ParticleSystemStopBehavior.StopEmittingAndClear);
			ParticleSystem.MainModule main = activeTrail.main;
			main.startColor = trailColor;
			ParticleSystem.TrailModule trails = activeTrail.trails;
			trails.attachRibbonsToTransform = true;
			activeTrail.Play(withChildren: true);
		}
	}

	public void SetColor(Color color)
	{
		trailColor = color;
		if (!(activeTrail == null))
		{
			ParticleSystem.MainModule main = activeTrail.main;
			main.startColor = color;
		}
	}

	public void ClearForTeleport()
	{
		if (!(activeTrail == null))
		{
			activeTrail.Stop(withChildren: true, ParticleSystemStopBehavior.StopEmittingAndClear);
			restartAfterTeleport = true;
		}
	}

	internal void FollowProjectile(ParticleSystem tail)
	{
		if (!(tail != activeTrail))
		{
			tail.transform.SetPositionAndRotation(base.transform.position, base.transform.rotation);
			if (restartAfterTeleport)
			{
				tail.Play(withChildren: true);
				restartAfterTeleport = false;
			}
		}
	}

	private void ReleaseTail()
	{
		if (!(activeTrail == null))
		{
			ParticleSystem particleSystem = activeTrail;
			activeTrail = null;
			restartAfterTeleport = false;
			particleSystem.gameObject.SetActive(value: true);
			ParticleSystem.TrailModule trails = particleSystem.trails;
			trails.attachRibbonsToTransform = false;
			particleSystem.GetComponent<ProjectileTrailParticle>().Draining = true;
			particleSystem.Stop(withChildren: true, ParticleSystemStopBehavior.StopEmitting);
			if (!particleSystem.IsAlive(withChildren: true))
			{
				ReturnToPool(particleSystem);
			}
		}
	}

	internal void ReturnToPool(ParticleSystem tail)
	{
		ProjectileTrailParticle component = tail.GetComponent<ProjectileTrailParticle>();
		if (component.Draining)
		{
			component.Draining = false;
			tail.Stop(withChildren: true, ParticleSystemStopBehavior.StopEmittingAndClear);
			tail.gameObject.SetActive(value: false);
			available.Push(tail);
		}
	}

	private void OnDisable()
	{
		ReleaseTail();
	}

	private void OnDestroy()
	{
		foreach (ParticleSystem instance in instances)
		{
			if (instance != null)
			{
				Object.Destroy(instance.gameObject);
			}
		}
		instances.Clear();
		available.Clear();
	}
}
