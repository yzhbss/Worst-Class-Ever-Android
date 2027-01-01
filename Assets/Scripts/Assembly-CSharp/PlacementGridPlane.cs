using UnityEngine;

public abstract class PlacementGridPlane : MonoBehaviour
{
	[Tooltip("在场景中显示网格，未选中物体时也会显示。需要开启 Scene 窗口的 Gizmos。")]
	[SerializeField]
	private bool showGrid = true;

	[SerializeField]
	[Range(1f, 64f)]
	protected int rows = 1;

	[SerializeField]
	[Range(1f, 64f)]
	protected int columns = 1;

	[Tooltip("单格边长，使用世界单位，不受自身和父节点缩放影响。")]
	[SerializeField]
	[Min(0.001f)]
	protected float cellSize = 0.025f;

	[SerializeField]
	protected Vector3 center;

	[Tooltip("网格平面的局部旋转。道具的这个平面在摆放时会与抽屉平面对齐。")]
	[SerializeField]
	protected Vector3 planeEulerAngles;

	public bool ShowGrid => showGrid;

	public int Rows => Mathf.Clamp(rows, 1, 64);

	public int Columns => Mathf.Clamp(columns, 1, 64);

	public float CellSize => Mathf.Max(0.001f, cellSize);

	public Vector3 Center
	{
		get
		{
			return center;
		}
		set
		{
			center = value;
		}
	}

	public Vector3 PlaneEulerAngles => planeEulerAngles;

	public Vector2 Size => new Vector2((float)Columns * CellSize, (float)Rows * CellSize);

	public Quaternion WorldRotation => base.transform.rotation * Quaternion.Euler(planeEulerAngles);

	public Matrix4x4 WorldMatrix => Matrix4x4.TRS(base.transform.TransformPoint(center), WorldRotation, Vector3.one);

	public Matrix4x4 GetMatrixRelativeTo(Transform root)
	{
		return root.worldToLocalMatrix * WorldMatrix;
	}

	protected virtual void OnValidate()
	{
		rows = Rows;
		columns = Columns;
		cellSize = CellSize;
	}

	protected virtual void OnDrawGizmos()
	{
		if (showGrid)
		{
			Matrix4x4 matrix = Gizmos.matrix;
			Color color = Gizmos.color;
			Gizmos.matrix = WorldMatrix;
			Gizmos.color = ((this is DrawerPlacementGrid) ? new Color(0.2f, 0.9f, 1f, 0.8f) : new Color(1f, 0.7f, 0.15f, 0.8f));
			Vector2 vector = Size * 0.5f;
			for (int i = 0; i <= Columns; i++)
			{
				float x = (float)i * CellSize - vector.x;
				Gizmos.DrawLine(new Vector3(x, 0f, 0f - vector.y), new Vector3(x, 0f, vector.y));
			}
			for (int j = 0; j <= Rows; j++)
			{
				float z = (float)j * CellSize - vector.y;
				Gizmos.DrawLine(new Vector3(0f - vector.x, 0f, z), new Vector3(vector.x, 0f, z));
			}
			Gizmos.DrawRay(Vector3.zero, Vector3.up * CellSize);
			Gizmos.matrix = matrix;
			Gizmos.color = color;
		}
	}
}
