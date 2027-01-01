using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

internal static class DebugTransparentObjectsTest
{
	private static readonly HashSet<Renderer> Targets = new HashSet<Renderer>();

	public static bool Active { get; private set; }

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void Reset()
	{
		Restore();
	}

	private static bool IsTransparent(Material material)
	{
		if (material == null)
		{
			return false;
		}
		if (material.renderQueue < 3000 && !(material.GetTag("RenderType", searchFallbacks: false, "") == "Transparent") && (!material.HasProperty("_Surface") || !(material.GetFloat("_Surface") > 0.5f)))
		{
			if (material.HasProperty("_SurfaceType"))
			{
				return material.GetFloat("_SurfaceType") > 0.5f;
			}
			return false;
		}
		return true;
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
		List<Renderer> list = new List<Renderer>();
		Dictionary<Material, bool> dictionary = new Dictionary<Material, bool>();
		Renderer[] array = Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None);
		foreach (Renderer renderer in array)
		{
			Scene scene = renderer.gameObject.scene;
			if (!scene.IsValid() || !scene.isLoaded)
			{
				continue;
			}
			Material[] sharedMaterials = renderer.sharedMaterials;
			foreach (Material material in sharedMaterials)
			{
				if (!(material == null))
				{
					if (!dictionary.TryGetValue(material, out var value))
					{
						value = IsTransparent(material);
						dictionary.Add(material, value);
					}
					if (value)
					{
						list.Add(renderer);
						break;
					}
				}
			}
		}
		int num = list.Select((Renderer renderer2) => renderer2.gameObject).Distinct().Count();
		if (num == 0)
		{
			return "[TransparentTest] 找到 0 个透明材质物体，未修改。";
		}
		int num2 = (from renderer2 in list
			where renderer2.enabled && renderer2.gameObject.activeInHierarchy
			select renderer2.gameObject).Distinct().Count();
		foreach (Renderer item in list)
		{
			Targets.Add(item);
			DebugRendererTestVisibility.Hide(item, 2);
		}
		Active = true;
		return $"[TransparentTest] 已关闭透明物体渲染：共 {num} 个物体、{list.Count} 个 Renderer，其中操作前激活且启用渲染的物体 {num2} 个（不代表相机可见数）。";
	}

	private static string Restore()
	{
		int num = (from renderer in Targets
			where renderer != null
			select renderer.gameObject).Distinct().Count();
		foreach (Renderer target in Targets)
		{
			DebugRendererTestVisibility.Release(target, 2);
		}
		Targets.Clear();
		Active = false;
		return $"[TransparentTest] 已恢复 {num} 个透明物体；仍由 61 个平面开关关闭的对象继续保持隐藏。";
	}
}
