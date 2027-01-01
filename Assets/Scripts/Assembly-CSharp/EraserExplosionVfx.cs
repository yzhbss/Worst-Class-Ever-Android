using UnityEngine;

public sealed class EraserExplosionVfx : MonoBehaviour
{
	[SerializeField]
	[Min(0.1f)]
	private float lifetime = 1f;

	private float age;

	public static void Play(Vector3 position, float radius)
	{
		GameObject eraserExplosionPrefab = ConfigManager.WeaponEffectSetting.eraserExplosionPrefab;
		if (!(eraserExplosionPrefab == null))
		{
			Object.Instantiate(eraserExplosionPrefab, position, Quaternion.identity).transform.localScale = Vector3.one * Mathf.Max(0.1f, radius);
		}
	}

	private void Update()
	{
		age += Time.deltaTime;
		if (age >= lifetime)
		{
			Object.Destroy(base.gameObject);
		}
	}
}
