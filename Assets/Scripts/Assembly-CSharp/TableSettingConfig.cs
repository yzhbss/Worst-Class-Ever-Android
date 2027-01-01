using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public class TableSettingConfig : MonoBehaviour
{
	[Min(1f)]
	[Tooltip("每帧最多创建并绑定的子 Unit 数量。")]
	public int unitBindingsPerFrame = 10;

	[Min(0.1f)]
	[Tooltip("每帧绑定预算（毫秒），每完成一个 Unit 后检查。")]
	public float unitBindingBudgetMs = 2f;

	[SerializeField]
	[Tooltip("对布局直属子物体中使用此网格的固定装饰合批。布局根节点仍可整体移动。")]
	private Mesh ceilingTile;

	private HashSet<Mesh> combinedCeilings;

	[SerializeField]
	[HideInInspector]
	private bool bakeArtBindings;

	[SerializeField]
	[HideInInspector]
	private AutoSyncObject[] bakedMarks;

	private readonly Dictionary<ulong, DoodlePainting> paintings = new Dictionary<ulong, DoodlePainting>();

	private DoodlePatternCache drawingPatterns;

	internal DoodlePatternCache DrawingPatterns => drawingPatterns ?? (drawingPatterns = new DoodlePatternCache());

	internal bool TryCollectArtBindings(List<AutoSyncObject> result)
	{
		if (!bakeArtBindings || bakedMarks == null || bakedMarks.Length == 0)
		{
			return false;
		}
		AutoSyncObject[] array = bakedMarks;
		foreach (AutoSyncObject autoSyncObject in array)
		{
			if (autoSyncObject != null && (autoSyncObject.gameObject == base.gameObject || autoSyncObject.gameObject.activeInHierarchy))
			{
				result.Add(autoSyncObject);
			}
		}
		return true;
	}

	private void Start()
	{
		if (ceilingTile == null || !ceilingTile.isReadable || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
		{
			return;
		}
		List<GameObject> list = new List<GameObject>();
		foreach (Transform item in base.transform)
		{
			if (item.TryGetComponent<MeshFilter>(out var component) && component.sharedMesh == ceilingTile && item.TryGetComponent<MeshRenderer>(out var component2) && component2.enabled && !component2.isPartOfStaticBatch && item.gameObject.activeInHierarchy)
			{
				list.Add(item.gameObject);
			}
		}
		if (list.Count < 2)
		{
			return;
		}
		StaticBatchingUtility.Combine(list.ToArray(), base.gameObject);
		foreach (GameObject item2 in list)
		{
			Mesh sharedMesh = item2.GetComponent<MeshFilter>().sharedMesh;
			if (sharedMesh != null && sharedMesh != ceilingTile)
			{
				(combinedCeilings ?? (combinedCeilings = new HashSet<Mesh>())).Add(sharedMesh);
			}
		}
	}

	internal DoodlePainting GetStudentPainting(ulong studentUID)
	{
		if (!paintings.TryGetValue(studentUID, out var value))
		{
			value = new DoodlePainting
			{
				state = new DoodleState
				{
					studentUID = studentUID
				}
			};
			paintings.Add(studentUID, value);
		}
		return value;
	}

	private void OnDestroy()
	{
		foreach (DoodlePainting value in paintings.Values)
		{
			value.ClearCanvas();
		}
		drawingPatterns?.Clear();
		if (combinedCeilings == null)
		{
			return;
		}
		foreach (Mesh combinedCeiling in combinedCeilings)
		{
			Object.Destroy(combinedCeiling);
		}
	}
}
