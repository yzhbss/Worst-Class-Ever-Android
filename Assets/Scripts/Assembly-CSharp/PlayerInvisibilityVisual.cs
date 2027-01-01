using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;

internal sealed class PlayerInvisibilityVisual
{
	private sealed class RendererState
	{
		public Renderer renderer;

		public Material[] materials;

		public MaterialPropertyBlock[] propertyBlocks;

		public ShadowCastingMode shadows;

		public bool receiveShadows;
	}

	private static readonly int MaskID = Shader.PropertyToID("_CloakMask");

	private static readonly int MaskSTID = Shader.PropertyToID("_CloakMask_ST");

	private static readonly int CutoffID = Shader.PropertyToID("_CloakCutoff");

	private static readonly int GroupID = Shader.PropertyToID("_CloakGroup");

	private static readonly int VisibilityID = Shader.PropertyToID("_CloakVisibility");

	private static readonly HashSet<int> activeGroups = new HashSet<int>();

	private static Material template;

	private static Material cloakMaterial;

	private readonly List<RendererState> renderers = new List<RendererState>();

	private BackpackConfig backpack;

	private bool applied;

	private float visibility;

	private MaterialPropertyBlock updateBlock;

	private int group;

	internal static bool HasActiveCloaks => activeGroups.Count != 0;

	internal static Material RuntimeMaterial
	{
		get
		{
			if (cloakMaterial != null)
			{
				return cloakMaterial;
			}
			if (template == null)
			{
				template = Resources.Load<Material>("PlayerInvisibility");
			}
			if (template == null)
			{
				return null;
			}
			cloakMaterial = new Material(template)
			{
				name = "PlayerInvisibility (Runtime)",
				hideFlags = HideFlags.DontSave
			};
			((GameRoot.Inst != null) ? ConfigManager.PlayerSetting : null)?.invisibilityPotion?.ApplyTo(cloakMaterial);
			Application.quitting += ReleaseRuntimeMaterial;
			return cloakMaterial;
		}
	}

	public static void ResetPreview()
	{
		if (!(cloakMaterial == null) && !(template == null))
		{
			cloakMaterial.CopyPropertiesFromMaterial(template);
			((GameRoot.Inst != null) ? ConfigManager.PlayerSetting : null)?.invisibilityPotion?.ApplyTo(cloakMaterial);
		}
	}

	private static void ReleaseRuntimeMaterial()
	{
		Application.quitting -= ReleaseRuntimeMaterial;
		if (cloakMaterial != null)
		{
			Object.Destroy(cloakMaterial);
		}
		cloakMaterial = null;
		activeGroups.Clear();
	}

	internal void Apply(ObjectModel model, float initialVisibility)
	{
		if (applied || model == null)
		{
			return;
		}
		Material runtimeMaterial = RuntimeMaterial;
		if (runtimeMaterial == null)
		{
			Debug.LogError("缺少 Resources/PlayerInvisibility 隐身材质。", model);
			return;
		}
		group = 1;
		while (!activeGroups.Add(group))
		{
			group++;
		}
		applied = true;
		visibility = initialVisibility;
		Renderer[] componentsInChildren = model.GetComponentsInChildren<Renderer>(includeInactive: true);
		foreach (Renderer renderer in componentsInChildren)
		{
			if ((renderer is SkinnedMeshRenderer || renderer is MeshRenderer) && !(renderer.GetComponentInParent<ObjectModel>(includeInactive: true) != model) && !(renderer.GetComponent<TMP_Text>() != null))
			{
				ApplyRenderer(renderer, runtimeMaterial);
			}
		}
		ApplyBackpack();
	}

	internal void SetBackpack(BackpackConfig bag, bool attached = true)
	{
		if (!attached)
		{
			if (backpack != bag)
			{
				return;
			}
			bag = null;
		}
		if (backpack == bag)
		{
			if (applied && bag != null)
			{
				SkinnedMeshRenderer wornModel = bag.wornModel;
				ShadowCastingMode shadowCastingMode = (bag.looseModel.shadowCastingMode = ShadowCastingMode.Off);
				wornModel.shadowCastingMode = shadowCastingMode;
			}
			return;
		}
		if (applied && backpack != null)
		{
			for (int num = renderers.Count - 1; num >= 0; num--)
			{
				RendererState rendererState = renderers[num];
				if (IsBackpackRenderer(rendererState.renderer))
				{
					RestoreRenderer(rendererState);
					renderers.RemoveAt(num);
				}
			}
		}
		backpack = bag;
		if (applied)
		{
			ApplyBackpack();
		}
	}

	private bool IsBackpackRenderer(Renderer renderer)
	{
		if (backpack != null)
		{
			if (!(renderer == backpack.wornModel))
			{
				return renderer == backpack.looseModel;
			}
			return true;
		}
		return false;
	}

