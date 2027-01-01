using System;
using System.Collections.Generic;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;

public sealed class PlaygroundNavigationArea
{
	private sealed class RunwayTraffic
	{
		private const float CellSize = 3f;

		private readonly Dictionary<Vector2Int, int> heads = new Dictionary<Vector2Int, int>();

		private readonly List<(Unit unit, ulong uid, Vector3 position, int next)> characters = new List<(Unit, ulong, Vector3, int)>();

		private float nextRefresh;

		private int refreshFrame = -1;

		private static int Cell(float coordinate)
		{
			return Mathf.FloorToInt(coordinate / 3f);
		}

		private void Refresh(bool atArrival = false)
		{
			if (Time.time < nextRefresh && (!atArrival || refreshFrame == Time.frameCount))
			{
				return;
			}
			refreshFrame = Time.frameCount;
			nextRefresh = Time.time + 0.12f;
			heads.Clear();
			characters.Clear();
			foreach (Unit npcCharacter in MonoSingletonT<UnitManager>.Instance.NpcCharacters)
			{
				if (npcCharacter != null && npcCharacter.isActived)
				{
					Vector3 position = npcCharacter.Position;
					Vector2Int key = new Vector2Int(Cell(position.x), Cell(position.z));
					int item = (heads.TryGetValue(key, out var value) ? value : (-1));
					heads[key] = characters.Count;
					characters.Add((npcCharacter, npcCharacter.UID, position, item));
				}
			}
		}

		internal bool IsEntryOccupied(Unit runner, Vector3 point, bool atArrival)
		{
			Refresh(atArrival);
			int num = Cell(point.x + 0.8f);
			int num2 = Cell(point.z + 0.8f);
			int num3 = Cell(point.z - 0.8f);
			for (int i = Cell(point.x - 0.8f); i <= num; i++)
			{
				for (int j = num3; j <= num2; j++)
				{
					if (!heads.TryGetValue(new Vector2Int(i, j), out var value))
					{
						continue;
					}
					while (value >= 0)
					{
						(Unit, ulong, Vector3, int) tuple = characters[value];
						if (tuple.Item2 != runner.UID && tuple.Item1.isActived && tuple.Item1.UID == tuple.Item2 && ((atArrival ? tuple.Item1.Position : tuple.Item3) - point).sqrMagnitude < 0.64000005f)
						{
							return true;
						}
						value = tuple.Item4;
					}
				}
			}
			return false;
		}

		internal float GetSpeedFactor(Unit runner, Vector3 forward)
		{
			Refresh();
			Vector3 position = runner.Position;
			float num = 1f;
			int num2 = Cell(position.x + 1.3f);
			int num3 = Cell(position.z + 1.3f);
			int num4 = Cell(position.z - 1.3f);
			for (int i = Cell(position.x - 1.3f); i <= num2; i++)
			{
				for (int j = num4; j <= num3; j++)
				{
					if (!heads.TryGetValue(new Vector2Int(i, j), out var value))
					{
						continue;
					}
					while (value >= 0)
					{
						(Unit, ulong, Vector3, int) tuple = characters[value];
						value = tuple.Item4;
						if (tuple.Item2 == runner.UID)
						{
							continue;
						}
						Vector3 vector = tuple.Item3 - position;
						float num5 = Vector3.Dot(vector, forward);
						if (!(num5 <= 0f) && !(num5 >= 1.2f) && !((vector - forward * num5).sqrMagnitude >= 0.25f))
						{
							num *= Mathf.Clamp01((num5 - 0.45f) / 0.75f);
							if (num == 0f)
							{
								return 0f;
							}
						}
					}
				}
			}
			return num;
		}
	}

	private readonly NavMeshSurface surface;

	private readonly Bounds randomBounds;

	private readonly ClassroomItem wanderRoom;

	private readonly Func<Vector3, bool> containsPoint;

	private readonly float floorY;

	private RunwayTraffic runwayTraffic;

	internal int AreaMask { get; }

	public bool IsValid
	{
		get
		{
			if (surface != null && surface.isActiveAndEnabled)
			{
				return surface.navMeshData != null;
			}
			return false;
		}
	}

	public PlaygroundNavigationArea(NavMeshSurface surface, int areaIndex, ClassroomItem room = null)
		: this(surface, 1 << areaIndex, default, null, 0f, room)
	{
	}

	internal PlaygroundNavigationArea(NavMeshSurface surface, int areaMask, Bounds worldBounds, Func<Vector3, bool> contains, float floorY, ClassroomItem room)
	{
		this.surface = surface;
		AreaMask = areaMask;
		wanderRoom = ((room != null && room.UseNpcWanderBounds) ? room : null);
		if (contains != null && wanderRoom != null)
		{
			Bounds npcWanderWorldBounds = wanderRoom.NpcWanderWorldBounds;
			worldBounds.SetMinMax(Vector3.Max(worldBounds.min, npcWanderWorldBounds.min), Vector3.Min(worldBounds.max, npcWanderWorldBounds.max));
		}
		randomBounds = worldBounds;
		containsPoint = contains;
		this.floorY = floorY;
	}

