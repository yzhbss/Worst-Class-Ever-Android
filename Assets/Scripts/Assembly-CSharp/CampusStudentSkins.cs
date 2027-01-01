using System;
using UnityEngine;

public sealed class CampusStudentSkins : ScriptableObject
{
	[Serializable]
	public struct Entry
	{
		public Mesh source;

		public Mesh compact;

		public int[] boneIndices;
	}

	[SerializeField]
	private Entry[] entries;

	internal bool TryGet(Mesh source, out Entry entry)
	{
		Entry[] array = entries;
		for (int i = 0; i < array.Length; i++)
		{
			Entry entry2 = array[i];
			if (!(entry2.source != source) && (bool)entry2.compact)
			{
				entry = entry2;
				return true;
			}
		}
		entry = default;
		return false;
	}
}
