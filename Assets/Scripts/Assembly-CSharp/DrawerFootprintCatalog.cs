using System;
using System.Collections.Generic;
using UnityEngine;
using libx;

public sealed class DrawerFootprintCatalog : ScriptableObject
{
	[Serializable]
	public struct Entry
	{
		public string path;

		public ItemFootprint footprint;
	}

	internal struct GridShape
	{
		public Vector2Int cells;

		public Quaternion rotation;

		public Vector3 centerOffset;
	}

	[Serializable]
	public struct ItemFootprint
	{
		public Vector3 scale;

		public bool allowRotate;

		[SerializeField]
		private Quaternion planeRotation;

		[SerializeField]
		private Vector3 centerOffset;

		[SerializeField]
		private Vector2Int size;

		public ItemFootprint(Transform root, ItemPlacementGrid grid, Vector3 scale)
		{
			this.scale = scale;
			allowRotate = grid.AllowRotate90;
			planeRotation = Quaternion.Inverse(root.rotation) * grid.WorldRotation;
			centerOffset = Vector3.Scale(scale, root.InverseTransformPoint(grid.WorldMatrix.MultiplyPoint3x4(Vector3.zero)));
			size = new Vector2Int(grid.Columns, grid.Rows);
		}

		internal GridShape GetShape(DrawerPlacementGrid grid, bool rotated)
		{
			Quaternion quaternion = Quaternion.Inverse(grid.transform.rotation) * grid.WorldRotation * Quaternion.Euler(0f, rotated ? 90f : 0f, 0f) * Quaternion.Inverse(planeRotation);
			return new GridShape
			{
				rotation = quaternion,
				centerOffset = quaternion * centerOffset,
				cells = (rotated ? new Vector2Int(size.y, size.x) : size)
			};
		}
	}

	[SerializeField]
	private Entry[] entries;

	internal void CopyTo(Dictionary<string, ItemFootprint> cache)
	{
		Entry[] array = entries;
		for (int i = 0; i < array.Length; i++)
		{
			Entry entry = array[i];
			if (!Assets.HasSandboxOverride(entry.path))
			{
				cache[entry.path] = entry.footprint;
			}
		}
	}
}
