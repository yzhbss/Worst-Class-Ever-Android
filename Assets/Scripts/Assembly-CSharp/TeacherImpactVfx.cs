using System;
using UnityEngine;

public sealed class TeacherImpactVfx : MonoBehaviour
{
	private float age;

	private float radius;

	private LineRenderer ring;

	private Material material;

	public static void Play(Vector3 position, float radius)
	{
		GameObject gameObject = new GameObject("Teacher impact chalk burst");
		gameObject.transform.position = position;
		TeacherImpactVfx teacherImpactVfx = gameObject.AddComponent<TeacherImpactVfx>();
		teacherImpactVfx.radius = Mathf.Max(0.1f, radius);
		teacherImpactVfx.ring = gameObject.AddComponent<LineRenderer>();
		teacherImpactVfx.material = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
		teacherImpactVfx.ring.sharedMaterial = teacherImpactVfx.material;
		teacherImpactVfx.ring.useWorldSpace = false;
		teacherImpactVfx.ring.loop = true;
		teacherImpactVfx.ring.positionCount = 48;
		ParticleSystem particleSystem = gameObject.AddComponent<ParticleSystem>();
		particleSystem.Stop(withChildren: true, ParticleSystemStopBehavior.StopEmittingAndClear);
		ParticleSystem.MainModule main = particleSystem.main;
		main.loop = false;
		main.duration = 0.12f;
		main.startLifetime = new ParticleSystem.MinMaxCurve(0.15f, 0.4f);
		main.startSpeed = new ParticleSystem.MinMaxCurve(1f, radius * 4f);
		main.startSize = new ParticleSystem.MinMaxCurve(0.025f, 0.09f);
		main.startColor = new Color(0.84f, 0.88f, 0.78f, 0.65f);
		ParticleSystem.EmissionModule emission = particleSystem.emission;
		emission.rateOverTime = 0f;
		emission.SetBursts(new ParticleSystem.Burst[1]
		{
			new ParticleSystem.Burst(0f, 32)
		});
		ParticleSystem.ShapeModule shape = particleSystem.shape;
		shape.shapeType = ParticleSystemShapeType.Sphere;
		shape.radius = 0.08f;
		particleSystem.GetComponent<ParticleSystemRenderer>().sharedMaterial = teacherImpactVfx.material;
		particleSystem.Play();
	}

	private void Update()
	{
		age += Time.deltaTime;
		float num = Mathf.Clamp01(age / 0.35f);
		ring.widthMultiplier = Mathf.Lerp(0.045f, 0f, num);
		LineRenderer lineRenderer = ring;
		Color startColor = (ring.endColor = new Color(0.86f, 0.96f, 0.8f, 1f - num));
		lineRenderer.startColor = startColor;
		for (int i = 0; i < 48; i++)
		{
			float f = (float)i * MathF.PI * 2f / 48f;
			ring.SetPosition(i, new Vector3(Mathf.Cos(f), 0f, Mathf.Sin(f)) * (radius * num));
		}
		if (age > 0.6f)
		{
			UnityEngine.Object.Destroy(base.gameObject);
		}
	}

	private void OnDestroy()
	{
		if (material != null)
		{
			UnityEngine.Object.Destroy(material);
		}
	}
}
