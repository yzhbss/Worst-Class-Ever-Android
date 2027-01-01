using System.Collections.Generic;
using UnityEngine;

public static class ListExtensions
{
	private static HashSet<Vector3> _tempSetInt;

	public static void RemoveAllFrom(this List<Vector3> bigList, List<Vector3> smallList)
	{
		if (bigList != null && bigList.Count != 0 && smallList != null && smallList.Count != 0)
		{
			if (_tempSetInt == null)
			{
				_tempSetInt = new HashSet<Vector3>();
			}
			else
			{
				_tempSetInt.Clear();
			}
			for (int i = 0; i < smallList.Count; i++)
			{
				_tempSetInt.Add(smallList[i]);
			}
			bigList.RemoveAll(Predicate);
		}
	}

	private static bool Predicate(Vector3 x)
	{
		return _tempSetInt.Contains(x);
	}
}
