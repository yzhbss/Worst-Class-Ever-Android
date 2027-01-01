using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

internal sealed class CampusCarRouteFade : IDisposable
{
	private static readonly int ColorId = Shader.PropertyToID("_BaseColor");

	private readonly List<(Renderer renderer, Material[] opaque, ShadowCastingMode shadows)> renderers = new List<(Renderer, Material[], ShadowCastingMode)>();

	private readonly List<Collider> colliders = new List<Collider>();

	private readonly Dictionary<Material, Material> transparent = new Dictionary<Material, Material>();

	private Material[][] fadingMaterials;

	private bool fading;

	private bool hidden;

	internal CampusCarRouteFade(Transform root)
	{
		MeshRenderer[] componentsInChildren = root.GetComponentsInChildren<MeshRenderer>();
		foreach (MeshRenderer meshRenderer in componentsInChildren)
		{
			if (meshRenderer.enabled && !meshRenderer.forceRenderingOff)
			{
				renderers.Add((meshRenderer, meshRenderer.sharedMaterials, meshRenderer.shadowCastingMode));
			}
		}
		Collider[] componentsInChildren2 = root.GetComponentsInChildren<Collider>();
		foreach (Collider collider in componentsInChildren2)
		{
			if (collider.enabled)
			{
				colliders.Add(collider);
			}
		}
	}

	internal void SetOpacity(float opacity)
	{
		bool flag = opacity <= 0f;
		if (hidden != flag)
		{
			hidden = flag;
			foreach (var renderer in renderers)
			{
				renderer.renderer.forceRenderingOff = hidden;
			}
			foreach (Collider collider in colliders)
			{
				collider.enabled = !hidden;
				if (!hidden)
				{
					CampusTrafficDropCollisions.RefreshVehicle(collider);
				}
			}
		}
		if (hidden)
		{
			return;
		}
		bool flag2 = opacity < 1f;
		if (fading != flag2)
		{
			fading = flag2;
			if (fading && fadingMaterials == null)
			{
				CreateMaterials();
			}
			for (int i = 0; i < renderers.Count; i++)
			{
				(Renderer, Material[], ShadowCastingMode) tuple = renderers[i];
				tuple.Item1.sharedMaterials = (fading ? fadingMaterials[i] : tuple.Item2);
				tuple.Item1.shadowCastingMode = ((!fading) ? tuple.Item3 : ShadowCastingMode.Off);
			}
		}
		if (!fading)
		{
			return;
		}
		foreach (KeyValuePair<Material, Material> item in transparent)
		{
			Color color = item.Key.GetColor(ColorId);
			color.a *= opacity;
			item.Value.SetColor(ColorId, color);
		}
	}

	private void CreateMaterials()
	{
		fadingMaterials = new Material[renderers.Count][];
		for (int i = 0; i < renderers.Count; i++)
		{
			Material[] item = renderers[i].opaque;
			Material[] array = (fadingMaterials[i] = new Material[item.Length]);
			for (int j = 0; j < item.Length; j++)
			{
				Material material = item[j];
				if (material == null || !material.HasProperty(ColorId) || !material.HasProperty("_Surface"))
				{
					array[j] = material;
					continue;
				}
				if (!transparent.TryGetValue(material, out var value))
				{
					value = new Material(material)
					{
						hideFlags = HideFlags.HideAndDontSave,
						enableInstancing = false
					};
					value.SetFloat("_Surface", 1f);
					value.SetFloat("_SrcBlend", 5f);
					value.SetFloat("_DstBlend", 10f);
					value.SetFloat("_ZWrite", 0f);
					value.SetFloat("_AlphaClip", 0f);
					value.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
					value.DisableKeyword("_ALPHATEST_ON");
					value.DisableKeyword("_ALPHAPREMULTIPLY_ON");
					value.DisableKeyword("_ALPHAMODULATE_ON");
					value.SetOverrideTag("RenderType", "Transparent");
					value.renderQueue = 3000;
					transparent.Add(material, value);
				}
				array[j] = value;
			}
		}
	}

	public void Dispose()
	{
		foreach (var renderer in renderers)
		{
			if (!(renderer.renderer == null))
			{
				if (hidden)
				{
					renderer.renderer.forceRenderingOff = false;
				}
				if (fading)
				{
					renderer.renderer.sharedMaterials = renderer.opaque;
					renderer.renderer.shadowCastingMode = renderer.shadows;
				}
			}
		}
		if (hidden)
		{
			foreach (Collider collider in colliders)
			{
				if (!(collider == null))
				{
					collider.enabled = true;
					CampusTrafficDropCollisions.RefreshVehicle(collider);
				}
			}
		}
		foreach (Material value in transparent.Values)
		{
			UnityEngine.Object.Destroy(value);
		}
	}
}
