using UnityEngine;
using UnityEngine.UI;

public static class UINavigationTool
{
	public static float maxDistance = 500f;

	public static Selectable FindInDirection(ENavigationDir dir, Selectable owner)
	{
		RectTransform component = owner.GetComponent<RectTransform>();
		if (component == null)
		{
			return null;
		}
		Vector3[] array = new Vector3[4];
		component.GetWorldCorners(array);
		float cMinX = Mathf.Min(array[0].x, array[3].x);
		float cMaxX = Mathf.Max(array[1].x, array[2].x);
		float cMinY = Mathf.Min(array[0].y, array[1].y);
		float cMaxY = Mathf.Max(array[2].y, array[3].y);
		_ = component.position;
		Selectable result = null;
		float num = float.MaxValue;
		Selectable[] allSelectablesArray = Selectable.allSelectablesArray;
		foreach (Selectable selectable in allSelectablesArray)
		{
			if (ShouldSkip(owner, selectable))
			{
				continue;
			}
			RectTransform rectTransform = selectable.transform as RectTransform;
			if (rectTransform == null)
			{
				continue;
			}
			Vector3[] array2 = new Vector3[4];
			rectTransform.GetWorldCorners(array2);
			float tMinX = Mathf.Min(array2[0].x, array2[3].x);
			float tMaxX = Mathf.Max(array2[1].x, array2[2].x);
			float tMinY = Mathf.Min(array2[0].y, array2[1].y);
			float tMaxY = Mathf.Max(array2[2].y, array2[3].y);
			if (IsInDirection(dir, cMinX, cMaxX, cMinY, cMaxY, tMinX, tMaxX, tMinY, tMaxY))
			{
				float num2 = CalculateScore(dir, cMinX, cMaxX, cMinY, cMaxY, tMinX, tMaxX, tMinY, tMaxY);
				if (num2 < num)
				{
					num = num2;
					result = selectable;
				}
			}
		}
		return result;
	}

	private static bool ShouldSkip(Selectable select1, Selectable select2)
	{
		if (!(select1 == select2) && select2.IsInteractable() && select2.gameObject.activeInHierarchy && select2.navigation.mode != Navigation.Mode.None)
		{
			return select1.GetComponentInParent<UIWindow>() != select2.GetComponentInParent<UIWindow>();
		}
		return true;
	}

	private static bool IsInDirection(ENavigationDir dir, float cMinX, float cMaxX, float cMinY, float cMaxY, float tMinX, float tMaxX, float tMinY, float tMaxY)
	{
		return dir switch
		{
			ENavigationDir.Down => tMaxY < cMinY + (cMaxY - cMinY) * 0.3f, 
			ENavigationDir.Up => tMinY > cMaxY - (cMaxY - cMinY) * 0.3f, 
			ENavigationDir.Left => tMaxX < cMinX + (cMaxX - cMinX) * 0.3f, 
			ENavigationDir.Right => tMinX > cMaxX - (cMaxX - cMinX) * 0.3f, 
			_ => false, 
		};
	}

	private static float CalculateScore(ENavigationDir dir, float cMinX, float cMaxX, float cMinY, float cMaxY, float tMinX, float tMaxX, float tMinY, float tMaxY)
	{
		float num = 0f;
		float num2 = 0f;
		switch (dir)
		{
		case ENavigationDir.Down:
			num = cMinY - tMaxY;
			num2 = Mathf.Abs((cMinX + cMaxX) / 2f - (tMinX + tMaxX) / 2f);
			break;
		case ENavigationDir.Up:
			num = tMinY - cMaxY;
			num2 = Mathf.Abs((cMinX + cMaxX) / 2f - (tMinX + tMaxX) / 2f);
			break;
		case ENavigationDir.Left:
			num = cMinX - tMaxX;
			num2 = Mathf.Abs((cMinY + cMaxY) / 2f - (tMinY + tMaxY) / 2f);
			break;
		case ENavigationDir.Right:
			num = tMinX - cMaxX;
			num2 = Mathf.Abs((cMinY + cMaxY) / 2f - (tMinY + tMaxY) / 2f);
			break;
		}
		if (maxDistance > 0f && num > maxDistance)
		{
			return float.MaxValue;
		}
		return num * 1f + num2 * 0.5f;
	}
}
