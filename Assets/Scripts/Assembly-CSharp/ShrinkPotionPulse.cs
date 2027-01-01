using UnityEngine;
using UnityEngine.SceneManagement;

internal static class ShrinkPotionPulse
{
	private const float Lifetime = 0.36f;

	private static readonly AnimationCurve FadeSize = AnimationCurve.Linear(0f, 1f, 1f, 0f);

	internal static void Play(Transform player, float height, bool shrinking)
	{
		Material pulseMaterial = ConfigManager.PlayerSetting.shrinkPotion.pulseMaterial;
		if (!(pulseMaterial == null))
		{
			GameObject gameObject = new GameObject(shrinking ? "Shrink potion - contract" : "Shrink potion - expand");
			UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(gameObject, player.gameObject.scene);
			gameObject.transform.SetPositionAndRotation(player.position, player.rotation);
			ParticleSystem particleSystem = gameObject.AddComponent<ParticleSystem>();
			particleSystem.Stop(withChildren: true, ParticleSystemStopBehavior.StopEmittingAndClear);
			ParticleSystem.MainModule main = particleSystem.main;
			main.loop = false;
			main.duration = 0.36f;
			main.startLifetime = 0.36f;
			main.startSpeed = 0f;
			main.stopAction = ParticleSystemStopAction.Destroy;
			ParticleSystem.EmissionModule emission = particleSystem.emission;
			emission.enabled = false;
			ParticleSystem.SizeOverLifetimeModule sizeOverLifetime = particleSystem.sizeOverLifetime;
			sizeOverLifetime.enabled = true;
			sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, FadeSize);
			particleSystem.GetComponent<ParticleSystemRenderer>().sharedMaterial = pulseMaterial;
			particleSystem.Play();
			for (int i = 0; i < 32; i++)
			{
				float f = (float)i * 2.4f;
				Vector3 vector = new Vector3(0.24f * Mathf.Cos(f), 0.2f + 0.7f * (float)i / 31f, 0.24f * Mathf.Sin(f)) * height;
				Vector3 vector2 = vector / 3f;
				Vector3 vector3 = (shrinking ? vector : vector2);
				Vector3 vector4 = (shrinking ? vector2 : vector);
				particleSystem.Emit(new ParticleSystem.EmitParams
				{
					position = vector3,
					velocity = (vector4 - vector3) / 0.36f,
					startLifetime = 0.36f,
					startSize = height * 0.038f,
					startColor = (shrinking ? new Color32(90, 234, 245, byte.MaxValue) : new Color32(byte.MaxValue, 208, 111, byte.MaxValue))
				}, 1);
			}
		}
	}
}
