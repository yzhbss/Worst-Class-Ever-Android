using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

internal static class DebugRevision2157PlanesTest
{
	private const int ExpectedCount = 61;

	private static readonly HashSet<string> TargetNames = new HashSet<string>(from number in Enumerable.Range(108, 63)
		where number != 136 && number != 138
		select $"Plane ({number})");

	private static readonly HashSet<MeshRenderer> Targets = new HashSet<MeshRenderer>();

	public static bool Active { get; private set; }

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void Reset()
	{
		Restore();
	}

	private static bool IsTarget(MeshRenderer renderer)
	{
		if (renderer == null || !TargetNames.Contains(renderer.name))
		{
			return false;
		}
		Scene scene = renderer.gameObject.scene;
		if (!scene.IsValid() || !scene.isLoaded || scene.name != "101_ClassroomScene")
		{
			return false;
		}
		Transform parent = renderer.transform.parent;
		if (parent == null || parent.name != "environment" || parent.parent != null)
		{
			return false;
		}
		MeshFilter component = renderer.GetComponent<MeshFilter>();
		if (component != null && component.sharedMesh != null)
		{
			return component.sharedMesh.name == "pPlane1";
		}
		return false;
	}

	public static string Toggle()
	{
		if (!Application.isPlaying)
		{
			return "请先运行游戏。";
		}
		if (Active)
		{
			return Restore();
		}
		MeshRenderer[] array = Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(IsTarget).ToArray();
		if (array.Length != 61 || array.Select((MeshRenderer renderer) => renderer.name).Distinct().Count() != 61)
		{
			return $"匹配到 {array.Length} / {61} 个目标，未修改；请确认主教室场景已加载且对象名称、层级未更改。";
		}
		MeshRenderer[] array2 = array;
		foreach (MeshRenderer meshRenderer in array2)
		{
			Targets.Add(meshRenderer);
			DebugRendererTestVisibility.Hide(meshRenderer, 1);
		}
		Active = true;
		return "已关闭 r2157 新增的 61 个平面渲染；关闭面板观察帧率，再点此按钮恢复。";
	}

	private static string Restore()
	{
		int num = 0;
		foreach (MeshRenderer target in Targets)
		{
			DebugRendererTestVisibility.Release(target, 1);
			if (target != null)
			{
				num++;
			}
		}
		Targets.Clear();
		Active = false;
		return $"已恢复 {num} 个平面的原有渲染状态。";
	}
}
