using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public sealed class FlashlightGlareProbe : MonoBehaviour
{
	private Camera viewer;

	private float expiresAt;

	private float phase;

	private Material shellMaterial;

	private Material bulbMaterial;

	public static FlashlightGlareProbe Instance { get; private set; }

	public bool SweepEnabled { get; set; } = true;

	public float RemainingSeconds => Mathf.Max(0f, expiresAt - Time.unscaledTime);

	public static bool TryGetCamera(out Camera camera)
	{
		camera = (MonoSingletonT<SceneManager>.IsSingletonActive() ? MonoSingletonT<SceneManager>.Instance.MainCamera : null);
		Unit unit = (MonoSingletonT<UnitManager>.IsSingletonActive() ? MonoSingletonT<UnitManager>.Instance.localPlayer : null);
		if (Application.isPlaying && unit != null && unit.isActived && unit.transform != null && camera != null)
		{
			return camera.isActiveAndEnabled;
		}
		return false;
	}

	public static void Spawn(float distance = 3f, bool sweep = true)
	{
		if (TryGetCamera(out var camera))
		{
			Stop();
			GameObject gameObject = new GameObject("Flashlight Eye Test (Local Only)");
			FlashlightGlareProbe obj = (Instance = gameObject.AddComponent<FlashlightGlareProbe>());
			obj.viewer = camera;
			obj.SweepEnabled = sweep;
			obj.expiresAt = Time.unscaledTime + 25f;
			gameObject.transform.position = camera.transform.position + camera.transform.forward * Mathf.Clamp(distance, 1f, 10f);
			gameObject.transform.rotation = Quaternion.LookRotation(camera.transform.position - gameObject.transform.position, camera.transform.up);
			Light light = gameObject.AddComponent<Light>();
			light.type = LightType.Spot;
			light.range = 28f;
			light.spotAngle = 56f;
			light.innerSpotAngle = 18f;
			light.color = new Color(1f, 0.9105f, 0.7877f);
			light.shadows = LightShadows.Soft;
			light.shadowBias = 0.5f;
			light.shadowNormalBias = 0f;
			light.shadowNearPlane = 0.1f;
			light.shadowStrength = 0.82f;
			UniversalAdditionalLightData universalAdditionalLightData = light.GetUniversalAdditionalLightData();
			universalAdditionalLightData.usePipelineSettings = false;
			universalAdditionalLightData.softShadowQuality = SoftShadowQuality.High;
			StylizedLight stylizedLight = gameObject.AddComponent<StylizedLight>();
			stylizedLight.originalIntensity = 40f;
			stylizedLight.stylizedIntensity = 8f;
			stylizedLight.falloffDistance = 8f;
			stylizedLight.falloffMode = LightDistanceFalloff.Stylized;
			Transform bulb = obj.CreateVisual();
			gameObject.AddComponent<FlashlightGlareSource>().BindOwner(gameObject.transform, gameObject.transform, bulb);
		}
	}

	public void AimDirectly()
	{
		SweepEnabled = false;
		phase = 0f;
	}

	public static void Stop()
	{
		if (!(Instance == null))
		{
			FlashlightGlareProbe instance = Instance;
			Instance = null;
			instance.gameObject.SetActive(value: false);
			Object.Destroy(instance.gameObject);
		}
	}

	private void Update()
	{
		if (viewer == null || !viewer.isActiveAndEnabled || Time.unscaledTime >= expiresAt || (MonoSingletonT<SceneManager>.IsSingletonActive() && MonoSingletonT<SceneManager>.Instance.IsChangingScene))
		{
			if (Instance == this)
			{
				Stop();
			}
			else
			{
				Object.Destroy(base.gameObject);
			}
			return;
		}
		if (SweepEnabled)
		{
			phase += Time.unscaledDeltaTime * 1.2f;
		}
		Vector3 vector = viewer.transform.position - base.transform.position;
		if (!(vector.sqrMagnitude < 0.001f))
		{
			float angle = Mathf.Sin(phase) * 38f;
			base.transform.rotation = Quaternion.AngleAxis(angle, viewer.transform.up) * Quaternion.LookRotation(vector.normalized, viewer.transform.up);
		}
	}

	private Transform CreateVisual()
	{
		Shader shader = Shader.Find("Universal Render Pipeline/Lit");
		if (shader == null)
		{
			return base.transform;
		}
		shellMaterial = new Material(shader)
		{
			name = "Local flashlight test shell"
		};
		shellMaterial.SetColor("_BaseColor", new Color(0.04f, 0.045f, 0.05f));
		shellMaterial.SetFloat("_Metallic", 0.4f);
		shellMaterial.SetFloat("_Smoothness", 0.5f);
		bulbMaterial = new Material(shader)
		{
			name = "Local flashlight test bulb"
		};
		bulbMaterial.SetColor("_BaseColor", new Color(1f, 0.92f, 0.8f));
		bulbMaterial.SetColor("_EmissionColor", new Color(1f, 0.92f, 0.8f) * 6f);
		bulbMaterial.EnableKeyword("_EMISSION");
		Transform obj = MakePart(PrimitiveType.Cylinder, "Test Torch Shell", shellMaterial);
		obj.localPosition = new Vector3(0f, 0f, -0.12f);
		obj.localRotation = Quaternion.Euler(90f, 0f, 0f);
		obj.localScale = new Vector3(0.12f, 0.12f, 0.12f);
		Transform obj2 = MakePart(PrimitiveType.Sphere, "Test Torch Bulb", bulbMaterial);
		obj2.localPosition = new Vector3(0f, 0f, 0.01f);
		obj2.localScale = new Vector3(0.095f, 0.095f, 0.025f);
		return obj2;
	}

	private Transform MakePart(PrimitiveType type, string name, Material material)
	{
		GameObject obj = GameObject.CreatePrimitive(type);
		obj.name = name;
		obj.transform.SetParent(base.transform, worldPositionStays: false);
		Renderer component = obj.GetComponent<Renderer>();
		component.sharedMaterial = material;
		component.shadowCastingMode = ShadowCastingMode.Off;
		Collider component2 = obj.GetComponent<Collider>();
		if (component2 != null)
		{
			Object.Destroy(component2);
		}
		return obj.transform;
	}

	private void OnDestroy()
	{
		if (Instance == this)
		{
			Instance = null;
		}
		if (shellMaterial != null)
		{
			Object.Destroy(shellMaterial);
		}
		if (bulbMaterial != null)
		{
			Object.Destroy(bulbMaterial);
		}
	}
}