	private void ApplyBackpack()
	{
		if (!(backpack == null))
		{
			ApplyRenderer(backpack.wornModel, cloakMaterial);
			ApplyRenderer(backpack.looseModel, cloakMaterial);
		}
	}

	private void ApplyRenderer(Renderer renderer, Material material)
	{
		Material[] sharedMaterials = renderer.sharedMaterials;
		if (sharedMaterials.Length == 0)
		{
			return;
		}
		RendererState rendererState = new RendererState
		{
			renderer = renderer,
			materials = sharedMaterials,
			propertyBlocks = new MaterialPropertyBlock[sharedMaterials.Length],
			shadows = renderer.shadowCastingMode,
			receiveShadows = renderer.receiveShadows
		};
		Material[] array = new Material[sharedMaterials.Length];
		for (int i = 0; i < sharedMaterials.Length; i++)
		{
			MaterialPropertyBlock materialPropertyBlock = new MaterialPropertyBlock();
			renderer.GetPropertyBlock(materialPropertyBlock, i);
			rendererState.propertyBlocks[i] = materialPropertyBlock;
			Material material2 = sharedMaterials[i];
			if (!(material2 == null))
			{
				array[i] = material;
				MaterialPropertyBlock materialPropertyBlock2 = new MaterialPropertyBlock();
				renderer.GetPropertyBlock(materialPropertyBlock2, i);
				if (materialPropertyBlock2.isEmpty)
				{
					renderer.GetPropertyBlock(materialPropertyBlock2);
				}
				string text = (material2.HasProperty("_MainTex") ? "_MainTex" : (material2.HasProperty("_BaseMap") ? "_BaseMap" : null));
				Texture texture = ((text != null) ? material2.GetTexture(text) : null);
				Vector2 vector = ((text != null) ? material2.GetTextureScale(text) : Vector2.one);
				Vector2 vector2 = ((text != null) ? material2.GetTextureOffset(text) : Vector2.zero);
				materialPropertyBlock2.SetTexture(MaskID, (texture != null) ? texture : Texture2D.whiteTexture);
				materialPropertyBlock2.SetVector(MaskSTID, new Vector4(vector.x, vector.y, vector2.x, vector2.y));
				materialPropertyBlock2.SetFloat(CutoffID, material2.HasProperty("_Cutoff") ? material2.GetFloat("_Cutoff") : 0f);
				materialPropertyBlock2.SetFloat(GroupID, group);
				materialPropertyBlock2.SetFloat(VisibilityID, visibility);
				renderer.SetPropertyBlock(materialPropertyBlock2, i);
			}
		}
		renderer.sharedMaterials = array;
		renderer.shadowCastingMode = ShadowCastingMode.Off;
		renderer.receiveShadows = false;
		renderers.Add(rendererState);
	}

	internal void SetVisibility(float value)
	{
		if (!applied || value == visibility)
		{
			return;
		}
		visibility = value;
		if (updateBlock == null)
		{
			updateBlock = new MaterialPropertyBlock();
		}
		foreach (RendererState renderer in renderers)
		{
			if (renderer.renderer == null)
			{
				continue;
			}
			for (int i = 0; i < renderer.materials.Length; i++)
			{
				if (!(renderer.materials[i] == null))
				{
					renderer.renderer.GetPropertyBlock(updateBlock, i);
					updateBlock.SetFloat(VisibilityID, value);
					renderer.renderer.SetPropertyBlock(updateBlock, i);
				}
			}
		}
	}

	private void RestoreRenderer(RendererState state)
	{
		Renderer renderer = state.renderer;
		if (!(renderer == null))
		{
			int num = state.propertyBlocks.Length;
			if (IsBackpackRenderer(renderer) && renderer.sharedMaterial != cloakMaterial)
			{
				num = Mathf.Min(num, renderer.sharedMaterials.Length);
			}
			else
			{
				renderer.sharedMaterials = state.materials;
			}
			renderer.shadowCastingMode = state.shadows;
			renderer.receiveShadows = state.receiveShadows;
			for (int i = 0; i < num; i++)
			{
				MaterialPropertyBlock materialPropertyBlock = state.propertyBlocks[i];
				renderer.SetPropertyBlock(materialPropertyBlock.isEmpty ? null : materialPropertyBlock, i);
			}
		}
	}

	internal void Restore()
	{
		if (!applied)
		{
			return;
		}
		foreach (RendererState renderer in renderers)
		{
			RestoreRenderer(renderer);
		}
		renderers.Clear();
		activeGroups.Remove(group);
		group = 0;
		applied = false;
	}
}
