using Cysharp.Threading.Tasks;
using Unity.AI.Navigation;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.AI;

public class StudentNPCSpawner : MonoBehaviour
{
	[SerializeField]
	[Tooltip("可选，用于核对学生的导航 Agent 类型")]
	private NavMeshSurface navMeshSurface;

	[SerializeField]
	private Vector3 areaOffset = new Vector3(0f, 1f, 0f);

	[SerializeField]
	[Min(0f)]
	private float areaLength = 6f;

	[SerializeField]
	[Min(0f)]
	private float areaWidth = 4f;

	[SerializeField]
	[Min(0.1f)]
	[Tooltip("出生点与生成区域的最大世界高度差（米）")]
	private float maxHeightDifference = 2f;

	[SerializeField]
	[Tooltip("允许出生的 NavMesh Area 位掩码，-1 与学生预制体一样允许全部区域")]
	private int spawnAreaMask = -1;

	[SerializeField]
	[Tooltip("可选。配置后只生成在能走到此点的位置，锚点放在目标导航面上")]
	private Transform navigationAnchor;

	[SerializeField]
	private Vector3 npcRotation;

	[SerializeField]
	[Min(0f)]
	private float edgePadding = 0.5f;

	[SerializeField]
	[Min(1f)]
	private int maxSpawnAttempts = 10;

	[SerializeField]
	private StudentNPCBehaviorPool behaviorPool;

	[SerializeField]
	[InspectorName("美术课 NPC 行为池")]
	private StudentNPCArtBehaviorPool artBehaviorPool;

	private static readonly ProfilerMarker FindMarker = new ProfilerMarker("NPC.Spawn.FindPosition");

	private const int StudentAgentType = 0;

	private const float MaxHorizontalCorrection = 0.05f;

	private NavMeshPath anchorPath;

	[SerializeField]
	[HideInInspector]
	private Vector3[] campusSpawnPoints;

	public NavMeshSurface NavMeshSurface => navMeshSurface;

	public int SpawnCount => ConfigManager.GameSetting.NpcDefaultSpawnCount;

	public StudentNPCBehaviorPool BehaviorPool => behaviorPool;

	public StudentNPCArtBehaviorPool ArtBehaviorPool => artBehaviorPool;

	private Vector3 HalfSize => new Vector3(Mathf.Max(0f, areaLength * 0.5f - edgePadding), 0f, Mathf.Max(0f, areaWidth * 0.5f - edgePadding));

	private bool TryProject(Vector3 point, NavMeshQueryFilter filter, out Vector3 projected)
	{
		projected = default;
		float maxDistance = Mathf.Clamp(maxHeightDifference, 0.1f, 2f);
		if (!NavMesh.SamplePosition(point, out var hit, maxDistance, filter))
		{
			return false;
		}
		Vector3 vector5 = hit.position - point;
		if (Mathf.Abs(vector5.y) > maxHeightDifference || vector5.x * vector5.x + vector5.z * vector5.z > 0.0025000002f || !ContainsXZ(hit.position))
		{
			return false;
		}
		projected = hit.position;
		return true;
	}

	private bool TryCampusPoint(CampusGateLayoutComponent campus, in Matrix4x4 matrix, int attempts, NavMeshQueryFilter filter, Vector3 anchor, out Vector3 point)
	{
		point = default;
		float num = -1f;
		for (int i = 0; i < attempts; i++)
		{
			Vector3 point2 = campusSpawnPoints[Random.Range(0, campusSpawnPoints.Length)];
			Vector3 vector5 = matrix.MultiplyPoint3x4(point2);
			float num2 = campus.ShopClearanceSquared(vector5);
			if (!(num2 <= num))
			{
				point = vector5;
				num = num2;
				if (num >= 1.21f)
				{
					break;
				}
			}
		}
		if (!NavMesh.SamplePosition(point, out var hit, 0.05f, filter) || !ContainsXZ(hit.position) || !NavMesh.CalculatePath(hit.position, anchor, filter, anchorPath) || anchorPath.status != NavMeshPathStatus.PathComplete)
		{
			return false;
		}
		point = hit.position;
		return true;
	}

