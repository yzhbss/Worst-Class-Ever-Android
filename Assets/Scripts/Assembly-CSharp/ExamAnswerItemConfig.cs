using System;
using UnityEngine;

[ExecuteAlways]
public sealed class ExamAnswerItemConfig : MonoBehaviour
{
	[Serializable]
	public sealed class QuestionMaterial
	{
		[Min(1f)]
		public int questionNumber;

		public Material material;
	}

	[Header("小抄内容材质")]
	[Tooltip("展开的小抄模型；不指定时由 Unit 从 Part1 中查找。")]
	public Renderer cheatSheetRenderer;

	[Min(0f)]
	public int materialSlot;

	[Tooltip("按 Item.Effect[0] 的题号选择材质。未配置时保留模型原材质。")]
	public QuestionMaterial[] questionMaterials = new QuestionMaterial[0];

	[Header("答题册题号文字")]
	public TextMesh[] questionLabels;

	private MaterialPropertyBlock fontProperties;

	public Material GetQuestionMaterial(int number)
	{
		if (questionMaterials == null)
		{
			return null;
		}
		QuestionMaterial[] array = questionMaterials;
		foreach (QuestionMaterial questionMaterial in array)
		{
			if (questionMaterial != null && questionMaterial.questionNumber == number)
			{
				return questionMaterial.material;
			}
		}
		return null;
	}

	private void OnEnable()
	{
		Font.textureRebuilt += OnFontTextureRebuilt;
		RefreshFontTextures();
	}

	private void OnDisable()
	{
		Font.textureRebuilt -= OnFontTextureRebuilt;
	}

	private void OnValidate()
	{
		RefreshFontTextures();
	}

	private void OnFontTextureRebuilt(Font font)
	{
		if (questionLabels == null)
		{
			return;
		}
		TextMesh[] array = questionLabels;
		foreach (TextMesh textMesh in array)
		{
			if (textMesh != null && textMesh.font == font)
			{
				RefreshFontTextures();
				break;
			}
		}
	}

	public void RefreshFontTextures()
	{
		if (questionLabels == null)
		{
			return;
		}
		if (fontProperties == null)
		{
			fontProperties = new MaterialPropertyBlock();
		}
		TextMesh[] array = questionLabels;
		foreach (TextMesh textMesh in array)
		{
			if (!(textMesh == null) && !(textMesh.font == null) && !(textMesh.font.material == null))
			{
				MeshRenderer component = textMesh.GetComponent<MeshRenderer>();
				if (!(component == null))
				{
					component.GetPropertyBlock(fontProperties);
					fontProperties.SetTexture("_MainTex", textMesh.font.material.mainTexture);
					component.SetPropertyBlock(fontProperties);
				}
			}
		}
	}
}
