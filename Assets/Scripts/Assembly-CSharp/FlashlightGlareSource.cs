using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

[DisallowMultipleComponent]
[RequireComponent(typeof(Light))]
public sealed class FlashlightGlareSource : MonoBehaviour
{
	[Range(0f, 2f)]
	public float glareStrength = 1f;

	[Min(0.005f)]
	public float bulbRadius = 0.025f;

	public LayerMask occlusionMask = -5;

	private static readonly List<FlashlightGlareSource> sources = new List<FlashlightGlareSource>();

	private Light beam;

	private StylizedLight falloff;

	private Transform ownerRoot;

	private Transform itemRoot;

	private Transform visibleBulb;

	private float bulbForwardOffset;

	private readonly RaycastHit[] hits = new RaycastHit[64];

	internal static IReadOnlyList<FlashlightGlareSource> Sources => sources;

	internal Vector3 VisibleBulbPosition
	{
		get
		{
			if (!(visibleBulb != null))
			{
				return base.transform.position + base.transform.forward * bulbForwardOffset;
			}
			return visibleBulb.position;
		}
	}

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void ResetSources()
	{
		sources.Clear();
	}

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
	private static void RestoreSources()
	{
		FlashlightGlareSource[] array = UnityEngine.Object.FindObjectsOfType<FlashlightGlareSource>(includeInactive: true);
		foreach (FlashlightGlareSource flashlightGlareSource in array)
		{
			if (flashlightGlareSource.isActiveAndEnabled && !sources.Contains(flashlightGlareSource))
			{
				sources.Add(flashlightGlareSource);
			}
		}
	}

	private void OnEnable()
	{
		beam = GetComponent<Light>();
		falloff = GetComponent<StylizedLight>();
		if (!sources.Contains(this))
		{
			sources.Add(this);
		}
	}

	private void OnDisable()
	{
		sources.Remove(this);
	}

	public void BindOwner(Transform owner, Transform item, Transform bulb, float forwardOffset = 0f)
	{
		ownerRoot = owner;
		itemRoot = item;
		visibleBulb = bulb;
		bulbForwardOffset = forwardOffset;
	}

	public void ClearOwner()
	{
		ownerRoot = (itemRoot = (visibleBulb = null));
		bulbForwardOffset = 0f;
	}

	internal bool Evaluate(Camera camera, Transform viewerRoot, out Vector4 screenSource, out Color color, bool hasAfterglow = true)
	{
		screenSource = Vector4.zero;
		color = Color.black;
		if (camera == null || beam == null || !beam.isActiveAndEnabled || beam.type != LightType.Spot || beam.intensity <= 0f || glareStrength <= 0f || (ownerRoot != null && ownerRoot == viewerRoot))
		{
			return false;
		}
		Vector3 position = camera.transform.position;
		Vector3 visibleBulbPosition = VisibleBulbPosition;
		Vector3 vector = camera.WorldToViewportPoint(visibleBulbPosition);
		if (vector.z <= camera.nearClipPlane || vector.x < -0.05f || vector.x > 1.05f || vector.y < -0.05f || vector.y > 1.05f)
		{
			return false;
		}
		float softness = ((falloff != null) ? falloff.falloffDistance : 8f);
		float num = CalculateExposure(base.transform.position, base.transform.forward, position, camera.transform.forward, beam.innerSpotAngle, beam.spotAngle, beam.range, softness, beam.intensity) * glareStrength;
		if (num <= 0f && !hasAfterglow)
		{
			return false;
		}
		if (IsOccluded(position, visibleBulbPosition, viewerRoot))
		{
			return false;
		}
		float num2 = Mathf.Max(0.1f, Vector3.Distance(position, visibleBulbPosition));
		screenSource = new Vector4(vector.x, vector.y, Mathf.Clamp(bulbRadius / num2, 0.0025f, 0.035f), Mathf.Clamp(num, 0f, 2f));
		color = ((QualitySettings.activeColorSpace == ColorSpace.Linear) ? beam.color.linear : beam.color);
		return true;
	}

	internal static float CalculateExposure(Vector3 lightPosition, Vector3 lightForward, Vector3 eye, Vector3 eyeForward, float innerAngle, float outerAngle, float range, float softness, float intensity)
	{
		Vector3 vector = eye - lightPosition;
		float sqrMagnitude = vector.sqrMagnitude;
		if (sqrMagnitude < 0.0001f || range <= 0f || sqrMagnitude >= range * range || intensity <= 0f)
		{
			return 0f;
		}
		Vector3 vector2 = vector / Mathf.Sqrt(sqrMagnitude);
		float a = Mathf.Cos(Mathf.Clamp(outerAngle, 1f, 179f) * 0.5f * (MathF.PI / 180f));
		float b = Mathf.Cos(Mathf.Clamp(innerAngle, 0f, outerAngle - 0.01f) * 0.5f * (MathF.PI / 180f));
		float num = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a, b, Vector3.Dot(lightForward, vector2)));
		float num2 = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.2f, 1f, Vector3.Dot(eyeForward, -vector2)));
		float num3 = sqrMagnitude / (range * range);
		float num4 = Mathf.Clamp01(1f - num3 * num3);
		float num5 = 1f / (1f + sqrMagnitude / Mathf.Max(0.01f, softness * softness));
		return num * num2 * num5 * num4 * num4 * Mathf.Clamp(intensity / 8f, 0f, 2f);
	}

	private bool IsOccluded(Vector3 eye, Vector3 bulb, Transform viewerRoot)
	{
		Vector3 vector = bulb - eye;
		float num = vector.magnitude - bulbRadius - 0.025f;
		if (num <= 0.001f)
		{
			return false;
		}
		int num2 = Physics.RaycastNonAlloc(eye, vector.normalized, hits, num, occlusionMask, QueryTriggerInteraction.Ignore);
		if (num2 == hits.Length)
		{
			return true;
		}
		for (int i = 0; i < num2; i++)
		{
			Transform transform = hits[i].transform;
			if (!(transform == null) && !IsOwnModel(transform, ownerRoot) && !IsOwnModel(transform, itemRoot) && !IsOwnModel(transform, viewerRoot))
			{
				return true;
			}
		}
		return false;
	}

	private static bool IsOwnModel(Transform hit, Transform root)
	{
		if (root == null || !hit.IsChildOf(root))
		{
			return false;
		}
		ObjectModel component = root.GetComponent<ObjectModel>();
		if (!(component == null))
		{
			return hit.GetComponentInParent<ObjectModel>() == component;
		}
		return true;
	}
}