	public bool TryGetSpawnPosition(out Vector3 worldPosition)
	{
		using (FindMarker.Auto())
		{
			worldPosition = default;
			if (spawnAreaMask == 0 || (navMeshSurface != null && navMeshSurface.agentTypeID != 0))
			{
				return false;
			}
			NavMeshQueryFilter filter = new NavMeshQueryFilter
			{
				agentTypeID = 0,
				areaMask = spawnAreaMask
			};
			Vector3 vector5 = default;
			if (navigationAnchor != null)
			{
				if (!NavMesh.SamplePosition(navigationAnchor.position, out var hit, 0.25f, filter))
				{
					return false;
				}
				vector5 = hit.position;
				if (anchorPath == null)
				{
					anchorPath = new NavMeshPath();
				}
			}
			Matrix4x4 matrix = base.transform.localToWorldMatrix;
			int num = Mathf.Max(1, maxSpawnAttempts);
			CampusGateLayoutComponent activeLayout = CampusGateLayoutComponent.ActiveLayout;
			activeLayout?.CollectShopOccupants(null);
			if (activeLayout != null && navigationAnchor != null)
			{
				Vector3[] array = campusSpawnPoints;
				if (array != null && array.Length > 0 && TryCampusPoint(activeLayout, in matrix, num, filter, vector5, out var point))
				{
					worldPosition = point;
					return true;
				}
			}
			float num2 = -1f;
			for (int i = 0; i < num; i++)
			{
				Vector3 point2 = matrix.MultiplyPoint3x4(areaOffset + GetRandomPosition());
				if (!TryProject(point2, filter, out var projected) || (navigationAnchor != null && (!NavMesh.CalculatePath(projected, vector5, filter, anchorPath) || anchorPath.status != NavMeshPathStatus.PathComplete)))
				{
					continue;
				}
				float num3 = activeLayout?.ShopClearanceSquared(projected) ?? float.PositiveInfinity;
				if (!(num3 <= num2))
				{
					num2 = num3;
					worldPosition = projected;
					if (num3 >= 1.21f)
					{
						return true;
					}
				}
			}
			return num2 >= 0f;
		}
	}

	public Vector3 GetRandomRotation()
	{
		Vector3 result = base.transform.eulerAngles + npcRotation;
		result.y += Random.Range(0f, 360f);
		return result;
	}

	public void Spawn()
	{
		MonoSingletonT<StudentNPCManager>.Instance.CreateNPCsAsync(new StudentNPCSpawner[1] { this }).Forget();
	}

	private Vector3 GetRandomPosition()
	{
		Vector3 halfSize = HalfSize;
		return new Vector3(Random.Range(0f - halfSize.x, halfSize.x), 0f, Random.Range(0f - halfSize.z, halfSize.z));
	}

	private bool ContainsXZ(Vector3 point)
	{
		Vector3 vector5 = base.transform.InverseTransformPoint(point) - areaOffset;
		Vector3 vector6 = base.transform.InverseTransformVector(Vector3.up);
		if (Mathf.Abs(vector6.y) < 1E-06f)
		{
			return false;
		}
		vector5 -= vector6 * (vector5.y / vector6.y);
		Vector3 halfSize = HalfSize;
		if (Mathf.Abs(vector5.x) <= halfSize.x + 0.0001f)
		{
			return Mathf.Abs(vector5.z) <= halfSize.z + 0.0001f;
		}
		return false;
	}

	private void OnDrawGizmosSelected()
	{
		Gizmos.color = new Color(0.2f, 0.8f, 0.4f, 0.35f);
		Matrix4x4 matrix = Gizmos.matrix;
		Gizmos.matrix = base.transform.localToWorldMatrix;
		Vector3 size = new Vector3(areaLength, 0.05f, areaWidth);
		Gizmos.DrawCube(areaOffset, size);
		Gizmos.color = new Color(0.2f, 0.8f, 0.4f, 1f);
		Gizmos.DrawWireCube(areaOffset, size);
		Gizmos.matrix = matrix;
	}
}
