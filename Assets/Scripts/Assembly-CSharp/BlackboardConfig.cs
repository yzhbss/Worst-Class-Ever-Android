using System;
using System.Collections.Generic;
using UnityEngine;

public class BlackboardConfig : MonoBehaviour
{
	[Serializable]
	public class LevelWriting
	{
		public Material material;

		public List<WritingRegion> regions = new List<WritingRegion>
		{
			new WritingRegion("整张图", new Rect(0f, 0f, 1f, 1f), 1f)
		};
	}

	[Serializable]
	public class WritingRegion
	{
		public string name;

		public Rect area;

		[Min(0.01f)]
		public float durationWeight = 1f;

		public WritingRegion(string name, Rect area, float durationWeight)
		{
			this.name = name;
			this.area = area;
			this.durationWeight = durationWeight;
		}
	}

	[Header("板书显示")]
	[Tooltip("显示板书图片的面，不是黑板本体。材质使用 Blackboard Writing 着色器。")]
	public Renderer writingRenderer;

	[Min(0f)]
	public int writingMaterialIndex;

	[Tooltip("松手后保持板书不透明的秒数。")]
	[Min(0f)]
	public float writingFadeDelay = 5f;

	[Min(0.01f)]
	public float writingFadeDuration = 2f;

	[Range(0.001f, 0.05f)]
	public float writingEdgeSoftness = 0.005f;

	[Header("语文板书")]
	public Material chineseWritingMaterial;

	[Tooltip("按列表顺序显示，最多 16 块。区域坐标从图片左上角开始，取值 0～1。")]
	public List<WritingRegion> writingRegions = new List<WritingRegion>
	{
		new WritingRegion("出塞", new Rect(0.22f, 0.13f, 0.37f, 0.195f), 2f),
		new WritingRegion("标题下划线", new Rect(0.22f, 0.325f, 0.19f, 0.05f), 0.3f),
		new WritingRegion("必背", new Rect(0.62f, 0.19f, 0.16f, 0.105f), 1f),
		new WritingRegion("唐：王昌龄", new Rect(0.54f, 0.31f, 0.3f, 0.085f), 2f),
		new WritingRegion("秦时明月汉时关", new Rect(0.185f, 0.395f, 0.65f, 0.12f), 3f),
		new WritingRegion("万里长征人未还", new Rect(0.185f, 0.515f, 0.65f, 0.1f), 3f),
		new WritingRegion("但使龙城飞将在", new Rect(0.185f, 0.615f, 0.65f, 0.106f), 3f),
		new WritingRegion("不教胡马度阴山", new Rect(0.185f, 0.721f, 0.65f, 0.115f), 3f)
	};

	[Header("数学板书")]
	public Material mathWritingMaterial;

	public List<WritingRegion> mathWritingRegions = new List<WritingRegion>
	{
		new WritingRegion("三角函数", new Rect(0.04f, 0.25f, 0.36f, 0.11f), 2f),
		new WritingRegion("三角形示意图", new Rect(0.2f, 0.34f, 0.3f, 0.285f), 3f),
		new WritingRegion("sin", new Rect(0.535f, 0.35f, 0.45f, 0.082f), 2f),
		new WritingRegion("cos", new Rect(0.535f, 0.44f, 0.45f, 0.082f), 2f),
		new WritingRegion("tan", new Rect(0.535f, 0.532f, 0.45f, 0.085f), 2f),
		new WritingRegion("底部公式", new Rect(0.185f, 0.64f, 0.52f, 0.1f), 3f)
	};

	[Header("英语板书")]
	public Material englishWritingMaterial;

	public List<WritingRegion> englishWritingRegions = new List<WritingRegion>
	{
		new WritingRegion("Where There", new Rect(0.2f, 0.28f, 0.51f, 0.105f), 3f),
		new WritingRegion("Is a", new Rect(0.21f, 0.385f, 0.22f, 0.12f), 1f),
		new WritingRegion("Will", new Rect(0.43f, 0.385f, 0.2f, 0.108f), 2f),
		new WritingRegion("there is a way", new Rect(0.21f, 0.595f, 0.55f, 0.108f), 3f),
		new WritingRegion("句末下划线", new Rect(0.585f, 0.703f, 0.175f, 0.032f), 0.5f),
		new WritingRegion("必背", new Rect(0.635f, 0.415f, 0.13f, 0.078f), 1f),
		new WritingRegion("中间下划线", new Rect(0.445f, 0.493f, 0.315f, 0.025f), 0.5f),
		new WritingRegion("有志者事竟成", new Rect(0.47f, 0.518f, 0.27f, 0.06f), 3f)
	};

	[Header("关卡板书")]
	public LevelWriting dormitoryWriting = new LevelWriting();

	public LevelWriting playgroundWriting = new LevelWriting();

