using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

public static class ExtendMethod
{
	public static void SafeSetActive(this GameObject self, bool isActive)
	{
		if (!(self == null))
		{
			self.SetActive(isActive);
		}
	}

	public static void SafeSetActive(this Component component, bool active)
	{
		if (!(component == null) && !(component.gameObject == null))
		{
			component.gameObject.SetActive(active);
		}
	}

	public static T GetOrAddComponent<T>(this GameObject self) where T : Component
	{
		if (self == null)
		{
			return null;
		}
		T val = self.GetComponent<T>();
		if (val == null)
		{
			val = self.AddComponent<T>();
		}
		return val;
	}

	public static void SetParentAndReset(this Transform self, Transform parent)
	{
		if (!(self == null) && !(parent == null))
		{
			self.SetParent(parent);
			self.localPosition = Vector3.zero;
			self.localRotation = Quaternion.identity;
		}
	}

	public static void SetPosition(this GameObject self, Vector3 position)
	{
		if (!(self == null) && !(self.transform == null))
		{
			self.transform.position = position;
		}
	}

	public static void CopyTo(this Material self, Material target)
	{
		target.shader = self.shader;
		Texture mainTexture = target.mainTexture;
		target.CopyPropertiesFromMaterial(self);
		target.mainTexture = mainTexture;
		string[] shaderKeywords = self.shaderKeywords;
		foreach (string keyword in shaderKeywords)
		{
			target.EnableKeyword(keyword);
		}
		shaderKeywords = target.shaderKeywords;
		foreach (string keyword2 in shaderKeywords)
		{
			if (!Array.Exists(self.shaderKeywords, (string k) => k == keyword2))
			{
				target.DisableKeyword(keyword2);
			}
		}
	}

	public static void SetKeyValue<T1, T2>(this Dictionary<T1, T2> dictionary, T1 key, T2 value)
	{
		if (!dictionary.ContainsKey(key))
		{
			dictionary.Add(key, value);
		}
		else
		{
			dictionary[key] = value;
		}
	}

	public static void ValueAdd<T>(this Dictionary<T, int> dictionary, T key, int value)
	{
		if (dictionary.TryGetValue(key, out var value2))
		{
			int value3 = value2 + value;
			dictionary[key] = value3;
		}
		else
		{
			dictionary[key] = value;
		}
	}

	public static void TryAdd<T>(this List<T> list, T item, Action repeatCallBack = null)
	{
		if (list.Contains(item))
		{
			repeatCallBack?.Invoke();
		}
		else
		{
			list.Add(item);
		}
	}

	public static bool IsNullOrEmpty<T>(this ICollection<T> list)
	{
		if (list != null)
		{
			return list.Count == 0;
		}
		return true;
	}

	public static void SetAlpha(this Image image, float alpha)
	{
		if (!Mathf.Approximately(image.color.a, alpha))
		{
			Color color = image.color;
			color.a = alpha;
			image.color = color;
		}
	}

	public static T GetRendererFeature<T>(this ScriptableRenderer renderer) where T : ScriptableRendererFeature
	{
		FieldInfo field = typeof(ScriptableRenderer).GetField("m_RendererFeatures", BindingFlags.Instance | BindingFlags.NonPublic);
		if (field == null)
		{
			DebugUtil.LogE("m_RendererFeatures field is nil");
			return null;
		}
		if (!(field.GetValue(renderer) is List<ScriptableRendererFeature> list))
		{
			return null;
		}
		foreach (ScriptableRendererFeature item in list)
		{
			if (item is T result)
			{
				return result;
			}
		}
		return null;
	}

	public static T GetRendererFeature<T>(this ScriptableRenderer renderer, string featureName) where T : ScriptableRendererFeature
	{
		FieldInfo field = typeof(ScriptableRenderer).GetField("m_RendererFeatures", BindingFlags.Instance | BindingFlags.NonPublic);
		if (field == null)
		{
			DebugUtil.LogE("m_RendererFeatures field is nil");
			return null;
		}
		if (!(field.GetValue(renderer) is List<ScriptableRendererFeature> list))
		{
			return null;
		}
		foreach (ScriptableRendererFeature item in list)
		{
			if (item is T val && string.Equals(val.name, featureName, StringComparison.Ordinal))
			{
				return val;
			}
		}
		return null;
	}

	public static Vector3 relativeTo(this Vector3 vector3, Transform relativeToThis, bool isPlanar = true)
	{
		Vector3 vector4 = relativeToThis.forward;
		if (isPlanar)
		{
			Vector3 up = Vector3.up;
			vector4 = vector4.projectedOnPlane(up);
			if (vector4.isZero())
			{
				vector4 = Vector3.ProjectOnPlane(relativeToThis.up, up);
			}
		}
		return Quaternion.LookRotation(vector4) * vector3;
	}

	public static Vector3 projectedOnPlane(this Vector3 thisVector, Vector3 planeNormal)
	{
		return Vector3.ProjectOnPlane(thisVector, planeNormal);
	}

	public static bool isZero(this Vector3 vector3)
	{
		return (double)vector3.sqrMagnitude < 9.99999943962493E-11;
	}
}
