using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public class UVScroll : MonoBehaviour
{
	private sealed class ScrollTarget
	{
		public Renderer renderer;

		public int materialIndex;

		public Vector4 initialST;

		public MaterialPropertyBlock original;

		public MaterialPropertyBlock animated;
	}

	[Tooltip("指定需要滚动的材质；为空时作用于所有使用该贴图属性的材质。")]
	[SerializeField]
	private Material targetMaterial;

	[SerializeField]
	private string textureProperty = "_BaseMap";

	[Tooltip("每秒移动的 UV 周期数。X 为 U，Y 为 V；负数反向，零停止。")]
	[SerializeField]
	private Vector2 speed = new Vector2(0f, 0.2f);

	private readonly List<ScrollTarget> targets = new List<ScrollTarget>();

	private Vector2 offset;

	private int stPropertyId;

	public Vector2 Speed
	{
		get
		{
			return speed;
		}
		set
		{
			speed = value;
		}
	}

	private void OnEnable()
	{
		offset = Vector2.zero;
		if (string.IsNullOrEmpty(textureProperty))
		{
			return;
		}
		stPropertyId = Shader.PropertyToID(textureProperty + "_ST");
		Renderer[] componentsInChildren = GetComponentsInChildren<Renderer>(includeInactive: true);
		foreach (Renderer renderer in componentsInChildren)
		{
			Material[] sharedMaterials = renderer.sharedMaterials;
			for (int j = 0; j < sharedMaterials.Length; j++)
			{
				Material material = sharedMaterials[j];
				if (!(material == null) && (!(targetMaterial != null) || !(material != targetMaterial)) && material.HasProperty(textureProperty))
				{
					MaterialPropertyBlock materialPropertyBlock = new MaterialPropertyBlock();
					MaterialPropertyBlock materialPropertyBlock2 = new MaterialPropertyBlock();
					renderer.GetPropertyBlock(materialPropertyBlock, j);
					renderer.GetPropertyBlock(materialPropertyBlock2, j);
					if (materialPropertyBlock2.isEmpty)
					{
						renderer.GetPropertyBlock(materialPropertyBlock2);
					}
					Vector2 textureScale = material.GetTextureScale(textureProperty);
					Vector2 textureOffset = material.GetTextureOffset(textureProperty);
					targets.Add(new ScrollTarget
					{
						renderer = renderer,
						materialIndex = j,
						initialST = new Vector4(textureScale.x, textureScale.y, textureOffset.x, textureOffset.y),
						original = materialPropertyBlock,
						animated = materialPropertyBlock2
					});
				}
			}
		}
	}

	private void Update()
	{
		offset.x = Mathf.Repeat(offset.x + speed.x * Time.deltaTime, 1f);
		offset.y = Mathf.Repeat(offset.y + speed.y * Time.deltaTime, 1f);
		foreach (ScrollTarget target in targets)
		{
			if (!(target.renderer == null))
			{
				Vector4 initialST = target.initialST;
				initialST.z += offset.x;
				initialST.w += offset.y;
				target.animated.SetVector(stPropertyId, initialST);
				target.renderer.SetPropertyBlock(target.animated, target.materialIndex);
			}
		}
	}

	private void OnDisable()
	{
		foreach (ScrollTarget target in targets)
		{
			if (target.renderer != null)
			{
				target.renderer.SetPropertyBlock(target.original.isEmpty ? null : target.original, target.materialIndex);
			}
		}
		targets.Clear();
	}
}