	public LevelWriting toiletWriting = new LevelWriting();

	public LevelWriting computerWriting = new LevelWriting();

	public LevelWriting examWriting = new LevelWriting();

	public LevelWriting busWriting = new LevelWriting();

	public LevelWriting cleaningWriting = new LevelWriting();

	public LevelWriting artWriting = new LevelWriting();

	public LevelWriting campusGateWriting = new LevelWriting();

	private const int MaxRegions = 16;

	private readonly Vector4[] regions = new Vector4[16];

	private readonly Vector4[] phases = new Vector4[16];

	private MaterialPropertyBlock properties;

	private EBookSubject writingSubject;

	private LevelWriting levelWriting;

	private Material originalWritingMaterial;

	private readonly List<Material> writingMaterials = new List<Material>();

	private static readonly int RegionsID = Shader.PropertyToID("_WritingRegions");

	private static readonly int PhasesID = Shader.PropertyToID("_WritingPhases");

	private static readonly int CountID = Shader.PropertyToID("_WritingRegionCount");

	private static readonly int ProgressID = Shader.PropertyToID("_WritingProgress");

	private static readonly int OpacityID = Shader.PropertyToID("_WritingOpacity");

	private static readonly int EdgeID = Shader.PropertyToID("_WritingEdge");

	public void SetWritingContent(int floor, EBookSubject subject)
	{
		writingSubject = subject;
		LevelWriting levelWriting;
		switch (floor)
		{
		case 8:
			levelWriting = dormitoryWriting;
			break;
		case 1:
		case 14:
			levelWriting = playgroundWriting;
			break;
		case 6:
			levelWriting = toiletWriting;
			break;
		case 5:
			levelWriting = computerWriting;
			break;
		case 10:
			levelWriting = examWriting;
			break;
		case 11:
			levelWriting = busWriting;
			break;
		case 12:
			levelWriting = cleaningWriting;
			break;
		case 13:
			levelWriting = artWriting;
			break;
		case 15:
			levelWriting = campusGateWriting;
			break;
		default:
			levelWriting = null;
			break;
		}
		this.levelWriting = levelWriting;
	}

	public void ShowWriting(float progress, float opacity)
	{
		if (writingRenderer == null || writingMaterialIndex < 0)
		{
			return;
		}
		writingRenderer.GetSharedMaterials(writingMaterials);
		if (writingMaterialIndex >= writingMaterials.Count)
		{
			return;
		}
		if (originalWritingMaterial == null)
		{
			originalWritingMaterial = writingMaterials[writingMaterialIndex];
		}
		Material material = chineseWritingMaterial;
		List<WritingRegion> list = writingRegions;
		if (levelWriting != null)
		{
			material = levelWriting.material;
			list = levelWriting.regions;
			if (material == null)
			{
				opacity = 0f;
			}
		}
		else
		{
			switch (writingSubject)
			{
			case EBookSubject.Math:
				if (mathWritingMaterial != null)
				{
					material = mathWritingMaterial;
					list = mathWritingRegions;
				}
				break;
			case EBookSubject.English:
				if (englishWritingMaterial != null)
				{
					material = englishWritingMaterial;
					list = englishWritingRegions;
				}
				break;
			}
		}
		if (material == null)
		{
			material = originalWritingMaterial;
		}
		if (writingMaterials[writingMaterialIndex] != material)
		{
			writingMaterials[writingMaterialIndex] = material;
			writingRenderer.SetSharedMaterials(writingMaterials);
		}
		int num = Mathf.Min(list?.Count ?? 0, 16);
		float num2 = 0f;
		for (int i = 0; i < num; i++)
		{
			num2 += Mathf.Max(0.01f, list[i]?.durationWeight ?? 0f);
		}
		float num3 = 0f;
		for (int j = 0; j < num; j++)
		{
			WritingRegion writingRegion = list[j];
			Rect rect = writingRegion?.area ?? default(Rect);
			float num4 = Mathf.Max(0.01f, writingRegion?.durationWeight ?? 0f) / num2;
			regions[j] = new Vector4(rect.x, rect.y, rect.width, rect.height);
			phases[j] = new Vector4(num3, num4, 0f, 0f);
			num3 += num4;
		}
		if (properties == null)
		{
			properties = new MaterialPropertyBlock();
		}
		writingRenderer.GetPropertyBlock(properties, writingMaterialIndex);
		properties.SetVectorArray(RegionsID, regions);
		properties.SetVectorArray(PhasesID, phases);
		properties.SetInt(CountID, num);
		properties.SetFloat(ProgressID, Mathf.Clamp01(progress));
		properties.SetFloat(OpacityID, Mathf.Clamp01(opacity));
		properties.SetFloat(EdgeID, writingEdgeSoftness);
		writingRenderer.SetPropertyBlock(properties, writingMaterialIndex);
	}
}
