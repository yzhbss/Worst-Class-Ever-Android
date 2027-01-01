using System;
using UnityEngine;
using UnityEngine.Rendering;

[DisallowMultipleComponent]
public sealed class CampusStaticShadowConfig : MonoBehaviour
{
	[Serializable]
	public struct Group
	{
		public MeshRenderer shadow;

		public MeshRenderer[] sources;
	}

	[HideInInspector]
	public Group[] groups;

	private void Awake()
	{
		if (!base.enabled || groups == null || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
		{
			return;
		}
		Group[] array = groups;
		for (int i = 0; i < array.Length; i++)
		{
			Group obj = array[i];
			if (CanUse(obj))
			{
				obj.shadow.enabled = true;
				MeshRenderer[] sources = obj.sources;
				for (int j = 0; j < sources.Length; j++)
				{
					sources[j].shadowCastingMode = ShadowCastingMode.Off;
				}
			}
		}
	}

	private static bool CanUse(Group group)
	{
		if (!group.shadow || group.shadow.shadowCastingMode != ShadowCastingMode.ShadowsOnly || !group.shadow.sharedMaterial || !group.shadow.TryGetComponent<MeshFilter>(out var component) || !component.sharedMesh || group.sources == null || group.sources.Length == 0)
		{
			return false;
		}
		MeshRenderer[] sources = group.sources;
		foreach (MeshRenderer meshRenderer in sources)
		{
			if (!meshRenderer || !meshRenderer.enabled || !meshRenderer.gameObject.activeInHierarchy || meshRenderer.shadowCastingMode != ShadowCastingMode.On)
			{
				return false;
			}
		}
		return true;
	}
}