	internal float GetRunnerSpeedFactor(Unit runner, Vector3 forward)
	{
		return (runwayTraffic ?? (runwayTraffic = new RunwayTraffic())).GetSpeedFactor(runner, forward);
	}

	internal bool IsRunwayEntryOccupied(Unit runner, Vector3 point, bool atArrival = false)
	{
		return (runwayTraffic ?? (runwayTraffic = new RunwayTraffic())).IsEntryOccupied(runner, point, atArrival);
	}

	internal bool Contains(Vector3 position)
	{
		if (containsPoint != null)
		{
			return containsPoint(position);
		}
		if (surface.collectObjects != CollectObjects.Volume)
		{
			return true;
		}
		return new Bounds(surface.center, surface.size).Contains(surface.transform.InverseTransformPoint(position));
	}

	internal bool TrySampleDestination(Vector3 position, float radius, NavMeshQueryFilter filter, out NavMeshHit hit)
	{
		if (NavMesh.SamplePosition(position, out hit, radius, filter))
		{
			return Contains(hit.position);
		}
		return false;
	}

	internal bool TrySampleDestination(NavMeshAgent agent, out Vector3 destination)
	{
		destination = default;
		if (!IsValid || !agent.isActiveAndEnabled || !agent.isOnNavMesh)
		{
			return false;
		}
		NavMeshQueryFilter filter = new NavMeshQueryFilter
		{
			agentTypeID = agent.agentTypeID,
			areaMask = (agent.areaMask & AreaMask)
		};
		if (TrySamplePoint(filter, out destination))
		{
			return (destination - agent.nextPosition).sqrMagnitude >= 4f;
		}
		return false;
	}

	internal bool TrySampleNearbyDestination(NavMeshAgent agent, Vector3 center, float radius, out Vector3 destination)
	{
		destination = default;
		if (!IsValid || containsPoint == null || radius <= 0f || !agent.isActiveAndEnabled || !agent.isOnNavMesh)
		{
			return false;
		}
		Vector2 vector = UnityEngine.Random.insideUnitCircle * radius;
		Vector3 probe = new Vector3(center.x + vector.x, floorY, center.z + vector.y);
		NavMeshQueryFilter filter = new NavMeshQueryFilter
		{
			agentTypeID = agent.agentTypeID,
			areaMask = (agent.areaMask & AreaMask)
		};
		if (!TrySampleFloorProbe(probe, filter, out var position))
		{
			return false;
		}
		float num = Mathf.Min(2f, radius * 0.5f);
		if (Vector3.ProjectOnPlane(position - center, Vector3.up).sqrMagnitude > radius * radius || Vector3.ProjectOnPlane(position - agent.nextPosition, Vector3.up).sqrMagnitude < num * num)
		{
			return false;
		}
		destination = position;
		return true;
	}

	private bool TrySamplePoint(NavMeshQueryFilter filter, out Vector3 position)
	{
		position = default;
		if (!IsValid)
		{
			return false;
		}
		if (containsPoint != null)
		{
			Vector3 min = randomBounds.min;
			Vector3 max = randomBounds.max;
			if (min.x >= max.x || min.z >= max.z || floorY < min.y || floorY > max.y)
			{
				return false;
			}
			Vector3 probe = new Vector3(UnityEngine.Random.Range(min.x, max.x), floorY, UnityEngine.Random.Range(min.z, max.z));
			return TrySampleFloorProbe(probe, filter, out position);
		}
		if (wanderRoom == null && surface.collectObjects != CollectObjects.Volume)
		{
			return false;
		}
		Bounds bounds = ((wanderRoom != null) ? wanderRoom.NpcWanderLocalBounds : new Bounds(surface.center, surface.size));
		Vector3 center = bounds.center;
		center.x = UnityEngine.Random.Range(bounds.min.x, bounds.max.x);
		center.z = UnityEngine.Random.Range(bounds.min.z, bounds.max.z);
		Transform transform = ((wanderRoom != null) ? wanderRoom.transform : surface.transform);
		Vector3 probe2 = transform.TransformPoint(center);
		float radius = transform.TransformVector(Vector3.up * bounds.extents.y).magnitude + 0.05f;
		if (TrySampleNearProbe(probe2, radius, transform.up, filter, out position))
		{
			return InsideWanderBox(position);
		}
		return false;
	}

	private bool TrySampleFloorProbe(Vector3 probe, NavMeshQueryFilter filter, out Vector3 position)
	{
		position = default;
		if (containsPoint(probe) && InsideWanderBox(probe) && TrySampleNearProbe(probe, 0.4f, Vector3.up, filter, out position))
		{
			return InsideWanderBox(position);
		}
		return false;
	}

	private bool InsideWanderBox(Vector3 point)
	{
		if (!(wanderRoom == null))
		{
			return wanderRoom.AllowsNpcWanderPoint(point);
		}
		return true;
	}

	private bool TrySampleNearProbe(Vector3 probe, float radius, Vector3 up, NavMeshQueryFilter filter, out Vector3 position)
	{
		position = default;
		if (!TrySampleDestination(probe, radius, filter, out var hit))
		{
			return false;
		}
		if (Vector3.ProjectOnPlane(hit.position - probe, up).sqrMagnitude > 0.010000001f)
		{
			return false;
		}
		position = hit.position;
		return true;
	}
}
