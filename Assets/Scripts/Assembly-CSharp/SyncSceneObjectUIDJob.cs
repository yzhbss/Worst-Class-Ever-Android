using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

public class SyncSceneObjectUIDJob : SceneJob
{
	private readonly List<AutoSyncObject> sceneObjects = new List<AutoSyncObject>();

	public List<AutoSyncObject> MarkedUnits { get; } = new List<AutoSyncObject>();

	public SyncSceneObjectUIDJob(int percentage)
		: base(percentage)
	{
	}

	public void CollectSceneMarkers()
	{
		Scene activeScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
		IEnumerable<AutoSyncObject> enumerable = (from root in activeScene.GetRootGameObjects()
			orderby root.transform.GetSiblingIndex()
			select root).SelectMany((GameObject root) => root.GetComponentsInChildren<AutoSyncObject>(includeInactive: true));
		HashSet<uint> hashSet = new HashSet<uint>();
		List<AutoSyncObject> list = new List<AutoSyncObject>();
		sceneObjects.Clear();
		MarkedUnits.Clear();
		foreach (AutoSyncObject item in enumerable)
		{
			if (item.syncUID == 0 || !hashSet.Add(item.syncUID))
			{
				list.Add(item);
			}
			if (item.markUnitID == 0)
			{
				sceneObjects.Add(item);
			}
			else
			{
				MarkedUnits.Add(item);
			}
		}
		uint num = 1u;
		foreach (AutoSyncObject item2 in list)
		{
			for (; hashSet.Contains(num); num++)
			{
			}
			uint syncUID = item2.syncUID;
			item2.syncUID = num++;
			if (DebugUtil.IsLogEnabled)
			{
				DebugUtil.LogW($"场景 {activeScene.name} 临时补号：{GetSortKey(item2)} 的 syncUID {syncUID} → {item2.syncUID}。");
			}
		}
	}

	public override void Start(SceneData data)
	{
		MonoSingletonT<UnitManager>.Instance.AutoAssignmentUID(sceneObjects);
		mProgress = 1f;
	}

	public override void Finish()
	{
	}

	public override void Update()
	{
	}

	private static string GetSortKey(AutoSyncObject target)
	{
		Transform transform = target.transform;
		Stack<string> stack = new Stack<string>();
		while (transform != null)
		{
			stack.Push($"{transform.GetSiblingIndex():D6}_{transform.name}");
			transform = transform.parent;
		}
		return string.Join("/", stack);
	}
}
